<script lang="ts">
	import type { Snippet } from 'svelte';
	import Button from '#lib/ui/Button.svelte';
	import Icon from '#lib/ui/Icon.svelte';
	import { getShell } from './shell';

	interface Props {
		/** the header's title (also the tab's) */
		title: string;
		children: Snippet;
		/** a bar fixed under the content (Save buttons, a tab bar) */
		footer?: Snippet;
	}

	let { title, children, footer }: Props = $props();
	const shell = getShell();
</script>

<svelte:head>
	<title>{title === 'Star Gate' ? 'Star Gate - Gaia Project online' : `${title} - Star Gate`}</title>
</svelte:head>

<!-- A page of the shell: the header with the menu button and the title, the scrolling content, an optional footer. -->
<div class="flex h-full min-h-0 flex-col">
	<header
		class="relative z-10 flex h-14 shrink-0 items-center bg-surface-raised px-1 shadow-[0_2px_4px_-1px_rgb(0_0_0/0.2),0_4px_5px_0_rgb(0_0_0/0.14),0_1px_10px_0_rgb(0_0_0/0.12)]"
	>
		<Button fill="clear" color="dark" icon class="min-[2000px]:hidden" aria-label="Open the menu" onclick={() => (shell.menuOpen = true)}>
			<Icon name="menu" />
		</Button>
		<h1 class="gaia-font ellipsify px-5 text-xl">{title}</h1>
	</header>
	<main class="min-h-0 flex-1 overflow-y-auto">
		{@render children()}
	</main>
	{#if footer}
		<footer class="shrink-0 border-t border-line bg-surface-raised">{@render footer()}</footer>
	{/if}
</div>
