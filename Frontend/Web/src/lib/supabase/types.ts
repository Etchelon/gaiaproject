import type { SupabaseClient } from '@supabase/supabase-js';
import type { Database } from './db';

export type TypedSupabaseClient = SupabaseClient<Database>;

/** The user whose sign-in token the server verified for this request. */
export interface SignedInUser {
	id: string;
	email: string | undefined;
}
