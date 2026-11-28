<script lang="ts" module>
	import { RoundScoringTileType } from '#lib/dto/enums.js';

	const WIDTH_TO_HEIGHT_RATIO = 0.876;
	const roundScoringTileNames = new Map<RoundScoringTileType, string>([
		[RoundScoringTileType.PointsPerTerraformingStep2, 'RNDter'],
		[RoundScoringTileType.PointsPerResearchStep2, 'RNDstp'],
		[RoundScoringTileType.PointsPerMine2, 'RNDmin'],
		[RoundScoringTileType.PointsPerTradingStation3, 'RNDtrs3'],
		[RoundScoringTileType.PointsPerTradingStation4, 'RNDtrs4'],
		[RoundScoringTileType.PointsPerGaiaPlanet3, 'RNDgai3'],
		[RoundScoringTileType.PointsPerGaiaPlanet4, 'RNDgai4'],
		[RoundScoringTileType.PointsPerBigBuilding5, 'RNDpia'],
		[RoundScoringTileType.PointsPerBigBuilding5Bis, 'RNDpia'],
		[RoundScoringTileType.PointsPerFederation5, 'RNDfed']
	]);
</script>

<script lang="ts">
	import type { RoundScoringTileDto } from '#lib/dto/interfaces.js';
	import { assetUrl } from '#lib/utils/miscellanea.js';

	let { tile, width }: { tile: RoundScoringTileDto; width: number } = $props();
</script>

<div style:width={`${width}px`} style:height={`${width / WIDTH_TO_HEIGHT_RATIO}px`} style:opacity={tile.inactive ? 0.3 : 1}>
	<img class="wh-full" src={assetUrl(`Boards/ScoringTiles/${roundScoringTileNames.get(tile.tileId)}.webp`)} alt="" />
</div>
