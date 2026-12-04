import type {
	ActionSpaceKind,
	ActionType,
	AdvancedTechnologyTileType,
	ArtifactType,
	AutomaDifficulty,
	BrainstoneLocation,
	BuildingType,
	EconomyTileSide,
	Expansion,
	ExtensionSide,
	FederationTokenType,
	FinalScoringTileType,
	GamePhase,
	LantidsInstituteSide,
	MapShape,
	MoveEventKind,
	MoveResource,
	NotificationType,
	PendingDecisionType,
	PlanetType,
	PowerActionType,
	QicActionType,
	Race,
	RaceSelectionMode,
	ResearchTrackType,
	RoundBoosterType,
	RoundScoringTileType,
	SortableIncomeType,
	Spaceship,
	StandardTechnologyTileType,
	TileKind,
	TinkeringTileType,
	TurnOrderSelectionMode,
} from "./enums";

export interface UserInfoDto {
	id: string;
	username: string;
	avatar: string;
	firstName: string;
	lastName: string;
	memberSince: string;
}

export interface GameBaseDto {
	id: string;
	name: string;
	slug: string;
	createdBy: UserInfoDto;
	created: string;
	ended: string | null;
	currentPhase: GamePhase;
	/** Left out for a base game. */
	expansion?: Expansion;
}

/** The Automa's player id in a solo game, mirroring the Engine's PlayerInGame.AutomaId: how its seat is recognised. */
export const AUTOMA_PLAYER_ID = "Automa";

export interface PlayerInfoDto {
	id: string;
	username: string;
	/** Null for the Automa, which has no profile. */
	avatarUrl: string | null;
	raceId: Race | null;
	raceName: string | null;
	color: string | null;
	points: number;
	isActive: boolean;
	placement: number | null;
}

/** What CreateGame answers: the id for the API calls, the slug for the game page's address. */
export interface CreatedGameDto {
	id: string;
	slug: string;
}

export interface GameInfoDto extends GameBaseDto {
	players: PlayerInfoDto[];
}

export interface Page<T> {
	items: T[];
	hasMore: boolean;
}

export interface InteractionStateDto {
	availableRaces?: Race[];
	clickableHexes?: ColonizableHexDto[];
	clickableRoundBoosters?: RoundBoosterType[];
	clickableResearchTracks?: ResearcheableTechnologyDto[];
	clickableStandardTiles?: StandardTechnologyTileType[];
	clickableAdvancedTiles?: AdvancedTechnologyTileType[];
	clickablePowerActions?: UsablePowerActionDto[];
	clickableQicActions?: QicActionType[];
	clickableFederations?: FederationTokenType[];
	clickableOwnFederations?: FederationTokenType[];
	clickableOwnStandardTiles?: StandardTechnologyTileType[];
	clickableOwnAdvancedTiles?: AdvancedTechnologyTileType[];
	canUseOwnRoundBooster?: boolean;
	canUsePlanetaryInstitute?: boolean;
	canUseRightAcademy?: boolean;
	canUseRaceAction?: boolean;
	canPerformConversions?: boolean;
	/** what exploring a spaceship costs the player, only on that action ("5 VP", "5 VP and 1 power token"...) */
	exploreCost?: string;
	/** the spaceships' action spaces the player can use, only on that action */
	clickableShipActions?: UsableShipActionDto[];
	/** the one building an upgrade owed by a spaceship's action produces, only on that upgrade */
	upgradeTarget?: BuildingType;
	/** true on the mine owed by the Eclipse's credit action, free and with no Gaiaformer (LF p.14); absent otherwise */
	freeAsteroidMine?: boolean;
	/** the artifacts of the Twilight the player can take, only on that action */
	clickableArtifacts?: ArtifactType[];
}

export interface ColonizableHexDto {
	id: string;
	requiredQics: number | null;
}

export interface UsablePowerActionDto {
	type: PowerActionType;
	powerToBurn: number | null;
}

