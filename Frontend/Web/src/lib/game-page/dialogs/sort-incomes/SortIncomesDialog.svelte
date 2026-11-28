<script lang="ts" module>
	import { BrainstoneLocation, Race, SortableIncomeType } from '#lib/dto/enums.js';
	import type { PlayerInGameDto, PlayerStateDto, SortableIncomeDto } from '#lib/dto/interfaces.js';
	import type { Nullable } from '#lib/utils/miscellanea.js';

	const brainstone = (playerState: PlayerStateDto) => playerState.resources.power.brainstone;
	const power1 = (playerState: PlayerStateDto) => playerState.resources.power.bowl1;
	const power2 = (playerState: PlayerStateDto) => playerState.resources.power.bowl2;
	const power3 = (playerState: PlayerStateDto) => playerState.resources.power.bowl3;
	const powerGaia = (playerState: PlayerStateDto) => playerState.resources.power.gaiaArea;

	const gainPower = (player: PlayerInGameDto, amount: number) => {
		const playerState = player.state;
		let brainstone_ = brainstone(playerState);
		const involvesBrainstone =
			player.raceId === Race.Taklons && (brainstone_ === BrainstoneLocation.Bowl1 || brainstone_ === BrainstoneLocation.Bowl2);

		if (involvesBrainstone) {
			if (brainstone_ === BrainstoneLocation.Bowl1) {
				amount -= 1;
				brainstone_ = BrainstoneLocation.Bowl2;
			}
		}
		if (amount === 0) {
			return;
		}

		let power1_ = power1(playerState);
		let power2_ = power2(playerState);
		let power3_ = power3(playerState);

		const setPowerValues = (p1: number, p2: number, p3: number, b: Nullable<BrainstoneLocation>) => {
			playerState.resources.power.bowl1 = p1;
			playerState.resources.power.bowl2 = p2;
			playerState.resources.power.bowl3 = p3;
			playerState.resources.power.brainstone = b;
		};

		if (power1_ > 0) {
			if (amount <= power1_) {
				power1_ -= amount;
				power2_ += amount;
				setPowerValues(power1_, power2_, power3_, brainstone_);
				return;
			} else {
				power2_ += power1_;
				amount -= power1_;
				power1_ = 0;
			}
		}
		if (amount === 0) {
			setPowerValues(power1_, power2_, power3_, brainstone_);
			return;
		}

		if (involvesBrainstone) {
			amount -= 1;
			brainstone_ = BrainstoneLocation.Bowl3;
		}
		if (amount === 0) {
			setPowerValues(power1_, power2_, power3_, brainstone_);
			return;
		}

		if (power2_ > 0) {
			if (amount <= power2_) {
				power2_ -= amount;
				power3_ += amount;
				setPowerValues(power1_, power2_, power3_, brainstone_);
				return;
			} else {
				power3_ += power2_;
				power2_ = 0;
			}
		}

		setPowerValues(power1_, power2_, power3_, brainstone_);
	};

	interface SortingState {
		player: PlayerInGameDto;
		allIncomes: SortableIncomeDto[];
		sortedIncomes: SortableIncomeDto[];
	}

	interface ActionType {
		type: 'push' | 'reset';
		data?: any;
	}

	const reducer = (state: SortingState, action: ActionType): SortingState => {
		const newState = structuredClone(state);
		const player = newState.player;

		switch (action.type) {
			case 'reset':
				return { player: structuredClone(action.data.player), allIncomes: structuredClone(action.data.allIncomes), sortedIncomes: [] };
			case 'push':
				const income = action.data as SortableIncomeDto;
				newState.sortedIncomes.push(income);
				switch (income.type) {
					case SortableIncomeType.Power:
						gainPower(player, income.amount);
						break;
					case SortableIncomeType.PowerToken:
						let amountToGain = income.amount;
						const involvesBrainstone =
							player.raceId === Race.Taklons && brainstone(player.state) === BrainstoneLocation.Removed;
						if (involvesBrainstone) {
							amountToGain -= 1;
							player.state.resources.power.brainstone = BrainstoneLocation.Bowl1;
						}
						player.state.resources.power.bowl1 += amountToGain;
						break;
					default:
						throw new Error('Impossible.');
				}
				return newState;
			default:
				throw new Error(`Action ${action.type} not implemented.`);
		}
	};
</script>

