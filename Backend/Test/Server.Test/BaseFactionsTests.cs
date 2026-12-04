using System;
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
using GaiaProject.Engine.Logic.ActionHandlers.Rounds;
using GaiaProject.Engine.Logic.Board.Map;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Board;
using GaiaProject.Server.Games.Views;
using Microsoft.Extensions.Logging.Abstractions;
using Newtonsoft.Json.Linq;
using Server.Test.Fakes;
using Xunit;

namespace Server.Test
{
	/// <summary>
	/// What The Lost Fleet changes for the base factions, through the routes (LF p.8, p.11): the Gleens' special action
	/// offered only when a mine, a Gaia project or an exploration could follow it, shown on their Exploration board and
	/// played; the side of the Lantids' adjustment tile shown to every viewer; the Xenos' exchange read from its number; and
	/// none of it in a base game. Each game is created as ShipActionTests creates its own (the robot's setups), with the
	/// seats in the order of the factions named, then arranged in storage.
	/// </summary>
	public class BaseFactionsTests : IAsyncLifetime
	{
		private const string Games = "api/GaiaProject";
		/// <summary>The board of the rule tests: the Eclipse on I5-0 is 1 space from 1-8, the Twilight on I1-0 3 from 2-10.</summary>
		private static readonly string[] GleensStartingHexes = { "1-8", "2-10" };

		private readonly Recording users = Recording.Load("opening-2p");
		private SnapshotServer server = null!;
		private string gameId = null!;
		/// <summary>The first player of round 1, who owes the turn's action.</summary>
		private string active = null!;
		private string[] players = null!;

		public Task InitializeAsync()
		{
			server = new SnapshotServer(new InMemoryGameData(), UserData());
			return Task.CompletedTask;
		}

		public Task DisposeAsync()
		{
			server.Dispose();
			return Task.CompletedTask;
		}

		[Fact]
		public async Task TheGleensActionIsOfferedShownAndPlayed()
		{
			await Start(new[] { Race.Gleens, Race.Lantids }, lostFleet: true);
			await Arrange(server.GameData, (_, player) =>
			{
				// The Gleens start with no Gaiaformer (RACE-GLEENS-01): no Gaia project can follow the action
				Assert.DoesNotContain(player.State.Gaiaformers, gf => gf.Unlocked);
				(player.State.Resources.Ores, player.State.Resources.Credits, player.State.Points) = (15, 30, 10);
			});

			var offer = Offered(await ActivePlayer(server), ActionType.GleensBoostRange);
			Assert.NotNull(offer);
			Assert.Equal("Gleens - +2 Range", (string)offer!["description"]!);
			Assert.True((bool)offer["interactionState"]!["canUseRaceAction"]!);
			var space = GleensState(await View(server))["raceActionSpace"]!;
			Assert.Equal(("race", (int)Race.Gleens, true), ((string)space["kind"]!, (int)space["type"]!, (bool)space["isAvailable"]!));

			await Play(server, GleensBoostRange, handled: true);

			var activePlayer = await ActivePlayer(server);
			var offered = ((JArray)activePlayer["availableActions"]!)
				.Select(a => ((ActionType)(int)a["type"]!, (string)a["description"]!))
				.OrderBy(a => a.Item1)
				.ToList();
			Assert.Equal(
				new[]
				{
					(ActionType.ColonizePlanet, "should colonize a planet"),
					(ActionType.Conversions, "Conversions"),
					(ActionType.ExploreSpaceship, "should explore a spaceship"),
				}.OrderBy(a => a.Item1),
				offered);
			var ships = Offered(activePlayer, ActionType.ExploreSpaceship)!["interactionState"]!["clickableHexes"]!.Select(h => (string)h["id"]!).ToList();
			Assert.Contains("I5-0", ships);
			var gleens = GleensState(await View(server));
			Assert.Equal(BaseFactionChanges.GleensRangeBonus, (int)gleens["rangeBoost"]!);
			Assert.False((bool)gleens["raceActionSpace"]!["isAvailable"]!);

			var planets = Offered(activePlayer, ActionType.ColonizePlanet)!["interactionState"]!["clickableHexes"]!.Select(h => (string)h["id"]!).ToList();
			Assert.NotEmpty(planets);
			foreach (var id in planets)
			{
				await Accepted(server.GameData, new ColonizePlanetAction { TargetHexId = id });
			}
			var game = await server.GameData.GetGame(gameId);
			foreach (var id in ships)
			{
				var ship = game.BoardState.Map.Hexes.Single(h => h.Id == id).Spaceship!.Value;
				await Accepted(server.GameData, new ExploreSpaceshipAction { Ship = ship });
			}
		}

