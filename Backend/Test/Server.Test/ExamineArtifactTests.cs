using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using GaiaProject.Core.Logic;
using GaiaProject.Engine.DataAccess;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic;
using GaiaProject.Engine.Logic.Board.Map;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Board;
using GaiaProject.Engine.Model.Players;
using Microsoft.Extensions.Logging.Abstractions;
using Newtonsoft.Json.Linq;
using Server.Test.Fakes;
using Xunit;

namespace Server.Test
{
	/// <summary>
	/// The Twilight's artifacts through the routes (LF p.6, p.9, p.15): the artifacts the views show on the ship and in a
	/// player's area and income, the examination offered when the engine accepts it, the posted action read and played,
	/// and nothing new without artifacts. The 2-player game is created as ShipActionTests creates it (the robot's setup
	/// lost-fleet-2p.json, whose Twilight holds the artifacts 1 and 4), then arranged in storage.
	/// </summary>
	public class ExamineArtifactTests : IAsyncLifetime
	{
		private const string Games = "api/GaiaProject";

		private readonly Recording users = Recording.Load("opening-2p");
		private SnapshotServer server = null!;
		private string gameId = null!;
		/// <summary>The first player of round 1, who owes the turn's action.</summary>
		private string active = null!;
		private string other = null!;

		public async Task InitializeAsync()
		{
			server = new SnapshotServer(new InMemoryGameData(), UserData());
			var (creator, invited) = GamesTests.CreatorAndOther(users);
			var setup = JsonNode.Parse(File.ReadAllText(Path.Combine(DictatedSetupTests.RepositoryRoot(), "scripts", "fixtures", "setups", "lost-fleet-2p.json")))!.AsObject();
			// Round 1 scores trading stations (RoundScoringTileType 3), not mines: a mine artifact gives its own 7 VP and no more
			setup["roundScoringTiles"] = new JsonArray(3, 2, 4, 5, 6, 7);
			var command = $$$"""{"playerIds":["{{{invited}}}"],"options":{"factionSelectionMode":0,"turnOrderSelectionMode":0,"auction":false,"rotateSectorsInSetup":false,"mapShape":1,"startingVPs":10,"gameName":"twilight","expansion":1},"setup":{{{setup.ToJsonString()}}}}""";
			using var created = await server.Send(HttpMethod.Post, $"{Games}/CreateGame", creator, command);
			var body = await created.Content.ReadAsStringAsync();
			Assert.True(created.StatusCode == HttpStatusCode.OK, $"CreateGame: {(int)created.StatusCode} {body}");
			gameId = (string)JsonContract.Parse(body)["id"]!;

			var manager = new GameManager(NullLogger<GameManager>.Instance, server.GameData, new UserManager(new InMemoryUserData()));
			for (var game = await server.GameData.GetGame(gameId); game.CurrentPhaseId == GamePhase.Setup; game = await server.GameData.GetGame(gameId))
			{
				var player = game.ActivePlayer;
				PlayerAction action = player.Actions.PossibleActions.Contains(ActionType.PlaceInitialStructure)
					? new PlaceInitialStructureAction
					{
						TargetHexId = new MapService(game.BoardState.Map).GetColonizableHexesOfType(StartingPlacement.StartingPlanetType(player.RaceId!.Value)).First().Id,
					}
					: new SelectStartingRoundBoosterAction { Booster = game.BoardState.RoundBoosters.AvailableRoundBooster.First(b => !b.IsTaken).Id };
				action.PlayerId = player.Id;
				var result = await manager.HandleAction(gameId, action);
				Assert.True(result.Handled, result.ErrorMessage);
			}
			var started = await server.GameData.GetGame(gameId);
			Assert.Equal(GamePhase.Rounds, started.CurrentPhaseId);
			Assert.Equal(RoundScoringTileType.PointsPerTradingStation3, started.BoardState.ScoringBoard.ScoringTiles.Single(t => t.RoundNumber == 1).Id);
			active = started.ActivePlayer.Id;
			other = started.Players.Single(p => p.Id != active).Id;
		}

		public Task DisposeAsync()
		{
			server.Dispose();
			return Task.CompletedTask;
		}

