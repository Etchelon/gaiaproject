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
using Microsoft.Extensions.Logging.Abstractions;
using Newtonsoft.Json.Linq;
using Server.Test.Fakes;
using Xunit;

namespace Server.Test
{
	/// <summary>
	/// The four new factions of The Lost Fleet through the routes (LF p.8, p.13): the starting structure offered on the
	/// faction's starting planet type and placed, the Moweyds' shuttle on the T F Mars, the three-step planet types shown for
	/// the Moweyds and the Tinkeroids only, and the four new factions offered where factions are chosen or auctioned, one per
	/// colour. The Space Giants' special action (LF p.11) shown on their Exploration board, offered only when its owed mine
	/// could be paid, and played; their institute's tile and the Darkanians' institute gain (LF p.13). The Tinkeroids' choice
	/// of a tinkering tile and the tile's action of their institute (LF p.13), offered exactly as the engine accepts it, a mine
	/// tile only when its mine could follow. Each game is created from a robot fixture with its keys changed, or with no
	/// setup, and the setup is left to each test, or played through the routes in a solo game.
	/// </summary>
	public class NewFactionsTests : IAsyncLifetime
	{
		private const string Games = "api/GaiaProject";
		private const string TwoPlayerOptions = "\"factionSelectionMode\":0,\"turnOrderSelectionMode\":1,\"auction\":false,\"rotateSectorsInSetup\":false,\"mapShape\":1,\"startingVPs\":10";
		private const string LostFleet = ",\"expansion\":1";

		private readonly Recording users = Recording.Load("opening-2p");
		private SnapshotServer server = null!;
		private string gameId = null!;

		public Task InitializeAsync()
		{
			server = new SnapshotServer(new InMemoryGameData(), new InMemoryUserData((JArray)users.Created["players"]!));
			return Task.CompletedTask;
		}

		public Task DisposeAsync()
		{
			server.Dispose();
			return Task.CompletedTask;
		}

		[Fact]
		public async Task TheStartingStructuresAreOfferedOnTheirPlanetsAndPlaced()
		{
			await CreateTinkeroidsAndMoweyds();
			var game = await server.GameData.GetGame(gameId);
			var tinkeroids = PlayerOf(game, Race.Tinkeroids);
			var moweyds = PlayerOf(game, Race.Moweyds);

			// Stage 2 of LF p.8, in turn order: the Tinkeroids' planetary institute on an asteroid (LF p.13)
			var offer = Offered(await ActivePlayer(tinkeroids), ActionType.PlaceInitialStructure);
			Assert.Equal("must place the Planetary Institute", (string)offer["description"]!);
			Assert.Equal(FreeHexes(game, PlanetType.Asteroids), ClickableHexes(offer));
			await Play(tinkeroids, PlaceOn("I2-0"));

			// Then the Moweyds' mine on a protoplanet (LF p.13)
			game = await server.GameData.GetGame(gameId);
			offer = Offered(await ActivePlayer(moweyds), ActionType.PlaceInitialStructure);
			Assert.Equal("must place a mine", (string)offer["description"]!);
			Assert.Equal(FreeHexes(game, PlanetType.Protoplanet), ClickableHexes(offer));
			await Play(moweyds, PlaceOn("I4-0"));

			// Then the last in turn order chooses the first round booster (RB p.19)
			game = await server.GameData.GetGame(gameId);
			var last = game.Players.OrderBy(p => p.TurnOrder).Last().Id;
			Assert.NotNull(Offered(await ActivePlayer(last), ActionType.SelectStartingRoundBooster));

			var board = (await View(last))["boardState"]!;
			var building = board["map"]!["sectors"]!.SelectMany(s => s["hexes"]!).Single(h => (string)h["id"]! == "I2-0")["building"]!;
			Assert.Equal(((int)Race.Tinkeroids, (int)BuildingType.PlanetaryInstitute), ((int)building["raceId"]!, (int)building["type"]!));
			// The Moweyds start with a shuttle on the T F Mars (LF p.13)
			var tfMars = ((JArray)board["ships"]!).Single(s => (int)s["id"]! == (int)Spaceship.TFMars);
			var shuttle = ((JArray)tfMars["shuttles"]!).Single();
			Assert.Equal((moweyds, 1), ((string)shuttle["playerId"]!, (int)shuttle["space"]!));
		}

		[Fact]
		public async Task TheThreeStepTypesAreShownForTheirFactionsOnly()
		{
			await CreateTinkeroidsAndMoweyds();
			var view = await View(PlayerOf(await server.GameData.GetGame(gameId), Race.Tinkeroids));
			// LF p.8, the row Terra, Swamp, Desert, Oxide, Titanium, Volcanic, Ice and no base faction: in turn order, the
			// Tinkeroids take the first three cubes and the Moweyds the next three
			Assert.Equal(new[] { PlanetType.Terra, PlanetType.Swamp, PlanetType.Desert }, ThreeStepTypes(view, Race.Tinkeroids));
			Assert.Equal(new[] { PlanetType.Oxide, PlanetType.Titanium, PlanetType.Volcanic }, ThreeStepTypes(view, Race.Moweyds));

			await Create("lost-fleet-2p.json", setup =>
			{
				setup["factions"] = new JsonArray((int)Race.Darkanians, (int)Race.Terrans);
				setup["terraformingRow"] = new JsonArray(0, 1, 2, 3, 4, 5, 6);
				NameTheBaseTiles(setup);
			}, TwoPlayerOptions + LostFleet);
			AssertNoStateHasTheKey(await View(PlayerOf(await server.GameData.GetGame(gameId), Race.Darkanians)));

			// The fixture's own factions, the Xenos and the Terrans
			await Create("base-2p.json", null, TwoPlayerOptions);
			AssertNoStateHasTheKey(await View(PlayerOf(await server.GameData.GetGame(gameId), Race.Xenos)));
		}

		[Fact]
		public async Task TheTerraformingRowIsShownToEveryViewer()
		{
			// LF p.8: players choose their factions with the terraforming board in view, and it stays reachable from the game
			// page (the plan's call 10). The robot's fixture names the row Terra, Swamp, Desert, Oxide, Titanium, Volcanic, Ice
			var row = new[] { 0, 1, 2, 3, 4, 5, 6 };
			await Create("lost-fleet-2p-new-factions.json", null, TwoPlayerOptions + LostFleet);
			var game = await server.GameData.GetGame(gameId);
			// Each player and an anonymous visitor (call 15): every viewer sees the row and both factions' three-step types
			foreach (var viewer in new[] { game.Players[0].Id, game.Players[1].Id, null })
			{
				var view = await View(viewer);
				Assert.Equal(row, TerraformingRow(view));
				Assert.Equal(new[] { PlanetType.Terra, PlanetType.Swamp, PlanetType.Desert }, ThreeStepTypes(view, Race.Tinkeroids));
				Assert.Equal(new[] { PlanetType.Oxide, PlanetType.Titanium, PlanetType.Volcanic }, ThreeStepTypes(view, Race.Moweyds));
			}

			// While the factions are still to be picked, the row is already in view
			await Create("lost-fleet-2p.json", setup =>
			{
				setup.Remove("factions");
				setup["terraformingRow"] = new JsonArray(0, 1, 2, 3, 4, 5, 6);
			}, ChosenInTurnOrder + LostFleet);
			var picker = (await server.GameData.GetGame(gameId)).ActivePlayer.Id;
			Assert.NotNull(Offered(await ActivePlayer(picker), ActionType.SelectRace));
			Assert.Equal(row, TerraformingRow(await View(picker)));

			// A base game has no terraforming board: the key is left out
			await Create("base-2p.json", null, TwoPlayerOptions);
			var baseView = await View((await server.GameData.GetGame(gameId)).Players[0].Id);
			Assert.False(((JObject)baseView["boardState"]!).ContainsKey("terraformingRow"));
		}

