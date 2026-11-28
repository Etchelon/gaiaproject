<script lang="ts" module>
	const BOOSTER_HEIGHT_TO_WIDTH_RATIO = 3;
	const BOOSTER_AND_FEDERATION_WIDTH = 70;
	const BOOSTER_SPACING = 5;
	const FEDERATION_WIDTH = 70;
	const FEDERATION_SPACING = 5;
</script>

<script lang="ts">
	import type { GameStateDto } from '#lib/dto/interfaces.js';
	import { ActiveView } from '#lib/utils/types.js';
	import Map from '../game-board/map/Map.svelte';
	import ResearchBoard from '../game-board/research-board/ResearchBoard.svelte';
	import RoundBooster from '../game-board/RoundBooster.svelte';
	import FederationTokenStack from '../game-board/scoring-board/FederationTokenStack.svelte';
	import ScoringTrack from '../game-board/scoring-board/scoring-track/ScoringTrack.svelte';
	import { getGamePageContext } from '../GamePage.context.js';
	import TurnOrderMinimap from '../turn-order/TurnOrderMinimap.svelte';

	interface Props {
		game: GameStateDto;
		width: number;
		height: number;
		showMinimaps: boolean;
		minimapClicked?: (view: ActiveView) => void;
	}

	let { game, width, height, showMinimaps, minimapClicked = () => {} }: Props = $props();

	const { store } = getGamePageContext();
	const nBoosters = $derived(store.allRoundBoosters.length);
	const federations = $derived(game.boardState.availableFederations.filter((stack) => stack.remaining > 0));
</script>

<div class="main-view wh-full relative flex items-center justify-center overflow-auto">
	{#if showMinimaps}
		<div class="minimap scoring-track">
			<ScoringTrack board={game.boardState.scoringBoard} width={width / 4} />
			<!-- svelte-ignore a11y_click_events_have_key_events, a11y_no_static_element_interactions -->
			<div class="click-trap" onclick={() => minimapClicked(ActiveView.ScoringBoard)}></div>
		</div>
		<div class="minimap research-board zoomable">
			<ResearchBoard board={game.boardState.researchBoard} width={width * 0.3} height={height * 0.3} />
			<!-- svelte-ignore a11y_click_events_have_key_events, a11y_no_static_element_interactions -->
			<div class="click-trap" onclick={() => minimapClicked(ActiveView.ResearchBoard)}></div>
		</div>
		<div class="minimap boosters-and-federations">
			<div class="round-boosters" style:width={`${nBoosters * BOOSTER_AND_FEDERATION_WIDTH + (nBoosters - 1) * BOOSTER_SPACING}px`}>
				{#each store.allRoundBoosters as booster, index (booster.id)}
					<div class="round-booster" style:width={`${BOOSTER_AND_FEDERATION_WIDTH}px`} style:right={`${(BOOSTER_AND_FEDERATION_WIDTH + BOOSTER_SPACING) * index}px`}>
						<RoundBooster {booster} withPlayerInfo={true} nonInteractive={true} />
					</div>
				{/each}
				<!-- svelte-ignore a11y_click_events_have_key_events, a11y_no_static_element_interactions -->
				<div class="click-trap" onclick={() => minimapClicked(ActiveView.ScoringBoard)}></div>
			</div>
			<div
				class="federations"
				style:width={`${federations.length * FEDERATION_WIDTH + (federations.length - 1) * FEDERATION_SPACING}px`}
				style:top={`calc(${BOOSTER_HEIGHT_TO_WIDTH_RATIO * BOOSTER_AND_FEDERATION_WIDTH}px + 8px)`}
			>
				{#each federations as stack, index (stack.type)}
					<div class="federation" style:width={`${FEDERATION_WIDTH}px`} style:right={`${(FEDERATION_WIDTH + FEDERATION_SPACING) * index}px`}>
						<FederationTokenStack {stack} />
					</div>
				{/each}
				<!-- svelte-ignore a11y_click_events_have_key_events, a11y_no_static_element_interactions -->
				<div class="click-trap" onclick={() => minimapClicked(ActiveView.ScoringBoard)}></div>
			</div>
		</div>
		<div class="minimap turn-order">
			<TurnOrderMinimap {game} direction="vertical" />
		</div>
	{/if}
	<div class="wh-full flex justify-center overflow-auto">
		<Map map={game.boardState.map} {height} />
	</div>
</div>

<style>
	.main-view {
		background-color: var(--color-space);
	}

	.minimap {
		position: absolute;
		z-index: 0;
	}

	.minimap:hover {
		z-index: 3;
	}

	.minimap.zoomable:hover {
		zoom: 2;
	}

	.click-trap {
		position: absolute;
		top: 0;
		left: 0;
		right: 0;
		bottom: 0;
		pointer-events: all;
	}

	.scoring-track {
		top: 0;
		left: 0;
	}

	.research-board {
		bottom: 0;
		left: 0;
	}

	.boosters-and-federations {
		top: 0;
		right: 0;
		width: 70px;
	}

	.round-boosters,
	.federations {
		display: flex;
		justify-content: flex-end;
		overflow: hidden;
		transition: width 0.25s;
		position: absolute;
		right: 0;
	}

	.round-boosters:not(:hover),
	.federations:not(:hover) {
		width: 70px !important;
	}

	.round-booster {
		position: absolute;
		top: 0;
	}

	.federation {
		position: absolute;
		bottom: 0;
	}

	.round-booster:first-child,
	.federation:first-child {
		position: static;
	}

	.turn-order {
		bottom: 0;
		right: 0;
	}
</style>
