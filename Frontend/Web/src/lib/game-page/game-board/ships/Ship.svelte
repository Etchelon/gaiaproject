<script lang="ts">
	import type { PlayerInGameDto, ShipDto } from '#lib/dto/interfaces.js';
	import { assetUrl } from '#lib/utils/miscellanea.js';
	import { localizeEnum } from '#lib/utils/localization.js';
	import { getBuildingColor } from '../map/hex/Building.svelte';
	import { SHIP_LAYOUTS, SHUTTLE_HEIGHT } from './ship-layouts.js';

	/** A ship's picture, as wide as its parent, with the players' shuttles on their spaces */
	let { ship, players }: { ship: ShipDto; players: PlayerInGameDto[] } = $props();

	const layout = $derived(SHIP_LAYOUTS[ship.id]);
	const shuttleColor = (playerId: string) => {
		const raceId = players.find((p) => p.id === playerId)?.raceId ?? null;
		return raceId === null ? 'grey' : getBuildingColor(raceId);
	};
</script>

<div class="ship">
	<img class="picture" src={assetUrl(`Boards/Ships/${layout.picture}`)} alt={localizeEnum(ship.id, 'Spaceship')} />
	{#each ship.shuttles as shuttle (shuttle.space)}
		<img
			class="shuttle"
			style:left={`${layout.shuttleSpacesX}%`}
			style:top={`${layout.shuttleSpacesY[shuttle.space - 1]}%`}
			style:height={`${SHUTTLE_HEIGHT}%`}
			src={assetUrl(`Markers/Shuttles/${shuttleColor(shuttle.playerId)}.webp`)}
			alt=""
		/>
	{/each}
</div>

<style>
	.ship {
		position: relative;
		width: 100%;
	}

	.picture {
		display: block;
		width: 100%;
	}

	/* centred on its space: the same rule as the page that set the percentages */
	.shuttle {
		position: absolute;
		transform: translate(-50%, -50%);
	}
</style>
