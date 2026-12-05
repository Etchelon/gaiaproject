<script lang="ts" module>
	import { FederationTokenType } from '#lib/dto/enums.js';

	// the pictures are BGA's, 96 x 119
	const WIDTH_TO_HEIGHT_RATIO = 96 / 119;
	const federationTokenImages = new Map<FederationTokenType, string>([
		[FederationTokenType.Knowledge, 'FEDknw'],
		[FederationTokenType.Credits, 'FEDcre'],
		[FederationTokenType.Ores, 'FEDore'],
		[FederationTokenType.PowerTokens, 'FEDpwt'],
		[FederationTokenType.Qic, 'FEDqic'],
		[FederationTokenType.Points, 'FEDvps'],
		[FederationTokenType.Gleens, 'FEDgle'],
		[FederationTokenType.ShipCredits, 'FEDlfCre'],
		[FederationTokenType.ShipKnowledge, 'FEDlfKnw'],
		[FederationTokenType.ShipOresQic, 'FEDlfOre'],
		[FederationTokenType.ShipPowerTokens, 'FEDlfPwt'],
		[FederationTokenType.ShipPoints, 'FEDlfVps'],
		[FederationTokenType.ShipTechnologyTile, 'FEDlfTec'],
		[FederationTokenType.ShipMineAnyRange, 'FEDlfNav'],
		[FederationTokenType.ShipMineWith3Steps, 'FEDlfTer']
	]);
</script>

<script lang="ts">
	import { assetUrl, interactiveElementClass, withAspectRatioW } from '#lib/utils/miscellanea.js';
	import { InteractiveElementType } from '#lib/utils/types.js';
	import { getGamePageContext } from '../GamePage.context.js';
	import { interactionState } from '../store/selectors.js';

	/** playerId: the token is in that player's area (only there can it be clicked) */
	let { type, playerId, used = false }: { type: FederationTokenType; playerId?: string; used?: boolean } = $props();

	const { store, elementSelected } = getGamePageContext();
	const { clickable, selected } = $derived(interactionState(store, InteractiveElementType.OwnFederationToken, type));
	const tokenClicked = () => {
		if (clickable) elementSelected(type, InteractiveElementType.OwnFederationToken);
	};
</script>

<div class:used style={withAspectRatioW(WIDTH_TO_HEIGHT_RATIO)}>
	<img class="wh-full absolute top-0 left-0 object-cover" src={assetUrl(`Boards/Federations/${federationTokenImages.get(type)}.webp`)} alt="" />
	{#if playerId !== undefined}
		<!-- svelte-ignore a11y_click_events_have_key_events, a11y_no_static_element_interactions -->
		<div class={interactiveElementClass(clickable, selected)} onclick={tokenClicked}></div>
	{/if}
</div>

<style>
	.used {
		opacity: 0.3;
	}
</style>
