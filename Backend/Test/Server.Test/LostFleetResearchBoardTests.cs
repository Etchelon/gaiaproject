using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using GaiaProject.Core.Logic;
using GaiaProject.Engine.DataAccess;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic;
using GaiaProject.Engine.Logic.Board.Map;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Players;
using Microsoft.Extensions.Logging.Abstractions;
using Newtonsoft.Json.Linq;
using Server.Test.Fakes;
using Xunit;

namespace Server.Test
{
	/// <summary>
	/// The research board of a Lost Fleet game through the routes (LF p.10-11): no Q.I.C. action listed, offered or accepted
	/// in a game created with the expansion, the Automa's three spaceship tiles in a solo one, and nothing new in any other game.
	/// </summary>
	public class LostFleetResearchBoardTests
	{
		private const string Games = "api/GaiaProject";
		private const string Options = "\"factionSelectionMode\":0,\"turnOrderSelectionMode\":0,\"auction\":false,\"rotateSectorsInSetup\":false,\"startingVPs\":10";

		[Fact]
		public async Task ALostFleetGameListsAndOffersNoQicAction()
		{
			var users = Recording.Load("opening-2p");
			using var server = new SnapshotServer(new InMemoryGameData(), new InMemoryUserData((JArray)users.Created["players"]!));
			var (creator, invited) = GamesTests.CreatorAndOther(users);
			var setup = ReadSetup("lost-fleet-2p.json");
			var gameId = await Create(server, creator, Command($"[\"{invited}\"]", 1, "no qic", "", setup));
			await SetUp(server.GameData, gameId);
			var active = (await server.GameData.GetGame(gameId)).ActivePlayer.Id;
			await GiveQic(server.GameData, gameId, active);

			var view = await View(server, gameId, active);
			var activePlayer = view["activePlayer"]!;
			var board = view["boardState"]!["researchBoard"]!;
			// The Q.I.C. are there to pay with: without them the absence of the action would prove nothing
			Assert.Equal(4, (int)((JArray)view["players"]!).Single(pl => (string)pl["id"]! == active)["state"]!["resources"]!["qic"]!);
			Assert.Empty((JArray)board["qicActions"]!);
			Assert.NotEmpty((JArray)board["powerActions"]!);
			var offered = ((JArray)activePlayer["availableActions"]!).Select(a => (ActionType)(int)a["type"]!).ToList();
			Assert.DoesNotContain(ActionType.Qic, offered);
			Assert.Contains(ActionType.Power, offered);

			// A posted Q.I.C. action is refused as a move the player cannot make is: the same status, handled false, a message, no 5xx
			var unpayable = await Post(server, gameId, active, $$"""{"Type":{{(int)ActionType.Power}},"ActionId":{{(int)PowerActionType.Gain3Knowledge}}}""");
			Assert.Equal(HttpStatusCode.OK, unpayable.status);
			Assert.False((bool)unpayable.body["handled"]!);
			foreach (var id in new[] { QicActionType.GainTechnologyTile, QicActionType.RescoreFederationBonus, QicActionType.GainPointsPerPlanetTypes })
			{
				var posted = await Post(server, gameId, active, $$"""{"Type":{{(int)ActionType.Qic}},"ActionId":{{(int)id}}}""");
				Assert.Equal(unpayable.status, posted.status);
				Assert.False((bool)posted.body["handled"]!);
				Assert.Equal("The research board has no such Q.I.C. action.", (string)posted.body["errorMessage"]!);
			}
		}

		[Fact]
		public async Task ABaseGameStillOffersTheQicAction()
		{
			// The recorded base game full-2p-b after line 20: the Nevlas owe the turn's action
			var recording = Recording.Load("full-2p-b");
			var document = await MandatedColonizeTests.DocumentAfter(recording, "line 20");
			var game = GameDocumentSerializer.FromJson<GaiaProjectGame>(document);
			var active = game.ActivePlayer.Id;
			game.GetPlayer(active).State.Resources.Qic = 4;
			var gameData = new InMemoryGameData();
			gameData.Add(recording.GameId, GameDocumentSerializer.ToJson(game), (string)recording.Created["initialStateDocument"]!);
			using var server = new SnapshotServer(gameData, new InMemoryUserData((JArray)recording.Created["players"]!));

			var view = await View(server, recording.GameId, active);
			Assert.Equal(3, ((JArray)view["boardState"]!["researchBoard"]!["qicActions"]!).Count);
			var offered = ((JArray)view["activePlayer"]!["availableActions"]!).Select(a => (ActionType)(int)a["type"]!).ToList();
			Assert.Contains(ActionType.Qic, offered);
		}

