<script lang="ts" module>
	import { ActiveView } from '#lib/utils/types.js';

	const viewsAnchors = new Map<ActiveView, string>([
		[ActiveView.Map, 'map'],
		[ActiveView.ResearchBoard, 'researchBoard'],
		[ActiveView.ScoringBoard, 'scoringBoard'],
		[ActiveView.Ships, 'ships'],
		[ActiveView.PlayerArea, 'boxesAndLogs']
	]);
</script>

<script lang="ts">
	import { GamePhase } from '#lib/dto/enums.js';
	import type { GameStateDto, PlayerInGameDto } from '#lib/dto/interfaces.js';
	import GameMap from '../game-board/map/Map.svelte';
	import ResearchBoard from '../game-board/research-board/ResearchBoard.svelte';
	import ScoringBoard from '../game-board/scoring-board/ScoringBoard.svelte';
	import Ships from '../game-board/ships/Ships.svelte';
	import { getGamePageContext } from '../GamePage.context.js';
	import LogList from '../logs/LogList.svelte';
	import TurnOrderMinimap from '../turn-order/TurnOrderMinimap.svelte';
	import PlayerBoxOrArea from './PlayerBoxOrArea.svelte';

	interface Props {
		game: GameStateDto;
		players: PlayerInGameDto[];
		activeView: ActiveView;
		currentPlayerId?: string;
	}

	let { game, players, activeView, currentPlayerId = '' }: Props = $props();

	const { store } = getGamePageContext();

	const canRollback = $derived(game.createdBy.id === currentPlayerId && game.currentPhase === GamePhase.Rounds);

	let container: HTMLDivElement;
	// measured in the browser (the map takes half the window's height); the server renders at this size
	let width = $state(360);
	let height = $state(400);
	$effect(() => {
		width = container.clientWidth;
		height = window.innerHeight / 2;
	});

	// The move being built shows a part of the board: scroll to it, under the sticky status bar (not on the first run,
	// which would scroll the page's header away as soon as it opens)
	let firstRun = true;
	$effect(() => {
		const elementId = viewsAnchors.get(activeView) ?? '';
		if (firstRun) {
			firstRun = false;
			return;
		}

		const element = document.getElementById(elementId);
		const scroller = container.closest('main');
		const statusBar = container.closest('.game-page')?.querySelector('.status-bar');
		if (!element || !scroller) return;
		const top = element.getBoundingClientRect().top - scroller.getBoundingClientRect().top + scroller.scrollTop - (statusBar?.clientHeight ?? 0);
		scroller.scrollTo({ top, behavior: 'smooth' });
	});
</script>

<div bind:this={container}>
	<div id="map" class="flex w-full justify-center overflow-x-auto overflow-y-hidden py-1">
		<GameMap map={game.boardState.map} {height} />
	</div>
	<div class="mt-2 w-full"></div>
	<div id="researchBoard">
		<ResearchBoard board={game.boardState.researchBoard} {width} />
	</div>
	<div class="mt-2 w-full"></div>
	<div id="scoringBoard">
		<ScoringBoard
			board={game.boardState.scoringBoard}
			roundBoosters={game.boardState.availableRoundBoosters}
			federationTokens={game.boardState.availableFederations}
			extension={game.boardState.extension}
		/>
	</div>
	{#if game.boardState.ships}
		<div class="mt-2 w-full"></div>
		<div id="ships">
			<h2 class="gaia-font mb-1 text-center text-lg">Ships</h2>
			<Ships ships={game.boardState.ships} {players} />
		</div>
	{/if}
	<div class="mt-2 w-full"></div>
	<div id="turnOrder">
		<TurnOrderMinimap {game} direction="horizontal" />
	</div>
	<div class="mt-2 w-full"></div>
	<div id="boxesAndLogs" class="h-full overflow-x-hidden overflow-y-auto">
		<div class="relative flex w-full flex-col gap-2">
			{#each players as player, index (player.id)}
				<PlayerBoxOrArea {player} {index} forcePlayerAreaView={player.id === currentPlayerId && activeView === ActiveView.PlayerArea} />
			{/each}
		</div>
		<LogList {game} {canRollback} />
	</div>
</div>
