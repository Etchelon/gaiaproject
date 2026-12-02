<script lang="ts">
	import type { TechnologyTileDto } from '#lib/dto/interfaces.js';
	import { interactiveElementClass } from '#lib/utils/miscellanea.js';
	import { InteractiveElementType } from '#lib/utils/types.js';
	import { animKey } from '../../animation/anim-keys.js';
	import { animTarget } from '../../animation/anim-target.svelte.js';
	import { getGamePageContext } from '../../GamePage.context.js';
	import { interactionState } from '../../store/selectors.js';
	import ActionToken from '../ActionToken.svelte';
	import AdvancedTechnologyTile from '../AdvancedTechnologyTile.svelte';
	import StandardTechnologyTile from '../StandardTechnologyTile.svelte';

	let { tile, playerId }: { tile: TechnologyTileDto; playerId: string } = $props();

	const { store, elementSelected } = getGamePageContext();
	// a standard tile covered by an advanced one is clicked as the advanced one
	const tileId = $derived(tile.coveredByAdvancedTile ?? tile.id);
	const elementType = $derived(tile.coveredByAdvancedTile !== null ? InteractiveElementType.OwnAdvancedTile : InteractiveElementType.OwnStandardTile);
	const { clickable, selected } = $derived(interactionState(store, elementType, tileId, playerId));
	const tileClicked = (event: MouseEvent) => {
		event.stopPropagation();
		if (clickable) elementSelected(tileId, elementType);
	};
</script>

<div class="player-technology-tile relative w-full" {@attach animTarget(animKey.ownedStandard(playerId, tile.id))} class:interactive={clickable || selected}>
	<StandardTechnologyTile type={tile.id} />
	{#if tile.coveredByAdvancedTile !== null}
		<div class="advanced-tile absolute" {@attach animTarget(animKey.ownedAdvanced(playerId, tile.coveredByAdvancedTile))}>
			<AdvancedTechnologyTile type={tile.coveredByAdvancedTile} />
			<div class="action-token advanced">
				{#if tile.used}
					<ActionToken />
				{/if}
			</div>
		</div>
	{:else}
		<div class="action-token advanced">
			{#if tile.used}
				<ActionToken />
			{/if}
		</div>
	{/if}
	<!-- svelte-ignore a11y_click_events_have_key_events, a11y_no_static_element_interactions -->
	<div class={interactiveElementClass(clickable, selected)} style:pointer-events="all" onclick={tileClicked}></div>
</div>

<style>
	.player-technology-tile:not(.interactive):hover .advanced-tile {
		transform: rotateX(90deg);
		transition: transform 250ms;
	}

	.advanced-tile {
		width: 82.5%;
		top: 8%;
		left: 5%;
	}

	.action-token {
		position: absolute;
		width: 50%;
		top: 20%;
		left: 25%;
	}

	.action-token.advanced {
		width: 64%;
		top: 5%;
		left: 10%;
	}
</style>
