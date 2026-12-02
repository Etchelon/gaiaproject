import { prefersReducedMotion } from 'svelte/motion';
import { SvelteMap, SvelteSet } from 'svelte/reactivity';
import { MoveEventKind, MoveResource } from '#lib/dto/enums.js';
import type { GameStateDto } from '#lib/dto/interfaces.js';
import type { LogEntry } from '../moves/log-entries.js';
import { findOnScreen } from './anim-keys.js';
import { targetsOf, type SpriteSpec } from './event-targets.js';

const MOVE_MS = 1500;
const FLIGHT_MS = 450;
const DROP_MS = 200;
const GLOW_MS = 3000;

/** A piece the animation layer draws: it flies from one box to the other, or drops in place onto `to` */
export interface SpriteRun {
	id: number;
	sprite: SpriteSpec;
	mode: 'fly' | 'drop';
	from: DOMRect;
	to: DOMRect;
	duration: number;
	/** the sprite's animation finished or was cancelled */
	done: () => void;
}

type Step = { kind: 'flight'; sprite: SpriteSpec; from: string; to: string } | { kind: 'drops'; drops: { sprite: SpriteSpec; at: string }[] };

const isBox = (key: string) => key.startsWith('box:');

/** The numbers of a player's box a move's resource changes count on, as their origin keys name them */
const RESOURCE_NAMES = new Map<MoveResource, 'credits' | 'ores' | 'knowledge' | 'qic' | 'points'>([
	[MoveResource.Credits, 'credits'],
	[MoveResource.Ores, 'ores'],
	[MoveResource.Knowledge, 'knowledge'],
	[MoveResource.Qic, 'qic'],
	[MoveResource.Points, 'points']
]);

const delay = (ms: number) => new Promise<void>((resolve) => setTimeout(resolve, ms));

/** A piece's size (px) where it lands on or leaves a player's box when its other end is not known */
function pieceSize(sprite: SpriteSpec): { width: number; height: number } {
	switch (sprite.kind) {
		case 'standard-tile':
		case 'advanced-tile':
			return { width: 60, height: 45 };
		case 'federation-token':
			return { width: 36, height: 44 };
		case 'booster':
			return { width: 32, height: 94 };
		case 'action-token':
			return { width: 32, height: 32 };
		default:
			return { width: 40, height: 40 };
	}
}

const centred = (rect: DOMRect, size: { width: number; height: number }) =>
	new DOMRect(rect.x + (rect.width - size.width) / 2, rect.y + (rect.height - size.height) / 2, size.width, size.height);

/** The size of the piece: the end that is not a player's box (the piece is drawn as it is on the board) */
function pieceRects(fromKey: string, from: DOMRect, toKey: string, to: DOMRect): { from: DOMRect; to: DOMRect } {
	if (isBox(fromKey)) return { from: centred(from, to), to };
	if (isBox(toKey)) return { from, to: centred(to, from) };
	return { from, to };
}

/**
 * Plays the moves a new view brought on the board (store.animation): every changed piece glows (then keeps a faint
 * outline until the next move), placed pieces fly from the player's box to the board, tiles, tokens and boosters fly to
 * the box, action tokens drop onto their spaces. A move lasts at most about 1.5 s; nothing waits for it.
 */
export class MovePlayer {
	glowing = new SvelteSet<string>();
	outlined = new SvelteSet<string>();
	hidden = new SvelteSet<string>();
	sprites = $state.raw<SpriteRun[]>([]);
	/** the value a shown number counts from (Task 7), by `<playerId>:<resource>` */
	origins = new SvelteMap<string, number>();

	// bumped by finishNow: a playback of an older run stops
	#run = 0;
	#nextSpriteId = 0;
	#glowTimers = new Map<string, ReturnType<typeof setTimeout>>();

	/** game: the view the board shows */
	constructor(private readonly game: () => GameStateDto) {}

