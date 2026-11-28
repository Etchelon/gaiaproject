<script lang="ts">
	/** padded: the old LoadingSpinner, centred in a full-width row */
	let { padded = false, class: className = '' }: { padded?: boolean; class?: string } = $props();
</script>

{#snippet spinner()}
	<svg class="size-7 animate-spin text-ion-medium {className}" viewBox="0 0 24 24" fill="none" role="status" aria-label="Loading">
		<circle cx="12" cy="12" r="9" stroke="currentColor" stroke-width="3" opacity="0.25" />
		<path d="M21 12a9 9 0 0 0-9-9" stroke="currentColor" stroke-width="3" stroke-linecap="round" />
	</svg>
{/snippet}

{#if padded}
	<div class="flex h-10 w-full justify-center p-4">{@render spinner()}</div>
{:else}
	{@render spinner()}
{/if}
