<script lang="ts">
	import { page } from '$app/state';
	import { getSignedInUser } from '#lib/remote/auth.remote.js';
	import ShellIcon, { type ShellIconName } from './ShellIcon.svelte';

	const user = $derived(await getSignedInUser());
	const path = $derived(page.url.pathname);
	const isCurrent = (href: string) => (href === '/' ? path === '/' : path.startsWith(href));
	const left: { href: string; label: string; icon: ShellIconName }[] = $derived(
		user
			? [
					{ href: '/', label: 'Home', icon: 'home' },
					{ href: '/games', label: 'Games', icon: 'games' }
				]
			: [{ href: '/', label: 'Home', icon: 'home' }]
	);
	const right: { href: string; label: string; icon: ShellIconName }[] = $derived(
		user
			? [
					{ href: '/browse', label: 'Browse', icon: 'browse' },
					{ href: '/profile', label: 'Profile', icon: 'profile' }
				]
			: [
					{ href: '/browse', label: 'Browse', icon: 'browse' },
					{ href: '/login', label: 'Sign in', icon: 'sign-in' }
				]
	);
</script>

{#snippet tab(link: { href: string; label: string; icon: ShellIconName })}
	{@const current = isCurrent(link.href)}
	<a href={link.href} aria-current={current ? 'page' : undefined} class="flex w-16 flex-col items-center gap-1 text-[10.5px] no-underline {current ? 'text-atmosphere' : 'text-nebula'}">
		<ShellIcon name={link.icon} class="size-5" />{link.label}
	</a>
{/snippet}

<!-- The pages, at the bottom of a phone's screen; the square "+" in the middle starts a game. -->
<nav class="flex shrink-0 items-center justify-around border-t border-rule bg-[#0a1020] px-1.5 pt-2 pb-[max(0.75rem,env(safe-area-inset-bottom))] lg:hidden" aria-label="Pages">
	{#each left as link (link.href)}{@render tab(link)}{/each}
	{#if user}
		<a href="/new-game" aria-label="New game" class="-mt-5 grid size-12 place-items-center bg-atmosphere text-[#04121c]"><ShellIcon name="plus" class="size-6" /></a>
	{/if}
	{#each right as link (link.href)}{@render tab(link)}{/each}
</nav>
