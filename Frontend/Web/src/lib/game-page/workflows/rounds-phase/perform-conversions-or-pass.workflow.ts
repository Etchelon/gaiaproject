import { ActionType, Conversion } from '#lib/dto/enums.js';
import type { ActionDto } from '#lib/dto/interfaces.js';
import { ActiveView } from '#lib/utils/types.js';
import { ActionWorkflow } from '../action-workflow.base.svelte.js';
import { type Command, CommonWorkflowStates } from '../types.js';
import type { ConversionsActionDto } from './conversions.workflow.js';

const WaitingForDecision = 0;
const WaitingForConversions = 1;
export const PassTurn = 2;

interface PassTurnActionDto extends ActionDto {
	Type: ActionType.PassTurn;
}

export class PerformConversionsOrPassTurnWorkflow extends ActionWorkflow {
	protected init(): void {
		this.states = [
			{
				id: WaitingForDecision,
				message: 'You can perform conversions before ending your turn',
				commands: [
					{ nextState: WaitingForConversions, text: 'Conversions' },
					{ nextState: PassTurn, text: 'End turn' }
				],
				view: ActiveView.Map
			},
			{
				id: WaitingForConversions,
				message: 'Conversions',
				view: ActiveView.ConversionDialog
			}
		];
		this.currentState = this.states[0];
	}

	handleCommand(command: Command): ActionDto | null {
		switch (command.nextState) {
			case WaitingForConversions:
				this.advanceState(WaitingForConversions);
				return null;
			case CommonWorkflowStates.CANCEL:
				this.advanceState(WaitingForDecision);
				return null;
			case CommonWorkflowStates.PERFORM_CONVERSION:
				const conversions = command.data as Conversion[];
				const conversionAction: ConversionsActionDto = {
					Type: ActionType.Conversions,
					Conversions: conversions
				};
				return conversionAction;
			case PassTurn:
				const action: PassTurnActionDto = {
					Type: ActionType.PassTurn
				};
				return action;
			default:
				throw new Error(`State ${command.nextState} not handled.`);
		}
	}
}
