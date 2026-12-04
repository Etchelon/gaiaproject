import { ActionSpaceKind, BrainstoneLocation, BuildingType, MoveEventKind, MoveResource, type Race, Spaceship } from '#lib/dto/enums.js';
import type {
	AdvancedTechnologyTileType,
	ArtifactType,
	FederationTokenType,
	RoundBoosterType,
	StandardTechnologyTileType
} from '#lib/dto/enums.js';
import { AUTOMA_PLAYER_ID, type MapDto, type MoveEventDto, type PlayerInGameDto } from '#lib/dto/interfaces.js';
import { localizeEnum, localizeShipAction } from '#lib/utils/localization.js';

export type EntryIcon =
	| 'credits'
	| 'ores'
	| 'knowledge'
	| 'qic'
	| 'power'
	| 'vp'
	| 'brainstone'
	| 'navigation'
	| 'terraforming'
	| 'gaiaformer'
	| 'action'
	| 'lost-planet'
	| 'space-station'
	| 'gaia';

/**
 * One piece of a log line: plain text, an icon (with the amount before it), a piece or tile at text height, or a player's
 * name in their race colour (the one part the brief's list lacks: another player's gains need a name to hang on).
 */
export type EntryPart =
	| { text: string }
	| { icon: EntryIcon; amount?: number }
	| { building: BuildingType; race: Race | null }
	| { standardTile: StandardTechnologyTileType }
	| { advancedTile: AdvancedTechnologyTileType }
	| { token: FederationTokenType }
	| { booster: RoundBoosterType }
	| { artifact: ArtifactType }
	| { player: string; race: Race | null };

export type PlayerLookup = Map<string, { username: string; race: Race | null }>;

export const playerLookup = (players: PlayerInGameDto[]): PlayerLookup =>
	new Map(players.map((p) => [p.id, { username: p.username, race: p.raceId }]));

/** The ship on each hex that has one (a Lost Fleet game's): an exploration's event names the hex, the log names the ship */
export type ShipLookup = Map<string, Spaceship>;

export const shipLookup = (map: MapDto): ShipLookup =>
	new Map(map.sectors.flatMap((s) => s.hexes).flatMap((h) => (h.spaceship === undefined ? [] : [[h.id, h.spaceship] as const])));

/** The id of the player a log entry is about, found by name ('' when there is none) */
export const moverIdOf = (username: string, players: PlayerLookup): string => [...players].find(([, p]) => p.username === username)?.[0] ?? '';

const RESOURCE_ICONS = new Map<MoveResource, EntryIcon>([
	[MoveResource.Credits, 'credits'],
	[MoveResource.Ores, 'ores'],
	[MoveResource.Knowledge, 'knowledge'],
	[MoveResource.Qic, 'qic']
]);

const text = (value: string): EntryPart => ({ text: value });
export const sign = (amount: number) => (amount < 0 ? '−' : '+') + Math.abs(amount);

/**
 * What a ship's action space is paid with, as the rulebook names the action (ShipActions.Kind on the server): space 1 costs
 * Q.I.C., space 2 power, space 3 knowledge on the Twilight and the Rebellion and credits on the T F Mars and the Eclipse
 */
function shipActionKind(ship: Spaceship, space: number): string {
	if (space === 1) return 'Q.I.C.';
	if (space === 2) return 'power';
	return ship === Spaceship.Twilight || ship === Spaceship.Rebellion ? 'knowledge' : 'credit';
}

