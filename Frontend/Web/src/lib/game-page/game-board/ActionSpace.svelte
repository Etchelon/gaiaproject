<script lang="ts">
	import { ActionSpaceKind } from '#lib/dto/enums.js';
	import type { ActionSpaceDto, SpecialActionSpaceDto } from '#lib/dto/interfaces.js';
	import { interactiveElementClass } from '#lib/utils/miscellanea.js';
	import { InteractiveElementType } from '#lib/utils/types.js';
	import { animKey } from '../animation/anim-keys.js';
	import { animTarget } from '../animation/anim-target.svelte.js';
	import { getGamePageContext } from '../GamePage.context.js';
	import { interactionState } from '../store/selectors.js';
	import ActionToken from './ActionToken.svelte';

	let { space }: { space: ActionSpaceDto | SpecialActionSpaceDto } = $props();

	const { store, elementSelected } = getGamePageContext();
	const elementType = $derived(
		space.kind === 'power'
			? InteractiveElementType.PowerAction
			: space.kind === 'qic'
				? InteractiveElementType.QicAction
				: space.kind === 'planetary-institute'
					? InteractiveElementType.PlanetaryInstitute
					: space.kind === 'right-academy'
						? InteractiveElementType.RightAcademy
						: InteractiveElementType.RaceAction
	);
	const { clickable, selected } = $derived(interactionState(store, elementType, space.type));
	const actionSpaceClicked = () => {
		if (clickable) elementSelected(space.type, elementType);
	};
	// power and qic actions are told apart by their type, a player's own actions by the player (found by race)
	const animationKey = $derived.by(() => {
		if (space.kind === 'power') return animKey.space(ActionSpaceKind.Power, space.type);
		if (space.kind === 'qic') return animKey.space(ActionSpaceKind.Qic, space.type);
		const kind =
			space.kind === 'planetary-institute'
				? ActionSpaceKind.PlanetaryInstitute
				: space.kind === 'right-academy'
					? ActionSpaceKind.RightAcademy
					: ActionSpaceKind.RaceAction;
		return animKey.space(kind, store.game.players.find((p) => p.raceId === space.type)?.id ?? '');
	});
</script>

<div class="action-space" {@attach animTarget(animationKey)}>
	{#if !space.isAvailable}
		<div class="token">
			<ActionToken />
		</div>
	{/if}
	<!-- svelte-ignore a11y_click_events_have_key_events, a11y_no_static_element_interactions -->
	<div class={interactiveElementClass(clickable, selected)} onclick={actionSpaceClicked}></div>
</div>

<style>
	.action-space {
		display: flex;
		align-items: center;
		justify-content: center;
		height: 100%;
		position: relative;
	}

	.token {
		width: 83%;
		position: absolute;
		bottom: 7%;
		left: 8%;
	}
</style>
