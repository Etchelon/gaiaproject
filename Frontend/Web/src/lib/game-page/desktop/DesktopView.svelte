<script lang="ts" module>
	import { ActiveView } from '#lib/utils/types.js';

	const PLAYER_AREA_WIDTH_TO_HEIGHT_RATIO = 1.439;
	const ACTIVATABLE_VIEWS = [
		{ label: 'Map', view: ActiveView.Map },
		{ label: 'Research Board', view: ActiveView.ResearchBoard },
		{ label: 'Scoring Board', view: ActiveView.ScoringBoard }
	];
	// only a game with ships (the Lost Fleet's) has this tab
	const SHIPS_VIEW = { label: 'Ships', view: ActiveView.Ships };
	// a player's own notes (the old React page's tab; spectators have none)
	const NOTES_VIEW = { label: 'Notes', view: ActiveView.NotesAndSettings };
</script>

<script lang="ts">
	import { untrack } from 'svelte';
	import { GamePhase } from '#lib/dto/enums.js';
	import { AUTOMA_PLAYER_ID, type GameStateDto, type PlayerInGameDto } from '#lib/dto/interfaces.js';
	import PlayerArea from '../game-board/players/PlayerArea.svelte';
	import PlayerBox from '../game-board/players/PlayerBox.svelte';
	import ResearchBoard from '../game-board/research-board/ResearchBoard.svelte';
	import ScoringBoard from '../game-board/scoring-board/ScoringBoard.svelte';
	import Ships from '../game-board/ships/Ships.svelte';
	import { getGamePageContext } from '../GamePage.context.js';
	import LogList from '../logs/LogList.svelte';
	import PlayerNotes from '../notes/PlayerNotes.svelte';
	import Spinner from '#lib/ui/Spinner.svelte';
	import MainView from './MainView.svelte';

	interface Props {
		game: GameStateDto;
		players: PlayerInGameDto[];
		activeView: ActiveView;
		currentPlayerId?: string;
		setActiveView: (view: ActiveView) => void;
	}

	let { game, players, activeView, currentPlayerId = '', setActiveView }: Props = $props();

	const { store } = getGamePageContext();

	const canRollback = $derived(game.createdBy.id === currentPlayerId && game.currentPhase === GamePhase.Rounds);
	const actualView = $derived(activeView === ActiveView.Map || activeView === ActiveView.PlayerArea ? ActiveView.Map : activeView);
	const tabs = $derived([...ACTIVATABLE_VIEWS, ...(game.boardState.ships ? [SHIPS_VIEW] : []), ...(store.isSpectator ? [] : [NOTES_VIEW])]);

	//#region Sizing

	// measured in the browser; the server renders the boards at this size
	let width = $state(900);
	let height = $state(600);
	const playerAreaModalStyle = $derived.by(() => {
		let dpaHeight = height * 0.95;
		let dpaWidth = dpaHeight * PLAYER_AREA_WIDTH_TO_HEIGHT_RATIO;
		if (dpaWidth > width) {
			dpaWidth = width * 0.95;
			dpaHeight = dpaWidth / PLAYER_AREA_WIDTH_TO_HEIGHT_RATIO;
		}
		return `width: ${dpaWidth}px; height: ${dpaHeight}px; top: ${(height - dpaHeight) / 2}px; left: ${(width - dpaWidth) / 2}px;`;
	});

	//#endregion

	let playerAreaToShowId = $state<string | null>(null);
	const playerAreaToShow = $derived(players.find((p) => p.id === playerAreaToShowId) ?? null);

	const showPlayerArea = (playerId: string) => {
		// the Automa has no faction board
		if (playerId === AUTOMA_PLAYER_ID) return;
		playerAreaToShowId = playerId === playerAreaToShowId ? null : playerId;
	};

	// the move being built can ask for the viewer's area; any other view hides the area shown
	$effect(() => {
		const view = activeView;
		const playerId = currentPlayerId;
		untrack(() => (view === ActiveView.PlayerArea ? showPlayerArea(playerId) : (playerAreaToShowId = null)));
	});
</script>

<div class="wh-full overflow-x-hidden overflow-y-auto">
	<div class="grid h-full grid-cols-4 gap-2">
		<div class="col-span-3 flex h-full flex-col gap-2">
			<div class="relative flex flex-auto items-center justify-center" bind:clientWidth={width} bind:clientHeight={height}>
				{#if actualView === ActiveView.Map}
					<MainView {game} {width} {height} showMinimaps={true} />
				{:else if actualView === ActiveView.ResearchBoard}
					<ResearchBoard board={game.boardState.researchBoard} {width} {height} />
				{:else if actualView === ActiveView.ScoringBoard}
					<ScoringBoard
						board={game.boardState.scoringBoard}
						roundBoosters={game.boardState.availableRoundBoosters}
						federationTokens={game.boardState.availableFederations}
						extension={game.boardState.extension}
					/>
				{:else if actualView === ActiveView.Ships && game.boardState.ships}
					<div class="absolute inset-0 overflow-y-auto">
						<Ships ships={game.boardState.ships} {players} />
					</div>
				{:else if actualView === ActiveView.NotesAndSettings}
					<svelte:boundary>
						<PlayerNotes gameId={game.id} />
						{#snippet pending()}<Spinner padded />{/snippet}
					</svelte:boundary>
				{/if}
				{#if playerAreaToShow}
					<div class="absolute z-10 bg-hull" style={playerAreaModalStyle}>
						<PlayerArea player={playerAreaToShow} framed />
					</div>
				{/if}
			</div>
			<div class="tabs flex shrink-0 items-center justify-center gap-4 border-t border-rule bg-hull">
				{#each tabs as av (av.view)}
					<button type="button" class="tab gaia-font cursor-pointer text-center text-nebula hover:text-starlight" class:active={actualView === av.view} onclick={() => setActiveView(av.view)}>
						{av.label}
					</button>
				{/each}
			</div>
		</div>
		<div class="h-full overflow-x-hidden overflow-y-auto">
			<div class="flex w-full flex-col gap-2">
				{#each players as player, index (player.id)}
					<!-- svelte-ignore a11y_click_events_have_key_events, a11y_no_static_element_interactions -->
					<div class="contents" onclick={() => showPlayerArea(player.id)}>
						<PlayerBox {player} {index} />
					</div>
				{/each}
			</div>
			<LogList {game} {canRollback} />
		</div>
	</div>
</div>

<style>
	.tabs {
		height: 40px;
	}

	.tab {
		border-bottom: 0 solid var(--color-atmosphere);
	}

	.tab.active {
		border-bottom-width: 3px;
		color: var(--color-starlight);
	}
</style>
