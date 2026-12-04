<script lang="ts" module>
	import { BuildingType } from '#lib/dto/enums.js';
	import type { EntryIcon } from '../moves/event-parts.js';

	const ICON_IMAGES: Record<EntryIcon, string> = {
		credits: 'Markers/Credits.webp',
		ores: 'Markers/Ores.webp',
		knowledge: 'Markers/Knowledge.webp',
		qic: 'Markers/Qic.webp',
		power: 'Markers/Power.webp',
		vp: 'Markers/VP.webp',
		brainstone: 'Markers/Brainstone.webp',
		navigation: 'Markers/Navigation.webp',
		terraforming: 'Markers/Terraformation.webp',
		gaiaformer: 'Markers/Gaiaformation.webp',
		action: 'Markers/ActionToken.webp',
		'lost-planet': 'Markers/LostPlanet.webp',
		'space-station': 'Markers/SpaceStation.webp',
		gaia: 'GaiaMarker.webp'
	};

	// the buildings Building.svelte can draw
	const DRAWABLE_BUILDINGS = new Set<BuildingType>([
		BuildingType.Mine,
		BuildingType.TradingStation,
		BuildingType.PlanetaryInstitute,
		BuildingType.ResearchLab,
		BuildingType.AcademyLeft,
		BuildingType.AcademyRight,
		BuildingType.Gaiaformer
	]);
</script>

<script lang="ts">
	import { localizeEnum } from '#lib/utils/localization.js';
	import { getRaceColors } from '#lib/utils/race-utils.js';
	import AdvancedTechnologyTile from '../game-board/AdvancedTechnologyTile.svelte';
	import Artifact from '../game-board/Artifact.svelte';
	import FederationToken from '../game-board/FederationToken.svelte';
	import RoundBooster from '../game-board/RoundBooster.svelte';
	import StandardTechnologyTile from '../game-board/StandardTechnologyTile.svelte';
	import Building from '../game-board/map/hex/Building.svelte';
	import ResourceToken from '../game-board/ResourceToken.svelte';
	import type { EntryPart } from '../moves/event-parts.js';

	/** A log line: the text, the resources, the pieces and the tiles of a move, at text height */
	let { parts }: { parts: EntryPart[] } = $props();
</script>

<span class="inline-flex flex-wrap items-center gap-x-1.5 gap-y-0.5">
	{#each parts as part, i (i)}
		{#if 'text' in part}
			<span>{part.text}</span>
		{:else if 'icon' in part}
			{#if part.amount !== undefined}<span>{part.amount}</span>{/if}
			<span class="inline-block size-5 shrink-0 [&_img]:size-full"><ResourceToken imageUrl={ICON_IMAGES[part.icon]} /></span>
		{:else if 'building' in part}
			{#if part.race !== null && DRAWABLE_BUILDINGS.has(part.building)}
				<span class="inline-block size-5 shrink-0"><Building raceId={part.race} type={part.building} onMap noAnimation /></span>
			{:else}
				<span>{localizeEnum(part.building, 'BuildingType')}</span>
			{/if}
		{:else if 'standardTile' in part}
			<span class="pointer-events-none inline-block w-7 shrink-0"><StandardTechnologyTile type={part.standardTile} /></span>
		{:else if 'advancedTile' in part}
			<span class="pointer-events-none inline-block w-7 shrink-0"><AdvancedTechnologyTile type={part.advancedTile} /></span>
		{:else if 'token' in part}
			<span class="pointer-events-none inline-block w-5 shrink-0"><FederationToken type={part.token} /></span>
		{:else if 'booster' in part}
			<span class="pointer-events-none inline-block w-3 shrink-0"><RoundBooster booster={{ id: part.booster, used: false, inactive: false }} nonInteractive marked={false} /></span>
		{:else if 'artifact' in part}
			<span class="pointer-events-none inline-block w-7 shrink-0"><Artifact type={part.artifact} /></span>
		{:else}
			{@const [color, contrast] = getRaceColors(part.race)}
			<span class="rounded px-1.5" style:background-color={color} style:color={contrast}>{part.player}</span>
		{/if}
	{/each}
</span>
