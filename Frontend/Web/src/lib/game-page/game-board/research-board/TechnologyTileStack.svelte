<script lang="ts">
	import type { StandardTechnologyTileStackDto } from '#lib/dto/interfaces.js';
	import { animKey } from '../../animation/anim-keys.js';
	import { animTarget } from '../../animation/anim-target.svelte.js';
	import StandardTechnologyTile from '../StandardTechnologyTile.svelte';

	let { stack }: { stack: StandardTechnologyTileStackDto } = $props();
</script>

<div class="technology-tile-stack" {@attach animTarget(animKey.standardStack(stack.type))} class:invisible={stack.remaining === 0}>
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
