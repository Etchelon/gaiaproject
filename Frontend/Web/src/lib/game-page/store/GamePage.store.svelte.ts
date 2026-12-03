import { isHttpError } from '@sveltejs/kit';
import { tick } from 'svelte';
import type { ActionDto, AvailableActionDto, GameStateDto, MapDto, PlayerInGameDto, RoundBoosterTileDto } from '#lib/dto/interfaces.js';
import { checkFederation, performAction, rollbackGame, type FederationCheckAnswer } from '#lib/remote/game.remote.js';
import { by, partition } from '#lib/utils/collections.js';
import { isLastRound, type Nullable } from '#lib/utils/miscellanea.js';
import { ActionType } from '#lib/dto/enums.js';
import { ActiveView, type LoadingStatus } from '#lib/utils/types.js';
import { MovePlayer } from '../animation/MovePlayer.svelte.js';
import { shipLookup, type ShipLookup } from '../moves/event-parts.js';
import { diffLogs, entriesToPlayLive, latestActionId, type LogEntry } from '../moves/log-entries.js';
import { SeenTracker } from '../seen/SeenTracker.svelte.js';
import type { ActionWorkflow } from '../workflows/action-workflow.base.svelte.js';
import type { Command, WorkflowState } from '../workflows/types.js';
import { fromAction, fromDecision } from '../workflows/utils.js';

/** The live updates' connection, as the page shows it: see GamePageLive.service.ts. */
export type ConnectionState = 'disconnected' | 'connecting' | 'connected' | 'disconnecting';

/**
 * The move the page starts by itself on the viewer's turn: the only action offered, or the mine (or Gaia project) a
 * terraform action or booster still owes when the server offers Conversions beside it.
 */
const singleMove = (actions: AvailableActionDto[]): AvailableActionDto | null => {
	if (actions.length === 1) return actions[0];
	const moves = actions.filter((a) => a.type !== ActionType.Conversions);
	const owed = moves.length === 1 && actions.length === 2 && [ActionType.ColonizePlanet, ActionType.StartGaiaProject].includes(moves[0].type);
	return owed ? moves[0] : null;
};

/**
 * The game page's state: the view of the game it shows (replaced only by gameUpdated, never by an equal view), what the
 * page says around it, the move being built (activeWorkflow) and the player's own action and rollback.
 */
export class GamePageStore {
	game = $state.raw<GameStateDto>(null!);
	currentUserId = $state<Nullable<string>>(null);
	statusMessage = $state('');
	activeView = $state(ActiveView.Map);
	/** the move being built, if any: the old page's activeWorkflow */
	activeWorkflow = $state.raw<ActionWorkflow | null>(null);
	/** the board elements the move being built makes clickable or selected */
	interactiveElements = $derived(this.activeWorkflow?.state.interactiveElements ?? []);
	/** the status bar's buttons: the commands of the move being built */
	availableCommands = $derived(this.activeWorkflow?.state.commands ?? []);
	availableActions = $state.raw<AvailableActionDto[]>([]);
	/** the view whose owed mine the viewer aborted: until a new view, the page lists the actions instead of opening it again */
	#abortedMoveOf: GameStateDto | null = null;
	actionProgress = $state<LoadingStatus>('idle');
	rollbackProgress = $state<LoadingStatus>('idle');
	isCheckingFederation = $state(false);
	connectionState = $state<ConnectionState>('disconnected');
	/** the ids of the users who have the page open (the channel's presence) */
	onlineUsers = $state.raw<string[]>([]);
	/** plays the moves a new view brings on the board */
	readonly animation = new MovePlayer(() => this.game);
	/** the move being played, announced in the status bar for a moment */
	announcement = $state.raw<LogEntry | null>(null);
	#announcementTimer: ReturnType<typeof setTimeout> | undefined;
	/** the last move the viewer has seen: what they missed when they come back, and the moves the page shows them */
	readonly seen: SeenTracker;

	/**
	 * requestFetch: asks for a fetch of the game, once the store's own action or rollback was answered as handled (the
	 * mover never waits for the live updates)
	 */
	constructor(
		game: GameStateDto,
		currentUserId: Nullable<string>,
		private readonly requestFetch: () => void
	) {
		this.game = game;
		this.currentUserId = currentUserId;
		this.seen = new SeenTracker(game.id, currentUserId !== null && game.players.some((p) => p.id === currentUserId));
	}

	//#region Derived state

