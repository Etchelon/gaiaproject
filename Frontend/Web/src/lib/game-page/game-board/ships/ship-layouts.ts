import { Spaceship } from '#lib/dto/enums.js';

/**
 * Where things sit on each ship's picture, in percentages of the picture (x of its width, y of its height), measured by
 * eye on the pictures. Later parts add the action spaces, the tech stack, the federation token and the artifacts here.
 */
export interface ShipLayout {
	/** under Boards/Ships/ */
	picture: string;
	/** the centre of the shuttle spaces 1 to 4: one column, so one x */
	shuttleSpacesX: number;
	shuttleSpacesY: [number, number, number, number];
}

/** A shuttle's height, in percentages of the ship's picture: it fits inside a space on all four ships */
export const SHUTTLE_HEIGHT = 14;

export const SHIP_LAYOUTS: Record<Spaceship, ShipLayout> = {
	[Spaceship.Twilight]: { picture: 'Twilight.webp', shuttleSpacesX: 23.0, shuttleSpacesY: [27.4, 43.9, 60.4, 77.5] },
	[Spaceship.Rebellion]: { picture: 'Rebellion.webp', shuttleSpacesX: 20.3, shuttleSpacesY: [24.0, 42.0, 60.0, 78.4] },
	[Spaceship.TFMars]: { picture: 'TFMars.webp', shuttleSpacesX: 22.5, shuttleSpacesY: [26.0, 43.5, 60.5, 77.0] },
	[Spaceship.Eclipse]: { picture: 'Eclipse.webp', shuttleSpacesX: 28.6, shuttleSpacesY: [23.0, 42.0, 60.4, 79.0] }
};