		[Fact]
		public async Task TheDarkaniansPlaceAfterTheAutomaInASoloGame()
		{
			// The Automa's faction in the options, as solo.mjs sends it: the Geodens, a base faction, place in stage 1 (LF p.8)
			await Create("lost-fleet-solo-planets.json", setup => setup["factions"] = new JsonArray((int)Race.Darkanians),
				"\"factionSelectionMode\":0,\"turnOrderSelectionMode\":0,\"auction\":false,\"rotateSectorsInSetup\":false,\"mapShape\":2,\"startingVPs\":10"
				+ LostFleet + ",\"automa\":{\"faction\":11,\"difficulty\":1}",
				solo: true);

			var game = await server.GameData.GetGame(gameId);
			var automa = game.Players.Single(p => p.RaceId == Race.Geodens);
			Assert.Equal(2, game.BoardState.Map.Hexes.Count(h => h.Buildings.Any(b => b.PlayerId == automa.Id && b.Type == BuildingType.Mine)));
			var darkanians = PlayerOf(game, Race.Darkanians);
			var offer = Offered(await ActivePlayer(darkanians), ActionType.PlaceInitialStructure);
			Assert.Equal("must place a mine", (string)offer["description"]!);
			Assert.Equal(FreeHexes(game, PlanetType.Asteroids), ClickableHexes(offer));
			// The asteroids of the interspace, so that the two lists cannot be equal by being empty
			Assert.Contains("I2-0", ClickableHexes(offer));
		}

		[Fact]
		public async Task EveryFactionIsOffered()
		{
			await Create(null, null, ChosenInTurnOrder + LostFleet);
			// The fourteen base factions, Terrans (1) to Itars (14), and the four new ones, the Darkanians (15) to the Space
			// Giants (18) (LF p.13)
			Assert.Equal(Enumerable.Range((int)Race.Terrans, 18), await OfferedRaces());

			await Create(null, null, ChosenInTurnOrder);
			Assert.Equal(Enumerable.Range((int)Race.Terrans, 14), await OfferedRaces());
		}

		[Theory]
		// LF p.16: the picked faction and its pair leave the 18
		[InlineData(Race.Darkanians, Race.Tinkeroids, 16)]
		[InlineData(Race.Tinkeroids, Race.Darkanians, 16)]
		[InlineData(Race.SpaceGiants, Race.Moweyds, 16)]
		[InlineData(Race.Moweyds, Race.SpaceGiants, 16)]
		public async Task APickedNewFactionTakesItsColourOutOfTheOffer(Race picked, Race pair, int left)
		{
			// LF p.7: the two factions of a colour share a board, so a game holds one faction of each colour
			await Create(null, null, ChosenInTurnOrder + LostFleet);
			var first = (await server.GameData.GetGame(gameId)).ActivePlayer.Id;
			await Play(first, SelectRace(picked));

			var second = (await server.GameData.GetGame(gameId)).ActivePlayer.Id;
			Assert.NotEqual(first, second);
			var offered = await OfferedRaces();
			Assert.Equal(left, offered.Count);
			Assert.DoesNotContain(offered, r => RaceUtils.GetColor((Race)r) == RaceUtils.GetColor(picked));
			await Play(second, SelectRace(picked), handled: false);
			await Play(second, SelectRace(pair), handled: false);
		}

		[Fact]
		public async Task TheTurquoisePairLeavesTheOfferTogether()
		{
			// LF p.16: the Moweyds and the Space Giants share the turquoise board, so neither is offered once one is picked,
			// whichever comes first, and whether the factions are chosen in turn order or picked for an auction
			foreach (var (game, options, picked) in new[]
			{
				("chosen in turn order", ChosenInTurnOrder, Race.Moweyds),
				("chosen in turn order", ChosenInTurnOrder, Race.SpaceGiants),
				("picked for the auction", PickedForTheAuction, Race.Moweyds),
			})
			{
				await Create(null, null, options + LostFleet);
				var first = (await server.GameData.GetGame(gameId)).ActivePlayer.Id;
				await Play(first, SelectRace(picked));

				var second = (await server.GameData.GetGame(gameId)).ActivePlayer.Id;
				Assert.NotEqual(first, second);
				var offered = await OfferedRaces();
				Assert.False(offered.Contains((int)Race.Moweyds) || offered.Contains((int)Race.SpaceGiants),
					$"factions {game}, the {picked} picked first: the second player is still offered a turquoise faction");
				// The engine refuses what the offer leaves out (in an auction since Task 3 of part 7c)
				var other = picked == Race.Moweyds ? Race.SpaceGiants : Race.Moweyds;
				await Play(second, SelectRace(other), handled: false);
			}
		}

		[Fact]
		public async Task ThePinkPairLeavesTheOfferTogether()
		{
			// LF p.16: the Darkanians and the Tinkeroids share the pink board, so neither is offered once one is picked,
			// whichever comes first, and whether the factions are chosen in turn order or picked for an auction
			foreach (var (game, options, picked) in new[]
			{
				("chosen in turn order", ChosenInTurnOrder, Race.Darkanians),
				("chosen in turn order", ChosenInTurnOrder, Race.Tinkeroids),
				("picked for the auction", PickedForTheAuction, Race.Tinkeroids),
			})
			{
				await Create(null, null, options + LostFleet);
				var first = (await server.GameData.GetGame(gameId)).ActivePlayer.Id;
				await Play(first, SelectRace(picked));

				var second = (await server.GameData.GetGame(gameId)).ActivePlayer.Id;
				Assert.NotEqual(first, second);
				var offered = await OfferedRaces();
				Assert.False(offered.Contains((int)Race.Darkanians) || offered.Contains((int)Race.Tinkeroids),
					$"factions {game}, the {picked} picked first: the second player is still offered a pink faction");
				// The engine refuses what the offer leaves out
				var other = picked == Race.Darkanians ? Race.Tinkeroids : Race.Darkanians;
				await Play(second, SelectRace(other), handled: false);
			}
		}

		[Fact]
		public async Task APickedNewFactionPlacesInItsStage()
		{
			// The robot's Lost Fleet board, its factions left to be chosen in turn order
			await Create("lost-fleet-2p.json", setup => setup.Remove("factions"), ChosenInTurnOrder + LostFleet);
			var first = (await server.GameData.GetGame(gameId)).ActivePlayer.Id;
			await Play(first, SelectRace(Race.SpaceGiants));
			var second = (await server.GameData.GetGame(gameId)).ActivePlayer.Id;
			await Play(second, SelectRace(Race.Terrans));

			// LF p.8, stage 1: the base factions' two mines first
			for (var mine = 0; mine < 2; mine++)
			{
				var offer = Offered(await ActivePlayer(second), ActionType.PlaceInitialStructure);
				await Play(second, PlaceOn(ClickableHexes(offer)[0]));
			}

			// Stage 2: the Space Giants' mine on a protoplanet (LF p.13)
			var game = await server.GameData.GetGame(gameId);
			var giants = Offered(await ActivePlayer(first), ActionType.PlaceInitialStructure);
			Assert.Equal("must place a mine", (string)giants["description"]!);
			Assert.NotEmpty(ClickableHexes(giants));
			Assert.Equal(FreeHexes(game, PlanetType.Protoplanet), ClickableHexes(giants));
		}

		[Fact]
		public async Task AnAuctionCanOfferTheNewFactions()
		{
			// The auction's factions are drawn as the random ones are, one per colour (LF p.7): the draw is random, so 30 games
			// are made, and each is checked. LF p.16: neither the turquoise pair nor the pink pair ever meets in an auction
			var every = Enumerable.Range((int)Race.Terrans, 18).Select(r => (Race)r).ToList();
			const int auctions = 30;
			var withANewFaction = 0;
			for (var auction = 1; auction <= auctions; auction++)
			{
				var auctioned = await DrawnAuction();

				Assert.Equal(2, auctioned.Count);
				Assert.All(auctioned, r => Assert.Contains(r, every));
				Assert.Equal(2, auctioned.Select(RaceUtils.GetColor).Distinct().Count());
				Assert.False(auctioned.Contains(Race.Moweyds) && auctioned.Contains(Race.SpaceGiants), $"auction {auction} holds both the Moweyds and the Space Giants");
				Assert.False(auctioned.Contains(Race.Darkanians) && auctioned.Contains(Race.Tinkeroids), $"auction {auction} holds both the Darkanians and the Tinkeroids");
				withANewFaction += auctioned.Any(NewFactions.IsNew) ? 1 : 0;
			}
			Assert.True(withANewFaction > 0, $"none of {auctions} auctions drew a new faction");
		}

