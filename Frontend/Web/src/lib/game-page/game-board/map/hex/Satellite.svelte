<script lang="ts">
	import type { Race } from '#lib/dto/enums.js';
	import { getRaceColors } from '#lib/utils/race-utils.js';

	let { raceId, width }: { raceId: Race; width: number } = $props();
</script>

<div class="satellite" style:width={`${width}px`} style:height={`${width}px`} style:background-color={getRaceColors(raceId)[0]}></div>

<style>
	.satellite {
		border: 2px solid darkgray;
		border-radius: 3px;
	}
</style>
