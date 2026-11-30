using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Actions;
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
		/// The Terrans research the Gaia Project area from level 1 to the level, one step a turn (RuleSteps.ResearchTo), gaining
		/// the Gaiaformers of levels 3 and 4 (RB p.22).
		/// </summary>
		public static RuleGame ResearchGaiaProjectTo(RuleGame g, int level)
		{
			return ResearchTo(g, Race.Terrans, ResearchTrackType.Gaiaformation, 1, level);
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
