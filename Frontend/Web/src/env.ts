import { defineEnvVars } from '@sveltejs/kit/env';
import * as v from 'valibot';

const address = v.pipe(v.string(), v.trim(), v.url());

// Read at start-up and refused when missing or malformed. Local values are in .env.local.
export const variables = defineEnvVars({
	PUBLIC_SUPABASE_URL: {
		public: true,
		description: 'The Supabase project address (sign-in and live updates)',
		schema: address
	},
	PUBLIC_SUPABASE_PUBLISHABLE_KEY: {
		public: true,
		description: "The Supabase project's publishable key (sb_publishable_...)",
		schema: v.pipe(v.string(), v.trim(), v.startsWith('sb_publishable_'))
	},
	API_BASE_URL: {
		description: "The C# server's address; only the website's server knows it",
		schema: address
	}
});