		[Fact]
		public async Task TheGleensActionIsOfferedForAGaiaProjectOnlyTheBoostReaches()
		{
			await Start(new[] { Race.Gleens, Race.Lantids }, lostFleet: true);
			await Arrange(server.GameData, (game, player) =>
			{
				// No mine left and no shuttle left: only a Gaia project can follow the action
				player.State.Buildings.Mines = BuildingUtils.NumMines;
				PutAShuttle(game, Spaceship.Twilight, active);
				PutAShuttle(game, Spaceship.TFMars, active);
				Assert.Equal(0, LostFleetRules.ShuttlesLeft(game, player));
				var gaiaformer = player.State.Gaiaformers.OrderBy(gf => gf.Id).First();
				(gaiaformer.Unlocked, gaiaformer.Available) = (true, true);
				// The 6 tokens of a project with one Gaiaformer, all in area I, and no Q.I.C.: none can be made for the range
				player.State.Resources.Qic = 0;
				var power = player.State.Resources.Power;
				(power.Bowl1, power.Bowl2, power.Bowl3) = (6, 0, 0);
				Assert.True(GaiaformingUtils.CanStartGaiaProject(player, game));
				// The Transdim planet 2-17 is 2 spaces from 2-10: out of the Gleens' range of 1, in reach with 2 more
				Assert.Empty(GaiaformingUtils.TransdimPlanetsInReach(game, player));
				var boosted = player.Clone();
				boosted.State.RangeBoost = BaseFactionChanges.GleensRangeBonus;
				Assert.Contains(GaiaformingUtils.TransdimPlanetsInReach(game, boosted), o => o.hex.Id == "2-17");
			});

			Assert.NotNull(Offered(await ActivePlayer(server), ActionType.GleensBoostRange));

			await Play(server, GleensBoostRange, handled: true);

			var activePlayer = await ActivePlayer(server);
			// No colonize move either: the Gleens have no mine left to build
			Assert.Equal(
				new[] { ActionType.StartGaiaProject, ActionType.Conversions }.OrderBy(t => t),
				((JArray)activePlayer["availableActions"]!).Select(a => (ActionType)(int)a["type"]!).OrderBy(t => t));
			var planets = Offered(activePlayer, ActionType.StartGaiaProject)!["interactionState"]!["clickableHexes"]!.Select(h => (string)h["id"]!).ToList();
			Assert.Contains("2-17", planets);
			foreach (var id in planets)
			{
				await Accepted(server.GameData, new StartGaiaProjectAction { HexId = id });
			}
		}

		[Fact]
		public async Task TheGleensActionIsOfferedForAShipOnlyTheBoostReaches()
		{
			await Start(new[] { Race.Gleens, Race.Lantids }, lostFleet: true);
			await Arrange(server.GameData, OnlyTheTwilightCanFollow);

			Assert.NotNull(Offered(await ActivePlayer(server), ActionType.GleensBoostRange));

			await Play(server, GleensBoostRange, handled: true);

			var activePlayer = await ActivePlayer(server);
			Assert.Equal(
				new[] { ActionType.ExploreSpaceship, ActionType.Conversions }.OrderBy(t => t),
				((JArray)activePlayer["availableActions"]!).Select(a => (ActionType)(int)a["type"]!).OrderBy(t => t));
			var ships = Offered(activePlayer, ActionType.ExploreSpaceship)!["interactionState"]!["clickableHexes"]!.Select(h => (string)h["id"]!).ToList();
			Assert.Equal(new[] { "I1-0" }, ships);
			await Accepted(server.GameData, new ExploreSpaceshipAction { Ship = Spaceship.Twilight });
		}

