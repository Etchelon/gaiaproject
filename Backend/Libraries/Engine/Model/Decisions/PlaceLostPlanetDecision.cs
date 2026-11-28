using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model.Decisions
{
	public class PlaceLostPlanetDecision : PendingDecision
	{
		public override PendingDecisionType Type => PendingDecisionType.PlaceLostPlanet;
		public string HexId { get; set; }

		public override string Description => $"must decide where to place the Lost Planet.";
	}
}
