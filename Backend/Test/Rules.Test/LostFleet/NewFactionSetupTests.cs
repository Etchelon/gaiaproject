using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Commands;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Board;
using Rules.Test.Scenario;
using Xunit;
using static Rules.Test.Races.RaceSteps;

namespace Rules.Test.LostFleet
{
	/// <summary>
	/// The first structures of the four new factions (LF p.7, p.8, p.13): each starts on its own kind of planet, the
	/// Tinkeroids with their planetary institute and the others with a mine, placed in the second of the three stages of
	/// LF p.8; the Moweyds also start with a shuttle on the T F Mars. The board is Boards.LostFleet: asteroids on I2-0 and
	/// I6-0, a protoplanet on I4-0, the T F Mars on I3-0; the Terrans start on 1-7 and 3-16.
	/// </summary>
	public class NewFactionSetupTests
	{
		[Fact]
		[Trait("Kind", "Other")]
		public void TheBoardHoldsTheStartingHexes()
		{
			// The hexes the tests of this class place on, read from the board: a change of the board fails here
			var g = RuleGame.StartLostFleet(Race.Darkanians, Race.Terrans);

			g.Expect("planet on I2-0", PlanetType.Asteroids, g.Hex("I2-0").PlanetType);
			g.Expect("planet on I6-0", PlanetType.Asteroids, g.Hex("I6-0").PlanetType);
			g.Expect("planet on I4-0", PlanetType.Protoplanet, g.Hex("I4-0").PlanetType);
			g.Expect("ship on I3-0", Spaceship.TFMars, g.Hex("I3-0").Spaceship);
		}

		[Theory]
		[Trait("Rule", "LF-FACTION-08")]
		[InlineData(Race.Darkanians, "I2-0", "I4-0")]
		[InlineData(Race.Tinkeroids, "I2-0", "I4-0")]
		[InlineData(Race.Moweyds, "I4-0", "I2-0")]
		[InlineData(Race.SpaceGiants, "I4-0", "I2-0")]
		public void EachNewFactionStartsOnItsPlanet(Race faction, string hexId, string refusedHexId)
		{
			// LF p.13: the Darkanians and the Tinkeroids start on an asteroid, the Moweyds and the Space Giants on a
			// protoplanet. They have no home planet (LF p.7): a Desert planet, 1-8, is refused as well
			var g = AfterTheTerransMines(faction);

			var refusal = g.Refuses(faction, Mine(refusedHexId), "(LF p.13)");
			g.Expect("refusal answered by the engine", true, refusal.Clean);
			g.Refuses(faction, Mine("1-8"), "(LF p.13)");

			g.Play(faction, Mine(hexId));
			g.Expect($"owner of the structure on {hexId}", g.Player(faction).Id, g.Hex(hexId).Buildings.Single().PlayerId);
		}

