<script lang="ts" module>
	import { BuildingType, LantidsInstituteSide, Race } from '#lib/dto/enums.js';

	const boardVersion = 'rework';
	const WIDTH_TO_HEIGHT_RATIO = 1.577;

	//#region Resources

	const resourceGeometry = new Map<number, { base: number; multiplier: number }>([
		[0, { base: 5, multiplier: 1 }],
		[1, { base: 13, multiplier: 0.5 }],
		[2, { base: 19, multiplier: 0.5 }],
		[3, { base: 25, multiplier: 0.5 }],
		[4, { base: 32, multiplier: 0.5 }],
		[5, { base: 38, multiplier: 0.5 }],
		[6, { base: 44, multiplier: 0.5 }],
		[7, { base: 50.5, multiplier: 0.5 }],
		[8, { base: 56.5, multiplier: 0.5 }],
		[9, { base: 62.5, multiplier: 0.5 }],
		[10, { base: 69.5, multiplier: 0.5 }],
		[11, { base: 75, multiplier: 0.5 }],
		[12, { base: 80, multiplier: 0.5 }],
		[13, { base: 85, multiplier: 0.5 }],
		[14, { base: 89.5, multiplier: 0.5 }],
		[15, { base: 94.5, multiplier: 0.5 }]
	]);
	const resourceX = (qty: number, offset = 0) => {
		const { base, multiplier } = resourceGeometry.get(qty) ?? { base: 0, multiplier: 0 };
		return `${base + offset * multiplier}%`;
	};

	//#endregion

	//#region Items geometry

	interface BuildingGeometry {
		w: number;
		h: number;
		x: number;
		y: number;
		spacing?: number;
	}

	const resourcesH = 0.055;
	const buildingGeometries: Record<string, BuildingGeometry> = {
		mine: { w: 0.0381, h: 0.085, x: 0.1315, y: 0.865, spacing: 0.0502 },
		ts: { w: 0.0381, h: 0.0984, x: 0.1315, y: 0.68, spacing: 0.0502 },
		rl: { w: 0.0623, h: 0.0984, x: 0.4758, y: 0.68, spacing: 0.0727 },
		pi: { w: 0.083, h: 0.1311, x: 0.1384, y: 0.459 },
		piBescods: { w: 0.083, h: 0.1311, x: 0.45, y: 0.459 },
		piAsAmbas: { w: 0.08, h: 0.098, x: 0.235, y: 0.4875 },
		piAsFiraks: { w: 0.08, h: 0.098, x: 0.2075, y: 0.49 },
		piAsIvits: { w: 0.07, h: 0.098, x: 0.2375, y: 0.48 },
		acl: { w: 0.0692, h: 0.153, x: 0.4814, y: 0.4481 },
		aclBescods: { w: 0.0692, h: 0.153, x: 0.11, y: 0.4481 },
		acr: { w: 0.0692, h: 0.153, x: 0.5955, y: 0.4481 },
		acrBescods: { w: 0.0692, h: 0.153, x: 0.22, y: 0.4481 },
		acrAs: { w: 0.06, h: 0.098, x: 0.61, y: 0.5 },
		acrAsBescods: { w: 0.06, h: 0.098, x: 0.24, y: 0.5 },
		gf: { w: 0.0623, h: 0.0984, x: 0.75, y: 0.305, spacing: 0.0775 },
		raceAsBescods: { w: 0.07, h: 0.098, x: 0.885, y: 0.1675 },
		// the box of the planetary institute's ability on the Lantids' board, which their adjustment tile covers
		lantidsInstitute: { w: 0.197, h: 0.16, x: 0.136, y: 0.446 }
	};
	const lantidsInstituteTiles: Record<LantidsInstituteSide, { picture: string; title: string }> = {
		[LantidsInstituteSide.SoloAndTwoPlayers]: {
			picture: 'Boards/Overlays/LantidsInstitute2P.webp',
			title: "Planetary institute with 2 players: 2 knowledge for a mine beside another player's and for a mine on a Terra planet"
		},
		[LantidsInstituteSide.ThreePlayers]: {
			picture: 'Boards/Overlays/LantidsInstitute3P.webp',
			title: "Planetary institute with 3 players: 2 knowledge and 1 power for a mine beside another player's"
		}
	};

	const gfgaX = 0.01;
	const gfgaSpacing = 0.085;

	//#endregion

	const boardElementStyle = (type: string, left?: number) => `
		width: ${buildingGeometries[type].w * 100}%;
		height: ${buildingGeometries[type].h * 100}%;
		top: ${buildingGeometries[type].y * 100}%;
		left: ${left ?? buildingGeometries[type].x * 100}%;
	`;

	// the n-th of the buildings still on the board, counted from the right (the board fills from the left)
	const remainingBuildingStyle = (type: 'ts' | 'rl' | 'mine', max: number, n: number) =>
		boardElementStyle(type, (buildingGeometries[type].x + (buildingGeometries[type].spacing ?? 0) * (max - 1 - n)) * 100);
