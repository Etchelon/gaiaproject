using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model.Decisions
{
	public class PerformConversionOrPassTurnDecision : PendingDecision
	{
		public override PendingDecisionType Type => PendingDecisionType.PerformConversionOrPassTurn;

		public override string Description => "can perform conversions before passing";
	}
}
