using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Actions;
using Rules.Test.Scenario;
using static Rules.Test.Scoring.ScoringSteps;
using Xunit;

namespace Rules.Test.Scoring
{
	/// <summary>
	/// The game end (RB p.18), in the 4-player game in round 6. On both final scoring tiles on the board (structures in
	/// federations, Gaia planets) every player has 0, so the four tie and split 18 + 12 + 6 + 0 = 36: 9 VP each per tile,
	/// 18 in all. Every player's resources are emptied, so that the resource scoring gives only what a test arranges.
	/// </summary>
	public class GameEndTests
	{
		[Fact]
		[Trait("Rule", "SCORE-END-01")]
		public void TheGameEndsAfterTheActionPhaseOfRoundSixWithTheFinalScoring()
		{
			// RB p.18: the game ends after round 6's action phase, and the final scoring follows; RB p.17: no clean-up after
			// round 6, so no round 7 and no income. The game runs until the last player passes; then it has ended in round 6,
			// nobody gained resources, and each player has the 18 VP of the final tiles
			var g = EmptyResources(LastRound());
			while (g.Game.Players.Count(p => !p.HasPassed) > 1)
			{
				g.Play(g.ActiveRace, new PassAction());
			}
			g.Expect("game ended before the last pass", false, g.Game.Ended.HasValue);
			var last = g.ActiveRace;
			var points = g.Player(last).State.Points;

			g.Play(last, new PassAction());

			g.Expect("game ended after the last pass", true, g.Game.Ended.HasValue);
			g.Expect("round when the game ended", 6, g.Game.Rounds.CurrentRound);
			g.Expect($"{last} VP of the final scoring", 18, g.Player(last).State.Points - points);
			foreach (var race in FourPlayers)
			{
				var resources = g.Player(race).State.Resources;
				g.Expect($"{race} credits after the end", 0, resources.Credits);
				g.Expect($"{race} ore after the end", 0, resources.Ores);
				g.Expect($"{race} knowledge after the end", 0, resources.Knowledge);
			}
		}

		[Fact]
		[Trait("Rule", "SCORE-END-02")]
		public void EachResearchAreaScoresFourVpForEachOfLevelsThreeToFive()
		{
			// RB p.8, p.18: 4 VP for each of levels 3, 4 and 5 reached or passed in each area. Terrans at level 3 of Economy,
			// 4 of Science and 5 of Navigation, 2 or below elsewhere: 4 + 8 + 12. The levels are an arrangement
			var g = EmptyResources(LastRound()).Edit(Race.Terrans, state =>
			{
				foreach (var advancement in state.ResearchAdvancements)
				{
					advancement.Steps = advancement.Track switch
					{
						ResearchTrackType.Economy => 3,
						ResearchTrackType.Science => 4,
						ResearchTrackType.Navigation => 5,
						_ => 2,
					};
				}
			});
			ExpectNoResearchScoring(g, Race.HadschHallas, Race.Ambas, Race.Geodens);

			var vp = PlayGameEnd(g);

			ExpectGameEndVp(g, vp, (Race.Terrans, 18 + 4 + 8 + 12), (Race.HadschHallas, 18), (Race.Ambas, 18), (Race.Geodens, 18));
		}

		[Fact]
		[Trait("Rule", "SCORE-END-03")]
		public void EveryThreeCreditsKnowledgeOrOreInAnyMixScoreOneVp()
		{
			// RB p.18: 1 VP for every 3 credits, knowledge or ore, in any mix. Terrans 5 credits, 2 knowledge and 3 ore, 10 in
			// all: 3 VP; Hadsch Hallas 2 credits: none; Ambas 8 credits: 2 VP
			var g = EmptyResources(LastRound())
				.Edit(Race.Terrans, state =>
				{
					state.Resources.Credits = 5;
					state.Resources.Knowledge = 2;
					state.Resources.Ores = 3;
				})
				.Edit(Race.HadschHallas, state => state.Resources.Credits = 2)
				.Edit(Race.Ambas, state => state.Resources.Credits = 8);
			ExpectNoResearchScoring(g, FourPlayers);

			var vp = PlayGameEnd(g);

			ExpectGameEndVp(g, vp, (Race.Terrans, 18 + 3), (Race.HadschHallas, 18), (Race.Ambas, 18 + 2), (Race.Geodens, 18));
		}

		[Fact]
		[Trait("Rule", "SCORE-END-04")]
		public void ThePlayerWithTheMostVpAfterTheFinalScoringWins()
		{
			// RB p.18: the most VP wins. Before the end the Terrans lead with 60 VP to the Hadsch Hallas' 58, but the Hadsch
			// Hallas' level 3 of Economy scores 4 more (RB p.18): 58 + 18 + 4 = 80 to 60 + 18 = 78. The VP are an arrangement
			var g = EmptyResources(LastRound())
				.Edit(Race.Terrans, state => state.Points = 60)
				.Edit(Race.HadschHallas, state =>
				{
					state.Points = 58;
					state.ResearchAdvancements.Single(a => a.Track == ResearchTrackType.Economy).Steps = 3;
				})
				.Edit(Race.Ambas, state => state.Points = 40)
				.Edit(Race.Geodens, state => state.Points = 30);

			PlayGameEnd(g);

			g.Expect("Hadsch Hallas VP", 80, g.Player(Race.HadschHallas).State.Points);
			g.Expect("Hadsch Hallas placement", 1, g.Player(Race.HadschHallas).Placement);
			g.Expect("Terrans placement", 2, g.Player(Race.Terrans).Placement);
		}

		[Fact]
		[Trait("Rule", "SCORE-END-04")]
		public void TiedPlayersShareTheVictory()
		{
			// RB p.18: tied players share the victory. Terrans and Ambas end on 60 + 18 = 78, the others below: both are first
			var g = EmptyResources(LastRound())
				.Edit(Race.Terrans, state => state.Points = 60)
				.Edit(Race.HadschHallas, state => state.Points = 50)
				.Edit(Race.Ambas, state => state.Points = 60)
				.Edit(Race.Geodens, state => state.Points = 30);
			ExpectNoResearchScoring(g, FourPlayers);

			PlayGameEnd(g);

			g.Expect("Terrans placement", 1, g.Player(Race.Terrans).Placement);
			g.Expect("Ambas placement", 1, g.Player(Race.Ambas).Placement);
			g.Expect("Hadsch Hallas placement", 3, g.Player(Race.HadschHallas).Placement);
		}

		private static RuleGame LastRound()
		{
			return SkipToLastRound(StartFourPlayers(FinalScoringTileType.BuildingsInAFederation, FinalScoringTileType.GaiaPlanets));
		}
	}
}
