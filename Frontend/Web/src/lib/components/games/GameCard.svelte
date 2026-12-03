<script lang="ts">
	import { Expansion, GamePhase } from '#lib/dto/enums.js';
	import type { GameInfoDto } from '#lib/dto/interfaces.js';
	import { by } from '#lib/utils/collections.js';
	import { formatDate } from '#lib/utils/dates.js';
	import PlayerChip from './PlayerChip.svelte';

	interface Props {
		game: GameInfoDto;
		/** the signed-in user, or null: marks their turn and shows them as "You" */
		userId: string | null;
		/** card: for a grid; row: one per line on large screens (the full lists) */
		layout?: 'card' | 'row';
	}

	let { game, userId, layout = 'card' }: Props = $props();

	const ended = $derived(game.ended !== null);
	const players = $derived(game.players.toSorted(by((p) => p.placement)));
	const active = $derived(ended ? undefined : game.players.find((p) => p.isActive));
	const yourTurn = $derived(!!userId && active?.id === userId);
	const phase = $derived(ended ? 'Finished' : game.currentPhase === GamePhase.Setup ? 'Setup' : 'Rounds');
	const mark = $derived(game.expansion === Expansion.LostFleet ? ' · Lost Fleet' : '');
	const meta = $derived((game.ended ? `Finished on ${formatDate(game.ended)}` : `Started on ${formatDate(game.created)} · ${phase} phase`) + mark);
	const row = $derived(layout === 'row');
</script>

<!-- A game in a list: name, dates and phase, its players, whose turn it is. Opens the game. -->
<a
	href="/game/{game.slug}"
	class="hud flex flex-col gap-3.5 p-4 text-starlight no-underline transition-colors hover:border-rule-strong {yourTurn ? 'hud-gold' : ''} {row
		? 'lg:flex-row lg:items-center lg:gap-6'
		: ''}"
>
	{#if yourTurn}<span class="tag-turn">Your turn</span>{/if}
	<div class="flex min-w-0 items-start justify-between gap-3 {row ? 'lg:w-[340px] lg:shrink-0 lg:flex-col-reverse lg:justify-end lg:gap-2' : ''}">
		<div class="max-w-full min-w-0">
			<h3 title={game.name} class="gaia-font ellipsify text-[15px] tracking-wide {yourTurn ? 'pr-24' : ''}">{game.name}</h3>
			<p class="mt-1 text-[12.5px] text-nebula">{meta}</p>
		</div>
		{#if !yourTurn}<span class="tag-phase {ended ? 'text-nebula' : 'text-atmosphere'}">{phase}</span>{/if}
	</div>
	<div class="flex flex-wrap gap-x-4 gap-y-3 {row ? 'lg:flex-1' : ''}">
		{#each players as player (player.id)}
			<PlayerChip {player} isYou={player.id === userId} {ended} />
		{/each}
	</div>
	{#if active && !yourTurn}
		<p class="flex min-w-0 items-center gap-2 border-t border-rule pt-2.5 text-[12.5px] whitespace-nowrap text-nebula {row ? 'lg:w-[200px] lg:shrink-0 lg:border-0 lg:pt-0' : ''}">
			<span class="size-[7px] shrink-0 rounded-full bg-atmosphere shadow-[0_0_0_4px_rgb(76_201_240/0.13)]" aria-hidden="true"></span>
			<span class="flex min-w-0 gap-x-1 {row ? 'lg:flex-col lg:leading-snug' : ''}">
				<span>Waiting for</span>
				<span class="ellipsify min-w-0 font-medium text-starlight" title={active.username}>{active.username}</span>
			</span>
		</p>
	{/if}
</a>
