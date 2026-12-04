using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using GaiaProject.Core.Logic;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic;
using GaiaProject.Engine.Logic.Board.Map;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Board;
using GaiaProject.Engine.Model.Decisions;
using GaiaProject.Engine.Model.Players;
using Microsoft.Extensions.Logging.Abstractions;
using Newtonsoft.Json.Linq;
using Server.Test.Fakes;
using Xunit;

namespace Server.Test
{
	/// <summary>
	/// The standard tech tiles and federation tokens on the spaceships through the routes (LF p.6, p.10, p.15): what the
	/// ships' view shows, the tile choice and the federation that offer the pieces of the ships the player has a shuttle on
	/// (and the engine accepts them when posted), the mine a piece gives offered with the way to give it up, and nothing new
	/// in a game without ship pieces. The Lost Fleet game is created as ExploreSpaceshipTests creates it, from the robot's
	/// setup lost-fleet-2p.json, which names the pieces: the Twilight the token 48 (ShipTechnologyTile), the T F Mars the
	/// tile 10 (ImmediateMineWith2Steps) and the token 50 (ShipMineWith3Steps), the Eclipse the tile 11 (PassiveRange1) and
	/// the token 49 (ShipMineAnyRange). It is then arranged in storage.
	/// </summary>
	public class ShipPiecesTests : IAsyncLifetime
	{
		private const string Games = "api/GaiaProject";
		private const StandardTechnologyTileType MineTile = StandardTechnologyTileType.ImmediateMineWith2Steps;
		private const StandardTechnologyTileType RangeTile = StandardTechnologyTileType.PassiveRange1;
		private const FederationTokenType AnyRangeToken = FederationTokenType.ShipMineAnyRange;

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
			var setup = File.ReadAllText(Path.Combine(DictatedSetupTests.RepositoryRoot(), "scripts", "fixtures", "setups", "lost-fleet-2p.json")).Trim();
			var command = $$$"""{"playerIds":["{{{invited}}}"],"options":{"factionSelectionMode":0,"turnOrderSelectionMode":0,"auction":false,"rotateSectorsInSetup":false,"mapShape":1,"startingVPs":10,"gameName":"ships","expansion":1},"setup":{{{setup}}}}""";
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
			active = started.ActivePlayer.Id;
			other = started.Players.Single(p => p.Id != active).Id;
		}

		public Task DisposeAsync()
		{
			server.Dispose();
			return Task.CompletedTask;
		}

		[Fact]
		public async Task TheShipsShowTheirStackAndTheirToken()
		{
			var ships = Ships(await View(server));

			// LF p.6: the Twilight has no place for a stack (its right side holds the artifacts)
			var twilight = ShownShip(ships, Spaceship.Twilight);
			Assert.Equal((int)FederationTokenType.ShipTechnologyTile, (int)twilight["federationToken"]!);
			Assert.False(twilight.ContainsKey("techTiles"));
			var tfMars = ShownShip(ships, Spaceship.TFMars);
			Assert.Equal(((int)MineTile, 4, 4), Stack(tfMars));
			Assert.Equal((int)FederationTokenType.ShipMineWith3Steps, (int)tfMars["federationToken"]!);
			var eclipse = ShownShip(ships, Spaceship.Eclipse);
			Assert.Equal(((int)RangeTile, 4, 4), Stack(eclipse));
			Assert.Equal((int)AnyRangeToken, (int)eclipse["federationToken"]!);

			// A token taken leaves the ship
			await Arrange(server.GameData, (game, _) => Ship(game, Spaceship.Eclipse).FederationToken = null);
			Assert.False(ShownShip(Ships(await View(server)), Spaceship.Eclipse).ContainsKey("federationToken"));
		}

