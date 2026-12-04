<script lang="ts">
	import { ActionSpaceKind, type ArtifactType, type FederationTokenType } from '#lib/dto/enums.js';
	import type { PlayerInGameDto, ShipDto } from '#lib/dto/interfaces.js';
	import { assetUrl, interactiveElementClass, shipActionId } from '#lib/utils/miscellanea.js';
	import { localizeEnum, localizeShipAction } from '#lib/utils/localization.js';
	import { InteractiveElementType } from '#lib/utils/types.js';
	import { animKey } from '../../animation/anim-keys.js';
	import { animTarget } from '../../animation/anim-target.svelte.js';
	import { getGamePageContext } from '../../GamePage.context.js';
	import { interactionState } from '../../store/selectors.js';
	import Artifact from '../Artifact.svelte';
	import FederationToken from '../FederationToken.svelte';
	import { getBuildingColor } from '../map/hex/Building.svelte';
	import StandardTechnologyTile from '../StandardTechnologyTile.svelte';
	import { SHIP_LAYOUTS, SHUTTLE_HEIGHT } from './ship-layouts.js';

	/**
	 * A ship's picture, as wide as its parent, with the players' shuttles on their spaces, its three action spaces, its stack
	 * of tech tiles, its federation token and the Twilight's artifacts. The tile is clicked through StandardTechnologyTile, the
	 * token and the artifacts through a click layer like a stack of the supply: the server says which are clickable.
	 */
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
	// an emptied stack is not drawn, as on the research board
	const techTiles = $derived(layout.techTile && ship.techTiles && ship.techTiles.remaining > 0 ? ship.techTiles : null);
	const token = $derived(ship.federationToken ?? null);
	const tokenState = $derived(
		token === null ? { clickable: false, selected: false } : interactionState(store, InteractiveElementType.FederationToken, token)
	);
	const tokenClicked = (type: FederationTokenType) => {
		if (tokenState.clickable) elementSelected(type, InteractiveElementType.FederationToken);
	};
	// each artifact on the place of its index; a taken one leaves its place empty (null)
	const artifacts = $derived(
		(ship.artifacts ?? []).flatMap((type, index) => {
			const place = layout.artifacts?.places[index];
			if (type === null || place === undefined) return [];
			const [x, y] = place;
			return [{ type, x, y, ...interactionState(store, InteractiveElementType.Artifact, type) }];
		})
	);
	const artifactClicked = (type: ArtifactType, clickable: boolean) => {
		if (clickable) elementSelected(type, InteractiveElementType.Artifact);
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
	{#if techTiles && layout.techTile}
		<div
			class="piece"
			style:left={`${layout.techTile.x}%`}
			style:top={`${layout.techTile.y}%`}
			style:width={`${layout.techTile.width}%`}
			data-ship-tech-tile={techTiles.type}
			title={`${localizeEnum(techTiles.type, 'StandardTechnologyTileType')}: ${techTiles.remaining} of ${techTiles.total} left`}
			{@attach animTarget(animKey.standardStack(techTiles.type))}
		>
			<StandardTechnologyTile type={techTiles.type} />
			<span class="count gaia-font">×{techTiles.remaining}</span>
		</div>
	{/if}
	{#if token !== null}
		<div
			class="piece"
			style:left={`${layout.federationToken.x}%`}
			style:top={`${layout.federationToken.y}%`}
			style:width={`${layout.federationToken.width}%`}
			data-ship-federation-token={token}
			title={localizeEnum(token, 'FederationTokenType')}
			{@attach animTarget(animKey.fedstack(token))}
		>
			<FederationToken type={token} />
			<!-- svelte-ignore a11y_click_events_have_key_events, a11y_no_static_element_interactions -->
			<div class={interactiveElementClass(tokenState.clickable, tokenState.selected)} onclick={() => tokenClicked(token)}></div>
		</div>
	{/if}
	{#each artifacts as { type, x, y, clickable, selected } (type)}
		<div
			class="piece"
			style:left={`${x}%`}
			style:top={`${y}%`}
			style:width={`${layout.artifacts?.width}%`}
			data-artifact={type}
			{@attach animTarget(animKey.artifact(type))}
		>
			<Artifact {type} />
			<!-- svelte-ignore a11y_click_events_have_key_events, a11y_no_static_element_interactions -->
			<div class={interactiveElementClass(clickable, selected)} onclick={() => artifactClicked(type, clickable)}></div>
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
	.action-space,
	.piece {
		position: absolute;
		transform: translate(-50%, -50%);
	}

	.action-space {
		aspect-ratio: 1;
	}

	/* the tiles left, small, at the stack's bottom right corner */
	.count {
		position: absolute;
		right: -0.4em;
		bottom: -0.6em;
		font-size: 0.75rem;
		line-height: 1;
		color: white;
		text-shadow: 0 0 3px black, 0 0 3px black;
		pointer-events: none;
	}

	.token {
		width: 100%;
		height: 100%;
		object-fit: contain;
	}
</style>
