import { ActionType, type FederationTokenType } from '#lib/dto/enums.js';
import type { ActionDto, AvailableActionDto, FormFederationInfoDto, GameStateDto, HexDto } from '#lib/dto/interfaces.js';
import type { Identifier } from '#lib/utils/miscellanea.js';
import { ActiveView, InteractiveElementState, InteractiveElementType } from '#lib/utils/types.js';
import { ActionWorkflow } from '../action-workflow.base.svelte.js';
import { type Command, CommonCommands, CommonWorkflowStates, type InteractiveElement } from '../types.js';
import { closeManualSelection, FEDERATION_COLORS, pickAt, pickingRings, suggestionsAt } from './federation-picking.js';

const Picking = 0;
const Manual = 1;
const Token = 2;
const Confirm = 3;

// the commands' own ids, none of them a state
const PickSuggestion = 10;
const SelectManually = 11;
const ChooseToken = 12;
const ShowSuggestions = 13;
const Back = 14;

interface FormFederationActionDto extends ActionDto {
	Type: ActionType.FormFederation;
	SelectedBuildings: string[];
	SelectedSatellites: string[];
	SelectedFederationToken: FederationTokenType;
}

/**
 * Forming a federation: pick one of the server's suggestions (on the map or in the status bar) or select the hexes by
 * hand, which the server checks; then the token, then the confirmation. The engine alone judges the federation.
 */
export class FormFederationWorkflow extends ActionWorkflow {
	private readonly _info: FormFederationInfoDto;
	private readonly _hexes: Map<string, HexDto>;
	private readonly _startState: number;
	// the step being shown: the base class computes the interactive elements before it switches to the new state
	private _step = Picking;
	private _picked: number | null = null;
	private _hovered: number | null = null;
	private readonly _selectedGroups = new Set<number>();
	private readonly _selectedSatellites = new Set<string>();
	private _manualError: string | null = null;
	/** where "Back" leads from the token: Picking or Manual, null when the flow started at the token */
	private _tokenFrom: number | null = null;
	private _buildings: string[] = [];
	private _satellites: string[] = [];
	private _selectedFederationToken: FederationTokenType | null = null;

	constructor(action: AvailableActionDto, private readonly _game: GameStateDto) {
		super(action.interactionState);
		this._info = JSON.parse(action.additionalData) as FormFederationInfoDto;
		this._hexes = new Map(_game.boardState.map.sectors.flatMap((s) => s.hexes).map((h) => [h.id, h]));
		this._startState = this._info.CanTakeMoreTokens ? Token : this._info.Suggestions.length === 0 ? Manual : Picking;
		this.init();
		this.goto(this._startState);
	}

	protected init(): void {
		this.states = [
			{ id: Picking, message: '', view: ActiveView.Map },
			{ id: Manual, message: '', view: ActiveView.Map },
			{ id: Token, message: 'Select an available Federation token', view: ActiveView.ScoringBoard },
			{
				id: Confirm,
				message: 'Proceed with forming the Federation you selected?',
				commands: [CommonCommands.Reset, CommonCommands.Cancel, CommonCommands.Confirm]
			}
		];
	}

	/** moves to another step: the hover and a refused check's reason belong to the step left */
	private goto(state: number): void {
		this._hovered = null;
		this._manualError = null;
		if (state === Token) {
			this._selectedFederationToken = null;
			// a ship's token is taken on the Ships view, beside those of the supply
			this.interactionState = {
				clickableFederations: [
					...this._game.boardState.availableFederations.filter((fed) => fed.remaining > 0).map((fed) => fed.type),
					...(this._info.ShipTokens ?? [])
				]
			};
		}
		this.show(state);
	}

	/** shows the step again, with its message, commands and elements worked out anew */
	private show(state: number): void {
		this._step = state;
		switch (state) {
			case Picking:
				this.advanceState(Picking, this.pickingMessage(), this.pickingCommands());
				return;
			case Manual:
				this.advanceState(Manual, this.manualMessage(), this.manualCommands());
				return;
			case Token:
				this.advanceState(
					Token,
					this._info.ShipTokens?.length ? 'Select an available Federation token (the Ships view has more)' : null,
					this._tokenFrom === null ? [CommonCommands.Abort] : [{ nextState: Back, text: 'Back' }]
				);
				return;
			default:
				this.advanceState(state);
		}
	}

