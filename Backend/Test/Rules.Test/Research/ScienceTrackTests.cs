using GaiaProject.Engine.Enums;
using Rules.Test.Scenario;
using static Rules.Test.Scenario.RuleSteps;
using Xunit;

namespace Rules.Test.Research
{
	/// <summary>
	/// The Science area (RB p.22). The game of ResearchSteps; an income is what the level adds to the next round's income
	/// (ResearchSteps.IncomeAddedByLevel).
	/// </summary>
	public class ScienceTrackTests
	{
		[Fact]
		[Trait("Rule", "RESEARCH-31")]
		public void LevelOneEarnsOneKnowledge()
		{
			// RB p.22: level 1, 1 knowledge each income phase
			var (g, income) = ResearchSteps.IncomeAddedByLevel(ResearchTrackType.Science, 1);

			g.Expect("income of Science level 1", new IncomeGained(0, 0, 1, 0, 0), income);
		}

		[Fact]
		[Trait("Rule", "RESEARCH-32")]
		public void LevelTwoEarnsTwoKnowledge()
		{
			// RB p.22: level 2, 2 knowledge each income phase
			var (g, income) = ResearchSteps.IncomeAddedByLevel(ResearchTrackType.Science, 2);

			g.Expect("income of Science level 2", new IncomeGained(0, 0, 2, 0, 0), income);
		}

		[Fact]
		[Trait("Rule", "RESEARCH-33")]
		public void LevelThreeEarnsThreeKnowledge()
		{
			// RB p.22: level 3, 3 knowledge each income phase
			var (g, income) = ResearchSteps.IncomeAddedByLevel(ResearchTrackType.Science, 3);

			g.Expect("income of Science level 3", new IncomeGained(0, 0, 3, 0, 0), income);
		}

		[Fact]
		[Trait("Rule", "RESEARCH-34")]
		public void LevelFourEarnsFourKnowledge()
		{
			// RB p.22: level 4, 4 knowledge each income phase
			var (g, income) = ResearchSteps.IncomeAddedByLevel(ResearchTrackType.Science, 4);

			g.Expect("income of Science level 4", new IncomeGained(0, 0, 4, 0, 0), income);
		}

		[Fact]
		[Trait("Rule", "RESEARCH-35")]
		public void LevelFiveGivesNineKnowledgeAtOnce()
		{
			// RB p.22: level 5, 9 knowledge at once. The Terrans spend their 4 knowledge on the step, then gain 9
			var g = ResearchSteps.Start();

			ResearchSteps.StepTo(g, ResearchTrackType.Science, 5);

			g.Expect("Terrans knowledge after the step", 9, g.Player(Race.Terrans).State.Resources.Knowledge);
		}

		[Fact]
		[Trait("Rule", "RESEARCH-35")]
		public void LevelFiveEarnsNoIncome()
		{
			// RB p.22: at level 5 the income of level 4 is no longer received, and level 5 has none
			var (g, income) = ResearchSteps.IncomeAddedByLevel(ResearchTrackType.Science, 5);

			g.Expect("income of Science level 5", new IncomeGained(0, 0, 0, 0, 0), income);
		}
	}
}
