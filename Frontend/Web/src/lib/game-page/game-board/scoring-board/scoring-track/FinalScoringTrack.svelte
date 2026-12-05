<script lang="ts" module>
	import { FinalScoringTileType } from '#lib/dto/enums.js';

	/** Where a final scoring track lies on the round board, in the board picture's pixels */
	export interface FinalScoringTrackGeometry {
		/** the left edge of space 0 */
		x: number;
		/** the top of the band the players' cubes sit in */
		y: number;
		tileX: number;
		tileY: number;
	}

	// in the board picture's pixels, from BGA's layout of it: the band of cubes, the tile
	const BAND_HEIGHT = 141;
	const TILE_WIDTH = 199;
	const TILE_HEIGHT = 128;

	const finalScoringTileNames: Record<FinalScoringTileType, string> = {
		[FinalScoringTileType.BuildingsInAFederation]: 'FINfed',
		[FinalScoringTileType.BuildingsOnTheMap]: 'FINbld',
		[FinalScoringTileType.KnownPlanetTypes]: 'FINtyp',
		[FinalScoringTileType.GaiaPlanets]: 'FINgai',
		[FinalScoringTileType.Sectors]: 'FINsec',
		[FinalScoringTileType.Satellites]: 'FINsat',
		[FinalScoringTileType.Asteroids]: 'FINast',
		[FinalScoringTileType.DeepSpaceSectors]: 'FINdsp',
		[FinalScoringTileType.InstituteToAcademyDistance]: 'FINdst',
	};
</script>

<script lang="ts">
	import type { FinalScoringStateDto } from '#lib/dto/interfaces.js';
	import { assetUrl, tilePicture } from '#lib/utils/miscellanea.js';
	import { getGamePageContext } from '../../../GamePage.context.js';
	import PlayerFinalScoringAdvancement from './PlayerFinalScoringAdvancement.svelte';

	/** scale: screen pixels per pixel of the board picture */
	let { scoring, scale, geometry }: { scoring: FinalScoringStateDto; scale: number; geometry: FinalScoringTrackGeometry } = $props();

	const { store } = getGamePageContext();
</script>

<div
	class="player-scorings"
	style:left={`${geometry.x * scale}px`}
	style:top={`${geometry.y * scale}px`}
	style:width={`${(geometry.tileX - geometry.x) * scale}px`}
	style:height={`${BAND_HEIGHT * scale}px`}
>
	{#each scoring.players as playerAdvancement (playerAdvancement.player.id)}
		<PlayerFinalScoringAdvancement playerStatus={playerAdvancement} {scale} />
	{/each}
</div>
<div
	class="tile"
	style:left={`${geometry.tileX * scale}px`}
	style:top={`${geometry.tileY * scale}px`}
	style:width={`${TILE_WIDTH * scale}px`}
	style:height={`${TILE_HEIGHT * scale}px`}
>
	<img class="wh-full" src={assetUrl(`Boards/FinalScoring/${tilePicture(finalScoringTileNames[scoring.tileId], store.game.expansion)}.webp`)} alt="" />
</div>

<style>
	.player-scorings {
		position: absolute;
		display: flex;
		flex-direction: column;
		justify-content: space-evenly;
	}

	.tile {
		position: absolute;
	}
</style>
