<script lang="ts">
	import type { Race } from '#lib/dto/enums.js';
	import { assetUrl } from '#lib/utils/miscellanea.js';
	import { getRaceBoard, getRaceName } from '#lib/utils/race-utils.js';

	let { race }: { race: Race } = $props();
</script>

<!-- every faction's original board, its own starting marks on the resource track (PlayerBoard says how it is made) -->
<img
	class="w-full"
	src={assetUrl(`Races/Boards_original/${getRaceBoard(race)}`)}
	alt={`${getRaceName(race)}'s board`}
	data-race-board={race}
/>
