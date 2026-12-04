import {
	ActionSpaceKind,
	type AdvancedTechnologyTileType,
	type ArtifactType,
	BuildingType,
	MoveEventKind,
	type Race,
	type RoundBoosterType,
	type StandardTechnologyTileType
} from '#lib/dto/enums.js';
import type { FederationTokenType } from '#lib/dto/enums.js';
import type { GameStateDto, MoveEventDto } from '#lib/dto/interfaces.js';
import { animKey } from './anim-keys.js';

/** What a sprite draws */
export type SpriteSpec =
	| { kind: 'building'; building: BuildingType; race: Race | null }
	| { kind: 'satellite'; race: Race | null }
	| { kind: 'action-token' }
	| { kind: 'standard-tile'; tile: StandardTechnologyTileType }
	| { kind: 'advanced-tile'; tile: AdvancedTechnologyTileType }
	| { kind: 'federation-token'; token: FederationTokenType }
	| { kind: 'booster'; booster: RoundBoosterType }
	| { kind: 'artifact'; artifact: ArtifactType };

export interface EventTargets {
	/** the keys of what the event changed: they glow */
	changed: string[];
	/** the pieces that fly, in the order they play (an upgrade gives two) */
	flights: { sprite: SpriteSpec; from: string; to: string }[];
	/** the pieces that appear in place */
	drops: { sprite: SpriteSpec; at: string }[];
}

/** Where an action space used by the player is drawn */
function spaceKey(event: MoveEventDto, playerId: string): string | null {
	const id = event.spaceId;
	if (event.space === undefined || id === undefined) return null;

	switch (event.space) {
		case ActionSpaceKind.Power:
		case ActionSpaceKind.Qic:
		// a ship's space: ship * 10 + space, drawn on the Ships view (found only while that view is shown)
		case ActionSpaceKind.Ship:
			return animKey.space(event.space, id);
		case ActionSpaceKind.StandardTile:
			return animKey.ownedStandard(playerId, id as StandardTechnologyTileType);
		case ActionSpaceKind.AdvancedTile:
			return animKey.ownedAdvanced(playerId, id as AdvancedTechnologyTileType);
		case ActionSpaceKind.RoundBooster:
			return animKey.playerBooster(playerId, id as RoundBoosterType);
		default:
			return animKey.space(event.space, playerId);
	}
}

/** The board elements an event touches: what glows, what flies from where to where, what appears in place */
export function targetsOf(event: MoveEventDto, game: GameStateDto): EventTargets {
	const targets: EventTargets = { changed: [], flights: [], drops: [] };
	const playerId = event.playerId ?? '';
	const player = game.players.find((p) => p.id === playerId);
	const race = player?.raceId ?? null;
	const box = playerId ? animKey.box(playerId) : null;
	const changed = (...keys: (string | null)[]) => targets.changed.push(...keys.filter((key) => key !== null));
	const fly = (sprite: SpriteSpec, from: string | null, to: string | null) => {
		if (from !== null && to !== null) targets.flights.push({ sprite, from, to });
	};
	const hex = event.hexId !== undefined ? animKey.hex(event.hexId) : null;
	const building = (type: BuildingType): SpriteSpec => ({ kind: 'building', building: type, race });

	switch (event.kind) {
		case MoveEventKind.BuildingPlaced:
			fly(building(event.building ?? BuildingType.Mine), box, hex);
			changed(hex, box);
			break;
		case MoveEventKind.BuildingUpgraded:
			if (event.fromBuilding !== undefined) fly(building(event.fromBuilding), hex, box);
			fly(building(event.building ?? BuildingType.Mine), box, hex);
			changed(hex, box);
			break;
		case MoveEventKind.GaiaformerPlaced:
			fly(building(BuildingType.Gaiaformer), box, hex);
			changed(hex, box);
			break;
		case MoveEventKind.LostPlanetPlaced:
			fly(building(BuildingType.LostPlanet), box, hex);
			changed(hex, box);
			break;
		case MoveEventKind.SpaceStationPlaced:
			fly(building(BuildingType.IvitsSpaceStation), box, hex);
			changed(hex, box);
			break;
		case MoveEventKind.BuildingsSwapped:
			changed(hex, event.otherHexId !== undefined ? animKey.hex(event.otherHexId) : null, box);
			break;
		case MoveEventKind.PlanetTurnedGaia:
			changed(hex);
			break;
		case MoveEventKind.FederationFormed:
		case MoveEventKind.FederationExpanded: {
			const satellites = (event.satelliteHexIds ?? []).map(animKey.hex);
			for (const at of satellites) targets.drops.push({ sprite: { kind: 'satellite', race }, at });
			changed(...(event.hexIds ?? []).map(animKey.hex), ...satellites, box);
			break;
		}
		case MoveEventKind.FederationTokenTaken:
			// the terraformation track's token is taken from the track
			if (event.token !== undefined) {
				const from = event.track !== undefined ? animKey.track(event.track) : animKey.fedstack(event.token);
				fly({ kind: 'federation-token', token: event.token }, from, box);
			}
			changed(box);
			break;
		case MoveEventKind.ResearchStep:
			if (event.track !== undefined) changed(race !== null ? animKey.research(event.track, race) : null, animKey.track(event.track));
			changed(box);
			break;
		case MoveEventKind.TechnologyTileTaken:
			if (event.tile !== undefined) {
				if (event.advanced) {
					const tile = event.tile as AdvancedTechnologyTileType;
					fly({ kind: 'advanced-tile', tile }, animKey.advancedStack(tile), box);
					changed(playerId ? animKey.ownedAdvanced(playerId, tile) : null);
				} else {
					const tile = event.tile as StandardTechnologyTileType;
					fly({ kind: 'standard-tile', tile }, animKey.standardStack(tile), box);
					changed(playerId ? animKey.ownedStandard(playerId, tile) : null);
				}
			}
			changed(box);
			break;
		case MoveEventKind.LostPlanetTaken:
			changed(event.track !== undefined ? animKey.track(event.track) : null, box);
			break;
		case MoveEventKind.ActionSpaceUsed: {
			const space = spaceKey(event, playerId);
			if (space !== null) targets.drops.push({ sprite: { kind: 'action-token' }, at: space });
			changed(space, box);
			break;
		}
		case MoveEventKind.RoundBoosterReturned:
			if (event.booster !== undefined) {
				const row = animKey.booster(event.booster);
				fly({ kind: 'booster', booster: event.booster }, box, row);
				changed(row);
			}
			break;
		case MoveEventKind.RoundBoosterTaken:
			if (event.booster !== undefined) {
				fly({ kind: 'booster', booster: event.booster }, animKey.booster(event.booster), box);
				changed(playerId ? animKey.playerBooster(playerId, event.booster) : null);
			}
			changed(box);
			break;
		case MoveEventKind.ArtifactTaken:
			// from the Twilight, drawn on the Ships view (found only while that view is shown)
			if (event.artifact !== undefined) fly({ kind: 'artifact', artifact: event.artifact }, animKey.artifact(event.artifact), box);
			changed(box);
			break;
		case MoveEventKind.ActionSpacesReset:
		case MoveEventKind.SectorsAdjusted:
			break;
		default:
			// resources, power, the brainstone, the counts, a pass, a race chosen: the player's box
			changed(box);
	}
	return targets;
}