		[Fact]
		public async Task AShipsTileIsOfferedWithAShuttleThereAndAcceptedWhenPosted()
		{
			await Arrange(server.GameData, (_, player) => PendATileChoice(player));
			var withoutAShuttle = ClickableStandardTiles(await ActivePlayer(server));
			Assert.NotEmpty(withoutAShuttle);
			Assert.DoesNotContain((int)RangeTile, withoutAShuttle);
			Assert.DoesNotContain((int)MineTile, withoutAShuttle);

			await Arrange(server.GameData, (game, _) => PutAShuttle(game, Spaceship.Eclipse, active));
			var tiles = ClickableStandardTiles(await ActivePlayer(server));
			// LF p.10: the tile of the ship the player has a shuttle on, after the research board's; not the T F Mars' one
			Assert.Equal(withoutAShuttle.Append((int)RangeTile), tiles);
			Assert.DoesNotContain((int)MineTile, tiles);
			Assert.Equal(1, PlayerState(await View(server), active)["navigationRange"]!.Value<int>());

			await Play(server, ChooseTile(RangeTile), handled: true);

			var view = await View(server);
			var state = PlayerState(view, active);
			Assert.Contains(state["technologyTiles"]!, t => (int)t["id"]! == (int)RangeTile);
			// LF p.15: the basic range grows by 1
			Assert.Equal(2, state["navigationRange"]!.Value<int>());
			Assert.Equal(((int)RangeTile, 4, 3), Stack(ShownShip(Ships(view), Spaceship.Eclipse)));
			// LF p.10: then a research step in an area of the player's choice
			var game = await server.GameData.GetGame(gameId);
			var expected = game.GetPlayer(active).State.ResearchAdvancements
				.Where(adv => ResearchUtils.CanPlayerAdvanceToLevel(adv.Steps + 1, adv.Track, active, game).can)
				.Select(adv => (int)adv.Track)
				.OrderBy(t => t)
				.ToList();
			Assert.Equal(6, expected.Count);
			var decision = view["activePlayer"]!["pendingDecision"]!;
			Assert.Equal((int)PendingDecisionType.FreeTechnologyStep, (int)decision["type"]!);
			Assert.Equal(expected, decision["interactionState"]!["clickableResearchTracks"]!.Select(t => (int)t["track"]!).OrderBy(t => t));
		}

