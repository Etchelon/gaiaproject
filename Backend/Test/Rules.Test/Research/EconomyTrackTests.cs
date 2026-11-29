using GaiaProject.Engine.Enums;
using Rules.Test.Scenario;
using static Rules.Test.Scenario.RuleSteps;
using Xunit;

namespace Rules.Test.Research
{
	/// <summary>
	/// The Economy area (RB p.22). The game of ResearchSteps; an income is what the level adds to the next round's income
	/// (ResearchSteps.IncomeAddedByLevel).
	/// </summary>
	public class EconomyTrackTests
	{
		[Fact]
		[Trait("Rule", "RESEARCH-26")]
		public void LevelOneEarnsTwoCreditsAndChargesOnePower()
		{
			// RB p.22: level 1, each income phase 2 credits and 1 power charged
			var (g, income) = ResearchSteps.IncomeAddedByLevel(ResearchTrackType.Economy, 1);

			g.Expect("income of Economy level 1", new IncomeGained(0, 2, 0, 0, 1), income);
		}

		[Fact]
		[Trait("Rule", "RESEARCH-27")]
		public void LevelTwoEarnsOneOreTwoCreditsAndChargesTwoPower()
		{
			// RB p.22: level 2, each income phase 1 ore, 2 credits and 2 power charged
			var (g, income) = ResearchSteps.IncomeAddedByLevel(ResearchTrackType.Economy, 2);

			g.Expect("income of Economy level 2", new IncomeGained(1, 2, 0, 0, 2), income);
		}

		[Fact]
		[Trait("Rule", "RESEARCH-28")]
		public void LevelThreeEarnsOneOreThreeCreditsAndChargesThreePower()
		{
			// RB p.22: level 3, each income phase 1 ore, 3 credits and 3 power charged
			var (g, income) = ResearchSteps.IncomeAddedByLevel(ResearchTrackType.Economy, 3);

			g.Expect("income of Economy level 3", new IncomeGained(1, 3, 0, 0, 3), income);
		}

		[Fact]
		[Trait("Rule", "RESEARCH-29")]
		public void LevelFourEarnsTwoOreFourCreditsAndChargesFourPower()
		{
			// RB p.22: level 4, each income phase 2 ore, 4 credits and 4 power charged
			var (g, income) = ResearchSteps.IncomeAddedByLevel(ResearchTrackType.Economy, 4);

			g.Expect("income of Economy level 4", new IncomeGained(2, 4, 0, 0, 4), income);
		}

		[Fact]
		[Trait("Rule", "RESEARCH-30")]
		public void LevelFiveGivesThreeOreSixCreditsAndChargesSixPowerAtOnce()
		{
			// RB p.22: level 5, 3 ore and 6 credits at once and 6 power charged. All the Terrans' tokens are in area I, so the 6
			// charges move 6 tokens to area II (RB p.17)
			var g = ResearchTo(ResearchSteps.Start(), Race.Terrans, ResearchTrackType.Economy, 0, 4)
				.Edit(Race.Terrans, state => SetPower(state, 12, 0, 0));

			var before = ResearchSteps.StepTo(g, ResearchTrackType.Economy, 5);

			var after = g.Player(Race.Terrans).State.Resources;
			g.Expect("Terrans ore gained", 3, after.Ores - before.Resources.Ores);
			g.Expect("Terrans credits gained", 6, after.Credits - before.Resources.Credits);
			ExpectPower(g, Race.Terrans, 6, 6, 0);
		}

		[Fact]
		[Trait("Rule", "RESEARCH-30")]
		public void LevelFiveEarnsNoIncome()
		{
			// RB p.22: at level 5 the income of level 4 is no longer received, and level 5 has none
			var (g, income) = ResearchSteps.IncomeAddedByLevel(ResearchTrackType.Economy, 5);

			g.Expect("income of Economy level 5", new IncomeGained(0, 0, 0, 0, 0), income);
		}
	}
}
