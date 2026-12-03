<script lang="ts">
	import type { Snippet } from 'svelte';
	import ShellIcon from './ShellIcon.svelte';
	import { getShell } from './shell';

	interface Props {
		/** the header's title (also the tab's) */
		title: string;
		/** a muted note beside the title, outside the heading so the title stays the heading's whole name */
		mark?: string;
		children: Snippet;
	}

	let { title, mark, children }: Props = $props();
	const shell = getShell();
</script>

<svelte:head>
	<title>{`${title} · Gaia Project Online`}</title>
</svelte:head>

<!-- The game page's frame: the header with the menu button and the game's name, then the board. -->
<div class="flex h-full min-h-0 flex-col">
	<header class="relative z-10 flex h-14 shrink-0 items-center gap-1 border-b border-rule bg-[#0a1020] px-2 text-starlight">
		<button
			type="button"
			class="grid size-11 cursor-pointer place-items-center text-nebula hover:text-starlight min-[2000px]:hidden"
			aria-label="Open the menu"
			onclick={() => (shell.menuOpen = true)}
		>
			<ShellIcon name="menu" class="size-6" />
		</button>
		<h1 class="gaia-font ellipsify px-3 text-xl tracking-wide">{title}</h1>
		{#if mark}<span class="shrink-0 text-[13px] text-nebula">{mark}</span>{/if}
	</header>
	<main class="min-h-0 flex-1 overflow-y-auto">
		{@render children()}
	</main>
</div>
