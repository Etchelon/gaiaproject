<script lang="ts">
	import type { Race } from '#lib/dto/enums.js';
	import { assetUrl } from '#lib/utils/miscellanea.js';
	import Satellite from './Satellite.svelte';

	let { raceId, width }: { raceId: Race; width: number } = $props();
</script>

<div class="root">
	<img class="lost-planet" src={assetUrl('Markers/LostPlanet.webp')} alt="" />
	<div class="satellite-wrapper">
		<Satellite {raceId} width={width / 5} />
	</div>
</div>

<style>
	.root {
		position: relative;
		width: 100%;
		height: 100%;
	}

	.lost-planet {
		position: absolute;
		width: 75%;
		left: 12.5%;
		top: 7.5%;
	}

	.satellite-wrapper {
		position: absolute;
		right: 20%;
		bottom: 20%;
	}
</style>
