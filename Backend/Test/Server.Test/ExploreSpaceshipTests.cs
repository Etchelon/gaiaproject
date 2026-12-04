using System;
using System.Collections.Generic;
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
	/// Exploring a spaceship through the routes: what the view offers (the ships in reach, with the Q.I.C. their range needs,
	/// and the cost of the player's Exploration board), the posted action read and played, and nothing new in a base game.
	/// The Lost Fleet game is created with the browser robot's setup, scripts/fixtures/setups/lost-fleet-2p.json, then set up
	/// with each player's first planet of their home type and the first free booster, and arranged in storage.
	/// </summary>
	public class ExploreSpaceshipTests : IAsyncLifetime
	{
		private const string Games = "api/GaiaProject";

		private readonly Recording users = Recording.Load("opening-2p");
		private SnapshotServer server = null!;
		private string creator = null!;
		private string gameId = null!;
		/// <summary>The first player of round 1, who owes the turn's action.</summary>
		private string active = null!;

		public async Task InitializeAsync()
		{
			server = new SnapshotServer(new InMemoryGameData(), UserData());
			var (first, other) = GamesTests.CreatorAndOther(users);
			creator = first;
			var setup = File.ReadAllText(Path.Combine(DictatedSetupTests.RepositoryRoot(), "scripts", "fixtures", "setups", "lost-fleet-2p.json")).Trim();
			var command = $$$"""{"playerIds":["{{{other}}}"],"options":{"factionSelectionMode":0,"turnOrderSelectionMode":0,"auction":false,"rotateSectorsInSetup":false,"mapShape":1,"startingVPs":10,"gameName":"ships","expansion":1},"setup":{{{setup}}}}""";
			using var created = await server.Send(HttpMethod.Post, $"{Games}/CreateGame", creator, command);
			var body = await created.Content.ReadAsStringAsync();
			Assert.True(created.StatusCode == HttpStatusCode.OK, $"CreateGame: {(int)created.StatusCode} {body}");
			gameId = (string)JsonContract.Parse(body)["id"]!;

			var manager = Manager(server.GameData);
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
			Assert.NotNull(started.BoardState.LostFleet);
			active = started.ActivePlayer.Id;
		}

		public Task DisposeAsync()
		{
			server.Dispose();
			return Task.CompletedTask;
		}

		[Fact]
		public async Task AShipInReachIsOfferedWithItsCostAndAcceptedWhenPosted()
		{
			// Enough Q.I.C. to reach farther than the plain range
			await Arrange(state => state.Resources.Qic = 3);
			var game = await server.GameData.GetGame(gameId);
			var player = game.GetPlayer(active);
			Assert.Equal(5, LostFleetRules.ExplorationCost(player.RaceId!.Value).Points);
			var inReach = new MapService(game.BoardState.Map).GetHexesReachableBy(player)
				.Where(o => o.hex.Spaceship != null)
				.Select(o => (o.hex.Id, o.requiredQics))
				.OrderBy(o => o.Id)
				.ToList();
			Assert.NotEmpty(inReach);

			var explore = Offered(await ActivePlayer(server), ActionType.ExploreSpaceship);
			Assert.NotNull(explore);
			Assert.Equal("Explore", (string)explore!["description"]!);
			Assert.Equal("5 VP", (string)explore["interactionState"]!["exploreCost"]!);
			var offered = explore["interactionState"]!["clickableHexes"]!
				.Select(h => ((string)h["id"]!, (int?)h["requiredQics"] ?? 0))
				.OrderBy(o => o.Item1)
				.ToList();
			Assert.Equal(inReach, offered);
			// One ship at least is reached only with Q.I.C., so that paying them is seen below
			Assert.Contains(offered, o => o.Item2 > 0);

			var (pointsBefore, shuttlesBefore) = PointsAndShuttles(await View(server), active);
			foreach (var (hexId, requiredQics) in offered)
			{
				var ship = game.BoardState.Map.Hexes.Single(h => h.Id == hexId).Spaceship!.Value;
				var copy = new InMemoryGameData();
				copy.CopyFrom(server.GameData);
				using var onACopy = new SnapshotServer(copy, UserData());

				await Play(onACopy, active, Explore(ship), handled: true);

				var view = await View(onACopy);
				var shown = ((JArray)view["boardState"]!["ships"]!).Single(s => (int)s["id"]! == (int)ship);
				var shuttle = ((JArray)shown["shuttles"]!).Single();
				Assert.Equal((active, 1), ((string)shuttle["playerId"]!, (int)shuttle["space"]!));
				Assert.Equal((pointsBefore - 5, shuttlesBefore - 1), PointsAndShuttles(view, active));
				Assert.Equal(3 - requiredQics, (await onACopy.GameData.GetGame(gameId)).GetPlayer(active).State.Resources.Qic);
			}
		}

		[Fact]
		public async Task NothingIsOfferedWithoutAShuttleOrWithoutTheVictoryPoints()
		{
			await Arrange(state => state.Resources.Qic = 3);
			Assert.NotNull(Offered(await ActivePlayer(server), ActionType.ExploreSpaceship));

			// 4 VP: the author's call, points cannot go below 0
			await Arrange(state => state.Points = 4);
			Assert.Null(Offered(await ActivePlayer(server), ActionType.ExploreSpaceship));

			// Both shuttles of a 2-player game already on ships, 10 VP back
			await Arrange(state => state.Points = 10);
			var game = await server.GameData.GetGame(gameId);
			foreach (var ship in game.BoardState.LostFleet!.Ships.Take(2))
			{
				ship.Shuttles.Add(new ShuttleOnShip { PlayerId = active, Space = 1 });
			}
			await server.GameData.SaveGame(game);
			var arranged = await server.GameData.GetGame(gameId);
			Assert.Equal(0, LostFleetRules.ShuttlesLeft(arranged, arranged.GetPlayer(active)));
			Assert.Null(Offered(await ActivePlayer(server), ActionType.ExploreSpaceship));
		}

		[Fact]
		public async Task ABaseGameIsNeverOfferedExploringAndRefusesIt()
		{
			// The recorded base game full-2p-b after line 20: the Nevlas owe the turn's action
			var recording = Recording.Load("full-2p-b");
			var gameData = new InMemoryGameData();
			gameData.Add(recording.GameId, await MandatedColonizeTests.DocumentAfter(recording, "line 20"), (string)recording.Created["initialStateDocument"]!);
			using var baseServer = new SnapshotServer(gameData, new InMemoryUserData((JArray)recording.Created["players"]!));
			var nevlas = recording.Players[1];
			var before = GameDocumentSerializer.ToJson(await gameData.GetGame(recording.GameId));

			using (var response = await baseServer.Send(HttpMethod.Get, $"{Games}/Game/{recording.GameId}", nevlas))
			{
				var body = await response.Content.ReadAsStringAsync();
				Assert.True(response.StatusCode == HttpStatusCode.OK, body);
				var activePlayer = JsonContract.Parse(body)["activePlayer"]!;
				Assert.Equal(nevlas, (string)activePlayer["id"]!);
				Assert.NotEmpty((JArray)activePlayer["availableActions"]!);
				Assert.Null(Offered(activePlayer, ActionType.ExploreSpaceship));
				Assert.DoesNotContain("exploreCost", body, StringComparison.Ordinal);
			}

			using (var response = await baseServer.Send(HttpMethod.Post, $"{Games}/Action/{recording.GameId}", nevlas, Explore(Spaceship.Eclipse)))
			{
				var body = await response.Content.ReadAsStringAsync();
				Assert.True(response.StatusCode == HttpStatusCode.OK, body);
				var answer = JsonContract.Parse(body);
				Assert.False((bool)answer["handled"]!);
				Assert.Contains("not part of this game", (string)answer["errorMessage"]!);
			}
			Assert.Equal(before, GameDocumentSerializer.ToJson(await gameData.GetGame(recording.GameId)));
		}

		[Fact]
		public async Task AfterTheRangeBoosterExploringIsAmongTheMovesLeft()
		{
			await Arrange(state => state.RoundBooster = new RoundBooster { Id = RoundBoosterType.BoostRangeGainPower, Used = false });
			Assert.NotNull(Offered(await ActivePlayer(server), ActionType.UseRoundBooster));

			await Play(server, active, $$"""{"Type":{{(int)ActionType.UseRoundBooster}}}""", handled: true);

			var activePlayer = await ActivePlayer(server);
			var types = ((JArray)activePlayer["availableActions"]!).Select(a => (ActionType)(int)a["type"]!).ToList();
			Assert.Contains(ActionType.ColonizePlanet, types);
			Assert.Contains(ActionType.ExploreSpaceship, types);
			var explore = Offered(activePlayer, ActionType.ExploreSpaceship)!;
			Assert.Equal("should explore a spaceship", (string)explore["description"]!);
			Assert.Equal("5 VP", (string)explore["interactionState"]!["exploreCost"]!);
			// With the +3 range every offered ship is reached without Q.I.C.
			var offered = explore["interactionState"]!["clickableHexes"]!.ToList();
			Assert.NotEmpty(offered);
			Assert.All(offered, h => Assert.Equal(0, (int?)h["requiredQics"] ?? 0));

			var ship = (await server.GameData.GetGame(gameId)).BoardState.Map.Hexes.Single(h => h.Id == (string)offered[0]["id"]!).Spaceship!.Value;
			await Play(server, active, Explore(ship), handled: true);
		}

		[Fact]
		public async Task TheRangeBoosterIsOfferedWhenItsRangeReachesAShip()
		{
			// LF p.9: a special action that increases the range counts for exploring. Nothing else can use the booster here:
			// no resources to pay for a planet with, nothing to convert, no Gaiaformer; 10 VP and a power token to explore with
			var game = await server.GameData.GetGame(gameId);
			var mapService = new MapService(game.BoardState.Map);
			int ShipDistance(Hex hex) => Enumerable.Range(1, 12).First(n => mapService.FindHexesWithinDistance(hex, n).Any(h => h.Spaceship != null));
			var freePlanets = game.BoardState.Map.Hexes.Where(h => h.PlanetType.HasValue && !h.Buildings.Any()).ToList();
			var fourFromAShip = freePlanets.First(h => ShipDistance(h) == 4).Id;
			var outOfReach = freePlanets.First(h => ShipDistance(h) > 4).Id;

			await ArrangeTheRangeBooster(fourFromAShip);
			var activePlayer = await ActivePlayer(server);
			Assert.Null(Offered(activePlayer, ActionType.ExploreSpaceship));
			Assert.NotNull(Offered(activePlayer, ActionType.UseRoundBooster));

			await ArrangeTheRangeBooster(outOfReach);
			Assert.Null(Offered(await ActivePlayer(server), ActionType.UseRoundBooster));
		}

		[Fact]
		public async Task ARollbackFreesTheShuttleSpace()
		{
			await Arrange(state => state.Resources.Qic = 3);
			var game = await server.GameData.GetGame(gameId);
			var lastAction = game.Actions.Max(a => a.Id);
			var hexId = (string)Offered(await ActivePlayer(server), ActionType.ExploreSpaceship)!["interactionState"]!["clickableHexes"]![0]!["id"]!;
			var ship = game.BoardState.Map.Hexes.Single(h => h.Id == hexId).Spaceship!.Value;
			var (_, shuttlesBefore) = PointsAndShuttles(await View(server), active);
			await Play(server, active, Explore(ship), handled: true);
			Assert.Equal(shuttlesBefore - 1, PointsAndShuttles(await View(server), active).shuttlesLeft);

			using (var response = await server.Send(HttpMethod.Get, $"{Games}/RollbackGameAtAction/{gameId}?actionId={lastAction}", creator))
			{
				Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
			}

			var view = await View(server);
			var shown = ((JArray)view["boardState"]!["ships"]!).Single(s => (int)s["id"]! == (int)ship);
			Assert.Empty((JArray)shown["shuttles"]!);
			Assert.Equal(shuttlesBefore, PointsAndShuttles(view, active).shuttlesLeft);
		}

		private InMemoryUserData UserData() => new((JArray)users.Created["players"]!);

		private static GameManager Manager(InMemoryGameData data) =>
			new(NullLogger<GameManager>.Instance, data, new UserManager(new InMemoryUserData()));

		/// <summary>
		/// The active player's only structure a mine on the hex given, the range booster's action unused, range 1, 10 VP,
		/// 2 power tokens in area I and nothing else.
		/// </summary>
		private async Task ArrangeTheRangeBooster(string mineHexId)
		{
			var game = await server.GameData.GetGame(gameId);
			var player = game.GetPlayer(active);
			foreach (var hex in game.BoardState.Map.Hexes)
			{
				hex.Buildings.RemoveAll(b => b.PlayerId == active);
			}
			var mineHex = game.BoardState.Map.Hexes.Single(h => h.Id == mineHexId);
			mineHex.Buildings.Add(Building.Factory.Create(BuildingType.Mine, player, mineHex.Id, mineHex.PlanetType));
			var state = player.State;
			state.RoundBooster = new RoundBooster { Id = RoundBoosterType.BoostRangeGainPower, Used = false };
			state.Range = 1;
			state.Points = 10;
			state.Gaiaformers.Clear();
			state.Resources.Ores = 0;
			state.Resources.Credits = 0;
			state.Resources.Knowledge = 0;
			state.Resources.Qic = 0;
			state.Resources.Power = new PowerPools { Bowl1 = 2 };
			await server.GameData.SaveGame(game);
		}

		/// <summary>Changes the stored state of the active player.</summary>
		private async Task Arrange(System.Action<PlayerState> change)
		{
			var game = await server.GameData.GetGame(gameId);
			change(game.GetPlayer(active).State);
			await server.GameData.SaveGame(game);
		}

		private static string Explore(Spaceship ship) => $$"""{"Type":{{(int)ActionType.ExploreSpaceship}},"Ship":{{(int)ship}}}""";

		private static JToken? Offered(JToken activePlayer, ActionType type) =>
			((JArray)activePlayer["availableActions"]!).SingleOrDefault(a => (int)a["type"]! == (int)type);

		private static (int points, int shuttlesLeft) PointsAndShuttles(JToken view, string playerId)
		{
			var state = ((JArray)view["players"]!).Single(p => (string)p["id"]! == playerId)["state"]!;
			return ((int)state["points"]!, (int)state["shuttlesLeft"]!);
		}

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

		private async Task Play(SnapshotServer on, string asUser, string action, bool handled)
		{
			using var response = await on.Send(HttpMethod.Post, $"{Games}/Action/{gameId}", asUser, action);
			var body = await response.Content.ReadAsStringAsync();
			Assert.True(response.StatusCode == HttpStatusCode.OK && (bool)JsonContract.Parse(body)["handled"]! == handled,
				$"{action}: {(int)response.StatusCode} {body}, expected handled {handled}");
		}
	}
}
