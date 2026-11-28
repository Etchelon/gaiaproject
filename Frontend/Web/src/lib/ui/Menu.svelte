<script lang="ts">
	import { DropdownMenu } from 'bits-ui';
	import type { Snippet } from 'svelte';

	interface Props {
		/** what the trigger button says to screen readers */
		label: string;
		/** the trigger button's content */
		trigger: Snippet;
		align?: 'start' | 'center' | 'end';
		/** MenuItem elements */
		children: Snippet;
	}

	let { label, trigger, align = 'end', children }: Props = $props();
</script>

<!-- A pop-up menu: a trigger button and its items (MenuItem). -->
<DropdownMenu.Root>
	<DropdownMenu.Trigger aria-label={label} class="inline-flex cursor-pointer items-center justify-center rounded p-2 hover:bg-ion-dark/10">
		{@render trigger()}
	</DropdownMenu.Trigger>
	<DropdownMenu.Portal>
		<DropdownMenu.Content {align} sideOffset={4} class="z-50 min-w-48 rounded bg-surface-raised py-1 text-on-surface shadow-lg ring-1 ring-line outline-none">
			{@render children()}
		</DropdownMenu.Content>
	</DropdownMenu.Portal>
</DropdownMenu.Root>
