// Proof that the website places a space sector's hexes where it placed them before the map was drawn from the
// coordinates: the old placing (by the hex's index, copied from Hex.svelte before the change) against the new one
// (by the hex's row and column inside its tile), for the 19 hexes of a sector at three widths.
// Exit 0 and "hex-position-proof: 57 positions equal" when every position matches; exit 1 otherwise.
import { readFileSync } from "node:fs";
import { dirname, resolve } from "node:path";
import { fileURLToPath } from "node:url";

const ROOT = resolve(dirname(fileURLToPath(import.meta.url)), "..");
const MAP_DATA = "Backend/Libraries/Engine/Logic/Board/Map/MapData.json";
const WIDTHS = [40, 57.3, 100];
const TOLERANCE = 0.001;

// shape-utils.ts
const hexHeight = (width) => width * Math.cos(Math.PI / 6);
const hexSide = (width) => width * Math.sin(Math.PI / 6);
const tileWidth = (width) => 3 * width + 2 * hexSide(width);
const tileHeight = (width, height) => 5 * (height ?? hexHeight(width));

//#region The old placing, Hex.svelte before the change
const getRowAndColumn = (index) => {
	const normalizedTo5 = (index - 3) % 5;
	const row =
		3 <= index && index <= 15
			? 2 + (normalizedTo5 / 2 <= 1 ? 0 : 1) + 2 * Math.trunc((index - 3) / 5)
			: index === 0
				? 0
				: index === 18
					? 8
					: index === 1 || index === 2
						? 1
						: index === 16 || index === 17
							? 7
							: 0;
	const column =
		3 <= index && index <= 15
			? normalizedTo5 < 3
				? 2 * (normalizedTo5 % 3)
				: 3 - 2 * (normalizedTo5 % 2)
			: index === 0 || index === 18
				? 2
				: index === 1 || index === 16
					? 1
					: index === 2 || index === 17
						? 3
						: 0;
	return { row, column };
};

const getX = (index, width, side) => {
	const { row, column } = getRowAndColumn(index);
	return row % 2 === 0 ? (column / 2) * (width + side) : (width + side) / 2 + ((column - 1) / 2) * (side + width);
};

const getY = (index, height) => (height / 2) * getRowAndColumn(index).row;
//#endregion

//#region The new placing, from the coordinates
const hexLeft = (columnInTile, width) => (columnInTile * (width + hexSide(width))) / 2;
const hexTop = (rowInTile, height) => (rowInTile * height) / 2;
const tileBoxWidth = (columns, width) => ((Math.max(...columns) - Math.min(...columns)) * (width + hexSide(width))) / 2 + width;
const tileBoxHeight = (rows, height) => ((Math.max(...rows) - Math.min(...rows)) * height) / 2 + height;
//#endregion

const { hexPositions } = JSON.parse(readFileSync(resolve(ROOT, MAP_DATA), "utf8"));
if (hexPositions.length !== 19) {
	console.error(`hex-position-proof: ${MAP_DATA} holds ${hexPositions.length} hex positions, not 19`);
	process.exit(1);
}

const differences = [];
const check = (what, before, after) => {
	if (Math.abs(before - after) > TOLERANCE) differences.push(`${what}: before ${before}, after ${after}`);
};

let positions = 0;
for (const width of WIDTHS) {
	const height = hexHeight(width);
	hexPositions.forEach(({ row, column }, index) => {
		check(`width ${width}, hex ${index}, left`, getX(index, width, hexSide(width)), hexLeft(column, width));
		check(`width ${width}, hex ${index}, top`, getY(index, height), hexTop(row, height));
		positions++;
	});
	check(`width ${width}, tile width`, tileWidth(width), tileBoxWidth(hexPositions.map((p) => p.column), width));
	check(`width ${width}, tile height`, tileHeight(width, height), tileBoxHeight(hexPositions.map((p) => p.row), height));
}

if (differences.length) {
	console.error(`hex-position-proof: ${differences.length} differences\n${differences.join("\n")}`);
	process.exit(1);
}
console.log(`hex-position-proof: ${positions} positions equal`);
