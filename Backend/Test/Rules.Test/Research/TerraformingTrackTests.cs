using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Players;
using Rules.Test.Scenario;
using static Rules.Test.Scenario.RuleSteps;
using Xunit;

namespace Rules.Test.Research
{
	/// <summary>The Terraforming area (RB p.22). The game of ResearchSteps; level 5 holds the board's first federation token.</summary>
	public class TerraformingTrackTests
	{
		[Fact]
		[Trait("Rule", "RESEARCH-01")]
		public void LevelOneGivesTwoOreAtOnce()
		{
			// RB p.22: level 1, 2 ore at once
			var g = ResearchSteps.Start();

			var before = ResearchSteps.StepTo(g, ResearchTrackType.Terraformation, 1);

			g.Expect("Terrans ore gained", 2, g.Player(Race.Terrans).State.Resources.Ores - before.Resources.Ores);
		}

		[Fact]
		[Trait("Rule", "RESEARCH-02")]
		public void LevelFourGivesTwoOreAtOnce()
		{
			// RB p.22: level 4, 2 ore at once
			var g = ResearchSteps.Start();

			var before = ResearchSteps.StepTo(g, ResearchTrackType.Terraformation, 4);

			g.Expect("Terrans ore gained", 2, g.Player(Race.Terrans).State.Resources.Ores - before.Resources.Ores);
		}

		[Fact]
		[Trait("Rule", "RESEARCH-03")]
		public void LevelFiveGivesTheFederationTokenPlacedThereWithItsRewards()
		{
			// RB p.22: level 5 gives the federation token lying there, and RB p.14 everything it shows. The board's token there
			// is the one of 6 VP and 2 knowledge (RB p.2); the Terrans spend their 4 knowledge on the step
			var g = ResearchSteps.Start();
			var token = g.Game.BoardState.ResearchBoard.Tracks.Single(t => t.Id == ResearchTrackType.Terraformation).Federation;

			var before = ResearchSteps.StepTo(g, ResearchTrackType.Terraformation, 5);

			var after = g.Player(Race.Terrans).State;
			g.Expect("token on level 5", FederationTokenType.Knowledge, token);
			g.Expect("Terrans tokens of that type", 1, after.FederationTokens.Count(t => t.Type == token));
			g.Expect("Terrans VP gained", 6, after.Points - before.Points);
			g.Expect("Terrans knowledge after the step", 2, after.Resources.Knowledge);
		}

		[Fact]
		[Trait("Rule", "RESEARCH-04")]
		public void TheLevelFiveTokenCountsAsFormingAFederation()
		{
			// RB p.22: gaining the level 5 token counts as forming a federation, so the round scoring tile of 5 VP for a
			// federation token (RB p.24: however the token is gained) pays: 6 VP of the token and 5 of the tile. The tile is put on
			// round 1 for this test
			var g = ResearchSteps.Start().EditGame(game =>
				game.BoardState.ScoringBoard.ScoringTiles.Single(t => t.RoundNumber == 1).Id = RoundScoringTileType.PointsPerFederation5);

			var before = ResearchSteps.StepTo(g, ResearchTrackType.Terraformation, 5);

			g.Expect("Terrans VP gained", 11, g.Player(Race.Terrans).State.Points - before.Points);
		}
	}
}
