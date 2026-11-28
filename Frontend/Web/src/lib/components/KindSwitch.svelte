<script lang="ts">
	/** The Active/Finished switch of a games list: two links to the same page. */
	let { base, kind }: { base: string; kind: 'active' | 'finished' } = $props();
	const tabs = $derived([
		{ kind: 'active', label: 'Active', href: base },
		{ kind: 'finished', label: 'Finished', href: `${base}?kind=finished` }
	] as const);
</script>

<nav class="flex border-b border-rule" aria-label="Kind of games">
	{#each tabs as tab (tab.kind)}
		<a
			href={tab.href}
			aria-current={kind === tab.kind ? 'page' : undefined}
			class="-mb-px border-b-2 px-4.5 py-2.5 text-[13px] font-medium no-underline {kind === tab.kind ? 'border-atmosphere text-starlight' : 'border-transparent text-nebula hover:text-starlight'}"
		>
			{tab.label}
		</a>
	{/each}
</nav>
