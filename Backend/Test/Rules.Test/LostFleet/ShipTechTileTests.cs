using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Board;
using GaiaProject.Engine.Model.Decisions;
using Rules.Test.Scenario;
using Rules.Test.Technology;
using Xunit;
using static Rules.Test.Scenario.RuleSteps;

namespace Rules.Test.LostFleet
{
	/// <summary>
	/// Taking the standard tech tile of a spaceship (LF p.10, p.13), and the two tiles that are complete in themselves (LF
	/// p.15; LF art Boards/TechTiles). The pieces of the boards (Boards.LostFleetShips): with 2 players the T F Mars holds a
	/// stack of the mine tile (ImmediateMineWith2Steps), the Eclipse a stack of the range tile (PassiveRange1), the Twilight
	/// none; on the solo board the Rebellion holds a stack of the 1 ore and 3 knowledge tile (Immediate1Ore3Knowledge). The
	/// 2-player games are on the board of Boards.LostFleet in round 1, the Terrans (range 1) playing first: their starting
	/// mines stand on 1-7 and 3-16, the Xenos' on 1-8, 2-10 and 3-18, next to 3-16. The Ice planet 3-12 is 2 spaces from
	/// 3-16 and 3 or more from every other Terrans planet; the Twilight on I1-0 is 2 spaces from 1-7; the Ice planet 4-8 is
	/// 4 spaces from both Terrans planets; the Terra planet 4-15 is 5 spaces from them. The solo games are of the Terrans
	/// against an Itars Automa. A shuttle is put on a ship by editing the stored game.
	/// </summary>
	public class ShipTechTileTests
	{
		private const StandardTechnologyTileType RangeTile = StandardTechnologyTileType.PassiveRange1;
		private const StandardTechnologyTileType OreKnowledgeTile = StandardTechnologyTileType.Immediate1Ore3Knowledge;

		/// <summary>An Ice planet 2 spaces from the Terrans' 3-16, farther from their 1-7.</summary>
		private const string TwoAway = "3-12";
		/// <summary>An Ice planet 4 spaces from both Terrans planets.</summary>
		private const string FourAway = "4-8";
		/// <summary>A Terra planet 5 spaces from both Terrans planets.</summary>
		private const string FiveAway = "4-15";

