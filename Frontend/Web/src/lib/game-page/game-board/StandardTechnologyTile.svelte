<script lang="ts" module>
	import { StandardTechnologyTileType } from '#lib/dto/enums.js';

	const WIDTH_TO_HEIGHT_RATIO = 1.328;
	const standardTileImages: Record<StandardTechnologyTileType, string> = {
		[StandardTechnologyTileType.ActionGain4Power]: 'TECpow',
		[StandardTechnologyTileType.Immediate1Ore1Qic]: 'TECqic',
		[StandardTechnologyTileType.Immediate1KnowledgePerPlanetType]: 'TECtyp',
		[StandardTechnologyTileType.Immediate7Points]: 'TECvps',
		[StandardTechnologyTileType.Income1Ore1Power]: 'TECore',
		[StandardTechnologyTileType.Income1Knowledge1Coin]: 'TECknw',
		[StandardTechnologyTileType.Income4Coins]: 'TECcre',
		[StandardTechnologyTileType.PassiveBigBuildingsWorth4Power]: 'TECpia',
		[StandardTechnologyTileType.Passive3PointsPerGaiaPlanet]: 'TECgai',
		[StandardTechnologyTileType.Immediate1Ore3Knowledge]: 'TEClfOreKnw',
		[StandardTechnologyTileType.ImmediateMineWith2Steps]: 'TEClfTer',
		[StandardTechnologyTileType.PassiveRange1]: 'TEClfNav',
	};
</script>

<script lang="ts">
	import { assetUrl, interactiveElementClass, tilePicture, withAspectRatioW } from '#lib/utils/miscellanea.js';
	import { InteractiveElementType } from '#lib/utils/types.js';
	import { getGamePageContext } from '../GamePage.context.js';
	import { interactionState } from '../store/selectors.js';

	let { type }: { type: StandardTechnologyTileType } = $props();

	const { store, elementSelected } = getGamePageContext();
	const { clickable, selected } = $derived(interactionState(store, InteractiveElementType.StandardTile, type));
	const tileClicked = () => {
		if (clickable) elementSelected(type, InteractiveElementType.StandardTile);
	};
</script>

<div style={withAspectRatioW(WIDTH_TO_HEIGHT_RATIO)}>
	<img class="wh-full absolute top-0 left-0" src={assetUrl(`Boards/TechTiles/${tilePicture(standardTileImages[type], store.game.expansion)}.webp`)} alt="" />
	<!-- svelte-ignore a11y_click_events_have_key_events, a11y_no_static_element_interactions -->
	<div class={interactiveElementClass(clickable, selected)} onclick={tileClicked}></div>
</div>
