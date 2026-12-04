<script lang="ts" module>
	import { RoundBoosterType } from '#lib/dto/enums.js';

	const WIDTH_TO_HEIGHT_RATIO = 0.3423;
	const roundBoosterNames: Record<RoundBoosterType, string> = {
		[RoundBoosterType.GainOreGainKnowledge]: 'BOOknw',
		[RoundBoosterType.GainPowerTokensGainOre]: 'BOOpwt',
		[RoundBoosterType.GainCreditsGainQic]: 'BOOqic',
		[RoundBoosterType.TerraformActionGainCredits]: 'BOOter',
		[RoundBoosterType.BoostRangeGainPower]: 'BOOnav',
		[RoundBoosterType.PassPointsPerMineGainOre]: 'BOOmin',
		[RoundBoosterType.PassPointsPerTradingStationsGainOre]: 'BOOtrs',
		[RoundBoosterType.PassPointsPerResearchLabsGainKnowledge]: 'BOOlab',
		[RoundBoosterType.PassPointsPerBigBuildingsGainPower]: 'BOOpia',
		[RoundBoosterType.PassPointsPerGaiaPlanetsGainCredits]: 'BOOgai',
		[RoundBoosterType.PassPointsPerGaiaformerGainOre]: 'BOOgfm',
		[RoundBoosterType.PassPointsPerPlanetTypeGainOre]: 'BOOtyp',
		[RoundBoosterType.PassPointsPerDeepSpaceSectorGainCredits]: 'BOOdsp',
		[RoundBoosterType.GaiaProjectActionGainPower]: 'BOOgpr',
	};
</script>

<script lang="ts">
	import type { RoundBoosterDto, RoundBoosterTileDto } from '#lib/dto/interfaces.js';
	import { assetUrl, interactiveElementClass, withAspectRatioW } from '#lib/utils/miscellanea.js';
	import { InteractiveElementType } from '#lib/utils/types.js';
	import { animKey } from '../animation/anim-keys.js';
	import { animTarget } from '../animation/anim-target.svelte.js';
	import { getGamePageContext } from '../GamePage.context.js';
	import { interactionState } from '../store/selectors.js';
	import ActionToken from './ActionToken.svelte';
	import PlayerMarker from './PlayerMarker.svelte';

	interface Props {
		booster: RoundBoosterTileDto | RoundBoosterDto;
		/** a player's booster (in their area, or taken on the board) */
		withPlayerInfo?: boolean;
		/** the minimap's copy: never clickable */
		nonInteractive?: boolean;
		/** the owner of a booster drawn in their area (a booster of the board names its player itself) */
		playerId?: string;
		/** false for a picture of the booster (a log icon, a flying sprite): the move animations never take it for the board's */
		marked?: boolean;
	}

	let { booster, withPlayerInfo = false, nonInteractive = false, playerId, marked = true }: Props = $props();

	const takenBy = $derived('isTaken' in booster && booster.isTaken ? booster.player : null);
	const ownerId = $derived(takenBy?.id ?? playerId);
	const animationKey = $derived(ownerId !== undefined ? animKey.playerBooster(ownerId, booster.id) : animKey.booster(booster.id));
	const actualType = $derived(withPlayerInfo ? InteractiveElementType.OwnRoundBooster : InteractiveElementType.RoundBooster);
	const { store, elementSelected } = getGamePageContext();
	const state = $derived(interactionState(store, actualType, booster.id));
	const clickable = $derived(!nonInteractive && state.clickable);
	const boosterClicked = () => {
		if (clickable) elementSelected(booster.id, actualType);
	};
</script>

<div style={withAspectRatioW(WIDTH_TO_HEIGHT_RATIO)} {@attach marked && animTarget(animationKey)}>
	<img class="wh-full absolute top-0 left-0" src={assetUrl(`Boards/RoundBoosters/${roundBoosterNames[booster.id]}.webp`)} alt="" />
	{#if booster.used}
		<div class="action-token">
			<ActionToken />
		</div>
	{/if}
	{#if takenBy}
		<div class="player-marker">
			<PlayerMarker race={takenBy.raceId ?? 0} />
		</div>
	{/if}
	<!-- svelte-ignore a11y_click_events_have_key_events, a11y_no_static_element_interactions -->
	<div class={interactiveElementClass(clickable, state.selected)} onclick={boosterClicked}></div>
</div>

<style>
	.action-token {
		position: absolute;
		width: 70%;
		top: 17%;
		left: 15%;
	}

	.player-marker {
		position: absolute;
		width: 40%;
		bottom: 3%;
		right: 10%;
	}
</style>