export interface UsableShipActionDto {
	ship: Spaceship;
	/** 1 to 3, from left to right on the ship's board */
	space: number;
	/** the cost printed above the space ("3 Q.I.C.", "3 power and 2 ore"...) */
	cost: string;
	/** the power tokens burnt before the power of the cost is spent, absent when none */
	powerToBurn?: number;
}

export interface ResearcheableTechnologyDto {
	track: ResearchTrackType;
	nextStep: number;
}

export interface AvailableActionDto {
	type: ActionType;
	description: string;
	interactionState: InteractionStateDto;
	additionalData: string;
}

export interface PendingDecisionDto {
	type: PendingDecisionType;
	description: string;
	interactionState: InteractionStateDto | null;
}

export interface ActivePlayerInfoDto {
	id: string;
	username: string;
	raceId: Race | null;
	reason: string;
	availableActions: AvailableActionDto[];
	pendingDecision: PendingDecisionDto;
}

//#region Board State

//#region Scoring Board

export interface RoundScoringTileDto {
	tileId: RoundScoringTileType;
	roundNumber: number;
	inactive: boolean;
}
export interface FinalScoringStateDto {
	tileId: FinalScoringTileType;
	players: PlayerFinalScoringStatusDto[];
}

export interface PlayerFinalScoringStatusDto {
	player: PlayerInfoDto;
	count: number;
	points: number;
}

export interface ScoringTrackDto {
	scoringTiles: RoundScoringTileDto[];
	finalScoring1: FinalScoringStateDto;
	finalScoring2: FinalScoringStateDto;
}

//#endregion

//#region Research Board

export interface PlayerAdvancementDto {
	raceId: Race;
	steps: number;
}

export interface StandardTechnologyTileStackDto {
	type: StandardTechnologyTileType;
	total: number;
	remaining: number;
}

export interface ResearchTrackDto {
	id: ResearchTrackType;
	players: PlayerAdvancementDto[];
	standardTiles: StandardTechnologyTileStackDto;
	advancedTileType: AdvancedTechnologyTileType | null;
	federation: FederationTokenType | null;
	lostPlanet: boolean;
}

type ActionSpaceTypes = PowerActionType | QicActionType | Race;
export interface ActionSpaceDto<T extends ActionSpaceTypes = ActionSpaceTypes> {
	kind: "power" | "qic" | "planetary-institute" | "right-academy" | "race";
	type: T;
	isAvailable: boolean;
}

export interface PowerActionSpaceDto extends ActionSpaceDto<PowerActionType> {}

export interface QicActionSpaceDto extends ActionSpaceDto<QicActionType> {}

export interface ResearchBoardDto {
	tracks: ResearchTrackDto[];
	freeStandardTiles: StandardTechnologyTileStackDto[];
	powerActions: PowerActionSpaceDto[];
	qicActions: QicActionSpaceDto[];
	/** The Automa's spaceship tiles, left to right over the Q.I.C. spaces: only in a solo Lost Fleet game. */
	automaShipTiles?: AutomaShipTileDto[];
	/** The side of the adjusted Economy tile: only in a Lost Fleet game set up with it. */
	economyTile?: EconomyTileSide;
}

export interface AutomaShipTileDto {
	ship: Spaceship;
	actionSide: boolean;
	/** The covered spaces, 1 to 3: absent when none. */
	marked?: number[];
}

//#endregion

export interface RoundBoosterTileDto {
	id: RoundBoosterType;
	isTaken: boolean;
	player: PlayerInfoDto;
	used: boolean;
}

export interface FederationTokenStackDto {
	type: FederationTokenType;
	initialQuantity: number;
	remaining: number;
}