		[Fact]
		public async Task TheGivenMineIsOfferedWithItsWayOut()
		{
			await Arrange(server.GameData, (game, player) =>
			{
				PutAShuttle(game, Spaceship.TFMars, active);
				PendATileChoice(player);
			});
			await Play(server, ChooseTile(MineTile), handled: true);
			await Play(server, $$"""{"Type":{{(int)ActionType.ResearchTechnology}},"Track":{{(int)ResearchTrackType.Economy}}}""", handled: true);

			var activePlayer = await ActivePlayer(server);
			Assert.Equal(new[] { ActionType.ColonizePlanet, ActionType.PassTurn, ActionType.Conversions }, Types(activePlayer));
			// The robot finds actions by their text: giving up must not read as the end of the turn
			Assert.Equal("Give up the mine", (string)Offered(activePlayer, ActionType.PassTurn)!["description"]!);
			var hexes = Hexes(Offered(activePlayer, ActionType.ColonizePlanet)!);
			Assert.NotEmpty(hexes);
			var due = await server.GameData.GetGame(gameId);
			// The author's call 2: a mine after free terraforming steps goes neither on asteroids nor on a Gaia planet
			Assert.All(hexes, id => Assert.NotEqual(PlanetType.Asteroids, Hex(due, id).PlanetType));
			Assert.All(hexes, id => Assert.NotEqual(PlanetType.Gaia, Hex(due, id).ActualPlanetType));

			// The author's call 1: ending the turn gives the mine up
			using (var onACopy = new SnapshotServer(server.GameData, UserData()))
			{
				await Play(onACopy, $$"""{"Type":{{(int)ActionType.PassTurn}}}""", handled: true);
				var after = await onACopy.GameData.GetGame(gameId);
				Assert.Equal(other, after.ActivePlayerId);
				Assert.Null(after.GetPlayer(active).State.OwedMine);
			}

			// A hex may be offered that the player pays only after conversions: given what pays every one outright, each is
			// accepted
			var paid = new InMemoryGameData();
			paid.CopyFrom(server.GameData);
			await Arrange(paid, (_, player) => (player.State.Resources.Ores, player.State.Resources.Qic) = (9, 4));
			foreach (var hexId in hexes)
			{
				await Accepted(paid, new ColonizePlanetAction { TargetHexId = hexId }, $"the tile's mine on {hexId}");
			}

			// Nothing to pay with, and every planet in range 3 steps away: no planet is offered, giving up is
			var poor = new InMemoryGameData();
			poor.CopyFrom(server.GameData);
			await Arrange(poor, (game, player) =>
			{
				var resources = player.State.Resources;
				(resources.Ores, resources.Qic, resources.Knowledge, resources.Credits) = (0, 0, 0, 0);
				(resources.Power.Bowl2, resources.Power.Bowl3) = (0, 0);
				var threeSteps = Enum.GetValues<PlanetType>().Where(t => t <= PlanetType.Ice).First(t =>
				{
					TerraformationUtils.GetActualTerraformationCost(player, t, out var steps);
					return steps == 3;
				});
				foreach (var (hex, _) in new MapService(game.BoardState.Map).GetHexesColonizableBy(player)
					.Where(o => o.hex.PlanetType <= PlanetType.Ice || o.hex.PlanetType == PlanetType.Protoplanet))
				{
					hex.PlanetType = threeSteps;
				}
			});
			using (var onACopy = new SnapshotServer(poor, UserData()))
			{
				Assert.Equal(new[] { ActionType.PassTurn, ActionType.Conversions }, Types(await ActivePlayer(onACopy)));
			}

			// No mine left: the engine refuses the mine, so no planet is offered
			var noMine = new InMemoryGameData();
			noMine.CopyFrom(server.GameData);
			await Arrange(noMine, (_, player) =>
			{
				MakeRich(player);
				player.State.Buildings.Mines = 8;
			});
			using (var onACopy = new SnapshotServer(noMine, UserData()))
			{
				Assert.Equal(new[] { ActionType.PassTurn, ActionType.Conversions }, Types(await ActivePlayer(onACopy)));
			}
		}

		[Fact]
		public async Task AShipsTokenIsOfferedAtAFederationAndItsMineReachesTheWholeMap()
		{
			await Arrange(server.GameData, (game, player) =>
			{
				ArrangeAFederation(game, player);
				PutAShuttle(game, Spaceship.Eclipse, active);
			});
			var info = FormFederationInfo(await ActivePlayer(server));
			Assert.NotNull(info);
			Assert.Equal(new[] { (int)AnyRangeToken }, info!["ShipTokens"]!.Select(t => (int)t));

			await Play(server, FormFederation(info, AnyRangeToken), handled: true);
			Assert.False(ShownShip(Ships(await View(server)), Spaceship.Eclipse).ContainsKey("federationToken"));

			// What pays every planet outright: 9 ore for a protoplanet's 3 steps, 1 Q.I.C. for a Gaia planet, a Gaiaformer for
			// asteroids
			await Arrange(server.GameData, (_, player) =>
			{
				(player.State.Resources.Ores, player.State.Resources.Qic) = (9, 1);
				var gaiaformer = player.State.Gaiaformers.OrderBy(gf => gf.Id).First();
				(gaiaformer.Unlocked, gaiaformer.Available) = (true, true);
			});
			var activePlayer = await ActivePlayer(server);
			Assert.Equal(new[] { ActionType.ColonizePlanet, ActionType.PassTurn, ActionType.Conversions }, Types(activePlayer));
			var colonize = Offered(activePlayer, ActionType.ColonizePlanet)!;
			// LF p.15: limitless range, so no Q.I.C. is ever asked for it. The server writes nulls: the count is null, not 0
			Assert.All(colonize["interactionState"]!["clickableHexes"]!, h => Assert.Equal(JTokenType.Null, h["requiredQics"]!.Type));
			var hexes = Hexes(colonize);
			var game = await server.GameData.GetGame(gameId);
			var player = game.GetPlayer(active);
			var inReach = new MapService(game.BoardState.Map).GetHexesColonizableBy(player).Select(o => o.hex.Id).ToHashSet();
			Assert.Contains(hexes, id => !inReach.Contains(id));
			Assert.Contains(hexes, id => Hex(game, id).PlanetType == PlanetType.Protoplanet);
			Assert.Contains(hexes, id => Hex(game, id).PlanetType == PlanetType.Gaia);
			Assert.Contains(hexes, id => Hex(game, id).PlanetType == PlanetType.Asteroids);
			foreach (var hexId in hexes)
			{
				await Accepted(server.GameData, new ColonizePlanetAction { TargetHexId = hexId }, $"the token's mine on {hexId}");
			}
		}

