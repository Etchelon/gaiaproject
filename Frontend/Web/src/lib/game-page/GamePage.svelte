<script lang="ts" module>
	import { assetUrl } from '#lib/utils/miscellanea.js';

	const playersTurnAudioUrl = assetUrl('Sounds/PlayersTurn.wav');
</script>

<script lang="ts">
	import { untrack } from 'svelte';
	import { innerWidth } from 'svelte/reactivity/window';
	import type { RemoteQuery } from '$app/server';
	import Page from '#lib/components/Page.svelte';
	import type { GameStateDto } from '#lib/dto/interfaces.js';
	import { getBrowserSupabase } from '#lib/supabase/browser.js';
	import DesktopView from './desktop/DesktopView.svelte';
	import { GameFetchQueue } from './GameFetchQueue.js';
	import { setGamePageContext } from './GamePage.context.js';
	import { GamePageLiveService } from './GamePageLive.service.js';
	import MobileView from './mobile/MobileView.svelte';
	import StatusBar from './status-bar/StatusBar.svelte';
	import { GamePageStore } from './store/GamePage.store.svelte.js';

	interface Props {
		id: string;
		/** the page's game query (getGame(id)): the live updates refresh it */
		query: RemoteQuery<GameStateDto>;
		/** the view the server rendered */
		game: GameStateDto;
		/** the signed-in viewer's id; null for a signed-out visitor (no live updates then) */
		userId: string | null;
	}

	// The route keys this component by the game's id: these props never change while it lives
	const props: Props = $props();
	const { id, query, userId } = untrack(() => props);

	const store = new GamePageStore(
		untrack(() => props.game),
		userId
	);
	// the interactive half closes the move being built when a new view arrives
	const fetchQueue = new GameFetchQueue(query, store, id, () => {});
	setGamePageContext({
		id,
		store,
		requestFetch: fetchQueue.request,
		// the interactive half hands the element to the move being built
		elementSelected: () => {}
	});
	// the server and the browser render the status of the same view
	store.showView();

	// Known in the browser only: until then both layouts are rendered and CSS shows the one that fits
	let mounted = $state(false);
	const isMobile = $derived(mounted && innerWidth.current !== undefined ? innerWidth.current <= 600 : undefined);

	$effect(() => {
		mounted = true;
	});

	// Every new view: what the page says about it, and the sound of the viewer's turn (on a big screen)
	$effect(() => {
		void store.game;
		untrack(() => {
			const viewersTurn = store.showView();
			if (viewersTurn && isMobile === false) {
				const audio = new Audio(playersTurnAudioUrl);
				audio.volume = 0.5;
				audio.play().catch(() => {});
			}
		});
	});

	// Live updates, for a signed-in viewer only: nothing of the channel survives leaving the page
	$effect(() => {
		if (userId === null) return fetchQueue.dispose;

		const live = new GamePageLiveService(getBrowserSupabase(), store, id, fetchQueue.request);
		void live.connect();
		// the tab back in the foreground: a channel lost meanwhile is made again; a subscribed one is kept (no fetch)
		const onVisibilityChange = () => {
			if (document.visibilityState === 'visible') void live.connect();
		};
		document.addEventListener('visibilitychange', onVisibilityChange);
		return () => {
			document.removeEventListener('visibilitychange', onVisibilityChange);
			fetchQueue.dispose();
			void live.dispose();
		};
	});
</script>

{#snippet layout(mobile: boolean)}
	<div class="game-page bg-gray-900" class:h-full={!mobile}>
		<div class="status-bar" class:desktop={!mobile} class:mobile>
			<StatusBar isMobile={mobile} />
		</div>
		<div class="game-view" class:desktop={!mobile} class:mobile>
			{#if mobile}
				<MobileView game={store.game} players={store.players} activeView={store.activeView} currentPlayerId={store.currentPlayer?.id} />
			{:else}
				<DesktopView
					game={store.game}
					players={store.players}
					activeView={store.activeView}
					currentPlayerId={store.currentPlayer?.id}
					setActiveView={store.setActiveView}
				/>
			{/if}
		</div>
	</div>
{/snippet}

<Page title={store.game.name}>
	{#if isMobile !== true}
		<div class="h-full" class:desktop-only={isMobile === undefined}>{@render layout(false)}</div>
	{/if}
	{#if isMobile !== false}
		<div class:mobile-only={isMobile === undefined}>{@render layout(true)}</div>
	{/if}
</Page>

<style>
	.status-bar {
		padding: 3px;
	}

	.status-bar.desktop {
		height: 56px;
	}

	.status-bar.mobile {
		position: sticky;
		top: 0;
		padding-left: 0;
		padding-right: 0;
		z-index: 11;
		background-color: black;
	}

	.game-view {
		padding: 3px;
	}

	.game-view.desktop {
		height: calc(100% - 56px);
		overflow: hidden;
	}

	.game-view.mobile {
		overflow: auto;
	}

	@media (max-width: 600px) {
		.desktop-only {
			display: none;
		}
	}

	@media (min-width: 601px) {
		.mobile-only {
			display: none;
		}
	}
</style>
