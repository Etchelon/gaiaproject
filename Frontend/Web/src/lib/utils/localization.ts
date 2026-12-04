import {
	AdvancedTechnologyTileType,
	ArtifactType,
	BuildingType,
	FederationTokenType,
	PowerActionType,
	QicActionType,
	Race,
	ResearchTrackType,
	RoundBoosterType,
	Spaceship,
	StandardTechnologyTileType
} from '#lib/dto/enums.js';
import { shipActionId } from './miscellanea.js';
import { ActiveView } from './types.js';

type LocalizableEnum =
	| 'AdvancedTechnologyTileType'
	| 'BuildingType'
	| 'FederationTokenType'
	| 'StandardTechnologyTileType'
	| 'Race'
	| 'ResearchTrackType'
	| 'PowerActionType'
	| 'QicActionType'
	| 'RoundBoosterType'
	| 'Spaceship'
	| 'ArtifactType'
	| 'ActiveView';

const advancedTiles = new Map<AdvancedTechnologyTileType, string>([
	[AdvancedTechnologyTileType.ActionGain1Qic5Credits, 'ACT: 1 Qic 5 Credits'],
	[AdvancedTechnologyTileType.ActionGain3Ores, 'ACT: 3 Ores'],
	[AdvancedTechnologyTileType.ActionGain3Knowledge, 'ACT: 3 Knw'],
	[AdvancedTechnologyTileType.Immediate2PointsPerMine, '2VP x mine'],
	[AdvancedTechnologyTileType.Immediate4PointsPerTradingStation, '4VP x Trading station'],
	[AdvancedTechnologyTileType.Immediate5PointsPerFederation, '5VP x Federation'],
	[AdvancedTechnologyTileType.Immediate2PointsPerSector, '2VP x Sector'],
	[AdvancedTechnologyTileType.Immediate2PointsPerGaiaPlanet, '2VP x Gaia'],
	[AdvancedTechnologyTileType.Immediate1OrePerSector, '1 Ore x Sector'],
	[AdvancedTechnologyTileType.Pass3PointsPerFederation, 'Pass: 3VP x Federation'],
	[AdvancedTechnologyTileType.Pass3PointsPerResearchLab, 'Pass: 3VP x Research Lab'],
	[AdvancedTechnologyTileType.Pass1PointsPerPlanetType, 'Pass: 1VP x Planet type'],
	[AdvancedTechnologyTileType.Passive2PointsPerResearchStep, 'Research -> 2VP'],
	[AdvancedTechnologyTileType.Passive3PointsPerMine, 'Mine -> 3VP'],
	[AdvancedTechnologyTileType.Passive3PointsPerTradingStation, 'Trading Station -> 3VP'],
	[AdvancedTechnologyTileType.Pass2PointsPerAsteroid, 'Pass: 2VP x Asteroids'],
	[AdvancedTechnologyTileType.Immediate6PointsPerBigBuilding, '6VP x PI-AC'],
	[AdvancedTechnologyTileType.Immediate4PointsPerDeepSpaceSector, '4VP x Deep space sector'],
	[AdvancedTechnologyTileType.Pass2PointsPerDeepSpaceSector, 'Pass: 2VP x Deep space sector'],
	[AdvancedTechnologyTileType.Passive4PointsPerQicAction, 'Q.I.C. action -> 4VP'],
	[AdvancedTechnologyTileType.Passive2PointsPerTerraformingStep, 'Terraforming step -> 2VP']
]);

const buildings = new Map<BuildingType, string>([
	[BuildingType.Mine, 'Mine'],
	[BuildingType.TradingStation, 'Trading Station'],
	[BuildingType.PlanetaryInstitute, 'Planetary Institute'],
	[BuildingType.ResearchLab, 'Research Lab'],
	[BuildingType.AcademyLeft, 'Academy (Knw)'],
	[BuildingType.AcademyRight, 'Academy (Qic)'],
	[BuildingType.Gaiaformer, 'Gaiaformer'],
	[BuildingType.Satellite, 'Satellite'],
	[BuildingType.LostPlanet, 'Lost Planet'],
	[BuildingType.IvitsSpaceStation, 'Ivits Station']
]);

