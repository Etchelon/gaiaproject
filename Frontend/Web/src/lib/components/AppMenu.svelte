<script lang="ts">
	import { afterNavigate } from '$app/navigation';
	import { page } from '$app/state';
	import { getSignedInUser, signOut } from '#lib/remote/auth.remote.js';
	import { getWaitingCount } from '#lib/remote/games.remote.js';
	import ShellIcon, { type ShellIconName } from './ShellIcon.svelte';

	interface Props {
		/** distinguishes the two places the menu is rendered (side panel and drawer), for the sign-out form */
		placement: 'panel' | 'drawer';
		/** false on the game page: fetching the user's games beside the board made SvelteKit's root fail on load */
		countWaiting?: boolean;
	}

	let { placement, countWaiting = true }: Props = $props();

	const user = $derived(await getSignedInUser());
	const signOutForm = $derived(signOut.for(placement));
	const path = $derived(page.url.pathname);
	// the games waiting for the user's move, a number next to Home; a failed fetch shows no number rather than an error
	const waiting = $derived(countWaiting && user ? await getWaitingCount().then((n) => n, () => 0) : 0);
	// the count changes with the other players' moves: fetch it again on every page change
	afterNavigate(({ type }) => {
		if (type !== 'enter' && countWaiting) void getWaitingCount().refresh();
	});

	const links: { href: string; label: string; icon: ShellIconName; signedIn?: boolean }[] = [
		{ href: '/', label: 'Home', icon: 'home' },
		{ href: '/games', label: 'My games', icon: 'games', signedIn: true },
		{ href: '/browse', label: 'Browse games', icon: 'browse' }
	];
	const isCurrent = (href: string) => (href === '/' ? path === '/' : path.startsWith(href));
	const itemClass = (current: boolean) =>
		`flex items-center gap-3 px-3 py-2.5 text-sm no-underline ${current ? 'bg-atmosphere/6 text-starlight shadow-[inset_2px_0_0_var(--color-atmosphere)]' : 'text-nebula hover:bg-hull-raised hover:text-starlight'}`;
</script>

<!-- The side menu: the site's name, the pages (the signed-in user's profile among them), New game, and sign in or out. -->
<nav class="flex h-full flex-col bg-[#0a1020] px-3.5 py-5" aria-label="Menu">
	<a href="/" class="mb-6 flex flex-col gap-1 px-2.5 no-underline">
		<span class="logo text-[20px] leading-tight whitespace-nowrap">Gaia Project</span>
		<span class="text-[11px] tracking-[0.3em] text-nebula uppercase">Online</span>
	</a>
	<ul class="flex flex-col gap-0.5">
		{#each links.filter((l) => user || !l.signedIn) as link (link.href)}
			{@const current = isCurrent(link.href)}
			<li>
				<a href={link.href} aria-current={current ? 'page' : undefined} class={itemClass(current)}>
					<ShellIcon name={link.icon} class="size-5 {current ? 'text-atmosphere' : ''}" />
					{link.label}
					{#if link.href === '/' && waiting}
						<span class="gaia-font ml-auto border border-gold/55 px-1.5 py-0.5 text-[10px] text-gold"><span aria-hidden="true">{waiting}</span><span class="sr-only">{waiting} waiting for you</span></span>
					{/if}
				</a>
			</li>
		{/each}
		{#if user}
			{@const current = isCurrent('/profile')}
			<li>
				<a href="/profile" aria-current={current ? 'page' : undefined} class={itemClass(current)}>
					<img src={user.avatar} alt="" class="size-6 shrink-0 rounded-full object-cover" />
					<span class="ellipsify">{user.username || user.email}</span>
					<span class="sr-only">(profile)</span>
				</a>
			</li>
		{/if}
	</ul>
	{#if user}
		<a href="/new-game" class="btn btn-primary mt-5"><ShellIcon name="plus" class="size-5" />New game</a>
	{/if}
	<div class="mt-auto border-t border-rule pt-3">
		{#if user}
			<form {...signOutForm}>
				<button type="submit" class="flex w-full cursor-pointer items-center gap-3 px-3 py-2.5 text-sm text-nebula hover:text-starlight">
					<ShellIcon name="sign-out" class="size-5" />Sign out
				</button>
			</form>
		{:else}
			<p class="px-2 pb-3 text-xs text-nebula">Sign in to play with your friends.</p>
			<a href="/login" class="btn btn-outline flex"><ShellIcon name="sign-in" class="size-5" />Sign in</a>
		{/if}
	</div>
</nav>
