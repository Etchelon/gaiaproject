<script lang="ts">
	import type { GameInfoDto } from '#lib/dto/interfaces.js';
	import { by } from '#lib/utils/collections.js';
	import { formatDate } from '#lib/utils/dates.js';
	import GamePlayer from './GamePlayer.svelte';

	let { game }: { game: GameInfoDto } = $props();

	const players = $derived(game.players.toSorted(by((p) => p.placement)));
</script>

<!-- A game in a list: its name, when it started or finished, and its players. Opens the game. -->
<a href="/game/{game.id}" class="flex bg-surface-item pl-4 text-on-surface no-underline hover:bg-ion-dark/5">
	<div class="gaia-font min-w-0 flex-1 border-b border-line py-2.5 pr-4">
		<h2 class="ellipsify text-base">{game.name}</h2>
		<p class="text-sm text-on-surface-muted">
			{game.ended ? `Finished on ${formatDate(game.ended)}` : `Started on ${formatDate(game.created)}`}
		</p>
		<div class="-mb-1 flex items-center gap-2 overflow-x-auto overflow-y-hidden pt-1 md:gap-4">
			{#each players as player (player.id)}
				<div class="shrink-0"><GamePlayer {player} /></div>
			{/each}
		</div>
	</div>
</a>
