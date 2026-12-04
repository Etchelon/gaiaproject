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
	TerransConversionsDialog,
	Ships,
	TinkeringTileDialog
}

const DIALOG_VIEWS = [
	ActiveView.RaceSelectionDialog,
	ActiveView.AuctionDialog,
	ActiveView.ConversionDialog,
	ActiveView.SortIncomesDialog,
	ActiveView.TerransConversionsDialog,
	ActiveView.TinkeringTileDialog
];
export const isDialogView = (view: ActiveView) => DIALOG_VIEWS.includes(view);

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
	RaceAction,
	/** a spaceship's action space: its id is ship * 10 + space */
	ShipAction,
	/** an artifact on the Twilight: its id is the ArtifactType */
	Artifact
}