function spaceName(event: MoveEventDto, playerId: string): string {
	const id = event.spaceId ?? -1;
	switch (event.space) {
		case ActionSpaceKind.Power:
			return localizeEnum(id, 'PowerActionType');
		case ActionSpaceKind.Qic:
			return localizeEnum(id, 'QicActionType');
		case ActionSpaceKind.RoundBooster:
			return localizeEnum(id, 'RoundBoosterType');
		case ActionSpaceKind.StandardTile:
			return localizeEnum(id, 'StandardTechnologyTileType');
		case ActionSpaceKind.AdvancedTile:
			return localizeEnum(id, 'AdvancedTechnologyTileType');
		case ActionSpaceKind.PlanetaryInstitute:
			return 'Planetary institute';
		case ActionSpaceKind.RightAcademy:
			return 'Academy';
		case ActionSpaceKind.Ship: {
			// the id is ship * 10 + space, as the workflow's element id
			const ship = Math.floor(id / 10) as Spaceship;
			// the Automa only covers a space with its tile's power token and gains nothing from it (LF p.12)
			if (playerId === AUTOMA_PLAYER_ID) return `Covered the ${localizeEnum(ship, 'Spaceship')}'s ${shipActionKind(ship, id % 10)} action`;
			return `Used the ${localizeEnum(ship, 'Spaceship')}'s action: ${localizeShipAction(ship, id % 10)}`;
		}
		default:
			return 'Race action';
	}
}

function powerMoved(event: MoveEventDto): EntryPart[] | null {
	const amount = event.amount ?? 0;
	if (amount <= 0) return null;
	const power: EntryPart = { icon: 'power', amount };
	if (event.source === 'burn') {
		// the tokens that step up from bowl 2 to 3 are not what was burned
		return event.to === BrainstoneLocation.Bowl3 ? null : [text('Burned'), power];
	}
	if (event.to === BrainstoneLocation.GaiaArea) return [power, text('to the Gaia area')];
	if (event.from === BrainstoneLocation.GaiaArea) return [power, text('back from the Gaia area')];
	if (event.from === BrainstoneLocation.Removed) {
		const tokens: EntryPart[] = [text('+' + amount), { icon: 'power' }, text('tokens')];
		// new tokens come to bowl 1, save for the Lost Fleet's that come straight to bowl 3
		return event.to === BrainstoneLocation.Bowl3 ? [...tokens, text('in bowl 3')] : tokens;
	}
	if (event.from === BrainstoneLocation.Bowl3 && event.to === BrainstoneLocation.Bowl1) return [text('Spent'), power];
	if (event.to === BrainstoneLocation.Removed) return [text('Removed'), power];
	return null;
}