		/// <summary>A new auction game of 2 whose factions are drawn; the two factions up for auction.</summary>
		private async Task<List<Race>> DrawnAuction()
		{
			await Create(null, null,
				"\"factionSelectionMode\":0,\"turnOrderSelectionMode\":0,\"auction\":true,\"rotateSectorsInSetup\":false,\"mapShape\":1,\"startingVPs\":10" + LostFleet);
			var viewer = (await server.GameData.GetGame(gameId)).Players[0].Id;
			return (await View(viewer))["auctionState"]!["auctionedRaces"]!.Select(a => (Race)(int)a["race"]!).ToList();
		}

		[Fact]
		public async Task TheSpaceGiantsActionIsOfferedShownAndPlayed()
		{
			var person = await StartSolo(Race.SpaceGiants);
			await Arrange(person, (_, player) =>
			{
				// Ore and credits enough for any mine the action calls for, so that each offered planet is paid without a
				// conversion when it is posted to the engine below (LF p.11: a third step on a protoplanet is 3 ore, RB p.11)
				(player.State.Resources.Ores, player.State.Resources.Credits) = (15, 15);
			});

			// LF p.11: the special action sits on the Space Giants' Exploration board
			var space = State(await View(person), Race.SpaceGiants)["raceActionSpace"]!;
			Assert.Equal(("race", (int)Race.SpaceGiants, true), ((string)space["kind"]!, (int)space["type"]!, (bool)space["isAvailable"]!));
			var offer = Offered(await ActivePlayer(person), ActionType.SpaceGiantsBuildMine);
			Assert.Equal("SpaceGiants - Mine with 2 free steps", (string)offer["description"]!);

			await Play(person, SpaceGiantsBuildMine, handled: true);
			// LF p.11: the action's 2 free terraforming steps, shown on the player's state
			Assert.Equal(2, (int)State(await View(person), Race.SpaceGiants)["tempTerraformingSteps"]!);

			// The mine is owed: no other move, the free conversions aside
			var activePlayer = await ActivePlayer(person);
			Assert.Equal(
				new[] { (ActionType.ColonizePlanet, "should colonize a planet"), (ActionType.Conversions, "Conversions") }.OrderBy(a => a.Item1),
				((JArray)activePlayer["availableActions"]!).Select(a => ((ActionType)(int)a["type"]!, (string)a["description"]!)).OrderBy(a => a.Item1));
			var planets = ClickableHexes(Offered(activePlayer, ActionType.ColonizePlanet));
			Assert.NotEmpty(planets);
			// Exactly the free planets of the map whose mine the engine accepts with the action's 2 steps, each posted to a copy
			// of the game: no asteroids and no Gaia planet among them (4d's call: they take no terraforming). RB p.11: no mine on
			// a Transdim planet, which the engine refuses with an exception for every faction (Rules.Test's MineTests, listed in
			// LATER.md): those not yet made Gaia planets are left out, so that an exception on any other planet still fails the test
			var game = await server.GameData.GetGame(gameId);
			var accepted = new List<string>();
			foreach (var hex in game.BoardState.Map.Hexes.Where(h => h.PlanetType.HasValue && h.ActualPlanetType != PlanetType.Transdim && !h.Buildings.Any()))
			{
				if (await AcceptedOnACopy(person, new ColonizePlanetAction { TargetHexId = hex.Id }))
				{
					accepted.Add(hex.Id);
				}
			}
			Assert.Equal(accepted.OrderBy(id => id, StringComparer.Ordinal), planets);
			var types = planets.Select(id => game.BoardState.Map.Hexes.Single(h => h.Id == id).PlanetType!.Value).ToList();
			Assert.DoesNotContain(PlanetType.Asteroids, types);
			Assert.DoesNotContain(PlanetType.Gaia, types);

			await Play(person, MineOn(planets[0]), handled: true);

			// The view's steps are cleared with the mine (the colonize handler's ClearTempStatsEffect)
			var giants = State(await View(person), Race.SpaceGiants);
			Assert.False((bool)giants["raceActionSpace"]!["isAvailable"]!);
			Assert.True(giants.ContainsKey("tempTerraformingSteps"), "the view lost its tempTerraformingSteps member");
			Assert.Equal(JTokenType.Null, giants["tempTerraformingSteps"]!.Type);
		}

		[Fact]
		public async Task TheActionIsNotOfferedWhenNoMineCouldFollow()
		{
			var person = await StartSolo(Race.SpaceGiants);
			var started = GameDocumentSerializer.ToJson(await server.GameData.GetGame(gameId));
			await Arrange(person, (_, player) =>
			{
				Assert.True(player.State.Buildings.Mines < BuildingUtils.NumMines);
				NothingToConvert(player);
			});

			await AssertTheActionIsNotOffered(person);

			// The starting resources kept, all 8 mines built: the engine would refuse the owed mine
			await server.GameData.SaveGame(GameDocumentSerializer.FromJson<GaiaProjectGame>(started));
			await Arrange(person, (_, player) => player.State.Buildings.Mines = BuildingUtils.NumMines);

			await AssertTheActionIsNotOffered(person);
		}

		[Fact]
		public async Task NotOfferedWhenOnlyAsteroidsOrAGaiaPlanetAreInReach()
		{
			var person = await StartSolo(Race.SpaceGiants);
			string asteroids = null!;
			string gaiaPlanet = null!;
			await Arrange(person, (game, player) =>
			{
				NothingToConvert(player);
				// The Gaia planet is paid as a plain mine would be: 2 Q.I.C. for the Space Giants (LF p.13), 1 ore and 2 credits
				// (RB p.11). Every Q.I.C. adds 2 to the range (RB p.11), so every other free planet within the range those 2 Q.I.C.
				// reach is taken: nothing else can be paid
				(player.State.Resources.Qic, player.State.Resources.Ores, player.State.Resources.Credits) = (2, 10, 10);
				var gaiaformer = player.State.Gaiaformers.OrderBy(gf => gf.Id).First();
				(gaiaformer.Unlocked, gaiaformer.Available) = (true, true);
				// One asteroid hex and one Gaia planet in reach, each a free planet there turned into one when the map has none
				var inReach = FreePlanetsInReach(game, player);
				Assert.True(inReach.Count >= 2, $"{inReach.Count} free planets in the Space Giants' reach: the fixture changed");
				var asteroidHex = inReach.FirstOrDefault(h => h.PlanetType == PlanetType.Asteroids) ?? inReach.First(h => h.PlanetType != PlanetType.Gaia);
				asteroidHex.PlanetType = PlanetType.Asteroids;
				var gaia = inReach.FirstOrDefault(h => h.PlanetType == PlanetType.Gaia) ?? inReach.First(h => h != asteroidHex);
				gaia.PlanetType = PlanetType.Gaia;
				TakeAllBut(game, FreePlanetsInReach(game, player, extraRange: 2 * 2), asteroidHex, gaia);
				asteroids = asteroidHex.Id;
				gaiaPlanet = gaia.Id;
			});

			var activePlayer = await AssertTheActionIsNotOffered(person);
			// The plain mine on the asteroids retires the Gaiaformer (LF p.10), and the one on the Gaia planet is paid: both are
			// still offered, so only the action's free steps keep them out of its mine
			var plainMines = ClickableHexes(Offered(activePlayer, ActionType.ColonizePlanet));
			Assert.Contains(asteroids, plainMines);
			Assert.Contains(gaiaPlanet, plainMines);
		}

