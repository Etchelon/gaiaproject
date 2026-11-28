<script lang="ts" module>
	import type { ElementSize } from '#lib/utils/types.js';

	const HEIGHT_TO_WIDTH_RATIO = 0.932;
	const freeTilesLeftMargins = ['7%', '17%', '15.5%'];

	const calculateSize = (parentWidth: number, parentHeight?: number): ElementSize => {
		if (parentHeight !== undefined) {
			const widthFromHeight = parentHeight / HEIGHT_TO_WIDTH_RATIO;
			if (widthFromHeight <= parentWidth) return { width: widthFromHeight, height: parentHeight };
		}

		return { width: parentWidth, height: parentWidth * HEIGHT_TO_WIDTH_RATIO };
	};
</script>

<script lang="ts">
	import type { ResearchBoardDto } from '#lib/dto/interfaces.js';
	import { assetUrl } from '#lib/utils/miscellanea.js';
	import ActionSpace from '../ActionSpace.svelte';
	import ResearchTrack from './research-track/ResearchTrack.svelte';
	import TechnologyTileStack from './TechnologyTileStack.svelte';

	let { board, width, height }: { board: ResearchBoardDto; width: number; height?: number } = $props();

	const size = $derived(calculateSize(width, height));
</script>

<div class="research-board" style:width={`${size.width}px`} style:height={`${size.height}px`}>
	<img class="image" src={assetUrl('Boards/ResearchBoard.webp')} alt="" />
	<div class="tracks">
		{#each board.tracks as track (track.id)}
			<ResearchTrack {track} width={(size.width * 0.975) / 6} height={size.height * 0.725} />
		{/each}
	</div>
	<div class="free-tiles">
		{#each board.freeStandardTiles as stack, index (stack.type)}
			<div class="free-tile" style:margin-left={freeTilesLeftMargins[index]}>
				<TechnologyTileStack {stack} />
			</div>
		{/each}
	</div>
	<div class="actions">
		<div class="power-actions">
			{#each board.powerActions as pa (`${pa.kind}_${pa.type}`)}
				<div class="power-action">
					<ActionSpace space={pa} />
				</div>
			{/each}
		</div>
		<div class="qic-actions">
			{#each board.qicActions as qa (`${qa.kind}_${qa.type}`)}
				<div class="qic-action">
					<ActionSpace space={qa} />
				</div>
			{/each}
		</div>
	</div>
</div>

<style>
	.research-board {
		position: relative;
		background-color: #efefef;
	}

	.image {
		width: 100%;
		height: 100%;
		position: absolute;
		top: 0;
		left: 0;
	}

	.tracks {
		display: flex;
		width: 100%;
		height: 72.5%;
		padding-left: 0.5%;
		position: absolute;
		top: 0;
		left: 0;
	}

	.free-tiles {
		display: flex;
		width: 100%;
		height: 14%;
		padding: 0.6%;
		position: absolute;
		top: 72.5%;
		left: 0;
	}

	.free-tile {
		width: 16%;
	}

	.actions {
		display: flex;
		width: 100%;
		height: 13.5%;
		padding: 0 2% 0 1.8%;
		position: absolute;
		top: 86.5%;
		left: 0;
	}

	.power-actions {
		display: flex;
		justify-content: space-between;
		width: 64%;
		height: 100%;
	}

	.power-action {
		width: calc(100% / 7 - 2px);
		height: 100%;
		position: relative;
	}

	.qic-actions {
		display: flex;
		width: 36%;
		height: 100%;
	}

	.qic-action {
		width: calc(100% / 3);
		height: 100%;
		position: relative;
	}
</style>
