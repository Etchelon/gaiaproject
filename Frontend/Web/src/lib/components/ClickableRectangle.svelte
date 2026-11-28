<script lang="ts">
	let { active, style, absolute = true, onclick }: { active: boolean; style: string; absolute?: boolean; onclick: () => void } = $props();
</script>

<!-- svelte-ignore a11y_click_events_have_key_events, a11y_no_static_element_interactions -->
<div class="rectangle pointer-events-none rounded-md border-2" class:absolute class:active {style} {onclick}></div>

<style>
	.rectangle {
		border-color: transparent;
	}

	.active {
		border-color: var(--selectable-color);
		pointer-events: all;
		cursor: pointer;
	}
</style>
