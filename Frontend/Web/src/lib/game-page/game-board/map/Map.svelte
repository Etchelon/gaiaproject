<script lang="ts" module>
	import { MapShape } from '#lib/dto/enums.js';
	import type { MapDto } from '#lib/dto/interfaces.js';
	import { hexSide, hexWidth as hexWidthFromHeight } from './shape-utils.js';

	const tileSpacings = {
		verticalSpacing: 5,
		horizontalSpacing: 5
	};

	//#region Sizing

	const getSectorXOffset = (sectorNumber: number, shape: MapShape): number => {
		switch (shape) {
			default:
				throw new Error(`Shape ${shape} not handled`);
			// The Lost Fleet's tiles lie against each other: their places come from the coordinates alone
			case MapShape.LostFleet1P:
			case MapShape.LostFleet2P:
			case MapShape.LostFleet3P:
			case MapShape.LostFleet4P:
				return 0;
			case 1:
			case 2:
				return (sectorNumber < 2 ? sectorNumber + 1 : sectorNumber < 5 ? (sectorNumber - 2) * 1.25 : sectorNumber - 5 + 1) * tileSpacings.horizontalSpacing;
			case 3:
				return (sectorNumber < 3 ? sectorNumber : sectorNumber < 5 ? sectorNumber - 3 + 0.5 : sectorNumber - 5) * tileSpacings.horizontalSpacing;
			case 4:
				return (sectorNumber < 3 ? sectorNumber + 1 : sectorNumber < 7 ? (sectorNumber - 3) * 1.25 : sectorNumber - 7 + 1) * tileSpacings.horizontalSpacing;
		}
	};

	const getSectorYOffset = (sectorNumber: number, shape: MapShape): number => {
		switch (shape) {
			default:
				throw new Error(`Shape ${shape} not handled`);
			case MapShape.LostFleet1P:
			case MapShape.LostFleet2P:
			case MapShape.LostFleet3P:
			case MapShape.LostFleet4P:
				return 0;
			case 1:
			case 2:
				return (sectorNumber < 2 ? 0 : sectorNumber < 5 ? 1 : 2) * tileSpacings.verticalSpacing;
			case 3:
				return (sectorNumber < 3 ? 0 : sectorNumber < 5 ? 1 : 2) * tileSpacings.verticalSpacing;
			case 4:
				return (sectorNumber < 3 ? 0 : sectorNumber < 7 ? 1 : 2) * tileSpacings.verticalSpacing;
		}
	};

	const getHexHeight = (mapHeight: number, shape: MapShape) => {
		switch (shape) {
			default:
				throw new Error(`Map shape ${shape} not yet supported.`);
			case 1:
			case 2:
				return mapHeight / 13;
			case 3:
			case 4:
				return mapHeight / 13.5;
		}
	};

	interface HexDimensions {
		hexWidth: number;
		hexHeight: number;
		mapWidth: number;
		mapHeight: number;
	}

	const calculateDimensionsFromHeight = (parentHeight: number, shape: MapShape): HexDimensions => {
		const totalYSpacing = 2 * tileSpacings.verticalSpacing;
		const mapHeight = parentHeight;
		const hexHeight = getHexHeight(mapHeight - totalYSpacing, shape);
		const hexWidth = hexWidthFromHeight(hexHeight);
		let mapWidth = 0;
		let totalXSpacing = 0;
		switch (shape) {
			default:
				throw new Error(`Map shape ${shape} not yet supported.`);
			case 1:
			case 2:
				totalXSpacing = 3 * tileSpacings.horizontalSpacing;
				mapWidth = hexWidth * (8 + 7 * Math.sin(Math.PI / 6)) + totalXSpacing;
				break;
			case 3:
				totalXSpacing = 3 * tileSpacings.horizontalSpacing;
				mapWidth = hexWidth * (8.5 + 7.5 * Math.sin(Math.PI / 6)) + totalXSpacing;
				break;
			case 4:
				totalXSpacing = 4 * tileSpacings.horizontalSpacing;
				mapWidth = hexWidth * (10.5 + 9.5 * Math.sin(Math.PI / 6)) + totalXSpacing;
				break;
		}
		return { hexWidth, hexHeight, mapWidth, mapHeight };
	};

	const isDrawnFromCoordinates = (shape: MapShape) => shape === MapShape.LostFleet1P || shape === MapShape.LostFleet2P || shape === MapShape.LostFleet3P || shape === MapShape.LostFleet4P;

	// The map is as tall as its largest row plus a hex (half a hex per row) and as wide as its largest column plus a hex
	// (three quarters of a hex per column).
	const calculateDimensionsFromCoordinates = (parentHeight: number, map: MapDto): HexDimensions => {
		const mapHeight = parentHeight;
		const hexHeight = mapHeight / ((map.rows + 2) / 2);
		const hexWidth = hexWidthFromHeight(hexHeight);
		const mapWidth = (map.columns * (hexWidth + hexSide(hexWidth))) / 2 + hexWidth;
		return { hexWidth, hexHeight, mapWidth, mapHeight };
	};

	//#endregion
</script>

<script lang="ts">
	import Sector from './Sector.svelte';

	let { map, height }: { map: MapDto; height: number } = $props();

	const dimensions = $derived(
		isDrawnFromCoordinates(map.shape)
			? calculateDimensionsFromCoordinates(height - 4, map)
			: calculateDimensionsFromHeight(height - 4, map.shape)
	);
</script>

<div class="map" style:width={`${dimensions.mapWidth}px`} style:height={`${dimensions.mapHeight}px`}>
	{#each map.sectors as sector (sector.id)}
		<Sector
			{sector}
			hexWidth={dimensions.hexWidth}
			hexHeight={dimensions.hexHeight}
			xOffset={getSectorXOffset(sector.number, map.shape)}
			yOffset={getSectorYOffset(sector.number, map.shape)}
		/>
	{/each}
</div>

<style>
	.map {
		position: relative;
		pointer-events: none;
	}
</style>
