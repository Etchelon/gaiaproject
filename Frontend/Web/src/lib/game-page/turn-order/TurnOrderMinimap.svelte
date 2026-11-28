<script lang="ts">
	import { GamePhase } from '#lib/dto/enums.js';
	import type { GameStateDto } from '#lib/dto/interfaces.js';
	import { isAuctionOngoing, isLastRound } from '#lib/utils/miscellanea.js';
	import { getGamePageContext } from '../GamePage.context.js';
	import OngoingAuction from './OngoingAuction.svelte';
	import PlayerAvatar from './PlayerAvatar.svelte';

	let { game, direction }: { game: GameStateDto; direction: 'vertical' | 'horizontal' } = $props();

	const { store } = getGamePageContext();
	const list = $derived(direction === 'vertical' ? 'flex flex-col justify-center items-center' : 'flex');
	const item = $derived(direction === 'vertical' ? 'mt-1' : 'ml-2');
</script>

<div class="rounded-lg border-2 border-solid border-gray-400 bg-gray-900 p-2">
	{#if isAuctionOngoing(game)}
		<div class="gaia-font">Auction</div>
		<div class={list}>
			{#each game.auctionState?.auctionedRaces ?? [] as auction, index (index)}
				<div class="w-full">
					<OngoingAuction race={auction.race} username={auction.playerUsername ?? 'No bid'} orderLabel={`${auction.order + 1}°`} />
				</div>
			{/each}
		</div>
	{:else}
		<div>
			<p class="gaia-font m-0 text-white">Round {game.currentRound}</p>
			<div class={list}>
				{#each store.sortedActivePlayers as p (p.id)}
					<div class={item}>
						<PlayerAvatar race={p.raceId} username={p.username} orderLabel={`${p.state?.currentRoundTurnOrder ?? 0}°`} />
					</div>
				{/each}
			</div>
		</div>
		{#if game.currentPhase !== GamePhase.Setup && !isLastRound(game) && store.sortedPassedPlayers.length > 0}
			<div class="ml-2">
				<p class="gaia-font m-0 text-white">Round {game.currentRound + 1}</p>
				<div class={list}>
					{#each store.sortedPassedPlayers as pp (pp.id)}
						<div class={item}>
							<PlayerAvatar race={pp.raceId} username={pp.username} orderLabel={`${pp.state.nextRoundTurnOrder}°`} />
						</div>
					{/each}
				</div>
			</div>
		{/if}
	{/if}
</div>
