import { Expansion, Race, TinkeringTileType } from "../dto/enums";
import { getContrastColor } from "./colors";
import type { Nullable } from "./miscellanea";

const raceNames = new Map<Race, string>([
	[1, "Terrans"],
	[2, "Lantids"],
	[3, "Taklons"],
	[4, "Ambas"],
	[5, "Gleens"],
	[6, "Xenos"],
	[7, "Ivits"],
	[8, "HadschHallas"],
	[9, "Bescods"],
	[10, "Firaks"],
	[11, "Geodens"],
	[12, "BalTaks"],
	[13, "Nevlas"],
	[14, "Itars"],
	[15, "Darkanians"],
	[16, "Tinkeroids"],
	[17, "Moweyds"],
	[18, "SpaceGiants"],
]);

// The Tinkeroids' tinkering tiles (LF p.2): their pictures under Races/Tinkering, and their names as the server gives them
const tinkeringTiles = new Map<TinkeringTileType, { file: string; name: string }>([
	[TinkeringTileType.MineWithOneFreeStep, { file: "1terra", name: "Mine with 1 free step" }],
	[TinkeringTileType.ChargeFourPower, { file: "4pw", name: "Charge 4 power" }],
	[TinkeringTileType.OneQic, { file: "q", name: "1 Q.I.C." }],
	[TinkeringTileType.MineWithThreeFreeSteps, { file: "3terra", name: "Mine with 3 free steps" }],
	[TinkeringTileType.ThreeKnowledge, { file: "3k", name: "3 knowledge" }],
	[TinkeringTileType.TwoQic, { file: "2q", name: "2 Q.I.C." }],
]);

/** The picture of a tinkering tile, under Races/Tinkering. */
export function tinkeringTileFile(type: TinkeringTileType): string {
	return tinkeringTiles.get(type)!.file;
}

export function tinkeringTileName(type: TinkeringTileType): string {
	return tinkeringTiles.get(type)!.name;
}

const raceColors = new Map<Race, string>([
	[1, "#02509E"],
	[2, "#02509E"],
	[3, "#7E532E"],
	[4, "#7E532E"],
	[5, "#FFCC00"],
	[6, "#FFCC00"],
	[7, "#D21318"],
	[8, "#D21318"],
	[9, "#909399"],
	[10, "#909399"],
	[11, "#EC6706"],
	[12, "#EC6706"],
	[13, "#FFFFFF"],
	[14, "#FFFFFF"],
	[15, "#C8478F"],
	[16, "#C8478F"],
	[17, "#1FA3A8"],
	[18, "#1FA3A8"],
]);

export function getRaceName(raceId: Race | null): string {
	return raceId === null ? "" : raceNames.get(raceId)!;
}

export function getRaceColor(raceId: Nullable<Race>): string {
	return raceId === null ? "#000" : raceColors.get(raceId)!;
}

export function getRaceColors(raceId: Nullable<Race>): [string, string] {
	const color = raceId === null ? "#000" : raceColors.get(raceId)!;
	const contrast = getContrastColor(color);
	return [color, contrast];
}

export function getRaceImage(raceId: Nullable<Race>): string {
	return raceId === null ? "" : getRaceName(raceId) + ".webp";
}

/**
 * The picture of a faction's board, under Resources/. Two factions start otherwise in a Lost Fleet game (LF p.8, as
 * BaseFactionChanges.AtStart says on the server), so their board marks it there: the Bescods with 3 knowledge
 * (BescodsLF.webp), the Ivits with 2 power tokens in area I and 2 in area II (IvitsLF.webp)
 */
export function getRaceBoard(raceId: Race, expansion: Expansion | undefined): string {
	const revised = expansion === Expansion.LostFleet && (raceId === Race.Bescods || raceId === Race.Ivits);
	return `Races/Boards_original/${getRaceName(raceId)}${revised ? "LF" : ""}.webp`;
}

// The four factions of The Lost Fleet (LF p.13), as NewFactions.IsNew says on the server
export function isNewFaction(raceId: Nullable<Race>): boolean {
	return raceId === Race.Darkanians || raceId === Race.Tinkeroids || raceId === Race.Moweyds || raceId === Race.SpaceGiants;
}
