import { ActionType, RoundBoosterType } from '#lib/dto/enums.js';
import type { ActionDto } from '#lib/dto/interfaces.js';
import { localizeRoundBooster } from '#lib/utils/localization.js';
import type { Identifier, Nullable } from '#lib/utils/miscellanea.js';
import { ActiveView, InteractiveElementState, InteractiveElementType } from '#lib/utils/types.js';
import { ActionWorkflow } from '../action-workflow.base.svelte.js';
import { type Command, CommonCommands, CommonWorkflowStates } from '../types.js';

const WaitingForBooster = 0;
const WaitingForConfirmation = 1;

interface SelectStartingRoundBoosterActionDto extends ActionDto {
	Type: ActionType.SelectStartingRoundBooster;
	Booster: RoundBoosterType;
}

export class SelectStartingRoundBoosterWorkflow extends ActionWorkflow {
	private _selectedBooster: Nullable<RoundBoosterType> = null;

	protected init(): void {
		this.states = [
			{
				id: WaitingForBooster,
				message: 'Select one of the available round boosters',
				view: ActiveView.ScoringBoard
			},
			{
				id: WaitingForConfirmation,
				message: 'Do you want to select this round booster?',
				commands: [CommonCommands.Cancel, CommonCommands.Confirm]
			}
		];
		this.currentState = this.states[0];
	}

	elementSelected(id: Identifier, type: InteractiveElementType): void {
		if (this.stateId !== WaitingForBooster) {
			return;
		}
		if (type !== InteractiveElementType.RoundBooster) {
			return;
		}
		this._selectedBooster = id as RoundBoosterType;
		this.advanceState(WaitingForConfirmation, `Select booster ${localizeRoundBooster(this._selectedBooster)}?`);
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
				this._selectedBooster = null;
				this.advanceState(WaitingForBooster);
				return null;
			case CommonWorkflowStates.PERFORM_ACTION:
				const action: SelectStartingRoundBoosterActionDto = {
					Type: ActionType.SelectStartingRoundBooster,
					Booster: this._selectedBooster!
				};
				return action;
			default:
				throw new Error(`State ${command.nextState} not handled.`);
		}
	}

	protected getInteractiveElements() {
		const elements = super.getInteractiveElements();
		if (this._selectedBooster != null) {
			return [
				...elements.filter((el) => !(el.type === InteractiveElementType.RoundBooster && el.id === this._selectedBooster)),
				{ id: this._selectedBooster, type: InteractiveElementType.RoundBooster, state: InteractiveElementState.Selected }
			];
		}
		return elements;
	}
}
