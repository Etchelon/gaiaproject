<script lang="ts">
	import type { Race } from '#lib/dto/enums.js';
	import { assetUrl } from '#lib/utils/miscellanea.js';
	import { getRaceImage } from '#lib/utils/race-utils.js';

	let { race, username, orderLabel }: { race: Race; username: string; orderLabel: string } = $props();

	const RACE_AVATAR_WIDTH = 50;
</script>

<div class="flex items-center justify-start">
	<div class="relative">
		<div class="gaia-font absolute bottom-0 left-0 text-white">{orderLabel}</div>
		<img style:width={`${RACE_AVATAR_WIDTH}px`} src={assetUrl(`Races/${getRaceImage(race)}`)} alt="" />
	</div>
	<small class="gaia-font ellipsify ml-2 overflow-x-hidden text-sm">{username.substring(0, 3)}</small>
</div>
