<script lang="ts" module>
	import { Conversion } from '#lib/dto/enums.js';
	import type { PlayerInGameDto, ResourcesDto } from '#lib/dto/interfaces.js';

	const MAX_ORES_KNOWLEDGE = 15;
	const MAX_CREDITS = 30;

	const sizeAndPosition = (width: number, height: number, top: number, left: number) => `
		width: ${width}%;
		height: ${height}%;
		top: ${top}%;
		left: ${left}%;
	`;

	const ores = (resources: ResourcesDto) => resources.ores;
	const credits = (resources: ResourcesDto) => resources.credits;
	const knowledge = (resources: ResourcesDto) => resources.knowledge;
	const qic = (resources: ResourcesDto) => resources.qic;

	interface PlayerWithConversions {
		resources: ResourcesDto;
		remainingPower: number;
		conversions: Conversion[];
	}

	interface ActionType {
		type: Conversion | 'reset';
		data?: any;
	}

	const reducer = (state: PlayerWithConversions, action: ActionType): PlayerWithConversions => {
		const newState = structuredClone(state);
		const resources = newState.resources;

		const spendPower = (amount: number) => {
			newState.remainingPower -= amount;
		};

		switch (action.type) {
			case 'reset':
				return {
					resources: structuredClone(action.data.resources as ResourcesDto),
					remainingPower: action.data.remainingPower,
					conversions: []
				};
			case Conversion.PowerToQic:
				resources.qic += 1;
				spendPower(4);
				break;
			case Conversion.PowerToOre:
				resources.ores += 1;
				spendPower(3);
				break;
			case Conversion.PowerToKnowledge:
				resources.knowledge += 1;
				spendPower(4);
				break;
			case Conversion.PowerToCredit:
				spendPower(1);
				resources.credits += 1;
				break;
			default:
				throw new Error(`Action ${action} not implemented.`);
		}
		newState.conversions.push(action.type);
		return newState;
	};
</script>

<script lang="ts">
	import { untrack } from 'svelte';
	import ClickableRectangle from '#lib/components/ClickableRectangle.svelte';
	import Button from '#lib/ui/Button.svelte';
	import Dialog from '#lib/ui/Dialog.svelte';
	import { assetUrl } from '#lib/utils/miscellanea.js';
	import ResourceToken from '../../game-board/ResourceToken.svelte';
	import { getGamePageContext } from '../../GamePage.context.js';
	import { TerransDecideIncomeWorkflow } from '../../workflows/rounds-phase/terrans-decide-income.workflow.js';
	import { CommonWorkflowStates } from '../../workflows/types.js';

	let { currentPlayer }: { currentPlayer: PlayerInGameDto } = $props();

	const { store } = getGamePageContext();
	// the workflow that opened the dialog, and the resources as they were then
	const activeWorkflow = untrack(() => store.activeWorkflow);
	const initialResources = untrack(() => $state.snapshot(currentPlayer.state.resources));
	const powerToConvert = activeWorkflow instanceof TerransDecideIncomeWorkflow ? activeWorkflow.powerToConvert : 0;

	let isPerformingConversion = $state(false);
	let conversionsState = $state.raw<PlayerWithConversions>({
		resources: structuredClone(initialResources),
		remainingPower: powerToConvert,
		conversions: []
	});
	const dispatch = (action: ActionType) => {
		conversionsState = reducer(conversionsState, action);
	};

	const reset = () => {
		dispatch({ type: 'reset', data: { resources: initialResources, remainingPower: powerToConvert } });
	};

	const closeDialog = () => {
		activeWorkflow?.handleCommand({ nextState: CommonWorkflowStates.CANCEL });
	};

	const convert = () => {
		const action = activeWorkflow!.handleCommand({
			nextState: CommonWorkflowStates.PERFORM_CONVERSION,
			data: conversionsState.conversions
		})!;
		void store.executePlayerAction(action);
		isPerformingConversion = true;
	};

	const resources = $derived(conversionsState.resources);
	const remainingPower = $derived(conversionsState.remainingPower);
</script>

<Dialog open title="Convert power from Bowl 2" size="large" dismissible={false}>
	<div class="flex-auto">
		<div class="grid grid-cols-2 gap-2 p-1 md:p-3">
			<div class="col-span-2 md:col-span-1">
				<div class="relative">
					<img class="w-full object-contain" src={assetUrl('TerransConversions.webp')} alt="" />
					<ClickableRectangle
						style={sizeAndPosition(16, 16, 11, 60)}
						active={remainingPower >= 4}
						onclick={() => dispatch({ type: Conversion.PowerToQic })}
					/>
					<ClickableRectangle
						style={sizeAndPosition(16, 16, 34, 60)}
						active={ores(resources) < MAX_ORES_KNOWLEDGE && remainingPower >= 3}
						onclick={() => dispatch({ type: Conversion.PowerToOre })}
					/>
					<ClickableRectangle
						style={sizeAndPosition(16, 16, 55, 60)}
						active={knowledge(resources) < MAX_ORES_KNOWLEDGE && remainingPower >= 4}
						onclick={() => dispatch({ type: Conversion.PowerToKnowledge })}
					/>
					<ClickableRectangle
						style={sizeAndPosition(16, 16, 76, 60)}
						active={credits(resources) < MAX_CREDITS && remainingPower >= 1}
						onclick={() => dispatch({ type: Conversion.PowerToCredit })}
					/>
				</div>
			</div>
			<div class="col-span-2 md:col-span-1">
				<div class="flex flex-col items-stretch h-full">
					<div class="player-data">
						<h6 class="gaia-font text-center">Remaining Power</h6>
						<div class="row mb-1">
							<div class="resource-indicator">
								<ResourceToken type="Power" />
								<span class="gaia-font">{remainingPower}</span>
							</div>
						</div>
						<h6 class="gaia-font text-center">Resources</h6>
						<div class="row">
							<div class="resource-indicator" class:maxed-out={ores(resources) === MAX_ORES_KNOWLEDGE}>
								<ResourceToken type="Ores" />
								<span class="gaia-font">{ores(resources)}</span>
							</div>
							<div class="resource-indicator" class:maxed-out={credits(resources) === MAX_CREDITS}>
								<ResourceToken type="Credits" />
								<span class="gaia-font">{credits(resources)}</span>
							</div>
							<div class="resource-indicator" class:maxed-out={knowledge(resources) === MAX_ORES_KNOWLEDGE}>
								<ResourceToken type="Knowledge" />
								<span class="gaia-font">{knowledge(resources)}</span>
							</div>
							<div class="resource-indicator">
								<ResourceToken type="Qic" />
								<span class="gaia-font">{qic(resources)}</span>
							</div>
						</div>
					</div>
				</div>
			</div>
		</div>
	</div>
	{#snippet footer()}
		<Button fill="clear" color="danger" onclick={reset}>Reset</Button>
		<Button fill="clear" onclick={closeDialog}>Close</Button>
		<Button disabled={isPerformingConversion || conversionsState.conversions.length === 0} onclick={convert}>Confirm</Button>
	{/snippet}
</Dialog>

<style>
	.player-data {
		padding: 4px 8px;
		background-color: white;
		color: black;
	}

	.player-data .row {
		display: flex;
		align-items: center;
		justify-content: space-between;
		height: 30px;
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
	}

	.player-data .maxed-out > span {
		color: rgb(210, 19, 24);
	}
</style>
