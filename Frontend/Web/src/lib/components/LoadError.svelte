<script lang="ts">
	import { refreshAll } from '$app/navigation';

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
<div class="hud flex flex-col items-start gap-2 p-5" role="alert">
	<p class="gaia-font">{message}</p>
	<small class="text-nebula">{detail}</small>
	<button type="button" class="btn btn-outline mt-1" onclick={() => refreshAll().finally(retry)}>Try again</button>
</div>