		[Fact]
		[Trait("Rule", "LF-SHIP-41")]
		public void AShuttleOnAShipAddsItsTileToTheChoice()
		{
			// LF p.10: with a shuttle on the Eclipse the Terrans may take its tile when they upgrade to a research lab, and
			// then advance 1 level in a research area of their choosing (here Economy, for no knowledge)
			var g = WithShuttle(Start(), Race.Terrans, Spaceship.Eclipse);
			g.Expect("tiles in reach of the Terrans", RangeTile.ToString(), InReach(g, Race.Terrans));
			g.Expect("tiles in reach of the Xenos", "", InReach(g, Race.Xenos));
			UpgradeToResearchLab(g, Race.Terrans, "3-16");

			g.Play(Race.Terrans, TechSteps.Standard(RangeTile));
			g.Expect("Terrans' tech tiles", RangeTile.ToString(), string.Join(",", g.Player(Race.Terrans).State.StandardTechnologyTiles.Select(t => t.Id)));
			g.Expect("tiles of the Eclipse's stack", (4, 3), Stack(g, Spaceship.Eclipse));
			var decision = g.Player(Race.Terrans).Actions.PendingDecision as FreeTechnologyStepDecision;
			g.Expect("Terrans decision", true, decision != null);
			g.Expect("areas the step is restricted to", null, decision!.ResearchableTechnologies);

			var knowledge = g.Player(Race.Terrans).State.Resources.Knowledge;
			var level = ResearchLevel(g, Race.Terrans, ResearchTrackType.Economy);
			g.Play(Race.Terrans, new ResearchTechnologyAction { TrackId = ResearchTrackType.Economy });
			g.Expect("Terrans level in Economy", level + 1, ResearchLevel(g, Race.Terrans, ResearchTrackType.Economy));
			g.Expect("Terrans' knowledge spent", 0, knowledge - g.Player(Race.Terrans).State.Resources.Knowledge);
			g.Expect("Terrans decision after the step", PendingDecisionType.PerformConversionOrPassTurn, g.Player(Race.Terrans).Actions.PendingDecision?.Type);
			g.Play(Race.Terrans, new PassTurnAction());
			g.Expect("active player after the turn", Race.Xenos, g.ActiveRace);
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-41")]
		public void WithoutAShuttleThereTheTileIsRefused()
		{
			// LF p.10: only a shuttle on that spaceship opens its tile; one on another ship, or another player's, does not
			var g = WithShuttle(WithShuttle(Start(), Race.Terrans, Spaceship.Twilight), Race.Xenos, Spaceship.Eclipse);
			UpgradeToResearchLab(g, Race.Terrans, "3-16");

			var refusal = g.Refuses(Race.Terrans, TechSteps.Standard(RangeTile), "You need an Exploration Shuttle on the Eclipse to take its tech tile.");
			g.Expect("refused without an exception", true, refusal.Clean);
			g.Expect("tiles of the Eclipse's stack", (4, 4), Stack(g, Spaceship.Eclipse));

			var tile = ChooseTileBelow(g, Race.Terrans, ResearchTrackType.Terraformation);
			g.Expect("Terrans' tech tiles", tile.ToString(), string.Join(",", g.Player(Race.Terrans).State.StandardTechnologyTiles.Select(t => t.Id)));
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-41")]
		public void EveryPlayerWithAShuttleThereMayTakeOne()
		{
			// LF p.2: a stack of 4; LF p.10 limits the federation token only, so both players take one (the author's call 5).
			// RB p.13 (TILE-STD-02): nobody takes a second tile of a kind, a ship's tile included
			var g = WithShuttle(WithShuttle(Start(), Race.Terrans, Spaceship.Eclipse), Race.Xenos, Spaceship.Eclipse);
			UpgradeToResearchLab(g, Race.Terrans, "3-16");
			g.Play(Race.Terrans, TechSteps.Standard(RangeTile));
			g.Play(Race.Terrans, new ResearchTechnologyAction { TrackId = ResearchTrackType.Economy });
			g.Play(Race.Terrans, new PassTurnAction());

			UpgradeToResearchLab(g, Race.Xenos, "3-18");
			g.Play(Race.Xenos, TechSteps.Standard(RangeTile));
			g.Play(Race.Xenos, new ResearchTechnologyAction { TrackId = ResearchTrackType.Economy });
			g.Play(Race.Xenos, new PassTurnAction());
			g.Expect("Xenos' tech tiles", RangeTile.ToString(), string.Join(",", g.Player(Race.Xenos).State.StandardTechnologyTiles.Select(t => t.Id)));
			g.Expect("tiles of the Eclipse's stack", (4, 2), Stack(g, Spaceship.Eclipse));

			UpgradeToResearchLab(g, Race.Terrans, "1-7");
			var refusal = g.Refuses(Race.Terrans, TechSteps.Standard(RangeTile), "already have this tile");
			g.Expect("refused without an exception", true, refusal.Clean);
			g.Expect("tiles of the Eclipse's stack after the refusal", (4, 2), Stack(g, Spaceship.Eclipse));
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-41")]
		public void TheRebellionsActionMayTakeTheShipsOwnTile()
		{
			// LF p.13: the Rebellion's "Gain a Tech Tile" (3 Q.I.C.) may take the tile of a ship the player has a shuttle on,
			// its own included; LF p.10: then a research step of the player's choice
			var g = WithShuttle(Solo().Edit(Race.Terrans, state => state.Resources.Qic = 3), Race.Terrans, Spaceship.Rebellion);
			g.Play(Race.Terrans, new ShipActionAction { Ship = Spaceship.Rebellion, Space = 1 });

			g.Play(Race.Terrans, TechSteps.Standard(OreKnowledgeTile));
			g.Expect("Terrans' tech tiles", OreKnowledgeTile.ToString(), string.Join(",", g.Player(Race.Terrans).State.StandardTechnologyTiles.Select(t => t.Id)));
			g.Expect("tiles of the Rebellion's stack", (4, 3), Stack(g, Spaceship.Rebellion));
			g.Expect("Terrans decision", PendingDecisionType.FreeTechnologyStep, g.Player(Race.Terrans).Actions.PendingDecision?.Type);
			var level = ResearchLevel(g, Race.Terrans, ResearchTrackType.Science);
			g.Play(Race.Terrans, new ResearchTechnologyAction { TrackId = ResearchTrackType.Science });
			g.Expect("Terrans level in Science", level + 1, ResearchLevel(g, Race.Terrans, ResearchTrackType.Science));
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-42")]
		public void OneOreAndThreeKnowledgeAtOnce()
		{
			// LF art Boards/TechTiles/TEClfOreKnw.webp: 1 ore and 3 knowledge at once, taken after an upgrade
			var g = WithShuttle(Solo(), Race.Terrans, Spaceship.Rebellion);
			UpgradeToResearchLab(g, Race.Terrans, "3-16");
			var before = g.Player(Race.Terrans).State.Resources.Clone();
			g.Play(Race.Terrans, TechSteps.Standard(OreKnowledgeTile));
			var after = g.Player(Race.Terrans).State.Resources;
			g.Expect("Terrans' ore gained", 1, after.Ores - before.Ores);
			g.Expect("Terrans' knowledge gained", 3, after.Knowledge - before.Knowledge);
			g.Expect("Terrans' credits gained", 0, after.Credits - before.Credits);
			g.Expect("Terrans' Q.I.C. gained", 0, after.Qic - before.Qic);

			// The tile gives no income: two games alike but for the tile (given by the shortcut) earn the same next round,
			// passing with the same booster, one neither game's players hold
			var with = SoloWithAQuietAutoma().GiveTechnologyTile(Race.Terrans, (int)OreKnowledgeTile, advanced: false);
			var without = SoloWithAQuietAutoma();
			var booster = FreeBoosters(with).First(FreeBoosters(without).Contains);
			var withIncome = IncomeOfNextRound(with, Race.Terrans, booster);
			var withoutIncome = IncomeOfNextRound(without, Race.Terrans, booster);
			with.Expect("income the tile adds", new IncomeGained(0, 0, 0, 0, 0), withIncome.Minus(withoutIncome));
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-43")]
		public void TheRangeTileAddsOneToTheBasicRange()
		{
			// LF p.15: the basic range is 1 higher. The Terrans' Q.I.C. are set to 0: 1 Q.I.C. adds 2 range (RB p.11), which
			// would reach these hexes without the tile
			var before = NoQic(Start());
			before.Expect("Terrans' range without the tile", 1, before.Player(Race.Terrans).State.NavigationRange);
			before.Expect("refused without an exception", true, before.Refuses(Race.Terrans, Mine(TwoAway), "out of range").Clean);
			before.Expect("refused without an exception", true, before.Refuses(Race.Terrans, Explore(Spaceship.Twilight), "out of range").Clean);

			var mine = WithRangeTile(NoQic(Start()));
			mine.Expect("Terrans' range with the tile", 2, mine.Player(Race.Terrans).State.NavigationRange);
			mine.Play(Race.Terrans, Mine(TwoAway));
			mine.Expect("Terrans' structure on 3-12", BuildingType.Mine, mine.Hex(TwoAway).Buildings.Single().Type);

			var explore = WithRangeTile(NoQic(Start()));
			explore.Play(Race.Terrans, Explore(Spaceship.Twilight));
			explore.Expect("Terrans' shuttles on the Twilight", 1, Ship(explore, Spaceship.Twilight).Shuttles.Count(s => s.PlayerId == explore.Player(Race.Terrans).Id));

			// RB p.23: the booster's +3 range comes on top of the basic range, so a planet 5 spaces away is in range
			var boosted = WithRangeTile(NoQic(WithTheRangeBooster(RuleGame.StartLostFleet(Race.Terrans, Race.Xenos))));
			boosted.Play(Race.Terrans, new UseRoundBoosterAction());
			boosted.Expect("Terrans' range with the booster", 5, boosted.Player(Race.Terrans).State.NavigationRange);
			boosted.Play(Race.Terrans, Mine(FiveAway));
			boosted.Expect("Terrans' structure on 4-15", BuildingType.Mine, boosted.Hex(FiveAway).Buildings.Single().Type);

			// The planet 4 spaces away takes 2 Q.I.C. without the tile (1 + 2 + 2) and 1 with it (2 + 2)
			var twoQic = Start().Edit(Race.Terrans, state => state.Resources.Qic = 2);
			twoQic.Play(Race.Terrans, Mine(FourAway));
			twoQic.Expect("Terrans' Q.I.C. left without the tile", 0, twoQic.Player(Race.Terrans).State.Resources.Qic);
			var oneQic = WithRangeTile(Start().Edit(Race.Terrans, state => state.Resources.Qic = 2));
			oneQic.Play(Race.Terrans, Mine(FourAway));
			oneQic.Expect("Terrans' Q.I.C. left with the tile", 1, oneQic.Player(Race.Terrans).State.Resources.Qic);
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-43")]
		public void ACoveredRangeTileGivesNothing()
		{
			// LF p.15: the range is higher "as long as the tile is not covered by an Advanced Tech tile"
			var g = NoQic(Start());
			TechSteps.GiveAdvancedTile(g, Race.Terrans, AdvancedTechnologyTileType.Immediate2PointsPerMine, RangeTile);
			g.Expect("Terrans' range", 1, g.Player(Race.Terrans).State.NavigationRange);
			g.Expect("refused without an exception", true, g.Refuses(Race.Terrans, Mine(TwoAway), "out of range").Clean);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void ATileThatLiesNowhereIsRefused()
		{
			// A base game has no ship tile
			var baseGame = RuleGame.Start(Race.Terrans, Race.Xenos).SkipSetupWithDefaults();
			UpgradeToResearchLab(baseGame, Race.Terrans, "3-16");
			baseGame.Expect("refused without an exception", true, baseGame.Refuses(Race.Terrans, TechSteps.Standard(RangeTile), "not available").Clean);
			baseGame.Expect("refused without an exception", true, baseGame.Refuses(Race.Terrans, TechSteps.Standard((StandardTechnologyTileType)99), "not available").Clean);
			baseGame.Expect("tiles in reach of the Terrans in a base game", "", InReach(baseGame, Race.Terrans));

			var g = WithShuttle(Start(), Race.Terrans, Spaceship.Eclipse);
			UpgradeToResearchLab(g, Race.Terrans, "3-16");
			g.Expect("refused without an exception", true, g.Refuses(Race.Terrans, TechSteps.Standard((StandardTechnologyTileType)99), "not available").Clean);

			// The stack emptied
			g.EditGame(game => Ship(game, Spaceship.Eclipse).TechTiles.Remaining = 0);
			g.Expect("refused without an exception", true, g.Refuses(Race.Terrans, TechSteps.Standard(RangeTile), "not available").Clean);

			// Ships without a stack, as in a game stored before the ships held tiles
			g.EditGame(game => game.BoardState.LostFleet.Ships.ForEach(s => s.TechTiles = null));
			g.Expect("refused without an exception", true, g.Refuses(Race.Terrans, TechSteps.Standard(RangeTile), "not available").Clean);
			g.Expect("tiles in reach of the Terrans", "", InReach(g, Race.Terrans));
		}

		private static RuleGame Start() => RuleGame.StartLostFleet(Race.Terrans, Race.Xenos).SkipSetupWithDefaults();

		private static RuleGame Solo() => RuleGame.StartLostFleetSolo(Race.Terrans, Race.Itars).SkipSetupWithDefaults();

		/// <summary>
		/// A solo game whose Automa cannot explore a ship nor cover a space before round 3, nor build next to the Terrans: its
		/// decks of rounds 1 and 2, shuffled at creation, are arranged to cards that upgrade or research. The round boosters,
		/// dealt at random, are arranged to the same five in every such game.
		/// </summary>
		private static RuleGame SoloWithAQuietAutoma()
		{
			return RuleGame.StartLostFleetSolo(Race.Terrans, Race.Itars)
				.EditGame(game => game.BoardState.RoundBoosters.AvailableRoundBooster = new[]
					{
						RoundBoosterType.BoostRangeGainPower, RoundBoosterType.GainOreGainKnowledge, RoundBoosterType.GainCreditsGainQic,
						RoundBoosterType.GainPowerTokensGainOre, RoundBoosterType.TerraformActionGainCredits,
					}
					.Select(id => new RoundBoosters.RoundBoosterTile { Id = id })
					.ToArray())
				.SkipSetupWithDefaults()
				.EditGame(game =>
				{
					foreach (var deck in game.GetPlayer(PlayerInGame.AutomaId).Automa.Decks.Take(2))
					{
						deck.Cards = new List<int> { 1, 2, 10, 11, 3, 7, 15, 17 };
					}
				});
		}

		private static List<RoundBoosterType> FreeBoosters(RuleGame g) =>
			g.Game.BoardState.RoundBoosters.AvailableRoundBooster.Where(b => !b.IsTaken).Select(b => b.Id).ToList();

		private static RuleGame NoQic(RuleGame g) => g.Edit(Race.Terrans, state => state.Resources.Qic = 0);

		/// <summary>The Terrans take the Eclipse's range tile by the shortcut. No rule runs.</summary>
		private static RuleGame WithRangeTile(RuleGame g) => g.GiveTechnologyTile(Race.Terrans, (int)RangeTile, advanced: false);

		/// <summary>
		/// The race's structure on the hex becomes a trading station (shortcut), then is upgraded to a research lab with 3 ore
		/// and 5 credits given (RB p.13); the power offers this makes are accepted. The race then chooses a tech tile.
		/// </summary>
		private static void UpgradeToResearchLab(RuleGame g, Race race, string hexId)
		{
			g.PlaceBuilding(race, hexId, BuildingType.TradingStation).Edit(race, state =>
			{
				state.Resources.Ores += 3;
				state.Resources.Credits += 5;
			});
			g.Play(race, UpgradeTo(hexId, BuildingType.ResearchLab));
			AnswerOffers(g);
			g.Expect($"{race} decision after the upgrade", PendingDecisionType.ChooseTechnologyTile, g.Player(race).Actions.PendingDecision?.Type);
		}

		/// <summary>The active player accepts the power offers that wait for them, one after the other.</summary>
		private static void AnswerOffers(RuleGame g)
		{
			while (g.Game.ActivePlayer?.Actions.PendingDecision is ChargePowerDecision)
			{
				g.Play(g.ActiveRace, new ChargePowerAction { Accepted = true });
			}
		}

		/// <summary>Puts the race's shuttle on the ship's lowest free space. No rule runs.</summary>
		private static RuleGame WithShuttle(RuleGame g, Race race, Spaceship ship)
		{
			var playerId = g.Player(race).Id;
			return g.EditGame(game =>
			{
				var state = Ship(game, ship);
				state.Shuttles.Add(new ShuttleOnShip { PlayerId = playerId, Space = LostFleetRules.LowestFreeSpace(state) });
			});
		}

		/// <summary>The Terrans (1-7, 3-16) take booster 5, whose action gives +3 range; the Xenos (1-8, 2-10, 3-18) another.</summary>
		private static RuleGame WithTheRangeBooster(RuleGame g)
		{
			return g
				.EditGame(game => game.BoardState.RoundBoosters.AvailableRoundBooster = new[]
					{
						RoundBoosterType.BoostRangeGainPower, RoundBoosterType.GainOreGainKnowledge, RoundBoosterType.GainCreditsGainQic,
						RoundBoosterType.GainPowerTokensGainOre, RoundBoosterType.TerraformActionGainCredits,
					}
					.Select(id => new RoundBoosters.RoundBoosterTile { Id = id })
					.ToArray())
				.SkipSetup(
					new Dictionary<Race, string[]>
					{
						[Race.Terrans] = new[] { "1-7", "3-16" },
						[Race.Xenos] = new[] { "1-8", "2-10", "3-18" },
					},
					new Dictionary<Race, RoundBoosterType>
					{
						[Race.Terrans] = RoundBoosterType.BoostRangeGainPower,
						[Race.Xenos] = RoundBoosterType.GainOreGainKnowledge,
					});
		}

		private static ShipState Ship(GaiaProjectGame game, Spaceship ship) => game.BoardState.LostFleet.Ships.Single(s => s.Id == ship);

		private static ShipState Ship(RuleGame g, Spaceship ship) => Ship(g.Game, ship);

		private static (int Total, int Remaining) Stack(RuleGame g, Spaceship ship)
		{
			var tiles = Ship(g, ship).TechTiles;
			return (tiles.Total, tiles.Remaining);
		}

		private static string InReach(RuleGame g, Race race) => string.Join(",", LostFleetRules.TechTilesInReach(g.Game, g.Player(race)));

		private static ColonizePlanetAction Mine(string hexId) => new() { TargetHexId = hexId };

		private static ExploreSpaceshipAction Explore(Spaceship ship) => new() { Ship = ship };
	}
}
