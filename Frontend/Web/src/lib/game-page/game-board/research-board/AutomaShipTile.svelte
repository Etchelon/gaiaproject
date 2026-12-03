<script lang="ts" module>
	// the centres of the action spaces 1 to 3 on the three tiles' action sides, in percentages of the picture: the same on
	// all three, measured on a test page; a token is as wide as this share of the tile
	const MARK_X = [20.5, 49.2, 78.2];
	const MARK_Y = 73.9;
	const MARK_WIDTH = 22;
</script>

<script lang="ts">
	import { Spaceship } from '#lib/dto/enums.js';
	import type { AutomaShipTileDto } from '#lib/dto/interfaces.js';
	import { localizeEnum } from '#lib/utils/localization.js';
	import { assetUrl } from '#lib/utils/miscellanea.js';

	/** One of the Automa's spaceship tiles (LF p.11), contained in its slot: its power tokens on the spaces covered this round */
	let { tile }: { tile: AutomaShipTileDto } = $props();

	const shipName = $derived(localizeEnum(tile.ship, 'Spaceship'));
	const side = $derived(tile.actionSide ? 'actions' : 'ship');
	const picture = $derived(`Boards/Ships/Automa/${Spaceship[tile.ship]}${tile.actionSide ? 'Actions' : 'Ship'}.webp`);
	const title = $derived(`Automa: the ${shipName}, ${tile.actionSide ? 'explored' : 'not explored yet'}`);
</script>

<div class="automa-ship-tile" data-automa-ship-tile={tile.ship} data-side={side} {title}>
	<img class="picture" src={assetUrl(picture)} alt={shipName} />
	{#if tile.actionSide}
		{#each tile.marked ?? [] as space (space)}
			<img
				class="mark"
				data-automa-ship-mark={space}
				style:left={`${MARK_X[space - 1]}%`}
				style:top={`${MARK_Y}%`}
				style:width={`${MARK_WIDTH}%`}
				src={assetUrl('Markers/Power.webp')}
				alt=""
			/>
		{/each}
	{/if}
</div>

<style>
	/* as tall as its slot, as wide as the picture's proportions make it, centred: the slot is a little wider than the tile */
	.automa-ship-tile {
		position: relative;
		height: 100%;
		aspect-ratio: 132 / 154;
		margin: 0 auto;
	}

	.picture {
		display: block;
		width: 100%;
		height: 100%;
	}

	/* centred on its space: the same rule as the page that set the percentages */
	.mark {
		position: absolute;
		transform: translate(-50%, -50%);
	}
</style>