		[Fact]
		public async Task FormingAFederationIsOfferedWhileOnlyAShipsTokenIsLeft()
		{
			await Arrange(server.GameData, (game, player) =>
			{
				ArrangeAFederation(game, player);
				game.BoardState.Federations.Tokens.ForEach(pile => pile.Remaining = 0);
			});
			Assert.Null(FormFederationInfo(await ActivePlayer(server)));

			await Arrange(server.GameData, (game, _) => PutAShuttle(game, Spaceship.Eclipse, active));
			var info = FormFederationInfo(await ActivePlayer(server));
			Assert.NotNull(info);
			Assert.Equal(new[] { (int)AnyRangeToken }, info!["ShipTokens"]!.Select(t => (int)t));
			await Play(server, FormFederation(info, AnyRangeToken), handled: true);
		}

		[Fact]
		public async Task TheMineTileIsNotOfferedToTheItarsInTheGaiaPhase()
		{
			await Arrange(server.GameData, (game, player) =>
			{
				PutAShuttle(game, Spaceship.TFMars, active);
				PendATileChoice(player);
			});
			Assert.Contains((int)MineTile, ClickableStandardTiles(await ActivePlayer(server)));

			// The author's call 4: the tile the Itars' institute buys in the Gaia phase (RB p.21) is not the mine tile, whose
			// mine is built in an action
			await Arrange(server.GameData, (game, player) =>
			{
				player.RaceId = Race.Itars;
				game.Rounds.SubPhase = RoundSubPhase.GaiaDecisions;
			});
			var tiles = ClickableStandardTiles(await ActivePlayer(server));
			Assert.NotEmpty(tiles);
			Assert.DoesNotContain((int)MineTile, tiles);
		}

		[Fact]
		public async Task NothingNewWithoutShipPieces()
		{
			var keys = new HashSet<string>();
			foreach (var name in new[] { "opening-2p", "opening-solo-lost-fleet" })
			{
				var recording = Recording.Load(name);
				await SnapshotServer.Replay(recording, async (on, index, _) =>
				{
					if (index != recording.Lines.Count - 1)
					{
						return;
					}
					foreach (var viewer in recording.Players)
					{
						using var response = await on.Send(HttpMethod.Get, $"{Games}/Game/{recording.GameId}", viewer);
						var body = await response.Content.ReadAsStringAsync();
						Assert.True(response.StatusCode == HttpStatusCode.OK, $"{name}: {body}");
						Keys(JsonContract.Parse(body), keys);
					}
				});
			}

			// This class's game as a game set up before the pieces, with a federation to form and a shuttle on the Eclipse
			await Arrange(server.GameData, (game, player) =>
			{
				foreach (var ship in game.BoardState.LostFleet!.Ships)
				{
					(ship.TechTiles, ship.FederationToken) = (null, null);
				}
				ArrangeAFederation(game, player);
				PutAShuttle(game, Spaceship.Eclipse, active);
				PutAShuttle(game, Spaceship.TFMars, active);
			});
			var view = await View(server);
			Assert.NotNull(FormFederationInfo(view["activePlayer"]!));
			Keys(view, keys);
			Assert.DoesNotContain("techTiles", keys);
			Assert.DoesNotContain("federationToken", keys);
			Assert.DoesNotContain("ShipTokens", keys);

			await Arrange(server.GameData, (_, player) => PendATileChoice(player));
			var tiles = ClickableStandardTiles(await ActivePlayer(server));
			Assert.NotEmpty(tiles);
			Assert.All(tiles, t => Assert.InRange(t, 0, 8));
		}

