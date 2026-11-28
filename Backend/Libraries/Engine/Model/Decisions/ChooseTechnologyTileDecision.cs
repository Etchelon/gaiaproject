using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model.Decisions
{
	public class ChooseTechnologyTileDecision : PendingDecision
	{
		public override PendingDecisionType Type => PendingDecisionType.ChooseTechnologyTile;
		public override string Description => "must choose a technology tile";
	}
}