<script lang="ts">
	import { untrack } from 'svelte';
	import Button from '#lib/ui/Button.svelte';
	import Dialog from '#lib/ui/Dialog.svelte';
	import ResourceToken from '../../game-board/ResourceToken.svelte';
	import { getGamePageContext } from '../../GamePage.context.js';
	import { SortIncomesWorkflow } from '../../workflows/rounds-phase/sort-incomes.workflow.js';
	import { CommonWorkflowStates } from '../../workflows/types.js';

	let { currentPlayer }: { currentPlayer: PlayerInGameDto } = $props();

	const { store } = getGamePageContext();
	// the workflow that opened the dialog, and the player as they were then
	const activeWorkflow = untrack(() => store.activeWorkflow);
	const initialPlayer = untrack(() => $state.snapshot(currentPlayer));
	const unsortedIncomes = activeWorkflow instanceof SortIncomesWorkflow ? activeWorkflow.unsortedIncomes : [];

	let isExecuting = $state(false);
	let sortingState = $state.raw<SortingState>({
		player: structuredClone(initialPlayer),
		allIncomes: structuredClone(unsortedIncomes),
		sortedIncomes: []
	});
	const dispatch = (action: ActionType) => {
		sortingState = reducer(sortingState, action);
	};

	const reset = () => {
		dispatch({ type: 'reset', data: { player: initialPlayer, allIncomes: unsortedIncomes } });
	};

	const sort = () => {
		const action = activeWorkflow?.handleCommand({
			nextState: CommonWorkflowStates.PERFORM_ACTION,
			data: sortedIncomes.map((si) => si.id)
		})!;
		void store.executePlayerAction(action);
		isExecuting = true;
	};

	const allIncomes = $derived(sortingState.allIncomes);
	const playerState = $derived(sortingState.player.state);
	const sortedIncomes = $derived(sortingState.sortedIncomes);
</script>

<Dialog open title="Sort power incomes" size="large" dismissible={false}>
	<div class="flex-auto">
		<div class="grid grid-cols-3 gap-2 p-1 md:p-3">
			<div class="col-span-3 md:col-span-1">
				<div class="h-full overflow-x-hidden overflow-y-auto">
					<h6 class="gaia-font text-center">Incomes to sort</h6>
					{#each allIncomes as income, index (index)}
						<Button
							expand
							class="mt-1"
							disabled={sortedIncomes.some((si) => si.id === income.id)}
							onclick={() => dispatch({ type: 'push', data: income })}
						>
							<span class="gaia-font">{income.description}</span>
						</Button>
					{/each}
				</div>
			</div>
			<div class="col-span-3 md:col-span-2">
				<div class="flex flex-col items-stretch h-full pt-1">
					<div class="player-data">
						<h6 class="gaia-font text-center">Power Bowls</h6>
						<div class="flex flex-wrap items-start justify-between mt-1">
							<div class="resource flex flex-col items-center">
								<p class="gaia-font">Bowl 1</p>
								<div class="resource-indicator">
									<ResourceToken type="Power" />
									<span class="gaia-font"
										>{`${power1(playerState)}${brainstone(playerState) === BrainstoneLocation.Bowl1 ? ' (B)' : ''}`}</span
									>
								</div>
							</div>
							<div class="resource flex flex-col items-center">
								<p class="gaia-font">Bowl 2</p>
								<div class="resource-indicator">
									<ResourceToken type="Power" />
									<span class="gaia-font"
										>{`${power2(playerState)}${brainstone(playerState) === BrainstoneLocation.Bowl2 ? ' (B)' : ''}`}</span
									>
								</div>
							</div>
							<div class="resource flex flex-col items-center">
								<p class="gaia-font">Bowl 3</p>
								<div class="resource-indicator">
									<ResourceToken type="Power" />
									<span class="gaia-font"
										>{`${power3(playerState)}${brainstone(playerState) === BrainstoneLocation.Bowl3 ? ' (B)' : ''}`}</span
									>
								</div>
							</div>
							<div class="resource flex flex-col items-center">
								<p class="gaia-font">Gaia</p>
								<div class="resource-indicator">
									<ResourceToken type="Power" />
									<span class="gaia-font"
										>{`${powerGaia(playerState)}${
											brainstone(playerState) === BrainstoneLocation.GaiaArea ? ' (B)' : ''
										}`}</span
									>
								</div>
							</div>
						</div>
					</div>
				</div>
			</div>
		</div>
	</div>
	{#snippet footer()}
		<Button fill="clear" color="danger" onclick={reset}>Reset</Button>
		<Button disabled={isExecuting || allIncomes.length !== sortedIncomes.length} onclick={sort}>Confirm</Button>
	{/snippet}
</Dialog>

<style>
	.player-data {
		padding: 4px 8px;
		background-color: white;
		color: black;
	}

	.player-data .resource {
		min-width: 100px;
	}

	.player-data .resource-indicator {
		display: flex;
		align-items: center;
	}

	.player-data .resource-indicator > :global(img),
	.player-data .resource-indicator > :global(.building) {
		width: 35px;
		margin-right: 4px;
	}

	.player-data .resource-indicator > span {
		font-size: 0.9rem;
	}</style>
