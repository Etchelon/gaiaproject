import { error } from '@sveltejs/kit';
import { API_BASE_URL } from '$app/env/private';
import { getRequestEvent } from '$app/server';
import type { GameKind } from '#lib/utils/types.js';

// The only module that knows the C# server's address and routes. It sends the request's verified access token, when
// there is one, as a bearer token (the C# server picks the viewer from it), and turns the C# server's refusals into
// SvelteKit errors. Called from remote functions only.

/** The C# server's routes: each URL is a route string declared in Backend/Server/Games/*Endpoints.cs or Users/UsersEndpoints.cs. */
export const routes = {
	userGames: (kind: GameKind) => `api/GaiaProject/UserGames?kind=${kind}`,
	allGames: (kind: GameKind, page: number, pageSize: number) =>
		`api/GaiaProject/AllGames?kind=${kind}&page=${page}&pageSize=${pageSize}`,
	createGame: 'api/GaiaProject/CreateGame',
	searchUsers: (filter: string) => `api/Users/Search/${encodeURIComponent(filter)}`,
	gameBySlug: (slug: string) => `api/GaiaProject/GameBySlug/${encodeURIComponent(slug)}`,
	gameLogs: (gameId: string, afterActionId?: number) =>
		`api/GaiaProject/GameLogs/${encodeURIComponent(gameId)}${afterActionId === undefined ? '' : `?afterActionId=${afterActionId}`}`,
	lastSeen: (gameId: string) => `api/GaiaProject/LastSeen/${encodeURIComponent(gameId)}`,
	markSeen: (gameId: string) => `api/GaiaProject/MarkSeen/${encodeURIComponent(gameId)}`,
	action: (gameId: string) => `api/GaiaProject/Action/${encodeURIComponent(gameId)}`,
	rollback: (gameId: string, actionId: number) => `api/GaiaProject/RollbackGameAtAction/${encodeURIComponent(gameId)}?actionId=${actionId}`,
	notes: (gameId: string) => `api/GaiaProject/GetNotes/${encodeURIComponent(gameId)}`,
	saveNotes: (gameId: string) => `api/GaiaProject/SaveNotes/${encodeURIComponent(gameId)}`,
	checkFederation: (gameId: string) => `api/GaiaProject/CheckFederation/${encodeURIComponent(gameId)}`
};

const base = API_BASE_URL.replace(/\/+$/, '');

async function call<T>(method: 'GET' | 'POST' | 'PUT', route: string, body?: unknown): Promise<T> {
	const { locals } = getRequestEvent();
	const headers: Record<string, string> = {};
	if (locals.user) {
		// hooks.server.ts verified (and if needed refreshed) this session before any remote function runs
		const { data } = await locals.supabase.auth.getSession();
		if (data.session) headers.Authorization = `Bearer ${data.session.access_token}`;
	}
	if (body !== undefined) headers['Content-Type'] = 'application/json';

	let response: Response;
	try {
		response = await fetch(`${base}/${route}`, { method, headers, body: body === undefined ? undefined : JSON.stringify(body) });
	} catch {
		error(503, 'The game server cannot be reached: try again in a moment.');
	}

	if (response.ok) {
		const text = await response.text();
		if (!text) return undefined as T;
		return (response.headers.get('content-type')?.includes('json') ? JSON.parse(text) : text) as T;
	}
	switch (response.status) {
		case 400:
			// the C# server explains a refusal in plain text ("Choose a username first.")
			error(400, (await response.text()) || 'The game server refused the request.');
		case 401:
			error(401, 'Sign in to see this.');
		case 403:
			error(403, 'You are not allowed to see this.');
		case 404:
			error(404, 'Not found');
		default:
			error(502, `The game server answered ${response.status} ${response.statusText}.`);
	}
}

export const api = {
	get: <T>(route: string) => call<T>('GET', route),
	post: <T = void>(route: string, body?: unknown) => call<T>('POST', route, body),
	put: <T = void>(route: string, body?: unknown) => call<T>('PUT', route, body)
};
