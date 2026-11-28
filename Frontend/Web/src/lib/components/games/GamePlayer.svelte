<script lang="ts">
	import type { PlayerInfoDto } from '#lib/dto/interfaces.js';
	import { assetUrl, playerInitials } from '#lib/utils/miscellanea.js';
	import { getRaceColors, getRaceImage } from '#lib/utils/race-utils.js';

	let { player }: { player: PlayerInfoDto } = $props();

	const image = $derived(
		player.isActive
			? assetUrl('PlayerLoader.webp')
			: player.raceId !== null
				? assetUrl(`Races/${getRaceImage(player.raceId)}`)
				: (player.avatarUrl ?? `https://ui-avatars.com/api/?name=${encodeURIComponent(player.username)}`)
	);
	const label = $derived(`${player.placement !== null ? `${player.placement}° - ` : ''}${player.username}`);
	const colors = $derived(player.raceId !== null ? getRaceColors(player.raceId) : null);
</script>

<!-- A player's chip: race (or avatar), placement and name, in the race's colours. -->
<span
	class="inline-flex h-12 items-center gap-2 rounded-2xl py-1 pr-3 pl-1.5 {colors ? '' : 'bg-on-surface/12 text-on-surface/87'}"
	style:background={colors?.[0]}
	style:color={colors?.[1]}
>
	<img src={image} alt={playerInitials(player)} class="w-9 rounded-full" />
	<span class="gaia-font text-sm">{label}</span>
</span>