		private InMemoryUserData UserData() => new((JArray)users.Created["players"]!);

		private static GameManager Manager(InMemoryGameData data) =>
			new(NullLogger<GameManager>.Instance, data, new UserManager(new InMemoryUserData()));

		/// <summary>The player must choose a tech tile, as after an upgrade to a research lab.</summary>
		private static void PendATileChoice(PlayerInGame player)
		{
			player.Actions.HasPerformedMainAction = true;
			player.Actions.MustTakeDecision(new ChooseTechnologyTileDecision().ForPlayer(player.Id));
		}

		private static void MakeRich(PlayerInGame player)
		{
			var resources = player.State.Resources;
			(resources.Ores, resources.Credits, resources.Knowledge, resources.Qic) = (15, 30, 15, 5);
		}

		/// <summary>
		/// As FederationViewsTests arranges it: the player's buildings and federations replaced by a planetary institute and a
		/// trading station side by side and a trading station one space from both, power tokens 4/0/0.
		/// </summary>
		private static void ArrangeAFederation(GaiaProjectGame game, PlayerInGame player)
		{
			foreach (var hex in game.BoardState.Map.Hexes)
			{
				hex.Buildings.RemoveAll(b => b.PlayerId == player.Id);
			}
			var buildings = player.State.Buildings;
			buildings.Mines = 0;
			buildings.TradingStations = 1 + 1;
			buildings.PlanetaryInstitute = true;
			buildings.Satellites = 0;
			player.State.Federations.Clear();
			var power = player.State.Resources.Power;
			(power.Bowl1, power.Bowl2, power.Bowl3) = (4, 0, 0);

			var map = new MapService(game.BoardState.Map);
			var free = game.BoardState.Map.Hexes.Where(h => h.PlanetType <= PlanetType.Ice && h.Buildings.Count == 0).ToList();
			var neighbours = game.BoardState.Map.Hexes.ToDictionary(h => h.Id, h => map.GetAdjacentHexes(h).Select(a => a.Id).ToHashSet());
			var spot = (
				from x in free
				from y in free.Where(y => neighbours[x.Id].Contains(y.Id))
				from space in game.BoardState.Map.Hexes.Where(s => s.PlanetType == null && s.Spaceship == null && neighbours[s.Id].Contains(x.Id) && neighbours[s.Id].Contains(y.Id))
				from z in free.Where(z => neighbours[space.Id].Contains(z.Id) && z.Id != x.Id && z.Id != y.Id && !neighbours[x.Id].Contains(z.Id) && !neighbours[y.Id].Contains(z.Id))
				select (x, y, z)).First();
			Place(spot.x, player, BuildingType.PlanetaryInstitute);
			Place(spot.y, player, BuildingType.TradingStation);
			Place(spot.z, player, BuildingType.TradingStation);
		}

		private static void Place(Hex hex, PlayerInGame owner, BuildingType type)
		{
			hex.Buildings.Add(Building.Factory.Create(type, owner, hex.Id, hex.PlanetType));
		}

		private static ShipState Ship(GaiaProjectGame game, Spaceship ship) => game.BoardState.LostFleet!.Ships.Single(s => s.Id == ship);

		private static void PutAShuttle(GaiaProjectGame game, Spaceship ship, string playerId)
		{
			var state = Ship(game, ship);
			state.Shuttles.Add(new ShuttleOnShip { PlayerId = playerId, Space = LostFleetRules.LowestFreeSpace(state) });
		}

		private static Hex Hex(GaiaProjectGame game, string id) => game.BoardState.Map.Hexes.Single(h => h.Id == id);

		/// <summary>Changes the stored game and the stored state of the active player.</summary>
		private async Task Arrange(InMemoryGameData data, Action<GaiaProjectGame, PlayerInGame> change)
		{
			var game = await data.GetGame(gameId);
			change(game, game.GetPlayer(active));
			await data.SaveGame(game);
		}

