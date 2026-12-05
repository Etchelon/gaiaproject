<script lang="ts" module>
	import { BuildingType, LantidsInstituteSide, PlanetType, Race } from '#lib/dto/enums.js';

	//#region Layouts

	interface BuildingGeometry {
		w: number;
		h: number;
		x: number;
		y: number;
		spacing?: number;
	}

	/** Where a board's printed spaces lie, in fractions of the board's width and height (the track's in % of the width) */
	interface BoardLayout {
		widthToHeightRatio: number;
		/** a token on the space qty, moved by offset to keep two tokens on one space apart, is at base + offset * multiplier % */
		resourceGeometry: Map<number, { base: number; multiplier: number }>;
		/** the height of the strip at the top of the board the tokens sit in */
		resourcesH: number;
		/** the top of a token in % of that strip */
		tokenTop: number;
		buildingGeometries: Record<string, BuildingGeometry>;
		/** the first Gaiaformer in the Gaia area is at (gfgaX, gfgaY + gfgaSpacing), the next ones gfgaSpacing lower */
		gfgaX: number;
		gfgaY: number;
		gfgaSpacing: number;
	}

	// Every faction's original board, Races/Boards_original/<Race>.webp (1132 x 717): BGA's picture of the printed board
	// (1114 x 635, at x 10, y 75) under the resource track cut from the scan of the Tinkeroids' board, with the faction's own
	// starting marks on it. The places were measured on the Tinkeroids' scan, which the pictures keep the shape of; the
	// boxes that only some factions have were measured on their own pictures (an orange action octagon's box is centred on
	// it and about 1.14 times as wide and 1.03 times as high, as piAsMoweyds is)
	const layout: BoardLayout = {
		widthToHeightRatio: 1132 / 717,
		resourceGeometry: new Map([
			[0, { base: 4.5, multiplier: 1 }],
			[1, { base: 12.8, multiplier: 0.5 }],
			[2, { base: 19, multiplier: 0.5 }],
			[3, { base: 25.3, multiplier: 0.5 }],
			[4, { base: 31.5, multiplier: 0.5 }],
			[5, { base: 37.8, multiplier: 0.5 }],
			[6, { base: 44, multiplier: 0.5 }],
			[7, { base: 50.3, multiplier: 0.5 }],
			[8, { base: 56.5, multiplier: 0.5 }],
			[9, { base: 62.8, multiplier: 0.5 }],
			[10, { base: 69, multiplier: 0.5 }],
			[11, { base: 74.7, multiplier: 0.5 }],
			[12, { base: 79.7, multiplier: 0.5 }],
			[13, { base: 84.7, multiplier: 0.5 }],
			[14, { base: 89.9, multiplier: 0.5 }],
			[15, { base: 95, multiplier: 0.5 }]
		]),
		resourcesH: 0.148,
		tokenTop: 38,
		buildingGeometries: {
			mine: { w: 0.03, h: 0.075, x: 0.1365, y: 0.865, spacing: 0.05 },
			ts: { w: 0.03, h: 0.08, x: 0.1375, y: 0.685, spacing: 0.05 },
			rl: { w: 0.055, h: 0.085, x: 0.4775, y: 0.685, spacing: 0.075 },
			// on the institute's income (4 power, 1 power token)
			pi: { w: 0.085, h: 0.11, x: 0.14, y: 0.475 },
			acl: { w: 0.07, h: 0.14, x: 0.485, y: 0.445 },
			acr: { w: 0.07, h: 0.14, x: 0.6025, y: 0.445 },
			acrAs: { w: 0.05, h: 0.09, x: 0.611, y: 0.5 },
			// the Bescods print their institute where the others print the academies, and the academies on the left
			piBescods: { w: 0.085, h: 0.11, x: 0.4516, y: 0.475 },
			aclBescods: { w: 0.07, h: 0.14, x: 0.1136, y: 0.445 },
			acrBescods: { w: 0.07, h: 0.14, x: 0.227, y: 0.445 },
			acrAsBescods: { w: 0.05, h: 0.09, x: 0.2364, y: 0.5 },
			// the Bescods' race action, the orange octagon right of their portrait (x 0.809, y 0.156, w 0.097, h 0.107)
			raceAsBescods: { w: 0.1108, h: 0.1106, x: 0.8024, y: 0.1546 },
			// the institute actions, on the orange octagon of the institute's box (x 0.230, y 0.455, w 0.128, h 0.146 on
			// the Ambas' board; the Firaks' and the Ivits' octagons lie in the same box)
			piAsAmbas: { w: 0.146, h: 0.1508, x: 0.2207, y: 0.4525 },
			piAsFiraks: { w: 0.146, h: 0.1508, x: 0.2207, y: 0.4525 },
			piAsIvits: { w: 0.146, h: 0.1508, x: 0.2207, y: 0.4525 },
			gf: { w: 0.05, h: 0.08, x: 0.781, y: 0.316, spacing: 0.0775 },
			// the Moweyds' institute action (the orange octagon with a ring): the octagon is at x 0.229, y 0.446, w 0.128,
			// h 0.163 of the board. Checked on screen in slice 7c's look (game AA): the used action's token sits inside the
			// octagon, centred on it, the orange rim showing round it, so the values stay
			piAsMoweyds: { w: 0.146, h: 0.168, x: 0.22, y: 0.444 },
			// the Tinkeroids' tinkering tile (LF p.13, "Place it on your Faction board"), over the orange octagon of their
			// institute's box, measured at x 0.2585-0.3575, y 0.4515-0.600 of the board: the tile's picture (156 x 138) has
			// its orange part at x 24-141, y 15-125, so the picture drawn with that part over the octagon lies here. Checked on
			// screen in slice 7d's look (game AD): the tile lies on the institute's orange octagon and fills its box, so the
			// values stay
			tinkeringTile: { w: 0.135, h: 0.189, x: 0.236, y: 0.422 },
			// the Tinkeroids' institute action, over the tile: centred on the octagon and sized as piAsMoweyds is to the Moweyds'
			// octagon (about 1.14 times as wide, 1.03 times as high). Checked on screen in slice 7d's look (game AD): the used
			// action's token sits inside the tile's octagon, centred on it, the orange rim showing round it, so the values stay
			piAsTinkeroids: { w: 0.113, h: 0.153, x: 0.252, y: 0.449 },
			// the three square spaces of the terraforming column, where the Moweyds and the Tinkeroids put their 3-step types
			threeStep: { w: 0.022, h: 0.035, x: 0.7458, y: 0.5705, spacing: 0.03275 },
			// the box of the planetary institute's ability on the Lantids' board (x 0.137-0.359, its frame to 0.369; y 0.446 to
			// 0.605), which their adjustment tile covers: as high as the box, as wide as the tile's picture (268 x 120) is for
			// that height
			lantidsInstitute: { w: 0.2263, h: 0.16, x: 0.136, y: 0.446 }
		},
		// the green Gaia area of the power cycle
		gfgaX: 0.08,
		gfgaY: 0.1,
		gfgaSpacing: 0.06
	};

	//#endregion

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

	const resourceX = (qty: number, offset = 0) => {
		const { base, multiplier } = layout.resourceGeometry.get(qty) ?? { base: 0, multiplier: 0 };
		return `${base + offset * multiplier}%`;
	};

	// no style for a space the layout does not have
	const boardElementStyle = (type: string, left?: number) => {
		const geometry = layout.buildingGeometries[type];
		if (!geometry) {
			return undefined;
		}
		return `
		width: ${geometry.w * 100}%;
		height: ${geometry.h * 100}%;
		top: ${geometry.y * 100}%;
		left: ${left ?? geometry.x * 100}%;
	`;
	};

	// the n-th of the buildings still on the board, counted from the right (the board fills from the left)
	const remainingBuildingStyle = (type: 'ts' | 'rl' | 'mine', max: number, n: number) =>
		boardElementStyle(
			type,
			(layout.buildingGeometries[type].x + (layout.buildingGeometries[type].spacing ?? 0) * (max - 1 - n)) * 100
		);

	// the n-th of the square spaces of the terraforming column
	const threeStepStyle = (n: number) =>
		boardElementStyle(
			'threeStep',
			(layout.buildingGeometries.threeStep.x + (layout.buildingGeometries.threeStep.spacing ?? 0) * n) * 100
		);
