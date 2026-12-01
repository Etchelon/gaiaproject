<script lang="ts">
	import { getGamePageContext } from '../GamePage.context.js';
	import { provideAnimationMarks } from './anim-target.svelte.js';
	import Sprite from './Sprite.svelte';

	/** Above the board, below the dialogs (z-40); it takes no pointer events: the board stays usable during a move */
	const { store } = getGamePageContext();
	const player = store.animation;

	$effect(() => {
		const takeBack = provideAnimationMarks(player);
		return () => {
			takeBack();
			player.clear();
		};
	});
</script>

<div class="animation-layer" aria-hidden="true">
	{#each player.sprites as run (run.id)}
		<Sprite {run} />
	{/each}
</div>

<style>
	.animation-layer {
		position: fixed;
		inset: 0;
		pointer-events: none;
		z-index: 30;
		overflow: hidden;
	}

	/* the marks animTarget sets on the board's elements */
	:global([data-anim-hidden]) {
		visibility: hidden;
	}

	:global([data-outline]) {
		filter: drop-shadow(0 0 1px rgb(255 255 255 / 0.8));
	}

	:global([data-glow]) {
		animation: anim-glow 3000ms ease-out;
	}

	@keyframes -global-anim-glow {
		from {
			filter: drop-shadow(0 0 6px rgb(255 215 0)) drop-shadow(0 0 3px rgb(255 215 0));
		}
		to {
			filter: drop-shadow(0 0 0 rgb(255 215 0 / 0)) drop-shadow(0 0 0 rgb(255 215 0 / 0));
		}
	}
</style>