		[Fact]
		public async Task OfferedForAProtoplanetOnlyWhenItsThirdStepIsPaid()
		{
			var person = await StartSolo(Race.SpaceGiants);
			string protoplanet = null!;
			await Arrange(person, (game, player) =>
			{
				NothingToConvert(player);
				// 1 paid step at 3 ore (RB p.11, Terraformation level 0) and the mine's 1 ore and 2 credits: 4 ore, 1 short
				(player.State.Resources.Ores, player.State.Resources.Credits) = (3, 2);
				var inReach = FreePlanetsInReach(game, player);
				var only = inReach.FirstOrDefault(h => h.PlanetType == PlanetType.Protoplanet) ?? inReach.First();
				only.PlanetType = PlanetType.Protoplanet;
				TakeAllBut(game, inReach, only);
				protoplanet = only.Id;
			});

			await AssertTheActionIsNotOffered(person);

			await Arrange(person, (_, player) => player.State.Resources.Ores = 4);
			Assert.NotNull(Offered(await ActivePlayer(person), ActionType.SpaceGiantsBuildMine));
			await Play(person, SpaceGiantsBuildMine, handled: true);
			Assert.Equal(new[] { protoplanet }, ClickableHexes(Offered(await ActivePlayer(person), ActionType.ColonizePlanet)));
		}

		[Fact]
		public async Task TheSpaceGiantsInstituteTileThroughTheRoutes()
		{
			var person = await StartSolo(Race.SpaceGiants);
			await Arrange(person, (game, player) =>
			{
				Replace(game, player, "I4-0", BuildingType.TradingStation);
				// The institute's cost (RB p.11: 6 credits and 4 ore)
				(player.State.Resources.Ores, player.State.Resources.Credits) = (4, 6);
			});
			var before = GameDocumentSerializer.ToJson(await server.GameData.GetGame(gameId));

			// LF p.13: the tile comes with the upgrade, so the turn cannot end before it
			var answer = await Post(person, UpgradeToTheInstitute(andPass: true));
			Assert.False((bool)answer["handled"]!);
			Assert.Contains("technology tile", (string)answer["errorMessage"]!);
			Assert.Equal(before, GameDocumentSerializer.ToJson(await server.GameData.GetGame(gameId)));

			await Play(person, UpgradeToTheInstitute(andPass: false), handled: true);

			var decision = (await ActivePlayer(person))["pendingDecision"]!;
			Assert.Equal((int)PendingDecisionType.ChooseTechnologyTile, (int)decision["type"]!);
			var tiles = decision["interactionState"]!["clickableStandardTiles"]!.Select(t => (int)t).ToList();
			Assert.NotEmpty(tiles);
			await Play(person, $$"""{"Type":{{(int)ActionType.ChooseTechnologyTile}},"TileId":{{tiles[0]}},"Advanced":false}""", handled: true);
			var game = await server.GameData.GetGame(gameId);
			Assert.Contains(game.GetPlayer(person).State.StandardTechnologyTiles, t => (int)t.Id == tiles[0]);
		}

		[Fact]
		public async Task TheDarkaniansInstituteGainThroughTheRoutes()
		{
			var person = await StartSolo(Race.Darkanians);
			string target = null!;
			await Arrange(person, (game, player) =>
			{
				// The institute on the asteroids I2-0, an interspace tile: it marks no sector
				Replace(game, player, "I2-0", BuildingType.PlanetaryInstitute);
				(player.State.Resources.Qic, player.State.Resources.Ores, player.State.Resources.Credits, player.State.Resources.Knowledge) = (0, 10, 10, 0);
				// A standard planet of a space sector holding nothing of theirs: 1 step for the Darkanians (LF p.13)
				target = FreePlanetsInReach(game, player)
					.Where(h => h.TileKind == TileKind.SpaceSector && StandardTypes.Contains(h.PlanetType!.Value))
					.First(h => !game.BoardState.Map.Hexes.Any(o => o.SectorId == h.SectorId && o.Buildings.Any(b => b.PlayerId == player.Id)))
					.Id;
			});

			await Play(person, MineOn(target), handled: true);

			// The mine: 1 step at 3 ore (RB p.11) and 1 ore, 2 credits; the institute gives back 2 credits and 1 knowledge
			var resources = State(await View(person), Race.Darkanians)["resources"]!;
			Assert.Equal((10 - 4, 10 - 2 + 2, 0 + 1), ((int)resources["ores"]!, (int)resources["credits"]!, (int)resources["knowledge"]!));
		}

		[Fact]
		public async Task TheMoweydsRingIsOfferedShownAndPlayed()
		{
			var person = await StartSolo(Race.Moweyds);
			await ArrangeTheMoweydsInstitute(person);

			// LF p.13: the ring is the action of the Moweyds' planetary institute
			var space = State(await View(person), Race.Moweyds)["planetaryInstituteActionSpace"]!;
			Assert.Equal(("planetary-institute", (int)Race.Moweyds, true), ((string)space["kind"]!, (int)space["type"]!, (bool)space["isAvailable"]!));
			var offer = Offered(await ActivePlayer(person), ActionType.MoweydsPlacePowerRing);
			Assert.Equal("PI - Power Ring", (string)offer["description"]!);
			// Their two planets, the institute's and the mine's, and no other hex
			Assert.Equal(new[] { RingedMine, RingedInstitute }, ClickableHexes(offer));

			await Play(person, PowerRingOn(RingedMine), handled: true);

			var view = await View(person);
			var ringed = Hex(view, RingedMine)["building"]!;
			Assert.True((bool)ringed["powerRing"]!);
			// RB p.14: a mine is worth 1; LF p.13: the ring adds 2
			Assert.Equal(1 + 2, (int)ringed["powerValue"]!);
			Assert.False(((JObject)Hex(view, RingedInstitute)["building"]!).ContainsKey("powerRing"));
			// Once a round (LF p.13): the space is used, and the action is not offered again this round
			Assert.False((bool)State(view, Race.Moweyds)["planetaryInstituteActionSpace"]!["isAvailable"]!);
			// The ring owes no further move: only the free conversions and the end of the turn follow
			Assert.Equal((int)PendingDecisionType.PerformConversionOrPassTurn, (int)(await ActivePlayer(person))["pendingDecision"]!["type"]!);
			await Play(person, $$"""{"Type":{{(int)ActionType.PassTurn}}}""", handled: true);
			await DeclineTheAutomasCharges(person);
			var game = await server.GameData.GetGame(gameId);
			Assert.Equal((person, 1), (game.ActivePlayerId, game.Rounds.CurrentRound));
			AssertNoRingIsOffered(await ActivePlayer(person));
		}

		[Fact]
		public async Task OfferedExactlyWhereTheEngineAccepts()
		{
			var person = await StartSolo(Race.Moweyds);
			await ArrangeTheMoweydsInstitute(person);

			var offered = ClickableHexes(Offered(await ActivePlayer(person), ActionType.MoweydsPlacePowerRing));
			// Every hex of the map, free or taken (the Automa's mines included), posted to a copy of the game
			var game = await server.GameData.GetGame(gameId);
			var accepted = new List<string>();
			foreach (var hex in game.BoardState.Map.Hexes)
			{
				if (await AcceptedOnACopy(person, new MoweydsPlacePowerRingAction { HexId = hex.Id }))
				{
					accepted.Add(hex.Id);
				}
			}
			Assert.Equal(accepted.OrderBy(id => id, StringComparer.Ordinal), offered);
			Assert.NotEmpty(offered);
		}

