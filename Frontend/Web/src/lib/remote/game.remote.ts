import * as v from 'valibot';
import { command, query } from '$app/server';
import type { ActionDto, GameLogDto, GameStateDto, LastSeenDto } from '#lib/dto/interfaces.js';
import { api, routes } from '#lib/server/api.js';
import { requireUser } from '#lib/server/auth.js';

const gameId = v.pipe(v.string(), v.nonEmpty());
const gameSlug = v.pipe(v.string(), v.nonEmpty());

/**
 * The game with that slug as its viewer may see it (GameBySlug/{slug}): a player's own hidden information only reaches
 * that player. Open to spectators and signed-out visitors, like the C# route it reads; when signed in, api.ts sends the
 * user's token, which picks the viewer. Refreshed by the game page's live updates and after the player's own action
 * (GameFetchQueue). An unknown slug is a 404.
 */
export const getGameBySlug = query(gameSlug, async (slug) => api.get<GameStateDto>(routes.gameBySlug(slug)));

/**
 * The game's log groups with their move events (GameLogs/{id}), oldest first: every group, or only those after the
 * given action (the system groups after it included). Open to everyone, like getGameBySlug. An unknown game is a 404.
 */
export const getGameLogs = query(
	v.object({ gameId, afterActionId: v.optional(v.pipe(v.number(), v.integer(), v.minValue(0))) }),
	async ({ gameId, afterActionId }) => api.get<GameLogDto[]>(routes.gameLogs(gameId, afterActionId))
);

/** The last move of the game the signed-in viewer has seen (LastSeen/{id}); null when none. An unknown game is a 404. */
export const getLastSeen = query(gameId, async (id) => {
	requireUser();
	return api.get<LastSeenDto>(routes.lastSeen(id));
});

/**
 * Remembers that the signed-in player has seen the game up to that action (MarkSeen/{id}); the C# server keeps the
 * highest and refuses a viewer who is no player of the game.
 */
export const markSeen = command(
	v.object({ gameId, actionId: v.pipe(v.number(), v.integer(), v.minValue(1)) }),
	async ({ gameId, actionId }) => {
		requireUser('command');
		await api.post(routes.markSeen(gameId), { actionId });
	}
);

/** What the C# server answers to a move: a refused move is a 200 too, with handled false and the reason. */
export interface ActionAnswer {
	handled: boolean;
	errorMessage?: string | null;
}

/**
 * The signed-in player's move (Action/{id}): the action a workflow built, sent as it is (its Type picks the C#
 * command). Refreshes nothing itself: the page asks its fetch queue for the new view once the move is handled.
 */
export const performAction = command(
	v.object({ gameId, action: v.looseObject({ Type: v.number() }) }),
	async ({ gameId, action }) => {
		requireUser('command');
		return api.post<ActionAnswer>(routes.action(gameId), action as ActionDto);
	}
);

/** The creator rolls the game back to just after an action (RollbackGameAtAction/{id}; the C# server checks the creator). */
export const rollbackGame = command(
	v.object({ gameId, actionId: v.pipe(v.number(), v.integer(), v.minValue(1)) }),
	async ({ gameId, actionId }) => {
		requireUser('command');
		await api.get<void>(routes.rollback(gameId, actionId));
	}
);

/** The signed-in player's notes about a game (GetNotes/{id}); none is an empty text. */
export const getNotes = query(gameId, async (id) => {
	requireUser();
	return (await api.get<string | undefined>(routes.notes(id))) ?? '';
});

/** What the C# server answers to a federation check: a refused selection is a 200 too, with valid false and the reason. */
export interface FederationCheckAnswer {
	valid: boolean;
	errorMessage?: string | null;
}

/**
 * Asks the engine whether the signed-in player's selection of buildings and satellites is a legal federation
 * (CheckFederation/{id}). Read-only: nothing is saved.
 */
export const checkFederation = command(
	v.object({ gameId, selectedBuildings: v.array(v.string()), selectedSatellites: v.array(v.string()) }),
	async ({ gameId, selectedBuildings, selectedSatellites }) => {
		requireUser('command');
		return api.post<FederationCheckAnswer>(routes.checkFederation(gameId), { selectedBuildings, selectedSatellites });
	}
);

/** Saves the signed-in player's notes (SaveNotes/{id}). */
export const saveNotes = command(v.object({ gameId, notes: v.string() }), async ({ gameId, notes }) => {
	requireUser('command');
	await api.put(routes.saveNotes(gameId), { notes });
});
