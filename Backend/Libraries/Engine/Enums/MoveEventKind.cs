namespace GaiaProject.Engine.Enums
{
	/// <summary>
	/// What a move event says happened. The website mirrors these enums in the same member order.
	/// </summary>
	public enum MoveEventKind
	{
		BuildingPlaced,
		BuildingUpgraded,
		BuildingsSwapped,
		GaiaformerPlaced,
		PlanetTurnedGaia,
		LostPlanetPlaced,
		SpaceStationPlaced,
		FederationFormed,
		FederationExpanded,
		FederationTokenTaken,
		FederationTokenUsed,
		FederationTokenRescored,
		ResearchStep,
		TechnologyTileTaken,
		LostPlanetTaken,
		ActionSpaceUsed,
		ActionSpacesReset,
		RoundBoosterTaken,
		RoundBoosterReturned,
		Passed,
		ResourceChanged,
		PowerCharged,
		PowerMoved,
		BrainstoneMoved,
		NavigationRangeChanged,
		TerraformingCostChanged,
		GaiaformerUnlocked,
		GaiaformersMoved,
		RaceSelected,
		SectorsAdjusted,
		GaiaformerRetired,
		ShuttlePlaced,
		ArtifactTaken,
	}

	/// <summary>
	/// A resource whose count a ResourceChanged event changes
	/// </summary>
	public enum MoveResource
	{
		Credits,
		Ores,
		Knowledge,
		Qic,
		Points,
	}

	/// <summary>
	/// The kind of action space an ActionSpaceUsed event marks as used
	/// </summary>
	public enum ActionSpaceKind
	{
		Power,
		Qic,
		RaceAction,
		RoundBooster,
		StandardTile,
		AdvancedTile,
		PlanetaryInstitute,
		RightAcademy,
		/// <summary>A spaceship's action space: SpaceId is the ship times 10 plus the space (1 to 3)</summary>
		Ship,
	}
}
