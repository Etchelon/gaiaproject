import type { SignedInUser, TypedSupabaseClient } from '#lib/supabase/types.js';

// See https://svelte.dev/docs/kit/types#app.d.ts
declare global {
	namespace App {
		interface Locals {
			/** The Supabase client of this request, acting with the user's own rights (row level security). */
			supabase: TypedSupabaseClient;
			/** The signed-in user, verified by hooks.server.ts; null when signed out. */
			user: SignedInUser | null;
		}
	}
}

export {};
