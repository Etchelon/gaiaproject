import { error, redirect } from '@sveltejs/kit';
import { getRequestEvent } from '$app/server';
import type { SignedInUser } from '#lib/supabase/types.js';

/**
 * The signed-in user of the current request. Every remote function that needs one calls this itself (a guard in
 * hooks does not cover remote functions). A signed-out caller is sent to the sign-in page; in a `command`, where
 * redirects are not allowed, pass `'command'` to answer 401 instead.
 */
export function requireUser(caller: 'query' | 'form' | 'command' = 'query'): SignedInUser {
	const { locals } = getRequestEvent();
	if (locals.user) return locals.user;
	if (caller === 'command') error(401, 'Sign in first.');
	redirect(303, '/login');
}
