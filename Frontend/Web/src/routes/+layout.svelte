<script lang="ts">
	import './layout.css';
	import { afterNavigate } from '$app/navigation';
	import { page } from '$app/state';
	import AppMenu from '#lib/components/AppMenu.svelte';
	import { setShell } from '#lib/components/shell.js';
	import Dialog from '#lib/ui/Dialog.svelte';
	import Toaster from '#lib/ui/Toaster.svelte';
	import type { LayoutProps } from './$types';

	let { children }: LayoutProps = $props();

	const shell = $state({ menuOpen: false });
	setShell(shell);
	afterNavigate(() => (shell.menuOpen = false));

	// The game page keeps its whole width: its menu is a drawer, a fixed panel only on screens 2000px wide and more
	const isGamePage = $derived(page.route.id === '/game/[slug]');
</script>

<!-- The shell: the side menu (fixed on large screens; on the game page a drawer opened from its header) and the page. -->
<div class="flex h-dvh">
	<aside class="hidden shrink-0 border-r border-rule {isGamePage ? 'w-[300px] min-[2000px]:block' : 'w-[248px] lg:block'}">
		<AppMenu placement="panel" countWaiting={!isGamePage} />
	</aside>
	{#if isGamePage}
		<Dialog bind:open={shell.menuOpen} title="Menu" hideTitle side="left" class="border-r border-rule">
			<AppMenu placement="drawer" countWaiting={false} />
		</Dialog>
	{/if}
	<div class="min-w-0 flex-1">
		{@render children()}
	</div>
</div>
<Toaster />
