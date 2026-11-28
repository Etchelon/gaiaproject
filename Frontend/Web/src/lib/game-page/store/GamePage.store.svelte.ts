import type { AvailableActionDto, GameStateDto, PlayerInGameDto, RoundBoosterTileDto } from '#lib/dto/interfaces.js';
import { by, partition } from '#lib/utils/collections.js';
import { isLastRound, type Nullable } from '#lib/utils/miscellanea.js';
import { ActiveView, type LoadingStatus } from '#lib/utils/types.js';
import type { InteractiveElement } from '../workflows/types.js';

/** The live updates' connection, as the page shows it: see GamePageLive.service.ts. */
export type ConnectionState = 'disconnected' | 'connecting' | 'connected' | 'disconnecting';

/**
 * The game page's state: the view of the game it shows (replaced only by gameUpdated, never by an equal view) and what
 * the page says around it. The read side of the old site's store; actions, rollback, notes and the workflows' status
 * are the interactive half's.
 */
export class GamePageStore {
	game = $state.raw<GameStateDto>(null!);
	currentUserId = $state<Nullable<string>>(null);
	statusMessage = $state('');
	activeView = $state(ActiveView.Map);
	/** the board elements the move being built makes clickable or selected */
	interactiveElements = $state.raw<InteractiveElement[]>([]);
	availableActions = $state.raw<AvailableActionDto[]>([]);
	actionProgress = $state<LoadingStatus>('idle');
	rollbackProgress = $state<LoadingStatus>('idle');
	connectionState = $state<ConnectionState>('disconnected');
	/** the ids of the users who have the page open (the channel's presence) */
	onlineUsers = $state.raw<string[]>([]);

	constructor(game: GameStateDto, currentUserId: Nullable<string>) {
		this.game = game;
		this.currentUserId = currentUserId;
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
	 * What the page says about the view it shows (the old page's reactive block, before any workflow): the winners of a
	 * game that ended, why somebody else is to play, or that the viewer should take an action. True on the viewer's turn.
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
			this.setStatusMessage(activePlayer.reason);
			return false;
		}

		this.setWaitingForAction(activePlayer.availableActions);
		return true;
	};

	clearStatus = () => {
		this.activeView = ActiveView.Map;
		this.statusMessage = '';
	};

	/** A new view of the game (never an equal one: see GameFetchQueue). */
	gameUpdated = (game: GameStateDto) => {
		this.clearLoadingMarks();
		this.game = game;
		if (game.ended !== null) this.statusMessage = gameOverMessage(game);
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
		this.interactiveElements = [];
	};

	setWaitingForAction = (actions?: AvailableActionDto[]) => {
		this.statusMessage = 'You should take an action';
		this.interactiveElements = [];
		this.activeView = ActiveView.Map;
		if (actions) this.availableActions = actions;
	};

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

function gameOverMessage(game: GameStateDto) {
	const winnersNames = game.players.filter((p) => p.placement === 1).map((p) => p.username);
	return `Game over. ${winnersNames.join(', ')} won!`;
}
