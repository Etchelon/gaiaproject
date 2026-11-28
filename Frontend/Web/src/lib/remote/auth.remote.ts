import { invalid, redirect } from '@sveltejs/kit';
import * as v from 'valibot';
import { form, getRequestEvent, query } from '$app/server';
import { readProfile } from '#lib/server/profiles.js';
import { DEFAULT_AVATAR } from '#lib/utils/miscellanea.js';

/** Who is signed in, for the shell: null when signed out (never redirects). */
export const getSignedInUser = query(async () => {
	const { locals } = getRequestEvent();
	if (!locals.user) return null;
	const profile = await readProfile(locals.user.id);
	return {
		id: locals.user.id,
		email: locals.user.email ?? '',
		username: profile?.username ?? '',
		avatar: profile?.avatar ?? DEFAULT_AVATAR,
		hasProfile: profile !== null
	};
});

/** Asks Supabase to mail a sign-in link to /auth/confirm; meant for signed-out visitors. */
export const requestSignInLink = form(
	v.object({ email: v.pipe(v.string(), v.trim(), v.email('Enter a valid email address.')) }),
	async ({ email }) => {
		const { locals, url } = getRequestEvent();
		const { error } = await locals.supabase.auth.signInWithOtp({ email, options: { emailRedirectTo: `${url.origin}/auth/confirm` } });
		if (error) invalid(error.message);
		return { sent: true };
	}
);

export const signOut = form(async () => {
	const { locals } = getRequestEvent();
	if (locals.user) await locals.supabase.auth.signOut();
	locals.user = null;
	// refresh only who is signed in: refreshing every query (the default) would let the page's signed-in queries
	// redirect to the sign-in page before the redirect home lands
	void getSignedInUser().refresh();
	redirect(303, '/');
});
