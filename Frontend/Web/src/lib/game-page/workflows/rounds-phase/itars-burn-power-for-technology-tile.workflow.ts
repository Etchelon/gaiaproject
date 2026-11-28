import { ActionType, PendingDecisionType } from '#lib/dto/enums.js';
import type { ActionDto, PendingDecisionDto } from '#lib/dto/interfaces.js';
import { ActiveView } from '#lib/utils/types.js';
import { ActionWorkflow } from '../action-workflow.base.svelte.js';
import { type Command, CommonCommands, CommonWorkflowStates } from '../types.js';

const WaitingForDecision = 0;

export interface ItarsBurnPowerForTechnologyTileDecisionDto extends PendingDecisionDto {
	type: PendingDecisionType.ItarsBurnPowerForTechnologyTile;
}

export interface ItarsBurnPowerForTechnologyTileActionDto extends ActionDto {
	Type: ActionType.ItarsBurnPowerForTechnologyTile;
	Accepted: boolean;
}

export class ItarsBurnPowerForTechnologyTileWorkflow extends ActionWorkflow {
	constructor() {
		super(null, false);
	}

	protected init(): void {
		this.states = [
			{
				id: WaitingForDecision,
				message: 'Burn 4 power from the Gaia area for a technology tile?',
				commands: [CommonCommands.Cancel, CommonCommands.Confirm],
				view: ActiveView.Map
			}
		];
		this.currentState = this.states[0];
	}

	handleCommand(command: Command): ActionDto | null {
		switch (command.nextState) {
			case CommonWorkflowStates.CANCEL:
			case CommonWorkflowStates.PERFORM_ACTION:
				const accepted = command.nextState === CommonWorkflowStates.PERFORM_ACTION;
				const action: ItarsBurnPowerForTechnologyTileActionDto = {
					Type: ActionType.ItarsBurnPowerForTechnologyTile,
					Accepted: accepted
				};
				return action;
			default:
				throw new Error(`State ${command.nextState} not handled.`);
		}
	}
}
