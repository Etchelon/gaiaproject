<script lang="ts">
	import { untrack } from 'svelte';
	import { page } from '$app/state';
	import GamePage from '#lib/game-page/GamePage.svelte';
	import { getSignedInUser } from '#lib/remote/auth.remote.js';
	import { getGame } from '#lib/remote/game.remote.js';

	// The board is rendered on the server for the viewer: the game as they may see it, and who they are. Awaited once
	// per game: the page's live updates refresh the query later and apply only a view that changed (a failed refresh
	// keeps the shown view instead of failing the page).
	const load = (id: string) => untrack(() => Promise.all([getGame(id), getSignedInUser()]));

	const id = $derived(page.params.id!);
	const query = $derived(getGame(id));
	const [game, user] = $derived(await load(id));
</script>

{#key id}
	<GamePage {id} {query} {game} userId={user?.id ?? null} />
{/key}
