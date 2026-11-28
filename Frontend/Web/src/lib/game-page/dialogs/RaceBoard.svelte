<script lang="ts" module>
	const boardVersion = 'rework';
</script>

<script lang="ts">
	import type { Race } from '#lib/dto/enums.js';
	import { assetUrl } from '#lib/utils/miscellanea.js';
	import { getRaceBoard, getRaceName } from '#lib/utils/race-utils.js';

	let { race }: { race: Race } = $props();
</script>

<img class="w-full" src={assetUrl(`Races/Boards_${boardVersion}/${getRaceBoard(race)}`)} alt={`${getRaceName(race)}'s board`} />
