<script lang="ts" module>
	import { FinalScoringTileType } from '#lib/dto/enums.js';

	const WIDTH_TO_HEIGHT_RATIO = 4.85;
	const TILE_WIDTH_TO_HEIGHT_RATIO = 1.6;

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

	let { scoring, width }: { scoring: FinalScoringStateDto; width: number } = $props();

	const { store } = getGamePageContext();

	const height = $derived(width / WIDTH_TO_HEIGHT_RATIO);
</script>

<div class="final-scoring-track" style:width={`${width}px`} style:height={`${height}px`}>
	<div class="wrapper wh-full">
		<div class="player-scorings" style:width={`${width}px`} style:height={`${height}px`}>
			{#each scoring.players as playerAdvancement (playerAdvancement.player.id)}
				<div class="player-scoring">
					<PlayerFinalScoringAdvancement playerStatus={playerAdvancement} />
				</div>
			{/each}
		</div>
		<div class="tile" style:width={`${height * TILE_WIDTH_TO_HEIGHT_RATIO}px`}>
			<img class="wh-full" src={assetUrl(`Boards/FinalScoring/${tilePicture(finalScoringTileNames[scoring.tileId], store.game.expansion)}.webp`)} alt="" />
		</div>
	</div>
</div>

<style>
	.wrapper {
		display: flex;
	}

	.player-scorings {
		flex: 1 1 auto;
		display: flex;
		flex-direction: column;
		justify-content: space-around;
	}

	.player-scoring {
		height: 22.5%;
	}

	.tile {
		height: 100%;
		flex: 0 0 auto;
		margin-left: auto;
	}
</style>
