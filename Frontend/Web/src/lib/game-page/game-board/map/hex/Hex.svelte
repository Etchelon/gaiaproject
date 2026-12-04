<script lang="ts" module>
	import { hexHeight, hexSide } from '../shape-utils.js';

	interface HexSizingProps {
		width: number;
		height: number;
		side: number;
	}

	// A hex's place inside its tile, from its row and column relative to the tile's smallest ones: half a hex down per
	// row, three quarters of a hex across per column. scripts/hex-position-proof.mjs shows a space sector's hexes stay
	// where the old table by index put them.
	const getX = (columnInTile: number, width: number, side: number) => (columnInTile * (width + side)) / 2;
	const getY = (rowInTile: number, height: number) => (rowInTile * height) / 2;

	const hexCorners = ({ width, height, side }: HexSizingProps) =>
		[
			{ x: (width - side) / 2, y: 0 },
			{ x: (width + side) / 2, y: 0 },
			{ x: width, y: height / 2 },
			{ x: (width + side) / 2, y: height },
			{ x: (width - side) / 2, y: height },
			{ x: 0, y: height / 2 }
		]
			.map((p) => `${p.x},${p.y}`)
			.join(' ');
</script>

<script lang="ts">
	import { BuildingType, PlanetType, Race } from '#lib/dto/enums.js';
	import type { HexDto } from '#lib/dto/interfaces.js';
	import { assetUrl } from '#lib/utils/miscellanea.js';
	import { InteractiveElementType } from '#lib/utils/types.js';
	import { animKey } from '../../../animation/anim-keys.js';
	import { animTarget } from '../../../animation/anim-target.svelte.js';
	import { getGamePageContext } from '../../../GamePage.context.js';
	import { interactionState } from '../../../store/selectors.js';
	import Building from './Building.svelte';
	import LostPlanet from './LostPlanet.svelte';
	import Satellite from './Satellite.svelte';
	import Selector from './Selector.svelte';

	interface Props {
		hex: HexDto;
		/** The smallest row and column of the hex's tile. */
		tileRow: number;
		tileColumn: number;
		width?: number;
	}

	let { hex, tileRow, tileColumn, width = 100 }: Props = $props();

	const { store, elementSelected, elementHovered } = getGamePageContext();
	const { clickable, selected, notes, colors, dimmed } = $derived(interactionState(store, InteractiveElementType.Hex, hex.id));
	const hexClicked = () => {
		if (clickable) elementSelected(hex.id, InteractiveElementType.Hex);
	};

	// The polygon only takes pointer events while clickable, so a click (or any change) that ends it under the mouse may
	// never be followed by a leave: the effect reports the end of the hover then.
	let hovered = false;
	const hexEntered = (event: PointerEvent) => {
		if (!clickable || event.pointerType !== 'mouse') return;

		hovered = true;
		elementHovered(hex.id, InteractiveElementType.Hex);
	};
	const hexLeft = (event: PointerEvent) => {
		if (!hovered || event.pointerType !== 'mouse') return;

		hovered = false;
		elementHovered(null, InteractiveElementType.Hex);
	};
	$effect(() => {
		if (!clickable && hovered) {
			hovered = false;
			elementHovered(null, InteractiveElementType.Hex);
		}
	});

	const hexSizing = $derived<HexSizingProps>({ width, height: hexHeight(width), side: hexSide(width) });
	const hasGaiaMarker = $derived(hex.planetType === PlanetType.Transdim && hex.wasGaiaformed);
	const hasBuilding = $derived(hex.building !== null && hex.building !== undefined);
	const hasLantidsMine = $derived(hex.lantidsParasiteBuilding !== null && hex.lantidsParasiteBuilding !== undefined);
</script>

<div
	class="hex"
	{@attach animTarget(animKey.hex(hex.id))}
	style:width={`${width}px`}
	style:height={`${hexSizing.height}px`}
	style:top={`${getY(hex.row - tileRow, hexSizing.height)}px`}
	style:left={`${getX(hex.column - tileColumn, width, hexSizing.side)}px`}
