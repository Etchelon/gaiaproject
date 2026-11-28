import type { EmailOtpType } from '@supabase/supabase-js';
import { redirect } from '@sveltejs/kit';
import { readProfile } from '#lib/server/profiles.js';
import type { RequestHandler } from './$types';

const TYPES: EmailOtpType[] = ['email', 'magiclink', 'signup', 'invite', 'recovery', 'email_change'];

// The sign-in link of the email lands here, in one of two shapes. Our own template (supabase/templates/magic_link.html)
// carries a token hash: verifying it signs the browser in, whichever browser asked for the link. Supabase's default
// template (the one a hosted project sends until a custom SMTP sender is set up, whatever template is saved) goes
// through Supabase first and arrives with a one-time code: exchanging it works in the browser that asked for the link
// (the code's other half is in that browser's cookies). The cookies are written by hooks.server.ts's client. A first
// login (no profile yet) goes on to the profile page to choose a username.
export const GET: RequestHandler = async ({ url, locals }) => {
	const tokenHash = url.searchParams.get('token_hash');
	const type = url.searchParams.get('type') as EmailOtpType | null;
	const code = url.searchParams.get('code');
	let userId: string | undefined;
	if (tokenHash && type && TYPES.includes(type)) {
		const { data, error } = await locals.supabase.auth.verifyOtp({ type, token_hash: tokenHash });
		if (!error) userId = data.user?.id;
	} else if (code) {
		const { data, error } = await locals.supabase.auth.exchangeCodeForSession(code);
		if (!error) userId = data.user?.id;
	}
	if (userId) {
		const profile = await readProfile(userId);
		redirect(303, profile ? '/' : '/profile');
	}
	redirect(303, '/login?error=link');
};
