import type { ActionType } from '#lib/dto/enums.js';
import type { ActionDto, InteractionStateDto } from '#lib/dto/interfaces.js';
import { type Identifier, type Nullable, shipActionId } from '#lib/utils/miscellanea.js';
import { InteractiveElementState, InteractiveElementType } from '#lib/utils/types.js';
import type { GamePageStore } from '../store/GamePage.store.svelte.js';
import type { Command, InteractiveElement, WorkflowState } from './types.js';

/**
 * The step-by-step building of one move (the old site's rxjs workflow, same states and transitions). `state` is the
 * current step as the page shows it, a new object at every change, so what the board makes clickable is derived from it
 * (see GamePageStore). The page listens with onStateChange (the status text and the view) and onSwitchToAction (the
 * move was cancelled, null, or handed to another action).
 */
export abstract class ActionWorkflow {
	states: WorkflowState[] = [];
	/** the current step with its interactive elements */
	state = $state.raw<WorkflowState>({ id: 0, message: '' });
	onStateChange: (state: WorkflowState) => void = () => {};
	onSwitchToAction: (type: Nullable<ActionType>) => void = () => {};
	#current: WorkflowState = { id: 0, message: '' };

	get currentState(): WorkflowState {
		return this.#current;
	}
	set currentState(val: WorkflowState) {
		val.interactiveElements = this.getInteractiveElements();
		this.#current = val;
		this.state = { ...val };
		this.onStateChange(this.state);
	}
	protected get stateId(): number {
		return this.currentState.id;
	}
	protected store: Nullable<GamePageStore> = null;

	constructor(
		protected interactionState: Nullable<InteractionStateDto> = null,
		skipInit = true
	) {
		if (skipInit) {
			return;
		}
		this.init();
	}

	protected abstract init(): void;
	abstract handleCommand(command: Command): Nullable<ActionDto>;

	protected switchToAction(type: ActionType): void {
		this.onSwitchToAction(type);
	}
	protected cancelAction(): void {
		this.onSwitchToAction(null);
	}

	/** a clickable board element was clicked (the workflows that wait for one override it) */
	elementSelected(_id: Identifier, _type: InteractiveElementType): void {}

	/** the mouse entered (or left, id null) a clickable board element */
	elementHovered(_id: Identifier | null, _type: InteractiveElementType): void {}

	/** the mouse entered (or left, null) a status bar command */
	commandHovered(_command: Command | null): void {}

	protected updateState(state: WorkflowState): void {
		this.currentState = state;
	}

	advanceState(next: Nullable<number> = null, message: Nullable<string> = null, commands: Nullable<Command[]> = null): void {
		next = next ?? this.currentState.id + 1;
		const state = this.states.find((s) => s.id === next);
		if (!state) {
			throw new Error(`Cannot advance to state with id ${next}`);
		}

		if (message !== null) {
			state.message = message;
		}
		if (commands !== null) {
			state.commands = commands;
		}
		this.currentState = state;
	}

	protected notifyInteractionStateChanged(): void {
		// the same step again, with its interactive elements recomputed
		this.currentState = this.currentState;
	}

	protected getInteractiveElements(): InteractiveElement[] {
		const ret: InteractiveElement[] = [];
		const is = this.interactionState;
		const enabled = (type: InteractiveElementType, ids: Identifier[] | undefined) =>
			ret.push(...(ids ?? []).map((id) => ({ id, type, state: InteractiveElementState.Enabled })));

		enabled(InteractiveElementType.AdvancedTile, is?.clickableAdvancedTiles);
		enabled(InteractiveElementType.Artifact, is?.clickableArtifacts);
		enabled(InteractiveElementType.FederationToken, is?.clickableFederations);
		ret.push(
			...(is?.clickableHexes ?? []).map((h) => {
				const el: InteractiveElement = { id: h.id, type: InteractiveElementType.Hex, state: InteractiveElementState.Enabled };
				if (h.requiredQics) el.notes = `Spend ${h.requiredQics} QICs for range boost`;
				return el;
			})
		);
		enabled(InteractiveElementType.OwnAdvancedTile, is?.clickableOwnAdvancedTiles);
		enabled(InteractiveElementType.OwnFederationToken, is?.clickableOwnFederations);
		enabled(InteractiveElementType.OwnStandardTile, is?.clickableOwnStandardTiles);
		ret.push(
			...(is?.clickablePowerActions ?? []).map((pa) => {
				const el: InteractiveElement = { id: pa.type, type: InteractiveElementType.PowerAction, state: InteractiveElementState.Enabled };
				if (pa.powerToBurn) el.notes = `Burn ${pa.powerToBurn}`;
				return el;
			})
		);
		enabled(InteractiveElementType.QicAction, is?.clickableQicActions);
		ret.push(
			...(is?.clickableShipActions ?? []).map((sa) => {
				const el: InteractiveElement = {
					id: shipActionId(sa.ship, sa.space),
					type: InteractiveElementType.ShipAction,
					state: InteractiveElementState.Enabled
				};
				if (sa.powerToBurn) el.notes = `Burn ${sa.powerToBurn}`;
				return el;
			})
		);
		enabled(
			InteractiveElementType.ResearchStep,
			is?.clickableResearchTracks?.map((rt) => rt.track)
		);
		enabled(InteractiveElementType.RoundBooster, is?.clickableRoundBoosters);
		enabled(InteractiveElementType.StandardTile, is?.clickableStandardTiles);
		if (is?.canUseOwnRoundBooster) ret.push({ type: InteractiveElementType.OwnRoundBooster, state: InteractiveElementState.Enabled });
		if (is?.canUsePlanetaryInstitute) ret.push({ type: InteractiveElementType.PlanetaryInstitute, state: InteractiveElementState.Enabled });
		if (is?.canUseRaceAction) ret.push({ type: InteractiveElementType.RaceAction, state: InteractiveElementState.Enabled });
		if (is?.canUseRightAcademy) ret.push({ type: InteractiveElementType.RightAcademy, state: InteractiveElementState.Enabled });

		return ret;
	}

	setStore(store: GamePageStore): void {
		this.store = store;
	}
}
