<script lang="ts" module>
	import { AdvancedTechnologyTileType } from '#lib/dto/enums.js';

	const WIDTH_TO_HEIGHT_RATIO = 1.328;
	const advancedTileImages: Record<AdvancedTechnologyTileType, string> = {
		[AdvancedTechnologyTileType.ActionGain1Qic5Credits]: 'ADVqic',
		[AdvancedTechnologyTileType.ActionGain3Ores]: 'ADVore',
		[AdvancedTechnologyTileType.ActionGain3Knowledge]: 'ADVknw',
		[AdvancedTechnologyTileType.Immediate2PointsPerMine]: 'ADVminV',
		[AdvancedTechnologyTileType.Immediate4PointsPerTradingStation]: 'ADVtrsV',
		[AdvancedTechnologyTileType.Immediate5PointsPerFederation]: 'ADVfedV',
		[AdvancedTechnologyTileType.Immediate2PointsPerSector]: 'ADVsecV',
		[AdvancedTechnologyTileType.Immediate2PointsPerGaiaPlanet]: 'ADVgai',
		[AdvancedTechnologyTileType.Immediate1OrePerSector]: 'ADVsecO',
		[AdvancedTechnologyTileType.Pass3PointsPerFederation]: 'ADVfedP',
		[AdvancedTechnologyTileType.Pass3PointsPerResearchLab]: 'ADVlab',
		[AdvancedTechnologyTileType.Pass1PointsPerPlanetType]: 'ADVtyp',
		[AdvancedTechnologyTileType.Passive2PointsPerResearchStep]: 'ADVstp',
		[AdvancedTechnologyTileType.Passive3PointsPerMine]: 'ADVminB',
		[AdvancedTechnologyTileType.Passive3PointsPerTradingStation]: 'ADVtrsB',
		[AdvancedTechnologyTileType.Pass2PointsPerAsteroid]: 'ADVastP',
		[AdvancedTechnologyTileType.Immediate6PointsPerBigBuilding]: 'ADVpiaV',
		[AdvancedTechnologyTileType.Immediate4PointsPerDeepSpaceSector]: 'ADVdspV',
		[AdvancedTechnologyTileType.Pass2PointsPerDeepSpaceSector]: 'ADVdspP',
		[AdvancedTechnologyTileType.Passive4PointsPerQicAction]: 'ADVact',
		[AdvancedTechnologyTileType.Passive2PointsPerTerraformingStep]: 'ADVter',
	};
</script>

<script lang="ts">
	import { assetUrl, interactiveElementClass, tilePicture, withAspectRatioW } from '#lib/utils/miscellanea.js';
	import { InteractiveElementType } from '#lib/utils/types.js';
	import { getGamePageContext } from '../GamePage.context.js';
	import { interactionState } from '../store/selectors.js';

	let { type }: { type: AdvancedTechnologyTileType } = $props();

	const { store, elementSelected } = getGamePageContext();
	const { clickable, selected } = $derived(interactionState(store, InteractiveElementType.AdvancedTile, type));
	const tileClicked = () => {
		if (clickable) elementSelected(type, InteractiveElementType.AdvancedTile);
	};
</script>

<div style={withAspectRatioW(WIDTH_TO_HEIGHT_RATIO)}>
	<img class="wh-full absolute top-0 left-0" src={assetUrl(`Boards/TechTiles/${tilePicture(advancedTileImages[type], store.game.expansion)}.webp`)} alt="" />
	<!-- svelte-ignore a11y_click_events_have_key_events, a11y_no_static_element_interactions -->
	<div class={interactiveElementClass(clickable, selected)} onclick={tileClicked}></div>
</div>
