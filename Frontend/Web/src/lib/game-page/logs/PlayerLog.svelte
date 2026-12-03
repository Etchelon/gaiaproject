<script lang="ts">
	import type { GameLogDto } from '#lib/dto/interfaces.js';
	import Button from '#lib/ui/Button.svelte';
	import Dialog from '#lib/ui/Dialog.svelte';
	import Icon from '#lib/ui/Icon.svelte';
	import { assetUrl } from '#lib/utils/miscellanea.js';
	import { getRaceColors, getRaceImage } from '#lib/utils/race-utils.js';
	import { getGamePageContext } from '../GamePage.context.js';
	import { describe, moverIdOf, playerLookup } from '../moves/event-parts.js';
	import EntryText from './EntryText.svelte';
	import PlayerSubLog from './PlayerSubLog.svelte';

	interface Props {
		log: GameLogDto;
		/** the viewer (the game's creator) may roll the game back to this action */
		canRollback: boolean;
		doRollback: (actionId: number) => void | Promise<void>;
	}

	let { log, canRollback, doRollback }: Props = $props();

	const { store } = getGamePageContext();
	const [playerColor, textColor] = $derived(getRaceColors(log.race));
	const described = $derived.by(() => {
		const players = playerLookup(store.game.players);
		return describe(log.events ?? [], log.message, players, moverIdOf(log.player, players), { ships: store.shipsByHex });
	});
	// what a move's events say replaces its sub-logs' text; a decision's sub-log keeps its own
	const subLogs = $derived(described.fromEvents ? (log.subLogs ?? []).filter((s) => s.isDecision) : (log.subLogs ?? []));
	let isPromptingForRollback = $state(false);
	const isRollingBack = $derived(store.rollbackProgress === 'loading');
</script>

<div class="flex items-center px-4 py-2 text-xl" style:background-color={playerColor} style:color={textColor}>
	<div class="mr-4 flex aspect-square size-10 shrink-0 items-center justify-center rounded-full">
		<img class="w-full object-cover" src={assetUrl(`Races/${getRaceImage(log.race)}`)} alt="" />
	</div>
	<div class="min-w-0 flex-auto">
		<div class="gaia-font my-1 min-w-0 flex-auto text-sm break-words"><EntryText parts={described.parts} /></div>
		{#each subLogs as subLog, i (i)}
			<PlayerSubLog {subLog} isAnotherPlayer={log.player !== subLog.player} />
		{/each}
	</div>
	{#if canRollback && log.actionId !== null && log.actionId !== undefined}
		<button
			type="button"
			class="ml-2 shrink-0 cursor-pointer rounded-full p-2 hover:bg-black/10"
			aria-label="Rollback to this action"
			onclick={() => (isPromptingForRollback = true)}
		>
			<Icon name="time-outline" />
		</button>
		<Dialog bind:open={isPromptingForRollback} title="Rollback game state?">
			<p class="px-4 py-2">The game state will be rolled back to just after the selected action was performed</p>
			{#snippet footer()}
				<Button fill="clear" disabled={isRollingBack} onclick={() => (isPromptingForRollback = false)}>Cancel</Button>
				<Button
					disabled={isRollingBack}
					onclick={async () => {
						await doRollback(log.actionId!);
						isPromptingForRollback = false;
					}}>Yes</Button
				>
			{/snippet}
		</Dialog>
	{/if}
</div>
