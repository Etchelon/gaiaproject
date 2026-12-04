<script lang="ts" module>
	const MAX_ORES_KNOWLEDGE = 15;
	const MAX_CREDITS = 30;
	const MAX_DEPLOYABLE_MINES = 8;
	const MAX_DEPLOYABLE_TRADING_STATIONS = 4;
	const MAX_DEPLOYABLE_RESEARCH_LABS = 3;
	const MAX_RESEARCH_STEPS = 5;
</script>

<script lang="ts">
	import { ArtifactType, BuildingType, Race } from '#lib/dto/enums.js';
	import type { PlayerInGameDto } from '#lib/dto/interfaces.js';
	import { assetUrl, countActivatableActions } from '#lib/utils/miscellanea.js';
	import { getRaceColors, getRaceImage, getRaceName } from '#lib/utils/race-utils.js';
	import { animKey } from '../../animation/anim-keys.js';
	import { animTarget } from '../../animation/anim-target.svelte.js';
	import Building from '../map/hex/Building.svelte';
	import ResourceToken from '../ResourceToken.svelte';
	import TweenedNumber from './TweenedNumber.svelte';

	let { player, isOnline = false }: { player: PlayerInGameDto; isOnline?: boolean } = $props();

	const [color, textColor] = $derived(getRaceColors(player.raceId));
	const specialActions = $derived(countActivatableActions(player, false));
	const playerState = $derived(player.state);
	const hasLostPlanet = $derived(playerState.researchAdvancements.navigation === MAX_RESEARCH_STEPS);
	const showNextRoundTurnOrder = $derived(playerState.hasPassed && playerState.nextRoundTurnOrder !== null);
	// the artifacts that count as a mine without being on the map (LF p.15)
	const artifactMines = $derived(
		(playerState.artifacts ?? []).filter((a) => a === ArtifactType.AsteroidMine || a === ArtifactType.ProtoplanetMine).length
	);
</script>

