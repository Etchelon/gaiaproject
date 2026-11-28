import { ActionType, Conversion } from '#lib/dto/enums.js';
import type { ActionDto } from '#lib/dto/interfaces.js';
import { ActiveView } from '#lib/utils/types.js';
import { ActionWorkflow } from '../action-workflow.base.svelte.js';
import { type Command, CommonWorkflowStates } from '../types.js';

const WaitingForConversions = 0;

export interface ConversionsActionDto extends ActionDto {
	Type: ActionType.Conversions;
	Conversions: Conversion[];
}

export class ConversionsWorkflow extends ActionWorkflow {
	protected init(): void {
		this.states = [
			{
				id: WaitingForConversions,
				message: 'Perform conversions',
				view: ActiveView.ConversionDialog
			}
		];
		this.currentState = this.states[0];
	}

	handleCommand(command: Command): ActionDto | null {
		if (this.stateId !== WaitingForConversions) {
			return null;
		}

		switch (command.nextState) {
			case CommonWorkflowStates.CANCEL:
				this.cancelAction();
				return null;
			case CommonWorkflowStates.PERFORM_CONVERSION:
				const conversions = command.data as Conversion[];
				const action: ConversionsActionDto = {
					Type: ActionType.Conversions,
					Conversions: conversions
				};
				return action;
			default:
				throw new Error(`State ${command.nextState} not handled.`);
		}
	}
}
