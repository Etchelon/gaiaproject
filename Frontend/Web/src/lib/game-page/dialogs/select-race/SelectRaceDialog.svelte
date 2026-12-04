<script lang="ts">
	import { untrack } from 'svelte';
	import type { Race } from '#lib/dto/enums.js';
	import Button from '#lib/ui/Button.svelte';
	import Dialog from '#lib/ui/Dialog.svelte';
	import { getGamePageContext } from '../../GamePage.context.js';
	import { SelectRaceWorkflow } from '../../workflows/setup-phase/select-race.workflow.js';
	import { CommonWorkflowStates } from '../../workflows/types.js';
	import TerraformingBoard from '../../game-board/terraforming-board/TerraformingBoard.svelte';
	import RaceBoard from '../RaceBoard.svelte';
	import SelectableRaceAvatar from './SelectableRaceAvatar.svelte';

	const { store } = getGamePageContext();
	// the workflow that opened the dialog
	const workflow = untrack(() => store.activeWorkflow);
	const availableRaces = workflow instanceof SelectRaceWorkflow ? workflow.availableRaces : [];

	let selectedRace = $state<Race | null>(null);

	const closeDialog = () => {
		workflow?.handleCommand({ nextState: CommonWorkflowStates.CANCEL });
	};
	const confirmSelection = () => {
		const action = workflow?.handleCommand({ nextState: CommonWorkflowStates.PERFORM_ACTION, data: selectedRace })!;
		void store.executePlayerAction(action);
	};
</script>

<Dialog open title="Select a race" size="large" dismissible={false}>
	<!-- players choose their factions with the terraforming board in view (LF p.8): a narrow column beside the races, under them on a phone -->
	<div class="flex flex-auto flex-col gap-2 p-1 md:flex-row md:p-2">
		<div class="min-w-0 flex-auto">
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
		{#if store.game.boardState.terraformingRow}
			<div class="w-32 shrink-0 self-center md:self-start">
				<TerraformingBoard row={store.game.boardState.terraformingRow} />
			</div>
		{/if}
	</div>
	{#snippet footer()}
		<Button fill="clear" onclick={closeDialog}>Close</Button>
		<Button disabled={selectedRace === null || store.isExecutingAction} onclick={confirmSelection}>Confirm</Button>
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
