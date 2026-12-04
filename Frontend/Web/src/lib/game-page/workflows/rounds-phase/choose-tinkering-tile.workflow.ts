import { ActionType, PendingDecisionType, TinkeringTileType } from '#lib/dto/enums.js';
import type { ActionDto, PendingDecisionDto } from '#lib/dto/interfaces.js';
import { ActiveView } from '#lib/utils/types.js';
import { ActionWorkflow } from '../action-workflow.base.svelte.js';
import { type Command, CommonWorkflowStates } from '../types.js';

const WaitingForChoice = 0;

/** The Tinkeroids' choice of the round's tinkering tile, among the tiles left of the round's group (LF p.13). */
export interface ChooseTinkeringTileDecisionDto extends PendingDecisionDto {
	type: PendingDecisionType.ChooseTinkeringTile;
	round: number;
	tiles: TinkeringTileType[];
}

export interface ChooseTinkeringTileActionDto extends ActionDto {
	Type: ActionType.ChooseTinkeringTile;
	Tile: TinkeringTileType;
}

export class ChooseTinkeringTileWorkflow extends ActionWorkflow {
	constructor(private readonly _decision: ChooseTinkeringTileDecisionDto) {
		super(null, true);
		this.init();
	}

	get tiles(): TinkeringTileType[] {
		return this._decision.tiles;
	}

	protected init(): void {
		this.states = [
			{
				id: WaitingForChoice,
				message: `Choose your tinkering tile for round ${this._decision.round}`,
				view: ActiveView.TinkeringTileDialog,
				data: this._decision.tiles
			}
		];
		this.currentState = this.states[0];
	}

	handleCommand(command: Command): ActionDto | null {
		if (this.stateId !== WaitingForChoice) {
			return null;
		}

		switch (command.nextState) {
			case CommonWorkflowStates.PERFORM_ACTION:
				const action: ChooseTinkeringTileActionDto = {
					Type: ActionType.ChooseTinkeringTile,
					Tile: command.data as TinkeringTileType
				};
				return action;
			default:
				throw new Error(`State ${command.nextState} not handled.`);
		}
	}
}
