import { createBrowserClient } from '@supabase/ssr';
import { browser } from '$app/env';
import { PUBLIC_SUPABASE_PUBLISHABLE_KEY, PUBLIC_SUPABASE_URL } from '$app/env/public';
import type { Database } from './db';
import type { TypedSupabaseClient } from './types';

let client: TypedSupabaseClient | undefined;

/**
 * The browser's Supabase client (one per tab), for Realtime: it reads the session from the same cookies the server
 * writes and gives Realtime the user's token itself. Browser only: call it in an effect or an event handler, never
 * during server rendering. Data goes through remote functions, not through this client.
 */
export function getBrowserSupabase(): TypedSupabaseClient {
	if (!browser) throw new Error('getBrowserSupabase() runs in the browser only');
	client ??= createBrowserClient<Database>(PUBLIC_SUPABASE_URL, PUBLIC_SUPABASE_PUBLISHABLE_KEY);
	return client;
}