const federationTokens = new Map<FederationTokenType, string>([
	[FederationTokenType.Knowledge, '6VP, 2 Knowledge'],
	[FederationTokenType.Credits, '7VP, 6 Credits'],
	[FederationTokenType.Ores, '7VP, 2 Ores'],
	[FederationTokenType.PowerTokens, '8VP, 2 Power Tokens'],
	[FederationTokenType.Qic, '8VP, 1 QIC'],
	[FederationTokenType.Points, '12VP'],
	[FederationTokenType.Gleens, '1 Ore, 1 Knowledge, 2 Credits'],
	[FederationTokenType.ShipCredits, '8VP, 8 Credits'],
	[FederationTokenType.ShipKnowledge, '4VP, 4 Knowledge'],
	[FederationTokenType.ShipOresQic, '4VP, 2 Ores, 1 QIC'],
	[FederationTokenType.ShipPowerTokens, '7VP, 2 Power Tokens in area III'],
	[FederationTokenType.ShipPoints, '12VP'],
	[FederationTokenType.ShipTechnologyTile, '1 Tech tile'],
	[FederationTokenType.ShipMineAnyRange, 'Mine at any range'],
	[FederationTokenType.ShipMineWith3Steps, 'Mine, 3 free steps']
]);

const standardTiles = new Map<StandardTechnologyTileType, string>([
	[StandardTechnologyTileType.ActionGain4Power, 'ACT: +4 Power'],
	[StandardTechnologyTileType.Immediate1KnowledgePerPlanetType, '1 Knw x planet type'],
	[StandardTechnologyTileType.Immediate1Ore1Qic, '1 Ore 1 Qic'],
	[StandardTechnologyTileType.Immediate7Points, '7VP'],
	[StandardTechnologyTileType.Income1Knowledge1Coin, '+1 Credit +1 Knw'],
	[StandardTechnologyTileType.Income1Ore1Power, '+1 Ore +1 Power'],
	[StandardTechnologyTileType.Income4Coins, '+4 Credits'],
	[StandardTechnologyTileType.PassiveBigBuildingsWorth4Power, 'PI-AC: 4 Power'],
	[StandardTechnologyTileType.Passive3PointsPerGaiaPlanet, 'Gaia -> 3VP'],
	[StandardTechnologyTileType.Immediate1Ore3Knowledge, '1 Ore 3 Knw'],
	[StandardTechnologyTileType.ImmediateMineWith2Steps, 'Mine, 2 free steps'],
	[StandardTechnologyTileType.PassiveRange1, '+1 Range']
]);

const races = new Map<Race, string>([
	[Race.None, 'none'],
	[Race.Ambas, 'Ambas'],
	[Race.BalTaks, 'BalTaks'],
	[Race.Bescods, 'Bescods'],
	[Race.Darkanians, 'Darkanians'],
	[Race.Firaks, 'Firaks'],
	[Race.Geodens, 'Geodens'],
	[Race.Gleens, 'Gleens'],
	[Race.HadschHallas, 'HadschHallas'],
	[Race.Itars, 'Itars'],
	[Race.Ivits, 'Ivits'],
	[Race.Lantids, 'Lantids'],
	[Race.Moweyds, 'Moweyds'],
	[Race.Nevlas, 'Nevlas'],
	[Race.SpaceGiants, 'Space Giants'],
	[Race.Taklons, 'Taklons'],
	[Race.Terrans, 'Terrans'],
	[Race.Tinkeroids, 'Tinkeroids'],
	[Race.Xenos, 'Xenos']
]);