export interface BoardStateDto {
	map: MapDto;
	scoringBoard: ScoringTrackDto;
	researchBoard: ResearchBoardDto;
	availableRoundBoosters: RoundBoosterTileDto[];
	availableFederations: FederationTokenStackDto[];
	/** Only in a Lost Fleet game. */
	ships?: ShipDto[];
	/** The scoring board extension: only in a Lost Fleet game set up with it. */
	extension?: ScoringBoardExtensionDto;
	/** The terraforming board's row, spaces 1 to 7 (LF p.8): only in a Lost Fleet game that laid it. */
	terraformingRow?: PlanetType[];
}

export interface ScoringBoardExtensionDto {
	side: ExtensionSide;
	/** The advanced tech tile on the extension: absent once a player took it. */
	advancedTile?: AdvancedTechnologyTileType;
}

export interface ShipDto {
	id: Spaceship;
	shuttles: ShuttleDto[];
	/** The action spaces (1 to 3) covered by an action token this round; absent when none is. */
	usedActions?: number[];
	/** The stack of standard tech tiles on the ship: absent on the Twilight and in a game set up before the tiles. */
	techTiles?: StandardTechnologyTileStackDto;
	/** The federation token on the ship: absent once a player took it. */
	federationToken?: FederationTokenType;
	/** The Twilight's artifact places in order: the artifact on each, null once taken. Absent on the other ships and in a game set up before the artifacts. */
	artifacts?: (ArtifactType | null)[];
}

export interface ShuttleDto {
	playerId: string;
	/** 1 to 4. */
	space: number;
}

//#endregion

export interface ResearchAdvancementsDto {
	terraformation: number;
	navigation: number;
	artificialIntelligence: number;
	gaiaformation: number;
	economy: number;
	science: number;
}

export interface GaiaformerDto {
	id: number;
	available: boolean;
	spentInGaiaArea: boolean;
	onHexId: string;
	/** Used up on asteroids: absent for a Gaiaformer that is not */
	retired?: boolean;
}

export interface PowerPoolsDto {
	bowl1: number;
	bowl2: number;
	bowl3: number;
	gaiaArea: number;
	brainstone: BrainstoneLocation | null;
	brainstoneSummary: string;
}

export interface ResourcesDto {
	credits: number;
	ores: number;
	knowledge: number;
	qic: number;
	power: PowerPoolsDto;
}

export interface IncomeDto {
	credits: number;
	ores: number;
	knowledge: number;
	qic: number;
	power: number;
	powerTokens: number;
	/** The VP of each income phase (the Economy tile's VP side): absent when there are none. */
	points?: number;
	/** The power tokens placed in area III in each income phase (an artifact): absent when there are none. */
	areaThreePowerTokens?: number;
}

export interface SortableIncomeDto {
	id: number;
	type: SortableIncomeType;
	amount: number;
	description: string;
}

export interface DeployedBuildingsDto {
	mines: number;
	tradingStations: number;
	researchLabs: number;
	planetaryInstitute: boolean;
	academyLeft: boolean;
	academyRight: boolean;
}

export interface TechnologyTileDto {
	id: StandardTechnologyTileType;
	coveredByAdvancedTile: AdvancedTechnologyTileType | null;
	used: boolean;
}

export interface RoundBoosterDto {
	id: RoundBoosterType;
	used: boolean;
	inactive: boolean;
}

export interface SpecialActionSpaceDto {
	kind: "planetary-institute" | "right-academy" | "race";
	type: Race;
	isAvailable: boolean;
}

export interface FederationTokenDto {
	id: FederationTokenType;
	usedForTechOrAdvancedTile: boolean;
}

