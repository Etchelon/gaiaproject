<script lang="ts">
	import { AutomaDifficulty } from '#lib/dto/enums.js';
	import type { PlayerInGameDto } from '#lib/dto/interfaces.js';
	import { assetUrl } from '#lib/utils/miscellanea.js';
	import { getRaceColors, getRaceImage, getRaceName } from '#lib/utils/race-utils.js';
	import { animKey } from '../../animation/anim-keys.js';
	import { animTarget } from '../../animation/anim-target.svelte.js';
	import RoundBooster from '../RoundBooster.svelte';
	import TweenedNumber from './TweenedNumber.svelte';

	let { player }: { player: PlayerInGameDto } = $props();

	const [color, textColor] = $derived(getRaceColors(player.raceId));
	const playerState = $derived(player.state);
	// PlayerBox renders this only for the Automa's seat, which always carries its panel
	const automa = $derived(player.automa!);
</script>

<div class="player-box" {@attach animTarget(animKey.box(player.id))} class:has-passed={playerState.hasPassed} style:background-color={color}>
	<div class="header" style:color={textColor}>
		<img class="avatar" src={assetUrl(`Races/${getRaceImage(player.raceId)}`)} alt="" />
		<p class="info text-base gaia-font ellipsify">Automa · {getRaceName(player.raceId)} · {AutomaDifficulty[automa.difficulty]}</p>
		<div class="points">
			<span class="gaia-font"><TweenedNumber value={playerState.points} originKey={`${player.id}:points`} /></span>
			<img class="vp-img" src={assetUrl('Markers/VP.webp')} alt="" />
		</div>
	</div>
	<div class="player-data">
		<div class="booster-row">
			<span class="gaia-font text-xs">Booster:</span>
			{#if playerState.roundBooster}
				<div class="booster"><RoundBooster booster={playerState.roundBooster} withPlayerInfo playerId={player.id} /></div>
			{/if}
			<span class="gaia-font ml-auto text-xs">Cards left: <TweenedNumber value={automa.cardsLeft} /></span>
		</div>
		{#if automa.actionCard}
			<p class="text-xs"><span class="gaia-font">Action: {automa.actionCard.number}</span> {automa.actionCard.text}</p>
		{/if}
		{#if automa.supportCard}
			<p class="text-xs"><span class="gaia-font">Support: {automa.supportCard.number}</span> {automa.supportCard.text}</p>
		{/if}
		{#if automa.discard.length > 0}
			<p class="text-xs"><span class="gaia-font">Discard:</span> {automa.discard.join(', ')}</p>
		{/if}
	</div>
</div>

<style>
	.player-box {
		width: 100%;
		min-width: 250px;
		padding: 8px;
	}

	.header {
		display: flex;
		align-items: center;
		width: 100%;
		height: 50px;
		margin-bottom: 8px;
	}

	.avatar {
		flex-shrink: 0;
		height: 100%;
		object-fit: contain;
		margin-right: 8px;
	}

	.info {
		flex: 1 1 auto;
		min-width: 0;
	}

	.points {
		flex-shrink: 0;
		display: flex;
		align-items: center;
	}

	.vp-img {
		height: 1.5rem;
		width: auto;
		object-fit: contain;
		margin-left: 4px;
	}

	.player-box.has-passed {
		opacity: 0.7;
	}

	.player-data {
		display: flex;
		flex-direction: column;
		gap: 4px;
		padding: 4px 8px;
		background-color: white;
		color: black;
	}

	.booster-row {
		display: flex;
		align-items: center;
		gap: 8px;
	}

	.booster {
		position: relative;
		width: 25%;
		flex-shrink: 0;
	}
</style>
