export type GameKind = 'active' | 'waiting' | 'finished';

export type LoadingStatus = 'idle' | 'loading' | 'success' | 'failure';

/** What the game page shows in its main area (the map, a board, a player's area) or in a dialog. */
export enum ActiveView {
	Map,
	ResearchBoard,
	ScoringBoard,
	PlayerArea,
	NotesAndSettings,
	RaceSelectionDialog,
	AuctionDialog,
	ConversionDialog,
	SortIncomesDialog,
	TerransConversionsDialog
}

export interface ElementSize {
	width: number;
	height: number;
}

export enum InteractiveElementState {
	Disabled,
	Enabled,
	Selected
}

/** The kinds of board elements a move can make clickable. */
export enum InteractiveElementType {
	Hex,
	RoundBooster,
	ResearchStep,
	StandardTile,
	AdvancedTile,
	PowerAction,
	QicAction,
	FederationToken,
	OwnStandardTile,
	OwnAdvancedTile,
	OwnRoundBooster,
	OwnFederationToken,
	PlanetaryInstitute,
	RightAcademy,
	RaceAction
}
