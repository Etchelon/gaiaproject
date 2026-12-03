import { ActionType, type Spaceship } from '#lib/dto/enums.js';
import type { ActionDto, InteractionStateDto, UsableShipActionDto } from '#lib/dto/interfaces.js';
import { localizeEnum, localizeShipAction } from '#lib/utils/localization.js';
import { type Identifier, type Nullable, shipActionId } from '#lib/utils/miscellanea.js';
import { ActiveView, InteractiveElementState, InteractiveElementType } from '#lib/utils/types.js';
import { ActionWorkflow } from '../action-workflow.base.svelte.js';
import { type Command, CommonCommands, CommonWorkflowStates } from '../types.js';

const WaitingForSpace = 0;
const WaitingForConfirmation = 1;

interface ShipActionDto extends ActionDto {
	Type: ActionType.ShipAction;
	Ship: Spaceship;
	Space: number;
}

/** Uses an action space of a spaceship the player has a shuttle on (LF p.10): the spaces the server offers are clicked on the Ships view */
export class ShipActionWorkflow extends ActionWorkflow {
	private _selected: Nullable<UsableShipActionDto> = null;

	constructor(interaction: InteractionStateDto) {
		super(interaction);
		this.init();
	}

	protected init(): void {
		this.states = [
			{
				id: WaitingForSpace,
				message: "Select a spaceship's action",
				commands: [CommonCommands.Abort],
				view: ActiveView.Ships
			},
			{
				id: WaitingForConfirmation,
				message: '',
				commands: [CommonCommands.Cancel, CommonCommands.Confirm]
			}
		];
		this.currentState = this.states[0];
	}

	elementSelected(id: Identifier, type: InteractiveElementType): void {
		if (this.stateId !== WaitingForSpace || type !== InteractiveElementType.ShipAction) {
			return;
		}
		const space = this.interactionState?.clickableShipActions?.find((sa) => shipActionId(sa.ship, sa.space) === id);
		if (!space) {
			throw new Error('The selected action space is not clickable!');
		}

		this._selected = space;
		const ship = localizeEnum(space.ship, 'Spaceship');
		const burn = space.powerToBurn ? ` Burn ${space.powerToBurn} power first.` : '';
		this.advanceState(
			WaitingForConfirmation,
			`Use the ${ship}'s action: ${localizeShipAction(space.ship, space.space)}? It costs ${space.cost}.${burn}`
		);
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
				this._selected = null;
				this.advanceState(WaitingForSpace);
				return null;
			case CommonWorkflowStates.PERFORM_ACTION:
				const action: ShipActionDto = {
					Type: ActionType.ShipAction,
					Ship: this._selected!.ship,
					Space: this._selected!.space
				};
				return action;
			default:
				throw new Error(`State ${command.nextState} not handled.`);
		}
	}

	protected getInteractiveElements() {
		const elements = super.getInteractiveElements();
		if (this._selected == null) {
			return elements;
		}
		const id = shipActionId(this._selected.ship, this._selected.space);
		return [
			...elements.filter((el) => !(el.type === InteractiveElementType.ShipAction && el.id === id)),
			{ id, type: InteractiveElementType.ShipAction, state: InteractiveElementState.Selected }
		];
	}
}
