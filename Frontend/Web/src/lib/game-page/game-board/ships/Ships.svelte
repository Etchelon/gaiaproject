<script lang="ts">
	import type { PlayerInGameDto, ShipDto } from '#lib/dto/interfaces.js';
	import { Race } from '#lib/dto/enums.js';
	import { assetUrl } from '#lib/utils/miscellanea.js';
	import { getRaceImage } from '#lib/utils/race-utils.js';
	import { getGamePageContext } from '../../GamePage.context.js';
	import ActionSpace from '../ActionSpace.svelte';
	import TerraformingBoard from '../terraforming-board/TerraformingBoard.svelte';
	import Ship from './Ship.svelte';

	/** A Lost Fleet game's ships, one under the other, then the terraforming board and every player's Exploration board */
	let { ships, players }: { ships: ShipDto[]; players: PlayerInGameDto[] } = $props();

	const { store } = getGamePageContext();
	// the terraforming board stays reachable from the game page (LF p.8); only a Lost Fleet game that laid it has a row
	const terraformingRow = $derived(store.game.boardState.terraformingRow);

	/** What the special action of a faction's Exploration board does (LF p.11), by faction */
	const explorationActionTitles: Partial<Record<Race, string>> = {
		[Race.Gleens]: 'Special action, once a round: 2 more range for one mine, Gaia project or exploration',
		[Race.SpaceGiants]: 'Special action, once a round: a mine with 2 free terraforming steps (a third paid in ore)'
	};
</script>

<div class="flex w-full flex-col gap-2">
	{#each ships as ship (ship.id)}
		<Ship {ship} {players} />
	{/each}
	{#if terraformingRow}
		<div class="flex flex-col items-start gap-1">
			<p class="gaia-font text-base">Terraforming board</p>
			<div class="w-40">
				<TerraformingBoard row={terraformingRow} />
			</div>
		</div>
	{/if}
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
					<div class="relative">
						<img class="block max-w-none" src={assetUrl(`Races/Exploration/${getRaceImage(player.raceId)}`)} alt="" />
						<!-- the special action printed on an Exploration board (the Gleens', the Space Giants'); the Bescods' lies on their faction board -->
						{#if player.state.raceActionSpace && player.raceId !== Race.Bescods}
							<div
								class="exploration-action"
								data-exploration-action={player.raceId}
								title={explorationActionTitles[player.raceId]}
							>
								<ActionSpace space={player.state.raceActionSpace} />
							</div>
						{/if}
					</div>
				{/if}
			</div>
		{/each}
	</div>
</div>

<style>
	/* over the red octagon of the board, in percentages of the picture (159 x 443) */
	.exploration-action {
		position: absolute;
		left: 27%;
		top: 25.5%;
		width: 45%;
		height: 14.5%;
	}
</style>
