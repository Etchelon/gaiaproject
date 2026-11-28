<script lang="ts">
	import { afterNavigate } from '$app/navigation';
	import { getSignedInUser } from '#lib/remote/auth.remote.js';
	import { getUserGames } from '#lib/remote/games.remote.js';
	import LoadError from '../LoadError.svelte';
	import GameCard from './GameCard.svelte';

	let { kind }: { kind: 'active' | 'finished' } = $props();

	// Entered from another page of the app: the cached list may be from an earlier visit
	afterNavigate(({ type }) => {
		if (type !== 'enter') void getUserGames(kind).refresh();
	});

	// the games waiting for the user's move come first
	const isYourTurn = (players: { id: string; isActive: boolean }[], userId: string | undefined) => players.some((p) => p.isActive && p.id === userId);
</script>

<!-- The signed-in user's games of a kind, one per line. -->
<svelte:boundary>
	{@const [user, games] = await Promise.all([getSignedInUser(), getUserGames(kind)])}
	<div class="flex flex-col gap-2.5">
		{#each kind === 'active' ? games.toSorted((a, b) => Number(isYourTurn(b.players, user?.id)) - Number(isYourTurn(a.players, user?.id))) : games as game (game.id)}
			<GameCard {game} userId={user?.id ?? null} layout="row" />
		{:else}
			<p class="hud p-5 text-nebula">Nothing here!</p>
		{/each}
	</div>

	{#snippet failed(error, reset)}
		<LoadError message="Could not fetch games" {error} retry={reset} />
	{/snippet}
</svelte:boundary>
