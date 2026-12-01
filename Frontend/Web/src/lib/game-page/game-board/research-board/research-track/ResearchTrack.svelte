<script lang="ts">
	import type { ResearchTrackDto } from '#lib/dto/interfaces.js';
	import { assetUrl, interactiveElementClass } from '#lib/utils/miscellanea.js';
	import { InteractiveElementType } from '#lib/utils/types.js';
	import { animKey } from '../../../animation/anim-keys.js';
	import { animTarget } from '../../../animation/anim-target.svelte.js';
	import { getGamePageContext } from '../../../GamePage.context.js';
	import { interactionState } from '../../../store/selectors.js';
	import AdvancedTechnologyTile from '../../AdvancedTechnologyTile.svelte';
	import FederationToken from '../../FederationToken.svelte';
	import TechnologyTileStack from '../TechnologyTileStack.svelte';
	import PlayerAdvancement from './PlayerAdvancement.svelte';

	let { track, width, height }: { track: ResearchTrackDto; width: number; height: number } = $props();

	const { store, elementSelected } = getGamePageContext();
	const { clickable, selected } = $derived(interactionState(store, InteractiveElementType.ResearchStep, track.id));
	const trackClicked = () => {
		if (clickable) elementSelected(track.id, InteractiveElementType.ResearchStep);
	};
</script>

<div class="research-track" {@attach animTarget(animKey.track(track.id))} style:width={`${width}px`} style:height={`${height}px`}>
	{#if track.federation !== null && track.federation !== undefined}
		<div class="federation-token">
			<FederationToken type={track.federation} />
		</div>
	{/if}
	{#if track.lostPlanet}
		<img class="lost-planet-token" src={assetUrl('Markers/LostPlanet.webp')} alt="" />
	{/if}
	{#if track.advancedTileType !== null && track.advancedTileType !== undefined}
		<div class="advanced-tile" {@attach animTarget(animKey.advancedStack(track.advancedTileType))}>
			<AdvancedTechnologyTile type={track.advancedTileType} />
		</div>
	{/if}
	<div class="player-markers">
		{#each track.players as playerAdvancement, i (i)}
			<PlayerAdvancement width={width * 0.25} track={track.id} race={playerAdvancement.raceId} steps={playerAdvancement.steps} />
		{/each}
	</div>
	<div class="standard-tiles">
		<TechnologyTileStack stack={track.standardTiles} />
	</div>
	<!-- svelte-ignore a11y_click_events_have_key_events, a11y_no_static_element_interactions -->
	<div class={interactiveElementClass(clickable, selected)} onclick={trackClicked}></div>
</div>

<style>
	.research-track {
		position: relative;
		display: flex;
		flex-direction: column;
	}

	.federation-token {
		width: 32%;
		position: absolute;
		top: 1%;
		left: 38%;
	}

	.lost-planet-token {
		position: absolute;
		top: 1%;
		left: 30%;
		height: 9%;
		width: auto;
	}

	.advanced-tile {
		width: 78%;
		position: absolute;
		top: 10.5%;
		left: 19%;
	}

	.player-markers {
		display: flex;
		width: 100%;
		flex: 1 1 100%;
	}

	.standard-tiles {
		flex: 1 0 auto;
		align-self: center;
		width: 95%;
	}
</style>
