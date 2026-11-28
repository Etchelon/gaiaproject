<script lang="ts">
	import type { GameLogDto } from '#lib/dto/interfaces.js';
	import { assetUrl } from '#lib/utils/miscellanea.js';
	import { getRaceColors, getRaceImage } from '#lib/utils/race-utils.js';
	import PlayerSubLog from './PlayerSubLog.svelte';

	interface Props {
		log: GameLogDto;
		/** the viewer may roll the game back to this action (the rollback prompt is the interactive half's) */
		canRollback: boolean;
		doRollback: (actionId: number) => void;
	}

	let { log }: Props = $props();

	const [playerColor, textColor] = $derived(getRaceColors(log.race));
</script>

<div class="flex items-center px-4 py-2 text-xl" style:background-color={playerColor} style:color={textColor}>
	<div class="mr-4 flex aspect-square size-10 shrink-0 items-center justify-center rounded-full">
		<img class="w-full object-cover" src={assetUrl(`Races/${getRaceImage(log.race)}`)} alt="" />
	</div>
	<div class="min-w-0 flex-auto">
		<p class="gaia-font my-1 min-w-0 flex-auto text-sm break-words">{log.message}</p>
		{#each log.subLogs as subLog, i (i)}
			<PlayerSubLog {subLog} isAnotherPlayer={log.player !== subLog.player} />
		{/each}
	</div>
</div>
