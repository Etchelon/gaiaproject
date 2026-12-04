import { ActionType, BuildingType, Race } from '#lib/dto/enums.js';
import type { ActionDto, GameStateDto, InteractionStateDto, PlayerInGameDto } from '#lib/dto/interfaces.js';
import { localizeEnum } from '#lib/utils/localization.js';
import { getHex, type Identifier, type Nullable } from '#lib/utils/miscellanea.js';
import { ActiveView, InteractiveElementState, InteractiveElementType } from '#lib/utils/types.js';
import { ActionWorkflow } from '../action-workflow.base.svelte.js';
import { type Command, CommonCommands, CommonWorkflowStates } from '../types.js';

const WaitingForHex = 0;
const WaitingForChoice = 1;
const WaitingForConfirmation = 2;

const localizeBuilding = (value: number) => localizeEnum(value, 'BuildingType');

interface UpgradeExistingStructureActionDto extends ActionDto {
	Type: ActionType.UpgradeExistingStructure;
	HexId: string;
	TargetBuilding: BuildingType;
	AndPass: boolean;
}

export class UpgradeExistingStructureWorkflow extends ActionWorkflow {
	private _selectedHexId: Nullable<string> = null;
	private _sourceBuilding: BuildingType | null = null;
	private _targetBuilding: BuildingType | null = null;

	constructor(interaction: InteractionStateDto, private readonly _game: GameStateDto, private readonly _player: PlayerInGameDto) {
		super(interaction);
		this.init();
	}

	protected init(): void {
		this.states = [
			{
				id: WaitingForHex,
				message: 'Select a building to upgrade',
				view: ActiveView.Map,
				commands: [CommonCommands.Abort]
			},
			{
				id: WaitingForChoice,
				message: '',
				view: ActiveView.Map
			},
			{
				id: WaitingForConfirmation,
				message: 'Upgrade the selected building?',
				commands: [
					CommonCommands.Cancel,
					{
						text: 'Upgrade & Pass',
						nextState: CommonWorkflowStates.PERFORM_ACTION,
						isPrimary: false,
						data: true
					},
					{
						text: 'Upgrade',
						nextState: CommonWorkflowStates.PERFORM_ACTION,
						isPrimary: true,
						data: false
					}
				]
			}
		];
		this.currentState = this.states[0];
	}

	elementSelected(id: Identifier, type: InteractiveElementType): void {
		if (this.stateId !== WaitingForHex) {
			return;
		}
		if (type !== InteractiveElementType.Hex) {
			return;
		}

		const hexId = id as string;
		if (!hexId) {
			throw new Error('Hex id is empty');
		}
		if (!this.interactionState?.clickableHexes?.some((h) => h.id === hexId)) {
			throw new Error('The selected hex is not clickable!');
		}

		const hex = getHex(hexId, this._game);
		this._selectedHexId = hexId;
		this._sourceBuilding = hex.building.type;
		// The upgrade a spaceship's action owes produces one building, which the server names
		const upgradeTarget = this.interactionState?.upgradeTarget;
		if (upgradeTarget != null) {
			this._targetBuilding = upgradeTarget;
			this.advanceState(
				WaitingForConfirmation,
				`Upgrade ${localizeBuilding(this._sourceBuilding)} to ${localizeBuilding(upgradeTarget)}?`
			);
			return;
		}
		const playerBuildings = this._player.state.buildings;
		const isBescods = this._player.raceId === Race.Bescods;
		const possibleTargets: BuildingType[] = [];
		switch (this._sourceBuilding) {
			case BuildingType.Mine:
				if (playerBuildings.tradingStations < 4) {
					possibleTargets.push(BuildingType.TradingStation);
				}
				break;
			case BuildingType.TradingStation:
				if (isBescods) {
					if (!playerBuildings.academyLeft) {
						possibleTargets.push(BuildingType.AcademyLeft);
					}
					if (!playerBuildings.academyRight) {
						possibleTargets.push(BuildingType.AcademyRight);
					}
				} else {
					if (!playerBuildings.planetaryInstitute) {
						possibleTargets.push(BuildingType.PlanetaryInstitute);
					}
				}

				if (playerBuildings.researchLabs < 3) {
					possibleTargets.push(BuildingType.ResearchLab);
				}
				break;
			case BuildingType.ResearchLab:
				if (isBescods) {
					if (!playerBuildings.planetaryInstitute) {
						possibleTargets.push(BuildingType.PlanetaryInstitute);
					}
					break;
				}

				if (!playerBuildings.academyLeft) {
					possibleTargets.push(BuildingType.AcademyLeft);
				}
				if (!playerBuildings.academyRight) {
					possibleTargets.push(BuildingType.AcademyRight);
				}
				break;
			default:
				throw new Error(`Building of type ${localizeBuilding(this._sourceBuilding)} cannot be upgraded.`);
		}

		if (possibleTargets.length === 0) {
			this._selectedHexId = null;
			this.interactionState!.clickableHexes = this.interactionState!.clickableHexes!.filter((h) => h.id !== hexId);
			this.advanceState(WaitingForHex, 'Choose another building, this cannot be upgraded any further.');
			return;
		}

		if (possibleTargets.length === 1) {
			this._targetBuilding = possibleTargets[0];
			const sourceBuilding = localizeBuilding(this._sourceBuilding);
			const targetBuilding = localizeBuilding(this._targetBuilding);
			this.advanceState(WaitingForConfirmation, `Upgrade ${sourceBuilding} to ${targetBuilding}?`);
			return;
		}

		const message = 'Upgrade to';
		const commands = possibleTargets.map((type_) => ({
			nextState: WaitingForConfirmation,
			text: localizeBuilding(type_),
			data: type_
		}));
		this.advanceState(WaitingForChoice, message, commands);
	}

