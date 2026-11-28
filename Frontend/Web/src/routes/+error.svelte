<script lang="ts">
	import { page } from '$app/state';
	import Page from '#lib/components/Page.svelte';
	import Unauthorized from '#lib/components/Unauthorized.svelte';
	import Button from '#lib/ui/Button.svelte';
</script>

{#if page.status === 404}
	<Page title="Not Found">
		<h1>Not Found!</h1>
	</Page>
{:else if page.status === 401}
	<Page title="Unauthorized">
		<Unauthorized />
	</Page>
{:else}
	<Page title="Error">
		<div class="flex flex-col items-start gap-3 p-4">
			<h1 class="gaia-font text-2xl">Something went wrong</h1>
			<p>{page.error?.message}</p>
			<Button fill="outline" onclick={() => location.reload()}>Try again</Button>
		</div>
	</Page>
{/if}
