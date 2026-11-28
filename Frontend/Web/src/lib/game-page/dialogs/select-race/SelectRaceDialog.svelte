<script lang="ts">
	import { untrack } from 'svelte';
	import type { Race } from '#lib/dto/enums.js';
	import Button from '#lib/ui/Button.svelte';
	import Dialog from '#lib/ui/Dialog.svelte';
	import { getGamePageContext } from '../../GamePage.context.js';
	import { SelectRaceWorkflow } from '../../workflows/setup-phase/select-race.workflow.js';
	import { CommonWorkflowStates } from '../../workflows/types.js';
	import RaceBoard from '../RaceBoard.svelte';
	import SelectableRaceAvatar from './SelectableRaceAvatar.svelte';

	const { store } = getGamePageContext();
	// the workflow that opened the dialog
	const workflow = untrack(() => store.activeWorkflow);
	const availableRaces = workflow instanceof SelectRaceWorkflow ? workflow.availableRaces : [];

	let isSelecting = $state(false);
	let selectedRace = $state<Race | null>(null);

	const closeDialog = () => {
		workflow?.handleCommand({ nextState: CommonWorkflowStates.CANCEL });
	};
	const confirmSelection = () => {
		const action = workflow?.handleCommand({ nextState: CommonWorkflowStates.PERFORM_ACTION, data: selectedRace })!;
		isSelecting = true;
		void store.executePlayerAction(action);
	};
</script>

<Dialog open title="Select a race" size="large" dismissible={false}>
	<div class="flex-auto p-1 md:p-2">
		<div class="race-list flex w-full flex-wrap gap-1 md:gap-3">
			{#each availableRaces as race (race)}
				<SelectableRaceAvatar {race} selected={race === selectedRace} onSelected={(r) => (selectedRace = r)} />
				<div class="mr-2"></div>
			{/each}
		</div>
		<div class="my-2 w-full">
			{#if selectedRace === null}
				<h5 class="gaia-font">Select a race to view its board</h5>
			{:else}
				<RaceBoard race={selectedRace} />
			{/if}
		</div>
	</div>
	{#snippet footer()}
		<Button fill="clear" onclick={closeDialog}>Close</Button>
		<Button disabled={selectedRace === null || isSelecting} onclick={confirmSelection}>Confirm</Button>
	{/snippet}
</Dialog>

<style>
	.race-list {
		scrollbar-width: none;
	}

	.race-list::-webkit-scrollbar {
		display: none;
	}
</style>