/** What one event says, as a clause; null when it says nothing (a reset, a booster handed back, a resource change) */
function clauseOf(event: MoveEventDto, playerId: string, raceOfPlayer: Race | null, ships: ShipLookup): EntryPart[] | null {
	const building = (type: BuildingType): EntryPart => ({ building: type, race: raceOfPlayer });
	switch (event.kind) {
		case MoveEventKind.BuildingPlaced:
			return [text('Built'), building(event.building!)];
		case MoveEventKind.BuildingUpgraded:
			return [text('Upgraded'), building(event.fromBuilding!), text('to'), building(event.building!)];
		case MoveEventKind.BuildingsSwapped:
			// only the Ambas swap: their institute and a mine
			return [text('Swapped'), building(BuildingType.PlanetaryInstitute), text('and'), building(BuildingType.Mine)];
		case MoveEventKind.GaiaformerPlaced:
			return [text('Placed'), { icon: 'gaiaformer' }];
		case MoveEventKind.PlanetTurnedGaia:
			return [{ icon: 'gaia' }, text('Transdim planet became Gaia')];
		case MoveEventKind.LostPlanetPlaced:
			return [text('Placed'), { icon: 'lost-planet' }];
		case MoveEventKind.SpaceStationPlaced:
			return [text('Placed'), { icon: 'space-station' }];
		case MoveEventKind.FederationFormed:
			return [text('Founded federation')];
		case MoveEventKind.FederationExpanded:
			return [text('Expanded federation')];
		case MoveEventKind.FederationTokenTaken:
			return [{ token: event.token! }];
		case MoveEventKind.FederationTokenUsed:
			return [text('Used'), { token: event.token! }];
		case MoveEventKind.FederationTokenRescored:
			return [text('Rescored'), { token: event.token! }];
		case MoveEventKind.ResearchStep:
			return [text(localizeEnum(event.track!, 'ResearchTrackType')), text(`${event.fromLevel} → ${event.toLevel}`)];
		case MoveEventKind.TechnologyTileTaken:
			return [event.advanced ? { advancedTile: event.tile! } : { standardTile: event.tile! }];
		case MoveEventKind.LostPlanetTaken:
			return [text('Took'), { icon: 'lost-planet' }];
		case MoveEventKind.ActionSpaceUsed:
			return [{ icon: 'action' }, text(spaceName(event, playerId))];
		case MoveEventKind.RoundBoosterTaken:
			return [text('Took'), { booster: event.booster! }];
		case MoveEventKind.Passed:
			return [text('Passed')];
		case MoveEventKind.PowerCharged:
			return [text('Charged'), { icon: 'power', amount: event.amount ?? 0 }, ...(event.vpPaid ? [text('for'), { icon: 'vp' as const, amount: event.vpPaid }] : [])];
		case MoveEventKind.PowerMoved:
			return powerMoved(event);
		case MoveEventKind.BrainstoneMoved:
			return [{ icon: 'brainstone' }, text(`to ${bowlName(event.to)}`)];
		case MoveEventKind.NavigationRangeChanged:
		case MoveEventKind.TerraformingCostChanged: {
			const icon = event.kind === MoveEventKind.NavigationRangeChanged ? 'navigation' : 'terraforming';
			return [{ icon }, text(sign(event.amount ?? 0) + (event.temporary ? ' this turn' : ''))];
		}
		case MoveEventKind.GaiaformerUnlocked:
			return [text('Unlocked'), { icon: 'gaiaformer' }];
		case MoveEventKind.GaiaformerRetired:
			return [text('Retired'), { icon: 'gaiaformer' }];
		case MoveEventKind.GaiaformersMoved: {
			const amount = event.amount ?? 0;
			const where = event.to === BrainstoneLocation.GaiaArea ? 'to the Gaia area' : 'back from the Gaia area';
			return [{ icon: 'gaiaformer', amount }, text(where)];
		}
		case MoveEventKind.RaceSelected:
			return [text('Chose ' + localizeEnum(event.race!, 'Race'))];
		case MoveEventKind.SectorsAdjusted:
			return [text('Adjusted the sectors')];
		case MoveEventKind.ShuttlePlaced: {
			const ship = ships.get(event.hexId ?? '');
			return [text('Explored'), text(ship === undefined ? 'a spaceship' : localizeEnum(ship, 'Spaceship'))];
		}
		case MoveEventKind.ArtifactTaken:
			return [text('Took'), { artifact: event.artifact! }];
		default:
			return null;
	}
}

function bowlName(location: BrainstoneLocation | undefined): string {
	switch (location) {
		case BrainstoneLocation.Bowl1:
			return 'bowl 1';
		case BrainstoneLocation.Bowl2:
			return 'bowl 2';
		case BrainstoneLocation.Bowl3:
			return 'bowl 3';
		case BrainstoneLocation.GaiaArea:
			return 'the Gaia area';
		default:
			return 'the supply';
	}
}

/**
 * The kinds that pay for or follow from a move rather than being it (its costs, the booster handed back on a pass, the
 * brainstone riding along): a short line skips them for the first clause that says what the move was
 */
const BOOKKEEPING = new Set<MoveEventKind>([
	MoveEventKind.PowerMoved,
	MoveEventKind.BrainstoneMoved,
	MoveEventKind.ResourceChanged,
	MoveEventKind.RoundBoosterTaken,
	MoveEventKind.RoundBoosterReturned,
	MoveEventKind.ActionSpacesReset,
	MoveEventKind.FederationTokenUsed
]);

