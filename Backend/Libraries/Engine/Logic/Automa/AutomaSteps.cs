using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Logic.Automa
{
	public abstract record AutomaStep;

	public sealed record BuildMineStep(string HexId) : AutomaStep;

	public sealed record UpgradeStep(string HexId, BuildingType From, BuildingType To) : AutomaStep;

	// Exactly one of the two is set.
	public sealed record PowerQicStep(PowerActionType? Power, QicActionType? Qic) : AutomaStep;

	public sealed record ResearchStep(ResearchTrackType Track, bool TakesAdvancedTile) : AutomaStep;
}
