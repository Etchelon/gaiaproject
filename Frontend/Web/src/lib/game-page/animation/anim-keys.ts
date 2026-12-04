import type {
	ActionSpaceKind,
	AdvancedTechnologyTileType,
	ArtifactType,
	FederationTokenType,
	Race,
	ResearchTrackType,
	RoundBoosterType,
	StandardTechnologyTileType
} from '#lib/dto/enums.js';

/**
 * The keys the board elements carry in `data-anim` (see animTarget): the animation layer finds the ends of a flight and
 * the pieces to glow by them. Enum values are written as numbers.
 */
export const animKey = {
	hex: (hexId: string) => `hex:${hexId}`,
	/**
	 * power and qic actions: the action's type; a ship's action: ship * 10 + space; race, planetary institute and right
	 * academy actions: the player's id
	 */
	space: (kind: ActionSpaceKind, id: string | number) => `space:${kind}:${id}`,
	/** a player's marker on a research track */
	research: (track: ResearchTrackType, race: Race) => `research:${track}:${race}`,
	track: (track: ResearchTrackType) => `track:${track}`,
	/** a stack of standard tiles on the research board */
	standardStack: (tile: StandardTechnologyTileType) => `tile:std:${tile}`,
	/** an advanced tile on the research board */
	advancedStack: (tile: AdvancedTechnologyTileType) => `tile:adv:${tile}`,
	/** a player's standard tile, also its action space */
	ownedStandard: (playerId: string, tile: StandardTechnologyTileType) => `owned:std:${playerId}:${tile}`,
	/** a player's advanced tile, also its action space */
	ownedAdvanced: (playerId: string, tile: AdvancedTechnologyTileType) => `owned:adv:${playerId}:${tile}`,
	fedstack: (token: FederationTokenType) => `fedstack:${token}`,
	/** a booster in the row nobody took */
	booster: (booster: RoundBoosterType) => `booster:${booster}`,
	/** a player's booster, also its action space */
	playerBooster: (playerId: string, booster: RoundBoosterType) => `booster:${playerId}:${booster}`,
	box: (playerId: string) => `box:${playerId}`,
	/** an artifact on the Twilight (drawn on the Ships view) */
	artifact: (artifact: ArtifactType) => `artifact:${artifact}`
};

const isOnScreen = (rect: DOMRect) =>
	rect.width > 0 && rect.height > 0 && rect.right > 0 && rect.bottom > 0 && rect.left < window.innerWidth && rect.top < window.innerHeight;

/** The first element with the key that is drawn (a non-empty box) and at least partly in the viewport */
export function findOnScreen(key: string): HTMLElement | null {
	for (const element of document.querySelectorAll<HTMLElement>(`[data-anim="${CSS.escape(key)}"]`)) {
		if (isOnScreen(element.getBoundingClientRect())) return element;
	}
	return null;
}
