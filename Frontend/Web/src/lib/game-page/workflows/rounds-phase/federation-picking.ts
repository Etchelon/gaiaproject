import type { FederationGroupDto, FederationSuggestionDto, HexDto } from '#lib/dto/interfaces.js';
import { InteractiveElementState, InteractiveElementType } from '#lib/utils/types.js';
import type { InteractiveElement } from '../types.js';

/** The colours of the suggested federations: suggestion N has colour N (the CSS variables of layout.css). */
export const FEDERATION_COLORS: string[] = [1, 2, 3, 4, 5, 6].map((n) => `var(--federation-color-${n})`);

/** every hex of suggestion i (its Buildings and Satellites) */
export function suggestionHexes(s: FederationSuggestionDto): string[] {
	return [...s.Buildings, ...s.Satellites];
}

/** indexes of the suggestions that contain the hex, ascending */
export function suggestionsAt(suggestions: FederationSuggestionDto[], hexId: string): number[] {
	return suggestions.flatMap((s, i) => (suggestionHexes(s).includes(hexId) ? [i] : []));
}

/**
 * the suggestion a click on the hex picks: the only one; or, when several contain it, the next one after the picked one
 * going round, or the first when the picked one does not contain the hex. Null when none contains it
 */
export function pickAt(suggestions: FederationSuggestionDto[], picked: number | null, hexId: string): number | null {
	const at = suggestionsAt(suggestions, hexId);
	if (at.length === 0) return null;

	const position = picked === null ? -1 : at.indexOf(picked);
	return position === -1 ? at[0] : at[(position + 1) % at.length];
}

/**
 * the rings while picking: one element per hex of any suggestion, Enabled. A hex of the hovered suggestion shows that
 * colour alone, not dimmed; else a hex of the picked one shows that colour alone, not dimmed; else all the colours of
 * the suggestions that contain it, dimmed
 */
export function pickingRings(suggestions: FederationSuggestionDto[], picked: number | null, hovered: number | null): InteractiveElement[] {
	const hexIds = [...new Set(suggestions.flatMap(suggestionHexes))];
	return hexIds.map((id) => {
		const at = suggestionsAt(suggestions, id);
		const highlighted = hovered !== null && at.includes(hovered) ? hovered : picked !== null && at.includes(picked) ? picked : null;
		return {
			id,
			type: InteractiveElementType.Hex,
			state: InteractiveElementState.Enabled,
			colors: highlighted !== null ? [FEDERATION_COLORS[highlighted]] : at.map((i) => FEDERATION_COLORS[i]),
			dimmed: highlighted === null
		};
	});
}

/** adjacency of two hexes, as MapService.FindHexesWithinDistance: |dc| <= 1 and |dr| + |dc| <= 2, not the same hex */
export function areAdjacent(a: HexDto, b: HexDto): boolean {
	const dc = Math.abs(a.column - b.column);
	const dr = Math.abs(a.row - b.row);
	return a.id !== b.id && dc <= 1 && dr + dc <= 2;
}

/**
 * the groups in the manual selection: those the player selected plus, repeatedly, every group next to a selected
 * satellite or to a hex of a group already in; forced: the ones that are in only because of that
 */
export function closeManualSelection(
	groups: FederationGroupDto[],
	hexes: Map<string, HexDto>,
	selectedGroups: Set<number>,
	satellites: Set<string>
): { groups: Set<number>; forced: Set<number> } {
	const inSelection = new Set(selectedGroups);
	const isNextTo = (group: FederationGroupDto, hexIds: Iterable<string>) => {
		const others = [...hexIds].map((id) => hexes.get(id)).filter((h) => h !== undefined);
		return group.HexIds.some((id) => {
			const hex = hexes.get(id);
			return hex !== undefined && others.some((other) => areAdjacent(hex, other));
		});
	};

	let added = true;
	while (added) {
		added = false;
		const reached = [...satellites, ...[...inSelection].flatMap((i) => groups[i].HexIds)];
		groups.forEach((group, i) => {
			if (inSelection.has(i) || !isNextTo(group, reached)) return;

			inSelection.add(i);
			added = true;
		});
	}

	const forced = new Set([...inSelection].filter((i) => !selectedGroups.has(i)));
	return { groups: inSelection, forced };
}
