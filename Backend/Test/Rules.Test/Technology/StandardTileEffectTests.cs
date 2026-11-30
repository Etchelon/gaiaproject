using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Players;
using Rules.Test.Scenario;
using static Rules.Test.Scenario.RuleSteps;
using Xunit;

namespace Rules.Test.Technology
{
	/// <summary>
	/// What the standard tech tiles do (RB p.2, p.24). The game of TechSteps. A tile taken by play is paid by the Q.I.C. action of
	/// 4 Q.I.C. (RB p.23); an income is what the tile adds to the next round's income against the same game without it.
	/// Planets: the Ice planet 3-12 and the Oxide planet 4-4; the Gaia planet 3-6, 2 spaces from 3-16.
	/// </summary>
	public class StandardTileEffectTests
	{
		private const RoundBoosterType IncomeBooster = RoundBoosterType.TerraformActionGainCredits;

		[Fact]
		[Trait("Rule", "TILE-STD-06")]
		public void OneOreAndOneQicAtOnce()
		{
			// RB p.2, p.13: the tile below Navigation, 1 ore and 1 Q.I.C. at once. The Terrans stand at level 1 of Navigation,
			// so the step to level 2 brings no Q.I.C. of its own (RB p.22)
			var g = WithTileAction(TechSteps.Start().Edit(Race.Terrans, state => state.ResearchAdvancements.Single(a => a.Track == ResearchTrackType.Navigation).Steps = 1));
			var before = g.Player(Race.Terrans).State.Resources.Clone();

			g.Play(Race.Terrans, TechSteps.Standard(StandardTechnologyTileType.Immediate1Ore1Qic));

			var after = g.Player(Race.Terrans).State.Resources;
			g.Expect("Terrans ore gained", 1, after.Ores - before.Ores);
			g.Expect("Terrans Q.I.C. gained", 1, after.Qic - before.Qic);
		}

		[Fact]
		[Trait("Rule", "TILE-STD-07")]
		public void OneKnowledgePerPlanetTypeAtOnce()
		{
			// RB p.2, p.24: 1 knowledge per planet type colonized. Terra, Ice (3-12) and Oxide (4-4): 3. The step in Artificial
			// Intelligence gives Q.I.C., not knowledge (RB p.22)
			var g = WithTileAction(TechSteps.Start()
				.PlaceBuilding(Race.Terrans, "3-12", BuildingType.Mine)
				.PlaceBuilding(Race.Terrans, "4-4", BuildingType.Mine));
			var knowledge = g.Player(Race.Terrans).State.Resources.Knowledge;

			g.Play(Race.Terrans, TechSteps.Standard(StandardTechnologyTileType.Immediate1KnowledgePerPlanetType));

			g.Expect("Terrans knowledge gained", 3, g.Player(Race.Terrans).State.Resources.Knowledge - knowledge);
		}

		[Fact]
		[Trait("Rule", "TILE-STD-08")]
		public void SevenVpAtOnce()
		{
			// RB p.2: 7 VP at once. The step in the Gaia Project area gives power tokens, not VP (RB p.22)
			var g = WithTileAction(TechSteps.Start());
			var points = g.Player(Race.Terrans).State.Points;

			g.Play(Race.Terrans, TechSteps.Standard(StandardTechnologyTileType.Immediate7Points));

			g.Expect("Terrans VP gained", 7, g.Player(Race.Terrans).State.Points - points);
		}

		[Fact]
		[Trait("Rule", "TILE-STD-09")]
		public void IncomeOfOneOreAndOnePowerCharged()
		{
			// RB p.2, p.10: an income of 1 ore and 1 power charged
			var (g, income) = IncomeAddedBy(StandardTechnologyTileType.Income1Ore1Power);

			g.Expect("income of the tile", new IncomeGained(1, 0, 0, 0, 1), income);
		}

		[Fact]
		[Trait("Rule", "TILE-STD-10")]
		public void IncomeOfOneKnowledgeAndOneCredit()
		{
			// RB p.24: an income of 1 knowledge and 1 credit
			var (g, income) = IncomeAddedBy(StandardTechnologyTileType.Income1Knowledge1Coin);

			g.Expect("income of the tile", new IncomeGained(0, 1, 1, 0, 0), income);
		}

		[Fact]
		[Trait("Rule", "TILE-STD-11")]
		public void IncomeOfFourCredits()
		{
			// RB p.2, p.5: an income of 4 credits
			var (g, income) = IncomeAddedBy(StandardTechnologyTileType.Income4Coins);

			g.Expect("income of the tile", new IncomeGained(0, 4, 0, 0, 0), income);
		}

