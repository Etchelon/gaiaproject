import { createServerClient } from '@supabase/ssr';
import { isAuthRetryableFetchError } from '@supabase/supabase-js';
import { error } from '@sveltejs/kit';
import type { Handle } from '@sveltejs/kit/hooks';
import { PUBLIC_SUPABASE_PUBLISHABLE_KEY, PUBLIC_SUPABASE_URL } from '$app/env/public';
import type { Database } from '#lib/supabase/db.js';

// Every request gets a Supabase client built on its cookies, and the user whose token verifies. Reading the claims
// refreshes an expired session with its refresh token and writes the new cookies on the response, so a page never
// sees a signed-in user as signed out because their access token ran out. Remote functions check locals.user
// themselves (requireUser): this hook guards no path.
export const handle: Handle = async ({ event, resolve }) => {
	if (event.url.pathname === '/healthz') return resolve(event);

	const supabase = createServerClient<Database>(PUBLIC_SUPABASE_URL, PUBLIC_SUPABASE_PUBLISHABLE_KEY, {
		cookies: {
			getAll: () => event.cookies.getAll(),
			setAll: (cookiesToSet, headers) => {
				for (const { name, value, options } of cookiesToSet) event.cookies.set(name, value, { ...options, path: '/' });
				if (Object.keys(headers).length) event.setHeaders(headers);
			}
		}
	});
	event.locals.supabase = supabase;

	const { data, error: authError } = await supabase.auth.getClaims();
	// Auth not answering is not "signed out": say so, and let the user try again.
	if (authError && isAuthRetryableFetchError(authError)) error(503, 'The sign-in service cannot be reached: try again in a moment.');
	event.locals.user = data ? { id: data.claims.sub, email: data.claims.email } : null;

	const response = await resolve(event);
	// A page made for a signed-in user must never be kept by a shared cache (remote functions set their own)
	if (event.locals.user && !response.headers.has('cache-control')) response.headers.set('cache-control', 'private, no-store');
	return response;
};
