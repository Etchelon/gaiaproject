<script lang="ts">
	import type { Snippet } from 'svelte';

	let { children }: { children: Snippet } = $props();
</script>

<h2 class="gaia-font bg-surface-item px-4 pt-4 pb-2 text-sm">{@render children()}</h2>