		/// <summary>The engine accepts the move of the active player, played on a copy of the stored game.</summary>
		private async Task Accepted(InMemoryGameData data, PlayerAction action, string context)
		{
			var copy = new InMemoryGameData();
			copy.CopyFrom(data);
			action.PlayerId = active;
			var result = await Manager(copy).HandleAction(gameId, action);
			Assert.True(result.Handled, $"{context}: {result.ErrorMessage}");
		}

		private static string ChooseTile(StandardTechnologyTileType tile) =>
			$$"""{"Type":{{(int)ActionType.ChooseTechnologyTile}},"TileId":{{(int)tile}},"Advanced":false}""";

		/// <summary>The first suggestion with this token, as the website posts it.</summary>
		private static object FormFederation(JObject info, FederationTokenType token)
		{
			var suggestion = info["Suggestions"]!.First();
			return new
			{
				Type = (int)ActionType.FormFederation,
				SelectedBuildings = suggestion["Buildings"]!.Select(b => (string)b!).ToArray(),
				SelectedSatellites = suggestion["Satellites"]!.Select(s => (string)s!).ToArray(),
				SelectedFederationToken = (int)token,
			};
		}

		private static JToken? Offered(JToken activePlayer, ActionType type) =>
			((JArray)activePlayer["availableActions"]!).SingleOrDefault(a => (int)a["type"]! == (int)type);

		private static List<ActionType> Types(JToken activePlayer) =>
			((JArray)activePlayer["availableActions"]!).Select(a => (ActionType)(int)a["type"]!).ToList();

		private static List<string> Hexes(JToken action) =>
			action["interactionState"]!["clickableHexes"]!.Select(h => (string)h["id"]!).ToList();

		/// <summary>The FormFederation action's additionalData parsed; null when it is not offered.</summary>
		private static JObject? FormFederationInfo(JToken activePlayer) =>
			Offered(activePlayer, ActionType.FormFederation) is { } action ? JObject.Parse((string)action["additionalData"]!) : null;

		private static List<int> ClickableStandardTiles(JToken activePlayer)
		{
			var decision = activePlayer["pendingDecision"]!;
			Assert.Equal((int)PendingDecisionType.ChooseTechnologyTile, (int)decision["type"]!);
			return decision["interactionState"]!["clickableStandardTiles"]!.Select(t => (int)t).ToList();
		}

		private static JArray Ships(JToken view) => (JArray)view["boardState"]!["ships"]!;

		private static JObject ShownShip(JArray ships, Spaceship ship) => (JObject)ships.Single(s => (int)s["id"]! == (int)ship);

		private static (int type, int total, int remaining) Stack(JObject ship)
		{
			var stack = ship["techTiles"]!;
			return ((int)stack["type"]!, (int)stack["total"]!, (int)stack["remaining"]!);
		}

		private static JToken PlayerState(JToken view, string playerId) =>
			((JArray)view["players"]!).Single(p => (string)p["id"]! == playerId)["state"]!;

		/// <summary>Every key of the view, those of the actions' additionalData (JSON in a string) included.</summary>
		private static void Keys(JToken token, HashSet<string> keys)
		{
			foreach (var property in ((JContainer)token).Descendants().OfType<JProperty>())
			{
				keys.Add(property.Name);
				if (property.Name == "additionalData" && property.Value.Type == JTokenType.String && ((string)property.Value!).StartsWith('{'))
				{
					Keys(JObject.Parse((string)property.Value!), keys);
				}
			}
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

		private async Task Play(SnapshotServer on, object action, bool handled)
		{
			using var response = await on.Send(HttpMethod.Post, $"{Games}/Action/{gameId}", active, action);
			var body = await response.Content.ReadAsStringAsync();
			Assert.True(response.StatusCode == HttpStatusCode.OK && (bool)JsonContract.Parse(body)["handled"]! == handled,
				$"{action}: {(int)response.StatusCode} {body}, expected handled {handled}");
		}
	}
}
