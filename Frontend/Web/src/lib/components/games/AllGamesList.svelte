<script lang="ts">
	import { afterNavigate } from '$app/navigation';
	import { getAllGames } from '#lib/remote/games.remote.js';
	import Button from '#lib/ui/Button.svelte';
	import ListHeader from '#lib/ui/ListHeader.svelte';
	import ListItem from '#lib/ui/ListItem.svelte';
	import Spinner from '#lib/ui/Spinner.svelte';
	import LoadError from '../LoadError.svelte';
	import GameListItem from './GameListItem.svelte';

	let { kind }: { kind: 'active' | 'finished' } = $props();

	const PAGE_SIZE = 5;
	const titles = { active: 'Ongoing games', finished: 'Finished games' };
	let pages = $state(1);

	// Entered from another page of the app: the cached list may be from an earlier visit
	afterNavigate(({ type }) => {
		if (type !== 'enter') void getAllGames({ kind, page: 0, pageSize: PAGE_SIZE }).refresh();
	});
</script>

<!-- Everybody's games of a kind, PAGE_SIZE at a time, with "load more". -->
<svelte:boundary>
	<section class="bg-surface-item">
		<ListHeader>{titles[kind]}</ListHeader>
		{#each { length: pages }, page (page)}
			{@const result = await getAllGames({ kind, page, pageSize: PAGE_SIZE })}
			{#each result.items as game (game.id)}
				<GameListItem {game} />
			{/each}
			{#if page === 0 && result.items.length === 0}
				<ListItem><span class="gaia-font">Nothing here!</span></ListItem>
			{/if}
			{#if page === pages - 1 && result.hasMore}
				{#if $effect.pending()}
					<Spinner padded />
				{:else}
					<Button fill="clear" expand class="my-3" onclick={() => pages++}>Load more games</Button>
				{/if}
			{/if}
		{/each}
	</section>

	{#snippet failed(error, reset)}
		<LoadError message="Could not fetch games" {error} retry={reset} />
	{/snippet}
</svelte:boundary>
