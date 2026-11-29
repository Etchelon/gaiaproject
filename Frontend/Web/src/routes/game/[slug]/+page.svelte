<script lang="ts">
	import { untrack } from 'svelte';
	import { page } from '$app/state';
	import GamePage from '#lib/game-page/GamePage.svelte';
	import { getSignedInUser } from '#lib/remote/auth.remote.js';
	import { getGameBySlug } from '#lib/remote/game.remote.js';

	// The board is rendered on the server for the viewer: the game as they may see it, and who they are. Awaited once
	// per game: the page's live updates refresh the query later and apply only a view that changed (a failed refresh
	// keeps the shown view instead of failing the page). The address names the game by its slug; everything else
	// (moves, notes, rollback, live updates) uses its id.
	const load = (slug: string) => untrack(() => Promise.all([getGameBySlug(slug), getSignedInUser()]));

	const slug = $derived(page.params.slug!);
	const query = $derived(getGameBySlug(slug));
	const [game, user] = $derived(await load(slug));
</script>

{#key slug}
	<GamePage id={game.id} {query} {game} userId={user?.id ?? null} />
{/key}
