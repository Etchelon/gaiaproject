<script lang="ts" module>
	import type { ElementSize } from '#lib/utils/types.js';

	const WIDTH_TO_HEIGHT_RATIO = 0.962;

	const roundTileCoordinates = new Map<number, { top: number; left: number; rotation: number }>([
		[1, { top: 0.255, left: 0.075, rotation: -74 }],
		[2, { top: 0.115, left: 0.159, rotation: -43 }],
		[3, { top: 0.038, left: 0.305, rotation: -14 }],
		[4, { top: 0.04, left: 0.4725, rotation: 15 }],
		[5, { top: 0.12, left: 0.618, rotation: 45 }],
		[6, { top: 0.26, left: 0.7, rotation: 75 }]
	]);

	const finalScoringTrackCoordinates = new Map<number, { top: number; left: number }>([
		[0, { top: 0.495, left: 0.06 }],
		[1, { top: 0.73, left: 0.06 }]
	]);

	const getRoundTileCoordinates = (round: number, width: number) => {
		const coordinates = roundTileCoordinates.get(round)!;
		return `top: ${coordinates.top * width}px; left: ${coordinates.left * width}px; transform: rotateZ(${coordinates.rotation}deg)`;
	};

	const getFinalScoringTrackCoordinates = (index: number, { width, height }: ElementSize) => {
		const coordinates = finalScoringTrackCoordinates.get(index)!;
		return `top: ${coordinates.top * height}px; left: ${coordinates.left * width}px`;
	};
</script>

<script lang="ts">
	import type { ScoringTrackDto } from '#lib/dto/interfaces.js';
	import { assetUrl } from '#lib/utils/miscellanea.js';
	import FinalScoringTrack from './FinalScoringTrack.svelte';
	import RoundScoringTile from './RoundScoringTile.svelte';

	let { board, width }: { board: ScoringTrackDto; width: number } = $props();

	const height = $derived(width * WIDTH_TO_HEIGHT_RATIO);
</script>

<div class="scoring-track" style:width={`${width}px`} style:height={`${height}px`}>
	<img class="image" src={assetUrl('Boards/ScoreTrack.webp')} alt="" />
	{#each board.scoringTiles as roundTile (roundTile.roundNumber)}
		<div class="round-tile" style={getRoundTileCoordinates(roundTile.roundNumber, width)}>
			<RoundScoringTile tile={roundTile} width={width * 0.225} />
		</div>
	{/each}
	{#each [board.finalScoring1, board.finalScoring2] as finalScoring, index (finalScoring.tileId)}
		<div class="final-scoring" style={getFinalScoringTrackCoordinates(index, { width, height })}>
			<FinalScoringTrack scoring={finalScoring} width={width * 0.81} />
		</div>
	{/each}
</div>

<style>
	.scoring-track {
		position: relative;
		width: 100%;
		background-color: black;
		border-width: 3px;
		border-style: solid;
		border-color: lightgray;
		border-radius: 10px;
	}

	.image {
		width: 100%;
		height: 100%;
		position: absolute;
		top: 0;
		left: 0;
	}

	.round-tile {
		position: absolute;
	}

	.final-scoring {
		position: absolute;
		height: auto;
	}
</style>