	currentPlayer = $derived(this.game.players.find((p) => p.id === this.currentUserId));
	activePlayer = $derived(this.game.activePlayer);
	// The old store compared with null, which find() never returns: a spectator is a viewer who is not a player
	isSpectator = $derived(this.currentPlayer === undefined);
	/** the players in the order of the boxes: the viewer first, then who plays after them */
	players = $derived.by((): PlayerInGameDto[] => {
		const game = this.game;
		if (this.isSpectator) return game.players;

		const currentPlayerIndex = game.players.findIndex((p) => p.id === this.currentPlayer?.id);
		if (currentPlayerIndex === 0) return game.players;

		// Until all players have selected a race and have the state object, keep the initial order
		const allPlayersAreSetup = game.players.every((p) => p.state !== null && p.state !== undefined);
		if (!allPlayersAreSetup) return game.players;

		// Ported as it was: playerHasPassed is a list, so always truthy
		const allPlayers = game.players.toSorted(by((p) => p.state.currentRoundTurnOrder));
		const [active, havePassed] = partition(allPlayers, (p) => game.players.indexOf(p) < currentPlayerIndex);
		const playerHasPassed = this.currentPlayer?.state.hasPassed ? havePassed : active;
		const playersToPartition = playerHasPassed ? havePassed : active;
		const [before, fromCurrentPlayer] = partition(playersToPartition, (p) => game.players.indexOf(p) < currentPlayerIndex);
		return [...fromCurrentPlayer, ...before, ...(playerHasPassed ? active : havePassed)];
	});
	sortedActivePlayers = $derived(
		this.players
			.map((p, index) => ({ p, order: p.state?.currentRoundTurnOrder ?? index }))
			.filter(({ p }) => !p.state?.hasPassed)
			.toSorted(by(({ order }) => order))
			.map(({ p }) => p)
	);
	sortedPassedPlayers = $derived.by(() => {
		const lastRound = isLastRound(this.game);
		return this.players
			.map((p, index) => ({ p, order: (lastRound ? p.state?.currentRoundTurnOrder : p.state?.nextRoundTurnOrder) ?? index }))
			.filter(({ p }) => p.state?.hasPassed ?? false)
			.toSorted(by(({ order }) => order))
			.map(({ p }) => p);
	});
	/** the ship on each hex that has one, for the logs to name an explored ship: empty, and never looked for, without ships */
	shipsByHex = $derived.by((): ShipLookup => (this.game.boardState.ships ? shipLookup(this.game.boardState.map) : new Map()));
	/** the players' boosters (the viewer's first), then the boosters nobody took */
	allRoundBoosters = $derived.by((): RoundBoosterTileDto[] => {
		const taken = this.game.players
			.filter((p) => p.state?.roundBooster !== null && p.state?.roundBooster !== undefined)
			.toSorted(by((p) => (p.id === this.currentPlayer?.id ? 0 : 1)))
			.map((p) => ({
				id: p.state.roundBooster.id,
				isTaken: true,
				player: {
					id: p.id,
					username: p.username,
					avatarUrl: '',
					raceId: p.raceId,
					raceName: null,
					color: null,
					points: p.state.points,
					isActive: p.isActive,
					placement: null
				},
				used: p.state.roundBooster.used
			}));
		return [...taken, ...this.game.boardState.availableRoundBoosters];
	});
	isExecutingAction = $derived(this.actionProgress === 'loading');

	//#endregion

	/**
	 * What the page does with the view it shows (the old page's reactive block; the page skips it while a move is being
	 * built): the winners of a game that ended, why somebody else is to play, or, on the viewer's turn, the move their
	 * pending decision or single action starts, else "You should take an action". True on the viewer's turn.
	 */
	showView = (): boolean => {
		this.clearStatus();
		if (this.game.ended !== null) {
			this.setStatusMessage(gameOverMessage(this.game));
			return false;
		}

		const activePlayer = this.game.activePlayer;
		if (!activePlayer) return false;

		const isActivePlayer = activePlayer.id === this.currentPlayer?.id;
		if (this.isSpectator || !isActivePlayer) {
			this.closeWorkflow();
			this.setStatusMessage(activePlayer.reason);
			return false;
		}

		let workflow: ActionWorkflow | null = null;
		if (activePlayer.pendingDecision) {
			workflow = fromDecision(this.currentPlayer!.id, this.game, activePlayer.pendingDecision);
		} else {
			const move = this.#abortedMoveOf === this.game ? null : singleMove(activePlayer.availableActions ?? []);
			if (move) {
				// Aborting the move goes back to every action offered, Conversions included
				this.availableActions = activePlayer.availableActions!;
				workflow = fromAction(this.currentPlayer!.id, this.game, move, this);
			}
		}

		if (!workflow) {
			this.setWaitingForAction(activePlayer.availableActions);
			return true;
		}

		this.startWorkflow(workflow);
		return true;
	};

