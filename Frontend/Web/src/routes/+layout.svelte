<script lang="ts">
	import './layout.css';
	import { afterNavigate } from '$app/navigation';
	import AppMenu from '#lib/components/AppMenu.svelte';
	import { setShell } from '#lib/components/shell.js';
	import Dialog from '#lib/ui/Dialog.svelte';
	import Toaster from '#lib/ui/Toaster.svelte';
	import type { LayoutProps } from './$types';

	let { children }: LayoutProps = $props();

	const shell = $state({ menuOpen: false });
	setShell(shell);
	afterNavigate(() => (shell.menuOpen = false));
</script>

<!-- The shell: the side menu (a drawer, or a fixed panel on screens 2000px wide and more) and the page. -->
<div class="flex h-dvh">
	<aside class="hidden w-[300px] shrink-0 border-r border-line min-[2000px]:block">
		<AppMenu placement="panel" />
	</aside>
	<Dialog bind:open={shell.menuOpen} title="Menu" hideTitle side="left">
		<AppMenu placement="drawer" />
	</Dialog>
	<div class="min-w-0 flex-1">
		{@render children()}
	</div>
</div>
<Toaster />
