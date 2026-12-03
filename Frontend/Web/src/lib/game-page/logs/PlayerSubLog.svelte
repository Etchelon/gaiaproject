<script lang="ts">
	import type { GameSubLogDto } from '#lib/dto/interfaces.js';
	import { assetUrl } from '#lib/utils/miscellanea.js';
	import { getRaceColors, getRaceImage } from '#lib/utils/race-utils.js';
	import { getGamePageContext } from '../GamePage.context.js';
	import { describeEvents, moverIdOf, playerLookup } from '../moves/event-parts.js';
	import EntryText from './EntryText.svelte';

	let { subLog, isAnotherPlayer }: { subLog: GameSubLogDto; isAnotherPlayer: boolean } = $props();

	const { store } = getGamePageContext();
	const [playerColor, textColor] = $derived(getRaceColors(subLog.race));
	const parts = $derived.by(() => {
		const players = playerLookup(store.game.players);
		return describeEvents(subLog.events ?? [], subLog.message, players, moverIdOf(subLog.player, players), { ships: store.shipsByHex });
	});
</script>

<div class="flex items-center text-xl" style:background-color={playerColor} style:color={textColor}>
	{#if isAnotherPlayer}
		<div class="mr-4 flex aspect-square size-10 items-center justify-center rounded-full">
			<img class="w-full object-cover" src={assetUrl(`Races/${getRaceImage(subLog.race)}`)} alt="" />
		</div>
	{/if}
	<div class="gaia-font my-1 min-w-0 flex-auto text-xs break-words"><EntryText {parts} /></div>
</div>
