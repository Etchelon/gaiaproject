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
	/// The Gaia Project area (RB p.12, p.22). The game of ResearchSteps: the Terrans start at level 1 with one Gaiaformer
	/// (RB p.6). Gaia planets: 3-6 and 7outlined-4; the Transdim planet 1-10 is next to the Terrans' 1-7.
	/// </summary>
	public class GaiaProjectTrackTests
	{
		[Fact]
		[Trait("Rule", "RESEARCH-21")]
		public void LevelOneGivesAGaiaformerAtOnce()
		{
			// RB p.12, p.22: level 1, a Gaiaformer at once. The Taklons start at level 0 with none (RB p.20); here they play first
			var g = RuleGame.Start(Race.Taklons, Race.Terrans).SkipSetupWithDefaults()
				.Edit(Race.Taklons, state => state.Resources.Knowledge = 4);
			var before = Gaiaformers(g, Race.Taklons);

			g.Play(Race.Taklons, new ResearchTechnologyAction { TrackId = ResearchTrackType.Gaiaformation });

			g.Expect("Taklons Gaiaformers gained", 1, Gaiaformers(g, Race.Taklons) - before);
		}

		[Fact]
		[Trait("Rule", "RESEARCH-22")]
		public void LevelTwoGivesThreePowerTokensAtOnce()
		{
			// RB p.22: level 2, 3 power tokens at once; new tokens go to area I (RB p.9)
			var g = ResearchSteps.Start();

			var before = ResearchSteps.StepTo(g, ResearchTrackType.Gaiaformation, 2);

			var power = g.Player(Race.Terrans).State.Resources.Power;
			g.Expect("Terrans tokens gained in area I", 3, power.Bowl1 - before.Resources.Power.Bowl1);
			g.Expect("Terrans tokens in areas II and III unchanged", before.Resources.Power.Bowl2 + before.Resources.Power.Bowl3, power.Bowl2 + power.Bowl3);
		}

		[Fact]
		[Trait("Rule", "RESEARCH-23")]
		public void LevelThreeGivesAGaiaformerAtOnce()
		{
			// RB p.12, p.22: level 3, a Gaiaformer at once
			var g = ResearchSteps.Start();
			ResearchTo(g, Race.Terrans, ResearchTrackType.Gaiaformation, 1, 2);
			var before = Gaiaformers(g, Race.Terrans);

			ResearchSteps.StepTo(g, ResearchTrackType.Gaiaformation, 3);

			g.Expect("Terrans Gaiaformers gained", 1, Gaiaformers(g, Race.Terrans) - before);
		}

		[Fact]
		[Trait("Rule", "RESEARCH-24")]
		public void LevelFourGivesAGaiaformerAtOnce()
		{
			// RB p.12, p.22: level 4, a Gaiaformer at once
			var g = ResearchSteps.Start();
			ResearchTo(g, Race.Terrans, ResearchTrackType.Gaiaformation, 1, 3);
			var before = Gaiaformers(g, Race.Terrans);

			ResearchSteps.StepTo(g, ResearchTrackType.Gaiaformation, 4);

			g.Expect("Terrans Gaiaformers gained", 1, Gaiaformers(g, Race.Terrans) - before);
		}

		[Fact]
		[Trait("Rule", "RESEARCH-25")]
		public void LevelFiveGivesFourVpAndOnePerGaiaPlanetWithAStructureButNoneForGaiaformers()
		{
			// RB p.22: level 5, 4 VP and 1 per Gaia planet with one of the player's structures, none for Gaiaformers on Gaia
			// planets. In round 1 the Terrans start a Gaia project on the Transdim planet 1-10 (RB p.12), which the Gaia phase
			// of round 2 turns into a Gaia planet holding their Gaiaformer (RB p.10); in round 2 they have mines on the Gaia
			// planets 3-6 and 7outlined-4. 4 + 2, and round 2's scoring tile adds 2 VP for the step (RB p.24)
			var g = ResearchSteps.Start();
			g.Play(Race.Terrans, new StartGaiaProjectAction { HexId = "1-10" });
			g.Play(Race.Terrans, new PassTurnAction());
			ResearchTo(g, Race.Terrans, ResearchTrackType.Gaiaformation, 1, 4);
			g.Play(Race.Terrans, Pass(FreeBooster(g)));
			g.SkipToRound(2)
				.PlaceBuilding(Race.Terrans, "3-6", BuildingType.Mine)
				.PlaceBuilding(Race.Terrans, "7outlined-4", BuildingType.Mine);
			PassUntilTurnOf(g, Race.Terrans);

			var before = ResearchSteps.StepTo(g, ResearchTrackType.Gaiaformation, 5);

			g.Expect("1-10 a Gaia planet", PlanetType.Gaia, g.Hex("1-10").ActualPlanetType);
			g.Expect("round scoring tile", RoundScoringTileType.PointsPerResearchStep2, g.Game.BoardState.ScoringBoard.ScoringTiles.Single(t => t.RoundNumber == 2).Id);
			g.Expect("Terrans VP gained", 8, g.Player(Race.Terrans).State.Points - before.Points);
		}

		private static int Gaiaformers(RuleGame g, Race race) => g.Player(race).State.Gaiaformers.Count(gf => gf.Unlocked);
	}
}
