<script lang="ts">
	import { untrack } from 'svelte';
	import type { Race } from '#lib/dto/enums.js';
	import Button from '#lib/ui/Button.svelte';
	import Dialog from '#lib/ui/Dialog.svelte';
	import { getRaceName } from '#lib/utils/race-utils.js';
	import { getGamePageContext } from '../../GamePage.context.js';
	import { BidForRaceWorkflow, type CurrentAuction } from '../../workflows/setup-phase/bid-for-race.workflow.js';
	import { CommonWorkflowStates } from '../../workflows/types.js';
	import TerraformingBoard from '../../game-board/terraforming-board/TerraformingBoard.svelte';
	import RaceBoard from '../RaceBoard.svelte';
	import AuctionedRace from './AuctionedRace.svelte';

	const { store } = getGamePageContext();
	// the workflow that opened the dialog
	const workflow = untrack(() => store.activeWorkflow);
	const auctions = workflow instanceof BidForRaceWorkflow ? workflow.auctionState.auctionedRaces : [];

	let currentAuction = $state<CurrentAuction>({ race: null, bid: null });

	const selectedRace = $derived(currentAuction.race);
	const currentBid = $derived(currentAuction.bid);
	const ongoingAuctionForSelectedRace = $derived(auctions.find((o) => o.race === selectedRace));
	const isOngoingAuction = $derived(ongoingAuctionForSelectedRace?.points !== null);
	const minimumBidForSelectedRace = $derived(ongoingAuctionForSelectedRace ? ongoingAuctionForSelectedRace.points! + 1 : 0);
	const isLastRace = $derived(selectedRace !== null && auctions.filter((o) => o.race !== selectedRace).every((o) => o.points !== null));
	const canBid0Points = $derived(isLastRace || !isOngoingAuction);

	const bid = (variation: number) => {
		currentAuction = { race: currentAuction.race!, bid: Math.max(minimumBidForSelectedRace, currentAuction.bid! + variation) };
	};
	const select = (race: Race) => {
		const auctionForSelectedRace = auctions.find((o) => o.race === race)!;
		const minimumBid = auctionForSelectedRace.points !== null ? auctionForSelectedRace.points + 1 : 0;
		currentAuction = { race, bid: minimumBid };
	};

	const closeDialog = () => {
		workflow?.handleCommand({ nextState: CommonWorkflowStates.CANCEL });
	};
	const doBid = () => {
		const action = workflow?.handleCommand({ nextState: CommonWorkflowStates.PERFORM_ACTION, data: $state.snapshot(currentAuction) })!;
		void store.executePlayerAction(action);
	};
</script>

<Dialog open title="Select a race" size="large" dismissible={false}>
	<!-- players choose their factions with the terraforming board in view (LF p.8): a narrow column beside the races, under them on a phone -->
	<div class="flex flex-auto flex-col gap-2 p-1 md:flex-row md:p-2">
		<div class="min-w-0 flex-auto">
			<div class="race-list flex w-full overflow-x-auto overflow-y-hidden">
				{#each auctions as auction (auction.race)}
					<AuctionedRace {auction} selected={auction.race === selectedRace} onSelected={select} />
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
			{#if selectedRace !== null}
				<div class="mb-2 flex justify-center">
					{#if canBid0Points}
						<h6 class="gaia-font">Play {getRaceName(selectedRace)} for 0 VP</h6>
					{:else}
						<Button disabled={currentBid === minimumBidForSelectedRace} onclick={() => bid(-1)}>-1</Button>
						<h6 class="gaia-font mx-2 pt-1">Bid {currentBid} VP for {getRaceName(selectedRace)}</h6>
						<Button onclick={() => bid(1)}>+1</Button>
					{/if}
				</div>
			{/if}
		</div>
		{#if store.game.boardState.terraformingRow}
			<div class="w-32 shrink-0 self-center md:self-start">
				<TerraformingBoard row={store.game.boardState.terraformingRow} />
			</div>
		{/if}
	</div>
	{#snippet footer()}
		<Button fill="clear" onclick={closeDialog}>Close</Button>
		<Button disabled={selectedRace === null || store.isExecutingAction} onclick={doBid}>Confirm</Button>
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
