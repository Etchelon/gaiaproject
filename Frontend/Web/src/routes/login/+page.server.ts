import { redirect } from '@sveltejs/kit';
import type { PageServerLoad } from './$types';

// A signed-in user has nothing to do here: the redirect has to happen before rendering.
export const load: PageServerLoad = ({ locals }) => {
	if (locals.user) redirect(303, '/');
};
