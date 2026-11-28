import { ActionType, Race } from '#lib/dto/enums.js';
import type { ActionDto, AuctionStateDto } from '#lib/dto/interfaces.js';
import type { Nullable } from '#lib/utils/miscellanea.js';
import { ActiveView } from '#lib/utils/types.js';
import { ActionWorkflow } from '../action-workflow.base.svelte.js';
import { type Command, CommonWorkflowStates } from '../types.js';

const BoardExamination = 0;
const WaitingForBid = 1;

interface BidForRaceActionDto extends ActionDto {
	Type: ActionType.BidForRace;
	Race: Race;
	Points: number;
}

export interface CurrentAuction {
	race: Nullable<Race>;
	bid: Nullable<number>;
}

export class BidForRaceWorkflow extends ActionWorkflow {
	constructor(public readonly auctionState: AuctionStateDto) {
		super(null, false);
	}

	protected init(): void {
		this.states = [
			{
				id: BoardExamination,
				message: 'Bid for a race',
				commands: [
					{
						nextState: WaitingForBid,
						text: 'Bid'
					}
				],
				view: ActiveView.Map
			},
			{
				id: WaitingForBid,
				message: 'Waiting for selection...',
				view: ActiveView.AuctionDialog
			}
		];
		this.currentState = this.states[0];
	}

	handleCommand(command: Command): ActionDto | null {
		switch (command.nextState) {
			case WaitingForBid:
				this.advanceState(WaitingForBid);
				return null;
			case CommonWorkflowStates.CANCEL:
				this.advanceState(BoardExamination);
				return null;
			case CommonWorkflowStates.PERFORM_ACTION:
				const data = command.data as CurrentAuction;
				const action: BidForRaceActionDto = {
					Type: ActionType.BidForRace,
					Race: data.race!,
					Points: data.bid!
				};
				return action;
			default:
				throw new Error(`State ${command.nextState} not handled.`);
		}
	}
}
