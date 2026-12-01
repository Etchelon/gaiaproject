<script lang="ts">
	import type { MoveEventDto } from '#lib/dto/interfaces.js';
	import { getGamePageContext } from '../GamePage.context.js';
	import { describeEvents, playerLookup } from '../moves/event-parts.js';
	import EntryText from './EntryText.svelte';

	let { message, events }: { message: string; events: MoveEventDto[] } = $props();

	const { store } = getGamePageContext();
	// a system entry has no mover: its message, then every player's group with the player's name
	const parts = $derived(describeEvents(events, message, playerLookup(store.game.players), null));
</script>

<div class="flex items-center bg-white px-4 py-2 text-xl text-black">
	<div class="gaia-font my-1 min-w-0 flex-auto text-center text-base break-words text-gray-900"><EntryText {parts} /></div>
</div>