		[Fact]
		public async Task TheTwilightShowsItsArtifacts()
		{
			var view = await View(server);
			var ships = (JArray)view["boardState"]!["ships"]!;
			Assert.Equal(new int?[] { 1, 4 }, Artifacts(ShownShip(ships, Spaceship.Twilight)));
			Assert.False(((JObject)ShownShip(ships, Spaceship.TFMars)).ContainsKey("artifacts"));
			Assert.False(((JObject)ShownShip(ships, Spaceship.Eclipse)).ContainsKey("artifacts"));
			Assert.All(PlayerStates(view), state => Assert.False(state.ContainsKey("artifacts")));

			// A taken artifact leaves its place empty
			await Arrange(server.GameData, (game, _) => Twilight(game).Artifacts[0] = null);
			var places = Artifacts(ShownShip((JArray)(await View(server))["boardState"]!["ships"]!, Spaceship.Twilight));
			Assert.Equal(new int?[] { null, 4 }, places);
		}

		[Fact]
		public async Task AnArtifactIsOfferedWithAShuttleAndSixTokensAndAcceptedWhenPosted()
		{
			await Arrange(server.GameData, (game, player) =>
			{
				PutAShuttle(game, Spaceship.Twilight, active);
				SetPower(player, 3, 3, 0);
			});
			var before = await View(server);
			var stateBefore = PlayerState(before, active);
			using var fresh = new SnapshotServer(server.GameData, UserData());

			var offer = Offered(await ActivePlayer(server), ActionType.ExamineArtifact);
			Assert.NotNull(offer);
			Assert.Equal("Examine an artifact", (string)offer!["description"]!);
			Assert.Equal(new[] { 1, 4 }, offer["interactionState"]!["clickableArtifacts"]!.Select(a => (int)a));

			await Play(server, Examine(ArtifactType.Immediate3Credits3Ores), handled: true);

			var after = await View(server);
			Assert.Equal(new int?[] { null, 4 }, Artifacts(ShownShip((JArray)after["boardState"]!["ships"]!, Spaceship.Twilight)));
			var state = PlayerState(after, active);
			Assert.Equal(new[] { 1 }, state["artifacts"]!.Select(a => (int)a));
			Assert.Equal((int)stateBefore["resources"]!["credits"]! + 3, (int)state["resources"]!["credits"]!);
			Assert.Equal((int)stateBefore["resources"]!["ores"]! + 3, (int)state["resources"]!["ores"]!);
			var power = state["resources"]!["power"]!;
			Assert.Equal((0, 0, 0), ((int)power["bowl1"]!, (int)power["bowl2"]!, (int)power["bowl3"]!));
			var taken = (await LastLogGroupEvents(server)).Single(e => (int)e["kind"]! == (int)MoveEventKind.ArtifactTaken);
			Assert.Equal(1, (int)taken["artifact"]!);
			Assert.Null(Offered(after["activePlayer"]!, ActionType.ExamineArtifact));

			// The asteroid mine artifact: a new planet type and its 7 VP, no mine built (round 1 scores trading stations)
			await Play(fresh, Examine(ArtifactType.AsteroidMine), handled: true);

			var mined = PlayerState(await View(fresh), active);
			Assert.Equal(new[] { 4 }, mined["artifacts"]!.Select(a => (int)a));
			Assert.Equal((int)stateBefore["knownPlanetTypes"]! + 1, (int)mined["knownPlanetTypes"]!);
			Assert.Equal((int)stateBefore["buildings"]!["mines"]!, (int)mined["buildings"]!["mines"]!);
			Assert.Equal((int)stateBefore["points"]! + 7, (int)mined["points"]!);
		}

		[Fact]
		public async Task NothingIsOfferedWithoutTheShuttleOrTheTokens()
		{
			await Arrange(server.GameData, (_, player) => SetPower(player, 3, 3, 0));

			Assert.Null(Offered(await ActivePlayer(server), ActionType.ExamineArtifact));
			await Refused(server, Examine(ArtifactType.Immediate3Credits3Ores), "Exploration Shuttle on the Twilight");

			await Arrange(server.GameData, (game, player) =>
			{
				PutAShuttle(game, Spaceship.Twilight, active);
				SetPower(player, 1, 1, 3);
			});

			Assert.Null(Offered(await ActivePlayer(server), ActionType.ExamineArtifact));
			await Refused(server, Examine(ArtifactType.Immediate3Credits3Ores), "6 power tokens");

			// The other player could pay and has a shuttle there, but it is not their turn
			await Arrange(server.GameData, (game, _) =>
			{
				PutAShuttle(game, Spaceship.Twilight, other);
				SetPower(game.GetPlayer(other), 3, 3, 0);
			});
			using var response = await server.Send(HttpMethod.Get, $"{Games}/Game/{gameId}", other);
			var body = await response.Content.ReadAsStringAsync();
			Assert.True(response.StatusCode == HttpStatusCode.OK, body);
			var activePlayer = JsonContract.Parse(body)["activePlayer"]!;
			Assert.Equal(active, (string)activePlayer["id"]!);
			Assert.Empty((JArray)activePlayer["availableActions"]!);
			Assert.DoesNotContain("clickableArtifacts", body, StringComparison.Ordinal);
		}

