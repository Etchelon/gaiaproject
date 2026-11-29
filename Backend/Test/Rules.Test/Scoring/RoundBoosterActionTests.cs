using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Players;
using Rules.Test.Scenario;
using static Rules.Test.Scenario.RuleSteps;
using static Rules.Test.Scoring.ScoringSteps;
using Xunit;

namespace Rules.Test.Scoring
{
	/// <summary>
	/// The special actions of boosters 4 and 5 (RB p.16, p.23), in the 2-player game, the Terrans holding the booster from
	/// the setup. Terra is 1 terraforming step from Oxide and Ice and 2 from Volcanic (RB p.12). Hexes (RB p.4): the Oxide
	/// planet 4-4 touches the Titanium planet 4-0, the Volcanic planet 1-17 touches the Oxide planet 1-18; from the Terrans'
	/// planets the Transdim planet 2-17 is 3 spaces away, the Ice planet 2-7 4 and the Oxide planet 2-16 5.
	/// </summary>
	public class RoundBoosterActionTests
	{
		[Fact]
		[Trait("Rule", "BOOST-03")]
		public void ABoostersSpecialActionIsUsedOncePerRound()
		{
			// RB p.16: a special action once per round. The Terrans use booster 4 for a mine on 4-4; after the Taklons pass,
			// in their next turn of the same round, the booster's action is refused
			var g = WithBoosterFour().PlaceBuilding(Race.Terrans, "4-0", BuildingType.Mine);
			g.Play(Race.Terrans, new UseRoundBoosterAction());
			g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = "4-4" });
			g.Play(Race.Terrans, new PassTurnAction());
			g.Play(Race.Taklons, Pass(FreeBooster(g)));

