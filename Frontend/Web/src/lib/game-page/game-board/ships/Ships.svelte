<script lang="ts">
	import type { PlayerInGameDto, ShipDto } from '#lib/dto/interfaces.js';
	import { assetUrl } from '#lib/utils/miscellanea.js';
	import { getRaceImage } from '#lib/utils/race-utils.js';
	import Ship from './Ship.svelte';

	/** A Lost Fleet game's ships, one under the other, then every player's Exploration board */
	let { ships, players }: { ships: ShipDto[]; players: PlayerInGameDto[] } = $props();
</script>

<div class="flex w-full flex-col gap-2">
	{#each ships as ship (ship.id)}
		<Ship {ship} {players} />
	{/each}
	<div class="flex flex-wrap gap-4">
		{#each players as player (player.id)}
			<div class="flex flex-col items-center gap-1">
				<p class="gaia-font text-base">{player.username}</p>
				<!-- a player who has not chosen a faction yet has no state (null from the server): no shuttles, no board -->
				{#if player.state && player.raceId !== null}
					<div class="flex items-center gap-1">
						<img class="h-6 w-auto" src={assetUrl('Markers/Shuttle.webp')} alt="Shuttles left" />
						<span class="gaia-font text-sm">{player.state.shuttlesLeft ?? 0}</span>
					</div>
					<img class="max-w-none" src={assetUrl(`Races/Exploration/${getRaceImage(player.raceId)}`)} alt="" />
				{/if}
			</div>
		{/each}
	</div>
</div>
