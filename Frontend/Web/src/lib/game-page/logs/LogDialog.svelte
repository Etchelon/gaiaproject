<script lang="ts">
	import { untrack } from 'svelte';
	import type { GameLogDto, GameStateDto } from '#lib/dto/interfaces.js';
	import { getGameLogs } from '#lib/remote/game.remote.js';
	import Button from '#lib/ui/Button.svelte';
	import Dialog from '#lib/ui/Dialog.svelte';
	import Spinner from '#lib/ui/Spinner.svelte';
	import type { LoadingStatus } from '#lib/utils/types.js';
	import { getGamePageContext } from '../GamePage.context.js';
	import GameLog from './GameLog.svelte';

	/** The whole log of the game, read afresh every time the dialog opens */
	let { open = $bindable(false), game, canRollback }: { open?: boolean; game: GameStateDto; canRollback: boolean } = $props();

	const { store } = getGamePageContext();
	let status = $state<LoadingStatus>('idle');
	let logs = $state.raw<GameLogDto[]>([]);
	let attempt = 0;

	async function load() {
		const mine = ++attempt;
		status = 'loading';
		try {
			const query = getGameLogs({ gameId: game.id });
			await query.refresh();
			if (mine !== attempt) return;
			logs = query.current ?? [];
			status = 'success';
		} catch (err) {
			if (mine !== attempt) return;
			console.warn('Could not load the game log', err);
			status = 'failure';
		}
	}

	$effect(() => {
		if (open) untrack(load);
		else attempt++;
	});

	const doRollback = async (actionId: number) => {
		await store.rollbackGameAtAction(actionId);
		open = false;
	};
</script>

<Dialog bind:open title="Game log" size="large">
	{#if status === 'loading' || status === 'idle'}
		<Spinner padded />
	{:else if status === 'failure'}
		<div class="flex flex-col items-center gap-2 p-4">
			<p class="gaia-font">Could not load the log.</p>
			<Button fill="outline" onclick={load}>Retry</Button>
		</div>
	{:else}
		<div class="flex w-full flex-col gap-2 p-2">
			{#each logs.toReversed() as log}
				<GameLog {log} {canRollback} {doRollback} />
			{/each}
		</div>
	{/if}
</Dialog>
