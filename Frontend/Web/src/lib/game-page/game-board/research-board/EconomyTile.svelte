<script lang="ts" module>
	import { EconomyTileSide } from '#lib/dto/enums.js';

	// the two sides as the pictures show them (LF p.6 has no text for them): the upper half is level 4, the lower level 3
	const sides = new Map<EconomyTileSide, { picture: string; title: string }>([
		[
			EconomyTileSide.Power,
			{
				picture: 'Boards/Overlays/EconomyPower.webp',
				title: 'Economy tile: level 3 earns 1 ore, 2 credits and 3 power; level 4 earns 2 ore, 2 credits and 2 power'
			}
		],
		[
			EconomyTileSide.VictoryPoints,
			{
				picture: 'Boards/Overlays/EconomyVP.webp',
				title: 'Economy tile: level 3 earns 1 ore, 3 credits and 1 VP; level 4 earns 2 ore, 4 credits and 1 VP'
			}
		]
	]);
</script>

<script lang="ts">
	import { assetUrl } from '#lib/utils/miscellanea.js';

	/** The Lost Fleet's adjusted Economy tile (LF p.6), filling its box: a picture only, the research area under it stays clickable */
	let { side }: { side: EconomyTileSide } = $props();

	const { picture, title } = $derived(sides.get(side)!);
</script>

<div class="economy-tile" data-economy-tile={side} {title}>
	<img class="picture" src={assetUrl(picture)} alt="" />
</div>

<style>
	.economy-tile {
		width: 100%;
		height: 100%;
		pointer-events: none;
	}

	.picture {
		display: block;
		width: 100%;
		height: 100%;
	}
</style>
