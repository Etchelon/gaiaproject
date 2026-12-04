import { ActionType, type ArtifactType } from '#lib/dto/enums.js';
import type { ActionDto, InteractionStateDto } from '#lib/dto/interfaces.js';
import { localizeEnum } from '#lib/utils/localization.js';
import type { Identifier, Nullable } from '#lib/utils/miscellanea.js';
import { ActiveView, InteractiveElementState, InteractiveElementType } from '#lib/utils/types.js';
import { ActionWorkflow } from '../action-workflow.base.svelte.js';
import { type Command, CommonCommands, CommonWorkflowStates } from '../types.js';

const WaitingForArtifact = 0;
const WaitingForConfirmation = 1;

interface ExamineArtifactActionDto extends ActionDto {
	Type: ActionType.ExamineArtifact;
	Artifact: ArtifactType;
}

/** Takes an artifact from the Twilight for 6 power tokens (LF p.9): the artifacts the server offers are clicked on the Ships view */
export class ExamineArtifactWorkflow extends ActionWorkflow {
	private _selected: Nullable<ArtifactType> = null;

	constructor(interaction: InteractionStateDto) {
		super(interaction);
		this.init();
	}

	protected init(): void {
		this.states = [
			{
				id: WaitingForArtifact,
				message: 'Select an artifact on the Twilight',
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
		if (this.stateId !== WaitingForArtifact || type !== InteractiveElementType.Artifact) {
			return;
		}
		const artifact = this.interactionState?.clickableArtifacts?.find((a) => a === id);
		if (artifact === undefined) {
			throw new Error('The selected artifact is not clickable!');
		}

		this._selected = artifact;
		this.advanceState(
			WaitingForConfirmation,
			`Discard 6 power tokens and take the artifact: ${localizeEnum(artifact, 'ArtifactType')}?`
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
				this.advanceState(WaitingForArtifact);
				return null;
			case CommonWorkflowStates.PERFORM_ACTION:
				const action: ExamineArtifactActionDto = {
					Type: ActionType.ExamineArtifact,
					Artifact: this._selected!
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
		const id = this._selected;
		return [
			...elements.filter((el) => !(el.type === InteractiveElementType.Artifact && el.id === id)),
			{ id, type: InteractiveElementType.Artifact, state: InteractiveElementState.Selected }
		];
	}
}