		[Fact]
		public async Task NotOfferedWhenNoPlanetCanTakeARing()
		{
			var person = await StartSolo(Race.Moweyds);
			var started = GameDocumentSerializer.ToJson(await server.GameData.GetGame(gameId));

			// No institute: nothing offered and no space drawn
			Assert.Equal(JTokenType.Null, State(await View(person), Race.Moweyds)["planetaryInstituteActionSpace"]!.Type);
			AssertNoRingIsOffered(await ActivePlayer(person));

			// Both planets of theirs ringed
			await ArrangeTheMoweydsInstitute(person, (_, player) => player.State.PowerRingHexIds = new List<string> { RingedInstitute, RingedMine });
			await AssertTheSpaceIsUnavailableAndNothingOffered(person);

			// LF p.2: six rings, all placed elsewhere
			await server.GameData.SaveGame(GameDocumentSerializer.FromJson<GaiaProjectGame>(started));
			await ArrangeTheMoweydsInstitute(person, (game, player) => player.State.PowerRingHexIds = game.BoardState.Map.Hexes
				.Select(h => h.Id)
				.Where(id => id != RingedInstitute && id != RingedMine)
				.Take(6)
				.ToList());
			await AssertTheSpaceIsUnavailableAndNothingOffered(person);
		}

		private const string RingedInstitute = "I4-0";
		private const string RingedMine = "5outlined-0";

		private static string PowerRingOn(string hexId) => $$"""{"Type":{{(int)ActionType.MoweydsPlacePowerRing}},"HexId":"{{hexId}}"}""";

		/// <summary>
		/// The Moweyds' starting mine on the protoplanet I4-0 becomes their planetary institute, and a mine of theirs stands on
		/// 5outlined-0: two planets that can take a ring. Then the further change.
		/// </summary>
		private Task ArrangeTheMoweydsInstitute(string person, Action<GaiaProjectGame, PlayerInGame>? then = null) =>
			Arrange(person, (game, player) =>
			{
				Replace(game, player, RingedInstitute, BuildingType.PlanetaryInstitute);
				var hex = game.BoardState.Map.Hexes.Single(h => h.Id == RingedMine);
				Assert.Empty(hex.Buildings);
				hex.Buildings.Add(Building.Factory.Create(BuildingType.Mine, player, hex.Id, hex.PlanetType));
				player.State.Buildings.Mines++;
				then?.Invoke(game, player);
			});

		private static void AssertNoRingIsOffered(JToken activePlayer)
		{
			Assert.NotEmpty((JArray)activePlayer["availableActions"]!);
			Assert.DoesNotContain((JArray)activePlayer["availableActions"]!, a => (int)a["type"]! == (int)ActionType.MoweydsPlacePowerRing);
		}

		/// <summary>The ring of this round is unused, yet the action is not offered and its space reads unavailable.</summary>
		private async Task AssertTheSpaceIsUnavailableAndNothingOffered(string person)
		{
			Assert.False((await server.GameData.GetGame(gameId)).GetPlayer(person).Actions.HasUsedPlanetaryInstitute);
			AssertNoRingIsOffered(await ActivePlayer(person));
			var space = State(await View(person), Race.Moweyds)["planetaryInstituteActionSpace"]!;
			Assert.Equal(("planetary-institute", (int)Race.Moweyds, false), ((string)space["kind"]!, (int)space["type"]!, (bool)space["isAvailable"]!));
		}

		[Fact]
		public async Task TheTinkeringChoiceIsShownAndPlayed()
		{
			var person = await StartSolo(Race.Tinkeroids);

			// LF p.13: at the start of round 1 the Tinkeroids choose among the three tiles of rounds 1-3 (LF art: 1terra, 4pw, q)
			var decision = (await ActivePlayer(person))["pendingDecision"]!;
			Assert.Equal(11, (int)decision["type"]!);
			Assert.Equal(1, (int)decision["round"]!);
			Assert.Equal(new[] { 0, 1, 2 }, decision["tiles"]!.Select(t => (int)t));
			// Every other viewer reads who is choosing in the status bar
			Assert.EndsWith("(Tinkeroids) must choose the tinkering tile of round 1", (string)(await View(null))["activePlayer"]!["reason"]!);
			// LF p.2: six tiles, none placed yet
			var state = State(await View(person), Race.Tinkeroids);
			Assert.Equal(new[] { 0, 1, 2, 3, 4, 5 }, state["tinkeringTiles"]!.Select(t => (int)t));
			Assert.False(state.ContainsKey("currentTinkeringTile"));

			// The website's keys are PascalCase, as ActionReader reads them
			await Play(person, """{"Type":39,"Tile":1}""", handled: true);

			// LF p.13: the tile lies on the board for the round, and is no longer among those left
			var view = await View(person);
			state = State(view, Race.Tinkeroids);
			Assert.Equal(1, (int)state["currentTinkeringTile"]!);
			Assert.Equal(new[] { 0, 2, 3, 4, 5 }, state["tinkeringTiles"]!.Select(t => (int)t));
			AssertNoPendingDecision(view["activePlayer"]!);
			Assert.Equal(person, (string)view["activePlayer"]!["id"]!);
		}

		[Fact]
		public async Task TheTileActionIsOfferedShownAndPlayed()
		{
			var person = await StartTinkeroidsWith(TinkeringTileType.ChargeFourPower);

			// LF p.13: the tile's action is the action of the Tinkeroids' planetary institute
			var offer = Offered(await ActivePlayer(person), ActionType.TinkeroidsUseTinkeringTile);
			Assert.Equal("PI - Tinkering: Charge 4 power", (string)offer["description"]!);
			Assert.Equal(40, (int)offer["type"]!);
			var state = State(await View(person), Race.Tinkeroids);
			var space = state["planetaryInstituteActionSpace"]!;
			Assert.Equal(("planetary-institute", 16, true), ((string)space["kind"]!, (int)space["type"]!, (bool)space["isAvailable"]!));
			var power = state["resources"]!["power"]!;
			var (bowl1, bowl2, bowl3) = ((int)power["bowl1"]!, (int)power["bowl2"]!, (int)power["bowl3"]!);

			await Play(person, UseTinkeringTile, handled: true);

			// RB p.9: each power charged moves a token from area I to area II, and from area II to area III once area I is empty
			var fromBowl1 = Math.Min(4, bowl1);
			var fromBowl2 = Math.Min(4 - fromBowl1, bowl2 + fromBowl1);
			power = State(await View(person), Race.Tinkeroids)["resources"]!["power"]!;
			Assert.Equal((bowl1 - fromBowl1, bowl2 + fromBowl1 - fromBowl2, bowl3 + fromBowl2), ((int)power["bowl1"]!, (int)power["bowl2"]!, (int)power["bowl3"]!));
			// The action owes no further move: only the free conversions and the end of the turn follow
			Assert.Equal((int)PendingDecisionType.PerformConversionOrPassTurn, (int)(await ActivePlayer(person))["pendingDecision"]!["type"]!);
			await Play(person, $$"""{"Type":{{(int)ActionType.PassTurn}}}""", handled: true);
			await DeclineTheAutomasCharges(person);
			var game = await server.GameData.GetGame(gameId);
			Assert.Equal((person, 1), (game.ActivePlayerId, game.Rounds.CurrentRound));
			// Once a round (LF p.13): the space is used, and the action is not offered again this round
			Assert.False((bool)State(await View(person), Race.Tinkeroids)["planetaryInstituteActionSpace"]!["isAvailable"]!);
			AssertTheTileActionIsNotOffered(await ActivePlayer(person));
		}

		[Fact]
		public async Task AMineTileIsOfferedOnlyWhenAMineCanFollow()
		{
			var person = await StartTinkeroidsWith(TinkeringTileType.MineWithOneFreeStep);

			// No ore and no credits: no mine can be paid (RB p.11: 1 ore and 2 credits), whatever the free step
			await Arrange(person, (_, player) => NothingToConvert(player));
			AssertTheTileActionIsNotOffered(await ActivePlayer(person));
			Assert.False((bool)State(await View(person), Race.Tinkeroids)["planetaryInstituteActionSpace"]!["isAvailable"]!);
			// The engine would accept it and leave the mine owed: the server's guard is what keeps the player from being stuck
			Assert.True(await AcceptedOnACopy(person, new TinkeroidsUseTinkeringTileAction()));

			await Arrange(person, (_, player) =>
				(player.State.Resources.Ores, player.State.Resources.Credits, player.State.Resources.Qic) = (10, 10, 3));
			var offer = Offered(await ActivePlayer(person), ActionType.TinkeroidsUseTinkeringTile);
			Assert.Equal("PI - Tinkering: Mine with 1 free step", (string)offer["description"]!);
			Assert.True((bool)State(await View(person), Race.Tinkeroids)["planetaryInstituteActionSpace"]!["isAvailable"]!);
			Assert.True(await AcceptedOnACopy(person, new TinkeroidsUseTinkeringTileAction()));
		}

