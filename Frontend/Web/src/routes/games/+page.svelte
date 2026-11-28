<script lang="ts">
	import { page } from '$app/state';
	import GamesList from '#lib/components/games/GamesList.svelte';
	import Page from '#lib/components/Page.svelte';
	import Button from '#lib/ui/Button.svelte';
	import Icon from '#lib/ui/Icon.svelte';

	const kind = $derived(page.url.searchParams.get('kind') === 'finished' ? 'finished' : 'active');
	const tabs = [
		{ kind: 'active', label: 'Active', href: '/games', icon: 'caret-forward' },
		{ kind: 'finished', label: 'Finished', href: '/games?kind=finished', icon: 'checkmark-done-outline' }
	] as const;
</script>

<Page title={kind === 'active' ? 'Active' : 'Finished'}>
	<GamesList {kind} />
	<!-- the round "new game" button, kept at the bottom right of the scrolling content -->
	<div class="pointer-events-none sticky bottom-4 flex h-0 justify-end px-4">
		<Button href="/new-game" icon aria-label="New game" class="pointer-events-auto size-14 -translate-y-full"><Icon name="add-outline" /></Button>
	</div>
	{#snippet footer()}
		<nav class="flex" aria-label="Kind of games">
			{#each tabs as tab (tab.kind)}
				<a
					href={tab.href}
					aria-current={kind === tab.kind ? 'page' : undefined}
					class="flex min-h-14 flex-1 flex-col items-center justify-center gap-0.5 text-xs no-underline {kind === tab.kind ? 'text-ion-primary' : 'text-ion-medium'}"
				>
					<Icon name={tab.icon} class="size-6" />
					{tab.label}
				</a>
			{/each}
		</nav>
	{/snippet}
</Page>