</script>

<script lang="ts">
	import type { PlayerInGameDto } from '#lib/dto/interfaces.js';
	import { assetUrl, withAspectRatioW } from '#lib/utils/miscellanea.js';
	import { getRaceBoard } from '#lib/utils/race-utils.js';
	import ActionSpace from '../ActionSpace.svelte';
	import Building from '../map/hex/Building.svelte';
	import ResourceToken from '../ResourceToken.svelte';

	let { player }: { player: PlayerInGameDto } = $props();

	const isBescods = $derived(player?.raceId === Race.Bescods);
	const race = $derived(player?.raceId ?? Race.None);
</script>

{#if player?.state}
	<div style={withAspectRatioW(WIDTH_TO_HEIGHT_RATIO)}>
		<div class="wh-full absolute top-0 left-0 flex items-center justify-center">
			<img class="wh-full" src={assetUrl(`Races/Boards_${boardVersion}/${getRaceBoard(player.raceId)}`)} alt="" />
			<div class="absolute top-0 left-0 w-full" style:height={`${resourcesH * 100}%`}>
				<div class="token" style:left={resourceX(player.state.resources.ores, -1)}>
					<ResourceToken type="Ores" />
				</div>
				<div class="token" style:left={resourceX(player.state.resources.knowledge)}>
					<ResourceToken type="Knowledge" />
				</div>
				<div class="token" style:left={resourceX(Math.min(player.state.resources.credits, 15), 1)}>
					<ResourceToken type="Credits" />
				</div>
				{#if player.state.resources.credits > 15}
					<div class="token" style:left={resourceX(player.state.resources.credits - 15, -2)}>
						<ResourceToken type="Credits" />
					</div>
				{/if}
			</div>
			<!-- only the Bescods' race action lies on the faction board: the Gleens' is on their Exploration board (Ships.svelte) -->
			{#if player.state.raceActionSpace && isBescods}
				<div class="action-space" style={boardElementStyle('raceAsBescods')}>
					<ActionSpace space={player.state.raceActionSpace} />
				</div>
			{/if}
			<!-- the side 0 is a number like any other: != null, not a plain truthiness test -->
			{#if player.state.lantidsInstituteTile != null}
				<img
					class="lantids-institute"
					style={boardElementStyle('lantidsInstitute')}
					src={assetUrl(lantidsInstituteTiles[player.state.lantidsInstituteTile].picture)}
					alt=""
					title={lantidsInstituteTiles[player.state.lantidsInstituteTile].title}
					data-lantids-institute={player.state.lantidsInstituteTile}
				/>
			{/if}
			{#if !player.state.buildings.planetaryInstitute}
				<div class="action-space" style={isBescods ? boardElementStyle('piBescods') : boardElementStyle('pi')}>
					<Building type={BuildingType.PlanetaryInstitute} raceId={race} />
				</div>
			{/if}
			{#if player.state.planetaryInstituteActionSpace}
				<div class="action-space" style={boardElementStyle(race === Race.Ambas ? 'piAsAmbas' : race === Race.Firaks ? 'piAsFiraks' : 'piAsIvits')}>
					<ActionSpace space={player.state.planetaryInstituteActionSpace} />
				</div>
			{/if}
			{#if !player.state.buildings.academyLeft}
				<div class="action-space" style={isBescods ? boardElementStyle('aclBescods') : boardElementStyle('acl')}>
					<Building type={BuildingType.AcademyLeft} raceId={race} />
				</div>
			{/if}
			{#if !player.state.buildings.academyRight}
				<div class="action-space" style={isBescods ? boardElementStyle('acrBescods') : boardElementStyle('acr')}>
					<Building type={BuildingType.AcademyRight} raceId={race} />
				</div>
			{/if}
			{#if player.state.rightAcademyActionSpace}
				<div class="action-space" style={isBescods ? boardElementStyle('acrAsBescods') : boardElementStyle('acrAs')}>
					<ActionSpace space={player.state.rightAcademyActionSpace} />
				</div>
			{/if}
			{#each { length: 4 - player.state.buildings.tradingStations }, n (n)}
				<div class="building-wrapper" style={remainingBuildingStyle('ts', 4, n)}>
					<Building type={BuildingType.TradingStation} raceId={race} />
				</div>
			{/each}
			{#each { length: 3 - player.state.buildings.researchLabs }, n (n)}
				<div class="building-wrapper" style={remainingBuildingStyle('rl', 3, n)}>
					<Building type={BuildingType.ResearchLab} raceId={race} />
				</div>
			{/each}
			{#each { length: 8 - player.state.buildings.mines }, n (n)}
				<div class="building-wrapper" style={remainingBuildingStyle('mine', 8, n)}>
					<Building type={BuildingType.Mine} raceId={race} />
				</div>
			{/each}
			{#each player.state.availableGaiaformers.filter((gf) => gf.available || gf.spentInGaiaArea || gf.retired) as gf, index (gf.id)}
				<div
					class="building-wrapper"
					class:retired={gf.retired}
					title={gf.retired ? 'Retired on asteroids' : undefined}
					style:top={`${(gf.available || gf.retired ? buildingGeometries.gf.y : gfgaX + gfgaSpacing * (index + 1)) * 100}%`}
					style:left={`${(gf.available || gf.retired ? buildingGeometries.gf.x + (buildingGeometries.gf.spacing ?? 0) * index : gfgaX) * 100}%`}
					style:height={`${buildingGeometries.gf.h * 80}%`}
				>
					<Building type={BuildingType.Gaiaformer} raceId={race} />
				</div>
			{/each}
		</div>
	</div>
{/if}

<style>
	.token {
		position: absolute;
		top: 15%;
		width: 3%;
	}

	.action-space {
		position: absolute;
	}

	/* the Lantids' adjustment tile over their institute's ability; the unbuilt institute stands on it, drawn after */
	.lantids-institute {
		position: absolute;
		pointer-events: none;
	}

	/* A Gaiaformer used up on asteroids: dimmed and struck through */
	.building-wrapper.retired {
		opacity: 0.4;
	}

	/* the wrapper is as wide as the Gaiaformer's image, padding included, so the stroke crosses a square of the wrapper's
	   height around the piece instead: a line across the whole width would run out of its slot */
	.building-wrapper.retired::after {
		content: '';
		position: absolute;
		top: 0;
		left: 50%;
		height: 100%;
		aspect-ratio: 1;
		transform: translateX(-50%);
		background: linear-gradient(to top right, transparent calc(50% - 1.5px), #c0392b calc(50% - 1.5px), #c0392b calc(50% + 1.5px), transparent calc(50% + 1.5px));
	}

	.building-wrapper {
		position: absolute;
	}
</style>
