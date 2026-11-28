import type { RealtimeChannel } from '@supabase/supabase-js';
import type { TypedSupabaseClient } from '#lib/supabase/types.js';
import type { Nullable } from '#lib/utils/miscellanea.js';
import type { GamePageStore } from './store/GamePage.store.svelte.js';

// Seconds before each new attempt to make the channel, then every LAST_RETRY_DELAY seconds until one subscribes
const RETRY_DELAYS = [1, 2, 5];
const LAST_RETRY_DELAY = 10;

type ChannelStatus = 'none' | 'joining' | 'subscribed' | 'recovering';

// Owns the game's private Realtime channel game:<id>: the database says "changed" there after every save, and the
// players say who has the page open (presence). The library does not recover a dropped channel, so this service does.
// Browser only (it is made in an effect of the game page).
export class GamePageLiveService {
	private channel: Nullable<RealtimeChannel> = null;
	private status: ChannelStatus = 'none';
	private retryTimer: Nullable<ReturnType<typeof setTimeout>> = null;
	private attempt = 0;
	// Disconnect moves to a new epoch: a join still in flight from before it gives up
	private epoch = 0;
	// Set when the page is left: nothing makes the channel again after that
	private disposed = false;

	constructor(
		private readonly supabase: TypedSupabaseClient,
		private readonly store: GamePageStore,
		private readonly gameId: string,
		private readonly requestFetch: () => void
	) {}

	// Safe to call any number of times: a channel that is subscribed, joining or waiting to be made again is kept
	connect = async () => {
		if (this.disposed || this.status !== 'none') return;

		await this.join(this.epoch);
	};

	disconnect = async () => {
		this.epoch++;
		this.clearRetry();
		this.status = 'none';
		this.store.setDisconnecting();
		const channel = this.channel;
		this.channel = null;
		if (channel) {
			try {
				await channel.untrack();
				await this.supabase.removeChannel(channel);
			} catch (err) {
				console.warn(`Live updates of game ${this.gameId}: leaving the channel failed`, err);
			}
		}
		this.store.setDisconnected();
	};

	// The page is left: disconnect for good
	dispose = async () => {
		this.disposed = true;
		await this.disconnect();
	};

	private join = async (epoch: number) => {
		this.status = 'joining';
		this.store.setConnecting();
		try {
			const { data, error } = await this.supabase.auth.getSession();
			if (epoch !== this.epoch) return;
			// A session that could not be read (its refresh failed, the network may not be back yet) is tried again.
			// Meanwhile the game is fetched: the website's server refreshes the session from the cookies on that request,
			// and its fresh cookies are what the next join reads (auth-js does not try a failed refresh token again for
			// a minute, so without them the page would miss the other players' moves that long).
			if (error) {
				this.requestFetch();
				throw error;
			}
			// No channel and no recovery without a signed-in session
			if (!data.session) {
				this.status = 'none';
				return;
			}

			// Without it a signed-in user is refused, and a channel made again must not carry an old token
			await this.supabase.realtime.setAuth();
			if (epoch !== this.epoch) return;

			// The library hands back a channel of the same topic that is still listed (its leave not yet answered),
			// and that one never subscribes again: wait for it to go
			if (this.supabase.getChannels().some((c) => c.topic === `realtime:game:${this.gameId}`)) {
				throw new Error('the previous channel is still being removed');
			}

			const channel = this.supabase.channel(`game:${this.gameId}`, {
				config: { private: true, presence: { key: data.session.user.id } }
			});
			this.channel = channel;
			channel.on('broadcast', { event: 'changed' }, () => this.requestFetch());
			channel.on('presence', { event: 'sync' }, () => this.store.setOnlineUsers(Object.keys(channel.presenceState())));
			channel.subscribe((status, err) => {
				// Disconnect and recovery forget the channel before removing it: what it reports after that was asked for
				if (this.channel !== channel) return;

				if (status === 'SUBSCRIBED') {
					this.attempt = 0;
					this.status = 'subscribed';
					this.store.setConnected();
					channel.track({ onlineAt: new Date().toISOString() }).catch((trackErr) => {
						console.warn(`Live updates of game ${this.gameId}: presence failed`, trackErr);
					});
					// A change may have been missed while there was no channel
					this.requestFetch();
					return;
				}

				// CHANNEL_ERROR, TIMED_OUT or a CLOSED nobody asked for: a refused join and a dropped socket look the same
				this.recover(`the channel reported ${status}`, err);
			});
		} catch (err) {
			if (epoch === this.epoch) this.recover('joining the channel failed', err);
		}
	};

	private recover = (reason: string, err?: unknown) => {
		if (this.retryTimer) return;

		console.warn(`Live updates of game ${this.gameId}: ${reason}, making a new channel`, ...(err ? [err] : []));
		const channel = this.channel;
		this.channel = null;
		if (channel) {
			this.supabase.removeChannel(channel).catch((removeErr) => {
				console.warn(`Live updates of game ${this.gameId}: removing the channel failed`, removeErr);
			});
		}

		this.status = 'recovering';
		this.store.setConnecting();
		const delay = RETRY_DELAYS[this.attempt] ?? LAST_RETRY_DELAY;
		this.attempt++;
		const epoch = this.epoch;
		this.retryTimer = setTimeout(() => {
			this.retryTimer = null;
			void this.join(epoch);
		}, delay * 1000);
	};

	private clearRetry = () => {
		if (this.retryTimer) {
			clearTimeout(this.retryTimer);
			this.retryTimer = null;
		}
	};
}