		[Fact]
		[Trait("Rule", "TILE-STD-12")]
		public void ThreeVpForEachMineOnAGaiaPlanet()
		{
			// RB p.8, p.24: 3 VP each time a mine goes on a Gaia planet. The Gaia planet 3-6 takes 1 Q.I.C. (RB p.11) and 1 more
			// for range (RB p.11); round 1's tile scores terraforming, which a Gaia planet does not need (RB p.24)
			var g = TechSteps.Start()
				.GiveTechnologyTile(Race.Terrans, (int)StandardTechnologyTileType.Passive3PointsPerGaiaPlanet, advanced: false)
				.Edit(Race.Terrans, state => state.Resources.Qic = 2);
			var points = g.Player(Race.Terrans).State.Points;

			g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = "3-6" });

			g.Expect("Terrans VP gained", 3, g.Player(Race.Terrans).State.Points - points);
		}

		[Fact]
		[Trait("Rule", "TILE-STD-13")]
		public void ThePlanetaryInstituteIsWorthFourPowerInAFederation()
		{
			// RB p.24: the planetary institute and the academies are worth 4 power; RB p.14: a federation needs 7. The planetary
			// institute on 3-16, a trading station on 3-18 and a mine on 3-12, joined by a satellite on 3-14: 3 + 2 + 1 = 6 is
			// refused; with the tile, 4 + 2 + 1 = 7 forms it
			var g = TechSteps.Start()
				.PlaceBuilding(Race.Terrans, "3-16", BuildingType.PlanetaryInstitute)
				.PlaceBuilding(Race.Terrans, "3-18", BuildingType.TradingStation)
				.PlaceBuilding(Race.Terrans, "3-12", BuildingType.Mine);
			g.Refuses(Race.Terrans, TechSteps.BigBuildingsFederation(), "enough power");
			WithTileAction(g);
			g.Play(Race.Terrans, TechSteps.Standard(StandardTechnologyTileType.PassiveBigBuildingsWorth4Power));
			g.Play(Race.Terrans, new ResearchTechnologyAction { TrackId = ResearchTrackType.Science });
			g.Play(Race.Terrans, new PassTurnAction());
			g.Play(Race.Taklons, Pass(FreeBooster(g)));

			g.Play(Race.Terrans, TechSteps.BigBuildingsFederation());

			g.Expect("Terrans federations", 1, g.Player(Race.Terrans).State.Federations.Count);
		}

		[Fact]
		[Trait("Rule", "TILE-STD-14")]
		public void TheSpecialActionChargesFourPowerOncePerRound()
		{
			// RB p.2, p.5: special action, charge 4 power; RB p.16: once per round. Areas 2/4/2: 2 tokens go from I to II
			// (0/6/2), 2 from II to III (0/4/4), RB p.17. After the Taklons pass the Terrans cannot use it again
			var g = TechSteps.Start()
				.GiveTechnologyTile(Race.Terrans, (int)StandardTechnologyTileType.ActionGain4Power, advanced: false)
				.Edit(Race.Terrans, state => SetPower(state, 2, 4, 2));

			g.Play(Race.Terrans, UsePowerTile);
			ExpectPower(g, Race.Terrans, 0, 4, 4);
			g.Play(Race.Terrans, new PassTurnAction());
			g.Play(Race.Taklons, Pass(FreeBooster(g)));

			g.Refuses(Race.Terrans, UsePowerTile, "already used");
		}

		private static UseTechnologyTileAction UsePowerTile => new() { TileId = (int)StandardTechnologyTileType.ActionGain4Power };

		/// <summary>The Terrans play the Q.I.C. action for a tech tile, with 4 Q.I.C. given.</summary>
		private static RuleGame WithTileAction(RuleGame g)
		{
			g.Edit(Race.Terrans, state => state.Resources.Qic = 4);
			g.Play(Race.Terrans, new QicAction { ActionId = QicActionType.GainTechnologyTile });
			return g;
		}

		/// <summary>The next round's income with the tile, given by the shortcut, less the same income without it.</summary>
		private static (RuleGame Game, IncomeGained Added) IncomeAddedBy(StandardTechnologyTileType tile)
		{
			var g = TechSteps.Start().GiveTechnologyTile(Race.Terrans, (int)tile, advanced: false);
			var with = IncomeOfNextRound(g, Race.Terrans, IncomeBooster);
			var without = IncomeOfNextRound(TechSteps.Start(), Race.Terrans, IncomeBooster);
			return (g, with.Minus(without));
		}
	}
}