export interface PlayerStateDto {
	currentRoundTurnOrder: number;
	nextRoundTurnOrder: number | null;
	hasPassed: boolean;
	points: number;
	auctionPoints: number | null;
	terraformingCost: number;
	tempTerraformingSteps: number | null;
	navigationRange: number;
	rangeBoost: number | null;
	researchAdvancements: ResearchAdvancementsDto;
	availableGaiaformers: GaiaformerDto[];
	/** The Exploration Shuttles not on a ship yet; only in a Lost Fleet game. */
	shuttlesLeft?: number;
	resources: ResourcesDto;
	income: IncomeDto;
	buildings: DeployedBuildingsDto;
	technologyTiles: TechnologyTileDto[];
	roundBooster: RoundBoosterDto;
	planetaryInstituteActionSpace: SpecialActionSpaceDto;
	rightAcademyActionSpace: SpecialActionSpaceDto;
	raceActionSpace: SpecialActionSpaceDto;
	federationTokens: FederationTokenDto[];
	usableGaiaformers: number;
	unlockedGaiaformers: number;
	usableFederations: number;
	numFederationTokens: number;
	knownPlanetTypes: number;
	colonizedSectors: number;
	gaiaPlanets: number;
	additionalInfo: string;
	/** The artifacts the player took from the Twilight: absent when none. */
	artifacts?: ArtifactType[];
	/** The side of the Lantids' adjustment tile; only for the Lantids of a Lost Fleet game with fewer than 4 players. */
	lantidsInstituteTile?: LantidsInstituteSide;
	/** The three standard planet types the Moweyds or the Tinkeroids need 3 terraforming steps for (LF p.8); only for those two factions. */
	threeStepPlanetTypes?: PlanetType[];
	/** The Tinkeroids' tinkering tiles not yet placed (LF p.13); only for the Tinkeroids of a game with the tiles. */
	tinkeringTiles?: TinkeringTileType[];
	/** The Tinkeroids' tinkering tile of this round, on their board (LF p.13). MineWithOneFreeStep is 0: test it with != null. */
	currentTinkeringTile?: TinkeringTileType;
}

export interface PlayerInGameDto {
	id: string;
	username: string;
	raceId: Race | null;
	isActive: boolean;
	placement: number | null;
	state: PlayerStateDto;
	/** The Automa's seat only. */
	automa?: AutomaDto;
}

/** A card of the Automa's panel; the text is composed by the server. */
export interface AutomaCardDto {
	number: number;
	text: string;
}

/** The Automa's panel: what its round deck shows. */
export interface AutomaDto {
	difficulty: AutomaDifficulty;
	cardsLeft: number;
	discard: number[];
	actionCard: AutomaCardDto | null;
	supportCard: AutomaCardDto | null;
}

export interface AuctionDto {
	race: Race;
	order: number;
	playerUsername: string | null;
	points: number | null;
}

export interface AuctionStateDto {
	auctionedRaces: AuctionDto[];
}

export interface GameStateDto extends GameBaseDto {
	players: PlayerInGameDto[];
	boardState: BoardStateDto;
	activePlayer: ActivePlayerInfoDto;
	gameLogs: GameLogDto[];
	auctionState: AuctionStateDto | null;
	currentRound: number;
}

/** One change a move made; kind says which of the other members are set (the others are left out). */
export interface MoveEventDto {
	kind: MoveEventKind;
	playerId?: string;
	hexId?: string;
	otherHexId?: string;
	hexIds?: string[];
	satelliteHexIds?: string[];
	building?: BuildingType;
	fromBuilding?: BuildingType;
	track?: ResearchTrackType;
	fromLevel?: number;
	toLevel?: number;
	/** The value of the standard or advanced tile type */
	tile?: number;
	advanced?: boolean;
	coveredTile?: StandardTechnologyTileType;
	token?: FederationTokenType;
	space?: ActionSpaceKind;
	spaceId?: number;
	booster?: RoundBoosterType;
	resource?: MoveResource;
	/** Signed: a loss is negative */
	amount?: number;
	temporary?: boolean;
	/** Where power, the brainstone or gaiaformers come from; Removed stands for the supply */
	from?: BrainstoneLocation;
	/** Where power, the brainstone or gaiaformers go; Removed stands for the supply */
	to?: BrainstoneLocation;
	vpPaid?: number;
	race?: Race;
	source?: string;
	artifact?: ArtifactType;
}

