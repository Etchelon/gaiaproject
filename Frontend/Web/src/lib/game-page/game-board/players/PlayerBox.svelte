<script lang="ts">
	import type { PlayerInGameDto } from '#lib/dto/interfaces.js';
	import { getGamePageContext } from '../../GamePage.context.js';
	import { isOnline } from '../../store/selectors.js';
	import AutomaPlayerBox from './AutomaPlayerBox.svelte';
	import InitializedPlayerBox from './InitializedPlayerBox.svelte';
	import UninitializedPlayerBox from './UninitializedPlayerBox.svelte';

	let { player, index }: { player: PlayerInGameDto; index: number } = $props();

	const { store } = getGamePageContext();
	const online = $derived(isOnline(store, player.id));
	const isInitialized = $derived(player.raceId !== null && player.state !== null && player.state !== undefined);
</script>

{#if !isInitialized}
	<UninitializedPlayerBox {player} {index} isOnline={online} />
{:else if player.automa}
	<AutomaPlayerBox {player} />
{:else}
	<InitializedPlayerBox {player} isOnline={online} />
{/if}
