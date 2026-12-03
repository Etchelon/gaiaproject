<script lang="ts">
	import { ActionSpaceKind } from '#lib/dto/enums.js';
	import type { PlayerInGameDto, ShipDto } from '#lib/dto/interfaces.js';
	import { assetUrl, interactiveElementClass, shipActionId } from '#lib/utils/miscellanea.js';
	import { localizeEnum, localizeShipAction } from '#lib/utils/localization.js';
	import { InteractiveElementType } from '#lib/utils/types.js';
	import { animKey } from '../../animation/anim-keys.js';
	import { animTarget } from '../../animation/anim-target.svelte.js';
	import { getGamePageContext } from '../../GamePage.context.js';
	import { interactionState } from '../../store/selectors.js';
	import { getBuildingColor } from '../map/hex/Building.svelte';
	import { SHIP_LAYOUTS, SHUTTLE_HEIGHT } from './ship-layouts.js';

	/** A ship's picture, as wide as its parent, with the players' shuttles on their spaces and its three action spaces */
	let { ship, players }: { ship: ShipDto; players: PlayerInGameDto[] } = $props();

	const { store, elementSelected } = getGamePageContext();
	const layout = $derived(SHIP_LAYOUTS[ship.id]);
	const shuttleColor = (playerId: string) => {
		const raceId = players.find((p) => p.id === playerId)?.raceId ?? null;
		return raceId === null ? 'grey' : getBuildingColor(raceId);
	};
	// the element id the workflow offers and the event names: ship * 10 + space
	const actionSpaces = $derived(
		layout.actionSpaces.map(([x, y], index) => {
			const space = index + 1;
			const id = shipActionId(ship.id, space);
			const used = ship.usedActions?.includes(space) ?? false;
			return { space, id, x, y, used, ...interactionState(store, InteractiveElementType.ShipAction, id) };
		})
	);
	const actionSpaceClicked = (id: number, clickable: boolean) => {
		if (clickable) elementSelected(id, InteractiveElementType.ShipAction);
	};
</script>

<div class="ship">
	<img class="picture" src={assetUrl(`Boards/Ships/${layout.picture}`)} alt={localizeEnum(ship.id, 'Spaceship')} />
	{#each ship.shuttles as shuttle (shuttle.space)}
		<img
			class="shuttle"
			style:left={`${layout.shuttleSpacesX}%`}
			style:top={`${layout.shuttleSpacesY[shuttle.space - 1]}%`}
			style:height={`${SHUTTLE_HEIGHT}%`}
			src={assetUrl(`Markers/Shuttles/${shuttleColor(shuttle.playerId)}.webp`)}
			alt=""
		/>
	{/each}
	{#each actionSpaces as { space, id, x, y, used, clickable, selected } (space)}
		<div
			class="action-space"
			style:left={`${x}%`}
			style:top={`${y}%`}
			style:width={`${layout.actionSpaceSize}%`}
			title={localizeShipAction(ship.id, space)}
			{@attach animTarget(animKey.space(ActionSpaceKind.Ship, id))}
		>
			{#if used}
				<img class="token" src={assetUrl('Markers/ActionToken.webp')} alt="" />
			{/if}
			<!-- svelte-ignore a11y_click_events_have_key_events, a11y_no_static_element_interactions -->
			<div class={interactiveElementClass(clickable, selected)} onclick={() => actionSpaceClicked(id, clickable)}></div>
		</div>
	{/each}
</div>

<style>
	.ship {
		position: relative;
		width: 100%;
	}

	.picture {
		display: block;
		width: 100%;
	}

	/* centred on its space: the same rule as the page that set the percentages */
	.shuttle,
	.action-space {
		position: absolute;
		transform: translate(-50%, -50%);
	}

	.action-space {
		aspect-ratio: 1;
	}

	.token {
		width: 100%;
		height: 100%;
		object-fit: contain;
	}
</style>
