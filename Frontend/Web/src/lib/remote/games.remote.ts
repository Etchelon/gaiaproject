import * as v from 'valibot';
import { query } from '$app/server';
import type { GameInfoDto, Page } from '#lib/dto/interfaces.js';
import { api, routes } from '#lib/server/api.js';
import { requireUser } from '#lib/server/auth.js';

/** The signed-in user's games of a kind ("waiting" = waiting for them), newest first. */
export const getUserGames = query(v.picklist(['active', 'waiting', 'finished']), async (kind) => {
	requireUser();
	const games = await api.get<GameInfoDto[]>(routes.userGames(kind));
	return games.toSorted((a, b) => Date.parse(b.created) - Date.parse(a.created));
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
