using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model.Decisions
{
	public class ItarsBurnPowerForTechnologyTileDecision : PendingDecision
	{
		public override PendingDecisionType Type => PendingDecisionType.ItarsBurnPowerForTechnologyTile;
		public override string Description => "must decide whether to burn 4 power tokens from Gaia Area to obtain a technology tile";
	}
}