		[Fact]
		public async Task AnOwedMineIsNotOfferedToAPlayerWithNoMineLeft()
		{
			await Start(new[] { Race.Gleens, Race.Lantids }, lostFleet: true);
			await Arrange(server.GameData, (game, player) =>
			{
				OnlyTheTwilightCanFollow(game, player);
				// The Desert planet 6outlined-15, the Gleens' home type, is 3 spaces from 1-8: in reach with the 2 more
				var boosted = player.Clone();
				boosted.State.RangeBoost = BaseFactionChanges.GleensRangeBonus;
				Assert.Contains(new MapService(game.BoardState.Map).GetHexesColonizableBy(boosted), o => o.hex.Id == "6outlined-15");
			});
			await Play(server, GleensBoostRange, handled: true);
			Assert.Contains(ActionType.ColonizePlanet, (await server.GameData.GetGame(gameId)).GetPlayer(active).Actions.PossibleActions);

			Assert.Null(Offered(await ActivePlayer(server), ActionType.ColonizePlanet));
			await Refused(server.GameData, new ColonizePlanetAction { TargetHexId = "6outlined-15" }, "no mines left");
		}

		/// <summary>
		/// No mine left, no Gaiaformer, no Q.I.C. and the power tokens all in area I (none to be made for the range), a shuttle
		/// already on the Eclipse (1 space from 1-8): the only move that can follow the Gleens' action is the exploration of the
		/// Twilight, 3 spaces from 2-10, out of their range of 1 and in reach with 2 more.
		/// </summary>
		private void OnlyTheTwilightCanFollow(GaiaProjectGame game, PlayerInGame player)
		{
			player.State.Buildings.Mines = BuildingUtils.NumMines;
			Assert.DoesNotContain(player.State.Gaiaformers, gf => gf.Unlocked);
			player.State.Resources.Qic = 0;
			var power = player.State.Resources.Power;
			(power.Bowl1, power.Bowl2, power.Bowl3) = (6, 0, 0);
			PutAShuttle(game, Spaceship.Eclipse, active);
			Assert.Empty(ExploreSpaceshipActionHandler.ExplorableShips(game, player));
			var boosted = player.Clone();
			boosted.State.RangeBoost = BaseFactionChanges.GleensRangeBonus;
			Assert.Equal(new[] { "I1-0" }, ExploreSpaceshipActionHandler.ExplorableShips(game, boosted).Select(o => o.hex.Id));
		}

		[Fact]
		public async Task TheGleensActionIsNotOfferedWhenNothingCouldFollow()
		{
			await Start(new[] { Race.Gleens, Race.Lantids }, lostFleet: true);
			await Arrange(server.GameData, (game, player) =>
			{
				player.State.Buildings.Mines = BuildingUtils.NumMines;
				foreach (var gaiaformer in player.State.Gaiaformers)
				{
					(gaiaformer.Unlocked, gaiaformer.Available) = (false, false);
				}
				PutAShuttle(game, Spaceship.Twilight, active);
				PutAShuttle(game, Spaceship.TFMars, active);
				Assert.Equal(0, LostFleetRules.ShuttlesLeft(game, player));
			});

			var activePlayer = await ActivePlayer(server);
			Assert.NotEmpty((JArray)activePlayer["availableActions"]!);
			Assert.Null(Offered(activePlayer, ActionType.GleensBoostRange));
			Assert.True((bool)GleensState(await View(server))["raceActionSpace"]!["isAvailable"]!);
		}