	clearStatus = () => {
		this.activeView = ActiveView.Map;
		this.statusMessage = '';
	};

	//#region The move being built

	/** The page follows the workflow's steps; when it switches to another action (or is cancelled) a new one starts. */
	startWorkflow = (workflow: ActionWorkflow) => {
		workflow.onStateChange = this.setStatusFromWorkflow;
		workflow.onSwitchToAction = (actionType) => {
			this.closeWorkflow();
			if (actionType === null) {
				// a dropped move makes the page show the view again: an owed mine offered beside Conversions must not reopen
				if (this.availableActions.length > 1) this.#abortedMoveOf = this.game;
				this.setWaitingForAction();
				return;
			}

			const action = this.availableActions.find((act) => act.type === actionType)!;
			this.startWorkflow(fromAction(this.currentPlayer!.id, this.game, action, this));
		};
		this.activeWorkflow = workflow;
		this.setStatusFromWorkflow(workflow.state);
	};

	/** The move being built is dropped (a new view arrived, or another one starts): the page no longer follows it. */
	closeWorkflow = () => {
		const workflow = this.activeWorkflow;
		if (!workflow) return;

		workflow.onStateChange = () => {};
		workflow.onSwitchToAction = () => {};
		this.activeWorkflow = null;
	};

	/** A status bar command, a dialog's button: the workflow answers with the action to send, if any. */
	handleCommand = (command: Command) => {
		const workflow = this.activeWorkflow;
		if (!workflow) throw new Error('How can you issue a command without an active workflow?!');

		const action = workflow.handleCommand(command);
		if (action) void this.executePlayerAction(action);
	};

	/** The mouse entered (or left, null) a status bar command: the workflow may preview it. */
	commandHovered = (command: Nullable<Command>) => {
		this.activeWorkflow?.commandHovered(command);
	};

	setStatusFromWorkflow = (state: WorkflowState) => {
		this.statusMessage = state.message;
		if (state.view !== undefined) this.activeView = state.view;
	};

	//#endregion

	//#region The player's own action and rollback

	/**
	 * Sends the move (Action/{id}). Never twice: while one is out the status bar shows "Executing..." and no command. A
	 * handled move refreshes the game itself, which clears the mark; a refused one says why and keeps the move.
	 */
	executePlayerAction = async (action: ActionDto) => {
		if (this.actionProgress === 'loading') return;

		this.actionProgress = 'loading';
		try {
			const result = await performAction({ gameId: this.game.id, action: { ...action } });
			if (!result?.handled) throw new Error(result?.errorMessage ?? '');
			this.requestFetch();
		} catch (err) {
			this.actionProgress = 'idle';
			this.statusMessage = errorMessage(err);
		}
	};

	/**
	 * Asks the server whether the selection is legal (CheckFederation/{id}). One call at a time: a second one while the
	 * first is out resolves to null. A failed call says so as a refusal.
	 */
	checkFederation = async (selectedBuildings: string[], selectedSatellites: string[]): Promise<FederationCheckAnswer | null> => {
		if (this.isCheckingFederation) return null;

		this.isCheckingFederation = true;
		try {
			return await checkFederation({ gameId: this.game.id, selectedBuildings, selectedSatellites });
		} catch {
			return { valid: false, errorMessage: 'Could not check the federation, try again' };
		} finally {
			this.isCheckingFederation = false;
		}
	};

	/** The creator rolls the game back to just after the given action; the page refreshes the game itself. */
	rollbackGameAtAction = async (actionId: number) => {
		if (this.rollbackProgress === 'loading') return;

		this.rollbackProgress = 'loading';
		try {
			await rollbackGame({ gameId: this.game.id, actionId });
			this.rollbackProgress = 'success';
			this.requestFetch();
		} catch {
			this.rollbackProgress = 'failure';
			this.statusMessage = 'Rollback failed';
		}
	};

	//#endregion

