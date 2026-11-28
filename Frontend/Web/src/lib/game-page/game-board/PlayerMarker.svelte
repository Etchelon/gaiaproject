<script lang="ts">
	import type { Race } from '#lib/dto/enums.js';
	import { withAspectRatioW } from '#lib/utils/miscellanea.js';
	import { getRaceColors } from '#lib/utils/race-utils.js';

	let { race }: { race: Race } = $props();

	const style = $derived.by(() => {
		const [raceColor, borderColor] = getRaceColors(race);
		return `${withAspectRatioW(1)}; background-color: ${raceColor}; border-color: ${borderColor}`;
	});
</script>

<div class="player-marker" {style}></div>

<style>
	.player-marker {
		width: calc(100% + 2px) !important;
		border: 1px solid;
		border-radius: 50%;
	}
</style>
