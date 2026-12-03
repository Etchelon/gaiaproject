<script lang="ts">
	import { getRaceColors } from '#lib/utils/race-utils.js';
	import { getGamePageContext } from '../GamePage.context.js';
	import type { LogEntry } from '../moves/log-entries.js';
	import { describeEvents, moverIdOf, playerLookup } from '../moves/event-parts.js';
	import EntryText from './EntryText.svelte';

	/** One move, as the player's name in their race colour and then what they did (short: its main clause only) */
	let { entry, short = false }: { entry: LogEntry; short?: boolean } = $props();

	const { store } = getGamePageContext();
	const players = $derived(playerLookup(store.game.players));
	const parts = $derived(
		entry.isSystem ? [{ text: entry.message }] : describeEvents(entry.events, entry.message, players, moverIdOf(entry.player, players), { short, ships: store.shipsByHex })
	);
	const [color, contrast] = $derived(getRaceColors(entry.race));
</script>

<span class="inline-flex flex-wrap items-center gap-x-1.5 gap-y-0.5">
	{#if !entry.isSystem}
		<span class="rounded px-1.5" style:background-color={color} style:color={contrast}>{entry.player}</span>
	{/if}
	<EntryText {parts} />
</span>
