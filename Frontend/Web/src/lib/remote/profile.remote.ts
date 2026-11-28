import { error, invalid } from '@sveltejs/kit';
import * as v from 'valibot';
import { form, getRequestEvent, query } from '$app/server';
import { requireUser } from '#lib/server/auth.js';
import { readProfile } from '#lib/server/profiles.js';
import { DEFAULT_AVATAR } from '#lib/utils/miscellanea.js';
import { getSignedInUser } from './auth.remote';

/** The signed-in user's profile; `isNew` before the first save (the first login: choose a username). */
export const getProfile = query(async () => {
	const user = requireUser();
	const profile = await readProfile(user.id);
	if (profile) return { ...profile, isNew: false };
	return { id: user.id, username: '', avatar: DEFAULT_AVATAR, firstName: '', lastName: '', memberSince: '', isNew: true };
});

const text = v.optional(v.pipe(v.string(), v.trim()), '');

// Other users' browsers load the avatar as an image: an http(s) address or a path of this site, nothing else
const isAvatar = (value: string) => {
	if (value === '') return true;
	if (value.startsWith('/')) return !value.startsWith('//') && !value.startsWith('/\\');
	try {
		return ['http:', 'https:'].includes(new URL(value).protocol);
	} catch {
		return false;
	}
};
const avatarText = v.optional(
	v.pipe(v.string(), v.trim(), v.check(isAvatar, 'The avatar must be an http(s) address or a path of this site.')),
	''
);

/** Saves the profile with the user's own rights (row level security lets them write only their row). */
export const saveProfile = form(
	v.object({
		username: v.pipe(v.string(), v.trim(), v.nonEmpty('Choose a username.')),
		firstName: text,
		lastName: text,
		avatar: avatarText
	}),
	async (data, issue) => {
		const user = requireUser('form');
		const { locals } = getRequestEvent();
		const { error: saveError } = await locals.supabase.from('profiles').upsert({
			id: user.id,
			username: data.username,
			first_name: data.firstName || null,
			last_name: data.lastName || null,
			avatar_url: data.avatar && data.avatar !== DEFAULT_AVATAR ? data.avatar : null
		});
		if (saveError?.code === '23505') invalid(issue.username('That username is already taken.'));
		if (saveError) error(500, `The profile could not be saved: ${saveError.message}`);

		void getProfile().refresh();
		void getSignedInUser().refresh();
		return { saved: true };
	}
);
