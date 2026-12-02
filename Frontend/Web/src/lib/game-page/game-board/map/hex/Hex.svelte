<script lang="ts" module>
	import { hexHeight, hexSide } from '../shape-utils.js';

	interface HexSizingProps {
		index: number;
		width: number;
		height: number;
		side: number;
	}

	const getRowAndColumn = (index: number) => {
		const normalizedTo5 = (index - 3) % 5;
		const row =
			3 <= index && index <= 15
				? 2 + (normalizedTo5 / 2 <= 1 ? 0 : 1) + 2 * Math.trunc((index - 3) / 5)
				: index === 0
					? 0
					: index === 18
						? 8
						: index === 1 || index === 2
							? 1
							: index === 16 || index === 17
								? 7
								: 0;
		const column =
			3 <= index && index <= 15
				? normalizedTo5 < 3
					? 2 * (normalizedTo5 % 3)
					: 3 - 2 * (normalizedTo5 % 2)
				: index === 0 || index === 18
					? 2
					: index === 1 || index === 16
						? 1
						: index === 2 || index === 17
							? 3
							: 0;
		return { row, column };
	};

	const getX = (index: number, width: number, side: number) => {
		const { row, column } = getRowAndColumn(index);
		return row % 2 === 0 ? (column / 2) * (width + side) : (width + side) / 2 + ((column - 1) / 2) * (side + width);
	};

	const getY = (index: number, height: number) => (height / 2) * getRowAndColumn(index).row;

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

	let { hex, width = 100 }: { hex: HexDto; width?: number } = $props();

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

	const hexSizing = $derived<HexSizingProps>({ width, height: hexHeight(width), index: hex.index, side: hexSide(width) });
	const hasGaiaMarker = $derived(hex.planetType === PlanetType.Transdim && hex.wasGaiaformed);
	const hasBuilding = $derived(hex.building !== null && hex.building !== undefined);
	const hasLantidsMine = $derived(hex.lantidsParasiteBuilding !== null && hex.lantidsParasiteBuilding !== undefined);
</script>

<div
	class="hex"
	{@attach animTarget(animKey.hex(hex.id))}
	style:width={`${width}px`}
	style:height={`${hexSizing.height}px`}
	style:top={`${getY(hex.index, hexSizing.height)}px`}
	style:left={`${getX(hex.index, width, hexSizing.side)}px`}
>
	{#if hasGaiaMarker}
		<img class="gaia-marker" src={assetUrl('/GaiaMarker.webp')} alt="" />
	{/if}
	{#if hex.ivitsSpaceStation}
		<img class="gaia-marker space-station" src={assetUrl('/Markers/SpaceStation.webp')} alt="" />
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
