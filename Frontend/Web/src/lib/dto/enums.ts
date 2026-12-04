export enum MapShape {
	Custom,
	Standard1P,
	Standard2P,
	Standard3P,
	Standard4P,
	IntroductoryGame2P,
	IntroductoryGame34P,
	LostFleet1P,
	LostFleet2P,
	LostFleet3P,
	LostFleet4P,
}

export enum TurnOrderSelectionMode {
	Random,
	Assigned,
	Auction,
}

export enum RaceSelectionMode {
	Random,
	TurnOrder,
}

export enum AutomaDifficulty {
	Automalein,
	Automa,
	Automaechtig,
	Ultoma,
	Alptrauma,
}

export enum RoundBoosterType {
	GainOreGainKnowledge,
	GainPowerTokensGainOre,
	GainCreditsGainQic,
	TerraformActionGainCredits,
	BoostRangeGainPower,
	PassPointsPerMineGainOre,
	PassPointsPerTradingStationsGainOre,
	PassPointsPerResearchLabsGainKnowledge,
	PassPointsPerBigBuildingsGainPower,
	PassPointsPerGaiaPlanetsGainCredits,
	PassPointsPerGaiaformerGainOre,
	PassPointsPerPlanetTypeGainOre,
	PassPointsPerDeepSpaceSectorGainCredits,
	GaiaProjectActionGainPower,
}

export enum StandardTechnologyTileType {
	ActionGain4Power,
	Immediate1Ore1Qic,
	Immediate1KnowledgePerPlanetType,
	Immediate7Points,
	Income1Ore1Power,
	Income1Knowledge1Coin,
	Income4Coins,
	PassiveBigBuildingsWorth4Power,
	Passive3PointsPerGaiaPlanet,
	Immediate1Ore3Knowledge,
	ImmediateMineWith2Steps,
	PassiveRange1,
}

export enum AdvancedTechnologyTileType {
	ActionGain1Qic5Credits,
	ActionGain3Ores,
	ActionGain3Knowledge,
	Immediate2PointsPerMine,
	Immediate4PointsPerTradingStation,
	Immediate5PointsPerFederation,
	Immediate2PointsPerSector,
	Immediate2PointsPerGaiaPlanet,
	Immediate1OrePerSector,
	Pass3PointsPerFederation,
	Pass3PointsPerResearchLab,
	Pass1PointsPerPlanetType,
	Passive2PointsPerResearchStep,
	Passive3PointsPerMine,
	Passive3PointsPerTradingStation,
	Pass2PointsPerAsteroid,
	Immediate6PointsPerBigBuilding,
	Immediate4PointsPerDeepSpaceSector,
	Pass2PointsPerDeepSpaceSector,
	Passive4PointsPerQicAction,
	Passive2PointsPerTerraformingStep,
}

export enum PowerActionType {
	Gain3Knowledge,
	Gain2TerraformingSteps,
	Gain2Ores,
	Gain7Credits,
	Gain2Knowledge,
	Gain1TerraformingStep,
	Gain2PowerTokens,
}

export enum QicActionType {
	GainTechnologyTile,
	RescoreFederationBonus,
	GainPointsPerPlanetTypes,
}

export enum FederationTokenType {
	Knowledge,
	Credits,
	Ores,
	PowerTokens,
	Qic,
	Points,
	Gleens = 42,
	ShipCredits = 43,
	ShipKnowledge = 44,
	ShipOresQic = 45,
	ShipPowerTokens = 46,
	ShipPoints = 47,
	ShipTechnologyTile = 48,
	ShipMineAnyRange = 49,
	ShipMineWith3Steps = 50,
}

export enum ResearchTrackType {
	Terraformation,
	Navigation,
	ArtificialIntelligence,
	Gaiaformation,
	Economy,
	Science,
}

export enum ActionType {
	AdjustSectors,
	SelectRace,
	BidForRace,
	PlaceInitialStructure,
	SelectStartingRoundBooster,
	Conversions,
	ColonizePlanet,
	IvitsPlaceSpaceStation,
	StartGaiaProject,
	UpgradeExistingStructure,
	FiraksDowngradeResearchLab,
	AmbasSwapPlanetaryInstituteAndMine,
	FormFederation,
	ResearchTechnology,
	BescodsResearchProgress,
	Pass,
	PassTurn,
	Power,
	Qic,
	ChooseTechnologyTile,
	ChargePower,
	TerransDecideIncome,
	ItarsBurnPowerForTechnologyTile,
	UseRightAcademy,
	SortIncomes,
	UseTechnologyTile,
	UseRoundBooster,
	PlaceLostPlanet,
	RescoreFederationToken,
	TaklonsLeech,
	AcceptOrDeclineLastStep,
	AutomaSetup,
	AutomaTurn,
	ExploreSpaceship,
	ShipAction,
	ExamineArtifact,
	GleensBoostRange,
	SpaceGiantsBuildMine,
	MoweydsPlacePowerRing,
	ChooseTinkeringTile,
	TinkeroidsUseTinkeringTile,
}

