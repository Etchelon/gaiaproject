using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Players;
using Rules.Test.Scenario;
using static Rules.Test.Scenario.RuleSteps;
using Xunit;

namespace Rules.Test.Research
{
	/// <summary>
	/// The Navigation area (RB p.11, p.22). The game of ResearchSteps; distances from the Terrans' planets 1-7 and 3-16: the
	/// Desert planet 3-18 at 1, the Ice planet 3-12 at 2, the Oxide planet 1-18 at 3, the Ice planet 4-8 at 4, the Volcanic
	/// planet 2-1 at 5. Each range is checked with no Q.I.C., which would add range (RB p.11).
	/// </summary>
	public class NavigationTrackTests
	{
		[Fact]
		[Trait("Rule", "RESEARCH-05")]
		public void LevelZeroHasRangeOne()
		{
			// RB p.11, p.22: level 0, basic range 1
			var g = ResearchSteps.Start();

			ExpectBasicRange(g, inRange: "3-18", outOfRange: "3-12");
		}

		[Fact]
		[Trait("Rule", "RESEARCH-06")]
		public void LevelOneHasRangeOne()
		{
			// RB p.11, p.22: level 1, basic range 1
			var g = ResearchTo(ResearchSteps.Start(), Race.Terrans, ResearchTrackType.Navigation, 0, 1);

			ExpectBasicRange(g, inRange: "3-18", outOfRange: "3-12");
		}

		[Fact]
		[Trait("Rule", "RESEARCH-06")]
		public void LevelOneGivesOneQicAtOnce()
		{
			// RB p.22: level 1, 1 Q.I.C. at once
			var g = ResearchSteps.Start();

			var before = ResearchSteps.StepTo(g, ResearchTrackType.Navigation, 1);

			g.Expect("Terrans Q.I.C. gained", 1, g.Player(Race.Terrans).State.Resources.Qic - before.Resources.Qic);
		}

		[Fact]
		[Trait("Rule", "RESEARCH-07")]
		public void LevelTwoHasRangeTwo()
		{
			// RB p.11, p.22: level 2, basic range 2
			var g = ResearchTo(ResearchSteps.Start(), Race.Terrans, ResearchTrackType.Navigation, 0, 2);

			ExpectBasicRange(g, inRange: "3-12", outOfRange: "1-18");
		}

		[Fact]
		[Trait("Rule", "RESEARCH-08")]
		public void LevelThreeHasRangeTwo()
		{
			// RB p.11, p.22: level 3, basic range 2
			var g = ResearchTo(ResearchSteps.Start(), Race.Terrans, ResearchTrackType.Navigation, 0, 3);

			ExpectBasicRange(g, inRange: "3-12", outOfRange: "1-18");
		}

		[Fact]
		[Trait("Rule", "RESEARCH-08")]
		public void LevelThreeGivesOneQicAtOnce()
		{
			// RB p.22: level 3, 1 Q.I.C. at once
			var g = ResearchSteps.Start();

			var before = ResearchSteps.StepTo(g, ResearchTrackType.Navigation, 3);

			g.Expect("Terrans Q.I.C. gained", 1, g.Player(Race.Terrans).State.Resources.Qic - before.Resources.Qic);
		}

		[Fact]
		[Trait("Rule", "RESEARCH-09")]
		public void LevelFourHasRangeThree()
		{
			// RB p.11, p.22: level 4, basic range 3
			var g = ResearchTo(ResearchSteps.Start(), Race.Terrans, ResearchTrackType.Navigation, 0, 4);

			ExpectBasicRange(g, inRange: "1-18", outOfRange: "4-8");
		}

		[Fact]
		[Trait("Rule", "RESEARCH-10")]
		public void LevelFiveHasRangeFour()
		{
			// RB p.11, p.22: level 5, basic range 4. The Lost Planet that level 5 places goes on 3-17, 5 or more spaces from both
			// target planets, so it changes neither distance
			var g = ResearchSteps.Start();
			ResearchSteps.StepTo(g, ResearchTrackType.Navigation, 5);
			g.Play(Race.Terrans, new PlaceLostPlanetAction { HexId = "3-17" });
			g.Play(Race.Terrans, new PassTurnAction());

			ExpectBasicRange(g, inRange: "4-8", outOfRange: "2-1");
		}

		/// <summary>
		/// With no Q.I.C. and resources for any terraforming, a mine one space beyond the range is refused and a mine at the
		/// edge of the range is built. The refusal comes first: the new mine would move the range.
		/// </summary>
		private static void ExpectBasicRange(RuleGame g, string inRange, string outOfRange)
		{
			g.Edit(Race.Terrans, state =>
			{
				state.Resources.Qic = 0;
				state.Resources.Ores = 15;
				state.Resources.Credits = 15;
			});

			g.Refuses(Race.Terrans, new ColonizePlanetAction { TargetHexId = outOfRange }, "range");
			g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = inRange });

			g.Expect($"structure on {inRange}", BuildingType.Mine, g.Hex(inRange).Buildings.Single().Type);
		}
	}
}
