<script lang="ts">
	import type { Snippet } from 'svelte';
	import { getSignedInUser } from '#lib/remote/auth.remote.js';
	import TabBar from './TabBar.svelte';

	interface Props {
		/** the tab's title, and the page's heading unless one is given */
		title: string;
		heading?: string;
		/** next to the heading: the Active/Finished switch of a list */
		actions?: Snippet;
		children: Snippet;
	}

	let { title, heading, actions, children }: Props = $props();
	const user = $derived(await getSignedInUser());
</script>

<svelte:head>
	<title>{title === 'Gaia Project Online' ? title : `${title} · Gaia Project Online`}</title>
</svelte:head>

<!-- A page around the game (lists, new game, profile, sign-in): the starfield, a header on phones, the heading, the
     scrolling content and the tab bar on phones. The game page has its own frame (Page.svelte). -->
<div class="starfield flex h-full min-h-0 flex-col text-starlight">
	<header class="flex h-14 shrink-0 items-center justify-between border-b border-rule bg-[#0a1020] px-4 lg:hidden">
		<a href="/" class="logo text-[17px] no-underline">Gaia Project</a>
		{#if user}
			<a href="/profile" aria-label="Profile"><img src={user.avatar} alt="" class="size-8 rounded-full object-cover" /></a>
		{/if}
	</header>
	<main class="relative min-h-0 flex-1 overflow-x-hidden overflow-y-auto">
		<div class="horizon" aria-hidden="true"></div>
		<div class="relative mx-auto max-w-[1360px] px-4 py-5 lg:px-10 lg:py-8">
			<div class="mb-5 flex flex-wrap items-end justify-between gap-4 lg:mb-6">
				<h1 class="gaia-font text-2xl lg:text-[30px]">{heading ?? title}</h1>
				{@render actions?.()}
			</div>
			{@render children()}
		</div>
	</main>
	<TabBar />
</div>
