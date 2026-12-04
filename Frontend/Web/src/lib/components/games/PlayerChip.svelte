<script lang="ts">
	import ShellIcon from '#lib/components/ShellIcon.svelte';
	import { AUTOMA_PLAYER_ID, type PlayerInfoDto } from '#lib/dto/interfaces.js';
	import { assetUrl, DEFAULT_AVATAR } from '#lib/utils/miscellanea.js';
	import { getRaceColor, getRaceImage } from '#lib/utils/race-utils.js';

	interface Props {
		player: PlayerInfoDto;
		/** the signed-in user: shown as "You" */
		isYou?: boolean;
		/** the game is over: the placement before the name, no turn ring */
		ended?: boolean;
	}

	let { player, isYou = false, ended = false }: Props = $props();

	const prettyNames: Record<string, string> = { HadschHallas: 'Hadsch Hallas', BalTaks: "Bal T'aks", SpaceGiants: 'Space Giants' };
	const hasRace = $derived(!!player.raceId);
	const image = $derived(hasRace ? assetUrl(`Races/${getRaceImage(player.raceId)}`) : player.avatarUrl || DEFAULT_AVATAR);
	const raceName = $derived(player.raceName ? (prettyNames[player.raceName] ?? player.raceName) : '');
	// the faction's colour rings the portrait; the player whose turn it is gets a second, cyan ring
	const ring = $derived(
		`0 0 0 2px ${hasRace ? getRaceColor(player.raceId) : '#3a4d75'}${player.isActive && !ended ? ', 0 0 0 4px #070b16, 0 0 0 5px #4cc9f0' : ''}`
	);
	const placeColor = (place: number) => (place === 1 ? 'text-gold' : place === 2 ? 'text-slate-300' : place === 3 ? 'text-[#c98b5a]' : 'text-nebula');
</script>

<!-- A player in a game card: faction portrait (or avatar), name, faction and points. -->
<span class="inline-flex max-w-full min-w-0 items-center gap-2 pr-2.5" title={player.username}>
	<span class="grid size-8 shrink-0 place-items-center overflow-hidden rounded-full bg-hull-raised" style:box-shadow={ring}>
		{#if player.id === AUTOMA_PLAYER_ID}
			<ShellIcon name="cog" class="size-5 text-nebula" />
		{:else}
			<img src={image} alt="" class="size-full object-cover" onerror={(e) => ((e.currentTarget as HTMLImageElement).src = DEFAULT_AVATAR)} />
		{/if}
	</span>
	<span class="flex min-w-0 flex-col leading-tight">
		<span class="ellipsify max-w-[12rem] text-[13px] font-medium {player.isActive && !ended ? 'text-atmosphere' : ''}">
			{#if ended && player.placement !== null}<span class="gaia-font mr-1 text-[11px] {placeColor(player.placement)}">{player.placement}°</span>{/if}{isYou
				? 'You'
				: player.username}
		</span>
		<span class="text-[11px] text-nebula">{hasRace ? `${raceName} · ${player.points} VP` : 'Choosing a faction'}</span>
	</span>
</span>
