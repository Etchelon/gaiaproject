<script lang="ts">
	import { untrack } from 'svelte';
	import type { TinkeringTileType } from '#lib/dto/enums.js';
	import Button from '#lib/ui/Button.svelte';
	import Dialog from '#lib/ui/Dialog.svelte';
	import Icon from '#lib/ui/Icon.svelte';
	import { assetUrl } from '#lib/utils/miscellanea.js';
	import { tinkeringTileFile, tinkeringTileName } from '#lib/utils/race-utils.js';
	import { getGamePageContext } from '../../GamePage.context.js';
	import { ChooseTinkeringTileWorkflow } from '../../workflows/rounds-phase/choose-tinkering-tile.workflow.js';
	import { CommonWorkflowStates } from '../../workflows/types.js';

	const { store } = getGamePageContext();
	// the workflow that opened the dialog
	const workflow = untrack(() => store.activeWorkflow);
	const tiles = workflow instanceof ChooseTinkeringTileWorkflow ? workflow.tiles : [];

	// tile 0 (a mine with 1 free step) is a choice like any other: compared with null, never by truthiness
	let selectedTile = $state<TinkeringTileType | null>(null);

	const confirmSelection = () => {
		const action = workflow?.handleCommand({ nextState: CommonWorkflowStates.PERFORM_ACTION, data: selectedTile })!;
		void store.executePlayerAction(action);
	};
</script>

<!-- LF p.13: the round's tile, among those left of the round's group; the choice is the only move until it is made -->
<Dialog open title="Choose a tinkering tile" dismissible={false}>
	<div class="flex flex-wrap justify-center gap-2 p-2 md:gap-3">
		{#each tiles as tile (tile)}
			<button
				type="button"
				class="relative w-28 cursor-pointer rounded p-1 md:w-36"
				class:selected={tile === selectedTile}
				aria-pressed={tile === selectedTile}
				aria-label={tinkeringTileName(tile)}
				data-tinkering-tile={tile}
				onclick={() => (selectedTile = tile)}
			>
				<img class="w-full" src={assetUrl(`Races/Tinkering/${tinkeringTileFile(tile)}.webp`)} alt="" />
				{#if tile === selectedTile}
					<div class="absolute right-0 -bottom-1 rounded-full bg-white text-ion-primary">
						<Icon name="checkmark-circle" class="size-6" />
					</div>
				{/if}
			</button>
		{/each}
	</div>
	{#snippet footer()}
		<Button disabled={selectedTile === null || store.isExecutingAction} onclick={confirmSelection}>Confirm</Button>
	{/snippet}
</Dialog>

<style>
	.selected {
		outline: 3px solid var(--color-ion-primary, #3880ff);
	}
</style>
