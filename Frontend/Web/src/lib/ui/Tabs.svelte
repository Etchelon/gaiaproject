<script lang="ts" generics="T extends string">
	import { Tabs } from 'bits-ui';
	import type { Snippet } from 'svelte';

	interface Tab {
		value: T;
		label: string;
		/** an icon above the label */
		icon?: Snippet;
	}

	interface Props {
		value?: T;
		tabs: Tab[];
		/** the content of the selected tab */
		panel: Snippet<[T]>;
		/** where the tab bar sits: top, or bottom like Ionic's tab bar */
		bar?: 'top' | 'bottom';
		class?: string;
	}

	let { value = $bindable(), tabs, panel, bar = 'top', class: className = '' }: Props = $props();
</script>

<Tabs.Root bind:value={() => value ?? tabs[0]?.value ?? '', (v) => (value = v as T)} class="flex min-h-0 flex-col {className}">
	<Tabs.List class="flex shrink-0 bg-surface-raised {bar === 'top' ? 'order-first border-b' : 'order-last border-t'} border-line">
		{#each tabs as tab (tab.value)}
			<Tabs.Trigger
				value={tab.value}
				class="flex min-h-14 flex-1 cursor-pointer flex-col items-center justify-center gap-0.5 text-xs text-ion-medium data-[state=active]:text-ion-primary"
			>
				{@render tab.icon?.()}
				{tab.label}
			</Tabs.Trigger>
		{/each}
	</Tabs.List>
	{#each tabs as tab (tab.value)}
		<Tabs.Content value={tab.value} class="min-h-0 flex-1 overflow-y-auto">{@render panel(tab.value)}</Tabs.Content>
	{/each}
</Tabs.Root>
