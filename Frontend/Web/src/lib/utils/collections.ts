// The few lodash helpers that are more than a one-liner on the platform's own Array and Object functions
// (toSorted, Object.groupBy, findLast, structuredClone, new Set, Array.from cover the rest).

type Key = string | number | boolean | null | undefined;

/**
 * A comparator for `toSorted`/`sort` by a key, like lodash's sortBy/orderBy: `items.toSorted(by((p) => p.placement))`.
 * Null and undefined keys sort last in either direction.
 */
export function by<T>(key: (item: T) => Key, direction: 'asc' | 'desc' = 'asc'): (a: T, b: T) => number {
	const sign = direction === 'asc' ? 1 : -1;
	return (a, b) => {
		const x = key(a);
		const y = key(b);
		if (x === y) return 0;
		if (x === null || x === undefined) return 1;
		if (y === null || y === undefined) return -1;
		return (x < y ? -1 : 1) * sign;
	};
}

/** Splits items into those that pass the test and those that do not, in order (lodash's partition). */
export function partition<T>(items: readonly T[], test: (item: T) => boolean): [T[], T[]] {
	const pass: T[] = [];
	const fail: T[] = [];
	for (const item of items) (test(item) ? pass : fail).push(item);
	return [pass, fail];
}

/** Calls fn once `ms` have passed without another call (lodash's debounce, trailing edge); cancel() drops a pending call. */
export function debounce<A extends unknown[]>(fn: (...args: A) => void, ms: number) {
	let timer: ReturnType<typeof setTimeout> | undefined;
	const debounced = (...args: A) => {
		clearTimeout(timer);
		timer = setTimeout(() => fn(...args), ms);
	};
	debounced.cancel = () => clearTimeout(timer);
	return debounced;
}