		[Fact]
		public async Task TheGleensActionIsNotOfferedForAGaiaformerWithNoTransdimPlanetInReach()
		{
			await Start(new[] { Race.Gleens, Race.Lantids }, lostFleet: true);
			await Arrange(server.GameData, (game, player) =>
			{
				player.State.Buildings.Mines = BuildingUtils.NumMines;
				var gaiaformer = player.State.Gaiaformers.OrderBy(gf => gf.Id).First();
				(gaiaformer.Unlocked, gaiaformer.Available) = (true, true);
				// Power enough for the project's tokens: only the planet is missing
				var power = player.State.Resources.Power;
				(power.Bowl1, power.Bowl2, power.Bowl3) = (6, 4, 4);
				PutAShuttle(game, Spaceship.Twilight, active);
				PutAShuttle(game, Spaceship.TFMars, active);
				// Every free Transdim planet of the map taken by the other player
				var other = game.Players.Single(p => p.Id != player.Id);
				foreach (var hex in game.BoardState.Map.Hexes.Where(h => h.PlanetType == PlanetType.Transdim && !h.Buildings.Any()))
				{
					hex.Buildings.Add(Building.Factory.Create(BuildingType.Mine, other, hex.Id, hex.PlanetType));
				}
				var boosted = player.Clone();
				boosted.State.RangeBoost = BaseFactionChanges.GleensRangeBonus;
				Assert.Empty(GaiaformingUtils.TransdimPlanetsInReach(game, PayableColonization.WithEveryQicForRange(boosted)));
				Assert.True(GaiaformingUtils.HasAvailableGaiaformer(player.State));
				Assert.Equal(0, LostFleetRules.ShuttlesLeft(game, player));
			});

			var activePlayer = await ActivePlayer(server);
			Assert.NotEmpty((JArray)activePlayer["availableActions"]!);
			Assert.Null(Offered(activePlayer, ActionType.GleensBoostRange));
		}

		[Fact]
		public async Task TheGleensActionIsNotOfferedWhenNoMineCouldBePaid()
		{
			await Start(new[] { Race.Gleens, Race.Lantids }, lostFleet: true);
			await Arrange(server.GameData, (game, player) =>
			{
				Assert.True(player.State.Buildings.Mines < BuildingUtils.NumMines);
				// Nothing to pay a mine with, nothing to convert (the power tokens all in area I), no Gaiaformer, no shuttle left
				var resources = player.State.Resources;
				(resources.Qic, resources.Ores, resources.Credits, resources.Knowledge) = (0, 0, 0, 0);
				(resources.Power.Bowl1, resources.Power.Bowl2, resources.Power.Bowl3) = (6, 0, 0);
				Assert.DoesNotContain(player.State.Gaiaformers, gf => gf.Unlocked);
				PutAShuttle(game, Spaceship.Twilight, active);
				PutAShuttle(game, Spaceship.TFMars, active);
				Assert.Equal(0, LostFleetRules.ShuttlesLeft(game, player));
			});

			var activePlayer = await ActivePlayer(server);
			Assert.NotEmpty((JArray)activePlayer["availableActions"]!);
			Assert.Null(Offered(activePlayer, ActionType.GleensBoostRange));
			Assert.True((bool)GleensState(await View(server))["raceActionSpace"]!["isAvailable"]!);
		}

