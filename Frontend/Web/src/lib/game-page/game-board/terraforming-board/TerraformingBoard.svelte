<script lang="ts">
	import { PlanetType } from '#lib/dto/enums.js';
	import { assetUrl } from '#lib/utils/miscellanea.js';

	/** The terraforming board of the Moweyds and the Tinkeroids (LF p.8): the row of colours laid on its spaces 1 to 7 */
	let { row }: { row: PlanetType[] } = $props();

	/**
	 * The squares of spaces 1 to 7, in percentages of the picture (240 x 373): four in the upper row, three in the lower one.
	 * The left and top of each square, all of them 14.6% wide and 9.9% high
	 */
	const squares = [
		{ left: 4.2, top: 61.7 },
		{ left: 30.0, top: 61.7 },
		{ left: 55.8, top: 61.7 },
		{ left: 81.3, top: 61.7 },
		{ left: 17.1, top: 85.3 },
		{ left: 42.9, top: 85.3 },
		{ left: 68.8, top: 85.3 }
	];
</script>

<div class="terraforming-board" title="The terraforming board (LF p.8)" data-terraforming-board>
	<img class="block w-full" src={assetUrl('Boards/Overlays/TerraformingBoard.webp')} alt="The terraforming board (LF p.8)" />
	<!-- A row longer than the seven squares is cut, so that a malformed view cannot throw while drawing -->
	{#each row.slice(0, squares.length) as type, n (n)}
		<img
			class="planet"
			style:left={`${squares[n].left}%`}
			style:top={`${squares[n].top}%`}
			src={assetUrl(`Markers/Planets/${PlanetType[type]}.webp`)}
			alt={`Space ${n + 1}: ${PlanetType[type]}`}
			data-terraforming-space={n + 1}
			data-planet-type={type}
		/>
	{/each}
</div>

<style>
	.terraforming-board {
		position: relative;
		width: 100%;
		aspect-ratio: 240 / 373;
	}

	/* the marker inside its square, which is 14.6% of the picture wide and 9.9% high */
	.planet {
		position: absolute;
		width: 14.6%;
		height: 9.9%;
		object-fit: contain;
	}
</style>
