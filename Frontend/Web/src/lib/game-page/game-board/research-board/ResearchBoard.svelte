<script lang="ts" module>
	import type { ElementSize } from '#lib/utils/types.js';

	const HEIGHT_TO_WIDTH_RATIO = 0.932;
	// the colonization overlay's strip under the board, as wide as the Q.I.C. corner (36% of the board), with the
	// picture's proportions (423 x 171)
	const STRIP_WIDTH_SHARE = 0.36;
	const STRIP_HEIGHT_TO_WIDTH_RATIO = STRIP_WIDTH_SHARE * (171 / 423);
	const freeTilesLeftMargins = ['7%', '17%', '15.5%'];

	/** The board's own size: with the strip, board and strip together fit the box they are given */
	const calculateSize = (parentWidth: number, parentHeight: number | undefined, withStrip: boolean): ElementSize => {
		const ratio = HEIGHT_TO_WIDTH_RATIO + (withStrip ? STRIP_HEIGHT_TO_WIDTH_RATIO : 0);
		const width = parentHeight !== undefined ? Math.min(parentWidth, parentHeight / ratio) : parentWidth;
		return { width, height: width * HEIGHT_TO_WIDTH_RATIO };
	};
</script>

<script lang="ts">
	import { Expansion } from '#lib/dto/enums.js';
	import type { ResearchBoardDto } from '#lib/dto/interfaces.js';
	import { assetUrl } from '#lib/utils/miscellanea.js';
	import { getGamePageContext } from '../../GamePage.context.js';
	import ActionSpace from '../ActionSpace.svelte';
	import AutomaShipTile from './AutomaShipTile.svelte';
	import ColonizationOverlay from './ColonizationOverlay.svelte';
	import EconomyTile from './EconomyTile.svelte';
	import ResearchTrack from './research-track/ResearchTrack.svelte';
	import TechnologyTileStack from './TechnologyTileStack.svelte';

	let { board, width, height }: { board: ResearchBoardDto; width: number; height?: number } = $props();

	const { store } = getGamePageContext();
	// a Lost Fleet game covers the Q.I.C. actions (LF p.10): the board lists none. A game stored before that keeps them
	const covered = $derived(store.game.expansion === Expansion.LostFleet && board.qicActions.length === 0);
	// in the solo game the Automa's tiles lie over them and the overlay under the board (LF p.11)
	const automaShipTiles = $derived(covered ? board.automaShipTiles : undefined);
	const size = $derived(calculateSize(width, height, automaShipTiles !== undefined));
</script>

{#if automaShipTiles}
	<div class="board-and-strip" style:width={`${size.width}px`}>
		{@render researchBoard()}
		<div
			class="strip"
			style:width={`${size.width * STRIP_WIDTH_SHARE}px`}
			style:height={`${size.width * STRIP_HEIGHT_TO_WIDTH_RATIO}px`}
		>
			<ColonizationOverlay />
		</div>
	</div>
{:else}
	{@render researchBoard()}
{/if}

{#snippet researchBoard()}
	<div class="research-board" style:width={`${size.width}px`} style:height={`${size.height}px`}>
		<img class="image" src={assetUrl('Boards/ResearchBoard.webp')} alt="" />
		{#if board.economyTile !== undefined}
			<!-- before the tracks, so that the players' markers are drawn over it -->
			<div class="economy-tile">
				<EconomyTile side={board.economyTile} />
			</div>
		{/if}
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
				{#if automaShipTiles}
					{#each automaShipTiles as tile (tile.ship)}
						<div class="qic-action">
							<AutomaShipTile {tile} />
						</div>
					{/each}
				{:else if covered}
					<ColonizationOverlay />
				{:else}
					{#each board.qicActions as qa (`${qa.kind}_${qa.type}`)}
						<div class="qic-action">
							<ActionSpace space={qa} />
						</div>
					{/each}
				{/if}
			</div>
		</div>
	</div>
{/snippet}

<style>
	.strip {
		margin-left: auto;
	}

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

	/* over the income symbols of levels 3 and 4 of the Economy area (LF p.6), in percentages of the board, measured on a
	   test page: the level numbers, level 2's and level 5's fields and the 3 power between levels 2 and 3 stay visible */
	.economy-tile {
		position: absolute;
		left: 71.4%;
		top: 17%;
		width: 9.9%;
		height: 14.3%;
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
