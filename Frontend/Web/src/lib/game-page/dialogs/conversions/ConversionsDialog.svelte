<script lang="ts" module>
	import { BrainstoneLocation, Conversion, Expansion, Race } from '#lib/dto/enums.js';
	import type { PlayerInGameDto, PlayerStateDto } from '#lib/dto/interfaces.js';

	const BRAINSTONE_POWER_VALUE = 3;
	const MAX_ORES_KNOWLEDGE = 15;
	const MAX_CREDITS = 30;

	const sizeAndPosition = (width: number, height: number, top: number, left: number) => `
		width: ${width}%;
		height: ${height}%;
		top: ${top}%;
		left: ${left}%;
	`;

	const ores = (playerState: PlayerStateDto) => playerState.resources.ores;
	const credits = (playerState: PlayerStateDto) => playerState.resources.credits;
	const knowledge = (playerState: PlayerStateDto) => playerState.resources.knowledge;
	const qic = (playerState: PlayerStateDto) => playerState.resources.qic;
	const brainstone = (playerState: PlayerStateDto) => playerState.resources.power.brainstone;
	const power1 = (playerState: PlayerStateDto) => playerState.resources.power.bowl1;
	const power2 = (playerState: PlayerStateDto) => playerState.resources.power.bowl2;
	const actualPower2 = (playerState: PlayerStateDto) =>
		power2(playerState) + Number(brainstone(playerState) === BrainstoneLocation.Bowl2);
	const power3 = (playerState: PlayerStateDto) => playerState.resources.power.bowl3;
	const actualPower3 = (playerState: PlayerStateDto) =>
		power3(playerState) + BRAINSTONE_POWER_VALUE * Number(brainstone(playerState) === BrainstoneLocation.Bowl3);
	const powerGaia = (playerState: PlayerStateDto) => playerState.resources.power.gaiaArea;
	const availableGaiaformersCount = (playerState: PlayerStateDto) => playerState.availableGaiaformers.filter((gf) => gf.available).length;
	const range = (playerState: PlayerStateDto) => playerState.navigationRange;
	const rangeBoost = (playerState: PlayerStateDto) => playerState.rangeBoost;

	const canBurn = (playerState: PlayerStateDto) => actualPower2(playerState) >= 2;
	const hasPlanetaryInstitute = (playerState: PlayerStateDto) => playerState.buildings.planetaryInstitute;
	const hasQicAcademy = (playerState: PlayerStateDto) => playerState.buildings.academyRight;
	const playerIs = (p: PlayerInGameDto, race: Race) => p.raceId === race;
	const isHadschHallasWithPlanetaryInstitute = (player: PlayerInGameDto) =>
		playerIs(player, Race.HadschHallas) && hasPlanetaryInstitute(player.state);
	const isNevlas = (player: PlayerInGameDto) => playerIs(player, Race.Nevlas);
	const isNevlasWithPlanetaryInstitute = (player: PlayerInGameDto) => isNevlas(player) && hasPlanetaryInstitute(player.state);
	const isGleensWithoutQicAcademy = (player: PlayerInGameDto) => playerIs(player, Race.Gleens) && !hasQicAcademy(player.state);
	const isTaklons = (player: PlayerInGameDto) => playerIs(player, Race.Taklons);
	const isTaklonsWithBrainstone = (player: PlayerInGameDto) => {
		if (!isTaklons(player)) {
			return false;
		}
		const brainstone_ = brainstone(player.state);
		return brainstone_! !== BrainstoneLocation.GaiaArea && brainstone_! !== BrainstoneLocation.Removed;
	};

	const equivalentPower3 = (player: PlayerInGameDto) => actualPower3(player.state) * (isNevlasWithPlanetaryInstitute(player) ? 2 : 1);

	interface PlayerWithConversions {
		player: PlayerInGameDto;
		conversions: Conversion[];
	}

	interface ActionType {
		type: Conversion | 'reset';
		data?: any;
	}

	const reducer = (state: PlayerWithConversions, action: ActionType): PlayerWithConversions => {
		const newState = structuredClone(state);
		const player = newState.player;
		const playerState = newState.player.state;
		const resources = newState.player.state.resources;
		const power = newState.player.state.resources.power;

		const spendPower = (amount: number) => {
			if (
				isTaklonsWithBrainstone(player) &&
				brainstone(playerState) === BrainstoneLocation.Bowl3 &&
				amount >= BRAINSTONE_POWER_VALUE
			) {
				const excess = amount - BRAINSTONE_POWER_VALUE;
				power.bowl3 -= excess;
				power.bowl1 += excess;
				power.brainstone = BrainstoneLocation.Bowl1;
			} else {
				power.bowl3 -= amount;
				power.bowl1 += amount;
			}
		};

		switch (action.type) {
			case 'reset':
				return { player: structuredClone(action.data! as PlayerInGameDto), conversions: [] };
			case Conversion.BurnPower:
				if (isTaklonsWithBrainstone(player) && brainstone(playerState) === BrainstoneLocation.Bowl2) {
					power.bowl2 -= 1;
					power.brainstone = BrainstoneLocation.Bowl3;
				} else {
					power.bowl2 -= 2;
					power.bowl3 += 1;
				}

				if (playerIs(player, Race.Itars)) {
					power.gaiaArea += 1;
				}
				break;
			case Conversion.BoostRange:
				resources.qic -= 1;
				playerState.rangeBoost = (playerState.rangeBoost ?? 0) + 2;
				break;
			case Conversion.QicToOre:
				resources.qic -= 1;
				resources.ores += 1;
				break;
			case Conversion.PowerToQic:
				resources.qic += 1;
				if (isNevlasWithPlanetaryInstitute(player)) {
					spendPower(2);
					newState.conversions.push(Conversion.Nevlas2PowerToQic);
					return newState;
				}
				spendPower(4);
				break;
			case Conversion.PowerToOre:
				resources.ores += 1;
				if (isNevlasWithPlanetaryInstitute(player)) {
					spendPower(2);
					resources.credits += 1;
					newState.conversions.push(Conversion.Nevlas2PowerToOreAndCredit);
					return newState;
				}
				spendPower(3);
				break;
			case Conversion.PowerToKnowledge:
				resources.knowledge += 1;
				if (isNevlasWithPlanetaryInstitute(player)) {
					spendPower(2);
					newState.conversions.push(Conversion.Nevlas2PowerToKnowledge);
					return newState;
				}
				spendPower(4);
				break;
			case Conversion.KnowledgeToCredit:
				resources.knowledge -= 1;
				resources.credits += 1;
				break;
			case Conversion.PowerToCredit:
				spendPower(1);
				if (isNevlasWithPlanetaryInstitute(player)) {
					resources.credits += 2;
					newState.conversions.push(Conversion.NevlasPowerTo2Credits);
					return newState;
				}
				resources.credits += 1;
				break;
			case Conversion.OreToCredit:
				resources.ores -= 1;
				resources.credits += 1;
				break;
			case Conversion.OreToPowerToken:
				resources.ores -= 1;
				if (isTaklons(player) && brainstone(playerState) === BrainstoneLocation.Removed) {
					power.brainstone = BrainstoneLocation.Bowl1;
				} else {
					power.bowl1 += 1;
				}
				break;
			case Conversion.NevlasPower3ToKnowledge:
				power.bowl3 -= 1;
				power.gaiaArea += 1;
				resources.knowledge += 1;
				break;
			case Conversion.Nevlas3PowerTo2Ores:
				power.bowl3 -= 3;
				power.bowl1 += 3;
				resources.ores += 2;
				break;
			case Conversion.HadschHallas4CreditsToQic:
				resources.credits -= 4;
				resources.qic += 1;
				break;
			case Conversion.HadschHallas4CreditsToKnowledge:
				resources.credits -= 4;
				resources.knowledge += 1;
				break;
			case Conversion.HadschHallas3CreditsToOre:
				resources.credits -= 3;
				resources.ores += 1;
				break;
			case Conversion.BalTaksGaiaformerToQic:
				const gfToSpend = playerState.availableGaiaformers.find((gf) => gf.available)!;
				gfToSpend.available = false;
				gfToSpend.spentInGaiaArea = true;
				resources.qic += 1;
				break;
			case Conversion.TaklonsBrainstoneToCredits:
				spendPower(BRAINSTONE_POWER_VALUE);
				resources.credits += 3;
				break;
			case Conversion.XenosOreToPowerTokenInAreaThree:
				resources.ores -= 1;
				power.bowl3 += 1;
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
	import { PassTurn, PerformConversionsOrPassTurnWorkflow } from '../../workflows/rounds-phase/perform-conversions-or-pass.workflow.js';
	import { CommonWorkflowStates } from '../../workflows/types.js';

	let { currentPlayer }: { currentPlayer: PlayerInGameDto } = $props();

	const { store } = getGamePageContext();
	// the workflow that opened the dialog, and the player as they were then
	const activeWorkflow = untrack(() => store.activeWorkflow);
	const initialPlayer = untrack(() => $state.snapshot(currentPlayer));
	const isFinalConversions = activeWorkflow instanceof PerformConversionsOrPassTurnWorkflow;

	let conversionsState = $state.raw<PlayerWithConversions>({ player: structuredClone(initialPlayer), conversions: [] });
	const dispatch = (action: ActionType) => {
		conversionsState = reducer(conversionsState, action);
	};

	const reset = () => {
		dispatch({ type: 'reset', data: initialPlayer });
	};

	const cancel = (pass: boolean) => () => {
		const nextState = isFinalConversions && pass ? PassTurn : CommonWorkflowStates.CANCEL;
		const action = activeWorkflow?.handleCommand({ nextState });
		if (action) void store.executePlayerAction(action);
	};

	const convert = () => {
		const action = activeWorkflow?.handleCommand({
			nextState: CommonWorkflowStates.PERFORM_CONVERSION,
			data: conversionsState.conversions
		})!;
		void store.executePlayerAction(action);
	};

	const player = $derived(conversionsState.player);
	const playerState = $derived(player.state);
	// The Xenos' free action of The Lost Fleet (LF p.11)
	const hasXenosExchange = $derived(store.game.expansion === Expansion.LostFleet && playerIs(player, Race.Xenos));
</script>

<Dialog open title="Conversions" size="large" dismissible={false}>
	<div class="flex-auto">
		<div class="grid grid-cols-4 gap-2 p-1 md:p-3">
			<div class="col-span-2 md:col-span-1">
				<div class="relative">
					<img class="w-full object-contain" src={assetUrl('Conversions.webp')} alt="" />
					<ClickableRectangle
						style={sizeAndPosition(14, 6.35, 15, 53)}
						active={qic(playerState) > 0}
						onclick={() => dispatch({ type: Conversion.BoostRange })}
					/>
					<ClickableRectangle
						style={sizeAndPosition(14, 6.35, 30, 53)}
						active={qic(playerState) > 0}
						onclick={() => dispatch({ type: Conversion.QicToOre })}
					/>
					<ClickableRectangle
						style={sizeAndPosition(14, 6.35, 55, 53)}
						active={knowledge(playerState) > 0}
						onclick={() => dispatch({ type: Conversion.KnowledgeToCredit })}
					/>
					<ClickableRectangle
						style={sizeAndPosition(16, 5.9, 23, 34)}
						active={equivalentPower3(player) >= 4 && !isGleensWithoutQicAcademy(player)}
						onclick={() => dispatch({ type: Conversion.PowerToQic })}
					/>
					<ClickableRectangle
						style={sizeAndPosition(16, 5.9, 37.5, 34)}
						active={equivalentPower3(player) >= 3}
						onclick={() => dispatch({ type: Conversion.PowerToOre })}
					/>
					<ClickableRectangle
						style={sizeAndPosition(16, 5.9, 48, 34)}
						active={equivalentPower3(player) >= 4}
						onclick={() => dispatch({ type: Conversion.PowerToKnowledge })}
					/>
					<ClickableRectangle
						style={sizeAndPosition(16, 5.9, 62, 34)}
						active={equivalentPower3(player) > 0 &&
							!(equivalentPower3(player) === 3 && brainstone(playerState) === BrainstoneLocation.Bowl3)}
						onclick={() => dispatch({ type: Conversion.PowerToCredit })}
					/>
					<ClickableRectangle
						style={sizeAndPosition(16, 5.9, 70.5, 34)}
						active={ores(playerState) > 0}
						onclick={() => dispatch({ type: Conversion.OreToCredit })}
					/>
					<ClickableRectangle
						style={sizeAndPosition(16, 5.9, 84.5, 34)}
						active={ores(playerState) > 0}
						onclick={() => dispatch({ type: Conversion.OreToPowerToken })}
					/>
				</div>
			</div>
			<div class="col-span-2 md:col-span-1 overflow-x-hidden overflow-y-auto">
				<p class="gaia-font text-center">Other</p>
				<Button expand class="mt-1" disabled={!canBurn(playerState)} onclick={() => dispatch({ type: Conversion.BurnPower })}>
					Burn 1 Power
				</Button>
				{#if isNevlas(player)}
					<Button
						expand
						class="mt-1"
						disabled={power3(playerState) <= 0}
						onclick={() => dispatch({ type: Conversion.NevlasPower3ToKnowledge })}
					>
						{'Bowl 3 -> Knowledge'}
					</Button>
				{/if}
				{#if isNevlasWithPlanetaryInstitute(player)}
					<Button
						expand
						class="mt-1"
						disabled={equivalentPower3(player) < 6}
						onclick={() => dispatch({ type: Conversion.Nevlas3PowerTo2Ores })}
					>
						{'3 Power -> 2 Ores'}
					</Button>
				{/if}
				{#if isHadschHallasWithPlanetaryInstitute(player)}
					<Button
						expand
						class="mt-1"
						disabled={credits(playerState) < 4}
						onclick={() => dispatch({ type: Conversion.HadschHallas4CreditsToQic })}
					>
						{'4 Credits -> Qic'}
					</Button>
					<Button
						expand
						class="mt-1"
						disabled={credits(playerState) < 4}
						onclick={() => dispatch({ type: Conversion.HadschHallas4CreditsToKnowledge })}
					>
						{'4 Credits -> Knowledge'}
					</Button>
					<Button
						expand
						class="mt-1"
						disabled={credits(playerState) < 3}
						onclick={() => dispatch({ type: Conversion.HadschHallas3CreditsToOre })}
					>
						{'3 Credits -> Ore'}
					</Button>
				{/if}
				{#if playerIs(player, Race.BalTaks)}
					<Button
						expand
						class="mt-1"
						disabled={availableGaiaformersCount(playerState) === 0}
						onclick={() => dispatch({ type: Conversion.BalTaksGaiaformerToQic })}
					>
						{'Gaiaformer -> Qic'}
					</Button>
				{/if}
				{#if playerIs(player, Race.Taklons)}
					<Button
						expand
						class="mt-1"
						disabled={brainstone(playerState) !== BrainstoneLocation.Bowl3}
						onclick={() => dispatch({ type: Conversion.TaklonsBrainstoneToCredits })}
					>
						{'Brainstone -> 3 Credits'}
					</Button>
				{/if}
				{#if hasXenosExchange}
					<Button
						expand
						class="mt-1"
						data-conversion="xenos-power"
						disabled={ores(playerState) <= 0}
						onclick={() => dispatch({ type: Conversion.XenosOreToPowerTokenInAreaThree })}
					>
						{'Ore -> Power in area III'}
					</Button>
				{/if}
			</div>
			<div class="col-span-4 md:col-span-2">
				<div class="flex flex-col items-stretch h-full">
					<div class="player-data">
						<h6 class="gaia-font text-center">Resources</h6>
						<div class="row">
							<div class="resource-indicator" class:maxed-out={ores(playerState) === MAX_ORES_KNOWLEDGE}>
								<ResourceToken type="Ores" />
								<span class="gaia-font">{ores(playerState)}</span>
							</div>
							<div class="resource-indicator" class:maxed-out={credits(playerState) === MAX_CREDITS}>
								<ResourceToken type="Credits" />
								<span class="gaia-font">{credits(playerState)}</span>
							</div>
							<div class="resource-indicator" class:maxed-out={knowledge(playerState) === MAX_ORES_KNOWLEDGE}>
								<ResourceToken type="Knowledge" />
								<span class="gaia-font">{knowledge(playerState)}</span>
							</div>
							<div class="resource-indicator">
								<ResourceToken type="Qic" />
								<span class="gaia-font">{qic(playerState)}</span>
							</div>
						</div>
						<h6 class="gaia-font text-center">Power Bowls</h6>
						<div class="row">
							<div class="resource-indicator" class:maxed-out={ores(playerState) === MAX_ORES_KNOWLEDGE}>
								<ResourceToken type="Power" />
								<span class="gaia-font"
									>{`${power1(playerState)}${brainstone(playerState) === BrainstoneLocation.Bowl1 ? ' (B)' : ''}`}</span
								>
							</div>
							<div class="resource-indicator" class:maxed-out={credits(playerState) === MAX_CREDITS}>
								<ResourceToken type="Power" />
								<span class="gaia-font"
									>{`${power2(playerState)}${brainstone(playerState) === BrainstoneLocation.Bowl1 ? ' (B)' : ''}`}</span
								>
							</div>
							<div class="resource-indicator" class:maxed-out={knowledge(playerState) === MAX_ORES_KNOWLEDGE}>
								<ResourceToken type="Power" />
								<span class="gaia-font"
									>{`${power3(playerState)}${brainstone(playerState) === BrainstoneLocation.Bowl1 ? ' (B)' : ''}`}</span
								>
							</div>
							<div class="resource-indicator">
								<ResourceToken type="Power" />
								<span class="gaia-font"
									>{`${powerGaia(playerState)}${brainstone(playerState) === BrainstoneLocation.Bowl1 ? ' (B)' : ''}`}</span
								>
							</div>
						</div>
						<h6 class="gaia-font text-center">Skills</h6>
						<div class="row justify-around">
							<div class="resource-indicator" class:maxed-out={ores(playerState) === MAX_ORES_KNOWLEDGE}>
								<ResourceToken type="Navigation" />
								<span class="gaia-font"
									>{`${range(playerState)}${rangeBoost(playerState) ? ` +(${rangeBoost(playerState)})` : ''}`}</span
								>
							</div>
							<div class="resource-indicator" class:maxed-out={credits(playerState) === MAX_CREDITS}>
								<ResourceToken type="Gaiaformation" scale={2} />
								<span class="gaia-font">{availableGaiaformersCount(playerState)}</span>
							</div>
						</div>
					</div>
				</div>
			</div>
		</div>
	</div>
	{#snippet footer()}
		{#if isFinalConversions}
			<Button fill="clear" onclick={cancel(true)}>Pass</Button>
		{/if}
		<Button fill="clear" onclick={cancel(false)}>Cancel</Button>
		<Button fill="clear" color="danger" onclick={reset}>Reset</Button>
		<Button disabled={store.isExecutingAction || conversionsState.conversions.length === 0} onclick={convert}>Confirm</Button>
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
