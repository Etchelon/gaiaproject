<script lang="ts">
	import { untrack } from 'svelte';
	import { cubicOut } from 'svelte/easing';
	import { prefersReducedMotion, Tween } from 'svelte/motion';
	import { getGamePageContext } from '../../GamePage.context.js';

	const FLASH_MS = 800;

	/**
	 * A number of a player's box: when it changes it counts to the new value and flashes green (it rose) or red (it fell).
	 * originKey: where a move left the value it counts from (store.animation.origins); the origin is taken once used.
	 */
	let { value, originKey }: { value: number; originKey?: string } = $props();

	const { store } = getGamePageContext();
	const origins = store.animation.origins;
	const tween = new Tween(untrack(() => value), { duration: 600, easing: cubicOut });
	let flash = $state<'up' | 'down' | null>(null);
	let shown = untrack(() => value);
	let flashTimer: ReturnType<typeof setTimeout> | undefined;

	const flashed = (direction: 'up' | 'down') => {
		clearTimeout(flashTimer);
		flash = direction;
		flashTimer = setTimeout(() => (flash = null), FLASH_MS);
	};

	$effect(() => {
		const target = value;
		const origin = originKey === undefined ? undefined : origins.get(originKey);
		untrack(() => {
			const from = origin ?? shown;
			if (origin !== undefined) origins.delete(originKey!);
			shown = target;
			if (from === target) return;
			flashed(target > from ? 'up' : 'down');
			if (prefersReducedMotion.current) {
				void tween.set(target, { duration: 0 });
				return;
			}
			if (origin !== undefined) void tween.set(origin, { duration: 0 });
			void tween.set(target);
		});
	});

	// only on teardown: a re-run of the effect (the origin it took changes the map) must not cut the flash short
	$effect(() => () => clearTimeout(flashTimer));
</script>

<span class="tweened-number" data-flash={flash}>{Math.round(tween.current)}</span>

<style>
	.tweened-number {
		border-radius: 3px;
		transition: background-color 0.6s ease-out;
	}

	.tweened-number[data-flash='up'] {
		background-color: rgb(34 197 94 / 0.45);
		transition: none;
	}

	.tweened-number[data-flash='down'] {
		background-color: rgb(239 68 68 / 0.45);
		transition: none;
	}
</style>
