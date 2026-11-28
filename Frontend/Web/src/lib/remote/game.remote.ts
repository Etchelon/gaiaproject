import * as v from 'valibot';
import { query } from '$app/server';
import type { GameStateDto } from '#lib/dto/interfaces.js';
import { api, routes } from '#lib/server/api.js';

/**
 * The game as its viewer may see it (Game/{id}): a player's own hidden information only reaches that player. Open to
 * spectators and signed-out visitors, like the C# route it reads; when signed in, api.ts sends the user's token, which
 * picks the viewer. Refreshed by the game page's live updates (GameFetchQueue).
 */
export const getGame = query(v.pipe(v.string(), v.nonEmpty()), async (id) => api.get<GameStateDto>(routes.game(id)));