		[Fact]
		public async Task TheLantidsTileIsShownToEveryViewer()
		{
			await Start(new[] { Race.Gleens, Race.Lantids }, lostFleet: true);

			foreach (var (viewer, asUser) in SnapshotServer.Viewers(players, anonymous: true))
			{
				using var response = await server.Send(HttpMethod.Get, $"{Games}/Game/{gameId}", asUser);
				var body = await response.Content.ReadAsStringAsync();
				Assert.True(response.StatusCode == HttpStatusCode.OK, $"{viewer}: {(int)response.StatusCode} {body}");
				var view = JsonContract.Parse(body);
				Assert.Equal((int)LantidsInstituteSide.SoloAndTwoPlayers, (int)State(view, Race.Lantids)["lantidsInstituteTile"]!);
				Assert.False(((JObject)State(view, Race.Gleens)).ContainsKey("lantidsInstituteTile"), viewer);
			}
		}

		[Fact]
		public async Task ABaseGameShowsAndOffersNothingOfThis()
		{
			await Start(new[] { Race.Gleens, Race.Lantids }, lostFleet: false);

			using (var response = await server.Send(HttpMethod.Get, $"{Games}/Game/{gameId}", active))
			{
				var body = await response.Content.ReadAsStringAsync();
				Assert.True(response.StatusCode == HttpStatusCode.OK, body);
				Assert.DoesNotContain("lantidsInstituteTile", body, StringComparison.Ordinal);
				var view = JsonContract.Parse(body);
				Assert.Equal(JTokenType.Null, State(view, Race.Gleens)["raceActionSpace"]!.Type);
				var activePlayer = view["activePlayer"]!;
				Assert.Equal(active, (string)activePlayer["id"]!);
				Assert.NotEmpty((JArray)activePlayer["availableActions"]!);
				Assert.Null(Offered(activePlayer, ActionType.GleensBoostRange));
			}

			var before = GameDocumentSerializer.ToJson(await server.GameData.GetGame(gameId));
			using (var response = await server.Send(HttpMethod.Post, $"{Games}/Action/{gameId}", active, GleensBoostRange))
			{
				var body = await response.Content.ReadAsStringAsync();
				Assert.True(response.StatusCode == HttpStatusCode.OK, body);
				var answer = JsonContract.Parse(body);
				Assert.False((bool)answer["handled"]!);
				Assert.Contains("Lost Fleet", (string)answer["errorMessage"]!);
			}
			Assert.Equal(before, GameDocumentSerializer.ToJson(await server.GameData.GetGame(gameId)));
		}

		[Fact]
		public async Task TheXenosExchangeIsReadFromItsNumber()
		{
			await Start(new[] { Race.Xenos, Race.Terrans }, lostFleet: true);
			await Arrange(server.GameData, (_, player) =>
			{
				player.State.Resources.Ores = 2;
				var power = player.State.Resources.Power;
				(power.Bowl1, power.Bowl2, power.Bowl3) = (0, 0, 0);
			});

			var exchange = (int)Conversion.XenosOreToPowerTokenInAreaThree;
			await Play(server, $$"""{"Type":{{(int)ActionType.Conversions}},"Conversions":[{{exchange}},{{exchange}}]}""", handled: true);

			var xenos = State(await View(server), Race.Xenos);
			Assert.Equal(0, (int)xenos["resources"]!["ores"]!);
			Assert.Equal(2, (int)xenos["resources"]!["power"]!["bowl3"]!);
		}

