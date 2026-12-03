import { ActionType, PlanetType } from '#lib/dto/enums.js';
import type { ActionDto, GameStateDto, InteractionStateDto } from '#lib/dto/interfaces.js';
import { getHex, type Identifier, type Nullable } from '#lib/utils/miscellanea.js';
import { ActiveView, InteractiveElementState, InteractiveElementType } from '#lib/utils/types.js';
import { ActionWorkflow } from '../action-workflow.base.svelte.js';
import { type Command, CommonCommands, CommonWorkflowStates } from '../types.js';

const WaitingForHex = 0;
const WaitingForConfirmation = 1;

interface ColonizePlanetActionDto extends ActionDto {
	Type: ActionType.ColonizePlanet;
	HexId: string;
	AndPass: boolean;
}

export class ColonizePlanetWorkflow extends ActionWorkflow {
	private _selectedHexId: Nullable<string> = null;

	constructor(interaction: InteractionStateDto, private readonly _game: GameStateDto) {
		super(interaction);
		this.init();
	}

	protected init(): void {
		this.states = [
			{
				id: WaitingForHex,
				message: 'Select a planet to colonize',
				commands: [CommonCommands.Abort],
				view: ActiveView.Map
			},
			{
				id: WaitingForConfirmation,
				message: 'Colonize the selected hex?',
				commands: [
					CommonCommands.Cancel,
					{
						text: 'Build & Pass',
						nextState: CommonWorkflowStates.PERFORM_ACTION,
						isPrimary: false,
						data: true
					},
					{
						text: 'Build',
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
		this._selectedHexId = id as string;
		let message: Nullable<string> = null;
		const hexDto = this.interactionState?.clickableHexes?.find((h) => h.id === id)!;
		const newPlanet = this.newPlanetMessage(id as string);
		if (newPlanet !== null) {
			message = hexDto.requiredQics ? `Spend ${hexDto.requiredQics} QICs to boost range. ${newPlanet}` : newPlanet;
		} else if (hexDto.requiredQics) {
			message = `Spend ${hexDto.requiredQics} QICs to boost range and colonize the selected hex?`;
		}

		this.advanceState(null, message);
	}

	/** What a mine on a new planet of the Lost Fleet costs besides the usual; a Lantids mine beside another player's is the base game's */
	private newPlanetMessage(hexId: string): Nullable<string> {
		const hex = getHex(hexId, this._game);
		if (hex.building) {
			return null;
		}
		switch (hex.planetType) {
			case PlanetType.Asteroids:
				// LF p.14: the Eclipse's mine is free and needs no Gaiaformer
				return this.interactionState?.freeAsteroidMine
					? "Build the Eclipse's free mine on the asteroids? No Gaiaformer is needed."
					: 'Build a mine on the asteroids? One of your Gaiaformers is retired for the rest of the game.';
			case PlanetType.Protoplanet:
				return 'Build a mine on the protoplanet? It takes 3 terraforming steps and gives 6 VP.';
			default:
				return null;
		}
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
				this._selectedHexId = null;
				this.advanceState(WaitingForHex);
				return null;
			case CommonWorkflowStates.PERFORM_ACTION:
				const action: ColonizePlanetActionDto = {
					Type: ActionType.ColonizePlanet,
					HexId: this._selectedHexId!,
					AndPass: command.data as boolean
				};
				return action;
			default:
				throw new Error(`State ${command.nextState} not handled.`);
		}
	}

	protected getInteractiveElements() {
		const elements = super.getInteractiveElements();
		if (this._selectedHexId != null) {
			return [
				...elements.filter((el) => !(el.type === InteractiveElementType.Hex && el.id === this._selectedHexId)),
				{ id: this._selectedHexId, type: InteractiveElementType.Hex, state: InteractiveElementState.Selected }
			];
		}
		return elements;
	}
}
