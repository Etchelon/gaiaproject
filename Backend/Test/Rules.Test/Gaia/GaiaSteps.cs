using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Players;
using Rules.Test.Scenario;
using static Rules.Test.Scenario.RuleSteps;

namespace Rules.Test.Gaia
{
	/// <summary>
	/// The Gaia chapter's game: Terrans and Taklons on the 2-player introductory map, the Terrans first. The Terrans' starting
	/// mines stand on 1-7 and 3-16; they start at level 1 of the Gaia Project area with one Gaiaformer (RB p.6). Transdim
	/// planets: 1-10 next to 1-7, 7outlined-3 2 spaces from 3-16, 3-0 3 spaces from 1-7, 2-17 3 spaces from 3-16.
	/// </summary>
	internal static class GaiaSteps
	{
		public static RuleGame Start()
		{
			return RuleGame.Start(Race.Terrans, Race.Taklons).SkipSetupWithDefaults();
		}

		/// <summary>
		/// The Terrans research the Gaia Project area from level 1 to the level, one step a turn at 4 knowledge each
		/// (RB p.15), gaining the Gaiaformers of levels 3 and 4 (RB p.22); the Taklons pass after the first turn, so the
		/// Terrans play on. Level 5 needs a federation token on its green side (RB p.15), which they are given.
		/// </summary>
		public static RuleGame ResearchGaiaProjectTo(RuleGame g, int level)
		{
			if (level == 5)
			{
				g.Edit(Race.Terrans, state => state.FederationTokens.Add(FederationToken.FromBonus(FederationTokenType.Credits)));
			}
			for (var step = 2; step <= level; step++)
			{
				g.Edit(Race.Terrans, state => state.Resources.Knowledge = 4);
				g.Play(Race.Terrans, new ResearchTechnologyAction { TrackId = ResearchTrackType.Gaiaformation });
				g.Play(Race.Terrans, new PassTurnAction());
				if (step == 2)
				{
					g.Play(Race.Taklons, Pass(FreeBooster(g)));
				}
			}
			return g;
		}

		/// <summary>The Terrans start a Gaia project and end their turn.</summary>
		public static void StartGaiaProject(RuleGame g, string hexId)
		{
			g.Play(Race.Terrans, new StartGaiaProjectAction { HexId = hexId });
			g.Play(Race.Terrans, new PassTurnAction());
		}

		/// <summary>The Terrans' power tokens in areas I, II and III together.</summary>
		public static int TokensInTheCycle(RuleGame g)
		{
			var power = g.Player(Race.Terrans).State.Resources.Power;
			return power.Bowl1 + power.Bowl2 + power.Bowl3;
		}

		public static int TokensInTheGaiaArea(RuleGame g) => g.Player(Race.Terrans).State.Resources.Power.GaiaArea;
	}
}
