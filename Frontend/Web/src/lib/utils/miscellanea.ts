import {
	AdvancedTechnologyTileType,
	Expansion,
	GamePhase,
	RoundBoosterType,
	type Spaceship,
	StandardTechnologyTileType
} from '#lib/dto/enums.js';
import type { GameStateDto, HexDto, PlayerInfoDto, PlayerInGameDto } from '#lib/dto/interfaces.js';

export type Nullable<T> = T | null;

export type Identifier = number | string;

export interface Point {
	x: number;
	y: number;
}

/** The picture of a user who chose no avatar. */
export const DEFAULT_AVATAR = '/assets/person.webp';

const LAST_ROUND = 6;
/** The index of a sector's central hex. */
export const CENTRAL_HEX_INDEX = 9;

/** A spaceship's action space among the clickable elements: ship * 10 + space (1 to 3, from left to right on its board) */
export const shipActionId = (ship: Spaceship, space: number) => ship * 10 + space;

export const assetUrl = (relativeUrl: string) => `/assets/Resources/${relativeUrl}`;

/** The pictures of the three components about planet types that the Lost Fleet replaces with revised ones (LF p.3). */
const REVISED_IN_LOST_FLEET = new Set(['TECtyp', 'ADVtyp', 'FINtyp']);

/**
 * The picture of a tile in this game: the three components the Lost Fleet revises (LF p.3) have their revised picture,
 * the name followed by LF, in a Lost Fleet game; every other name, and every name in a base game, is returned as it is.
 */
export const tilePicture = (name: string, expansion: Expansion | undefined): string =>
	expansion === Expansion.LostFleet && REVISED_IN_LOST_FLEET.has(name) ? `${name}LF` : name;

export const playerInitials = (player: PlayerInfoDto) => player.username.substring(0, 2);

export function isAuctionOngoing(game: GameStateDto): boolean {
	if (!game.auctionState) return false;
	if (game.currentPhase !== GamePhase.Setup) return false;
	return !game.auctionState.auctionedRaces.every((o) => o.playerUsername !== null);
}

export function isLastRound(game: GameStateDto): boolean {
	return game.currentRound === LAST_ROUND;
}

/** The classes of a board element's click area: clickable, selected or neither (see .interactive-element in layout.css). */
export const interactiveElementClass = (isClickable: boolean, isSelected: boolean, rootClass = '') =>
	`interactive-element${isSelected ? ' selected' : isClickable ? ' clickable' : ''}${rootClass ? ` ${rootClass}` : ''}`;

/** The style of a box as wide as its parent with the given width to height ratio (its content is placed absolutely). */
export const withAspectRatioW = (wTohRatio: number) => `
	position: relative;
	width: 100%;
	padding-top: ${100 / wTohRatio}%
`;

const ACTIVATABLE_ROUND_BOOSTERS: RoundBoosterType[] = [
	RoundBoosterType.BoostRangeGainPower,
	RoundBoosterType.TerraformActionGainCredits,
	RoundBoosterType.GaiaProjectActionGainPower
];

const ACTIVATABLE_ADVANCED_TILES: AdvancedTechnologyTileType[] = [
	AdvancedTechnologyTileType.ActionGain1Qic5Credits,
	AdvancedTechnologyTileType.ActionGain3Knowledge,
	AdvancedTechnologyTileType.ActionGain3Ores
];

/** The player's special actions (race, buildings, booster, tiles, optionally gaiaformers): how many are still available, of all. */
export const countActivatableActions = (player: PlayerInGameDto, includeGaiaformers: boolean) => {
	const ps = player.state;
	let all = 0;
	let available = 0;

	if (player.raceId === null) return { available: 0, all: 0 };

	for (const space of [ps.planetaryInstituteActionSpace, ps.rightAcademyActionSpace, ps.raceActionSpace]) {
		if (space === null || space === undefined) continue;
		all += 1;
		available += Number(space.isAvailable);
	}

	if (ps.roundBooster && ACTIVATABLE_ROUND_BOOSTERS.includes(ps.roundBooster.id)) {
		all += 1;
		available += Number(!ps.roundBooster.used);
	}

	const gain4PowerTile = ps.technologyTiles.find(
		(tt) => tt.id === StandardTechnologyTileType.ActionGain4Power && (tt.coveredByAdvancedTile === null || tt.coveredByAdvancedTile === undefined)
	);
	if (gain4PowerTile) {
		all += 1;
		available += Number(!gain4PowerTile.used);
	}

	for (const tt of ps.technologyTiles) {
		if (tt.coveredByAdvancedTile === null || tt.coveredByAdvancedTile === undefined) continue;
		if (!ACTIVATABLE_ADVANCED_TILES.includes(tt.coveredByAdvancedTile)) continue;
		all += 1;
		available += Number(!tt.used);
	}

	if (includeGaiaformers) {
		all += ps.unlockedGaiaformers;
		available += ps.usableGaiaformers;
	}

	return { available, all };
};

export function getHex(id: string, game: GameStateDto): HexDto {
	return game.boardState.map.sectors.flatMap((s) => s.hexes).find((h) => h.id === id)!;
}
