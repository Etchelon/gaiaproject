using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Players;
using Rules.Test.Scenario;
using static Rules.Test.Scenario.RuleSteps;

namespace Rules.Test.Research
{
	/// <summary>
	/// The research chapter's game: Terrans and Taklons on the 2-player introductory map in round 1, the Terrans first. The
	/// Terrans start at level 1 of the Gaia Project area and level 0 of the other areas (RB p.6); their starting mines stand on
	/// 1-7 and 3-16.
	/// </summary>
	internal static class ResearchSteps
	{
		/// <summary>The booster the Terrans take whenever an income is measured: 2 credits and a special action (RB p.23).</summary>
		public const RoundBoosterType IncomeBooster = RoundBoosterType.TerraformActionGainCredits;

		public static RuleGame Start()
		{
			return RuleGame.Start(Race.Terrans, Race.Taklons).SkipSetupWithDefaults();
		}

		/// <summary>
		/// The Terrans research the area up to one level below the level (RuleSteps.ResearchTo), then take the step to the
		/// level as a move of its own, with 4 knowledge and, for level 5, a green federation token. Returns their state just
		/// before that move.
		/// </summary>
		public static PlayerState StepTo(RuleGame g, ResearchTrackType track, int level)
		{
			ResearchTo(g, Race.Terrans, track, ResearchLevel(g, Race.Terrans, track), level - 1);
			if (level == 5)
			{
				g.Edit(Race.Terrans, state => state.FederationTokens.Add(FederationToken.FromBonus(FederationTokenType.Credits)));
			}
			g.Edit(Race.Terrans, state => state.Resources.Knowledge = 4);
			var before = g.Player(Race.Terrans).State.Clone();
			g.Play(Race.Terrans, new ResearchTechnologyAction { TrackId = track });
			return before;
		}

		/// <summary>
		/// What a level of an area adds to the next round's income: the income of a game where the Terrans researched the area
		/// up to the level, less the income of the same game where they did not.
		/// </summary>
		public static (RuleGame Game, IncomeGained Added) IncomeAddedByLevel(ResearchTrackType track, int level)
		{
			var g = ResearchTo(Start(), Race.Terrans, track, 0, level);
			var with = IncomeOfNextRound(g, Race.Terrans, IncomeBooster);
			var without = IncomeOfNextRound(Start(), Race.Terrans, IncomeBooster);
			return (g, with.Minus(without));
		}
	}
}
