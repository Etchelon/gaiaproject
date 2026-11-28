import { ActionType, FederationTokenType } from '#lib/dto/enums.js';
import type { ActionDto } from '#lib/dto/interfaces.js';
import { localizeEnum } from '#lib/utils/localization.js';
import type { Identifier, Nullable } from '#lib/utils/miscellanea.js';
import { ActiveView, InteractiveElementState, InteractiveElementType } from '#lib/utils/types.js';
import { ActionWorkflow } from '../action-workflow.base.svelte.js';
import { type Command, CommonCommands, CommonWorkflowStates } from '../types.js';

const WaitingForToken = 0;
const WaitingForConfirmation = 1;

const localizeFederationToken = (value: number) => localizeEnum(value, 'FederationTokenType');

interface RescoreFederationTokenActionDto extends ActionDto {
	Type: ActionType.RescoreFederationToken;
	Token: FederationTokenType;
}

export class RescoreFederationTokenWorkflow extends ActionWorkflow {
	private _selectedToken: Nullable<FederationTokenType> = null;

	protected init(): void {
		this.states = [
			{
				id: WaitingForToken,
				message: 'Select which Federation token to score',
				view: ActiveView.PlayerArea
			},
			{
				id: WaitingForConfirmation,
				message: 'Rescore the selected token?',
				commands: [CommonCommands.Cancel, CommonCommands.Confirm]
			}
		];
		this.currentState = this.states[0];
	}

	elementSelected(id: Identifier, type: InteractiveElementType): void {
		if (this.stateId !== WaitingForToken) {
			return;
		}
		if (type !== InteractiveElementType.OwnFederationToken) {
			return;
		}
		this._selectedToken = id as FederationTokenType;
		this.advanceState(WaitingForConfirmation, `Rescore token ${localizeFederationToken(this._selectedToken)}?`);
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
				this._selectedToken = null;
				this.advanceState(WaitingForToken);
				return null;
			case CommonWorkflowStates.PERFORM_ACTION:
				const action: RescoreFederationTokenActionDto = {
					Type: ActionType.RescoreFederationToken,
					Token: this._selectedToken!
				};
				return action;
			default:
				throw new Error(`State ${command.nextState} not handled.`);
		}
	}

	protected getInteractiveElements() {
		const elements = super.getInteractiveElements();
		if (this._selectedToken != null) {
			return [
				...elements.filter((el) => !(el.type === InteractiveElementType.OwnFederationToken && el.id === this._selectedToken)),
				{ id: this._selectedToken, type: InteractiveElementType.OwnFederationToken, state: InteractiveElementState.Selected }
			];
		}
		return elements;
	}
}
