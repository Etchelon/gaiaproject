<script lang="ts">
	import { page } from '$app/state';
	import AppPage from '#lib/components/AppPage.svelte';
	import AllGamesList from '#lib/components/games/AllGamesList.svelte';
	import KindSwitch from '#lib/components/KindSwitch.svelte';

	const kind = $derived(page.url.searchParams.get('kind') === 'finished' ? 'finished' : 'active');
</script>

<!-- Everybody's games, open to signed-out visitors too. -->
<AppPage title="Browse games">
	{#snippet actions()}<KindSwitch base="/browse" {kind} />{/snippet}
	<h2 class="sr-only">{kind === 'active' ? 'Games in progress' : 'Finished games'}</h2>
	{#key kind}<AllGamesList {kind} />{/key}
</AppPage>
