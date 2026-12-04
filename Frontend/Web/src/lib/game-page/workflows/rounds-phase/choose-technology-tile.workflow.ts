import { ActionType, AdvancedTechnologyTileType, StandardTechnologyTileType } from '#lib/dto/enums.js';
import type { ActionDto, InteractionStateDto, PlayerInGameDto, ShipDto } from '#lib/dto/interfaces.js';
import { localizeEnum } from '#lib/utils/localization.js';
import type { Identifier } from '#lib/utils/miscellanea.js';
import { ActiveView, InteractiveElementState, InteractiveElementType } from '#lib/utils/types.js';
import { ActionWorkflow } from '../action-workflow.base.svelte.js';
import { type Command, CommonCommands, CommonWorkflowStates } from '../types.js';

const WaitingForTile = 0;
const WaitingForConfirmation = 1;
const ChooseStandardTileToCover = 2;

interface ChooseTechnologyTileActionDto extends ActionDto {
	Type: ActionType.ChooseTechnologyTile;
	TileId: number;
	Advanced: boolean;
	CoveredTileId?: number;
}

export class ChooseTechnologyTileWorkflow extends ActionWorkflow {
	private _selectedStandardTile: StandardTechnologyTileType | null = null;
	private _selectedAdvancedTile: AdvancedTechnologyTileType | null = null;
	private _selectedStandardTileToCover: StandardTechnologyTileType | null = null;

	/**
	 * ships: the game's (a Lost Fleet game's), to tell whether a clickable tile lies on one of them;
	 * extensionTile: the advanced tile on the game's scoring board extension, if one lies there
	 */
	constructor(
		interaction: InteractionStateDto,
		private readonly _player: PlayerInGameDto,
		private readonly _ships: ShipDto[] = [],
		private readonly _extensionTile?: AdvancedTechnologyTileType
	) {
		super(interaction);
		this.init();
	}

	protected init(): void {
		this.states = [
			{
				id: WaitingForTile,
				message: this.firstMessage(),
				view: ActiveView.ResearchBoard
			},
			{
				id: ChooseStandardTileToCover,
				message: 'Select a standard tile to cover',
				view: ActiveView.PlayerArea
			},
			{
				id: WaitingForConfirmation,
				message: 'Take the selected tile?',
				commands: [CommonCommands.Cancel, CommonCommands.Confirm]
			}
		];
		this.currentState = this.states[0];
	}

	// the page stays on the research board: the message says where else to look
	private firstMessage(): string {
		const ships = this.aShipsTileIsClickable();
		const extension = this.theExtensionsTileIsClickable();
		if (ships && extension) {
			return 'Select technology tile (the Ships view and the Scoring Board have more)';
		}
		if (ships) {
			return 'Select technology tile (the Ships view has more)';
		}
		if (extension) {
			return 'Select technology tile (the Scoring Board has one more)';
		}
		return 'Select technology tile';
	}

	private aShipsTileIsClickable(): boolean {
		const clickable = this.interactionState?.clickableStandardTiles ?? [];
		return this._ships.some((ship) => ship.techTiles !== undefined && clickable.includes(ship.techTiles.type));
	}

	private theExtensionsTileIsClickable(): boolean {
		return this._extensionTile !== undefined && (this.interactionState?.clickableAdvancedTiles ?? []).includes(this._extensionTile);
	}

	elementSelected(id: Identifier, type: InteractiveElementType): void {
		if (this.stateId !== WaitingForTile && this.stateId !== ChooseStandardTileToCover) {
			return;
		}
		if (this.stateId === ChooseStandardTileToCover) {
			if (type !== InteractiveElementType.OwnStandardTile) {
				return;
			}
		} else if (type !== InteractiveElementType.StandardTile && type !== InteractiveElementType.AdvancedTile) {
			return;
		}

		if (this.stateId === WaitingForTile) {
			if (type === InteractiveElementType.StandardTile) {
				this._selectedStandardTile = id as StandardTechnologyTileType;
				this.advanceState(
					WaitingForConfirmation,
					`Select tile ${localizeEnum(this._selectedStandardTile, 'StandardTechnologyTileType')}?`
				);
				return;
			}

			this._selectedAdvancedTile = id as AdvancedTechnologyTileType;
			const coverableTiles = this._player.state.technologyTiles.filter((st) => st.coveredByAdvancedTile === null || st.coveredByAdvancedTile === undefined);
			if (coverableTiles.length === 0) {
				throw new Error('You have no tiles to cover');
			}

			this.interactionState = {
				clickableOwnStandardTiles: coverableTiles.map((st) => st.id)
			};
			this.advanceState(ChooseStandardTileToCover);
		} else {
			this._selectedStandardTileToCover = id as StandardTechnologyTileType;
			const coveringTile = localizeEnum(this._selectedAdvancedTile!, 'AdvancedTechnologyTileType');
			const coveredTile = localizeEnum(this._selectedStandardTileToCover, 'StandardTechnologyTileType');
			this.advanceState(WaitingForConfirmation, `Select tile ${coveringTile} and cover tile ${coveredTile}?`);
		}
	}

	handleCommand(command: Command): ActionDto | null {
		if (this.stateId === WaitingForTile) {
			return null;
		}

		switch (command.nextState) {
			case CommonWorkflowStates.RESET:
			case CommonWorkflowStates.CANCEL:
				if (command.nextState === CommonWorkflowStates.CANCEL && this._selectedStandardTileToCover != null) {
					this._selectedStandardTileToCover = null;
					this.advanceState(ChooseStandardTileToCover);
					return null;
				}
				this._selectedStandardTile = null;
				this._selectedAdvancedTile = null;
				this.advanceState(WaitingForTile);
				return null;
			case CommonWorkflowStates.PERFORM_ACTION:
				const action: ChooseTechnologyTileActionDto = this._selectedAdvancedTile != null
					? {
							Type: ActionType.ChooseTechnologyTile,
							TileId: this._selectedAdvancedTile,
							Advanced: true,
							CoveredTileId: this._selectedStandardTileToCover!
					  }
					: {
							Type: ActionType.ChooseTechnologyTile,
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
				...elements.filter((el) => !(el.type === InteractiveElementType.StandardTile && el.id === this._selectedStandardTile)),
				{ id: this._selectedStandardTile, type: InteractiveElementType.StandardTile, state: InteractiveElementState.Selected }
			];
		}
		if (this._selectedAdvancedTile != null) {
			elements = [
				...elements.filter((el) => !(el.type === InteractiveElementType.AdvancedTile && el.id === this._selectedAdvancedTile)),
				{ id: this._selectedAdvancedTile, type: InteractiveElementType.AdvancedTile, state: InteractiveElementState.Selected }
			];
		}
		if (this._selectedStandardTileToCover != null) {
			elements = [
				...elements.filter(
					(el) => !(el.type === InteractiveElementType.OwnStandardTile && el.id === this._selectedStandardTileToCover)
				),
				{
					id: this._selectedStandardTileToCover,
					type: InteractiveElementType.OwnStandardTile,
					state: InteractiveElementState.Selected
				}
			];
		}
		return elements;
	}
}
