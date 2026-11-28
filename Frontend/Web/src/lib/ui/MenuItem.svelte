<script lang="ts">
	import { DropdownMenu } from 'bits-ui';
	import type { Snippet } from 'svelte';

	let { onselect, disabled = false, children }: { onselect: () => void; disabled?: boolean; children: Snippet } = $props();
</script>

<DropdownMenu.Item
	onSelect={onselect}
	{disabled}
	class="flex cursor-pointer items-center gap-3 px-4 py-2.5 outline-none select-none data-disabled:cursor-default data-disabled:opacity-50 data-highlighted:bg-ion-dark/10"
>
	{@render children()}
</DropdownMenu.Item>
