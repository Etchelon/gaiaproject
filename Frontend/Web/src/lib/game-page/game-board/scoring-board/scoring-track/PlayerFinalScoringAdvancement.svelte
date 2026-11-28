<script lang="ts" module>
	const getCubeX = (count: number): string => `${count === 0 ? 1 : 8.85 * (count - 1) + 11}%`;
</script>

<script lang="ts">
	import type { PlayerFinalScoringStatusDto } from '#lib/dto/interfaces.js';
	import { getRaceColors } from '#lib/utils/race-utils.js';

	let { playerStatus }: { playerStatus: PlayerFinalScoringStatusDto } = $props();

	const [color, borderColor] = $derived(getRaceColors(playerStatus.player?.raceId));
</script>

<div class="player-final-scoring-advancement wh-full">
	<div class="cube" style:border-color={borderColor} style:background-color={color} style:left={getCubeX(playerStatus.count > 10 ? 0 : playerStatus.count)}></div>
	{#if playerStatus.count > 10}
		<div class="cube" style:border-color={borderColor} style:background-color={color} style:left={getCubeX(playerStatus.count - 10)}></div>
	{/if}
</div>

<style>
	.player-final-scoring-advancement {
		position: relative;
	}

	.cube {
		position: absolute;
		width: calc(6% + 2px); /* 2px is twice the border */
		padding-top: 6%;
		top: 0;
		border: 1px solid;
		border-radius: 3px;
	}
</style>
