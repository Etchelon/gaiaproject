<script lang="ts">
	import type { Snippet } from 'svelte';

	interface Props {
		/** makes the whole item a link */
		href?: string;
		/** the separator under the item: inset (Ionic's default), full width, or none */
		lines?: 'inset' | 'full' | 'none';
		/** an avatar or icon before the content */
		start?: Snippet;
		/** buttons or an icon after the content */
		end?: Snippet;
		class?: string;
		children: Snippet;
	}

	let { href, lines = 'inset', start, end, class: className = '', children }: Props = $props();
	const line = $derived(lines === 'none' ? '' : 'border-b border-line');
</script>

{#snippet content()}
	{#if start}<div class="mr-4 flex shrink-0 items-center">{@render start()}</div>{/if}
	<div class="flex min-h-12 min-w-0 flex-1 items-center py-2.5 pr-4 {lines === 'inset' ? line : ''}">
		<div class="min-w-0 flex-1">{@render children()}</div>
		{#if end}<div class="ml-2 flex shrink-0 items-center">{@render end()}</div>{/if}
	</div>
{/snippet}

{#if href}
	<a {href} class="flex items-stretch bg-surface-item pl-4 text-on-surface no-underline hover:bg-ion-dark/5 {lines === 'full' ? line : ''} {className}">
		{@render content()}
	</a>
{:else}
	<div class="flex items-stretch bg-surface-item pl-4 {lines === 'full' ? line : ''} {className}">{@render content()}</div>
{/if}