const researchTracks = new Map<ResearchTrackType, string>([
	[ResearchTrackType.Terraformation, 'Terraformation'],
	[ResearchTrackType.Navigation, 'Navigation'],
	[ResearchTrackType.ArtificialIntelligence, 'Artificial Intelligence'],
	[ResearchTrackType.Gaiaformation, 'Gaiaformation'],
	[ResearchTrackType.Economy, 'Economy'],
	[ResearchTrackType.Science, 'Science']
]);

const powerActions = new Map<PowerActionType, string>([
	[PowerActionType.Gain3Knowledge, '3 Knowledge'],
	[PowerActionType.Gain2TerraformingSteps, 'ACT: terraform (+2 steps)'],
	[PowerActionType.Gain2Ores, '2 Ores'],
	[PowerActionType.Gain7Credits, '7 Credits'],
	[PowerActionType.Gain2Knowledge, '2 Knowledge'],
	[PowerActionType.Gain1TerraformingStep, 'ACT: terraform (+1 step)'],
	[PowerActionType.Gain2PowerTokens, '2 Tokens']
]);

const qicActions = new Map<QicActionType, string>([
	[QicActionType.GainTechnologyTile, '4 QIC -> +1 Technology Tile'],
	[QicActionType.RescoreFederationBonus, '3 QIC -> Rescore Federation Token'],
	[QicActionType.GainPointsPerPlanetTypes, '2 QIC -> Points per Planet Types']
]);

const roundBoosters = new Map<RoundBoosterType, string>([
	[RoundBoosterType.GainOreGainKnowledge, '+1 Ore +1 Knw'],
	[RoundBoosterType.GainPowerTokensGainOre, '+2 Tokens +1 Ore'],
	[RoundBoosterType.GainCreditsGainQic, '+2 Credits +1 Qic'],
	[RoundBoosterType.TerraformActionGainCredits, 'ACT: terraform; +2 Credits'],
	[RoundBoosterType.BoostRangeGainPower, 'ACT: +3 Nav; +2 Power'],
	[RoundBoosterType.PassPointsPerMineGainOre, 'Pass: 1VP x M; +1 Ore'],
	[RoundBoosterType.PassPointsPerTradingStationsGainOre, 'Pass: 2VP x TS; +1 Ore'],
	[RoundBoosterType.PassPointsPerResearchLabsGainKnowledge, 'Pass: 3VP x RL; +1 Knw'],
	[RoundBoosterType.PassPointsPerBigBuildingsGainPower, 'Pass: 4VP x PI-AC; +4 Power'],
	[RoundBoosterType.PassPointsPerGaiaPlanetsGainCredits, 'Pass: 1VP x Gaia; +4 Credits'],
	[RoundBoosterType.PassPointsPerGaiaformerGainOre, 'Pass: 3VP x Gaiaformer; +1 Ore'],
	[RoundBoosterType.PassPointsPerPlanetTypeGainOre, 'Pass: 1VP x Planet type; +1 Ore'],
	[RoundBoosterType.PassPointsPerDeepSpaceSectorGainCredits, 'Pass: 2VP x Deep space sector; +3 Credits'],
	[RoundBoosterType.GaiaProjectActionGainPower, 'ACT: Gaia project at once; +2 Power']
]);

const spaceships = new Map<Spaceship, string>([
	[Spaceship.Twilight, 'Twilight'],
	[Spaceship.Rebellion, 'Rebellion'],
	[Spaceship.TFMars, 'T F Mars'],
	[Spaceship.Eclipse, 'Eclipse']
]);