export interface GameSubLogDto {
	timestamp: string;
	message: string;
	player: string;
	race: Race | null;
	actionId: number | null;
	/** A decision's own sub-log: its events are its own, not its move's */
	isDecision: boolean;
	/** The server always sends a list, empty when the log recorded none (a system group's too) */
	events: MoveEventDto[] | null;
	/** A final scoring row's place on its objective (1-based, tied entities sharing it); null otherwise */
	place: number | null;
	/** A final scoring row's points, signed, 0 included; null otherwise */
	points: number | null;
}

/** The last move of a game the signed-in viewer has seen (LastSeen/{id}); null for a viewer who is no player or has seen none. */
export interface LastSeenDto {
	actionId: number | null;
}

export interface GameLogDto {
	timestamp: string;
	message: string;
	important: boolean;
	isSystem: boolean;
	actionId: number | null;
	turn: number | null;
	player: string;
	race: Race | null;
	/** A card's rows for a system group (a final scoring step; a row with player '' is the neutral player), null for any other system group */
	subLogs: GameSubLogDto[] | null;
	/** A decision's log (a charge, a tile choice...): its events are its own, not its move's */
	isDecision: boolean;
	/** The server always sends a list, empty when the log recorded none (a system group's too) */
	events: MoveEventDto[] | null;
}

export interface CreateGameCommand {
	playerIds: string[];
	options: GameOptions;
}

export interface GameOptions {
	gameName: string;
	mapShape: MapShape;
	turnOrderSelectionMode: TurnOrderSelectionMode;
	factionSelectionMode: RaceSelectionMode;
	auction: boolean;
	rotateSectorsInSetup?: boolean;
	preventSandwiching?: boolean;
	minPlayers?: number;
	maxPlayers?: number;
	startingVPs?: number;
	minutesPerMove?: number;
	automa?: AutomaOptionsDto;
	expansion?: Expansion;
}

export interface AutomaOptionsDto {
	faction: Race | null;
	difficulty: AutomaDifficulty;
}

//#region Map DTOs

export interface BuildingDto {
	username: string;
	raceId: Race;
	type: BuildingType;
	powerValue: number;
	powerValueInFederation: number;
	federationId: string;
	showFederationMarker: boolean;
	/** The Moweyds' power ring under this structure (LF p.13); left out when false. */
	powerRing?: boolean;
}

export interface HexDto {
	id: string;
	index: number;
	row: number;
	column: number;
	planetType: PlanetType | null;
	wasGaiaformed: boolean;
	building: BuildingDto;
	lantidsParasiteBuilding: BuildingDto;
	ivitsSpaceStation: BuildingDto;
	satellites: BuildingDto[];
	spaceship?: Spaceship;
}

export interface SectorDto {
	id: string;
	number: number;
	rotation: number;
	row: number;
	column: number;
	hexes: HexDto[];
	tileKind?: TileKind;
}

export interface MapDto {
	playerCount: number;
	rows: number;
	columns: number;
	shape: MapShape;
	sectors: SectorDto[];
}

//#endregion

export interface ActionDto {
	Type: ActionType;
}

export interface FederationSuggestionDto {
	Buildings: string[];
	Satellites: string[];
	PowerValue: number;
}

export interface FederationGroupDto {
	HexIds: string[];
	PowerValue: number;
}

export interface FormFederationInfoDto {
	RequiredPower: number;
	CanTakeMoreTokens: boolean;
	MaxSatellites: number;
	Suggestions: FederationSuggestionDto[];
	MoreSuggestionsExist: boolean;
	SearchComplete: boolean;
	Groups: FederationGroupDto[];
	SatelliteHexes: string[];
	/** The tokens of the ships the player has a shuttle on: absent when there is none. */
	ShipTokens?: FederationTokenType[];
}

export interface NotificationDto {
	id: string;
	type: NotificationType;
	timestamp: string;
	text: string;
	isRead: boolean;
}

export interface GameNotificationDto extends NotificationDto {
	gameId: string;
}
