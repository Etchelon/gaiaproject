<script lang="ts">
	import type { Snippet } from 'svelte';

	interface Props {
		/** the dot's colour: gold for what waits for you, cyan for what goes on, grey for what is over */
		tone: 'gold' | 'cyan' | 'muted';
		children: Snippet;
		/** after the title: a hint, or a "see all" link pushed to the right */
		extra?: Snippet;
	}

	let { tone, children, extra }: Props = $props();
	const dot = { gold: 'bg-gold shadow-[0_0_10px_var(--color-gold)]', cyan: 'bg-atmosphere', muted: 'bg-nebula' };
</script>

<div class="mt-7 mb-3 flex flex-wrap items-baseline gap-x-3.5 gap-y-1 first:mt-0">
	<h2 class="gaia-font flex items-center gap-2.5 text-[15px] tracking-wide">
		<span class="size-2 rounded-full {dot[tone]}" aria-hidden="true"></span>{@render children()}
	</h2>
	{@render extra?.()}
</div>
