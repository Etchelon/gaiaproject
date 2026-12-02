<script lang="ts">
	import type { GameSubLogDto, MoveEventDto } from '#lib/dto/interfaces.js';
	import { getRaceColors } from '#lib/utils/race-utils.js';
	import { getGamePageContext } from '../GamePage.context.js';
	import { describeEvents, playerLookup, sign } from '../moves/event-parts.js';
	import EntryText from './EntryText.svelte';

	let { message, events, subLogs = null }: { message: string; events: MoveEventDto[]; subLogs?: GameSubLogDto[] | null } = $props();

	const { store } = getGamePageContext();
	// a system entry has no mover: its message, then every player's group with the player's name; a card never draws them
	const parts = $derived(subLogs ? [] : describeEvents(events, message, playerLookup(store.game.players), null));

	const ORDINALS = ['1st', '2nd', '3rd', '4th'];
	const ordinal = (place: number) => ORDINALS[place - 1] ?? `${place}th`;
</script>

{#if subLogs}
	<!-- a card (a final scoring step): its title, then a row per scored player; its events are for the animation only -->
	<div class="bg-white px-4 py-2 text-black">
		<div class="gaia-font my-1 text-center text-base break-words text-gray-900">{message}</div>
		{#each subLogs as row, i (i)}
			<div class="gaia-font my-1 flex items-center gap-2 text-sm text-gray-900">
				{#if row.place !== null}
					<span class="w-8 shrink-0 font-bold">{ordinal(row.place)}</span>
				{/if}
				{#if row.player === ''}
					<!-- the neutral player: a grey of its own, as getRaceColors(null) is black -->
					<span class="shrink-0 rounded bg-gray-500 px-1.5 text-white">Neutral player</span>
				{:else}
					{@const [color, contrast] = getRaceColors(row.race)}
					<span class="shrink-0 rounded px-1.5" style:background-color={color} style:color={contrast}>{row.player}</span>
				{/if}
				<span class="min-w-0 flex-auto break-words">{row.message}</span>
				{#if row.points !== null}
					<span class="shrink-0"><EntryText parts={[{ text: sign(row.points) }, { icon: 'vp' }]} /></span>
				{/if}
			</div>
		{/each}
	</div>
{:else}
	<div class="flex items-center bg-white px-4 py-2 text-xl text-black">
		<div class="gaia-font my-1 min-w-0 flex-auto text-center text-base break-words text-gray-900"><EntryText {parts} /></div>
	</div>
{/if}