		[Fact]
		public async Task TheIncomeShowsTheArtifacts()
		{
			await Arrange(server.GameData, (game, player) =>
			{
				Twilight(game).Artifacts = new List<ArtifactType?> { ArtifactType.IncomePowerTokensInAreaThree, ArtifactType.Income1Knowledge1Ore };
				PutAShuttle(game, Spaceship.Twilight, active);
				SetPower(player, 3, 3, 0);
			});
			var incomeBefore = (JObject)PlayerState(await View(server), active)["income"]!;
			Assert.False(incomeBefore.ContainsKey("areaThreePowerTokens"));
			using var fresh = new SnapshotServer(server.GameData, UserData());

			await Play(server, Examine(ArtifactType.IncomePowerTokensInAreaThree), handled: true);

			Assert.Equal(2, (int)PlayerState(await View(server), active)["income"]!["areaThreePowerTokens"]!);

			await Play(fresh, Examine(ArtifactType.Income1Knowledge1Ore), handled: true);

			var income = PlayerState(await View(fresh), active)["income"]!;
			Assert.Equal((int)incomeBefore["ores"]! + 1, (int)income["ores"]!);
			Assert.Equal((int)incomeBefore["knowledge"]! + 1, (int)income["knowledge"]!);
		}

		[Fact]
		public async Task NothingNewWithoutArtifacts()
		{
			foreach (var name in new[] { "opening-2p", "opening-solo-lost-fleet" })
			{
				var recording = Recording.Load(name);
				using var recorded = new SnapshotServer(await GamesTests.LastStorage(recording), GamesTests.Users(recording));
				foreach (var player in recording.Players.Distinct())
				{
					using var response = await recorded.Send(HttpMethod.Get, $"{Games}/Game/{recording.GameId}", player);
					var body = await response.Content.ReadAsStringAsync();
					Assert.True(response.StatusCode == HttpStatusCode.OK, $"{name}: {body}");
					AssertNothingNew(body, name);
					if (JsonContract.Parse(body)["activePlayer"] is JObject activePlayer && activePlayer.ContainsKey("availableActions"))
					{
						Assert.Null(Offered(activePlayer, ActionType.ExamineArtifact));
					}
				}
				using var logs = await recorded.Send(HttpMethod.Get, $"{Games}/GameLogs/{recording.GameId}", null);
				var logsBody = await logs.Content.ReadAsStringAsync();
				Assert.True(logs.StatusCode == HttpStatusCode.OK, $"{name}: {logsBody}");
				AssertNothingNew(logsBody, name);
			}

			// A Twilight stored before the artifacts were dealt: a shuttle there and the tokens change nothing
			await Arrange(server.GameData, (game, player) =>
			{
				Twilight(game).Artifacts = null;
				PutAShuttle(game, Spaceship.Twilight, active);
				SetPower(player, 3, 3, 0);
			});
			using (var response = await server.Send(HttpMethod.Get, $"{Games}/Game/{gameId}", active))
			{
				var body = await response.Content.ReadAsStringAsync();
				Assert.True(response.StatusCode == HttpStatusCode.OK, body);
				AssertNothingNew(body, "a Twilight without artifacts");
				Assert.Null(Offered(JsonContract.Parse(body)["activePlayer"]!, ActionType.ExamineArtifact));
			}
			await Refused(server, Examine(ArtifactType.Immediate3Credits3Ores), "not on the Twilight");
		}

		private static void AssertNothingNew(string body, string context)
		{
			foreach (var key in new[] { "\"artifacts\"", "\"clickableArtifacts\"", "\"areaThreePowerTokens\"", "\"artifact\"" })
			{
				Assert.False(body.Contains(key, StringComparison.Ordinal), $"{context}: {key} in the answer");
			}
		}

		private InMemoryUserData UserData() => new((JArray)users.Created["players"]!);

