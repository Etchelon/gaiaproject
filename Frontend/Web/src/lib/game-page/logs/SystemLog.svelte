<script lang="ts">
	import type { GameSubLogDto, MoveEventDto } from '#lib/dto/interfaces.js';
	import { assetUrl } from '#lib/utils/miscellanea.js';
	import { getRaceColors, getRaceImage } from '#lib/utils/race-utils.js';
	import { getGamePageContext } from '../GamePage.context.js';
	import { describeEvents, playerLookup, sign } from '../moves/event-parts.js';
	import EntryText from './EntryText.svelte';

	let { message, events, subLogs = null }: { message: string; events: MoveEventDto[]; subLogs?: GameSubLogDto[] | null } = $props();

	const { store } = getGamePageContext();
	// a system entry has no mover: its message, then every player's group with the player's name; a card never draws them
	const parts = $derived(subLogs ? [] : describeEvents(events, message, playerLookup(store.game.players), null));

	const ORDINALS = ['1st', '2nd', '3rd', '4th'];
	const ordinal = (place: number) => ORDINALS[place - 1] ?? `${place}th`;
	// rows without a place (tracks, resources, auction) read best from the most points down; stable, so ties keep their order
	const rows = $derived(subLogs && subLogs.every((row) => row.place === null) ? subLogs.toSorted((a, b) => (b.points ?? 0) - (a.points ?? 0)) : subLogs);
</script>

{#if subLogs}
	<!-- a card (a final scoring step): its title, then a row per scored player; its events are for the animation only -->
	<div class="bg-white px-4 py-2 text-black">
		<div class="gaia-font my-1 text-center text-sm break-words text-gray-900">{message}</div>
		{#each rows ?? [] as row, i (i)}
			<!-- first line: the place, the race and the name; second line: the points, then what earned them -->
			<div class="gaia-font my-2 text-xs text-gray-900">
				<div class="flex items-center gap-2">
					{#if row.place !== null}
						<span class="shrink-0 font-bold">{ordinal(row.place)}</span>
					{/if}
					{#if row.player === ''}
						<!-- the neutral player: no race, and a grey of its own, as getRaceColors(null) is black -->
						<span class="size-6 shrink-0 rounded-full bg-gray-500" aria-hidden="true"></span>
						<span class="min-w-0 truncate rounded bg-gray-500 px-1.5 text-white">Neutral player</span>
					{:else}
						{@const [color, contrast] = getRaceColors(row.race)}
						<img class="size-6 shrink-0 rounded-full object-cover" src={assetUrl(`Races/${getRaceImage(row.race)}`)} alt="" />
						<span class="min-w-0 truncate rounded px-1.5" style:background-color={color} style:color={contrast}>{row.player}</span>
					{/if}
				</div>
				<div class="mt-0.5 flex flex-wrap items-center gap-x-1.5">
					{#if row.points !== null}
						<span class="font-bold"><EntryText parts={[{ text: sign(row.points) }, { icon: 'vp' }]} /></span>
						<span>-</span>
					{/if}
					<span class="min-w-0 break-words">{row.message}</span>
				</div>
			</div>
		{/each}
	</div>
{:else}
	<div class="flex items-center bg-white px-4 py-2 text-xl text-black">
		<div class="gaia-font my-1 min-w-0 flex-auto text-center text-base break-words text-gray-900"><EntryText {parts} /></div>
	</div>
{/if}
