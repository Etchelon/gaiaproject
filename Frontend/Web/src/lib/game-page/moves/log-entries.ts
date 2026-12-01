import type { Race } from '#lib/dto/enums.js';
import type { GameLogDto, MoveEventDto } from '#lib/dto/interfaces.js';

/** One line of the game's log: a group, or one of its decisions' sub-logs */
export interface LogEntry {
	key: string; // `a${actionId}` or `s${groupIndex}` for an entry without an action id
	actionId: number | null;
	turn: number | null;
	isSystem: boolean;
	isDecision: boolean; // a top-level decision group or a decision sub-log
	player: string; // username; '' for a system entry
	race: Race | null;
	message: string;
	timestamp: string;
	events: MoveEventDto[];
}

// The server leaves out a group's sub-logs and a log's events when there are none (a system group has no sub-logs)

/** The log's groups as entries, each followed by its decision sub-logs (the first of each action id), in log order */
export function entriesOf(logs: GameLogDto[]): LogEntry[] {
	const entries: LogEntry[] = [];
	logs.forEach((log, index) => {
		const key = log.actionId === null ? `s${index}` : `a${log.actionId}`;
		entries.push({
			key,
			actionId: log.actionId,
			turn: log.turn,
			isSystem: log.isSystem,
			isDecision: log.isDecision,
			player: log.isSystem ? '' : log.player,
			race: log.race,
			message: log.message,
			timestamp: log.timestamp,
			events: log.events ?? []
		});
		const seen = new Set<number>();
		(log.subLogs ?? []).forEach((subLog, subIndex) => {
			if (!subLog.isDecision) return;
			if (subLog.actionId !== null) {
				if (seen.has(subLog.actionId)) return;
				seen.add(subLog.actionId);
			}
			entries.push({
				key: subLog.actionId === null ? `${key}.${subIndex}` : `a${subLog.actionId}`,
				actionId: subLog.actionId,
				turn: log.turn,
				isSystem: false,
				isDecision: true,
				player: subLog.player,
				race: subLog.race,
				message: subLog.message,
				timestamp: subLog.timestamp,
				events: subLog.events ?? []
			});
		});
	});
	return entries;
}

/** The highest action id of the log, sub-logs included; null when no entry has one */
export function latestActionId(logs: GameLogDto[]): number | null {
	let latest: number | null = null;
	for (const log of logs) {
		for (const id of [log.actionId, ...(log.subLogs ?? []).map((subLog) => subLog.actionId)]) {
			if (id !== null && (latest === null || id > latest)) latest = id;
		}
	}
	return latest;
}

/** The first entry of each action id */
function byActionId(entries: LogEntry[]): Map<number, LogEntry> {
	const map = new Map<number, LogEntry>();
	for (const entry of entries) {
		if (entry.actionId !== null && !map.has(entry.actionId)) map.set(entry.actionId, entry);
	}
	return map;
}

/**
 * What a new view's log brings over the shown one: a rollback (its latest action is older, or a move the page shows
 * changed or went away), else the new entries in log order (none for an equal latest action: a PassTurn, a rename).
 * Only the moves both logs hold are compared: the view's log is its recent part. The view's timestamps have minute
 * precision.
 */
export function diffLogs(shown: GameLogDto[], next: GameLogDto[]): { kind: 'rollback' } | { kind: 'new'; entries: LogEntry[] } {
	const shownLatest = latestActionId(shown);
	const nextLatest = latestActionId(next);
	if (shownLatest !== null && (nextLatest === null || nextLatest < shownLatest)) return { kind: 'rollback' };

	const nextEntries = entriesOf(next);
	const nextById = byActionId(nextEntries);
	if (nextById.size > 0) {
		const smallest = Math.min(...nextById.keys());
		for (const entry of byActionId(entriesOf(shown)).values()) {
			if (entry.actionId! < smallest) continue;
			const match = nextById.get(entry.actionId!);
			if (!match || match.timestamp !== entry.timestamp || match.message !== entry.message) return { kind: 'rollback' };
		}
	}

	if (nextLatest === shownLatest) return { kind: 'new', entries: [] };

	// entries without an id (system entries) are new when they come after the last move the page already shows
	const isOld = (entry: LogEntry) => entry.actionId !== null && shownLatest !== null && entry.actionId <= shownLatest;
	const lastOld = nextEntries.findLastIndex(isOld);
	const entries = nextEntries.filter((entry, index) => (entry.actionId !== null ? !isOld(entry) : index > lastOld));
	return { kind: 'new', entries };
}

/**
 * The new entries live play animates: in a solo game every one with events; otherwise only the last move (the last
 * entry with an action id) and the system entries after it, those with events.
 */
export function entriesToPlayLive(entries: LogEntry[], solo: boolean): LogEntry[] {
	if (solo) return entries.filter((entry) => entry.events.length > 0);

	const last = entries.findLastIndex((entry) => entry.actionId !== null);
	return entries.filter((entry, index) => (index === last || (index > last && entry.isSystem)) && entry.events.length > 0);
}

/** The turns the entries hold: spawned decisions and system entries never count */
export function countTurns(entries: LogEntry[]): number {
	const turns = new Set<number>();
	for (const entry of entries) {
		if (!entry.isSystem && !entry.isDecision && entry.actionId !== null && entry.turn !== null) turns.add(entry.turn);
	}
	return turns.size;
}
