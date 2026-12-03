using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Logic.Automa
{
	public abstract record AutomaStep;

	public sealed record BuildMineStep(string HexId) : AutomaStep;

	public sealed record UpgradeStep(string HexId, BuildingType From, BuildingType To) : AutomaStep;

	// Exactly one of the two is set.
	public sealed record PowerQicStep(PowerActionType? Power, QicActionType? Qic) : AutomaStep;

	public sealed record ResearchStep(ResearchTrackType Track, bool TakesAdvancedTile) : AutomaStep;

	public sealed record ExploreShipStep(Spaceship Ship) : AutomaStep;

	/// <summary>Space is 1 to 3; AlsoCovers is the space directly to its left when that one was still free, else null (LF p.12).</summary>
	public sealed record ShipSpaceStep(Spaceship Ship, int Space, int? AlsoCovers) : AutomaStep;
}
