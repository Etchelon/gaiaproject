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
			events: log.events
		});
		const seen = new Set<number>();
		log.subLogs.forEach((subLog, subIndex) => {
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
				events: subLog.events
			});
		});
	});
	return entries;
}
