import type { GameStateDto } from "$dto/interfaces";
import type { HttpClient } from "$utils/http-client";
import { HttpError } from "$utils/http-client";
import { isNil } from "lodash";
import { push } from "svelte-spa-router";
import { get } from "svelte/store";
import type { GamePageStore } from "./store/GamePage.store";

const NOT_FOUND = 404;

// Fetches the game (Game/{id}) one request at a time: a fetch asked for while one runs makes exactly one more run after it.
export class GameFetchQueue {
	private running = false;
	private queued = false;

	constructor(
		private readonly http: HttpClient,
		private readonly store: GamePageStore,
		private readonly gameId: string,
		private readonly closeWorkflow: () => void
	) {}

	request = () => {
		if (this.running) {
			this.queued = true;
			return;
		}

		void this.run();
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
		let view: GameStateDto;
		try {
			view = await this.http.get<GameStateDto>(`api/GaiaProject/Game/${this.gameId}`);
		} catch (err) {
			if (err instanceof HttpError && err.status === NOT_FOUND) {
				push("/not-found");
				return;
			}

			console.warn(`Could not fetch game ${this.gameId}; the page keeps its current view`, err);
			return;
		}

		// After a 401 or 403 the HTTP client has navigated away and answers {}: not a game
		if (isNil(view?.id)) {
			return;
		}

		if (JSON.stringify(view) === JSON.stringify(get(this.store.game))) {
			this.store.clearLoadingMarks();
			return;
		}

		this.closeWorkflow();
		this.store.gameUpdated(view);
	};
}