		[Fact]
		public async Task TheMineTileGuardCountsItsFreeStep()
		{
			var person = await StartTinkeroidsWith(TinkeringTileType.MineWithOneFreeStep);
			string planet = null!;
			await Arrange(person, (game, player) =>
			{
				// The mine's 1 ore and 2 credits only (RB p.11), with no Q.I.C. and nothing to convert: a planet of one of the
				// Tinkeroids' 1-step types (LF p.7-8) is paid with the free step, and would cost 3 ore more without it
				NothingToConvert(player);
				(player.State.Resources.Ores, player.State.Resources.Credits) = (1, 2);
				var oneStepTypes = StandardTypes.Except(player.State.ThreeStepPlanetTypes!).ToList();
				Assert.Equal(4, oneStepTypes.Count);
				// Every other free planet in reach is taken, so the one kept is the only one to build on
				var inReach = FreePlanetsInReach(game, player);
				var only = inReach.FirstOrDefault(h => h.PlanetType is { } type && oneStepTypes.Contains(type)) ?? inReach.First();
				only.PlanetType = oneStepTypes[0];
				TakeAllBut(game, inReach, only);
				planet = only.Id;
			});

			var activePlayer = await ActivePlayer(person);
			Assert.Equal("PI - Tinkering: Mine with 1 free step", (string)Offered(activePlayer, ActionType.TinkeroidsUseTinkeringTile)["description"]!);
			// Without the free step the same planet is not payable: the engine refuses a plain mine there (the view's plain
			// Colonize lists every planet in reach, whatever its cost), and accepts it with the step's 3 ore given
			Assert.False(await AcceptedOnACopy(person, new ColonizePlanetAction { TargetHexId = planet }));
			await Arrange(person, (_, player) => player.State.Resources.Ores = 4);
			Assert.True(await AcceptedOnACopy(person, new ColonizePlanetAction { TargetHexId = planet }));
			await Arrange(person, (_, player) => player.State.Resources.Ores = 1);

			await Play(person, UseTinkeringTile, handled: true);
			Assert.Equal(new[] { planet }, ClickableHexes(Offered(await ActivePlayer(person), ActionType.ColonizePlanet)));
		}

		[Theory]
		[InlineData(TinkeringTileType.MineWithOneFreeStep)]
		[InlineData(TinkeringTileType.ChargeFourPower)]
		[InlineData(TinkeringTileType.OneQic)]
		public async Task TheTileOfferMatchesWhatTheEngineAccepts(TinkeringTileType tile)
		{
			var person = await StartTinkeroidsWith(tile);
			var chosen = GameDocumentSerializer.ToJson(await server.GameData.GetGame(gameId));
			// LF p.13: 1terra is a "Build a Mine" action, so it owes a mine; 4pw and q owe nothing
			var owesAMine = tile == TinkeringTileType.MineWithOneFreeStep;

			// With the round's resources
			var (offered, available, accepted) = await TileAction(person);
			Assert.Equal(offered, available);
			if (owesAMine)
			{
				Assert.True(!offered || accepted, "offered, yet the engine refuses it");
				// Resources for any mine in reach: a mine can follow, so the offer is the engine's acceptance
				await Arrange(person, (_, player) =>
					(player.State.Resources.Ores, player.State.Resources.Credits, player.State.Resources.Qic) = (10, 10, 3));
				Assert.Equal((true, true, true), await TileAction(person));
			}
			else
			{
				Assert.Equal((true, true), (offered, accepted));
			}

			// The refused states, each from the game as it stood after the choice
			var refusedStates = new List<Action<GaiaProjectGame, PlayerInGame>>
			{
				// RB p.16, LF p.13: once a round
				(_, player) => player.Actions.HasUsedPlanetaryInstitute = true,
				// No tile on the board
				(_, player) => player.State.CurrentTinkeringTile = null,
			};
			if (owesAMine)
			{
				// RB p.11: eight mines; the resources would pay for a ninth
				refusedStates.Add((_, player) =>
				{
					player.State.Buildings.Mines = BuildingUtils.NumMines;
					(player.State.Resources.Ores, player.State.Resources.Credits, player.State.Resources.Qic) = (10, 10, 3);
				});
			}
			foreach (var refused in refusedStates)
			{
				await server.GameData.SaveGame(GameDocumentSerializer.FromJson<GaiaProjectGame>(chosen));
				await Arrange(person, refused);
				Assert.Equal((false, false, false), await TileAction(person));
			}
		}

		[Fact]
		[Trait("Kind", "Other")]
		public async Task AStateWithoutTilesShowsNothingNew()
		{
			// Call 3: a Tinkeroids state stored before the tiles, as game T's, has none: no choice, no action, no new key
			var person = await StartSolo(Race.Tinkeroids, (_, player) => player.State.TinkeringTiles = null);

			foreach (var viewer in new[] { person, null })
			{
				var view = await View(viewer);
				var state = State(view, Race.Tinkeroids);
				Assert.False(state.ContainsKey("tinkeringTiles"));
				Assert.False(state.ContainsKey("currentTinkeringTile"));
				Assert.Equal(JTokenType.Null, state["planetaryInstituteActionSpace"]!.Type);
				AssertNoPendingDecision(view["activePlayer"]!);
			}
			AssertTheTileActionIsNotOffered(await ActivePlayer(person));
		}

		private static readonly string UseTinkeringTile = $$"""{"Type":{{(int)ActionType.TinkeroidsUseTinkeringTile}}}""";

		/// <summary>The Tinkeroids' solo game, at their first turn of round 1, with this tile chosen.</summary>
		private async Task<string> StartTinkeroidsWith(TinkeringTileType tile)
		{
			var person = await StartSolo(Race.Tinkeroids);
			await Play(person, $$"""{"Type":{{(int)ActionType.ChooseTinkeringTile}},"Tile":{{(int)tile}}}""", handled: true);
			Assert.Equal(person, (await server.GameData.GetGame(gameId)).ActivePlayerId);
			return person;
		}

		/// <summary>
		/// Whether the tile's action is offered to the person, whether its space on the board reads available, and whether the
		/// engine accepts it, played on a copy of the stored game.
		/// </summary>
		private async Task<(bool offered, bool available, bool accepted)> TileAction(string person)
		{
			var offers = (JArray)(await ActivePlayer(person))["availableActions"]!;
			Assert.NotEmpty(offers);
			var offered = offers.Any(a => (int)a["type"]! == (int)ActionType.TinkeroidsUseTinkeringTile);
			var space = State(await View(person), Race.Tinkeroids)["planetaryInstituteActionSpace"]!;
			Assert.Equal(("planetary-institute", (int)Race.Tinkeroids), ((string)space["kind"]!, (int)space["type"]!));
			return (offered, (bool)space["isAvailable"]!, await AcceptedOnACopy(person, new TinkeroidsUseTinkeringTileAction()));
		}

		private static void AssertTheTileActionIsNotOffered(JToken activePlayer)
		{
			Assert.NotEmpty((JArray)activePlayer["availableActions"]!);
			Assert.DoesNotContain((JArray)activePlayer["availableActions"]!, a => (int)a["type"]! == (int)ActionType.TinkeroidsUseTinkeringTile);
		}