	private pickingMessage(): string {
		let message = 'Pick a federation';
		if (this._info.MoreSuggestionsExist) message += ' (more exist: use Select manually)';
		if (!this._info.SearchComplete) message += ' (more may exist: use Select manually)';
		return message;
	}

	private pickingCommands(): Command[] {
		const commands: Command[] = this._info.Suggestions.map((_, i) => ({
			nextState: PickSuggestion,
			text: `Federation ${i + 1}`,
			shortText: `${i + 1}`,
			color: FEDERATION_COLORS[i],
			data: i
		}));
		commands.push({ nextState: SelectManually, text: 'Select manually' }, CommonCommands.Abort);
		// always there, so that a pick does not move the buttons under the mouse onto another federation's
		commands.push({ nextState: ChooseToken, text: 'Choose token', isPrimary: true, disabled: this._picked === null });
		return commands;
	}

	private manualSelection() {
		return closeManualSelection(this._info.Groups, this._hexes, this._selectedGroups, this._selectedSatellites);
	}

	/** every hex of every group in the selection, those a satellite brings in included */
	private manualBuildings(): string[] {
		return [...this.manualSelection().groups].toSorted((a, b) => a - b).flatMap((i) => this._info.Groups[i].HexIds);
	}

	private manualMessage(): string {
		if (this._manualError !== null) return this._manualError;

		const power = [...this.manualSelection().groups].reduce((sum, i) => sum + this._info.Groups[i].PowerValue, 0);
		const counts = `Power ${power} / ${this._info.RequiredPower} - Satellites ${this._selectedSatellites.size} (you can pay for ${this._info.MaxSatellites})`;
		return this._info.Suggestions.length === 0 ? `The suggestions could not be worked out: select the federation yourself. ${counts}` : counts;
	}

	private manualCommands(): Command[] {
		const commands: Command[] = [{ nextState: ChooseToken, text: 'Choose token', isPrimary: true }];
		if (this._info.Suggestions.length > 0) commands.push({ nextState: ShowSuggestions, text: 'Suggestions' });
		commands.push(CommonCommands.Abort);
		return commands;
	}

	elementSelected(id: Identifier, type: InteractiveElementType): void {
		if (this._step === Picking && type === InteractiveElementType.Hex) {
			const next = pickAt(this._info.Suggestions, this._picked, id as string);
			if (next !== null) this.pick(next);
			return;
		}
		if (this._step === Manual && type === InteractiveElementType.Hex) {
			this.toggleManual(id as string);
			return;
		}
		if (this._step === Token && type === InteractiveElementType.FederationToken) {
			this._selectedFederationToken = id as FederationTokenType;
			this.goto(Confirm);
		}
	}

	elementHovered(id: Identifier | null, type: InteractiveElementType): void {
		if (this._step !== Picking) return;

		const at = id !== null && type === InteractiveElementType.Hex ? suggestionsAt(this._info.Suggestions, id as string) : [];
		this.hover(at.length === 1 ? at[0] : null);
	}

	commandHovered(command: Command | null): void {
		if (this._step !== Picking) return;

		this.hover(command?.nextState === PickSuggestion ? (command.data as number) : null);
	}

	private hover(suggestion: number | null): void {
		if (suggestion === this._hovered) return;

		this._hovered = suggestion;
		this.show(Picking);
	}

	private pick(suggestion: number): void {
		if (suggestion === this._picked) return;

		this._picked = suggestion;
		this._hovered = null;
		this.show(Picking);
	}

	/** a click on a group's hex toggles the group (not one a satellite pulls in); on a space hex, the satellite */
	private toggleManual(hexId: string): void {
		if (this.store?.isCheckingFederation) return;

		const group = this._info.Groups.findIndex((g) => g.HexIds.includes(hexId));
		if (group !== -1) {
			if (this.manualSelection().forced.has(group)) return;
			if (!this._selectedGroups.delete(group)) this._selectedGroups.add(group);
		} else if (!this._selectedSatellites.delete(hexId)) {
			this._selectedSatellites.add(hexId);
		}
		this._manualError = null;
		this.show(Manual);
	}

