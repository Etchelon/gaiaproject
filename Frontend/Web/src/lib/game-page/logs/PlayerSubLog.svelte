<script lang="ts">
	import type { GameSubLogDto } from '#lib/dto/interfaces.js';
	import { assetUrl } from '#lib/utils/miscellanea.js';
	import { getRaceColors, getRaceImage } from '#lib/utils/race-utils.js';

	let { subLog, isAnotherPlayer }: { subLog: GameSubLogDto; isAnotherPlayer: boolean } = $props();

	const [playerColor, textColor] = $derived(getRaceColors(subLog.race));
</script>

<div class="flex items-center text-xl" style:background-color={playerColor} style:color={textColor}>
	{#if isAnotherPlayer}
		<div class="mr-4 flex aspect-square size-10 items-center justify-center rounded-full">
			<img class="w-full object-cover" src={assetUrl(`Races/${getRaceImage(subLog.race)}`)} alt="" />
		</div>
	{/if}
	<p class="gaia-font my-1 min-w-0 flex-auto text-xs break-words">{subLog.message}</p>
</div>