	/**
	 * Plays the entries one after another. onEntry is called at each entry's start, whatever plays (the announcement
	 * plays either way). rebuilt: the board already showed the state after the entries (a missed turn played again when
	 * the player comes back): the numbers count once, from their value before the whole turn. sources: where the pieces the entries
	 * take from the board were before the view was applied (sourcesOf), for those the new view no longer draws.
	 */
	play = async (
		entries: LogEntry[],
		options: { rebuilt?: boolean; onEntry?: (entry: LogEntry) => void; sources?: Map<string, DOMRect> } = {}
	): Promise<void> => {
		this.finishNow();
		const run = this.#run;
		this.outlined.clear();
		const sources = options.sources ?? new Map<string, DOMRect>();
		if (options.rebuilt) this.#countFromBefore(entries);
		for (const entry of entries) {
			if (run !== this.#run) return;
			options.onEntry?.(entry);
			await this.#playEntry(entry, run, sources);
		}
	};

	/**
	 * Where the flights of the entries start on the board shown now: called before a new view is applied, since a piece
	 * taken from the board (a booster, an advanced tile, a stack's last token) is gone from the new one.
	 */
	sourcesOf = (entries: LogEntry[]): Map<string, DOMRect> => {
		const sources = new Map<string, DOMRect>();
		for (const event of entries.flatMap((entry) => entry.events)) {
			for (const { from } of targetsOf(event, this.game()).flights) {
				const element = isBox(from) || sources.has(from) ? null : findOnScreen(from);
				if (element) sources.set(from, element.getBoundingClientRect());
			}
		}
		return sources;
	};

	/** The running playback ends at once: no sprite left, every hidden piece shown, no number left to count */
	finishNow = () => {
		this.#run++;
		this.origins.clear();
		const running = this.sprites;
		this.sprites = [];
		for (const sprite of running) sprite.done();
		this.hidden.clear();
	};

	/** Only these keys glow (and keep the outline): the recap's lines */
	highlightOnly = (keys: string[]) => {
		this.clear();
		for (const key of keys) this.outlined.add(key);
		this.#glow(keys);
	};

	/** No playback, no glow, no outline */
	clear = () => {
		this.finishNow();
		for (const timer of this.#glowTimers.values()) clearTimeout(timer);
		this.#glowTimers.clear();
		this.glowing.clear();
		this.outlined.clear();
	};

	#glow(keys: string[]) {
		for (const key of keys) {
			clearTimeout(this.#glowTimers.get(key));
			// given again, the glow starts over
			this.glowing.delete(key);
			this.glowing.add(key);
			this.#glowTimers.set(
				key,
				setTimeout(() => {
					this.#glowTimers.delete(key);
					this.glowing.delete(key);
				}, GLOW_MS)
			);
		}
	}

	/**
	 * The shown numbers the entries changed count from their value before the first of them: the value now minus all the
	 * entries' resource changes (the points paid for a charge given back). Once for the whole turn: a number never jumps
	 * back between its entries.
	 */
	#countFromBefore(entries: LogEntry[]) {
		const changes = new Map<string, { playerId: string; name: string; sum: number }>();
		const add = (playerId: string | undefined, name: string | undefined, amount: number | undefined) => {
			if (!playerId || name === undefined || !amount) return;
			const key = `${playerId}:${name}`;
			const change = changes.get(key) ?? { playerId, name, sum: 0 };
			change.sum += amount;
			changes.set(key, change);
		};
		for (const event of entries.flatMap((entry) => entry.events)) {
			if (event.kind === MoveEventKind.ResourceChanged && event.resource !== undefined) add(event.playerId, RESOURCE_NAMES.get(event.resource), event.amount);
			else if (event.kind === MoveEventKind.PowerCharged) add(event.playerId, 'points', -(event.vpPaid ?? 0));
		}

		const players = this.game().players;
		for (const [key, { playerId, name, sum }] of changes) {
			const state = players.find((p) => p.id === playerId)?.state;
			const now = name === 'points' ? state?.points : state?.resources?.[name as keyof typeof state.resources];
			if (typeof now === 'number' && sum !== 0) this.origins.set(key, now - sum);
		}
	}

