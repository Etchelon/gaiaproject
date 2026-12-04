import { Spaceship } from '#lib/dto/enums.js';

/**
 * Where things sit on each ship's picture, in percentages of the picture (x of its width, y of its height), measured by
 * eye on a test page that draws each piece over the four pictures.
 */
export interface ShipLayout {
	/** under Boards/Ships/ */
	picture: string;
	/** the centre of the shuttle spaces 1 to 4: one column, so one x */
	shuttleSpacesX: number;
	shuttleSpacesY: [number, number, number, number];
	/** the centres (x, y) of the action spaces 1 to 3, the octagons under the cost boxes, from left to right */
	actionSpaces: [[number, number], [number, number], [number, number]];
	/** an action space's width, in percentages of the picture's width: the space is square */
	actionSpaceSize: number;
	/** the stack of standard tech tiles, on the grey panel at the right: the Twilight has none (its right side holds the artifacts) */
	techTile?: PiecePlace;
	/** the federation token, on the shield under the action spaces */
	federationToken: PiecePlace;
	/**
	 * the Twilight's artifacts: their places, the ovals on its right, in their order (upper left, upper right, lower left,
	 * lower right), and an artifact's width in percentages of the picture's width; one field so neither comes without the other
	 */
	artifacts?: { places: [number, number][]; width: number };
}

/** A piece's centre (x, y) and width, in percentages of the picture, as the action spaces are given */
export interface PiecePlace {
	x: number;
	y: number;
	width: number;
}

/** A shuttle's height, in percentages of the ship's picture: it fits inside a space on all four ships */
export const SHUTTLE_HEIGHT = 14;

export const SHIP_LAYOUTS: Record<Spaceship, ShipLayout> = {
	[Spaceship.Twilight]: {
		picture: 'Twilight.webp',
		shuttleSpacesX: 23.0,
		shuttleSpacesY: [27.4, 43.9, 60.4, 77.5],
		actionSpaces: [
			[33.6, 54.4],
			[44.4, 54.4],
			[54.9, 54.4]
		],
		actionSpaceSize: 10.5,
		federationToken: { x: 60.3, y: 77.0, width: 7.5 },
		// the right column of ovals sits a little lower at the top and higher at the bottom than the left one
		artifacts: {
			places: [
				[74.1, 28.5],
				[90.1, 31.0],
				[74.1, 69.9],
				[90.1, 67.2]
			],
			width: 11.2
		}
	},
	[Spaceship.Rebellion]: {
		picture: 'Rebellion.webp',
		shuttleSpacesX: 20.3,
		shuttleSpacesY: [24.0, 42.0, 60.0, 78.4],
		actionSpaces: [
			[35.4, 59.3],
			[47.0, 59.3],
			[57.5, 59.3]
		],
		actionSpaceSize: 9.5,
		techTile: { x: 82.0, y: 50.0, width: 15.0 },
		federationToken: { x: 68.0, y: 65.5, width: 8.0 }
	},
	[Spaceship.TFMars]: {
		picture: 'TFMars.webp',
		shuttleSpacesX: 22.5,
		shuttleSpacesY: [26.0, 43.5, 60.5, 77.0],
		actionSpaces: [
			[37.3, 38.8],
			[48.8, 38.8],
			[59.8, 38.8]
		],
		actionSpaceSize: 8.6,
		techTile: { x: 80.5, y: 48.5, width: 15.5 },
		federationToken: { x: 67.0, y: 75.0, width: 7.5 }
	},
	[Spaceship.Eclipse]: {
		picture: 'Eclipse.webp',
		shuttleSpacesX: 28.6,
		shuttleSpacesY: [23.0, 42.0, 60.4, 79.0],
		actionSpaces: [
			[40.0, 43.5],
			[51.5, 43.5],
			[62.5, 43.5]
		],
		actionSpaceSize: 9.5,
		techTile: { x: 78.7, y: 35.0, width: 15.0 },
		federationToken: { x: 68.5, y: 73.0, width: 9.5 }
	}
};
