import * as v from 'valibot';
import { command, getRequestEvent, query } from '$app/server';
import { AutomaDifficulty, Expansion, MapShape, Race, RaceSelectionMode, TurnOrderSelectionMode } from '#lib/dto/enums.js';
import type { CreateGameCommand, CreatedGameDto, GameInfoDto, Page } from '#lib/dto/interfaces.js';
import { api, routes } from '#lib/server/api.js';
import { requireUser } from '#lib/server/auth.js';
import { randomGameName } from '#lib/server/game-names.js';

/** The signed-in user's games of a kind ("waiting" = waiting for them), newest first. */
export const getUserGames = query(v.picklist(['active', 'waiting', 'finished']), async (kind) => {
	requireUser();
	const games = await api.get<GameInfoDto[]>(routes.userGames(kind));
	return games.toSorted((a, b) => Date.parse(b.created) - Date.parse(a.created));
});

/**
 * How many games wait for the signed-in user's move, for the menu: 0 when signed out, never a redirect (the menu is
 * still on screen while a sign-out goes home, and getUserGames would send it to sign-in instead).
 */
export const getWaitingCount = query(async () => {
	if (!getRequestEvent().locals.user) return 0;
	return (await api.get<GameInfoDto[]>(routes.userGames('waiting'))).length;
});

/** Everybody's games, a page at a time. Open to signed-out visitors, like the C# route it reads. */
export const getAllGames = query(
	v.object({
		kind: v.picklist(['active', 'finished']),
		page: v.pipe(v.number(), v.integer(), v.minValue(0)),
		pageSize: v.pipe(v.number(), v.integer(), v.minValue(1), v.maxValue(50))
	}),
	async ({ kind, page, pageSize }) => api.get<Page<GameInfoDto>>(routes.allGames(kind, page, pageSize))
);

/** A random, readable name for a new game. Refresh it to draw another (calling it again answers the cached one). */
export const getRandomGameName = query(async () => {
	requireUser();
	return randomGameName();
});

/** Starts a game with the signed-in user and the chosen players (or, with `automa`, alone against the Automa); answers the new game's id and slug. */
export const createGame = command(
	v.pipe(
		v.object({
			gameName: v.pipe(v.string(), v.trim(), v.nonEmpty('Choose a game name.')),
			playerIds: v.pipe(v.array(v.string()), v.maxLength(3)),
			automa: v.nullable(v.object({ faction: v.nullable(v.enum(Race)), difficulty: v.enum(AutomaDifficulty) })),
			raceSelectionMode: v.enum(RaceSelectionMode),
			balancingMethod: v.nullable(v.picklist(['auction', 'sector-rotation'])),
			startingVPs: v.pipe(v.number(), v.integer(), v.minValue(10)),
			expansion: v.enum(Expansion)
		}),
		v.forward(
			v.check(({ automa, playerIds }) => automa !== null || playerIds.length >= 1, 'Add at least 1 player.'),
			['playerIds']
		),
		v.forward(
			v.check(({ automa, playerIds }) => automa === null || playerIds.length === 0, 'The Automa only plays solo games.'),
			['playerIds']
		),
	),
	async ({ gameName, playerIds, automa, raceSelectionMode, balancingMethod, startingVPs, expansion }) => {
		requireUser('command');
		const body: CreateGameCommand = {
			playerIds,
			options: {
				gameName,
				factionSelectionMode: raceSelectionMode,
				turnOrderSelectionMode: TurnOrderSelectionMode.Random,
				auction: automa === null && balancingMethod === 'auction',
				rotateSectorsInSetup: balancingMethod === 'sector-rotation',
				// as the old site did: the number of the other players (a solo game plays on the 2-player map)
				mapShape: automa ? MapShape.Standard2P : (playerIds.length as MapShape),
				startingVPs,
				...(automa ? { automa } : {}),
				...(expansion !== Expansion.None ? { expansion } : {})
			}
		};
		const created = await api.post<CreatedGameDto>(routes.createGame, body);
		void getUserGames('active').refresh();
		void getUserGames('waiting').refresh();
		void getWaitingCount().refresh();
		return created;
	}
);