		private static void AssertNoPendingDecision(JToken activePlayer) =>
			Assert.True(activePlayer["pendingDecision"] is null or { Type: JTokenType.Null }, $"a pending decision: {activePlayer["pendingDecision"]}");

		/// <summary>
		/// The Automa's turn is played with the end of the person's, who is active again in the same round once any charge of
		/// power the Automa's structure offers them is declined.
		/// </summary>
		private async Task DeclineTheAutomasCharges(string person)
		{
			// An Automa card turn builds or upgrades at most one structure, so more than 3 offers would mean a loop
			var declines = 0;
			while ((await ActivePlayer(person))["pendingDecision"] is JObject decision && (int)decision["type"]! == (int)PendingDecisionType.ChargePower)
			{
				Assert.True(++declines <= 3, "the person is still asked to charge power after 3 declines");
				await Play(person, $$"""{"Type":{{(int)ActionType.ChargePower}},"Accepted":false}""", handled: true);
			}
		}

		private static JToken Hex(JToken view, string hexId) =>
			view["boardState"]!["map"]!["sectors"]!.SelectMany(s => s["hexes"]!).Single(h => (string)h["id"]! == hexId);

		private static readonly PlanetType[] StandardTypes =
		{
			PlanetType.Terra, PlanetType.Swamp, PlanetType.Desert, PlanetType.Oxide, PlanetType.Titanium, PlanetType.Volcanic, PlanetType.Ice,
		};

		private static readonly string SpaceGiantsBuildMine = $$"""{"Type":{{(int)ActionType.SpaceGiantsBuildMine}}}""";

		private static string MineOn(string hexId) => $$"""{"Type":{{(int)ActionType.ColonizePlanet}},"HexId":"{{hexId}}","AndPass":false}""";

		private static string UpgradeToTheInstitute(bool andPass) =>
			$$"""{"Type":{{(int)ActionType.UpgradeExistingStructure}},"HexId":"I4-0","TargetBuilding":{{(int)BuildingType.PlanetaryInstitute}},"AndPass":{{(andPass ? "true" : "false")}}}""";

		/// <summary>
		/// A solo game of the robot's fixture for this faction, the Geodens as the Automa: the faction's mine on its starting
		/// planet (the protoplanet I4-0 for the Space Giants and the Moweyds, the asteroids I2-0 for the Darkanians), or the
		/// Tinkeroids' institute on the asteroids I2-0, then a booster, then the sorted incomes of round 1, if any. Returns the
		/// person, who plays first in round 1 (the Tinkeroids after their choice of tile). The stored game can be changed first.
		/// </summary>
		private async Task<string> StartSolo(Race race, Action<GaiaProjectGame, PlayerInGame>? beforeTheSetup = null)
		{
			var (fixture, startingHex) = race switch
			{
				Race.SpaceGiants => ("lost-fleet-solo-space-giants.json", "I4-0"),
				Race.Moweyds => ("lost-fleet-solo-moweyds.json", "I4-0"),
				// LF p.13: the Tinkeroids place their planetary institute, on asteroids
				Race.Tinkeroids => ("lost-fleet-solo-tinkeroids.json", "I2-0"),
				_ => ("lost-fleet-solo-darkanians.json", "I2-0"),
			};
			await Create(fixture, null,
				"\"factionSelectionMode\":0,\"turnOrderSelectionMode\":0,\"auction\":false,\"rotateSectorsInSetup\":false,\"mapShape\":2,\"startingVPs\":10"
				+ LostFleet + ",\"automa\":{\"faction\":11,\"difficulty\":1}",
				solo: true);
			var person = PlayerOf(await server.GameData.GetGame(gameId), race);
			if (beforeTheSetup != null)
			{
				await Arrange(person, beforeTheSetup);
			}
			await Play(person, PlaceOn(startingHex));
			var booster = (int)Offered(await ActivePlayer(person), ActionType.SelectStartingRoundBooster)["interactionState"]!["clickableRoundBoosters"]![0]!;
			await Play(person, $$"""{"Type":{{(int)ActionType.SelectStartingRoundBooster}},"Booster":{{booster}}}""");
			// The Tinkeroids' institute gives power and a power token (LF p.13), sorted by them at each round's income
			while ((await ActivePlayer(person))["pendingDecision"] is JObject decision && (int)decision["type"]! == (int)PendingDecisionType.SortIncomes)
			{
				var incomes = decision["powerIncomes"]!.Concat(decision["powerTokenIncomes"]!).Select(i => (int)i["id"]!);
				await Play(person, $$"""{"Type":{{(int)ActionType.SortIncomes}},"SortedIncomes":[{{string.Join(",", incomes)}}]}""");
			}
			var game = await server.GameData.GetGame(gameId);
			Assert.Equal(GamePhase.Rounds, game.CurrentPhaseId);
			Assert.Equal(person, game.ActivePlayer.Id);
			return person;
		}

		/// <summary>No Q.I.C., ore, credits or knowledge, and every power token in area I: nothing to pay with or convert.</summary>
		private static void NothingToConvert(PlayerInGame player)
		{
			var resources = player.State.Resources;
			(resources.Qic, resources.Ores, resources.Credits, resources.Knowledge) = (0, 0, 0, 0);
			var power = resources.Power;
			(power.Bowl1, power.Bowl2, power.Bowl3) = (power.Bowl1 + power.Bowl2 + power.Bowl3, 0, 0);
		}

		/// <summary>The action is not offered, other moves are, and the space on the Exploration board is still free.</summary>
		private async Task<JToken> AssertTheActionIsNotOffered(string person)
		{
			var activePlayer = await ActivePlayer(person);
			Assert.NotEmpty((JArray)activePlayer["availableActions"]!);
			Assert.DoesNotContain((JArray)activePlayer["availableActions"]!, a => (int)a["type"]! == (int)ActionType.SpaceGiantsBuildMine);
			Assert.True((bool)State(await View(person), Race.SpaceGiants)["raceActionSpace"]!["isAvailable"]!);
			return activePlayer;
		}

		/// <summary>
		/// The free planets within the player's range of a planet of theirs, read from the stored map: no Q.I.C. counted, unless
		/// the range they add is given.
		/// </summary>
		private static List<Hex> FreePlanetsInReach(GaiaProjectGame game, PlayerInGame player, int extraRange = 0)
		{
			var hexes = game.BoardState.Map.Hexes;
			var own = hexes.Where(h => h.Buildings.Any(b => b.PlayerId == player.Id)).ToList();
			return hexes
				.Where(h => h.PlanetType.HasValue && !h.Buildings.Any() && own.Any(o => MapService.Distance(o, h) <= player.State.NavigationRange + extraRange))
				.ToList();
		}

		/// <summary>An Automa mine on every planet of the list but those kept.</summary>
		private static void TakeAllBut(GaiaProjectGame game, IEnumerable<Hex> planets, params Hex[] kept)
		{
			var automa = game.Players.Single(p => p.IsAutoma);
			foreach (var hex in planets.Except(kept))
			{
				hex.Buildings.Add(Building.Factory.Create(BuildingType.Mine, automa, hex.Id, hex.PlanetType));
			}
		}

		/// <summary>The player's mine on the hex becomes this structure, and the player's counts follow.</summary>
		private static void Replace(GaiaProjectGame game, PlayerInGame player, string hexId, BuildingType type)
		{
			var hex = game.BoardState.Map.Hexes.Single(h => h.Id == hexId);
			var mine = hex.Buildings.Single(b => b.PlayerId == player.Id && b.Type == BuildingType.Mine);
			hex.Buildings.Remove(mine);
			hex.Buildings.Add(Building.Factory.Create(type, player, hex.Id, hex.PlanetType));
			var buildings = player.State.Buildings;
			buildings.Mines--;
			switch (type)
			{
				case BuildingType.TradingStation:
					buildings.TradingStations++;
					break;
				case BuildingType.PlanetaryInstitute:
					buildings.PlanetaryInstitute = true;
					break;
				default:
					throw new ArgumentOutOfRangeException(nameof(type), type, "Only a trading station or an institute here");
			}
		}