		/// <summary>
		/// The Moweyds' institute action joined the Ambas', the Firaks' and the Ivits' (slice 7c): the Firaks' space and offer in a
		/// base game stay as they were.
		/// </summary>
		[Fact]
		[Trait("Kind", "Other")]
		public async Task TheOtherInstituteActionsAreUnchanged()
		{
			await Start(new[] { Race.Firaks, Race.Terrans }, lostFleet: false);
			string lab = null!;
			await Arrange(server.GameData, (game, player) =>
			{
				var mines = game.BoardState.Map.Hexes.Where(h => h.Buildings.Any(b => b.PlayerId == player.Id)).OrderBy(h => h.Id, StringComparer.Ordinal).ToList();
				Assert.Equal(2, mines.Count);
				foreach (var (hex, type) in new[] { (mines[0], BuildingType.PlanetaryInstitute), (mines[1], BuildingType.ResearchLab) })
				{
					hex.Buildings.Clear();
					hex.Buildings.Add(Building.Factory.Create(type, player, hex.Id, hex.PlanetType));
				}
				player.State.Buildings.Mines -= 2;
				player.State.Buildings.PlanetaryInstitute = true;
				player.State.Buildings.ResearchLabs++;
				lab = mines[1].Id;
			});

			var view = await View(server);
			Assert.Equal<JToken>(
				JObject.Parse($$"""{"kind":"planetary-institute","type":{{(int)Race.Firaks}},"isAvailable":true}"""),
				State(view, Race.Firaks)["planetaryInstituteActionSpace"]!,
				JToken.EqualityComparer);
			var offer = Offered(await ActivePlayer(server), ActionType.FiraksDowngradeResearchLab)!;
			Assert.Equal("PI - Downgrade", (string)offer["description"]!);
			Assert.Equal(new[] { lab }, offer["interactionState"]!["clickableHexes"]!.Select(h => (string)h["id"]!));
			Assert.True((bool)offer["interactionState"]!["canUsePlanetaryInstitute"]!);
			Assert.Null(Offered(await ActivePlayer(server), ActionType.MoweydsPlacePowerRing));
			Assert.DoesNotContain("powerRing", view.ToString(), StringComparison.Ordinal);
		}

		private static readonly string GleensBoostRange = $$"""{"Type":{{(int)ActionType.GleensBoostRange}}}""";

		/// <summary>
		/// Creates the game with these factions in this seat order (the Assigned turn order), plays its setup through the
		/// engine and keeps its first player of round 1. A Lost Fleet game is the robot's lost-fleet-2p.json, named the base
		/// round boosters and round scoring tiles (no new tile of slice 5 is drawn); a base game is base-2p.json.
		/// </summary>
		private async Task Start(Race[] factions, bool lostFleet)
		{
			var (creator, invited) = GamesTests.CreatorAndOther(users);
			var fixture = lostFleet ? "lost-fleet-2p.json" : "base-2p.json";
			var setup = JsonNode.Parse(File.ReadAllText(Path.Combine(DictatedSetupTests.RepositoryRoot(), "scripts", "fixtures", "setups", fixture)))!.AsObject();
			setup["factions"] = new JsonArray(factions.Select(f => (JsonNode?)(int)f).ToArray());
			if (lostFleet)
			{
				setup["roundBoosters"] = new JsonArray(0, 1, 2, 3, 4);
				setup["roundScoringTiles"] = new JsonArray(0, 1, 2, 3, 4, 5);
			}
			var expansion = lostFleet ? ""","expansion":1""" : "";
			var command = $$$"""{"playerIds":["{{{invited}}}"],"options":{"factionSelectionMode":0,"turnOrderSelectionMode":1,"auction":false,"rotateSectorsInSetup":false,"mapShape":1,"startingVPs":10,"gameName":"base factions"{{{expansion}}}},"setup":{{{setup.ToJsonString()}}}}""";
			using var created = await server.Send(HttpMethod.Post, $"{Games}/CreateGame", creator, command);
			var body = await created.Content.ReadAsStringAsync();
			Assert.True(created.StatusCode == HttpStatusCode.OK, $"CreateGame: {(int)created.StatusCode} {body}");
			gameId = (string)JsonContract.Parse(body)["id"]!;

			var manager = Manager(server.GameData);
			for (var game = await server.GameData.GetGame(gameId); game.CurrentPhaseId == GamePhase.Setup; game = await server.GameData.GetGame(gameId))
			{
				var player = game.ActivePlayer;
				PlayerAction action = player.Actions.PossibleActions.Contains(ActionType.PlaceInitialStructure)
					? new PlaceInitialStructureAction { TargetHexId = StartingHex(game, player, lostFleet) }
					: new SelectStartingRoundBoosterAction { Booster = game.BoardState.RoundBoosters.AvailableRoundBooster.First(b => !b.IsTaken).Id };
				action.PlayerId = player.Id;
				var result = await manager.HandleAction(gameId, action);
				Assert.True(result.Handled, result.ErrorMessage);
			}
			var started = await server.GameData.GetGame(gameId);
			Assert.Equal(GamePhase.Rounds, started.CurrentPhaseId);
			Assert.Equal(factions, started.Players.OrderBy(p => p.InitialOrder).Select(p => p.RaceId!.Value));
			Assert.Equal(factions[0], started.ActivePlayer.RaceId);
			if (lostFleet && factions.Contains(Race.Gleens))
			{
				var gleens = started.Players.Single(p => p.RaceId == Race.Gleens);
				var mines = started.BoardState.Map.Hexes.Where(h => h.Buildings.Any(b => b.PlayerId == gleens.Id)).Select(h => h.Id).OrderBy(id => id);
				Assert.Equal(GleensStartingHexes.OrderBy(id => id), mines);
			}
			active = started.ActivePlayer.Id;
			players = started.Players.OrderBy(p => p.InitialOrder).Select(p => p.Id).ToArray();
		}

