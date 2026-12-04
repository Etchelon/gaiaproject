<script lang="ts">
	import { BuildingType, Race } from '#lib/dto/enums.js';
	import { assetUrl } from '#lib/utils/miscellanea.js';
	import ActionToken from '../game-board/ActionToken.svelte';
	import AdvancedTechnologyTile from '../game-board/AdvancedTechnologyTile.svelte';
	import Artifact from '../game-board/Artifact.svelte';
	import FederationToken from '../game-board/FederationToken.svelte';
	import Building from '../game-board/map/hex/Building.svelte';
	import LostPlanet from '../game-board/map/hex/LostPlanet.svelte';
	import Satellite from '../game-board/map/hex/Satellite.svelte';
	import RoundBooster from '../game-board/RoundBooster.svelte';
	import StandardTechnologyTile from '../game-board/StandardTechnologyTile.svelte';
	import type { SpriteRun } from './MovePlayer.svelte.js';

	/** One piece of a move: drawn at its start box, it runs one animation to its end box and then goes */
	let { run }: { run: SpriteRun } = $props();

	const { sprite, mode, from, to, duration, done } = $derived(run);
	const race = $derived('race' in sprite ? (sprite.race ?? Race.None) : Race.None);

	function animate(node: HTMLElement) {
		const keyframes: Keyframe[] =
			mode === 'drop'
				? [
						{ transform: 'scale(1.3)', opacity: 0 },
						{ transform: 'scale(1)', opacity: 1 }
					]
				: [
						{ transform: 'none' },
						{
							transform: `translate(${to.x + to.width / 2 - (from.x + from.width / 2)}px, ${to.y + to.height / 2 - (from.y + from.height / 2)}px) scale(${to.width / from.width})`
						}
					];
		const animation = node.animate(keyframes, { duration, easing: mode === 'drop' ? 'ease-out' : 'ease-in-out', fill: 'forwards' });
		animation.onfinish = done;
		animation.oncancel = done;
		return () => animation.cancel();
	}
</script>

<div
	class="sprite"
	style:left={`${from.x}px`}
	style:top={`${from.y}px`}
	style:width={`${from.width}px`}
	style:height={`${from.height}px`}
	{@attach animate}
>
	{#if sprite.kind === 'building'}
		{#if sprite.building === BuildingType.LostPlanet}
			<LostPlanet raceId={race} width={from.width} />
		{:else if sprite.building === BuildingType.IvitsSpaceStation}
			<img class="piece" src={assetUrl('Markers/SpaceStation.webp')} alt="" />
		{:else}
			<Building raceId={race} type={sprite.building} onMap noAnimation />
		{/if}
	{:else if sprite.kind === 'satellite'}
		<div class="centred"><Satellite raceId={race} width={from.width / 5} /></div>
	{:else if sprite.kind === 'action-token'}
		<div class="centred"><div class="token"><ActionToken /></div></div>
	{:else if sprite.kind === 'standard-tile'}
		<StandardTechnologyTile type={sprite.tile} />
	{:else if sprite.kind === 'advanced-tile'}
		<AdvancedTechnologyTile type={sprite.tile} />
	{:else if sprite.kind === 'federation-token'}
		<FederationToken type={sprite.token} />
	{:else if sprite.kind === 'artifact'}
		<Artifact type={sprite.artifact} />
	{:else}
		<RoundBooster booster={{ id: sprite.booster, used: false, inactive: false }} nonInteractive marked={false} />
	{/if}
</div>

<style>
	.sprite {
		position: absolute;
		transform-origin: center;
		will-change: transform;
	}

	.piece {
		width: 75%;
		margin: 12.5%;
	}

	.centred {
		display: flex;
		align-items: center;
		justify-content: center;
		width: 100%;
		height: 100%;
	}

	.token {
		width: 50%;
	}
</style>
