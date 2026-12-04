<script lang="ts" module>
	const BOOSTER_TO_BOARD_RATIO = 16;
</script>

<script lang="ts">
	import type { PlayerInGameDto } from '#lib/dto/interfaces.js';
	import Artifact from '../Artifact.svelte';
	import FederationToken from '../FederationToken.svelte';
	import RoundBooster from '../RoundBooster.svelte';
	import PlayerBoard from './PlayerBoard.svelte';
	import PlayerTechnologyTile from './PlayerTechnologyTile.svelte';

	let { player, framed = true }: { player: PlayerInGameDto; framed?: boolean } = $props();
</script>

{#if player.state}
	<div class={framed ? 'rounded-md border border-gray-500 p-1 sm:p-2 md:border-2 md:p-2' : ''}>
		<div class="flex items-stretch">
			<div class="flex-initial" style:width={`calc(100% * ${BOOSTER_TO_BOARD_RATIO - 1} / ${BOOSTER_TO_BOARD_RATIO})`}>
				<PlayerBoard {player} />
			</div>
			<div class="w-2 shrink-0 sm:w-3 md:w-4"></div>
			<div class="flex shrink-0 flex-col" style:width={`calc(100% / ${BOOSTER_TO_BOARD_RATIO})`}>
				{#if player.state.roundBooster}
					<div class="mb-2 w-full md:mb-4">
						<RoundBooster booster={player.state.roundBooster} withPlayerInfo={true} playerId={player.id} />
					</div>
				{/if}
				<div class="flex w-full flex-wrap justify-center">
					{#each player.state.federationTokens as token, index (index)}
						<div class="mb-3 w-3/4 last:mb-0">
							<FederationToken type={token.id} playerId={player.id} used={token.usedForTechOrAdvancedTile} />
						</div>
					{/each}
				</div>
			</div>
		</div>
		{#if player.state.technologyTiles.length > 0}
			<div class="mt-1 flex flex-wrap md:mt-3">
				{#each player.state.technologyTiles as tile (tile.id)}
					<div class="tech-tile-wrapper mr-1 md:mr-3">
						<PlayerTechnologyTile {tile} playerId={player.id} />
					</div>
				{/each}
			</div>
		{/if}
		<!-- the artifacts taken from the Twilight (LF p.9) -->
		{#if player.state.artifacts && player.state.artifacts.length > 0}
			<div class="mt-1 flex flex-wrap md:mt-3">
				{#each player.state.artifacts as artifact (artifact)}
					<div class="artifact-wrapper mr-1 md:mr-3" data-own-artifact={artifact}>
						<Artifact type={artifact} />
					</div>
				{/each}
			</div>
		{/if}
	</div>
{/if}

<style>
	.tech-tile-wrapper {
		width: 10%;
	}

	.artifact-wrapper {
		width: 8%;
	}
</style>
