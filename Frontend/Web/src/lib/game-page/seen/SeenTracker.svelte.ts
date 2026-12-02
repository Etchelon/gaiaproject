import { getGameLogs, getLastSeen, markSeen } from '#lib/remote/game.remote.js';
import { countTurns, entriesOf, type LogEntry } from '../moves/log-entries.js';

/** A query read afresh: a query is cached by its argument, and the page asks again every time the player comes back */
async function fresh<T>(query: { refresh(): Promise<void>; current: T | undefined }): Promise<T | undefined> {
	await query.refresh();
	return query.current;
}

/**
 * The last move the player has seen (store.seen): what they missed when they come back (one turn plays again, several
 * open the recap) and the moves the page shows them, reported to the server. Only for a signed-in viewer who is a player
 * (enabled): a spectator or a signed-out visitor has no last-seen record.
 */
export class SeenTracker {
	/** a check runs or the recap is open: the page applies new views without playing or reporting them */
	busy = $state(false);
	/** the missed moves, oldest first, while the recap is open */
	recap = $state.raw<LogEntry[] | null>(null);
	// the highest id reported (or read from the server): a lower or equal one is not sent again
	#reported: number | null = null;
	// the last check failed: what the player missed is not known, so nothing is reported until a check succeeds (the
	// recap is kept for the next visit)
	#unchecked = false;

	constructor(
		private readonly gameId: string,
		private readonly enabled: boolean
	) {}

	/**
	 * What the player missed since the last move they saw: null when there is nothing to play (no move missed, a check
	 * already running, the recap opened for 2 or more turns, a failure: nothing is reported until a check succeeds); the
	 * entries of one missed turn to play.
	 */
	check = async (): Promise<{ play: LogEntry[] } | null> => {
		if (!this.enabled || this.busy) return null;

		this.busy = true;
		try {
			const lastSeen = (await fresh(getLastSeen(this.gameId)))?.actionId ?? null;
			const logs = lastSeen === null ? [] : ((await fresh(getGameLogs({ gameId: this.gameId, afterActionId: lastSeen }))) ?? []);
			this.#unchecked = false;
			this.#reported = lastSeen;
			if (lastSeen === null) return null;

			// the route may give the group the last seen move belongs to: only what comes after it is missed
			const entries = entriesOf(logs);
			const first = entries.findIndex((entry) => entry.actionId !== null && entry.actionId > lastSeen);
			const missed = first < 0 ? [] : entries.filter((entry, index) => index >= first && (entry.actionId === null || entry.actionId > lastSeen));
			const turns = countTurns(missed);
			if (turns === 1) return { play: missed };
			if (turns >= 2) this.recap = missed;
			return null;
		} catch (err) {
			console.warn('Could not read what the player missed; nothing is reported as seen until the next check', err);
			this.#unchecked = true;
			return null;
		} finally {
			// the open recap keeps the page busy until it is closed
			this.busy = this.recap !== null;
		}
	};

	/**
	 * The page has shown the game up to that move: the server remembers it. Only with the tab visible, nothing running or
	 * open, the last check not failed, and a move newer than the last reported; a failure is retried with the next report,
	 * never shown.
	 */
	report = (actionId: number | null): void => {
		if (!this.enabled || this.busy || this.#unchecked || actionId === null || document.visibilityState !== 'visible') return;
		if (this.#reported !== null && actionId <= this.#reported) return;

		const previous = this.#reported;
		this.#reported = actionId;
		markSeen({ gameId: this.gameId, actionId }).catch((err: unknown) => {
			console.warn('Could not report the last move seen; the next report tries again', err);
			if (this.#reported === actionId) this.#reported = previous;
		});
	};

	/** A rollback: the server lowered the player's last seen move to the game's latest; the moves after it get new ids */
	rolledBack = (latestActionId: number | null): void => {
		if (this.#reported !== null && (latestActionId === null || latestActionId < this.#reported)) this.#reported = latestActionId;
	};

	/** The recap was closed: everything in it is seen */
	closeRecap = (latestActionId: number | null): void => {
		this.recap = null;
		this.busy = false;
		this.report(latestActionId);
	};
}