/** The "Gained …", "Spent …" and points clauses of a player's resource changes */
function resourceClauses(events: MoveEventDto[]): EntryPart[][] {
	const gained: EntryPart[] = [];
	const spent: EntryPart[] = [];
	const points: EntryPart[] = [];
	for (const event of events) {
		const amount = event.amount ?? 0;
		if (amount === 0 || event.resource === undefined) continue;
		if (event.resource === MoveResource.Points && amount > 0) {
			points.push(text(sign(amount)), { icon: 'vp' });
		} else if (event.resource === MoveResource.Points) {
			// points paid for a move (exploring a spaceship) read as spent, not as a negative gain
			spent.push({ icon: 'vp', amount: -amount });
		} else {
			(amount > 0 ? gained : spent).push({ icon: RESOURCE_ICONS.get(event.resource)!, amount: Math.abs(amount) });
		}
	}
	const clauses: EntryPart[][] = [];
	if (gained.length > 0) clauses.push([text('Gained'), ...gained]);
	if (spent.length > 0) clauses.push([text('Spent'), ...spent]);
	if (points.length > 0) clauses.push(points);
	return clauses;
}

export interface DescribedEvents {
	parts: EntryPart[];
	/** false: no event said anything and the parts are the message alone */
	fromEvents: boolean;
}

/**
 * What a log entry says, from its events. moverId: the player whose move it is; null for a system entry, which lists the
 * message and then every player's group with the player's name (the mover's group comes first and needs no name).
 * short: the mover's main clause only (a tile taken, else the first that is not bookkeeping, else the first).
 * ships: the map's ships, to name an explored one.
 */
export function describe(
	events: MoveEventDto[],
	message: string,
	players: PlayerLookup,
	moverId: string | null,
	options: { short?: boolean; ships?: ShipLookup } = {}
): DescribedEvents {
	const ships = options.ships ?? new Map();
	// the groups, by player, in order of first appearance; the mover's first
	const groups = new Map<string, MoveEventDto[]>();
	if (moverId) groups.set(moverId, []);
	for (const event of events) {
		const key = event.playerId ?? moverId ?? '';
		if (!groups.has(key)) groups.set(key, []);
		groups.get(key)!.push(event);
	}

	const described: { playerId: string; clauses: EntryPart[][] }[] = [];
	for (const [playerId, playerEvents] of groups) {
		const race = players.get(playerId)?.race ?? null;
		const said = playerEvents
			.map((e) => ({ kind: e.kind, clause: clauseOf(e, playerId, race, ships) }))
			.filter((c): c is { kind: MoveEventKind; clause: EntryPart[] } => c.clause !== null);
		const clauses = [...said.map((c) => c.clause), ...resourceClauses(playerEvents)];
		if (clauses.length === 0) continue;
		// a tile taken is the move it comes with (its research step follows from it, though the engine records it first)
		const main = (said.find((c) => c.kind === MoveEventKind.TechnologyTileTaken) ?? said.find((c) => !BOOKKEEPING.has(c.kind)))?.clause ?? clauses[0];
		described.push({ playerId, clauses: options.short ? [main] : clauses });
	}
	if (described.length === 0) return { parts: [text(message)], fromEvents: false };

	const parts: EntryPart[] = [];
	if (moverId === null && !options.short) parts.push(text(message));
	for (const { playerId, clauses } of described) {
		const named = moverId === null || playerId !== moverId;
		if (named) {
			const player = players.get(playerId);
			if (player) parts.push({ player: player.username, race: player.race });
		}
		parts.push(...clauses.flat());
		if (options.short) break;
	}
	return { parts, fromEvents: true };
}

export const describeEvents = (
	events: MoveEventDto[],
	message: string,
	players: PlayerLookup,
	moverId: string | null,
	options?: { short?: boolean; ships?: ShipLookup }
): EntryPart[] => describe(events, message, players, moverId, options).parts;
