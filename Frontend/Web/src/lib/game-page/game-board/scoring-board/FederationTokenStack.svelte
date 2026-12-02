<script lang="ts" module>
	const HEIGHT_TO_WIDTH_RATIO = 1.05;
</script>

<script lang="ts">
	import type { FederationTokenStackDto } from '#lib/dto/interfaces.js';
	import { interactiveElementClass, withAspectRatioW } from '#lib/utils/miscellanea.js';
	import { InteractiveElementType } from '#lib/utils/types.js';
	import { animKey } from '../../animation/anim-keys.js';
	import { animTarget } from '../../animation/anim-target.svelte.js';
	import { getGamePageContext } from '../../GamePage.context.js';
	import { interactionState } from '../../store/selectors.js';
	import FederationToken from '../FederationToken.svelte';

	let { stack }: { stack: FederationTokenStackDto } = $props();

	const { store, elementSelected } = getGamePageContext();
	const { clickable, selected } = $derived(interactionState(store, InteractiveElementType.FederationToken, stack.type));
	const stackClicked = () => {
		if (clickable) elementSelected(stack.type, InteractiveElementType.FederationToken);
	};
</script>

<div style={withAspectRatioW(1 / HEIGHT_TO_WIDTH_RATIO)} {@attach animTarget(animKey.fedstack(stack.type))}>
	<div class="wh-full absolute top-0 left-0">
		{#each { length: stack.remaining }, n (n)}
			<div class="token" style:top={`${n * 12}%`} style:left={`${n * 15}%`}>
				<FederationToken type={stack.type} />
			</div>
		{/each}
	</div>
	<!-- svelte-ignore a11y_click_events_have_key_events, a11y_no_static_element_interactions -->
	<div class={interactiveElementClass(clickable, selected)} onclick={stackClicked}></div>
</div>

<style>
	.token {
		position: absolute;
		width: 70%;
	}
</style>