</script>

<script lang="ts">
	import type { PlayerInGameDto } from '#lib/dto/interfaces.js';
	import { assetUrl, withAspectRatioW } from '#lib/utils/miscellanea.js';
	import { getRaceBoard, isNewFaction, tinkeringTileFile, tinkeringTileName } from '#lib/utils/race-utils.js';
	import ActionSpace from '../ActionSpace.svelte';
	import Building from '../map/hex/Building.svelte';
	import ResourceToken from '../ResourceToken.svelte';
	import { getGamePageContext } from '../../GamePage.context.js';

	let { player }: { player: PlayerInGameDto } = $props();

	const { store } = getGamePageContext();

	const isBescods = $derived(player?.raceId === Race.Bescods);
	const race = $derived(player?.raceId ?? Race.None);
	// only the new factions' boards carry data-faction-board, which the walk checks
	const newFaction = $derived(isNewFaction(race));
	const piActionKey = $derived(
		race === Race.Ambas
			? 'piAsAmbas'
			: race === Race.Firaks
				? 'piAsFiraks'
				: race === Race.Moweyds
					? 'piAsMoweyds'
					: race === Race.Tinkeroids
						? 'piAsTinkeroids'
						: race === Race.Ivits
							? 'piAsIvits'
							: 'none'
	);
</script>

