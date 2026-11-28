<script lang="ts" generics="T extends string">
	import { RadioGroup } from 'bits-ui';
	import type { Snippet } from 'svelte';

	interface Option {
		value: T;
		label: string;
		disabled?: boolean;
	}

	interface Props {
		value?: T;
		options: Option[];
		/** the name submitted with a form */
		name?: string;
		orientation?: 'vertical' | 'horizontal';
		/** a custom rendering of each option, instead of a radio circle and its label */
		item?: Snippet<[{ option: Option; checked: boolean }]>;
		class?: string;
	}

	let { value = $bindable(), options, name, orientation = 'vertical', item, class: className = '' }: Props = $props();
</script>

<RadioGroup.Root
	bind:value={() => value ?? '', (v) => (value = v as T)}
	{name}
	{orientation}
	class="flex gap-1 {orientation === 'vertical' ? 'flex-col' : 'flex-row flex-wrap'} {className}"
>
	{#each options as option (option.value)}
		<RadioGroup.Item
			value={option.value}
			disabled={option.disabled}
			class="flex cursor-pointer items-center gap-3 px-4 py-2 text-left data-disabled:cursor-default data-disabled:opacity-50"
		>
			{#snippet children({ checked })}
				{#if item}
					{@render item({ option, checked })}
				{:else}
					<span class="grid size-5 shrink-0 place-items-center rounded-full border-2 {checked ? 'border-ion-primary' : 'border-ion-medium'}">
						{#if checked}<span class="size-2.5 rounded-full bg-ion-primary"></span>{/if}
					</span>
					<span>{option.label}</span>
				{/if}
			{/snippet}
		</RadioGroup.Item>
	{/each}
</RadioGroup.Root>
