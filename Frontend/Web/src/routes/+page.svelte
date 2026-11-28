<script lang="ts">
	import AllGamesList from '#lib/components/games/AllGamesList.svelte';
	import GamesList from '#lib/components/games/GamesList.svelte';
	import Page from '#lib/components/Page.svelte';
	import { getSignedInUser } from '#lib/remote/auth.remote.js';
	import Button from '#lib/ui/Button.svelte';
	import Icon from '#lib/ui/Icon.svelte';

	const user = $derived(await getSignedInUser());
</script>

<Page title="Gaia Project Online">
	{#if user}
		<GamesList kind="waiting" />
	{:else}
		<div class="p-3 md:p-4">
			<h1 class="gaia-font mt-2 text-base text-ion-secondary">Welcome to Gaia Project Online!</h1>
			<Button href="/login" expand class="my-3"><Icon name="log-in" class="size-5" />Login to play!</Button>
		</div>
		<AllGamesList kind="active" />
	{/if}
</Page>
