<script lang="ts">
	import { afterNavigate } from '$app/navigation';
	import { getSignedInUser } from '#lib/remote/auth.remote.js';
	import { getAllGames } from '#lib/remote/games.remote.js';
	import Spinner from '#lib/ui/Spinner.svelte';
	import LoadError from '../LoadError.svelte';
	import GameCard from './GameCard.svelte';

	let { kind }: { kind: 'active' | 'finished' } = $props();

	const PAGE_SIZE = 10;
	let pages = $state(1);
	const user = $derived(await getSignedInUser());

	// Entered from another page of the app: the cached list may be from an earlier visit
	afterNavigate(({ type }) => {
		if (type !== 'enter') void getAllGames({ kind, page: 0, pageSize: PAGE_SIZE }).refresh();
	});
</script>

<!-- Everybody's games of a kind, PAGE_SIZE at a time, with "load more". -->
<svelte:boundary>
	<div class="flex flex-col gap-2.5">
		{#each { length: pages }, page (page)}
			{@const result = await getAllGames({ kind, page, pageSize: PAGE_SIZE })}
			{#each result.items as game (game.id)}
				<GameCard {game} userId={user?.id ?? null} layout="row" />
			{/each}
			{#if page === 0 && result.items.length === 0}
				<p class="hud p-5 text-nebula">Nothing here!</p>
			{/if}
			{#if page === pages - 1 && result.hasMore}
				{#if $effect.pending()}
					<Spinner padded />
				{:else}
					<button type="button" class="btn btn-outline mt-2 self-center" onclick={() => pages++}>Load more games</button>
				{/if}
			{/if}
		{/each}
	</div>

	{#snippet failed(error, reset)}
		<LoadError message="Could not fetch games" {error} retry={reset} />
	{/snippet}
</svelte:boundary>
