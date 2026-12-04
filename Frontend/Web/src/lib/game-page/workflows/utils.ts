import { ActionType, GamePhase, PendingDecisionType } from '#lib/dto/enums.js';
import type { AvailableActionDto, GameStateDto, PendingDecisionDto } from '#lib/dto/interfaces.js';
import { localizeRoundBooster } from '#lib/utils/localization.js';
import { countActivatableActions } from '#lib/utils/miscellanea.js';
import type { GamePageStore } from '../store/GamePage.store.svelte.js';
import type { ActionWorkflow } from './action-workflow.base.svelte.js';
import { type AcceptOrDeclineLastStepDecisionDto, AcceptOrDeclineLastStepWorkflow } from './rounds-phase/accept-last-step.workflow.js';
import { type ChargePowerDecisionDto, ChargePowerWorkflow } from './rounds-phase/charge-power.workflow.js';
import { ChooseTechnologyTileWorkflow } from './rounds-phase/choose-technology-tile.workflow.js';
import { type ChooseTinkeringTileDecisionDto, ChooseTinkeringTileWorkflow } from './rounds-phase/choose-tinkering-tile.workflow.js';
import { ColonizePlanetWorkflow } from './rounds-phase/colonize-planet.workflow.js';
import { ConversionsWorkflow } from './rounds-phase/conversions.workflow.js';
import { ExamineArtifactWorkflow } from './rounds-phase/examine-artifact.workflow.js';
import { ExploreSpaceshipWorkflow } from './rounds-phase/explore-spaceship.workflow.js';
import { FormFederationWorkflow } from './rounds-phase/form-federation.workflow.js';
import { GenericActionWorkflow, tinkeringMessage } from './rounds-phase/generic-action.workflow.js';
import { ItarsBurnPowerForTechnologyTileWorkflow } from './rounds-phase/itars-burn-power-for-technology-tile.workflow.js';
import { PassWorkflow } from './rounds-phase/pass.workflow.js';
import { PerformConversionsOrPassTurnWorkflow } from './rounds-phase/perform-conversions-or-pass.workflow.js';
import { PlaceLostPlanetWorkflow } from './rounds-phase/place-lost-planet.workflow.js';
import { PlanetaryInstituteActionWorkflow } from './rounds-phase/planetary-institute-action.workflow.js';
import { PowerOrQicActionWorkflow } from './rounds-phase/power-or-qic-action.workflow.js';
import { RescoreFederationTokenWorkflow } from './rounds-phase/rescore-federation-token.workflow.js';
import { ResearchTechnologyWorkflow } from './rounds-phase/research-technology.workflow.js';
import { ShipActionWorkflow } from './rounds-phase/ship-action.workflow.js';
import { type SortIncomesDecisionDto, SortIncomesWorkflow } from './rounds-phase/sort-incomes.workflow.js';
import { StartGaiaProjectWorkflow } from './rounds-phase/start-gaia-project.workflow.js';
import { type TaklonsLeechDecisionDto, TaklonsLeechWorkflow } from './rounds-phase/taklons-leech.workflow.js';
import { type TerransDecideIncomeDecisionDto, TerransDecideIncomeWorkflow } from './rounds-phase/terrans-decide-income.workflow.js';
import { UpgradeExistingStructureWorkflow } from './rounds-phase/upgrade-existing-structure.workflow.js';
import { UseTechnologyTileWorkflow } from './rounds-phase/use-technology-tile.workflow.js';
import { AdjustSectorsWorkflow } from './setup-phase/adjust-sectors.workflow.js';
import { BidForRaceWorkflow } from './setup-phase/bid-for-race.workflow.js';
import { PlaceInitialStructureWorkflow } from './setup-phase/place-initial-structure.workflow.js';
import { SelectRaceWorkflow } from './setup-phase/select-race.workflow.js';
import { SelectStartingRoundBoosterWorkflow } from './setup-phase/select-starting-round-booster.workflow.js';

export function fromAction(playerId: string, game: GameStateDto, action: AvailableActionDto, vm: GamePageStore): ActionWorkflow {
	const isSetup = game.currentPhase === GamePhase.Setup;
	const workflow = isSetup ? fromSetupAction(game, action) : fromRoundsAction(playerId, game, action);
	workflow.setStore(vm);
	return workflow;
}