		[Theory]
		[Trait("Rule", "LF-FACTION-09")]
		[InlineData(Race.Darkanians)]
		[InlineData(Race.Tinkeroids)]
		[InlineData(Race.Moweyds)]
		[InlineData(Race.SpaceGiants)]
		public void TheTinkeroidsStartWithTheirInstituteTheOthersWithAMine(Race faction)
		{
			// LF p.7, p.13: the Tinkeroids begin with their planetary institute, each other new faction with 1 mine
			var g = RuleGame.StartLostFleet(faction, Race.Terrans).SkipSetupWithDefaults();
			var player = g.Player(faction);
			var structures = g.Game.BoardState.Map.Hexes.SelectMany(h => h.Buildings).Where(b => b.PlayerId == player.Id).ToList();

			g.Expect($"{faction} structures on the map", 1, structures.Count);
			if (faction == Race.Tinkeroids)
			{
				g.Expect("structure on I2-0", BuildingType.PlanetaryInstitute, g.Hex("I2-0").Buildings.Single().Type);
				g.Expect("Tinkeroids planetary institute", true, player.State.Buildings.PlanetaryInstitute);
				g.Expect("Tinkeroids mines", 0, player.State.Buildings.Mines);
			}
			else
			{
				g.Expect($"{faction} structure", BuildingType.Mine, structures.Single().Type);
				g.Expect($"{faction} mines", 1, player.State.Buildings.Mines);
				g.Expect($"{faction} planetary institute", false, player.State.Buildings.PlanetaryInstitute);
			}
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-10")]
		public void TheFirstStructuresComeInThreeStages()
		{
			// LF p.8: 1) the base factions but the Ivits place their 2 or 3 mines as usual, 2) the new factions place their
			// structure in turn order from the first player, 3) the Ivits place their planetary institute.
			// (a) The Darkanians are first in turn order, yet the Terrans place both their mines before them; then the last
			// player in turn order chooses the first round booster (RB p.7)
			var a = RuleGame.StartLostFleet(Race.Darkanians, Race.Terrans);
			PlaceInOrder(a, (Race.Terrans, "1-7"), (Race.Terrans, "3-16"), (Race.Darkanians, "I2-0"));
			a.Expect("first to choose a round booster", Race.Terrans, a.ActiveRace);
			a.Expect("Terrans asked for a round booster", true, a.Player(Race.Terrans).Actions.PossibleActions.Contains(ActionType.SelectStartingRoundBooster));

			// (b) The same with the Terrans first in turn order
			var b = RuleGame.StartLostFleet(Race.Terrans, Race.Darkanians);
			PlaceInOrder(b, (Race.Terrans, "1-7"), (Race.Terrans, "3-16"), (Race.Darkanians, "I2-0"));

			// (c) Two new factions: one structure each, in turn order
			var c = RuleGame.StartLostFleet(Race.Tinkeroids, Race.Moweyds);
			PlaceInOrder(c, (Race.Tinkeroids, "I2-0"), (Race.Moweyds, "I4-0"));
			c.Expect("first to choose a round booster", Race.Moweyds, c.ActiveRace);

			// (d) The Ivits come after the new factions, with their planetary institute
			var d = RuleGame.StartLostFleet(Race.Darkanians, Race.Ivits);
			PlaceInOrder(d, (Race.Darkanians, "I2-0"), (Race.Ivits, "1-18"));
			d.Expect("structure of the Ivits on 1-18", BuildingType.PlanetaryInstitute, d.Hex("1-18").Buildings.Single().Type);

			// (e) Solo: the Automa, a base faction, places its 2 mines in stage 1, before the person's new faction
			var e = RuleGame.StartLostFleetSolo(Race.Moweyds, Race.Geodens);
			e.Expect("the Automa's mines after creation", 2, e.Game.Players.Single(p => p.IsAutoma).State.Buildings.Mines);
			e.Expect("first person to place", Race.Moweyds, e.ActiveRace);
			e.Expect("Moweyds asked to place", true, e.Player(Race.Moweyds).Actions.PossibleActions.Contains(ActionType.PlaceInitialStructure));

			// (f) Four seats, as a pure function: no game of 4 seats can be created before slice 9. The Xenos place their
			// third mine at the end of stage 1
			var fourSeats = new[]
			{
				new SeatedFaction("X", Race.Xenos, 4),
				new SeatedFaction("D", Race.Darkanians, 2),
				new SeatedFaction("T", Race.Terrans, 1),
				new SeatedFaction("I", Race.Ivits, 3),
			};
			Assert.Equal(new[] { "T", "X", "X", "T", "X", "D", "I" }, StartingPlacement.Order(fourSeats));
			var threeSeats = new[]
			{
				new SeatedFaction("M", Race.Moweyds, 1),
				new SeatedFaction("B", Race.Bescods, 2),
				new SeatedFaction("Tk", Race.Tinkeroids, 3),
			};
			Assert.Equal(new[] { "B", "B", "M", "Tk" }, StartingPlacement.Order(threeSeats));
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void TheFirstPlacerIsTheSameHoweverTheFactionsCame()
		{
			// A base game where the Ivits sit first: the second seat places first, however the factions came, as before the
			// order of LF p.8 was computed
			var dictated = RuleGame.Create(new CreateGameCommand
			{
				PlayerIds = new[] { RuleGame.SeatId(2) },
				Options = new GameOptions
				{
					GameName = "Dictated",
					FactionSelectionMode = RaceSelectionMode.Random,
					TurnOrderSelectionMode = TurnOrderSelectionMode.Assigned,
				},
				Setup = new DictatedSetup { Factions = new[] { Race.Ivits, Race.Terrans } },
			}, RuleGame.SeatId(1));
			dictated.Expect("first to place, factions dictated", RuleGame.SeatId(2), dictated.Game.ActivePlayerId);

			var chosen = RuleGame.StartWithoutRaces(2, new GameOptions { GameName = "Chosen", FactionSelectionMode = RaceSelectionMode.TurnOrder });
			chosen.PlayAs(RuleGame.SeatId(1), new SelectRaceAction { Race = Race.Ivits });
			chosen.PlayAs(RuleGame.SeatId(2), new SelectRaceAction { Race = Race.Terrans });
			chosen.Expect("first to place, factions chosen", RuleGame.SeatId(2), chosen.Game.ActivePlayerId);

			// In an auction the turn order is the races' order: the Ivits first. Whoever wins the Terrans places first,
			// whether the last bid took the Ivits or the Terrans
			var lastBidTookTheTerrans = Auction(Race.Ivits, Race.Terrans);
			lastBidTookTheTerrans.PlayAs(RuleGame.SeatId(1), new BidForRaceAction { Race = Race.Ivits, Points = 0 });
			lastBidTookTheTerrans.PlayAs(RuleGame.SeatId(2), new BidForRaceAction { Race = Race.Terrans, Points = 0 });
			lastBidTookTheTerrans.Expect("first to place, the Terrans won last", RuleGame.SeatId(2), lastBidTookTheTerrans.Game.ActivePlayerId);

			var lastBidTookTheIvits = Auction(Race.Ivits, Race.Terrans);
			lastBidTookTheIvits.PlayAs(RuleGame.SeatId(1), new BidForRaceAction { Race = Race.Terrans, Points = 0 });
			lastBidTookTheIvits.PlayAs(RuleGame.SeatId(2), new BidForRaceAction { Race = Race.Ivits, Points = 0 });
			lastBidTookTheIvits.Expect("first to place, the Ivits won last", RuleGame.SeatId(1), lastBidTookTheIvits.Game.ActivePlayerId);
			lastBidTookTheIvits.Expect("race of the first to place", Race.Terrans, lastBidTookTheIvits.ActiveRace);
		}

		[Theory]
		[Trait("Rule", "LF-PLANET-10")]
		[InlineData(Race.Moweyds)]
		[InlineData(Race.SpaceGiants)]
		public void AStartingStructureOnAProtoplanetGivesNoVictoryPoints(Race faction)
		{
			// LF p.10's 6 VP are for the "Build a Mine" action on a protoplanet; a starting structure is no such action
			var g = AfterTheTerransMines(faction);

			g.Play(faction, Mine("I4-0"));

			g.Expect($"{faction} VP", 10, g.Player(faction).State.Points);
		}

		[Theory]
		[Trait("Rule", "LF-PLANET-11")]
		[InlineData(Race.Darkanians)]
		[InlineData(Race.Tinkeroids)]
		public void AFactionThatStartsOnAsteroidsUsesUpNoGaiaformer(Race faction)
		{
			// LF p.7: a mine on asteroids uses up a Gaiaformer when it is built; a starting structure is not built, and these
			// factions start with no Gaiaformer unlocked
			var g = AfterTheTerransMines(faction);
			g.Expect($"{faction} Gaiaformers unlocked before", 0, g.Player(faction).State.Gaiaformers.Count(gf => gf.Unlocked));

			g.Play(faction, Mine("I2-0"));

			var gaiaformers = g.Player(faction).State.Gaiaformers;
			g.Expect($"{faction} Gaiaformers retired", 0, gaiaformers.Count(gf => gf.Retired));
			g.Expect($"{faction} Gaiaformers unlocked after", 0, gaiaformers.Count(gf => gf.Unlocked));
			g.Expect($"{faction} structure on I2-0", g.Player(faction).Id, g.Hex("I2-0").Buildings.Single().PlayerId);
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-13")]
		public void TheMoweydsStartWithAShuttleOnTheTFMars()
		{
			// LF p.13: the Moweyds start the game with an Exploration Shuttle on the T F Mars. It is no exploration: no VP,
			// no power (the author's call 2). With 2 players each player has 2 shuttles (LF p.8)
			var a = AfterTheTerransMines(Race.Moweyds);
			a.Expect("shuttles on the T F Mars before the Moweyds' mine", 0, TFMars(a).Shuttles.Count);

			a.Play(Race.Moweyds, Mine("I4-0"));

			var moweyds = a.Player(Race.Moweyds);
			var shuttle = TFMars(a).Shuttles.Single();
			a.Expect("owner of the shuttle on the T F Mars", moweyds.Id, shuttle.PlayerId);
			a.Expect("space of the Moweyds' shuttle", 1, shuttle.Space);
			a.Expect("Moweyds VP", 10, moweyds.State.Points);
			ExpectStartingPower(a, Race.Moweyds, 4, 4, 0);
			a.Expect("Moweyds shuttles left", 1, LostFleetRules.ShuttlesLeft(a.Game, moweyds));

			// (b) Solo: the Automa explored the T F Mars at setup, so the Moweyds' shuttle takes the next space
			var b = RuleGame.StartLostFleetSolo(Race.Moweyds, Race.HadschHallas, automaShip: Spaceship.TFMars);
			b.Play(Race.Moweyds, Mine("I4-0"));

			var shuttles = TFMars(b).Shuttles.OrderBy(s => s.Space).Select(s => (s.PlayerId, s.Space)).ToList();
			Assert.Equal(new[] { (PlayerInGame.AutomaId, 1), (b.Player(Race.Moweyds).Id, 2) }, shuttles);
			ExpectStartingPower(b, Race.Moweyds, 4, 4, 0);
			b.Expect("solo Moweyds VP", 10, b.Player(Race.Moweyds).State.Points);

			// (c) The other new factions start with no shuttle anywhere
			foreach (var (faction, hexId) in new[] { (Race.Darkanians, "I2-0"), (Race.Tinkeroids, "I2-0"), (Race.SpaceGiants, "I4-0") })
			{
				var c = AfterTheTerransMines(faction);
				c.Play(faction, Mine(hexId));
				var id = c.Player(faction).Id;
				c.Expect($"{faction} shuttles on the ships", 0, c.Game.BoardState.LostFleet.Ships.Sum(s => s.Shuttles.Count(sh => sh.PlayerId == id)));
			}
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void TheStartingShuttleIsLoggedAsAStart()
		{
			// LF p.13: the Moweyds start the game with the shuttle on the T F Mars; it is a placement, not an exploration
			// (the plan's call 11), so the log says so and never "Explores"
			var a = AfterTheTerransMines(Race.Moweyds);
			a.Play(Race.Moweyds, Mine("I4-0"));

			var messages = a.Game.GameLogs
				.SelectMany(log => new[] { log }.Concat(log.SubLogs ?? new List<GameLog>()))
				.Select(log => log.Message)
				.ToList();
			Assert.Contains("Starts the game with an Exploration Shuttle on the T F Mars.", messages);
			Assert.DoesNotContain(messages, m => m != null && m.Contains("Explores"));
		}

		/// <summary>A game of the faction, first in turn order, against the Terrans, who have placed their two mines (stage 1).</summary>
		private static RuleGame AfterTheTerransMines(Race faction)
		{
			var g = RuleGame.StartLostFleet(faction, Race.Terrans);
			PlaceInOrder(g, (Race.Terrans, "1-7"), (Race.Terrans, "3-16"));
			g.Expect($"{faction} after the Terrans' mines", faction, g.ActiveRace);
			return g;
		}

		/// <summary>Checks that each race is the active one in turn and plays its placement.</summary>
		private static void PlaceInOrder(RuleGame g, params (Race Race, string HexId)[] placements)
		{
			for (var k = 0; k < placements.Length; k++)
			{
				var (race, hexId) = placements[k];
				g.Expect($"placement {k + 1}", race, g.ActiveRace);
				g.Play(race, Mine(hexId));
			}
		}

		private static ShipState TFMars(RuleGame g) => LostFleetRules.Ship(g.Game, Spaceship.TFMars);

		private static RuleGame Auction(params Race[] races)
		{
			return RuleGame.StartWithoutRaces(races.Length, new GameOptions { GameName = "Auction", FactionSelectionMode = RaceSelectionMode.Random, Auction = true })
				.EditGame(game => game.Setup.AuctionState.AvailableRaces = new List<Race>(races));
		}
	}
}
