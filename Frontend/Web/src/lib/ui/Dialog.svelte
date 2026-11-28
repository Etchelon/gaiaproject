<script lang="ts">
	import { Dialog } from 'bits-ui';
	import type { Snippet } from 'svelte';

	interface Props {
		open?: boolean;
		/** the dialog's title, read by screen readers; shown unless hideTitle */
		title: string;
		hideTitle?: boolean;
		/** center: a modal box; left: a drawer from the left edge (the side menu); bottom: a sheet from the bottom edge */
		side?: 'center' | 'left' | 'bottom';
		/** large: a centred box of 75% of the window (the whole window on a phone), like the old game dialogs */
		size?: 'default' | 'large';
		/** false: Escape and a click outside do not close it (only its own buttons do) */
		dismissible?: boolean;
		class?: string;
		children: Snippet;
		/** buttons, right-aligned under the content */
		footer?: Snippet;
	}

	let {
		open = $bindable(false),
		title,
		hideTitle = false,
		side = 'center',
		size = 'default',
		dismissible = true,
		class: className = '',
		children,
		footer
	}: Props = $props();

	const placement = $derived(
		side === 'left'
			? 'inset-y-0 left-0 w-[304px] max-w-[85vw]'
			: side === 'bottom'
				? 'inset-x-0 bottom-0 max-h-[50dvh] overflow-y-auto rounded-t'
				: size === 'large'
					? 'inset-0 min-[601px]:inset-auto min-[601px]:top-1/2 min-[601px]:left-1/2 min-[601px]:h-[75vh] min-[601px]:w-[75vw] min-[601px]:-translate-x-1/2 min-[601px]:-translate-y-1/2 min-[601px]:rounded'
					: 'top-1/2 left-1/2 max-h-[90dvh] w-[min(92vw,600px)] -translate-x-1/2 -translate-y-1/2 overflow-y-auto rounded'
	);
</script>

<Dialog.Root bind:open>
	<Dialog.Portal>
		<Dialog.Overlay class="fixed inset-0 z-40 bg-black/30" />
		<Dialog.Content
			class="fixed z-50 flex flex-col bg-surface-raised text-on-surface shadow-xl outline-none {placement} {className}"
			escapeKeydownBehavior={dismissible ? 'close' : 'ignore'}
			interactOutsideBehavior={dismissible ? 'close' : 'ignore'}
		>
			<Dialog.Title class={hideTitle ? 'sr-only' : 'gaia-font px-4 pt-4 pb-2 text-lg'}>{title}</Dialog.Title>
			{#if size === 'large'}
				<!-- the content scrolls, the title and the buttons stay -->
				<div class="flex min-h-0 flex-auto flex-col overflow-y-auto">{@render children()}</div>
			{:else}
				{@render children()}
			{/if}
			{#if footer}
				<div class="flex justify-end gap-2 p-2">{@render footer()}</div>
			{/if}
		</Dialog.Content>
	</Dialog.Portal>
</Dialog.Root>