		private static void SetPower(PlayerInGame player, int bowl1, int bowl2, int bowl3)
		{
			var power = player.State.Resources.Power;
			(power.Bowl1, power.Bowl2, power.Bowl3) = (bowl1, bowl2, bowl3);
		}

		private static ShipState Twilight(GaiaProjectGame game) => game.BoardState.LostFleet!.Ships.Single(s => s.Id == Spaceship.Twilight);

		private static void PutAShuttle(GaiaProjectGame game, Spaceship ship, string playerId)
		{
			var state = game.BoardState.LostFleet!.Ships.Single(s => s.Id == ship);
			state.Shuttles.Add(new ShuttleOnShip { PlayerId = playerId, Space = LostFleetRules.LowestFreeSpace(state) });
		}

		/// <summary>Changes the stored game and the stored state of the active player.</summary>
		private async Task Arrange(InMemoryGameData data, Action<GaiaProjectGame, PlayerInGame> change)
		{
			var game = await data.GetGame(gameId);
			change(game, game.GetPlayer(active));
			await data.SaveGame(game);
		}

		private static string Examine(ArtifactType artifact) =>
			$$"""{"Type":{{(int)ActionType.ExamineArtifact}},"Artifact":{{(int)artifact}}}""";

		private static JToken? Offered(JToken activePlayer, ActionType type) =>
			((JArray)activePlayer["availableActions"]!).SingleOrDefault(a => (int)a["type"]! == (int)type);

		private static JToken ShownShip(JArray ships, Spaceship ship) => ships.Single(s => (int)s["id"]! == (int)ship);

		private static int?[] Artifacts(JToken ship) => ship["artifacts"]!.Select(a => a.Type == JTokenType.Null ? (int?)null : (int)a).ToArray();

		private static IEnumerable<JObject> PlayerStates(JToken view) =>
			((JArray)view["players"]!).Select(p => (JObject)p["state"]!);

		private static JToken PlayerState(JToken view, string playerId) =>
			((JArray)view["players"]!).Single(p => (string)p["id"]! == playerId)["state"]!;

		/// <summary>The game view, as the active player sees it.</summary>
		private async Task<JToken> View(SnapshotServer on)
		{
			using var response = await on.Send(HttpMethod.Get, $"{Games}/Game/{gameId}", active);
			var body = await response.Content.ReadAsStringAsync();
			Assert.True(response.StatusCode == HttpStatusCode.OK, $"Game: {(int)response.StatusCode} {body}");
			return JsonContract.Parse(body);
		}

		private async Task<JToken> ActivePlayer(SnapshotServer on)
		{
			var activePlayer = (await View(on))["activePlayer"]!;
			Assert.Equal(active, (string)activePlayer["id"]!);
			return activePlayer;
		}

		private async Task<List<JObject>> LastLogGroupEvents(SnapshotServer on)
		{
			using var response = await on.Send(HttpMethod.Get, $"{Games}/GameLogs/{gameId}", null);
			var body = await response.Content.ReadAsStringAsync();
			Assert.True(response.StatusCode == HttpStatusCode.OK, $"GameLogs: {(int)response.StatusCode} {body}");
			return ((JArray)((JArray)JsonContract.Parse(body)).Last()["events"]!).Cast<JObject>().ToList();
		}

		private async Task Play(SnapshotServer on, string action, bool handled)
		{
			using var response = await on.Send(HttpMethod.Post, $"{Games}/Action/{gameId}", active, action);
			var body = await response.Content.ReadAsStringAsync();
			Assert.True(response.StatusCode == HttpStatusCode.OK && (bool)JsonContract.Parse(body)["handled"]! == handled,
				$"{action}: {(int)response.StatusCode} {body}, expected handled {handled}");
		}

		/// <summary>The post is answered, not handled, with a message that says why; the stored game is not changed.</summary>
		private async Task Refused(SnapshotServer on, string action, string reason)
		{
			var before = GameDocumentSerializer.ToJson(await on.GameData.GetGame(gameId));
			using var response = await on.Send(HttpMethod.Post, $"{Games}/Action/{gameId}", active, action);
			var body = await response.Content.ReadAsStringAsync();
			Assert.True(response.StatusCode == HttpStatusCode.OK, body);
			var answer = JsonContract.Parse(body);
			Assert.False((bool)answer["handled"]!);
			Assert.Contains(reason, (string)answer["errorMessage"]!);
			Assert.Equal(before, GameDocumentSerializer.ToJson(await on.GameData.GetGame(gameId)));
		}
	}
}