	async #playEntry(entry: LogEntry, run: number, sources: Map<string, DOMRect>) {
		const targets = entry.events.map((event) => targetsOf(event, this.game()));
		const changed = [...new Set(targets.flatMap((t) => t.changed))];
		for (const key of changed) this.outlined.add(key);
		this.#glow(changed);

		// an event's drops play together, then its flights one by one
		const steps: Step[] = targets.flatMap((t): Step[] => [
			...(t.drops.length > 0 ? [{ kind: 'drops' as const, drops: t.drops }] : []),
			...t.flights.map((flight) => ({ kind: 'flight' as const, ...flight }))
		]);
		if (steps.length === 0) return;

		const stepMs = Math.min(FLIGHT_MS, MOVE_MS / steps.length);
		// reduced motion: the pieces are there at once, with the glow; the next entry waits as long as this one would play
		if (prefersReducedMotion.current) {
			await delay(stepMs * steps.length);
			return;
		}

		// the pieces that will land are hidden until they do; a target off screen gets no sprite and stays as it is
		const landing = new Map<string, number>();
		const land = (key: string) => {
			if (isBox(key) || !findOnScreen(key)) return;
			landing.set(key, (landing.get(key) ?? 0) + 1);
			this.hidden.add(key);
		};
		for (const step of steps) {
			if (step.kind === 'flight') land(step.to);
			else step.drops.forEach((drop) => land(drop.at));
		}
		const landed = (key: string) => {
			const left = (landing.get(key) ?? 0) - 1;
			if (left > 0) landing.set(key, left);
			else if (run === this.#run && landing.delete(key)) this.hidden.delete(key);
		};

		try {
			for (const step of steps) {
				if (run !== this.#run) return;
				if (step.kind === 'flight') {
					await this.#fly(step.sprite, step.from, step.to, stepMs, sources);
					landed(step.to);
				} else {
					await Promise.all(
						step.drops.map(async (drop) => {
							await this.#drop(drop.sprite, drop.at, Math.min(DROP_MS, stepMs));
							landed(drop.at);
						})
					);
				}
			}
		} finally {
			// whatever happened, nothing this entry hid stays hidden (a newer playback already showed everything)
			if (run === this.#run) for (const key of landing.keys()) this.hidden.delete(key);
		}
	}

	/**
	 * A flight needs both ends on screen (the start as it is now, else where it was before the view was applied); with
	 * only the target on screen the piece drops in place
	 */
	async #fly(sprite: SpriteSpec, fromKey: string, toKey: string, duration: number, sources: Map<string, DOMRect>) {
		const target = findOnScreen(toKey);
		if (!target) return;
		const source = findOnScreen(fromKey)?.getBoundingClientRect() ?? sources.get(fromKey);
		if (!source) return this.#drop(sprite, toKey, Math.min(DROP_MS, duration));

		const rects = pieceRects(fromKey, source, toKey, target.getBoundingClientRect());
		await this.#show({ sprite, mode: 'fly', ...rects, duration });
	}

	/** On a player's box the piece keeps a piece's size */
	async #drop(sprite: SpriteSpec, atKey: string, duration: number) {
		const target = findOnScreen(atKey);
		if (!target) return;
		const box = target.getBoundingClientRect();
		const rect = isBox(atKey) ? centred(box, pieceSize(sprite)) : box;
		await this.#show({ sprite, mode: 'drop', from: rect, to: rect, duration });
	}

	/** Draws the sprite until its animation ends (or the playback is finished) */
	#show(run: Omit<SpriteRun, 'id' | 'done'>): Promise<void> {
		return new Promise((resolve) => {
			const id = this.#nextSpriteId++;
			let ended = false;
			const done = () => {
				if (ended) return;
				ended = true;
				clearTimeout(safety);
				this.sprites = this.sprites.filter((s) => s.id !== id);
				resolve();
			};
			// a sprite that never starts (no layer) does not hold up the move
			const safety = setTimeout(done, run.duration + 500);
			this.sprites = [...this.sprites, { ...run, id, done }];
		});
	}
}
