import { ActionType, Race, TinkeringTileType } from '#lib/dto/enums.js';
import type { ActionDto } from '#lib/dto/interfaces.js';
import type { Nullable } from '#lib/utils/miscellanea.js';
import { ActionWorkflow } from '../action-workflow.base.svelte.js';
import { type Command, CommonCommands, CommonWorkflowStates } from '../types.js';

const WaitingForConfirmation = 0;

const getMessage = (type: ActionType, race: Race): string => {
	switch (type) {
		case ActionType.BescodsResearchProgress:
			return 'Advance in one of the least developed technologies?';
		case ActionType.GleensBoostRange:
			return 'Use the special action of your Exploration board: 2 more range for one mine, Gaia project or exploration of a spaceship?';
		case ActionType.SpaceGiantsBuildMine:
			return 'Use the special action of your Exploration board: a mine with 2 free terraforming steps (a third paid in ore)?';
		case ActionType.UseRightAcademy:
			return `Activate the academy to gain ${race === Race.BalTaks ? '4 Credits' : '1 Qic'}?`;
		default:
			throw new Error(`Action ${type} not supported.`);
	}
};

/** The confirmation of the Tinkeroids' institute action: the action of their current tinkering tile (LF p.13). */
export const tinkeringMessage = (tile: TinkeringTileType | undefined): string => {
	switch (tile) {
		case TinkeringTileType.MineWithOneFreeStep:
			return 'Use your tinkering tile: a mine with 1 free terraforming step?';
		case TinkeringTileType.ChargeFourPower:
			return 'Use your tinkering tile: charge 4 power?';
		case TinkeringTileType.OneQic:
			return 'Use your tinkering tile: gain 1 Q.I.C.?';
		case TinkeringTileType.MineWithThreeFreeSteps:
			return 'Use your tinkering tile: a mine with 3 free terraforming steps?';
		case TinkeringTileType.ThreeKnowledge:
			return 'Use your tinkering tile: gain 3 knowledge?';
		case TinkeringTileType.TwoQic:
			return 'Use your tinkering tile: gain 2 Q.I.C.?';
		default:
			throw new Error(`No tinkering tile ${tile} in play.`);
	}
};

export class GenericActionWorkflow extends ActionWorkflow {
	constructor(
		private readonly _actionType: ActionType,
		private readonly _race: Race,
		private readonly _message: Nullable<string> = null
	) {
		super(null);
		this.init();
	}

	protected init(): void {
		this.states = [
			{
				id: WaitingForConfirmation,
				message: this._message ?? getMessage(this._actionType, this._race),
				commands: [CommonCommands.Cancel, CommonCommands.Confirm]
			}
		];
		this.currentState = this.states[0];
	}

	handleCommand(command: Command): ActionDto | null {
		switch (command.nextState) {
			case CommonWorkflowStates.CANCEL:
				this.cancelAction();
				return null;
			case CommonWorkflowStates.PERFORM_ACTION:
				return { Type: this._actionType };
			default:
				throw new Error(`State ${command.nextState} not handled.`);
		}
	}
}
