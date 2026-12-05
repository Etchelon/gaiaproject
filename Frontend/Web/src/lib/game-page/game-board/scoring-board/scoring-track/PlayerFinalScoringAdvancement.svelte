<script lang="ts" module>
	// in the board picture's pixels, from BGA's layout of it: space 0 is 33 wide at 0, space 1 starts at 47, each next one 38 further
	const SPACE_WIDTH = 33;
	const CUBE_SIZE = 26;
	const spaceLeft = (space: number): number => (space === 0 ? 0 : 47 + 38 * (space - 1));
	const cubeLeft = (space: number): number => spaceLeft(space) + (SPACE_WIDTH - CUBE_SIZE) / 2;
</script>

<script lang="ts">
	import type { PlayerFinalScoringStatusDto } from '#lib/dto/interfaces.js';
	import { getRaceColors } from '#lib/utils/race-utils.js';

	/** scale: screen pixels per pixel of the board picture */
	let { playerStatus, scale }: { playerStatus: PlayerFinalScoringStatusDto; scale: number } = $props();

	const [color, borderColor] = $derived(getRaceColors(playerStatus.player?.raceId));
	// past 10, one cube stays on space 0 and a second one marks count - 10, as the track always showed it
	const spaces = $derived(playerStatus.count > 10 ? [0, playerStatus.count - 10] : [playerStatus.count]);
</script>

<div class="player-final-scoring-advancement" style:height={`${CUBE_SIZE * scale}px`}>
	{#each spaces as space, i (i)}
		<div
			class="cube"
			style:border-color={borderColor}
			style:background-color={color}
			style:left={`${cubeLeft(space) * scale}px`}
			style:width={`${CUBE_SIZE * scale}px`}
			style:height={`${CUBE_SIZE * scale}px`}
		></div>
	{/each}
</div>

<style>
	.player-final-scoring-advancement {
		position: relative;
		width: 100%;
	}

	.cube {
		position: absolute;
		top: 0;
		border: 1px solid;
		border-radius: 3px;
	}
</style>
