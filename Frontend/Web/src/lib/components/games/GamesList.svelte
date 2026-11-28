<script lang="ts">
	import { afterNavigate } from '$app/navigation';
	import { getUserGames } from '#lib/remote/games.remote.js';
	import ListHeader from '#lib/ui/ListHeader.svelte';
	import ListItem from '#lib/ui/ListItem.svelte';
	import type { GameKind } from '#lib/utils/types.js';
	import LoadError from '../LoadError.svelte';
	import GameListItem from './GameListItem.svelte';

	let { kind }: { kind: GameKind } = $props();

	const titles: Record<GameKind, string> = { active: 'Active games', waiting: 'Waiting for you', finished: 'Finished games' };

	// Entered from another page of the app: the cached list may be from an earlier visit
	afterNavigate(({ type }) => {
		if (type !== 'enter') void getUserGames(kind).refresh();
	});
</script>

<!-- The signed-in user's games of a kind. -->
<svelte:boundary>
	<section class="bg-surface-item">
		<ListHeader>{titles[kind]}</ListHeader>
		{#each await getUserGames(kind) as game (game.id)}
			<GameListItem {game} />
		{:else}
			<ListItem><span>Nothing here!</span></ListItem>
		{/each}
	</section>

	{#snippet failed(error, reset)}
		<LoadError message="Could not fetch games" {error} retry={reset} />
	{/snippet}
</svelte:boundary>