			g.Refuses(Race.Terrans, new UseRoundBoosterAction(), "already used your round booster");
		}

		[Fact]
		[Trait("Rule", "BOOST-08")]
		public void BoosterFourBuildsAMineWithOneFreeTerraformingStep()
		{
			// RB p.23: booster 4's action is a mine with 1 free terraforming step; RB p.11: the mine costs 1 ore and 2 credits.
			// The Oxide planet 4-4, 1 step from Terra, costs the mine alone
			var g = WithBoosterFour().PlaceBuilding(Race.Terrans, "4-0", BuildingType.Mine);
			var before = g.Player(Race.Terrans).State.Resources.Clone();

			g.Play(Race.Terrans, new UseRoundBoosterAction());
			g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = "4-4" });

			var after = g.Player(Race.Terrans).State.Resources;
			g.Expect("Terrans ore spent", 1, before.Ores - after.Ores);
			g.Expect("Terrans credits spent", 2, before.Credits - after.Credits);
			g.Expect("structure on 4-4", BuildingType.Mine, g.Hex("4-4").Buildings.Single().Type);
		}

		[Fact]
		[Trait("Rule", "BOOST-08")]
		public void WithBoosterFourFurtherTerraformingStepsArePaid()
		{
			// RB p.23: extra steps can be paid; RB p.12: at level 0 of terraforming a step costs 3 ore. The Volcanic planet 1-17
			// is 2 steps from Terra: 1 free, 1 paid, and the mine: 3 + 1 ore
			var g = WithBoosterFour().PlaceBuilding(Race.Terrans, "1-18", BuildingType.Mine);
			var before = g.Player(Race.Terrans).State.Resources.Clone();

			g.Play(Race.Terrans, new UseRoundBoosterAction());
			g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = "1-17" });

			var after = g.Player(Race.Terrans).State.Resources;
			g.Expect("Terrans ore spent", 4, before.Ores - after.Ores);
			g.Expect("Terrans credits spent", 2, before.Credits - after.Credits);
		}

		[Fact]
		[Trait("Rule", "BOOST-08")]
		[Trait("Status", "KnownBug")]
		public void BoosterFoursActionCannotBeCombinedWithAnotherAction()
		{
			// RB p.23: the action is a mine and cannot be combined with another action. Having taken it, the Terrans cannot
			// upgrade their mine on 3-16 instead, though they could pay it
			var g = WithBoosterFour();
			g.Play(Race.Terrans, new UseRoundBoosterAction());

			g.Refuses(Race.Terrans, UpgradeTo("3-16", BuildingType.TradingStation), "mine");
		}

		[Fact]
		[Trait("Rule", "BOOST-10")]
		public void BoosterFiveAddsThreeToTheRangeOfAMine()
		{
			// RB p.11: at level 0 of navigation the basic range is 1; RB p.23: booster 5's action adds 3. The Ice planet 2-7, 4
			// spaces away, is refused without it and built with it
			var g = WithBoosterFive();
			g.Refuses(Race.Terrans, new ColonizePlanetAction { TargetHexId = "2-7" }, "range");

			g.Play(Race.Terrans, new UseRoundBoosterAction());
			g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = "2-7" });

			g.Expect("structure on 2-7", BuildingType.Mine, g.Hex("2-7").Buildings.Single().Type);
		}

		[Fact]
		[Trait("Rule", "BOOST-10")]
		public void BoosterFiveAddsNoMoreThanThree()
		{
			// RB p.23: range 1 + 3 = 4. The Oxide planet 2-16, 5 spaces away, stays out of range
			var g = WithBoosterFive();
			g.Play(Race.Terrans, new UseRoundBoosterAction());

			g.Refuses(Race.Terrans, new ColonizePlanetAction { TargetHexId = "2-16" }, "range");
		}

		[Fact]
		[Trait("Rule", "BOOST-10")]
		public void BoosterFiveAddsThreeToTheRangeOfAGaiaProject()
		{
			// RB p.23: the action may start a Gaia project instead. The Terrans start with a Gaiaformer (level 1 of the Gaia
			// Project area, RB p.6) and 6 power tokens for it (FAQ errata to RB p.12). The Transdim planet 2-17, 3 spaces away,
			// is refused without the booster and taken with it
			var g = WithBoosterFive();
			g.Refuses(Race.Terrans, new StartGaiaProjectAction { HexId = "2-17" }, "range");

			g.Play(Race.Terrans, new UseRoundBoosterAction());
			g.Play(Race.Terrans, new StartGaiaProjectAction { HexId = "2-17" });

			g.Expect("structure on 2-17", BuildingType.Gaiaformer, g.Hex("2-17").Buildings.Single().Type);
		}

		[Fact]
		[Trait("Rule", "BOOST-10")]
		[Trait("Status", "KnownBug")]
		public void BoosterFivesActionCannotBeCombinedWithAnotherAction()
		{
			// RB p.23: the action is a mine or a Gaia project and cannot be combined with another action. Having taken it, the
			// Terrans cannot research instead, though they have the knowledge
			var g = WithBoosterFive().Edit(Race.Terrans, state => state.Resources.Knowledge = 4);
			g.Play(Race.Terrans, new UseRoundBoosterAction());

			g.Refuses(Race.Terrans, new ResearchTechnologyAction { TrackId = ResearchTrackType.Economy }, "mine");
		}

		/// <summary>The Terrans hold booster 4 in round 1, with resources for any mine.</summary>
		private static RuleGame WithBoosterFour()
		{
			return StartWithBoosters(
					RoundBoosterType.TerraformActionGainCredits, RoundBoosterType.GainOreGainKnowledge,
					RoundBoosterType.GainCreditsGainQic, RoundBoosterType.GainPowerTokensGainOre, RoundBoosterType.BoostRangeGainPower)
				.Edit(Race.Terrans, Plenty);
		}

		/// <summary>
		/// The Terrans hold booster 5 in round 1, with resources for any mine, no Q.I.C. to extend the range and their power
		/// tokens all in area I.
		/// </summary>
		private static RuleGame WithBoosterFive()
		{
			return StartWithBoosters(
					RoundBoosterType.BoostRangeGainPower, RoundBoosterType.GainOreGainKnowledge,
					RoundBoosterType.GainCreditsGainQic, RoundBoosterType.GainPowerTokensGainOre, RoundBoosterType.TerraformActionGainCredits)
				.Edit(Race.Terrans, state =>
				{
					Plenty(state);
					state.Resources.Qic = 0;
					SetPower(state, 6, 0, 0);
				});
		}

		private static void Plenty(PlayerState state)
		{
			state.Resources.Ores = 10;
			state.Resources.Credits = 10;
		}
	}
}
