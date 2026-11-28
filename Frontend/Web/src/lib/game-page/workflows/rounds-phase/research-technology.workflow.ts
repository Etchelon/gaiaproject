import { ActionType, ResearchTrackType } from '#lib/dto/enums.js';
import type { ActionDto, InteractionStateDto } from '#lib/dto/interfaces.js';
import { localizeEnum } from '#lib/utils/localization.js';
import type { Identifier } from '#lib/utils/miscellanea.js';
import { ActiveView, InteractiveElementState, InteractiveElementType } from '#lib/utils/types.js';
import { ActionWorkflow } from '../action-workflow.base.svelte.js';
import { type Command, CommonCommands, CommonWorkflowStates } from '../types.js';

const WaitingForTrack = 0;
const WaitingForConfirmation = 1;

const localizeTrack = (value: number) => localizeEnum(value, 'ResearchTrackType');

interface ResearchTechnologyActionDto extends ActionDto {
	Type: ActionType.ResearchTechnology;
	Track: ResearchTrackType;
}

export class ResearchTechnologyWorkflow extends ActionWorkflow {
	private _selectedTrack: ResearchTrackType | null = null;

	constructor(interaction: InteractionStateDto, private readonly _isAction: boolean) {
		super(interaction);
		this.init();
	}

	protected init(): void {
		this.states = [
			{
				id: WaitingForTrack,
				message: 'Select a technology to research',
				view: ActiveView.ResearchBoard
			},
			{
				id: WaitingForConfirmation,
				message: 'Advance in the selected track?',
				commands: [CommonCommands.Cancel, CommonCommands.Confirm]
			}
		];
		const firstState = this.states[0];
		if (this._isAction) {
			firstState.commands = [CommonCommands.Abort];
		}
		this.currentState = firstState;
	}

	elementSelected(id: Identifier, type: InteractiveElementType): void {
		if (this.stateId !== WaitingForTrack) {
			return;
		}
		if (type !== InteractiveElementType.ResearchStep) {
			return;
		}

		this._selectedTrack = id as ResearchTrackType;
		this.advanceState(WaitingForConfirmation, `Advance research in ${localizeTrack(this._selectedTrack)}?`);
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
				this._selectedTrack = null;
				this.advanceState(WaitingForTrack);
				return null;
			case CommonWorkflowStates.PERFORM_ACTION:
				const action: ResearchTechnologyActionDto = {
					Type: ActionType.ResearchTechnology,
					Track: this._selectedTrack!
				};
				return action;
			default:
				throw new Error(`State ${command.nextState} not handled.`);
		}
	}

	protected getInteractiveElements() {
		const elements = super.getInteractiveElements();
		if (this._selectedTrack != null) {
			return [
				...elements.filter((el) => !(el.type === InteractiveElementType.ResearchStep && el.id === this._selectedTrack)),
				{ id: this._selectedTrack, type: InteractiveElementType.ResearchStep, state: InteractiveElementState.Selected }
			];
		}
		return elements;
	}
}
