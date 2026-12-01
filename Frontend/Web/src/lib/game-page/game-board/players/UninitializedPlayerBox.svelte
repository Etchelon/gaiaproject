<script lang="ts">
	import type { PlayerInGameDto } from '#lib/dto/interfaces.js';
	import { assetUrl } from '#lib/utils/miscellanea.js';
	import { animKey } from '../../animation/anim-keys.js';
	import { animTarget } from '../../animation/anim-target.svelte.js';

	let { player, index, isOnline = false }: { player: PlayerInGameDto; index: number; isOnline?: boolean } = $props();
</script>

<div class="player-box bg-white" {@attach animTarget(animKey.box(player.id))}>
	<div class="header text-gray-900">
		<img class="avatar" class:opacity-0={!player.isActive} src={assetUrl('PlayerLoader.webp')} alt="" />
		<div class="info">
			<p class="text-base gaia-font ellipsify">{player.username}</p>
			<div class="race-name">
				<div class="connection-status" style:background-color={isOnline ? 'green' : 'grey'} data-online={isOnline}></div>
				<p class="text-sm gaia-font">No race selected</p>
			</div>
		</div>
		<div class="stats">
			<p class="text-base gaia-font">{index}</p>
			<div class="points">
				<span class="gaia-font">-</span>
				<img class="vp-img" src={assetUrl('Markers/VP.webp')} alt="" />
			</div>
		</div>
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
		align-items: flex-start;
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
		display: flex;
		flex-direction: column;
		min-width: 0;
	}

	.race-name {
		margin-top: auto;
		display: flex;
		align-items: center;
	}

	.connection-status {
		width: 15px;
		height: 15px;
		border-radius: 50%;
		margin-right: 0.5rem;
	}

	.stats {
		flex-shrink: 0;
		display: flex;
		flex-direction: column;
		text-align: end;
	}

	.points {
		display: flex;
		align-items: center;
		margin-top: auto;
	}

	.vp-img {
		height: 1.5rem;
		width: auto;
		object-fit: contain;
		margin-left: 4px;
	}
</style>
