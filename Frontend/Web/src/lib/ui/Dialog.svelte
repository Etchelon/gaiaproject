<script lang="ts">
	import { Dialog } from 'bits-ui';
	import type { Snippet } from 'svelte';

	interface Props {
		open?: boolean;
		/** the dialog's title, read by screen readers; shown unless hideTitle */
		title: string;
		hideTitle?: boolean;
		/** center: a modal box; left: a drawer from the left edge (the side menu) */
		side?: 'center' | 'left';
		class?: string;
		children: Snippet;
		/** buttons, right-aligned under the content */
		footer?: Snippet;
	}

	let { open = $bindable(false), title, hideTitle = false, side = 'center', class: className = '', children, footer }: Props = $props();
</script>

<Dialog.Root bind:open>
	<Dialog.Portal>
		<Dialog.Overlay class="fixed inset-0 z-40 bg-black/30" />
		<Dialog.Content
			class="fixed z-50 flex flex-col bg-surface-raised text-on-surface shadow-xl outline-none {side === 'left'
				? 'inset-y-0 left-0 w-[304px] max-w-[85vw]'
				: 'top-1/2 left-1/2 max-h-[90dvh] w-[min(92vw,600px)] -translate-x-1/2 -translate-y-1/2 overflow-y-auto rounded'} {className}"
		>
			<Dialog.Title class={hideTitle ? 'sr-only' : 'gaia-font px-4 pt-4 pb-2 text-lg'}>{title}</Dialog.Title>
			{@render children()}
			{#if footer}
				<div class="flex justify-end gap-2 p-2">{@render footer()}</div>
			{/if}
		</Dialog.Content>
	</Dialog.Portal>
</Dialog.Root>
