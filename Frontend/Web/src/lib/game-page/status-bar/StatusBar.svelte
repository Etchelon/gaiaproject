<script lang="ts">
	import type { AvailableActionDto } from '#lib/dto/interfaces.js';
	import Button from '#lib/ui/Button.svelte';
	import Dialog from '#lib/ui/Dialog.svelte';
	import { getGamePageContext } from '../GamePage.context.js';
	import { fromAction } from '../workflows/utils.js';

	/** isMobile: the small layout (the commands go under the message when there are several) */
	let { isMobile }: { isMobile: boolean } = $props();

	const { store } = getGamePageContext();

	let showMenu = $state(false);

	const selectAction = (action: AvailableActionDto) => {
		if (store.isSpectator) return;

		store.startWorkflow(fromAction(store.currentPlayer!.id, store.game, action, store));
		showMenu = false;
	};

	const useVerticalLayout = $derived(isMobile && store.availableCommands.length > 1);
	const isActivePlayer = $derived(!!store.currentPlayer && store.game.activePlayer?.id === store.currentPlayer.id);
	const showActionSelector = $derived(isActivePlayer && !store.activeWorkflow);
	const statusBarMessage = $derived(store.isExecutingAction ? 'Executing...' : store.statusMessage);
	const isIdle = $derived(!store.isExecutingAction);
</script>

<div
	class="flex h-full items-center justify-center gap-1 bg-white px-2 py-1 shadow-sm shadow-gray-500 md:gap-3 md:px-4 md:py-2"
	class:flex-col={useVerticalLayout}
>
	<div class="gaia-font flex-initial text-center text-xs text-gray-900 md:text-sm">{statusBarMessage}</div>
	{#if !store.isSpectator}
		{#if isIdle}
			<div class="flex shrink-0 gap-1 md:gap-3">
				{#each store.availableCommands as cmd (`${cmd.nextState}§${cmd.text}`)}
					<!-- every command looks the same, as on the old site; data-primary marks the one to confirm with -->
					<Button data-primary={cmd.isPrimary ? 'true' : undefined} onclick={() => store.handleCommand(cmd)}>{cmd.text}</Button>
				{/each}
			</div>
		{/if}
		{#if showActionSelector}
			<div class="relative ml-1 shrink-0 md:ml-3">
				<Button disabled={showMenu} onclick={() => (showMenu = true)}>Actions</Button>
			</div>
		{/if}

		<Dialog bind:open={showMenu} title="Actions" side="bottom">
			<ul class="bg-surface-item">
				{#each store.availableActions as action, index (action.type)}
					<li class:border-b={index < store.availableActions.length - 1} class="border-line">
						<button
							type="button"
							class="gaia-font min-h-12 w-full cursor-pointer px-4 py-2.5 text-left text-on-surface hover:bg-ion-dark/5"
							onclick={() => selectAction(action)}
						>
							{action.description}
						</button>
					</li>
				{/each}
			</ul>
			{#snippet footer()}
				<Button fill="clear" onclick={() => (showMenu = false)}>Close</Button>
			{/snippet}
		</Dialog>
	{/if}
</div>