export enum PendingDecisionType {
	ChargePower,
	PlaceLostPlanet,
	TerransDecideIncome,
	ItarsBurnPowerForTechnologyTile,
	PerformConversionOrPassTurn,
	SortIncomes,
	FreeTechnologyStep,
	ChooseTechnologyTile,
	SelectFederationTokenToScore,
	TaklonsLeech,
	AcceptOrDeclineLastStep,
	ChooseTinkeringTile,
}

export enum BuildingType {
	Mine,
	TradingStation,
	PlanetaryInstitute,
	ResearchLab,
	AcademyLeft,
	AcademyRight,
	Gaiaformer,
	Satellite,
	LostPlanet,
	IvitsSpaceStation,
}

export enum GamePhase {
	Setup,
	Rounds,
}

export enum Race {
	None,
	Terrans,
	Lantids,
	Taklons,
	Ambas,
	Gleens,
	Xenos,
	Ivits,
	HadschHallas,
	Bescods,
	Firaks,
	Geodens,
	BalTaks,
	Nevlas,
	Itars,
	Darkanians,
	Tinkeroids,
	Moweyds,
	SpaceGiants,
}

export enum PlanetType {
	Terra,
	Swamp,
	Desert,
	Oxide,
	Titanium,
	Volcanic,
	Ice,
	Gaia,
	Transdim,
	LostPlanet,
	Asteroids,
	Protoplanet,
}

export enum RoundScoringTileType {
	PointsPerTerraformingStep2,
	PointsPerResearchStep2,
	PointsPerMine2,
	PointsPerTradingStation3,
	PointsPerTradingStation4,
	PointsPerGaiaPlanet3,
	PointsPerGaiaPlanet4,
	PointsPerBigBuilding5,
	PointsPerBigBuilding5Bis,
	PointsPerFederation5,
	PointsPerResearchLab4,
	PointsPerNewSector3,
	PointsPerNewPlanetType3,
}

export enum FinalScoringTileType {
	BuildingsInAFederation,
	BuildingsOnTheMap,
	KnownPlanetTypes,
	GaiaPlanets,
	Sectors,
	Satellites,
	Asteroids,
	DeepSpaceSectors,
	InstituteToAcademyDistance,
}

export enum BrainstoneLocation {
	Removed,
	Bowl1,
	Bowl2,
	Bowl3,
	GaiaArea,
}

export enum Conversion {
	PowerToQic,
	PowerToOre,
	PowerToKnowledge,
	PowerToCredit,
	OreToCredit,
	OreToPowerToken,
	KnowledgeToCredit,
	QicToOre,
	BoostRange,
	BurnPower,
	NevlasPower3ToKnowledge,
	Nevlas3PowerTo2Ores,
	Nevlas2PowerToOreAndCredit,
	Nevlas2PowerToQic,
	Nevlas2PowerToKnowledge,
	NevlasPowerTo2Credits,
	BalTaksGaiaformerToQic,
	HadschHallas4CreditsToQic,
	HadschHallas3CreditsToOre,
	HadschHallas4CreditsToKnowledge,
	TaklonsBrainstoneToCredits,
	XenosOreToPowerTokenInAreaThree,
}

export enum SortableIncomeType {
	Power,
	PowerToken,
}

export enum NotificationType {
	Generic,
	Game,
}

export enum MoveEventKind {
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

export enum MoveResource {
	Credits,
	Ores,
	Knowledge,
	Qic,
	Points,
}

export enum ActionSpaceKind {
	Power,
	Qic,
	RaceAction,
	RoundBooster,
	StandardTile,
	AdvancedTile,
	PlanetaryInstitute,
	RightAcademy,
	Ship,
}

export enum Expansion {
	None,
	LostFleet,
}

export enum TileKind {
	SpaceSector,
	DeepSpace,
	Interspace,
}

export enum Spaceship {
	Twilight,
	Rebellion,
	TFMars,
	Eclipse,
}

/** The side of the scoring board extension: what stands in for the research level when its advanced tile is taken. */
export enum ExtensionSide {
	VictoryPoints,
	Shuttles,
}

/** The side of the adjusted Economy tile: what levels 3 and 4 of the Economy area earn. */
export enum EconomyTileSide {
	Power,
	VictoryPoints,
}

/** The 13 Artifact tokens of the Twilight, in the engine's order. */
export enum ArtifactType {
	Income1Knowledge1Ore,
	Immediate3Credits3Ores,
	Immediate3Knowledge1Qic,
	Immediate5Credits2Ores,
	AsteroidMine,
	Immediate3PointsPerDeepSpaceSector,
	RescoreFederationToken,
	Immediate3PointsPerGaiaformationLevel,
	Immediate3PointsPlus1PerPlanetType,
	ProtoplanetMine,
	IncomePowerTokensInAreaThree,
	Immediate3PointsPerScienceLevel,
	Immediate3PointsPerAreaAtLevel3,
}

/** The side of the Lantids' adjustment tile over their planetary institute's ability, with fewer than 4 players (LF p.8). */
export enum LantidsInstituteSide {
	SoloAndTwoPlayers,
	ThreePlayers,
}

/** The Tinkeroids' six tinkering tiles (LF p.2; LF art Races/Tinkering), the rounds 1-3 group first. */
export enum TinkeringTileType {
	MineWithOneFreeStep,
	ChargeFourPower,
	OneQic,
	MineWithThreeFreeSteps,
	ThreeKnowledge,
	TwoQic,
}