	advanceState(next: Nullable<number> = null, message: Nullable<string> = null, commands: Nullable<Command[]> = null): void {
		if (next !== WaitingForConfirmation || this._targetBuilding == null) {
			super.advanceState(next, message, commands);
			return;
		}

		let commands_ = [...this.states.find((s) => s.id === WaitingForConfirmation)!.commands!];
		// A tech tile follows the upgrade, so it cannot end the turn: "Upgrade & Pass" is never offered then. Were it sent, the
		// server would drop AndPass for a research lab or an academy (UpgradeExistingStructureActionViewModel) and the engine
		// would refuse it for the Space Giants' institute
		if (this.takesATechTile(this._targetBuilding)) {
			commands_ = commands_.filter((c) => !(c.nextState === CommonWorkflowStates.PERFORM_ACTION && c.data === true));
		}
		super.advanceState(next, message, commands_);
	}

	/**
	 * A research lab or an academy takes a tech tile at once (RB p.13), and so does the Space Giants' planetary institute
	 * (LF p.13). Mirrors the engine's UpgradeExistingStructureActionHandler.TakesATechTile, whose faction rule lives in
	 * NewFactions.InstituteGivesATechTile.
	 */
	private takesATechTile(target: BuildingType): boolean {
		if ([BuildingType.ResearchLab, BuildingType.AcademyLeft, BuildingType.AcademyRight].includes(target)) {
			return true;
		}
		return target === BuildingType.PlanetaryInstitute && this._player.raceId === Race.SpaceGiants;
	}

	handleCommand(command: Command): ActionDto | null {
		if (command.nextState === CommonWorkflowStates.ABORT) {
			this.cancelAction();
			return null;
		}

		switch (command.nextState) {
			case WaitingForConfirmation:
				this._targetBuilding = command.data as BuildingType;
				this.advanceState(
					WaitingForConfirmation,
					`Upgrade ${localizeBuilding(this._sourceBuilding!)} to ${localizeBuilding(this._targetBuilding)}?`
				);
				return null;
			case CommonWorkflowStates.RESET:
				this._selectedHexId = null;
				this._sourceBuilding = null;
				this._targetBuilding = null;
				this.advanceState(WaitingForHex);
				return null;
			case CommonWorkflowStates.CANCEL:
				this._targetBuilding = null;
				this.advanceState(WaitingForHex);
				return null;
			case CommonWorkflowStates.PERFORM_ACTION:
				const action: UpgradeExistingStructureActionDto = {
					Type: ActionType.UpgradeExistingStructure,
					HexId: this._selectedHexId!,
					TargetBuilding: this._targetBuilding!,
					AndPass: command.data as boolean
				};
				return action;
			default:
				throw new Error(`State ${command.nextState} not handled.`);
		}
	}

	protected getInteractiveElements() {
		const elements = super.getInteractiveElements();
		if (this._selectedHexId == null) {
			return elements;
		}

		return [
			...elements.filter((el) => !(el.type === InteractiveElementType.Hex && el.id === this._selectedHexId)),
			{ id: this._selectedHexId, type: InteractiveElementType.Hex, state: InteractiveElementState.Selected }
		];
	}
}
