<script lang="ts">
	import type { PlayerInGameDto } from '#lib/dto/interfaces.js';
	import PlayerArea from '../game-board/players/PlayerArea.svelte';
	import PlayerBox from '../game-board/players/PlayerBox.svelte';

	let { player, index, forcePlayerAreaView = false }: { player: PlayerInGameDto; index: number; forcePlayerAreaView?: boolean } = $props();

	let showArea = $state(false);
	$effect(() => {
		if (forcePlayerAreaView) showArea = true;
	});

	const toggle = (event: MouseEvent) => {
		event.stopPropagation();
		showArea = !showArea;
	};
</script>

<!-- svelte-ignore a11y_click_events_have_key_events, a11y_no_static_element_interactions -->
<div onclick={toggle}>
	{#if showArea}
		<PlayerArea {player} framed={true} />
	{:else}
		<PlayerBox {player} {index} />
	{/if}
</div>