		[Fact]
		public async Task TheSoloGameShowsTheAutomasThreeTiles()
		{
			var users = Recording.Load("opening-2p");
			using var server = new SnapshotServer(new InMemoryGameData(), new InMemoryUserData((JArray)users.Created["players"]!));
			var creator = users.Players[0];
			var setup = ReadSetup("lost-fleet-solo-planets.json");
			var gameId = await Create(server, creator, Command("[]", 2, "tiles", ",\"automa\":{\"faction\":3,\"difficulty\":3}", setup));

			var board = (await View(server, gameId, creator))["boardState"]!;
			var tiles = (JArray)board["researchBoard"]!["automaShipTiles"]!;
			// The fixture names automaShip 3 (the Eclipse): its tile starts action side up
			Assert.Equal(
				new[] { (Spaceship.Rebellion, false), (Spaceship.Eclipse, true), (Spaceship.TFMars, false) },
				tiles.Select(t => ((Spaceship)(int)t["ship"]!, (bool)t["actionSide"]!)));
			Assert.All(tiles, t => Assert.Null(((JObject)t).Property("marked")));
			Assert.Empty((JArray)board["researchBoard"]!["qicActions"]!);
			var eclipse = ((JArray)board["ships"]!).Single(s => (int)s["id"]! == (int)Spaceship.Eclipse);
			var shuttle = ((JArray)eclipse["shuttles"]!).Single();
			Assert.Equal(("Automa", 1), ((string)shuttle["playerId"]!, (int)shuttle["space"]!));

			// The spaces used on the ship are marked on its tile
			var game = await server.GameData.GetGame(gameId);
			game.BoardState.LostFleet!.Ships.Single(s => s.Id == Spaceship.Eclipse).UsedActions.AddRange(new[] { 1, 2 });
			await server.GameData.SaveGame(game);

			var marked = ((JArray)(await View(server, gameId, creator))["boardState"]!["researchBoard"]!["automaShipTiles"]!)[1]["marked"]!;
			Assert.Equal(new[] { 1, 2 }, marked.Select(m => (int)m));
		}

		[Fact]
		public async Task NothingNewWithoutTheAutomasTiles()
		{
			var users = Recording.Load("opening-2p");
			var (creator, invited) = GamesTests.CreatorAndOther(users);

			// The 2-player Lost Fleet game
			using (var server = new SnapshotServer(new InMemoryGameData(), new InMemoryUserData((JArray)users.Created["players"]!)))
			{
				var setup = ReadSetup("lost-fleet-2p.json");
				var gameId = await Create(server, creator, Command($"[\"{invited}\"]", 1, "two", "", setup));
				Assert.DoesNotContain("automaShipTiles", (await ViewBody(server, gameId, creator)), StringComparison.Ordinal);
			}

			// A base solo game, created as AutomaTests creates it
			using (var server = new SnapshotServer(new InMemoryGameData(), new InMemoryUserData((JArray)users.Created["players"]!)))
			{
				var gameId = await Create(server, creator, """{"playerIds":[],"options":{"gameName":"solo","factionSelectionMode":1,"turnOrderSelectionMode":0,"auction":false,"rotateSectorsInSetup":false,"mapShape":2,"startingVPs":10,"automa":{"faction":3,"difficulty":3}}}""");
				Assert.DoesNotContain("automaShipTiles", (await ViewBody(server, gameId, creator)), StringComparison.Ordinal);
			}

			// A solo Lost Fleet game stored before the ships: its research board still lists the Q.I.C. actions
			var recording = Recording.Load("opening-solo-lost-fleet");
			var gameData = new InMemoryGameData();
			gameData.Add(recording.GameId, (string)recording.Created["gameDocument"]!, (string)recording.Created["initialStateDocument"]!);
			using (var server = new SnapshotServer(gameData, new InMemoryUserData((JArray)recording.Created["players"]!)))
			{
				var body = await ViewBody(server, recording.GameId, recording.Players[0]);
				Assert.DoesNotContain("automaShipTiles", body, StringComparison.Ordinal);
			}
		}