export function fromDecision(playerId: string, game: GameStateDto, decision: PendingDecisionDto): ActionWorkflow {
	const player = game.players.find((p) => p.id === playerId)!;
	switch (decision.type) {
		case PendingDecisionType.ChargePower:
			return new ChargePowerWorkflow(decision as ChargePowerDecisionDto);
		case PendingDecisionType.ChooseTechnologyTile:
			return new ChooseTechnologyTileWorkflow(
				decision.interactionState!,
				player,
				game.boardState.ships,
				game.boardState.extension?.advancedTile
			);
		case PendingDecisionType.FreeTechnologyStep:
			return new ResearchTechnologyWorkflow(decision.interactionState!, false);
		case PendingDecisionType.ItarsBurnPowerForTechnologyTile:
			return new ItarsBurnPowerForTechnologyTileWorkflow();
		case PendingDecisionType.PerformConversionOrPassTurn:
			return new PerformConversionsOrPassTurnWorkflow(null, false);
		case PendingDecisionType.PlaceLostPlanet:
			return new PlaceLostPlanetWorkflow(decision.interactionState!);
		case PendingDecisionType.SelectFederationTokenToScore:
			return new RescoreFederationTokenWorkflow(decision.interactionState!, false);
		case PendingDecisionType.SortIncomes:
			const sortIncomes = decision as SortIncomesDecisionDto;
			return new SortIncomesWorkflow(sortIncomes.powerIncomes, sortIncomes.powerTokenIncomes);
		case PendingDecisionType.TaklonsLeech:
			return new TaklonsLeechWorkflow(decision as TaklonsLeechDecisionDto);
		case PendingDecisionType.TerransDecideIncome:
			const terranConversions = decision as TerransDecideIncomeDecisionDto;
			return new TerransDecideIncomeWorkflow(terranConversions.power);
		case PendingDecisionType.AcceptOrDeclineLastStep:
			return new AcceptOrDeclineLastStepWorkflow(decision as AcceptOrDeclineLastStepDecisionDto);
		case PendingDecisionType.ChooseTinkeringTile:
			return new ChooseTinkeringTileWorkflow(decision as ChooseTinkeringTileDecisionDto);
		default:
			throw new Error(`Decision of type ${decision.type} not handled`);
	}
}

function fromSetupAction(game: GameStateDto, action: AvailableActionDto): ActionWorkflow {
	switch (action.type) {
		case ActionType.AdjustSectors:
			return new AdjustSectorsWorkflow(game.boardState.map);
		case ActionType.SelectRace:
			const thisRaceTurnOrder = game.players.filter((p) => p.raceId != null).length + 1;
			return new SelectRaceWorkflow(action.interactionState.availableRaces!, thisRaceTurnOrder, game.auctionState !== null);
		case ActionType.BidForRace:
			return new BidForRaceWorkflow(game.auctionState!);
		case ActionType.PlaceInitialStructure:
			return new PlaceInitialStructureWorkflow(action.interactionState);
		case ActionType.SelectStartingRoundBooster:
			return new SelectStartingRoundBoosterWorkflow(action.interactionState, false);
		default:
			throw new Error(`Workflow of type ${action.type} not yet implemented.`);
	}
}

function fromRoundsAction(playerId: string, game: GameStateDto, action: AvailableActionDto): ActionWorkflow {
	const player = game.players.find((p) => p.id === playerId)!;
	switch (action.type) {
		case ActionType.ColonizePlanet:
			return new ColonizePlanetWorkflow(action.interactionState, game);
		case ActionType.UpgradeExistingStructure:
			return new UpgradeExistingStructureWorkflow(action.interactionState, game, player);
		case ActionType.ResearchTechnology:
			return new ResearchTechnologyWorkflow(action.interactionState, true);
		case ActionType.Pass:
			const activePlayer = game.players.find((p) => p.id === game.activePlayer.id)!;
			const { available } = countActivatableActions(activePlayer, true);
			return new PassWorkflow(action.interactionState, available > 0, game.currentRound === 6);
		case ActionType.Conversions:
			return new ConversionsWorkflow(null, false);
		case ActionType.StartGaiaProject:
			return new StartGaiaProjectWorkflow(action.interactionState);
		case ActionType.ExploreSpaceship:
			return new ExploreSpaceshipWorkflow(action.interactionState, game);
		case ActionType.Power:
			return new PowerOrQicActionWorkflow(action.interactionState, true);
		case ActionType.Qic:
			return new PowerOrQicActionWorkflow(action.interactionState, false);
		case ActionType.ShipAction:
			return new ShipActionWorkflow(action.interactionState);
		case ActionType.ExamineArtifact:
			return new ExamineArtifactWorkflow(action.interactionState);
		case ActionType.UseTechnologyTile:
			return new UseTechnologyTileWorkflow(action.interactionState);
		case ActionType.UseRoundBooster:
			const message = `Activate the action of booster ${localizeRoundBooster(player.state.roundBooster.id)}?`;
			return new GenericActionWorkflow(action.type, player.raceId!, message);
		case ActionType.AmbasSwapPlanetaryInstituteAndMine:
		case ActionType.FiraksDowngradeResearchLab:
		case ActionType.IvitsPlaceSpaceStation:
		case ActionType.MoweydsPlacePowerRing:
			return PlanetaryInstituteActionWorkflow.forRace(player.raceId!, action.interactionState);
		case ActionType.UseRightAcademy:
		case ActionType.BescodsResearchProgress:
		case ActionType.GleensBoostRange:
		case ActionType.SpaceGiantsBuildMine:
			return new GenericActionWorkflow(action.type, player.raceId!);
		// the Tinkeroids' institute: the action of the tile on their board this round (LF p.13)
		case ActionType.TinkeroidsUseTinkeringTile:
			return new GenericActionWorkflow(action.type, player.raceId!, tinkeringMessage(player.state.currentTinkeringTile));
		case ActionType.FormFederation:
			return new FormFederationWorkflow(action, game);
		// offered only while a mine a spaceship's piece gives is due: ending the turn gives the mine up
		case ActionType.PassTurn:
			return new GenericActionWorkflow(action.type, player.raceId!, 'End your turn without building the mine?');
		default:
			throw new Error(`Workflow of type ${action.type} not yet implemented.`);
	}
}
