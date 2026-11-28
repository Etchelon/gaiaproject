import { getRequestEvent } from '$app/server';
import type { UserInfoDto } from '#lib/dto/interfaces.js';
import { DEFAULT_AVATAR } from '#lib/utils/miscellanea.js';

/** The user's profile row, read with their own rights (row level security), or null before the first save. */
export async function readProfile(userId: string): Promise<UserInfoDto | null> {
	const { locals } = getRequestEvent();
	const { data, error } = await locals.supabase.from('profiles').select('*').eq('id', userId).maybeSingle();
	if (error) throw new Error(`The profile could not be read: ${error.message}`);
	if (!data) return null;
	return {
		id: data.id,
		username: data.username,
		avatar: data.avatar_url ?? DEFAULT_AVATAR,
		firstName: data.first_name ?? '',
		lastName: data.last_name ?? '',
		memberSince: data.created_at
	};
}