<div class="player-box" {@attach animTarget(animKey.box(player.id))} class:has-passed={playerState.hasPassed} style:background-color={color}>
	<div class="header" style:color={textColor}>
		<img class="avatar" src={player.isActive ? assetUrl('PlayerLoader.webp') : assetUrl(`Races/${getRaceImage(player.raceId)}`)} alt="" />
		<div class="info">
			<p class="text-base gaia-font ellipsify">{player.username}</p>
			<div class="race-name">
				<div class="connection-status" style:background-color={isOnline ? 'green' : 'grey'} data-online={isOnline}></div>
				<p class="text-sm gaia-font">{getRaceName(player.raceId ?? 0)}</p>
			</div>
		</div>
		<div class="stats">
			<p class="text-base gaia-font">
				{showNextRoundTurnOrder ? `N: ${playerState.nextRoundTurnOrder}°` : `${playerState.currentRoundTurnOrder}°`}
			</p>
			<div class="points">
				<span class="gaia-font"><TweenedNumber value={playerState.points} originKey={`${player.id}:points`} />{#if (playerState.auctionPoints ?? 0) > 0}&nbsp;(-<TweenedNumber value={playerState.auctionPoints ?? 0} />){/if}</span>
				<img class="vp-img" src={assetUrl('Markers/VP.webp')} alt="" />
			</div>
		</div>
	</div>
	<div class="player-data">
		<div class="row">
			<div class="resource-indicator" class:maxed-out={playerState.resources.ores === MAX_ORES_KNOWLEDGE}>
				<ResourceToken type="Ores" />
				<span class="gaia-font"><TweenedNumber value={playerState.resources.ores} originKey={`${player.id}:ores`} /></span>
			</div>
			<div class="resource-indicator" class:maxed-out={playerState.resources.credits === MAX_CREDITS}>
				<ResourceToken type="Credits" />
				<span class="gaia-font"><TweenedNumber value={playerState.resources.credits} originKey={`${player.id}:credits`} /></span>
			</div>
			<div class="resource-indicator" class:maxed-out={playerState.resources.knowledge === MAX_ORES_KNOWLEDGE}>
				<ResourceToken type="Knowledge" />
				<span class="gaia-font"><TweenedNumber value={playerState.resources.knowledge} originKey={`${player.id}:knowledge`} /></span>
			</div>
			<div class="resource-indicator">
				<ResourceToken type="Qic" />
				<span class="gaia-font"><TweenedNumber value={playerState.resources.qic} originKey={`${player.id}:qic`} /></span>
			</div>
		</div>
		<div class="row">
			<div class="resource-indicator">
				<ResourceToken type="Hand" />
				<span class="gaia-font"><TweenedNumber value={playerState.income.ores} /></span>
			</div>
			<div class="resource-indicator">
				<ResourceToken type="Hand" />
				<span class="gaia-font"><TweenedNumber value={playerState.income.credits} /></span>
			</div>
			<div class="resource-indicator">
				<ResourceToken type="Hand" />
				<span class="gaia-font"><TweenedNumber value={playerState.income.knowledge} /></span>
			</div>
			<div class="resource-indicator">
				<ResourceToken type="Hand" />
				<span class="gaia-font"><TweenedNumber value={playerState.income.qic} /></span>
			</div>
			<!-- the VP of the Economy tile's VP side (LF p.6), paid with the income -->
			{#if playerState.income.points !== undefined}
				<div class="resource-indicator" data-income-points title="VP earned in each income phase">
					<ResourceToken type="Hand" />
					<span class="gaia-font"><TweenedNumber value={playerState.income.points} /> VP</span>
				</div>
			{/if}
		</div>
		<div class="row">
			<div class="resource-indicator">
				<ResourceToken type="Power" />
				<span class="gaia-font">
					<TweenedNumber value={playerState.resources.power.bowl1} />{#if playerState.resources.power.brainstone === 1}{' (B)'}{/if}/<TweenedNumber value={playerState.resources.power.bowl2} />{#if playerState.resources.power.brainstone === 2}{' (B)'}{/if}/<TweenedNumber value={playerState.resources.power.bowl3} />{#if playerState.resources.power.brainstone === 3}{' (B)'}{/if}
					(Gaia: <TweenedNumber value={playerState.resources.power.gaiaArea} />{#if playerState.resources.power.brainstone === 4}{' (B)'}{/if})
				</span>
			</div>
			<div class="resource-indicator">
				<ResourceToken type="Hand" />
				<span class="gaia-font"><TweenedNumber value={playerState.income.power} /> (+<TweenedNumber value={playerState.income.powerTokens} />){#if playerState.income.areaThreePowerTokens !== undefined}<span data-income-area3>{' '}(+<TweenedNumber value={playerState.income.areaThreePowerTokens} /> III)</span>{/if}</span>
			</div>
		</div>
		<hr />
		<div class="row">
			<div class="resource-indicator">
				<ResourceToken type="Terraformation" scale={0.9} />
				<span class="gaia-font"><TweenedNumber value={playerState.terraformingCost} />{#if playerState.tempTerraformingSteps}{' '}(+<TweenedNumber value={playerState.tempTerraformingSteps} />){/if}</span>
			</div>
			<div class="resource-indicator">
				<ResourceToken type="Navigation" scale={0.9} />
				<span class="gaia-font"><TweenedNumber value={playerState.navigationRange} />{#if playerState.rangeBoost}{' '}(+<TweenedNumber value={playerState.rangeBoost} />){/if}</span>
			</div>
			<div class="resource-indicator">
				<ResourceToken type="PlanetTypes" scale={0.8} />
				<span class="gaia-font"><TweenedNumber value={playerState.knownPlanetTypes} /></span>
			</div>
			<div class="resource-indicator">
				<ResourceToken imageUrl="GaiaMarker.webp" scale={0.8} />
				<span class="gaia-font"><TweenedNumber value={playerState.gaiaPlanets} /></span>
			</div>
			<div class="resource-indicator">
				<ResourceToken type="Sectors" scale={0.7} />
				<span class="gaia-font"><TweenedNumber value={playerState.colonizedSectors} /></span>
			</div>
		</div>
		<div class="row-spacer"></div>
		<div class="row">
			{#if player.raceId !== null}
				<div class="resource-indicator fixed-height">
					<Building raceId={player.raceId} type={BuildingType.Gaiaformer} noAnimation />
					<span class="gaia-font"><TweenedNumber value={playerState.usableGaiaformers} />/<TweenedNumber value={playerState.unlockedGaiaformers} /></span>
				</div>
			{/if}
			<div class="resource-indicator fixed-height">
				<ResourceToken type="ActionToken" scale={0.9} />
				<span class="gaia-font"><TweenedNumber value={specialActions.available} />/<TweenedNumber value={specialActions.all} /></span>
			</div>
			<div class="resource-indicator">
				<ResourceToken type="Federations" scale={0.9} />
				<span class="gaia-font"><TweenedNumber value={playerState.usableFederations} />/<TweenedNumber value={playerState.numFederationTokens} /></span>
			</div>
			{#if playerState.shuttlesLeft !== undefined}
				<div class="resource-indicator">
					<ResourceToken type="Shuttle" scale={0.8} />
					<span class="gaia-font"><TweenedNumber value={playerState.shuttlesLeft} /></span>
				</div>
			{/if}
			<div class="resource-indicator" class:invisible={player.raceId !== Race.Ivits}>
				<ResourceToken type="RecordToken" scale={0.7} />
				<span class="gaia-font">{playerState.additionalInfo}</span>
			</div>
		</div>
		<hr />
		{#if player.raceId !== null}
			<div class="row">
				<div class="resource-indicator fixed-height" class:maxed-out={playerState.buildings.mines === MAX_DEPLOYABLE_MINES}>
					<Building raceId={player.raceId} type={BuildingType.Mine} noAnimation />
					<span class="gaia-font"><TweenedNumber value={playerState.buildings.mines} /></span>
					{#if hasLostPlanet}
						<span class="gaia-font">+LP</span>
					{/if}
					{#if artifactMines > 0}
						<span class="gaia-font" data-artifact-mines={artifactMines} title="Artifacts that count as a mine">{'+A'.repeat(artifactMines)}</span>
					{/if}
				</div>
				<div class="resource-indicator fixed-height" class:maxed-out={playerState.buildings.tradingStations === MAX_DEPLOYABLE_TRADING_STATIONS}>
					<Building raceId={player.raceId} type={BuildingType.TradingStation} noAnimation />
					<span class="gaia-font"><TweenedNumber value={playerState.buildings.tradingStations} /></span>
				</div>
				<div class="resource-indicator fixed-height" class:maxed-out={playerState.buildings.researchLabs === MAX_DEPLOYABLE_RESEARCH_LABS}>
					<Building raceId={player.raceId} type={BuildingType.ResearchLab} noAnimation />
					<span class="gaia-font"><TweenedNumber value={playerState.buildings.researchLabs} /></span>
				</div>
				<div class="resource-indicator fixed-height" class:maxed-out={playerState.buildings.planetaryInstitute}>
					<Building raceId={player.raceId} type={BuildingType.PlanetaryInstitute} noAnimation />
					<span class="gaia-font"><TweenedNumber value={Number(playerState.buildings.planetaryInstitute)} /></span>
				</div>
				<div class="resource-indicator fixed-height" class:maxed-out={playerState.buildings.academyLeft && playerState.buildings.academyRight}>
					<Building raceId={player.raceId} type={BuildingType.AcademyLeft} noAnimation />
					<span class="gaia-font"><TweenedNumber value={Number(playerState.buildings.academyLeft) + Number(playerState.buildings.academyRight)} /></span>
				</div>
			</div>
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

	.player-box.has-passed {
		opacity: 0.7;
	}

	.player-data {
		padding: 4px 8px;
		background-color: white;
		color: black;
	}

	.resource-indicator {
		display: flex;
		align-items: center;
	}

	.resource-indicator > :global(img),
	.resource-indicator > :global(.building) {
		width: 35px;
		margin-right: 4px;
	}

	.resource-indicator > span {
		font-size: 0.75rem;
	}

	.maxed-out > span {
		color: rgb(210, 19, 24);
	}

	.fixed-height {
		height: 35px;
	}

	.invisible {
		visibility: hidden;
	}

	.row {
		display: flex;
		align-items: center;
		justify-content: space-between;
		height: 30px;
	}

	.row-spacer {
		width: 100%;
		margin-top: 4px;
	}
</style>
