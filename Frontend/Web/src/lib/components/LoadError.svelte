<script lang="ts">
	import { refreshAll } from '$app/navigation';
	import Button from '#lib/ui/Button.svelte';

	interface Props {
		/** what could not be done, e.g. "Could not fetch games" */
		message: string;
		/** the error a <svelte:boundary> caught */
		error: unknown;
		/** the boundary's reset: renders its content again */
		retry: () => void;
	}

	let { message, error, retry }: Props = $props();
	const detail = $derived((error as { message?: string } | null)?.message ?? String(error));
</script>

<!-- The content of a <svelte:boundary>'s failed snippet: a call failed; say so in place and offer to try again. -->
<div class="gaia-font flex flex-col items-start gap-2 p-4" role="alert">
	<p>{message}</p>
	<small class="font-sans text-on-surface-muted">{detail}</small>
	<Button fill="outline" onclick={() => refreshAll().finally(retry)}>Try again</Button>
</div>