>
	{#if hasGaiaMarker}
		<img class="gaia-marker" src={assetUrl('/GaiaMarker.webp')} alt="" />
	{/if}
	{#if hex.ivitsSpaceStation}
		<img class="gaia-marker space-station" src={assetUrl('/Markers/SpaceStation.webp')} alt="" />
	{/if}
	<!-- LF p.13: the ring lies on the planet, under the structure (the Lost Planet's too), so it comes before both -->
	{#if hex.building?.powerRing}
		<img
			class="power-ring"
			src={assetUrl('Markers/PowerRing.webp')}
			alt=""
			data-power-ring={hex.id}
		/>
	{/if}
	{#if hex.planetType === PlanetType.LostPlanet}
		<div class="building-wrapper">
			<LostPlanet raceId={hex.building.raceId} {width} />
		</div>
	{/if}
	{#if hasBuilding && hex.building.type !== BuildingType.LostPlanet}
		<div class="building-wrapper">
			<Building raceId={hex.building.raceId} type={hex.building.type} onMap />
			{#if hex.building.showFederationMarker}
				<img class="federation-marker" src={assetUrl('Markers/RecordToken.webp')} alt="" />
			{/if}
		</div>
	{/if}
	{#if hasLantidsMine}
		<div class="lantids-mine">
			<Building raceId={Race.Lantids} type={BuildingType.Mine} onMap />
		</div>
	{/if}
	{#if hex.satellites?.length}
		<div class="satellites">
			{#each hex.satellites as satellite, i (i)}
				<Satellite raceId={satellite.raceId} width={width / 5} />
			{/each}
		</div>
	{/if}
	{#if clickable || selected}
		<div class="selector-wrapper">
			<Selector radius={hexSizing.height} {selected} withQic={notes !== null && notes !== undefined} {colors} {dimmed} />
		</div>
	{/if}
	<svg class="clicker">
		<!-- svelte-ignore a11y_click_events_have_key_events, a11y_no_static_element_interactions -->
		<polygon
			class:clickable
			data-hex-id={hex.id}
			points={hexCorners(hexSizing)}
			onclick={hexClicked}
			onpointerenter={hexEntered}
			onpointerleave={hexLeft}
		/>
	</svg>
</div>

<style>
	.hex {
		position: absolute;
		pointer-events: none;
	}

	.hex > :not(.clicker) {
		position: absolute;
	}

	/* a piece flying to the hex (animTarget's mark): only the pieces wait for it, the hex stays drawn and clickable */
	.hex:global([data-anim-hidden]) {
		visibility: visible;
	}

	.hex:global([data-anim-hidden]) > :is(.building-wrapper, .lantids-mine, .satellites, .space-station) {
		visibility: hidden;
	}

	.gaia-marker {
		width: 75%;
		left: 12.5%;
		top: 7.5%;
	}

	/* centred on the hex, under the structure's wrapper. Checked on screen in slice 7c's look: a mine leaves the ring and its
	   two dots in view, an institute covers its middle and leaves its rim. Not hidden while a structure flies in (the rule
	   above names the pieces only): the ring is already on the planet, so it stays drawn */
	.power-ring {
		width: 80%;
		left: 50%;
		top: 50%;
		transform: translate(-50%, -50%);
	}

	.building-wrapper {
		z-index: 1;
		width: 100%;
		height: 100%;
	}

	.federation-marker {
		position: absolute;
		width: 35%;
		bottom: 10%;
		right: 15%;
	}

	.lantids-mine {
		width: 60%;
		height: 60%;
		right: 0;
		bottom: 0;
		z-index: 2;
	}

	.satellites {
		display: flex;
		flex-flow: row wrap;
		align-items: center;
		justify-content: space-around;
		gap: 5px;
		width: 100%;
		height: 100%;
		padding: 15%;
		box-sizing: border-box;
	}

	.selector-wrapper {
		display: flex;
		align-items: center;
		justify-content: center;
		width: 100%;
		height: 100%;
	}

	.clicker {
		width: 100%;
		height: 100%;
	}

	.clicker polygon {
		fill: transparent;
		stroke: rgb(239, 239, 239, 0.75);
		stroke-width: 1;
	}

	.clicker polygon.clickable {
		cursor: pointer;
		pointer-events: all;
	}
</style>
