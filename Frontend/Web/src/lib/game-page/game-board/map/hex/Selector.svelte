<script lang="ts">
	let { radius, selected = false, withQic = false }: { radius: number; selected?: boolean; withQic?: boolean } = $props();
</script>

<svg width={radius} height={radius} fill="transparent" xmlns="http://www.w3.org/2000/svg">
	<circle class="selector" class:selected class:with-qic={withQic} cx={radius / 2} cy={radius / 2} r={radius / 2 - 4} />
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
