import { ActionType, AdvancedTechnologyTileType, StandardTechnologyTileType } from '#lib/dto/enums.js';
import type { ActionDto, InteractionStateDto } from '#lib/dto/interfaces.js';
import { localizeEnum } from '#lib/utils/localization.js';
import type { Identifier, Nullable } from '#lib/utils/miscellanea.js';
import { ActiveView, InteractiveElementState, InteractiveElementType } from '#lib/utils/types.js';
import { ActionWorkflow } from '../action-workflow.base.svelte.js';
import { type Command, CommonCommands, CommonWorkflowStates } from '../types.js';

const WaitingForTile = 0;
const WaitingForConfirmation = 1;

interface UseTechnologyTileActionDto extends ActionDto {
	Type: ActionType.UseTechnologyTile;
	TileId: number;
	Advanced: boolean;
}

export class UseTechnologyTileWorkflow extends ActionWorkflow {
	private _selectedStandardTile: Nullable<StandardTechnologyTileType> = null;
	private _selectedAdvancedTile: Nullable<AdvancedTechnologyTileType> = null;
	private readonly _hasOnlyOneSelectableTile: boolean;

	constructor(interactionState: Nullable<InteractionStateDto>) {
		super(interactionState, true);

		this._hasOnlyOneSelectableTile =
			(interactionState!.clickableOwnStandardTiles?.length ?? 0) + (interactionState!.clickableOwnAdvancedTiles?.length ?? 0) === 1;
		if (!this._hasOnlyOneSelectableTile) {
			this.init();
			return;
		}

		const selectableStandardTile = interactionState!.clickableOwnStandardTiles?.[0];
		if (selectableStandardTile != null) {
			this._selectedStandardTile = selectableStandardTile;
			this.init();
			return;
		}

		const selectableAdvancedTile = interactionState!.clickableOwnAdvancedTiles?.[0];
		if (selectableAdvancedTile == null) {
			throw new Error('There must be one selectable advanced tile!');
		}
		this._selectedAdvancedTile = selectableAdvancedTile;
		this.init();
	}

	protected init(): void {
		this.states = [
			{
				id: WaitingForTile,
				message: 'Select one of your tiles',
				view: ActiveView.PlayerArea,
				commands: [CommonCommands.Abort]
			},
			{
				id: WaitingForConfirmation,
				message: 'Use the action of the selected tile?',
				commands: [CommonCommands.Cancel, CommonCommands.Confirm]
			}
		];
		this.currentState = this.states[0];

		if (this._hasOnlyOneSelectableTile) {
			this._selectedStandardTile !== null && this.elementSelected(this._selectedStandardTile, InteractiveElementType.OwnStandardTile);
			this._selectedAdvancedTile !== null && this.elementSelected(this._selectedAdvancedTile, InteractiveElementType.OwnAdvancedTile);
		}
	}

	elementSelected(id: Identifier, type: InteractiveElementType): void {
		if (this.stateId !== WaitingForTile) {
			return;
		}
		if (type !== InteractiveElementType.OwnStandardTile && type !== InteractiveElementType.OwnAdvancedTile) {
			return;
		}

		let message: string;
		if (type === InteractiveElementType.OwnStandardTile) {
			this._selectedStandardTile = id as StandardTechnologyTileType;
			message = `Use action ${localizeEnum(this._selectedStandardTile, 'StandardTechnologyTileType')}?`;
		} else {
			this._selectedAdvancedTile = id as AdvancedTechnologyTileType;
			message = `Use action ${localizeEnum(this._selectedAdvancedTile, 'AdvancedTechnologyTileType')}?`;
		}
		this.advanceState(WaitingForConfirmation, message);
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
				if (this._hasOnlyOneSelectableTile) {
					this.cancelAction();
					return null;
				}

				this._selectedStandardTile = null;
				this._selectedAdvancedTile = null;
				this.advanceState(WaitingForTile);
				return null;
			case CommonWorkflowStates.PERFORM_ACTION:
				const action: UseTechnologyTileActionDto = this._selectedAdvancedTile != null
					? {
							Type: ActionType.UseTechnologyTile,
							TileId: this._selectedAdvancedTile,
							Advanced: true
					  }
					: {
							Type: ActionType.UseTechnologyTile,
							TileId: this._selectedStandardTile!,
							Advanced: false
					  };
				return action;
			default:
				throw new Error(`State ${command.nextState} not handled.`);
		}
	}

	protected getInteractiveElements() {
		let elements = super.getInteractiveElements();
		if (this._selectedStandardTile != null) {
			elements = [
				...elements.filter((el) => !(el.type === InteractiveElementType.OwnStandardTile && el.id === this._selectedStandardTile)),
				{ id: this._selectedStandardTile, type: InteractiveElementType.OwnStandardTile, state: InteractiveElementState.Selected }
			];
		}
		if (this._selectedAdvancedTile != null) {
			elements = [
				...elements.filter((el) => !(el.type === InteractiveElementType.OwnAdvancedTile && el.id === this._selectedAdvancedTile)),
				{ id: this._selectedAdvancedTile, type: InteractiveElementType.OwnAdvancedTile, state: InteractiveElementState.Selected }
			];
		}
		return elements;
	}
}
