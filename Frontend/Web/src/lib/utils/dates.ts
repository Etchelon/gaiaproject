// Date display without luxon: Intl does the formatting. Dates are shown in UTC so that the server-rendered text and
// the browser's agree.

const dateFormat = new Intl.DateTimeFormat('en-US', { month: 'short', day: 'numeric', year: 'numeric', timeZone: 'UTC' });

/** "Nov 28, 2026" (luxon's "MMM d, y") from an ISO date. */
export const formatDate = (isoDate: string) => dateFormat.format(new Date(isoDate));

const relativeFormat = new Intl.RelativeTimeFormat('en-US', { numeric: 'auto' });
const units: [Intl.RelativeTimeFormatUnit, number][] = [
	['year', 365 * 24 * 3600],
	['month', 30 * 24 * 3600],
	['week', 7 * 24 * 3600],
	['day', 24 * 3600],
	['hour', 3600],
	['minute', 60],
	['second', 1]
];

/** "3 hours ago", "in 2 days", "now": an ISO date relative to `now`, in its largest whole unit. */
export function relativeTime(isoDate: string, now = Date.now()): string {
	const seconds = Math.round((new Date(isoDate).getTime() - now) / 1000);
	const [unit, size] = units.find(([, size]) => Math.abs(seconds) >= size) ?? units[units.length - 1];
	return relativeFormat.format(Math.trunc(seconds / size), unit);
}
