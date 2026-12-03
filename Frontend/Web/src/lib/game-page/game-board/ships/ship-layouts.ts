import { Spaceship } from '#lib/dto/enums.js';

/**
 * Where things sit on each ship's picture, in percentages of the picture (x of its width, y of its height), measured by
 * eye on a test page that draws each piece over the four pictures. Later parts add the tech stack, the federation token
 * and the artifacts here.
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
		actionSpaceSize: 10.5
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
		actionSpaceSize: 9.5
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
		actionSpaceSize: 8.6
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
		actionSpaceSize: 9.5
	}
};
