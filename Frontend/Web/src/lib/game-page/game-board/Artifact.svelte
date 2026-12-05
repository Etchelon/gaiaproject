<script lang="ts" module>
	import { ArtifactType } from '#lib/dto/enums.js';

	// the pictures are BGA's, 168 x 129
	const WIDTH_TO_HEIGHT_RATIO = 168 / 129;
	// a Record, not a Map: a missing artifact fails the type check
	const artifactImages: Record<ArtifactType, string> = {
		[ArtifactType.Income1Knowledge1Ore]: '1k1o',
		[ArtifactType.Immediate3Credits3Ores]: '3c3o',
		[ArtifactType.Immediate3Knowledge1Qic]: '3k1q',
		[ArtifactType.Immediate5Credits2Ores]: '5c2o',
		[ArtifactType.AsteroidMine]: 'asteroid',
		[ArtifactType.Immediate3PointsPerDeepSpaceSector]: 'deep',
		[ArtifactType.RescoreFederationToken]: 'fed',
		[ArtifactType.Immediate3PointsPerGaiaformationLevel]: 'gaia',
		[ArtifactType.Immediate3PointsPlus1PerPlanetType]: 'planet',
		[ArtifactType.ProtoplanetMine]: 'proto',
		[ArtifactType.IncomePowerTokensInAreaThree]: 'pwt',
		[ArtifactType.Immediate3PointsPerScienceLevel]: 'sci',
		[ArtifactType.Immediate3PointsPerAreaAtLevel3]: 'track'
	};
</script>

<script lang="ts">
	import { assetUrl, withAspectRatioW } from '#lib/utils/miscellanea.js';
	import { localizeEnum } from '#lib/utils/localization.js';

	/** An artifact token, as wide as its parent: where it can be clicked (the Twilight) its parent draws the click layer */
	let { type }: { type: ArtifactType } = $props();
</script>

<div style={withAspectRatioW(WIDTH_TO_HEIGHT_RATIO)} title={localizeEnum(type, 'ArtifactType')}>
	<img class="wh-full absolute top-0 left-0" src={assetUrl(`Boards/Artifacts/${artifactImages[type]}.webp`)} alt={localizeEnum(type, 'ArtifactType')} />
</div>
