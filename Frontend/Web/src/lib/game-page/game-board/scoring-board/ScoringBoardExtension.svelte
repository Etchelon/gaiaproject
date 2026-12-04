<script lang="ts" module>
	import { ExtensionSide } from '#lib/dto/enums.js';

	// the extension's condition, which replaces level 4 or 5 of an area for its tile (LF p.10)
	const titles = new Map<ExtensionSide, string>([
		[ExtensionSide.VictoryPoints, 'The advanced tile here needs at least 25 VP instead of level 4 or 5 of an area'],
		[ExtensionSide.Shuttles, 'The advanced tile here needs a shuttle on 3 different spaceships instead of level 4 or 5 of an area']
	]);
</script>

<script lang="ts">
	import type { ScoringBoardExtensionDto } from '#lib/dto/interfaces.js';
	import { assetUrl } from '#lib/utils/miscellanea.js';
	import { animKey } from '../../animation/anim-keys.js';
	import { animTarget } from '../../animation/anim-target.svelte.js';
	import AdvancedTechnologyTile from '../AdvancedTechnologyTile.svelte';

	/** The Lost Fleet's scoring board extension (LF p.5), as wide as its parent: its condition and its advanced tile, until taken */
	let { extension }: { extension: ScoringBoardExtensionDto } = $props();
</script>

<div class="scoring-extension" data-scoring-extension data-side={extension.side} title={titles.get(extension.side)}>
	<!-- the picture shows the shuttles side; the 25 VP side is its strip laid over the three shuttles -->
	<img class="picture" src={assetUrl('Boards/Overlays/ScoringBoardExtension.webp')} alt="" />
	{#if extension.side === ExtensionSide.VictoryPoints}
		<img class="strip" src={assetUrl('Boards/Overlays/AdvancedTileVP.webp')} alt="" />
	{/if}
	{#if extension.advancedTile !== undefined}
		<div class="advanced-tile" data-extension-tile={extension.advancedTile} {@attach animTarget(animKey.advancedStack(extension.advancedTile))}>
			<AdvancedTechnologyTile type={extension.advancedTile} />
		</div>
	{/if}
</div>

<style>
	.scoring-extension {
		position: relative;
		width: 100%;
		aspect-ratio: 609 / 214;
	}

	.picture {
		display: block;
		width: 100%;
		height: 100%;
	}

	/* in percentages of the picture, measured on a test page: the strip over the three shuttles, the tile on the grey panel */
	.strip {
		position: absolute;
		left: 37.4%;
		top: 15.4%;
		width: 25.3%;
		height: auto;
	}

	.advanced-tile {
		position: absolute;
		left: 38%;
		top: 38.5%;
		width: 24%;
	}
</style>
