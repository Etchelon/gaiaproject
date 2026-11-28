<script lang="ts">
	import { page } from '$app/state';
	import AppPage from '#lib/components/AppPage.svelte';
	import GamesList from '#lib/components/games/GamesList.svelte';
	import KindSwitch from '#lib/components/KindSwitch.svelte';

	const kind = $derived(page.url.searchParams.get('kind') === 'finished' ? 'finished' : 'active');
</script>

<AppPage title={kind === 'active' ? 'Active games' : 'Finished games'} heading="My games">
	{#snippet actions()}<KindSwitch base="/games" {kind} />{/snippet}
	<h2 class="sr-only">{kind === 'active' ? 'Active games' : 'Finished games'}</h2>
	{#key kind}<GamesList {kind} />{/key}
</AppPage>
