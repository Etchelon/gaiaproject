<script lang="ts">
	import type { AvailableActionDto } from '#lib/dto/interfaces.js';
	import Button from '#lib/ui/Button.svelte';
	import Dialog from '#lib/ui/Dialog.svelte';
	import { getGamePageContext } from '../GamePage.context.js';
	import type { Command } from '../workflows/types.js';
	import { fromAction } from '../workflows/utils.js';
	import MoveLine from '../logs/MoveLine.svelte';

	/** isMobile: the small layout (the commands go under the message when there are several) */
	let { isMobile }: { isMobile: boolean } = $props();

	const { store } = getGamePageContext();

	let showMenu = $state(false);

	// A command that disappears under the mouse (a click removes its button) gets no pointerleave: end its hover here.
	let hoveredCommand: Command | null = null;
	const commandKey = (cmd: Command) => `${cmd.nextState}§${cmd.text}`;
	const hoverCommand = (cmd: Command | null) => {
		hoveredCommand = cmd;
		store.commandHovered(cmd);
	};
	$effect(() => {
		const commands = store.availableCommands;
		if (hoveredCommand && (isAnnouncing || !commands.some((c) => commandKey(c) === commandKey(hoveredCommand!)))) hoverCommand(null);
	});

	const selectAction = (action: AvailableActionDto) => {
		if (store.isSpectator) return;

		store.startWorkflow(fromAction(store.currentPlayer!.id, store.game, action, store));
		showMenu = false;
	};

	const useVerticalLayout = $derived(isMobile && store.availableCommands.length > 1);
	const isActivePlayer = $derived(!!store.currentPlayer && store.game.activePlayer?.id === store.currentPlayer.id);
	const isAnnouncing = $derived(!!store.announcement && !store.isExecutingAction && !store.isCheckingFederation);
	// No button shows while a move is announced: they belong to the prompt that follows it, and the announcement's width varies, so they would jump when it ends
	const showActionSelector = $derived(isActivePlayer && !store.activeWorkflow && !isAnnouncing);
	const statusBarMessage = $derived(
		store.isExecutingAction ? 'Executing...' : store.isCheckingFederation ? 'Checking...' : store.statusMessage
	);
	const isIdle = $derived(!store.isExecutingAction && !store.isCheckingFederation);
</script>

<div
	class="flex h-full items-center justify-center gap-1 border-b border-rule bg-hull px-2 py-1 md:gap-3 md:px-4 md:py-2"
	class:flex-col={useVerticalLayout}
>
	<!-- on one row the message takes what the commands leave (between a narrow column and its one-line width), so it gives way first; only then do the commands wrap onto a second row -->
	<div class="gaia-font text-center text-xs text-starlight md:text-sm {useVerticalLayout ? 'flex-initial' : 'max-w-max min-w-36 flex-1'}">
		{#if isAnnouncing && store.announcement}
			<MoveLine entry={store.announcement} short />
		{:else}
			{statusBarMessage}
		{/if}
	</div>
	{#if !store.isSpectator}
		{#if isIdle && !isAnnouncing}
			<div class="flex min-w-0 flex-wrap justify-center gap-1 md:gap-x-2 md:gap-y-1">
				{#each store.availableCommands as cmd (`${cmd.nextState}§${cmd.text}`)}
					<!-- every command looks the same, as on the old site; data-primary marks the one to confirm with -->
					<Button
						data-primary={cmd.isPrimary ? 'true' : undefined}
						disabled={cmd.disabled}
						onclick={() => store.handleCommand(cmd)}
						onpointerenter={(e: PointerEvent) => e.pointerType === 'mouse' && hoverCommand(cmd)}
						onpointerleave={(e: PointerEvent) => e.pointerType === 'mouse' && hoverCommand(null)}
					>
						{#if cmd.color}
							<svg class="mr-1 inline-block align-middle" width="14" height="14" viewBox="0 0 14 14" aria-hidden="true">
								<circle cx="7" cy="7" r="6" style:fill={cmd.color} stroke="white" stroke-width="1" />
							</svg>
						{/if}
						{isMobile ? (cmd.shortText ?? cmd.text) : cmd.text}
					</Button>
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
