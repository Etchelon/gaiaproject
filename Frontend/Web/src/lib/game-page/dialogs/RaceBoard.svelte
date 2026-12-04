<script lang="ts">
	import type { Race } from '#lib/dto/enums.js';
	import { assetUrl } from '#lib/utils/miscellanea.js';
	import { getRaceBoard, getRaceName, isNewFaction } from '#lib/utils/race-utils.js';

	let { race }: { race: Race } = $props();

	// The new factions have only their original boards (LF p.13). The Darkanians' picture, cut above their name, is drawn
	// alone: the pair's printed starting marks would mislead someone choosing a faction
	const boardVersion = $derived(isNewFaction(race) ? 'original' : 'rework');
</script>

<img
	class="w-full"
	src={assetUrl(`Races/Boards_${boardVersion}/${getRaceBoard(race)}`)}
	alt={`${getRaceName(race)}'s board`}
	data-race-board={race}
/>
