<script lang="ts">
	import type { Race } from '#lib/dto/enums.js';
	import type { AuctionDto } from '#lib/dto/interfaces.js';
	import { getRaceName } from '#lib/utils/race-utils.js';
	import SelectableRaceAvatar from '../select-race/SelectableRaceAvatar.svelte';

	let { auction, selected, onSelected }: { auction: AuctionDto; selected: boolean; onSelected: (r: Race) => void } = $props();
</script>

<div class="flex flex-col items-center">
	<h6 class="gaia-font">{getRaceName(auction.race)}</h6>
	<SelectableRaceAvatar race={auction.race} {selected} {onSelected} />
	{#if auction.playerUsername}
		<div class="gaia-font mt-1 flex flex-col items-center">
			<p>{auction.playerUsername}</p>
			<p>{`${auction.points} VP`}</p>
		</div>
	{/if}
</div>