{#if player?.state}
	<div style={withAspectRatioW(layout.widthToHeightRatio)}>
		<div class="wh-full absolute top-0 left-0 flex items-center justify-center">
			<img
				class="wh-full"
				src={assetUrl(getRaceBoard(race, store.game.expansion))}
				alt=""
				data-faction-board={newFaction ? race : undefined}
			/>
			<div class="absolute top-0 left-0 w-full" style:height={`${layout.resourcesH * 100}%`}>
				<div class="token" style:top={`${layout.tokenTop}%`} style:left={resourceX(player.state.resources.ores, -1)}>
					<ResourceToken type="Ores" />
				</div>
				<div class="token" style:top={`${layout.tokenTop}%`} style:left={resourceX(player.state.resources.knowledge)}>
					<ResourceToken type="Knowledge" />
				</div>
				<div class="token" style:top={`${layout.tokenTop}%`} style:left={resourceX(Math.min(player.state.resources.credits, 15), 1)}>
					<ResourceToken type="Credits" />
				</div>
				{#if player.state.resources.credits > 15}
					<div class="token" style:top={`${layout.tokenTop}%`} style:left={resourceX(player.state.resources.credits - 15, -2)}>
						<ResourceToken type="Credits" />
					</div>
				{/if}
			</div>
			<!-- only the Bescods' race action lies on the faction board: the Gleens' and the Space Giants' are on their Exploration boards (Ships.svelte) -->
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
				<div class="action-space" style={boardElementStyle(isBescods ? 'piBescods' : 'pi')}>
					<Building type={BuildingType.PlanetaryInstitute} raceId={race} />
				</div>
			{/if}
			<!-- the Tinkeroids' tile of this round, under their institute's action; tile 0 is a tile like any other: != null -->
			{#if player.state.currentTinkeringTile != null && layout.buildingGeometries.tinkeringTile}
				<div class="tinkering-tile" style={boardElementStyle('tinkeringTile')} data-tinkering-tile={player.state.currentTinkeringTile}>
					<img
						class="wh-full"
						src={assetUrl(`Races/Tinkering/${tinkeringTileFile(player.state.currentTinkeringTile)}.webp`)}
						alt={tinkeringTileName(player.state.currentTinkeringTile)}
						title={`Tinkering tile of this round: ${tinkeringTileName(player.state.currentTinkeringTile)}`}
					/>
				</div>
			{/if}
			<!-- drawn only where the board's layout has a space for the institute action -->
			{#if player.state.planetaryInstituteActionSpace && layout.buildingGeometries[piActionKey]}
				<!-- data-institute-action for the Moweyds and the Tinkeroids only, so that the base boards' markup stays as it was -->
				<div
					class="action-space"
					style={boardElementStyle(piActionKey)}
					data-institute-action={race === Race.Moweyds || race === Race.Tinkeroids ? race : undefined}
				>
					<ActionSpace space={player.state.planetaryInstituteActionSpace} />
				</div>
			{/if}
			{#if !player.state.buildings.academyLeft}
				<div class="action-space" style={boardElementStyle(isBescods ? 'aclBescods' : 'acl')}>
					<Building type={BuildingType.AcademyLeft} raceId={race} />
				</div>
			{/if}
			{#if !player.state.buildings.academyRight}
				<div class="action-space" style={boardElementStyle(isBescods ? 'acrBescods' : 'acr')}>
					<Building type={BuildingType.AcademyRight} raceId={race} />
				</div>
			{/if}
			{#if player.state.rightAcademyActionSpace}
				<div class="action-space" style={boardElementStyle(isBescods ? 'acrAsBescods' : 'acrAs')}>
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
					style:top={`${(gf.available || gf.retired ? layout.buildingGeometries.gf.y : layout.gfgaY + layout.gfgaSpacing * (index + 1)) * 100}%`}
					style:left={`${(gf.available || gf.retired ? layout.buildingGeometries.gf.x + (layout.buildingGeometries.gf.spacing ?? 0) * index : layout.gfgaX) * 100}%`}
					style:height={`${layout.buildingGeometries.gf.h * 80}%`}
				>
					<Building type={BuildingType.Gaiaformer} raceId={race} />
				</div>
			{/each}
			<!-- the Moweyds' and the Tinkeroids' planet types that cost 3 terraforming steps, from the terraforming board -->
			{#if player.state.threeStepPlanetTypes && layout.buildingGeometries.threeStep}
				{#each player.state.threeStepPlanetTypes as type, n (n)}
					<img
						class="three-step-type"
						style={threeStepStyle(n)}
						src={assetUrl(`Markers/Planets/${PlanetType[type]}.webp`)}
						alt={PlanetType[type]}
						title="3 terraforming steps (the terraforming board, LF p.8)"
						data-three-step-type={type}
					/>
				{/each}
			{/if}
		</div>
	</div>
{/if}

<style>
	.token {
		position: absolute;
		width: 3%;
	}

	/* no pointer-events: none here, so that the title shows on hover */
	.three-step-type {
		position: absolute;
		object-fit: contain;
	}

	.action-space {
		position: absolute;
	}

	/* the tile's picture keeps its ratio inside its box; no pointer-events: none, so that the title shows on hover */
	.tinkering-tile {
		position: absolute;
	}

	.tinkering-tile > img {
		object-fit: contain;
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
