<script lang="ts" module>
	const percentY = new Map<number, number>([
		[0, 87],
		[1, 75],
		[2, 63],
		[3, 44],
		[4, 32],
		[5, 5]
	]);
</script>

<script lang="ts">
	import type { Race, ResearchTrackType } from '#lib/dto/enums.js';
	import { animKey } from '../../../animation/anim-keys.js';
	import { animTarget } from '../../../animation/anim-target.svelte.js';
	import PlayerMarker from '../../PlayerMarker.svelte';

	let { track, race, width, steps }: { track: ResearchTrackType; race: Race; width: number; steps: number } = $props();
</script>

<div class="player-advancement">
	<div
		class="marker-wrapper"
		{@attach animTarget(animKey.research(track, race))}
		style:width={`${width * 0.6}px`}
		style:top={`${percentY.get(steps) ?? 0}%`}
		style:left={`calc(50% - ${(width * 0.6) / 2}px)`}
	>
		<PlayerMarker {race} />
	</div>
</div>

<style>
	.player-advancement {
		position: relative;
		width: 100%;
		height: 100%;
	}

	.marker-wrapper {
		position: absolute;
	}
</style>