		/// <summary>The first free planet of the faction's home type; on the Lost Fleet board the Gleens' own two.</summary>
		private static string StartingHex(GaiaProjectGame game, PlayerInGame player, bool lostFleet)
		{
			if (lostFleet && player.RaceId == Race.Gleens)
			{
				return GleensStartingHexes.First(id => !game.BoardState.Map.Hexes.Single(h => h.Id == id).Buildings.Any());
			}
			return new MapService(game.BoardState.Map).GetColonizableHexesOfType(StartingPlacement.StartingPlanetType(player.RaceId!.Value)).First().Id;
		}

		private InMemoryUserData UserData() => new((JArray)users.Created["players"]!);

		private static GameManager Manager(InMemoryGameData data) =>
			new(NullLogger<GameManager>.Instance, data, new UserManager(new InMemoryUserData()));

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

		/// <summary>The engine accepts the move, played on a copy of the stored game.</summary>
		private async Task Accepted(InMemoryGameData data, PlayerAction action)
		{
			var copy = new InMemoryGameData();
			copy.CopyFrom(data);
			action.PlayerId = active;
			var result = await Manager(copy).HandleAction(gameId, action);
			Assert.True(result.Handled, $"{action.Type} {action}: {result.ErrorMessage}");
		}

		/// <summary>The engine refuses the move, played on a copy of the stored game, with a message that holds these words.</summary>
		private async Task Refused(InMemoryGameData data, PlayerAction action, string messageContains)
		{
			var copy = new InMemoryGameData();
			copy.CopyFrom(data);
			action.PlayerId = active;
			var result = await Manager(copy).HandleAction(gameId, action);
			Assert.False(result.Handled, $"{action.Type} {action} was accepted");
			Assert.Contains(messageContains, result.ErrorMessage);
		}

		private static JToken? Offered(JToken activePlayer, ActionType type) =>
			((JArray)activePlayer["availableActions"]!).SingleOrDefault(a => (int)a["type"]! == (int)type);

		private static JToken State(JToken view, Race race) =>
			((JArray)view["players"]!).Single(p => (int?)p["raceId"] == (int)race)["state"]!;

		private static JToken GleensState(JToken view) => State(view, Race.Gleens);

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

		private async Task Play(SnapshotServer on, string action, bool handled)
		{
			using var response = await on.Send(HttpMethod.Post, $"{Games}/Action/{gameId}", active, action);
			var body = await response.Content.ReadAsStringAsync();
			Assert.True(response.StatusCode == HttpStatusCode.OK && (bool)JsonContract.Parse(body)["handled"]! == handled,
				$"{action}: {(int)response.StatusCode} {body}, expected handled {handled}");
		}
	}
}
