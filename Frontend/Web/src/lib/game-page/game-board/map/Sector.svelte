<script lang="ts" module>
	import { hexSpike, tileHeight, tileWidth } from './shape-utils.js';

	const getX = (column: number, hexWidth: number) => (hexWidth - hexSpike(hexWidth)) * column;
	const getY = (row: number, hexHeight: number) => (hexHeight / 2) * row;
</script>

<script lang="ts">
	import type { SectorDto } from '#lib/dto/interfaces.js';
	import { assetUrl } from '#lib/utils/miscellanea.js';
	import Hex from './hex/Hex.svelte';

	interface Props {
		sector: SectorDto;
		hexWidth: number;
		hexHeight: number;
		xOffset: number;
		yOffset: number;
	}

	let { sector, hexWidth, hexHeight, xOffset, yOffset }: Props = $props();
</script>

<div
	class="sector"
	style:width={`${tileWidth(hexWidth)}px`}
	style:height={`${tileHeight(hexWidth, hexHeight)}px`}
	style:top={`${getY(sector.row, hexHeight) + yOffset}px`}
	style:left={`${getX(sector.column, hexWidth) + xOffset}px`}
>
	<img class="image" style:transform={`rotateZ(-${sector.rotation * 60}deg)`} src={assetUrl(`Sectors/${sector.id}.webp`)} alt="" />
	{#each sector.hexes as hex (hex.id)}
		<Hex {hex} width={hexWidth} />
	{/each}
</div>

<style>
	.sector {
		position: absolute;
		overflow: hidden;
		pointer-events: none;
	}

	.image {
		position: absolute;
		width: 100%;
		height: 100%;
		top: 0;
		left: 0;
	}
</style>
