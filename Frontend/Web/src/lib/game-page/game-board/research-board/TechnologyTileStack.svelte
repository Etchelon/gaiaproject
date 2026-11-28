<script lang="ts">
	import type { StandardTechnologyTileStackDto } from '#lib/dto/interfaces.js';
	import StandardTechnologyTile from '../StandardTechnologyTile.svelte';

	let { stack }: { stack: StandardTechnologyTileStackDto } = $props();
</script>

<div class="technology-tile-stack" class:invisible={stack.remaining === 0}>
	<StandardTechnologyTile type={stack.type} />
</div>

<style>
	.technology-tile-stack {
		position: relative;
		width: auto;
		height: auto;
	}

	.technology-tile-stack.invisible {
		visibility: hidden;
	}
</style>
