import { isHttpError } from '@sveltejs/kit';
import type { RemoteQuery } from '$app/server';
import type { GameStateDto } from '#lib/dto/interfaces.js';
import type { GamePageStore } from './store/GamePage.store.svelte.js';

/**
 * Fetches the game one request at a time by refreshing the page's game query (getGameBySlug, for the viewer): a fetch
 * asked for while one runs makes exactly one more run after it. Only a view that differs from the shown one is applied.
 */
export class GameFetchQueue {
	private running = false;
	private queued = false;
	// The next fetch was asked for after the page's own action or rollback was answered as handled
	private ownQueued = false;
	// Set when the page is left: no more fetches, no navigation, nothing put in the store
	private disposed = false;

	constructor(
		private readonly query: RemoteQuery<GameStateDto>,
		private readonly store: GamePageStore,
		private readonly gameId: string,
		private readonly closeWorkflow: () => void
	) {}

	// own: asked for after the page's own action or rollback; only such a fetch clears the "loading" marks
	request = (own = false) => {
		if (this.disposed) return;

		this.ownQueued ||= own;
		if (this.running) {
			this.queued = true;
			return;
		}

		void this.run();
	};

	dispose = () => {
		this.disposed = true;
	};

	private run = async () => {
		this.running = true;
		try {
			do {
				this.queued = false;
				await this.fetchOnce();
			} while (this.queued);
		} finally {
			this.running = false;
		}
	};

	private fetchOnce = async () => {
		const own = this.ownQueued;
		this.ownQueued = false;
		try {
			// a failed refresh keeps the query's last value (it only records the error)
			await this.query.refresh();
		} catch (err) {
			if (this.disposed) return;

			// the game was deleted: no route matches /not-found, so goto refuses it; the server answers it with the
			// not-found page
			if (isHttpError(err, 404)) {
				window.location.assign('/not-found');
				return;
			}

			console.warn(`Could not fetch game ${this.gameId}; the page keeps its current view`, err);
			// The action itself was handled: the next fetch brings its view
			if (own) this.store.clearLoadingMarks();
			return;
		}

		if (this.disposed) return;

		const view = this.query.current;
		if (!view) return;

		// Applying an equal view would throw away a half-built move and replay the turn sound
		if (JSON.stringify(view) === JSON.stringify(this.store.game)) {
			if (own) this.store.clearLoadingMarks();
			return;
		}

		this.closeWorkflow();
		this.store.gameUpdated(view);
	};
}
