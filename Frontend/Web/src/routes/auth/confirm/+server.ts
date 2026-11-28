import type { EmailOtpType } from '@supabase/supabase-js';
import { redirect } from '@sveltejs/kit';
import { readProfile } from '#lib/server/profiles.js';
import type { RequestHandler } from './$types';

const TYPES: EmailOtpType[] = ['email', 'magiclink', 'signup', 'invite', 'recovery', 'email_change'];

// The sign-in link of the email (supabase/templates/magic_link.html) lands here: verifying its token hash signs the
// browser in (the cookies are written by hooks.server.ts's client), whichever browser asked for the link. A first
// login (no profile yet) goes on to the profile page to choose a username.
export const GET: RequestHandler = async ({ url, locals }) => {
	const tokenHash = url.searchParams.get('token_hash');
	const type = url.searchParams.get('type') as EmailOtpType | null;
	if (tokenHash && type && TYPES.includes(type)) {
		const { data, error } = await locals.supabase.auth.verifyOtp({ type, token_hash: tokenHash });
		if (!error && data.user) {
			const profile = await readProfile(data.user.id);
			redirect(303, profile ? '/' : '/profile');
		}
	}
	redirect(303, '/login?error=link');
};
