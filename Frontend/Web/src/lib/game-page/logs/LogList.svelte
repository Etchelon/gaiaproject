<script lang="ts">
	import type { GameStateDto } from '#lib/dto/interfaces.js';
	import Button from '#lib/ui/Button.svelte';
	import { getGamePageContext } from '../GamePage.context.js';
	import GameLog from './GameLog.svelte';
	import LogDialog from './LogDialog.svelte';

	/** The game's recent log, newest first, and a button that opens the whole log */
	let { game, canRollback }: { game: GameStateDto; canRollback: boolean } = $props();

	const { store } = getGamePageContext();
	let isDialogOpen = $state(false);
</script>

<div class="mt-2 flex w-full flex-col gap-2">
	{#each game.gameLogs.toReversed() as log}
		<GameLog {log} {canRollback} doRollback={store.rollbackGameAtAction} />
	{/each}
	<div class="flex justify-center">
		<Button fill="clear" onclick={() => (isDialogOpen = true)}>Load more</Button>
	</div>
</div>
<LogDialog bind:open={isDialogOpen} {game} {canRollback} />