/** What each spaceship's action space does (LF p.13, p.14), keyed by ship and space as shipActionId */
const shipActions = new Map<number, string>([
	[shipActionId(Spaceship.Twilight, 1), 'score a federation token again'],
	[shipActionId(Spaceship.Twilight, 2), 'upgrade a trading station to a research lab for free'],
	[shipActionId(Spaceship.Twilight, 3), '+3 range'],
	[shipActionId(Spaceship.Rebellion, 1), 'gain a tech tile'],
	[shipActionId(Spaceship.Rebellion, 2), 'upgrade a mine to a trading station for free'],
	[shipActionId(Spaceship.Rebellion, 3), 'gain 2 credits and 1 Q.I.C.'],
	[shipActionId(Spaceship.TFMars, 1), '2 VP and 1 VP per standard tech tile'],
	[shipActionId(Spaceship.TFMars, 2), 'a Gaia project that turns the planet at once'],
	[shipActionId(Spaceship.TFMars, 3), '1 free terraforming step'],
	[shipActionId(Spaceship.Eclipse, 1), '2 VP and 1 VP per planet type'],
	[shipActionId(Spaceship.Eclipse, 2), 'advance 1 research level'],
	[shipActionId(Spaceship.Eclipse, 3), 'a free mine on asteroids']
]);

// The engine's [Description] of each artifact (LF p.15; LF art Boards/Artifacts)
const artifacts = new Map<ArtifactType, string>([
	[ArtifactType.Income1Knowledge1Ore, '+1 Knw +1 Ore'],
	[ArtifactType.Immediate3Credits3Ores, '3 Credits 3 Ores'],
	[ArtifactType.Immediate3Knowledge1Qic, '3 Knw 1 Qic'],
	[ArtifactType.Immediate5Credits2Ores, '5 Credits 2 Ores'],
	[ArtifactType.AsteroidMine, '7VP, a mine on asteroids'],
	[ArtifactType.Immediate3PointsPerDeepSpaceSector, '3VP x Deep space sector'],
	[ArtifactType.RescoreFederationToken, 'Rescore Federation Token'],
	[ArtifactType.Immediate3PointsPerGaiaformationLevel, '3VP x Gaiaformation level'],
	[ArtifactType.Immediate3PointsPlus1PerPlanetType, '3VP + 1VP x Planet type'],
	[ArtifactType.ProtoplanetMine, '7VP, a mine on a protoplanet'],
	[ArtifactType.IncomePowerTokensInAreaThree, '+2 Tokens in area III'],
	[ArtifactType.Immediate3PointsPerScienceLevel, '3VP x Science level'],
	[ArtifactType.Immediate3PointsPerAreaAtLevel3, '3VP x Area at level 3+']
]);

const activeViews = new Map<ActiveView, string>([
	[ActiveView.ConversionDialog, 'Conversions'],
	[ActiveView.SortIncomesDialog, 'Sort Power Incomes'],
	[ActiveView.RaceSelectionDialog, ''],
	[ActiveView.AuctionDialog, ''],
	[ActiveView.TerransConversionsDialog, 'Convert power to resources'],
	[ActiveView.TinkeringTileDialog, 'Tinkering tile'],
	[ActiveView.Map, 'Map'],
	[ActiveView.ResearchBoard, 'Research'],
	[ActiveView.ScoringBoard, 'Scoring']
]);

const dictionaries = new Map<LocalizableEnum, Map<number, string>>([
	['AdvancedTechnologyTileType', advancedTiles],
	['BuildingType', buildings],
	['FederationTokenType', federationTokens],
	['StandardTechnologyTileType', standardTiles],
	['Race', races],
	['ResearchTrackType', researchTracks],
	['PowerActionType', powerActions],
	['QicActionType', qicActions],
	['RoundBoosterType', roundBoosters],
	['Spaceship', spaceships],
	['ArtifactType', artifacts],
	['ActiveView', activeViews]
]);

export function localizeEnum(value: number, enumName: LocalizableEnum): string {
	const dictionary = dictionaries.get(enumName);
	return dictionary?.get(value) ?? 'NOT LOCALIZED';
}

export const localizeRoundBooster = (value: number) => localizeEnum(value, 'RoundBoosterType');

export const localizeShipAction = (ship: Spaceship, space: number) => shipActions.get(shipActionId(ship, space)) ?? 'NOT LOCALIZED';
