<script lang="ts">
	import { page } from '$app/state';
	import AppPage from '#lib/components/AppPage.svelte';
	import Unauthorized from '#lib/components/Unauthorized.svelte';
</script>

{#if page.status === 404}
	<AppPage title="Not found">
		<div class="hud flex max-w-xl flex-col items-start gap-3 p-5">
			<p>There is nothing at this address.</p>
			<a href="/" class="btn btn-outline">Go home</a>
		</div>
	</AppPage>
{:else if page.status === 401}
	<AppPage title="Unauthorized">
		<Unauthorized />
	</AppPage>
{:else}
	<AppPage title="Error" heading="Something went wrong">
		<div class="hud flex max-w-xl flex-col items-start gap-3 p-5">
			<p>{page.error?.message}</p>
			<button type="button" class="btn btn-outline" onclick={() => location.reload()}>Try again</button>
		</div>
	</AppPage>
{/if}