		/// <summary>Changes the stored game and the stored state of this player.</summary>
		private async Task Arrange(string playerId, Action<GaiaProjectGame, PlayerInGame> change)
		{
			var game = await server.GameData.GetGame(gameId);
			change(game, game.GetPlayer(playerId));
			await server.GameData.SaveGame(game);
		}

		/// <summary>Whether the engine accepts the move, played on a copy of the stored game.</summary>
		private async Task<bool> AcceptedOnACopy(string playerId, PlayerAction action)
		{
			var copy = new InMemoryGameData();
			copy.CopyFrom(server.GameData);
			action.PlayerId = playerId;
			var manager = new GameManager(NullLogger<GameManager>.Instance, copy, new UserManager(new InMemoryUserData()));
			return (await manager.HandleAction(gameId, action)).Handled;
		}

		/// <summary>The Tinkeroids, then the Moweyds, on the robot's Lost Fleet board with the row of the terraforming board named.</summary>
		private Task CreateTinkeroidsAndMoweyds() =>
			Create("lost-fleet-2p.json", setup =>
			{
				setup["factions"] = new JsonArray((int)Race.Tinkeroids, (int)Race.Moweyds);
				setup["terraformingRow"] = new JsonArray(0, 1, 2, 3, 4, 5, 6);
				NameTheBaseTiles(setup);
			}, TwoPlayerOptions + LostFleet);

		/// <summary>The base round boosters and round scoring tiles, as BaseFactionsTests names them: no new tile of slice 5 is drawn.</summary>
		private static void NameTheBaseTiles(JsonObject setup)
		{
			setup["roundBoosters"] = new JsonArray(0, 1, 2, 3, 4);
			setup["roundScoringTiles"] = new JsonArray(0, 1, 2, 3, 4, 5);
		}

		/// <summary>
		/// Posts CreateGame with these options and the fixture's dictated setup, its keys changed (no setup when the fixture is
		/// null), and stops there: the setup is left to the test. A 2-player game seats the creator and the other user.
		/// </summary>
		private async Task Create(string? fixture, Action<JsonObject>? keys, string options, bool solo = false)
		{
			var (creator, invited) = GamesTests.CreatorAndOther(users);
			var setup = "";
			if (fixture != null)
			{
				var node = JsonNode.Parse(File.ReadAllText(Path.Combine(DictatedSetupTests.RepositoryRoot(), "scripts", "fixtures", "setups", fixture)))!.AsObject();
				keys?.Invoke(node);
				setup = $",\"setup\":{node.ToJsonString()}";
			}
			var playerIds = solo ? "[]" : $"[\"{invited}\"]";
			var command = $"{{\"playerIds\":{playerIds},\"options\":{{{options},\"gameName\":\"new factions\"}}{setup}}}";
			using var created = await server.Send(HttpMethod.Post, $"{Games}/CreateGame", creator, command);
			var body = await created.Content.ReadAsStringAsync();
			Assert.True(created.StatusCode == HttpStatusCode.OK, $"CreateGame: {(int)created.StatusCode} {body}");
			gameId = (string)JsonContract.Parse(body)["id"]!;
		}

		private static string PlayerOf(GaiaProjectGame game, Race race) => game.Players.Single(p => p.RaceId == race).Id;

		/// <summary>The planets of this type with no building on them, read from the stored map.</summary>
		private static string[] FreeHexes(GaiaProjectGame game, PlanetType type) =>
			game.BoardState.Map.Hexes.Where(h => h.PlanetType == type && !h.Buildings.Any()).Select(h => h.Id).OrderBy(id => id, StringComparer.Ordinal).ToArray();

		private static string[] ClickableHexes(JToken offer) =>
			offer["interactionState"]!["clickableHexes"]!.Select(h => (string)h["id"]!).OrderBy(id => id, StringComparer.Ordinal).ToArray();

		private const string ChosenInTurnOrder =
			"\"factionSelectionMode\":1,\"turnOrderSelectionMode\":0,\"auction\":false,\"rotateSectorsInSetup\":false,\"mapShape\":1,\"startingVPs\":10";

		/// <summary>The factions picked in turn order and put up for auction.</summary>
		private const string PickedForTheAuction =
			"\"factionSelectionMode\":1,\"turnOrderSelectionMode\":0,\"auction\":true,\"rotateSectorsInSetup\":false,\"mapShape\":1,\"startingVPs\":10";

		private static string SelectRace(Race race) => $$"""{"Type":{{(int)ActionType.SelectRace}},"Race":{{(int)race}}}""";

		/// <summary>The factions the active player is offered to pick, in order of their numbers.</summary>
		private async Task<List<int>> OfferedRaces()
		{
			var active = (await server.GameData.GetGame(gameId)).ActivePlayer.Id;
			var offer = Offered(await ActivePlayer(active), ActionType.SelectRace);
			return offer["interactionState"]!["availableRaces"]!.Select(r => (int)r).OrderBy(r => r).ToList();
		}

		private static string PlaceOn(string hexId) => $$"""{"Type":{{(int)ActionType.PlaceInitialStructure}},"HexId":"{{hexId}}"}""";

		private static JToken Offered(JToken activePlayer, ActionType type) =>
			((JArray)activePlayer["availableActions"]!).Single(a => (int)a["type"]! == (int)type);

		private static JObject State(JToken view, Race race) =>
			(JObject)((JArray)view["players"]!).Single(p => (int?)p["raceId"] == (int)race)["state"]!;

		private static PlanetType[] ThreeStepTypes(JToken view, Race race) =>
			State(view, race)["threeStepPlanetTypes"]!.Select(t => (PlanetType)(int)t).ToArray();

		private static int[] TerraformingRow(JToken view) =>
			view["boardState"]!["terraformingRow"]!.Select(t => (int)t).ToArray();

		private static void AssertNoStateHasTheKey(JToken view)
		{
			Assert.All((JArray)view["players"]!, p => Assert.False(((JObject)p["state"]!).ContainsKey("threeStepPlanetTypes"), (string)p["id"]!));
		}

		/// <summary>The game view, as this user sees it; null for an anonymous visitor.</summary>
		private async Task<JToken> View(string? viewer)
		{
			using var response = await server.Send(HttpMethod.Get, $"{Games}/Game/{gameId}", viewer);
			var body = await response.Content.ReadAsStringAsync();
			Assert.True(response.StatusCode == HttpStatusCode.OK, $"Game: {(int)response.StatusCode} {body}");
			return JsonContract.Parse(body);
		}

		/// <summary>The view's active player, who must be this user.</summary>
		private async Task<JToken> ActivePlayer(string playerId)
		{
			var activePlayer = (await View(playerId))["activePlayer"]!;
			Assert.Equal(playerId, (string)activePlayer["id"]!);
			return activePlayer;
		}

		private async Task Play(string playerId, string action)
		{
			using var response = await server.Send(HttpMethod.Post, $"{Games}/Action/{gameId}", playerId, action);
			var body = await response.Content.ReadAsStringAsync();
			Assert.True(response.StatusCode == HttpStatusCode.OK && (bool)JsonContract.Parse(body)["handled"]!, $"{action}: {(int)response.StatusCode} {body}");
		}

		private async Task Play(string playerId, string action, bool handled)
		{
			var answer = await Post(playerId, action);
			Assert.True((bool)answer["handled"]! == handled, $"{action}: {answer}, expected handled {handled}");
		}

		/// <summary>The Action route's answer, which must be a 200.</summary>
		private async Task<JToken> Post(string playerId, string action)
		{
			using var response = await server.Send(HttpMethod.Post, $"{Games}/Action/{gameId}", playerId, action);
			var body = await response.Content.ReadAsStringAsync();
			Assert.True(response.StatusCode == HttpStatusCode.OK, $"{action}: {(int)response.StatusCode} {body}");
			return JsonContract.Parse(body);
		}
	}
}
