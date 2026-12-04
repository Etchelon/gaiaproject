<script lang="ts" module>
	import { BuildingType, Race } from '#lib/dto/enums.js';

	function getBuildingImagePrefix(type: BuildingType): string {
		switch (type) {
			default:
				throw new Error(`Building type ${type} not handled.`);
			case BuildingType.PlanetaryInstitute:
				return 'PI';
			case BuildingType.AcademyLeft:
			case BuildingType.AcademyRight:
				return 'AC';
			case BuildingType.ResearchLab:
				return 'RL';
			case BuildingType.TradingStation:
				return 'TS';
			case BuildingType.Gaiaformer:
				return 'GF';
			case BuildingType.Mine:
				return 'MI';
		}
	}

	function getBuildingScale(type: BuildingType, onMap = false): number {
		switch (type) {
			default:
				return 0;
			case BuildingType.PlanetaryInstitute:
				return onMap ? 0.9 : 1;
			case BuildingType.AcademyLeft:
			case BuildingType.AcademyRight:
				return onMap ? 0.75 : 0.9;
			case BuildingType.ResearchLab:
			case BuildingType.TradingStation:
				return onMap ? 1.15 : 1.5;
			case BuildingType.Gaiaformer:
			case BuildingType.Mine:
				return onMap ? 1.5 : 2;
		}
	}

	/** The colour of a race's pieces, as their pictures' folders and files name it */
	export function getBuildingColor(raceId: Race): string {
		switch (raceId) {
			default:
				return '';
			case Race.Terrans:
			case Race.Lantids:
				return 'blue';
			case Race.Taklons:
			case Race.Ambas:
				return 'brown';
			case Race.Gleens:
			case Race.Xenos:
				return 'yellow';
			case Race.Ivits:
			case Race.HadschHallas:
				return 'red';
			case Race.Bescods:
			case Race.Firaks:
				return 'grey';
			case Race.Geodens:
			case Race.BalTaks:
				return 'orange';
			case Race.Nevlas:
			case Race.Itars:
				return 'white';
			case Race.Darkanians:
			case Race.Tinkeroids:
				return 'pink';
			case Race.Moweyds:
			case Race.SpaceGiants:
				return 'turquoise';
		}
	}

	// the buildings on the map are the "sandwich" style, the others "vanilla"
	const getBuildingFolderSuffix = (onMap: boolean) => (onMap ? '_map' : '');
</script>

<script lang="ts">
	import { assetUrl } from '#lib/utils/miscellanea.js';

	interface Props {
		raceId: Race;
		type: BuildingType;
		onMap?: boolean;
		noAnimation?: boolean;
	}

	let { raceId, type, onMap = false, noAnimation = false }: Props = $props();

	const imgUrl = $derived(
		assetUrl(`Races/Buildings${getBuildingFolderSuffix(onMap)}/${getBuildingImagePrefix(type)}_${getBuildingColor(raceId)}.webp`)
	);
</script>

<div class="building" class:animated={!onMap && !noAnimation}>
	<img class="img" style:height={`${100 * getBuildingScale(type, onMap)}%`} src={imgUrl} alt="" />
</div>

<style>
	.building {
		display: flex;
		align-items: center;
		justify-content: center;
		height: 100%;
	}

	.img {
		object-fit: cover;
		pointer-events: none;
		max-width: none;
	}

	.building.animated:hover .img {
		transform: rotateY(90deg);
		transform-origin: left -50%;
		transition: transform 250ms;
	}
</style>