	/**
	 * A new view of the game (never an equal one: see GameFetchQueue), shown at once. With the tab visible, the moves it
	 * brings play on the board (nothing waits for them, and a view with none lets the playing move finish) and are
	 * reported as seen; a rollback, or a view that arrives in a
	 * hidden tab, shows the board as it is, with no glow and no outline. While the page checks what the player missed or
	 * shows the recap (seen.busy) nothing plays and nothing is reported, and the recap's glow stays.
	 */
	gameUpdated = (game: GameStateDto) => {
		this.clearLoadingMarks();
		const busy = this.seen.busy;
		const diff = document.visibilityState === 'visible' ? diffLogs(this.game.gameLogs, game.gameLogs) : null;
		const entries = diff?.kind === 'new' && !busy ? entriesToPlayLive(diff.entries, game.players.some((p) => p.automa)) : [];
		// read before the new view is drawn: the pieces the moves take from the board are gone from it
		const sources = this.animation.sourcesOf(entries);
		if (diff?.kind === 'new' || (diff === null && busy)) {
			// a view that brings no move to play (the end of a turn, which logs nothing) leaves the running one alone
			if (busy || entries.length > 0) this.animation.finishNow();
		} else {
			this.animation.clear();
			this.dismissAnnouncement();
		}
		if (diff?.kind === 'rollback') this.seen.rolledBack(latestActionId(game.gameLogs));
		this.game = game;
		if (game.ended !== null) this.statusMessage = gameOverMessage(game);
		this.seen.report(latestActionId(game.gameLogs));
		if (entries.length === 0) return;

		// the board of the new view is drawn first: the flights land on its elements
		void tick().then(() => this.animation.play(entries, { sources, onEntry: this.announce }));
	};

	/**
	 * The page was opened, or the tab came back to the foreground: one missed turn plays again on the board (with its
	 * announcements), two or more open the recap (seen.recap); what the page shows is then reported as seen.
	 */
	comeBack = async () => {
		const missed = await this.seen.check();
		// as in live play, an entry without events (an old game's) plays nothing
		const entries = missed?.play.filter((entry) => entry.events.length > 0) ?? [];
		if (entries.length > 0) void this.animation.play(entries, { rebuilt: true, onEntry: this.announce });
		this.seen.report(latestActionId(this.game.gameLogs));
	};

	/** Shows the entry in the status bar instead of the status message; it replaces the one shown and clears after 3 s */
	announce = (entry: LogEntry) => {
		// The viewer's own moves are not announced: they know what they did
		if (!entry.isSystem && this.currentPlayer && entry.player === this.currentPlayer.username) return;

		clearTimeout(this.#announcementTimer);
		this.announcement = entry;
		this.#announcementTimer = setTimeout(() => (this.announcement = null), 3000);
	};

	/** A rollback or a hidden-tab update: no move is announced */
	private dismissAnnouncement = () => {
		clearTimeout(this.#announcementTimer);
		this.announcement = null;
	};

	clearLoadingMarks = () => {
		this.actionProgress = 'idle';
		this.rollbackProgress = 'idle';
	};

	setActiveView = (view: ActiveView) => {
		this.activeView = view;
	};

	setStatusMessage = (message: string) => {
		this.activeView = ActiveView.Map;
		this.statusMessage = message;
	};

	setWaitingForAction = (actions?: AvailableActionDto[]) => {
		this.statusMessage = 'You should take an action';
		this.activeView = ActiveView.Map;
		if (actions) this.availableActions = actions;
	};

	//#region Sector adjustments (the setup's first move changes the shown map before it is sent)

	rotateSector = (id: string, rotation: number) => {
		const game = structuredClone(this.game);
		const sector = game.boardState.map.sectors.find((s) => s.id === id);
		if (!sector) throw new Error(`Sector with id ${id} not found.`);

		sector.rotation = rotation;
		this.game = game;
	};

	resetSectors = (map: MapDto) => {
		const game = structuredClone(this.game);
		game.boardState.map = map;
		this.game = game;
	};

	//#endregion

	//#region Live updates

	setConnected = () => {
		this.connectionState = 'connected';
	};

	setConnecting = () => {
		this.connectionState = 'connecting';
	};

	setDisconnected = () => {
		this.connectionState = 'disconnected';
	};

	setDisconnecting = () => {
		this.connectionState = 'disconnecting';
	};

	setOnlineUsers = (userIds: string[]) => {
		this.onlineUsers = userIds;
	};

	//#endregion
}

function errorMessage(err: unknown): string {
	if (isHttpError(err)) return err.body.message;
	return err instanceof Error ? err.message : String(err);
}

function gameOverMessage(game: GameStateDto) {
	const winnersNames = game.players.filter((p) => p.placement === 1).map((p) => p.username);
	return `Game over. ${winnersNames.join(', ')} won!`;
}
