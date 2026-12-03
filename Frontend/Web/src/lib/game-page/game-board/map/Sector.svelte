<script lang="ts" module>
	import { PlanetType, Spaceship, TileKind } from '#lib/dto/enums.js';
	import type { HexDto, SectorDto } from '#lib/dto/interfaces.js';
	import { hexSide, hexSpike } from './shape-utils.js';

	const getX = (column: number, hexWidth: number) => (hexWidth - hexSpike(hexWidth)) * column;
	const getY = (row: number, hexHeight: number) => (hexHeight / 2) * row;

	const span = (values: number[]) => Math.max(...values) - Math.min(...values);

	// A tile's box holds its hexes: for a space sector's 19 hexes this is 3 hexes and 2 sides across, 5 hexes down.
	const boxWidth = (hexes: HexDto[], hexWidth: number) =>
		(span(hexes.map((h) => h.column)) * (hexWidth + hexSide(hexWidth))) / 2 + hexWidth;
	const boxHeight = (hexes: HexDto[], hexHeight: number) => (span(hexes.map((h) => h.row)) * hexHeight) / 2 + hexHeight;

	const interspacePicture = ({ spaceship, planetType }: HexDto) =>
		spaceship != null
			? Spaceship[spaceship]
			: planetType === PlanetType.Asteroids
				? 'Asteroids'
				: planetType === PlanetType.Protoplanet
					? 'Protoplanet'
					: 'Empty';

	interface PicturePlacement {
		left: number;
		top: number;
		width: number;
		height: number;
		degrees: number;
	}

	// A deep-space picture shows its tile with hex 0 on the left and hexes 1 and 2 on the right, the centre of gravity
	// of the three at 4/7 of its width and half its height. It is laid with that point on the notch's centre of gravity
	// and turned clockwise a third of a turn per turn of the tile (tile hex i lies on notch hex i + turn, clockwise);
	// a notch with two hexes on its left side is the picture's form turned by a sixth more.
	const deepSpacePlacement = (sector: SectorDto, hexWidth: number, hexHeight: number): PicturePlacement => {
		const centresX = sector.hexes.map((h) => getX(h.column - sector.column, hexWidth) + hexWidth / 2);
		const centresY = sector.hexes.map((h) => getY(h.row - sector.row, hexHeight) + hexHeight / 2);
		const gravityX = centresX.reduce((a, b) => a + b, 0) / centresX.length;
		const gravityY = centresY.reduce((a, b) => a + b, 0) / centresY.length;
		const isOppositeForm = sector.hexes.filter((h) => h.column === sector.column).length === 2;
		const width = 1.75 * hexWidth;
		const height = 2 * hexHeight;
		return {
			left: gravityX - (width * 4) / 7,
			top: gravityY - height / 2,
			width,
			height,
			degrees: sector.rotation * 120 + (isOppositeForm ? 60 : 0)
		};
	};
</script>

<script lang="ts">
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

	const deepSpace = $derived(
		sector.tileKind === TileKind.DeepSpace ? deepSpacePlacement(sector, hexWidth, hexHeight) : null
	);
</script>

<div
	class="sector"
	class:deep-space={deepSpace !== null}
	style:width={`${boxWidth(sector.hexes, hexWidth)}px`}
	style:height={`${boxHeight(sector.hexes, hexHeight)}px`}
	style:top={`${getY(sector.row, hexHeight) + yOffset}px`}
	style:left={`${getX(sector.column, hexWidth) + xOffset}px`}
>
	{#if deepSpace}
		<img
			class="image"
			style:left={`${deepSpace.left}px`}
			style:top={`${deepSpace.top}px`}
			style:width={`${deepSpace.width}px`}
			style:height={`${deepSpace.height}px`}
			style:transform={`rotate(${deepSpace.degrees}deg)`}
			src={assetUrl(`Sectors/DeepSpace/${sector.id}.webp`)}
			alt=""
		/>
	{:else if sector.tileKind === TileKind.Interspace}
		<img class="image fill" src={assetUrl(`Sectors/Interspace/${interspacePicture(sector.hexes[0])}.webp`)} alt="" />
	{:else}
		<img class="image fill" style:transform={`rotateZ(-${sector.rotation * 60}deg)`} src={assetUrl(`Sectors/${sector.id}.webp`)} alt="" />
	{/if}
	{#each sector.hexes as hex (hex.id)}
		<Hex {hex} tileRow={sector.row} tileColumn={sector.column} width={hexWidth} />
	{/each}
</div>

<style>
	.sector {
		position: absolute;
		overflow: hidden;
		pointer-events: none;
	}

	/* the picture of a three-hex tile is wider than the box of a notch of the opposite form */
	.sector.deep-space {
		overflow: visible;
	}

	.image {
		position: absolute;
	}

	.image.fill {
		width: 100%;
		height: 100%;
		top: 0;
		left: 0;
	}

	/* the centre of gravity of the picture's three hexes */
	.sector.deep-space .image {
		transform-origin: calc(400% / 7) 50%;
	}
</style>