		/// <summary>A create command of a Lost Fleet game (expansion 1) with the dictated setup; extraOptions are appended to the options.</summary>
		private static string Command(string playerIds, int mapShape, string name, string extraOptions, string setup) =>
			$"{{\"playerIds\":{playerIds},\"options\":{{{Options},\"mapShape\":{mapShape},\"gameName\":\"{name}\",\"expansion\":1{extraOptions}}},\"setup\":{setup}}}";

		private static string ReadSetup(string name) =>
			File.ReadAllText(Path.Combine(DictatedSetupTests.RepositoryRoot(), "scripts", "fixtures", "setups", name)).Trim();

		private static async Task<string> Create(SnapshotServer server, string creator, string command)
		{
			using var created = await server.Send(HttpMethod.Post, $"{Games}/CreateGame", creator, command);
			var body = await created.Content.ReadAsStringAsync();
			Assert.True(created.StatusCode == HttpStatusCode.OK, $"CreateGame: {(int)created.StatusCode} {body}");
			return (string)JsonContract.Parse(body)["id"]!;
		}

		/// <summary>Plays the setup as ExploreSpaceshipTests does: each player's first planet of their home type and the first free booster.</summary>
		private static async Task SetUp(InMemoryGameData data, string gameId)
		{
			var manager = new GameManager(NullLogger<GameManager>.Instance, data, new UserManager(new InMemoryUserData()));
			for (var game = await data.GetGame(gameId); game.CurrentPhaseId == GamePhase.Setup; game = await data.GetGame(gameId))
			{
				var player = game.ActivePlayer;
				PlayerAction action = player.Actions.PossibleActions.Contains(ActionType.PlaceInitialStructure)
					? new PlaceInitialStructureAction
					{
						TargetHexId = new MapService(game.BoardState.Map).GetColonizableHexesOfType(GaiaProject.Engine.Logic.Utils.StartingPlacement.StartingPlanetType(player.RaceId!.Value)).First().Id,
					}
					: new SelectStartingRoundBoosterAction { Booster = game.BoardState.RoundBoosters.AvailableRoundBooster.First(b => !b.IsTaken).Id };
				action.PlayerId = player.Id;
				var result = await manager.HandleAction(gameId, action);
				Assert.True(result.Handled, result.ErrorMessage);
			}
			Assert.Equal(GamePhase.Rounds, (await data.GetGame(gameId)).CurrentPhaseId);
		}

		/// <summary>4 Q.I.C. in storage, enough for the dearest Q.I.C. action, and 4 power to burn.</summary>
		private static async Task GiveQic(InMemoryGameData data, string gameId, string playerId)
		{
			var game = await data.GetGame(gameId);
			var resources = game.GetPlayer(playerId).State.Resources;
			resources.Qic = 4;
			// 4 power in area III pay the cheapest power action (4) and not the dearest (7)
			resources.Power = new PowerPools { Bowl3 = 4 };
			await data.SaveGame(game);
		}

		private static async Task<string> ViewBody(SnapshotServer server, string gameId, string asUser)
		{
			using var response = await server.Send(HttpMethod.Get, $"{Games}/Game/{gameId}", asUser);
			var body = await response.Content.ReadAsStringAsync();
			Assert.True(response.StatusCode == HttpStatusCode.OK, $"Game: {(int)response.StatusCode} {body}");
			return body;
		}

		private static async Task<JToken> View(SnapshotServer server, string gameId, string asUser) =>
			JsonContract.Parse(await ViewBody(server, gameId, asUser));

		private static async Task<(HttpStatusCode status, JToken body)> Post(SnapshotServer server, string gameId, string asUser, string action)
		{
			using var response = await server.Send(HttpMethod.Post, $"{Games}/Action/{gameId}", asUser, action);
			return (response.StatusCode, JsonContract.Parse(await response.Content.ReadAsStringAsync()));
		}
	}
}
