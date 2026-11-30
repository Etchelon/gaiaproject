<script lang="ts">
	let {
		radius,
		selected = false,
		withQic = false,
		colors,
		dimmed = false
	}: { radius: number; selected?: boolean; withQic?: boolean; colors?: string[]; dimmed?: boolean } = $props();

	const r = $derived(radius / 2 - 4);
	const circumference = $derived(2 * Math.PI * r);
</script>

<svg width={radius} height={radius} fill="transparent" xmlns="http://www.w3.org/2000/svg">
	{#if colors?.length}
		<!-- the ring split in equal arcs, the first starting at the top -->
		{#each colors as color, i (i)}
			<circle
				cx={radius / 2}
				cy={radius / 2}
				{r}
				style:stroke={color}
				stroke-width={dimmed ? 3 : 4}
				opacity={dimmed ? 0.6 : 1}
				stroke-dasharray={`${circumference / colors.length} ${circumference}`}
				transform={`rotate(${-90 + (360 / colors.length) * i} ${radius / 2} ${radius / 2})`}
			/>
		{/each}
	{:else}
		<circle class="selector" class:selected class:with-qic={withQic} cx={radius / 2} cy={radius / 2} {r} />
	{/if}
</svg>

<style>
	.selector {
		stroke: var(--selectable-color);
		stroke-width: 2px;
	}

	.selector.selected {
		stroke: var(--selected-color);
	}

	.selector.with-qic {
		stroke: var(--qic-color);
	}
</style>
