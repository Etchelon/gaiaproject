using GaiaProject.Engine.Enums;
using Rules.Test.Scenario;
using Xunit;

namespace Rules.Test.Research
{
	/// <summary>The Artificial Intelligence area (RB p.22). The game of ResearchSteps.</summary>
	public class ArtificialIntelligenceTrackTests
	{
		[Fact]
		[Trait("Rule", "RESEARCH-16")]
		public void LevelOneGivesOneQicAtOnce()
		{
			// RB p.22: level 1, 1 Q.I.C. at once
			var g = ResearchSteps.Start();

			var before = ResearchSteps.StepTo(g, ResearchTrackType.ArtificialIntelligence, 1);

			g.Expect("Terrans Q.I.C. gained", 1, g.Player(Race.Terrans).State.Resources.Qic - before.Resources.Qic);
		}

		[Fact]
		[Trait("Rule", "RESEARCH-17")]
		public void LevelTwoGivesOneQicAtOnce()
		{
			// RB p.22: level 2, 1 Q.I.C. at once
			var g = ResearchSteps.Start();

			var before = ResearchSteps.StepTo(g, ResearchTrackType.ArtificialIntelligence, 2);

			g.Expect("Terrans Q.I.C. gained", 1, g.Player(Race.Terrans).State.Resources.Qic - before.Resources.Qic);
		}

		[Fact]
		[Trait("Rule", "RESEARCH-18")]
		public void LevelThreeGivesTwoQicsAtOnce()
		{
			// RB p.22: level 3, 2 Q.I.C. at once
			var g = ResearchSteps.Start();

			var before = ResearchSteps.StepTo(g, ResearchTrackType.ArtificialIntelligence, 3);

			g.Expect("Terrans Q.I.C. gained", 2, g.Player(Race.Terrans).State.Resources.Qic - before.Resources.Qic);
		}

		[Fact]
		[Trait("Rule", "RESEARCH-19")]
		public void LevelFourGivesTwoQicsAtOnce()
		{
			// RB p.22: level 4, 2 Q.I.C. at once
			var g = ResearchSteps.Start();

			var before = ResearchSteps.StepTo(g, ResearchTrackType.ArtificialIntelligence, 4);

			g.Expect("Terrans Q.I.C. gained", 2, g.Player(Race.Terrans).State.Resources.Qic - before.Resources.Qic);
		}

		[Fact]
		[Trait("Rule", "RESEARCH-20")]
		public void LevelFiveGivesFourQicsAtOnce()
		{
			// RB p.22: level 5, 4 Q.I.C. at once
			var g = ResearchSteps.Start();

			var before = ResearchSteps.StepTo(g, ResearchTrackType.ArtificialIntelligence, 5);

			g.Expect("Terrans Q.I.C. gained", 4, g.Player(Race.Terrans).State.Resources.Qic - before.Resources.Qic);
		}
	}
}