	/** the server checks the selection; the workflow moves on when the answer comes, if it is still the one shown */
	private checkManualSelection(): void {
		const buildings = this.manualBuildings();
		const satellites = [...this._selectedSatellites];
		void this.store!.checkFederation(buildings, satellites).then((answer) => {
			if (answer === null || this.store?.activeWorkflow !== this || this._step !== Manual) return;

			if (answer.valid) {
				this.chooseToken(Manual, buildings, satellites);
				return;
			}
			this._manualError = answer.errorMessage ?? 'This federation cannot be formed';
			this.show(Manual);
		});
	}

	private chooseToken(from: number, buildings: string[], satellites: string[]): void {
		this._tokenFrom = from;
		this._buildings = buildings;
		this._satellites = satellites;
		this.goto(Token);
	}

	handleCommand(command: Command): ActionDto | null {
		switch (command.nextState) {
			case CommonWorkflowStates.ABORT:
				this.cancelAction();
				return null;
			case PickSuggestion:
				this.pick(command.data as number);
				return null;
			case SelectManually:
				this.goto(Manual);
				return null;
			case ShowSuggestions:
				this.goto(Picking);
				return null;
			case ChooseToken:
				if (this._step === Manual) {
					this.checkManualSelection();
				} else if (this._picked !== null) {
					const suggestion = this._info.Suggestions[this._picked];
					this.chooseToken(Picking, suggestion.Buildings, suggestion.Satellites);
				}
				return null;
			case Back:
				this.goto(this._tokenFrom ?? this._startState);
				return null;
			case CommonWorkflowStates.RESET:
				this._picked = null;
				this._selectedGroups.clear();
				this._selectedSatellites.clear();
				this._tokenFrom = null;
				this._buildings = [];
				this._satellites = [];
				this.goto(this._startState);
				return null;
			case CommonWorkflowStates.CANCEL:
				this.goto(Token);
				return null;
			case CommonWorkflowStates.PERFORM_ACTION: {
				const action: FormFederationActionDto = {
					Type: ActionType.FormFederation,
					SelectedBuildings: this._buildings,
					SelectedSatellites: this._satellites,
					SelectedFederationToken: this._selectedFederationToken!
				};
				return action;
			}
			default:
				throw new Error(`State ${command.nextState} not handled.`);
		}
	}

	protected getInteractiveElements(): InteractiveElement[] {
		switch (this._step) {
			case Picking:
				return pickingRings(this._info.Suggestions, this._picked, this._hovered);
			case Manual:
				return this.manualElements();
			default:
				return this.tokenElements();
		}
	}

	/**
	 * The hexes of the groups and the free space hexes, clickable. Those in the selection get the selected colour as a
	 * coloured ring, so that a second click can remove them (a Selected element is not clickable).
	 */
	private manualElements(): InteractiveElement[] {
		const selected = new Set([...this.manualBuildings(), ...this._selectedSatellites]);
		const hexIds = [...new Set([...this._info.Groups.flatMap((g) => g.HexIds), ...this._info.SatelliteHexes])];
		return hexIds.map((id) => ({
			id,
			type: InteractiveElementType.Hex,
			state: InteractiveElementState.Enabled,
			colors: selected.has(id) ? ['var(--selected-color)'] : undefined
		}));
	}

	/** the tokens to take, the chosen one selected, and the federation's hexes selected */
	private tokenElements(): InteractiveElement[] {
		const token = this._selectedFederationToken;
		const tokens = super
			.getInteractiveElements()
			.filter((el) => !(el.type === InteractiveElementType.FederationToken && el.id === token));
		if (token !== null) tokens.push({ id: token, type: InteractiveElementType.FederationToken, state: InteractiveElementState.Selected });
		const hexes = [...this._buildings, ...this._satellites].map((id) => ({
			id,
			type: InteractiveElementType.Hex,
			state: InteractiveElementState.Selected
		}));
		return [...tokens, ...hexes];
	}
}
