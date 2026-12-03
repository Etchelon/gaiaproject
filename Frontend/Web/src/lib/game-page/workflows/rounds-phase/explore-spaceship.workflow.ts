import { ActionType, type Spaceship } from '#lib/dto/enums.js';
import type { ActionDto, GameStateDto, InteractionStateDto } from '#lib/dto/interfaces.js';
import { localizeEnum } from '#lib/utils/localization.js';
import { getHex, type Identifier, type Nullable } from '#lib/utils/miscellanea.js';
import { ActiveView, InteractiveElementState, InteractiveElementType } from '#lib/utils/types.js';
import { ActionWorkflow } from '../action-workflow.base.svelte.js';
import { type Command, CommonCommands, CommonWorkflowStates } from '../types.js';

const WaitingForShip = 0;
const WaitingForConfirmation = 1;

interface ExploreSpaceshipActionDto extends ActionDto {
	Type: ActionType.ExploreSpaceship;
	Ship: Spaceship;
}

/** Sends an Exploration Shuttle to a spaceship: the ships' hexes the server offers are clicked as a mine's planets are */
export class ExploreSpaceshipWorkflow extends ActionWorkflow {
	private _selectedHexId: Nullable<string> = null;

	constructor(
		interaction: InteractionStateDto,
		private readonly _game: GameStateDto
	) {
		super(interaction);
		this.init();
	}

	protected init(): void {
		this.states = [
			{
				id: WaitingForShip,
				message: 'Select a spaceship to explore',
				commands: [CommonCommands.Abort],
				view: ActiveView.Map
			},
			{
				id: WaitingForConfirmation,
				message: 'Explore the selected spaceship?',
				commands: [CommonCommands.Cancel, CommonCommands.Confirm]
			}
		];
		this.currentState = this.states[0];
	}

	private get selectedShip(): Spaceship {
		return getHex(this._selectedHexId!, this._game).spaceship!;
	}

	elementSelected(id: Identifier, type: InteractiveElementType): void {
		if (this.stateId !== WaitingForShip) {
			return;
		}
		if (type !== InteractiveElementType.Hex) {
			return;
		}
		this._selectedHexId = id as string;
		const hexDto = this.interactionState?.clickableHexes?.find((h) => h.id === id)!;
		const range = hexDto.requiredQics ? ` and ${hexDto.requiredQics} Q.I.C. for the range` : '';
		const name = localizeEnum(this.selectedShip, 'Spaceship');
		this.advanceState(null, `Explore the ${name}? It costs ${this.interactionState?.exploreCost}${range}.`);
	}

	handleCommand(command: Command): ActionDto | null {
		if (command.nextState === CommonWorkflowStates.ABORT) {
			this.cancelAction();
			return null;
		}
		if (this.stateId !== WaitingForConfirmation) {
			return null;
		}

		switch (command.nextState) {
			case CommonWorkflowStates.RESET:
			case CommonWorkflowStates.CANCEL:
				this._selectedHexId = null;
				this.advanceState(WaitingForShip);
				return null;
			case CommonWorkflowStates.PERFORM_ACTION:
				const action: ExploreSpaceshipActionDto = {
					Type: ActionType.ExploreSpaceship,
					Ship: this.selectedShip
				};
				return action;
			default:
				throw new Error(`State ${command.nextState} not handled.`);
		}
	}

	protected getInteractiveElements() {
		const elements = super.getInteractiveElements();
		if (this._selectedHexId != null) {
			return [
				...elements.filter((el) => !(el.type === InteractiveElementType.Hex && el.id === this._selectedHexId)),
				{ id: this._selectedHexId, type: InteractiveElementType.Hex, state: InteractiveElementState.Selected }
			];
		}
		return elements;
	}
}
