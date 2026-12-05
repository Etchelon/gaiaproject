<script lang="ts" module>
	import type { FinalScoringTrackGeometry } from './FinalScoringTrack.svelte';

	// the picture is BGA's round board, 1068 x 1054; every place below is in its pixels, from BGA's own layout of it
	const BOARD_WIDTH = 1068;
	const BOARD_HEIGHT = 1054;
	const ROUND_TILE_WIDTH = 182;

	// each round's tile, its box before the turn (round 1 on the left of the arc, round 6 on the right), turned about its centre
	const roundTiles = new Map<number, { x: number; y: number; rotation: number }>([
		[1, { x: 189, y: 343, rotation: -75 }],
		[2, { x: 256, y: 225, rotation: -45 }],
		[3, { x: 373, y: 157, rotation: -15 }],
		[4, { x: 510, y: 157, rotation: 15 }],
		[5, { x: 627, y: 225, rotation: 45 }],
		[6, { x: 694, y: 343, rotation: 75 }]
	]);

	// the two final scoring tracks: their spaces 0 to 10 from x, the players' cubes in a band from y, the tile's box at the end
	const finalTracks: FinalScoringTrackGeometry[] = [
		{ x: 183, y: 530, tileX: 626, tileY: 530 },
		{ x: 183, y: 716, tileX: 626, tileY: 730 }
	];
</script>

<script lang="ts">
	import type { ScoringTrackDto } from '#lib/dto/interfaces.js';
	import { assetUrl } from '#lib/utils/miscellanea.js';
	import FinalScoringTrack from './FinalScoringTrack.svelte';
	import RoundScoringTile from './RoundScoringTile.svelte';

	let { board, width }: { board: ScoringTrackDto; width: number } = $props();

	// screen pixels per pixel of the picture
	const scale = $derived(width / BOARD_WIDTH);
</script>

<div class="scoring-track" style:width={`${width}px`} style:height={`${BOARD_HEIGHT * scale}px`}>
	<img class="image" src={assetUrl('Boards/ScoreTrack.webp')} alt="" />
	{#each board.scoringTiles as roundTile (roundTile.roundNumber)}
		{@const place = roundTiles.get(roundTile.roundNumber)!}
		<div class="round-tile" style:left={`${place.x * scale}px`} style:top={`${place.y * scale}px`} style:transform={`rotateZ(${place.rotation}deg)`}>
			<RoundScoringTile tile={roundTile} width={ROUND_TILE_WIDTH * scale} />
		</div>
	{/each}
	{#each [board.finalScoring1, board.finalScoring2] as finalScoring, index (finalScoring.tileId)}
		<FinalScoringTrack scoring={finalScoring} {scale} geometry={finalTracks[index]} />
	{/each}
</div>

<style>
	.scoring-track {
		position: relative;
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
</style>
