<script lang="ts" module>
	import { assetUrl } from '#lib/utils/miscellanea.js';

	const playersTurnAudioUrl = assetUrl('Sounds/PlayersTurn.wav');
</script>

<script lang="ts">
	import { untrack } from 'svelte';
	import { afterNavigate } from '$app/navigation';
	import { innerWidth } from 'svelte/reactivity/window';
	import type { RemoteQuery } from '$app/server';
	import Page from '#lib/components/Page.svelte';
	import { Expansion } from '#lib/dto/enums.js';
	import type { GameStateDto } from '#lib/dto/interfaces.js';
	import { ActiveView, isDialogView } from '#lib/utils/types.js';
	import AnimationLayer from './animation/AnimationLayer.svelte';
	import DesktopView from './desktop/DesktopView.svelte';
	import { GameFetchQueue } from './GameFetchQueue.js';
	import { setGamePageContext } from './GamePage.context.js';
	import type { GamePageLiveService } from './GamePageLive.service.js';
	import AuctionDialog from './dialogs/auction/AuctionDialog.svelte';
	import ConversionsDialog from './dialogs/conversions/ConversionsDialog.svelte';
	import SelectRaceDialog from './dialogs/select-race/SelectRaceDialog.svelte';
	import SortIncomesDialog from './dialogs/sort-incomes/SortIncomesDialog.svelte';
	import TerransDecideIncomeDialog from './dialogs/terrans-decide-income/TerransDecideIncomeDialog.svelte';
	import ChooseTinkeringTileDialog from './dialogs/tinkering-tiles/ChooseTinkeringTileDialog.svelte';
	import MobileView from './mobile/MobileView.svelte';
	import RecapDialog from './recap/RecapDialog.svelte';
	import StatusBar from './status-bar/StatusBar.svelte';
	import { GamePageStore } from './store/GamePage.store.svelte.js';

	interface Props {
		id: string;
		/** the page's game query (getGameBySlug(slug)): the live updates refresh it */
		query: RemoteQuery<GameStateDto>;
		/** the view the server rendered */
		game: GameStateDto;
		/** the signed-in viewer's id; null for a signed-out visitor (no live updates then) */
		userId: string | null;
	}

	// The route keys this component by the game's slug: these props never change while it lives
	const props: Props = $props();
	const { id, query, userId } = untrack(() => props);

	const store: GamePageStore = new GamePageStore(
		untrack(() => props.game),
		userId,
		// the page's own action or rollback was handled: the mover fetches the game itself
		() => fetchQueue.request(true)
	);
	// a new view closes the move being built
	const fetchQueue = new GameFetchQueue(query, store, id, store.closeWorkflow);
	setGamePageContext({
		id,
		store,
		requestFetch: fetchQueue.request,
		elementSelected: (elementId, type) => store.activeWorkflow?.elementSelected(elementId, type),
		elementHovered: (elementId, type) => store.activeWorkflow?.elementHovered(elementId, type)
	});
	// Entered from another page of the app: the query may hold the view of an earlier visit, and a signed-out visitor has
	// no channel to correct it (a signed-in viewer's first subscription fetches)
	afterNavigate(({ type }) => {
		if (type !== 'enter' && userId === null) fetchQueue.request();
	});
	// the server and the browser render the status (and the move it starts) of the same view
	const viewersTurnAtLoad = store.showView();

	// Known in the browser only: until then both layouts are rendered and CSS shows the one that fits
	let mounted = $state(false);
	const isMobile = $derived(mounted && innerWidth.current !== undefined ? innerWidth.current <= 600 : undefined);

	$effect(() => {
		mounted = true;
	});

	// Every new view, and every move dropped: what the page says about it and the move it starts (the old page's reactive
	// block), and the sound of the viewer's turn (on a big screen). Skipped while a move is being built: the sector
	// adjustments change the shown game without a new view.
	let firstRun = true;
	$effect(() => {
		void store.game;
		const workflow = store.activeWorkflow;
		untrack(() => {
			let viewersTurn: boolean;
			if (firstRun) {
				// the view the page was made with was shown at init
				firstRun = false;
				viewersTurn = viewersTurnAtLoad;
			} else {
				if (workflow) return;
				viewersTurn = store.showView();
			}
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

		// The Supabase client and the live service are loaded here, for a signed-in viewer only: a signed-out visitor
		// (a spectator) never downloads them
		let live: GamePageLiveService | undefined;
		let left = false;
		void Promise.all([import('#lib/supabase/browser.js'), import('./GamePageLive.service.js')]).then(
			([{ getBrowserSupabase }, { GamePageLiveService }]) => {
				if (left) return;
				live = new GamePageLiveService(getBrowserSupabase(), store, id, fetchQueue.request);
				void live.connect();
			}
		);
		// the tab back in the foreground: a channel lost meanwhile is made again; a subscribed one is kept (no fetch); what
		// the player missed while away plays again or opens the recap (a player only: see store.seen)
		const onVisibilityChange = () => {
			if (document.visibilityState !== 'visible') return;
			void live?.connect();
			void store.comeBack();
		};
		// untracked: the check reads the store's state, which must not re-run this effect
		if (document.visibilityState === 'visible') untrack(() => void store.comeBack());
		document.addEventListener('visibilitychange', onVisibilityChange);
		return () => {
			left = true;
			document.removeEventListener('visibilitychange', onVisibilityChange);
			fetchQueue.dispose();
			void live?.dispose();
		};
	});
</script>

{#snippet layout(mobile: boolean)}
	<div class="game-page bg-space" class:h-full={!mobile} class:desktop={!mobile}>
		<!-- id once mounted, when only one layout is left -->
		<div id={isMobile === mobile ? 'statusBar' : undefined} class="status-bar" class:desktop={!mobile} class:mobile>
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

<Page title={store.game.name} mark={store.game.expansion === Expansion.LostFleet ? 'Lost Fleet' : undefined}>
	{#if isMobile !== true}
		<div class="h-full" class:desktop-only={isMobile === undefined}>{@render layout(false)}</div>
	{/if}
	{#if isMobile !== false}
		<div class:mobile-only={isMobile === undefined}>{@render layout(true)}</div>
	{/if}
</Page>

<AnimationLayer />
<RecapDialog />

{#if !store.isSpectator && store.currentPlayer && isDialogView(store.activeView)}
	{#if store.activeView === ActiveView.RaceSelectionDialog}
		<SelectRaceDialog />
	{:else if store.activeView === ActiveView.AuctionDialog}
		<AuctionDialog />
	{:else if store.activeView === ActiveView.ConversionDialog}
		<ConversionsDialog currentPlayer={store.currentPlayer} />
	{:else if store.activeView === ActiveView.SortIncomesDialog}
		<SortIncomesDialog currentPlayer={store.currentPlayer} />
	{:else if store.activeView === ActiveView.TerransConversionsDialog}
		<TerransDecideIncomeDialog currentPlayer={store.currentPlayer} />
	{:else if store.activeView === ActiveView.TinkeringTileDialog}
		<ChooseTinkeringTileDialog />
	{/if}
{/if}

<style>
	.status-bar {
		padding: 3px;
	}

	/* the desktop page is a column: the status bar grows when its commands wrap onto a second row, the board takes the rest */
	.game-page.desktop {
		display: flex;
		flex-direction: column;
	}

	.status-bar.desktop {
		flex: none;
		min-height: 56px;
	}

	.status-bar.mobile {
		position: sticky;
		top: 0;
		padding-left: 0;
		padding-right: 0;
		z-index: 11;
		background-color: var(--color-space);
	}

	.game-view {
		padding: 3px;
	}

	.game-view.desktop {
		flex: 1;
		min-height: 0;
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
