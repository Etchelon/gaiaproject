import * as v from 'valibot';
import { query } from '$app/server';
import type { UserInfoDto } from '#lib/dto/interfaces.js';
import { api, routes } from '#lib/server/api.js';
import { requireUser } from '#lib/server/auth.js';

/** The users whose username or name contains the filter (the C# server finds nobody for fewer than 2 characters). */
export const searchUsers = query(v.pipe(v.string(), v.trim(), v.minLength(2), v.maxLength(100)), async (filter) => {
	requireUser();
	return api.get<UserInfoDto[]>(routes.searchUsers(filter));
});
