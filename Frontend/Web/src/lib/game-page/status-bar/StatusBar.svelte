<script lang="ts">
	import { getGamePageContext } from '../GamePage.context.js';

	/** isMobile: the small layout (the interactive half lays out its command buttons by it) */
	let { isMobile }: { isMobile: boolean } = $props();

	const { store } = getGamePageContext();
	const statusBarMessage = $derived(store.isExecutingAction ? 'Executing...' : store.statusMessage);
</script>

<div class="flex h-full items-center justify-center gap-1 bg-white px-2 py-1 shadow-sm shadow-gray-500 md:gap-3 md:px-4 md:py-2">
	<div class="gaia-font flex-initial text-center text-xs text-gray-900 md:text-sm">{statusBarMessage}</div>
</div>
