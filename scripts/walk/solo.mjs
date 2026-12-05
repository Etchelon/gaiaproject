// The solo browser walk: one player signs in, creates a game against the Automa on the new-game form (Automa faction
// Random, difficulty WALK_AUTOMA_DIFFICULTY, factions Random), then plays the setup and STEPS turns of the rounds (8 by
// default). The server plays the Automa's turns itself, so after each move the walk waits until the turn comes back to the
// player.
// Needs what pnpm walk needs (walk.mjs: the local Supabase, the API on WALK_API_URL, the website on WALK_APP_URL).
// Usage: pnpm walk:solo. WALK_EXPANSION=lost-fleet creates a Lost Fleet game. WALK_FULL=1 plays on until the game is over
// (at most 400 turns) and prints the scores. Its turns are logged live to .walk/solo.log.
// WALK_SETUP=<a JSON file holding a setup>: the game is created by the API with that setup instead of by the form, the
// Automa's faction being WALK_AUTOMA_FACTION (a Race number; random without it). WALK_PICK=<raceId> (with WALK_SETUP only;
// 15 the Darkanians, 16 the Tinkeroids, 17 the Moweyds or 18 the Space Giants): the game is created with the factions picked (the setup sent
// without its `factions`), and in the dialog "Select a race" the player picks that faction; before confirming, the walk
// checks that the dialog draws its original board (Boards_original/<name>.webp, loaded) and the terraforming board (LF p.8:
// seven spaces, the API's boardState.terraformingRow in order), and after the pick that the API gives the player that
// faction; the factions are checked once, on the first read of the game after the pick.
// WALK_START_HEXES=<id,id,...>: the hexes the player's starting structures go on, in order, when they are offered.
// WALK_PREFER=new-planets: among the hexes offered for a mine, an asteroid hex first, then a protoplanet hex, and at the end the walk prints the player's mines on
// asteroids and on protoplanets. WALK_EXPECT_ASTEROID=1: the walk fails when the player has no mine on asteroids.
// WALK_PREFER takes a comma-separated list: WALK_PREFER=ships chooses "Explore" whenever it is offered, before the other
// actions, and clicks a ship's hex; at the end the walk prints the player's shuttles on ships. WALK_EXPECT_SHUTTLE=1: the
// walk fails when the player has no shuttle on a ship. WALK_PREFER=ship-actions chooses "Spaceship action" whenever it is
// offered, before exploring and the other actions, clicks an offered space on the Ships view (the first of
// WALK_SHIP_SPACES=<ship>-<space>,... that is offered, else the first offered; the ship is its Spaceship number, e.g. 2-3
// for the T F Mars' credit action), confirms, then makes the move the space owes; at the end the walk prints the ship
// actions it used and how many of them it followed with an owed move. WALK_EXPECT_SHIP_ACTION=1 and
// WALK_EXPECT_SHIP_FOLLOW_UP=1: the walk fails when that number is 0. Only the spaces the player itself clicked count, seen
// used right after its own move: the Automa covers ship spaces too, in the same usedActions.
// In a Lost Fleet game the walk checks the research board twice, when the rounds begin and at the end of the walk: the
// Automa's three ship tiles, the ones action side up and their power tokens as the API has them, and the colonization
// overlay; it prints the Automa's tiles and the ships it explored. WALK_EXPECT_AUTOMA_EXPLORED=<k>: the walk fails when
// the Automa has shuttles on fewer than k ships.
// A Lost Fleet game created must hold a different federation token (43 to 50) on every ship and a different stack of 4
// standard tech tiles (9 to 11) on every ship but the Twilight, the named ones with a setup that names `ships`; when the
// rounds begin the tab "Ships" must show as many stacks and tokens as the API lists. WALK_PREFER=ship-pieces: while the
// player has a shuttle on a ship whose tile it does not own, it chooses "Upgrade" (after "Explore" with ships), aims at its
// own trading station, else the first building offered, and upgrades to a research lab, else a trading station; asked for a
// tech tile or a federation token with a ship's on offer ("the Ships view has more"), it takes the ship's on the tab "Ships"
// (the tile WALK_SHIP_TILE=<9|10|11> when it is clickable, else the first). A given mine is built before it is given up. At
// the end it prints the player's ship tiles, ship tokens and the given mines it built. WALK_EXPECT_SHIP_TILE=1 and
// WALK_EXPECT_GIVEN_MINE=1: the walk fails when that number is 0.
// The game created must hold the scoring board extension (its 25 VP side, a seventh advanced tile) and the adjusted Economy
// tile in a Lost Fleet game (the named ones with a setup that names `economyTile` or `extraAdvancedTile`), neither in a base
// game; when the rounds begin the tabs "Research Board" and "Scoring Board" must show them. WALK_STARTING_VPS=<n>: the
// player's starting VP in a game created with WALK_SETUP (10 without it). WALK_PREFER=extension: asked for a tech tile, it
// opens the tab "Scoring Board" and takes the extension's tile when it is clickable, covers the first of its own standard
// tiles offered and makes the research step; else it chooses as without it. At the end of a Lost Fleet game it prints the
// Economy tile's side, the player's Economy level and VP income, and whether the extension's tile is still there.
// The game created must hold the boosters and the round, final and advanced tiles a setup names, and a base game none of
// the Lost Fleet's; when the rounds begin the tiles' pictures must have loaded, the three revised ones in a Lost Fleet game.
// WALK_BOOSTER=<n> (a RoundBoosterType number): the player takes that booster whenever it is offered, in the setup and when
// passing; when the rounds begin the walk prints the booster the player holds. WALK_PREFER=booster-action chooses "Use Round
// Booster" whenever it is offered, before the other preferences, confirms it and makes the move it owes at once (the first
// hex offered that needs no Q.I.C.); with GaiaProjectActionGainPower the walk then checks that the planet is a Gaia planet
// holding the player's Gaiaformer and that no power token went to the Gaia area. At the end it prints the booster actions
// used. WALK_EXPECT_BOOSTER_ACTION=1: the walk fails when that number is 0.
// The game created must start its base factions as their Exploration boards say (checkFactions: the Ivits' and the
// Bescods' starting values, the Lantids' token income and adjustment tile, the Gleens' action space; none in a base game;
// the new factions' starting values and three-step planet types, and the Space Giants' action space), and, when the rounds
// begin, the new factions' starting structures (checkStartingStructures: one each on its planet type, the Moweyds' shuttle
// on the T F Mars, no VP gained).
// WALK_PREFER=race-action chooses the special action of the Gleens ("... +2 Range") or of the Space Giants ("... Mine with 2
// free steps") whenever it is offered, before the other preferences, confirms it and makes the move it owes at once: for the
// Gleens the owed exploration with WALK_PREFER=ships (a ship only the action's 2 bring in reach first, one the plain
// "Explore" did not offer), else the first owed move on the first hex offered; it logs where it explored, then checks that
// the range bonus is gone, that the action space is used and that the tab "Ships" shows its action token. For the Space
// Giants the owed mine on the first hex offered; it logs the hex, its planet type and the ore before the action and after
// the mine, then checks that the mine stands there, that the temporary steps are gone, that the action space is used, that
// the planet is neither asteroids nor a Gaia planet, and that the tab "Ships" shows the action token on their Exploration
// board. At the end it prints the race actions used. WALK_EXPECT_RACE_ACTION=1: the walk fails
// when that number is 0. WALK_PREFER=xenos-power: once a round, on the player's first turn with ore, it opens "Conversions",
// turns 1 ore into a power token in area III (the Xenos' free action) and checks it through the API; the exchange is no
// step. At the end it prints the exchanges made. WALK_EXPECT_XENOS_EXCHANGE=1: the walk fails when that number is 0.
// WALK_PREFER=ring (the Moweyds, LF p.13): until the player's planetary institute stands, "Upgrade" is chosen whenever it is
// offered and the player can pay it, aimed at its trading station, else at its mine, and the institute is chosen over the
// research lab; once it stands, "PI - Power Ring" is chosen before every other preference, aimed at the first hex offered.
// After the ring the walk checks in the game read from the API that the institute's action space is used, that the hex's
// building has the ring and a power value 2 higher, and that no other building gained one; on the page, one
// [data-power-ring="<hex>"] on the map and the action token on the Moweyds' institute action ([data-institute-action="17"]).
// It logs the round the institute was built in, and each ring; at the end it prints the rings placed.
// WALK_EXPECT_RING=1: the walk fails when no ring was placed.
// When the rounds begin (checkFactionsOnPage), a Lost Fleet game shows the terraforming board on the tab "Ships" with the
// API's row; a Lost Fleet game the walk created without the row, or without the board, is an ERROR line.
// The Tinkeroids' tinkering tiles (LF p.13), whatever WALK_PREFER says: in every dialog "Choose a tinkering tile" the tiles
// offered must be the API's pendingDecision.tiles, in order; after Confirm the tile is the player's currentTinkeringTile and
// gone from its tinkeringTiles in the API, and lies on the Tinkeroids' board on the page. Before the choice of a round after
// the first the player holds no tile (the last one left with its round). In rounds 3 and 6 the last tile of the group is
// placed with no dialog: the walk logs it from the API. Without WALK_PREFER=tinkering the first tile offered is taken.
// WALK_PREFER=tinkering: in the dialog, WALK_TINKERING_FIRST=power (the default) takes ChargeFourPower in rounds 1-3 and
// ThreeKnowledge in rounds 4-6, WALK_TINKERING_FIRST=mine the mine tile of the group, when it is offered, else the first
// tile offered; in the actions, "PI - Tinkering: ..." is chosen before every other preference, and a mine tile's owed mine is
// built on the first hex offered. After the action (and its mine) the walk checks in the game read from the API that the
// institute's action space is used and that the tile gave what it shows (a mine more; 4 power charged, area I emptied
// first; 1 or 2 Q.I.C.; 3 knowledge, at most 15), and on the page the action token on the Tinkeroids' institute action
// ([data-institute-action="16"]). At the end it prints the tiles used. WALK_EXPECT_TINKERING=1: the walk fails when no tile
// action was used.
// WALK_PREFER=institute (any faction): until the player's planetary institute stands, "Upgrade" is chosen whenever it is
// offered and the player can pay it, aimed at its trading station, else at its mine, and among the buildings then offered
// the institute, else a trading station. It logs the round the institute was built in; at the end it prints that round.
// WALK_EXPECT_DARKANIANS_GAIN=1 (the Darkanians, LF p.13, any WALK_PREFER): once their institute stands, "Colonize" is chosen
// before the other preferences whenever its offer holds a hex of a space sector or a deep space tile holding no planet of
// theirs (an interspace tile is no sector) that they can pay with no conversion, and the mine aims at it; after such a mine
// the walk checks, within 10 s, that the game's log holds the institute's "gains 2 credits, 1 knowledge (Planetary
// Institute)" for that move, or else that the credits the mine left are 2 higher. It logs "darkanians institute: +2
// credits +1 knowledge on <hex>"; a miss is an ERROR line, and the walk fails when no gain was ever seen.
// WALK_AUTOMA_DIFFICULTY=<0..4> (an AutomaDifficulty number: 0 Automalein, 1 Automa, 2 Automaechtig, 3 Ultoma, 4 Alptrauma;
// 1 without it; another value exits 2): the Automa's level, sent by the API with WALK_SETUP, else clicked on the form in the
// radiogroup "Difficulty". On the form the walk then reads the hints of all five levels, each word for word: in a Lost Fleet
// game the Lost Fleet's, which say "starts at <n> VP" with that level's VP (LF p.12), in a base game the base game's; it
// logs "difficulty hint: 5 checked". Right after the game is created it checks that the Automa has that level and its
// starting VP (Automa spec §1 in a base game, LF p.12 in a Lost Fleet game) and logs "automa start: <level>, <n> VP
// checked". A miss of either is an ERROR line. At the end of a whole game it prints, for information only, the Automa's
// counts on the two final tiles and its structures by kind.
import { spawnSync } from "node:child_process";
import fs from "node:fs";
import { fileURLToPath } from "node:url";
import { W, APP, API, chromium, open, finish, api, accessToken, userId, until, checkShipPieces, checkBoardPieces, checkBoardPiecesOnPage, checkArtifacts, checkTiles, checkTilePicturesOnPage, checkFactions, checkFactionsOnPage, checkStartingStructures, holdsNewFaction } from "./common.mjs";

const STEPS = Number(process.env.STEPS ?? 8);
const FULL = process.env.WALK_FULL === "1";
const lostFleet = process.env.WALK_EXPANSION === "lost-fleet";
const setup = process.env.WALK_SETUP ? JSON.parse(fs.readFileSync(process.env.WALK_SETUP, "utf8")) : null;
// WALK_PICK: the faction the player picks in the dialog, by its Race number, and the name the dialog's avatar carries
// (getRaceName); only the new factions a picker offers are known here
const PICKABLE = { 15: "Darkanians", 16: "Tinkeroids", 17: "Moweyds", 18: "SpaceGiants" };
const pickRace = process.env.WALK_PICK ? Number(process.env.WALK_PICK) : null;
if (pickRace !== null && !PICKABLE[pickRace]) {
  console.error("walk:solo: WALK_PICK takes " + Object.keys(PICKABLE).join(" or ") + ", not " + JSON.stringify(process.env.WALK_PICK));
  process.exit(2);
}
if (pickRace !== null && !setup) {
  console.error("walk:solo: WALK_PICK needs WALK_SETUP: only a game created by the API takes the factions picked, the form's Random deals them");
  process.exit(2);
}
// the setup sent: with WALK_PICK without its factions, which the player picks
const sentSetup = pickRace !== null ? Object.fromEntries(Object.entries(setup).filter(([key]) => key !== "factions")) : setup;
const automaFaction = process.env.WALK_AUTOMA_FACTION ? Number(process.env.WALK_AUTOMA_FACTION) : null;
const startHexes = (process.env.WALK_START_HEXES ?? "").split(",").map((h) => h.trim()).filter(Boolean);
const preferences = (process.env.WALK_PREFER ?? "").split(",").map((w) => w.trim()).filter(Boolean);
const PREFERENCES = ["new-planets", "ships", "ship-actions", "ship-pieces", "extension", "booster-action", "race-action", "xenos-power", "ring", "tinkering", "institute"];
const preferNewPlanets = preferences.includes("new-planets");
const preferShips = preferences.includes("ships");
const preferShipActions = preferences.includes("ship-actions");
const preferShipPieces = preferences.includes("ship-pieces");
const preferExtension = preferences.includes("extension");
const preferBoosterAction = preferences.includes("booster-action");
const preferRaceAction = preferences.includes("race-action");
const preferXenosPower = preferences.includes("xenos-power");
const preferRing = preferences.includes("ring");
const expectRing = process.env.WALK_EXPECT_RING === "1";
const countRings = preferRing || expectRing;
const preferTinkering = preferences.includes("tinkering");
const expectTinkering = process.env.WALK_EXPECT_TINKERING === "1";
const countTinkering = preferTinkering || expectTinkering;
const preferInstitute = preferences.includes("institute");
const expectDarkaniansGain = process.env.WALK_EXPECT_DARKANIANS_GAIN === "1";
// WALK_TINKERING_FIRST: which tinkering tile WALK_PREFER=tinkering takes in the dialog when it is offered
const tinkeringFirst = process.env.WALK_TINKERING_FIRST ?? "power";
if (!["power", "mine"].includes(tinkeringFirst)) {
  console.error("walk:solo: WALK_TINKERING_FIRST takes power or mine, not " + JSON.stringify(process.env.WALK_TINKERING_FIRST));
  process.exit(2);
}
const expectRaceAction = process.env.WALK_EXPECT_RACE_ACTION === "1";
const expectXenosExchange = process.env.WALK_EXPECT_XENOS_EXCHANGE === "1";
const countRaceActions = preferRaceAction || expectRaceAction;
const countXenosExchanges = preferXenosPower || expectXenosExchange;
// the booster the player takes whenever it is offered (a RoundBoosterType number)
const wantedBooster = process.env.WALK_BOOSTER ? Number(process.env.WALK_BOOSTER) : null;
if (wantedBooster !== null && !(Number.isInteger(wantedBooster) && wantedBooster >= 0 && wantedBooster <= 13)) {
  console.error("walk:solo: WALK_BOOSTER takes a RoundBoosterType number (0 to 13), not " + JSON.stringify(process.env.WALK_BOOSTER));
  process.exit(2);
}
// the boosters' pictures by RoundBoosterType, as RoundBooster.svelte names them: a booster on offer is known by its picture
const BOOSTER_PICTURES = ["BOOknw", "BOOpwt", "BOOqic", "BOOter", "BOOnav", "BOOmin", "BOOtrs", "BOOlab", "BOOpia", "BOOgai", "BOOgfm", "BOOtyp", "BOOdsp", "BOOgpr"];
// RoundBoosterType.GaiaProjectActionGainPower, whose action turns a Transdim planet into a Gaia planet at once (LF p.14)
const GAIA_PROJECT_BOOSTER = 13;
const expectBoosterAction = process.env.WALK_EXPECT_BOOSTER_ACTION === "1";
const countBoosterActions = preferBoosterAction || expectBoosterAction;
// the ship's tile WALK_PREFER=ship-pieces takes first when it is offered (a StandardTechnologyTileType of the Lost Fleet)
const shipTile = process.env.WALK_SHIP_TILE ? Number(process.env.WALK_SHIP_TILE) : null;
if (shipTile !== null && ![9, 10, 11].includes(shipTile)) {
  console.error("walk:solo: WALK_SHIP_TILE takes 9, 10 or 11, not " + JSON.stringify(process.env.WALK_SHIP_TILE));
  process.exit(2);
}
// the spaces WALK_PREFER=ship-actions aims at first, as <ship>-<space>: the ship's Spaceship number, the space 1 to 3
const shipSpaces = (process.env.WALK_SHIP_SPACES ?? "").split(",").map((s) => s.trim()).filter(Boolean);
const expectAsteroid = process.env.WALK_EXPECT_ASTEROID === "1";
const expectShuttle = process.env.WALK_EXPECT_SHUTTLE === "1";
const expectShipAction = process.env.WALK_EXPECT_SHIP_ACTION === "1";
const expectShipFollowUp = process.env.WALK_EXPECT_SHIP_FOLLOW_UP === "1";
const expectShipTile = process.env.WALK_EXPECT_SHIP_TILE === "1";
const expectGivenMine = process.env.WALK_EXPECT_GIVEN_MINE === "1";
const countShipPieces = preferShipPieces || expectShipTile || expectGivenMine;
const countShipActions = preferShipActions || expectShipAction || expectShipFollowUp;
// the player's starting VP in a game created by the API with a setup (the form has no such field)
const startingVPs = process.env.WALK_STARTING_VPS ? Number(process.env.WALK_STARTING_VPS) : 10;
if (!(Number.isInteger(startingVPs) && startingVPs >= 0)) {
  console.error("walk:solo: WALK_STARTING_VPS takes a number of VP, not " + JSON.stringify(process.env.WALK_STARTING_VPS));
  process.exit(2);
}
if (process.env.WALK_STARTING_VPS && !setup) {
  console.error("walk:solo: WALK_STARTING_VPS needs WALK_SETUP: only a game created by the API takes it, the form has no such field");
  process.exit(2);
}
const expectAutomaExplored = process.env.WALK_EXPECT_AUTOMA_EXPLORED ? Number(process.env.WALK_EXPECT_AUTOMA_EXPLORED) : null;
if (expectAutomaExplored !== null && !(Number.isInteger(expectAutomaExplored) && expectAutomaExplored >= 0)) {
  console.error("walk:solo: WALK_EXPECT_AUTOMA_EXPLORED takes a number of ships, not " + JSON.stringify(process.env.WALK_EXPECT_AUTOMA_EXPLORED));
  process.exit(2);
}
// the Automa's level, an AutomaDifficulty number; 0 (Automalein) is a level, so the value is never read with ||. Only one
// digit from 0 to 4 is taken: Number() alone would also take "1.0", "0x1" or "1e0"
const automaDifficultyText = process.env.WALK_AUTOMA_DIFFICULTY === undefined ? "1" : process.env.WALK_AUTOMA_DIFFICULTY.trim();
if (!/^[0-4]$/.test(automaDifficultyText)) {
  console.error("walk:solo: WALK_AUTOMA_DIFFICULTY takes an AutomaDifficulty number (0 to 4), not " + JSON.stringify(process.env.WALK_AUTOMA_DIFFICULTY));
  process.exit(2);
}
const automaDifficulty = Number(automaDifficultyText);
// the levels' labels on the form, in AutomaDifficulty order
const AUTOMA_LEVELS = ["Automalein", "Automa", "Automaechtig", "Ultoma", "Alptrauma"];
// the Automa's starting VP by level: the base game's (Automa spec §1: 0 at Automalein, else 10) and the Lost Fleet's (LF p.12)
const STARTING_VP = { base: [0, 10, 10, 10, 10], lostFleet: [0, 15, 20, 25, 10] };
// the form's hints of a base game, by level, word for word
const BASE_HINTS = ["Easier: one card fewer, starts at 0 VP", "Standard", "One more card", "Two more cards", "Two more cards and +1 VP on every gain"];
// the form's hints of a Lost Fleet game, by level, word for word: each says that level's starting VP (LF p.12; the author's call 8)
const LF_HINTS = [
  "Easier: one card fewer, starts at 0 VP",
  "Standard, starts at 15 VP",
  "One more card, starts at 20 VP",
  "Two more cards, starts at 25 VP",
  "Two more cards and +1 VP on every gain, starts at 10 VP",
];
// FinalScoringTileType names, in order
const FINAL_TILES = ["BuildingsInAFederation", "BuildingsOnTheMap", "KnownPlanetTypes", "GaiaPlanets", "Sectors", "Satellites", "Asteroids", "DeepSpaceSectors", "InstituteToAcademyDistance"];
const unknown = preferences.filter((w) => !PREFERENCES.includes(w));
if (unknown.length) {
  console.error("walk:solo: WALK_PREFER knows only " + PREFERENCES.map((w) => JSON.stringify(w)).join(", ") + ", not " + JSON.stringify(unknown.join(",")));
  process.exit(2);
}
const badSpaces = shipSpaces.filter((s) => !/^[0-3]-[1-3]$/.test(s));
if (badSpaces.length) {
  console.error("walk:solo: WALK_SHIP_SPACES takes <ship>-<space> (ship 0 to 3, space 1 to 3), not " + JSON.stringify(badSpaces.join(",")));
  process.exit(2);
}
// the same hard limits as the two-player walk: a wall-clock limit (WALK_TIMEOUT_MIN) and a cap on the turns of a full game
const LIMIT_MIN = Number(process.env.WALK_TIMEOUT_MIN ?? (FULL ? 40 : 12));
const FULL_MAX_STEPS = 400;
const deadline = Date.now() + LIMIT_MIN * 60_000;
const dir = (f) => fileURLToPath(new URL(f, import.meta.url));
// the Automa's player id (the Engine's PlayerInGame.AutomaId), GamePhase.Rounds, and the map of a solo game:
// MapShape.LostFleet1P with the expansion, the base game's 2-player map (Standard2P) without
const AUTOMA = "Automa";
const ROUNDS = 1;
const SHAPE = lostFleet ? 7 : 2;
// PlanetType.Asteroids and PlanetType.Protoplanet, the order WALK_PREFER=new-planets picks them in; BuildingType.Mine
const NEW_PLANETS = [10, 11];
const MINE = 0;
const TRADING_STATION = 1;
// BuildingType.Gaiaformer, PlanetType.Gaia and PlanetType.Transdim
const GAIAFORMER = 6;
const GAIA = 7;
const TRANSDIM = 8;
// Race.SpaceGiants, whose special action owes a mine (LF p.11)
const SPACE_GIANTS = 18;
// Race.Moweyds, whose institute places power rings (LF p.13); the BuildingType names, in order
const MOWEYDS = 17;
// Race.Tinkeroids, who choose a tinkering tile at the start of each round and use its action with their institute (LF p.13);
// the TinkeringTileType names, in order, and the two tiles that owe a mine
const TINKEROIDS = 16;
const TINKERING_NAMES = ["MineWithOneFreeStep", "ChargeFourPower", "OneQic", "MineWithThreeFreeSteps", "ThreeKnowledge", "TwoQic"];
const MINE_TILES = [0, 3];
const tinkeringName = (tile) => TINKERING_NAMES[tile] ?? JSON.stringify(tile);
// Race.Darkanians, whose institute gives 2 credits and 1 knowledge for their first planet in a sector (LF p.13);
// TileKind.Interspace (no sector; the view leaves a space sector's kind out); the buildings that colonize no planet:
// BuildingType.Gaiaformer, Satellite and IvitsSpaceStation; the institute's gain as the game's log writes it
const DARKANIANS = 15;
const INTERSPACE = 2;
const NOT_COLONIZING = [6, 7, 9];
const DARKANIANS_GAIN_LOG = "gains 2 credits, 1 knowledge (Planetary Institute)";
// PendingDecisionType.SortIncomes and ChooseTinkeringTile: the decisions of a round's start, before its Actions
const ROUND_START_DECISIONS = [5, 11];
const BUILDING_NAMES = ["mine", "trading station", "planetary institute", "research lab", "academy", "academy", "Gaiaformer", "satellite", "Lost Planet", "space station"];

async function apiOk() {
  try {
    return (await fetch(API + "/api/GaiaProject/AllGames?kind=active")).status === 200;
  } catch {
    return false;
  }
}
async function answers(url) {
  try {
    await fetch(url);
    return true;
  } catch {
    return false;
  }
}
if (!(await answers("http://127.0.0.1:55324/"))) {
  console.error("walk:solo: Mailpit (local Supabase) does not answer (pnpm supabase:start)");
  process.exit(2);
}
if (!(await apiOk())) {
  console.error("walk:solo: the API does not answer 200 at " + API + " (dotnet run --project Backend/Server --launch-profile Server, or WALK_API_URL)");
  process.exit(2);
}
if (!(await answers(APP + "/healthz"))) {
  console.error("walk:solo: the website does not answer at " + APP + " (pnpm dev in Frontend/Web, or WALK_APP_URL)");
  process.exit(2);
}

fs.rmSync(W, { recursive: true, force: true });
fs.mkdirSync(W, { recursive: true });

// sign-in and profile run as the two-player walk runs them, each in its own process within the walk's limit
function step(script, args) {
  const r = spawnSync("node", [dir(script), ...args], {
    encoding: "utf8",
    maxBuffer: 64 * 1024 * 1024,
    timeout: Math.max(1000, deadline - Date.now()),
    killSignal: "SIGTERM",
  });
  process.stdout.write(r.stdout ?? "");
  process.stderr.write(r.stderr ?? "");
  if (r.error?.code === "ETIMEDOUT" || r.signal) {
    console.error("walk:solo: stopped, the walk ran past its limit of " + LIMIT_MIN + " minutes (in " + script + "); WALK_TIMEOUT_MIN allows more");
    process.exit(1);
  }
  if (r.status !== 0) {
    console.error("walk:solo: " + script + " failed (exit " + r.status + ")");
    process.exit(1);
  }
}

const ts = Date.now().toString(36).slice(-6);
const name = "Solo walk " + ts;
step("01-signin.mjs", ["p1", "walk-solo-" + ts + "@example.com", "x"]);
step("02-profile.mjs", ["p1", "solo" + ts]);

// every log line also goes to .walk/solo.log at once, so a long game can be followed while it runs
const logs = [];
const push = logs.push.bind(logs);
logs.push = (...l) => {
  fs.appendFileSync(W + "/solo.log", l.join("\n") + "\n");
  return push(...l);
};
const browser = await chromium.launch();
const { p } = await open(browser, "p1", logs, W + "/p1-state.json");
// the walk's limit holds inside this process too: past it the browser is closed and the walk fails
const stop = setTimeout(async () => {
  console.error("walk:solo: stopped, the walk ran past its limit of " + LIMIT_MIN + " minutes; WALK_TIMEOUT_MIN allows more");
  await browser.close().catch(() => {});
  process.exit(1);
}, Math.max(1000, deadline - Date.now()));

// The page, read as 06-round.mjs reads it: the status bar, what can be clicked, the game's own dialogs, the commands.
// the tile choice's message when a ship has a tile or token on offer, alone or with the extension's tile
const shipsViewHasMore = (st) => /the Ships view (has|and the Scoring Board have) more/.test(st);
const status = async () => (await p.locator("#statusBar").innerText().catch(() => "?")).replace(/\s+/g, " ").trim();
const clickables = () => p.locator("polygon.clickable, .interactive-element.clickable").filter({ visible: true });
const DIALOGS = ["Sort power incomes", "Convert power from Bowl 2", "Conversions", "Select a race", "Choose a tinkering tile"];
async function openDialog() {
  for (const t of DIALOGS) if (await p.getByRole("dialog", { name: t, exact: true }).filter({ visible: true }).count()) return t;
  return null;
}
const actionsBtn = () => p.locator("#statusBar button", { hasText: /^\s*Actions\s*$/ }).filter({ visible: true });
const cmdBtns = () => p.locator("#statusBar button:not([disabled])").filter({ visible: true });
const primaryBtn = () => p.locator("#statusBar button[data-primary]:not([disabled])").filter({ visible: true });
async function kind() {
  if (await openDialog()) return "dialog";
  // a ship's tile or token on offer is clicked on the tab "Ships", the extension's tile on the tab "Scoring Board": the page
  // opens neither by itself
  if (preferShipPieces && shipsViewHasMore(await status())) return "click";
  if (preferExtension && (await status()).includes("Select technology tile")) return "click";
  if (await clickables().count()) return "click";
  if (await actionsBtn().count()) return "actions";
  if (await cmdBtns().count()) return "commands";
  return null;
}

let gameId = null, done = 0, setupMoves = 0, ended = null, boardChecked = false, structuresChecked = false;
// WALK_PICK: the faction was just picked in the dialog, so the next read of the game checks it
let pickedNow = false;
const token = accessToken("p1");
const me = userId("p1");
const game = async () => (await api("api/GaiaProject/Game/" + gameId, { token })).json;
// the game as the API shows it, without its timestamps: a move counts only when this changed
const snap = async () => JSON.stringify(await game(), (k, v) => (k === "timestamp" ? undefined : v));

// as the new-game form creates a solo game (the 2-player map, the server laying the solo one), with the setup's pieces;
// with WALK_PICK the factions are picked (FactionSelectionMode.Pick) instead of dictated
async function createByApi() {
  const options = {
    gameName: name,
    factionSelectionMode: pickRace !== null ? 1 : 0,
    turnOrderSelectionMode: 0,
    auction: false,
    rotateSectorsInSetup: false,
    mapShape: 2,
    startingVPs,
    automa: { faction: automaFaction, difficulty: automaDifficulty },
    ...(lostFleet ? { expansion: 1 } : {}),
  };
  const made = await api("api/GaiaProject/CreateGame", { token, method: "POST", body: { playerIds: [], options, setup: sentSetup } });
  if (made.status !== 200 || !made.json?.slug) throw new Error("CreateGame with a setup answered " + JSON.stringify(made));
  logs.push("created with the setup of " + process.env.WALK_SETUP + (pickRace !== null ? " without its factions (picked)" : "") + ", the Automa's faction " + JSON.stringify(automaFaction));
  await p.goto(APP + "/game/" + made.json.slug);
  await p.waitForURL(/\/game\/[a-z0-9-]+-[0-9]{6}$/, { timeout: 15000 });
}

async function byForm() {
  await p.goto(APP + "/games");
  await p.waitForLoadState("networkidle");
  await p.getByRole("link", { name: "New game" }).click();
  await p.waitForURL(APP + "/new-game");
  await p.waitForLoadState("networkidle");
  await p.getByRole("checkbox", { name: "Play solo against the Automa" }).check();
  await p.getByLabel("Game name").fill(name);
  // the expansion first: the difficulty's hints depend on it
  if (lostFleet) await p.getByRole("radio", { name: "The Lost Fleet" }).click();
  // two groups offer "Random" in a solo game: the Automa's faction and the player's
  await p.getByRole("radiogroup", { name: "Automa faction" }).getByRole("radio", { name: "Random" }).click();
  await p.getByRole("radiogroup", { name: "Factions" }).getByRole("radio", { name: "Random" }).click();
  // exact: "Automa" is a prefix of "Automaechtig"
  await difficultyGroup().getByRole("radio", { name: AUTOMA_LEVELS[automaDifficulty], exact: true }).click({ timeout: 10000 });
  await checkDifficultyHint();
  await p.screenshot({ path: W + "/solo-01-new-game-form.png" });
  await p.getByRole("button", { name: "Launch game" }).click();
  await p.waitForURL(/\/game\/[a-z0-9-]+-[0-9]{6}$/, { timeout: 15000 });
}

const difficultyGroup = () => p.getByRole("radiogroup", { name: "Difficulty", exact: true });

// The hints of the five levels on the form, each read from the radio's description (aria-describedby; the Playwright
// library has no toHaveAccessibleDescription), word for word: in a Lost Fleet game the Lost Fleet's, which say the level's
// starting VP (LF p.12), in a base game the base game's. A miss is an ERROR line naming the level
async function checkDifficultyHint() {
  const hints = lostFleet ? LF_HINTS : BASE_HINTS;
  const expected = (level, hint) => hint === hints[level];
  let seen = [];
  const ok = await until(async () => {
    seen = [];
    for (const label of AUTOMA_LEVELS) {
      const id = await difficultyGroup().getByRole("radio", { name: label, exact: true }).getAttribute("aria-describedby", { timeout: 1000 }).catch(() => null);
      const text = id ? await p.locator('[id="' + id + '"]').textContent({ timeout: 1000 }).catch(() => null) : null;
      seen.push(text === null ? null : text.replace(/\s+/g, " ").trim());
    }
    return seen.every((hint, level) => hint !== null && expected(level, hint));
  }, 10000);
  if (ok) return logs.push("difficulty hint: " + AUTOMA_LEVELS.length + " checked");
  seen.forEach((hint, level) => {
    if (hint === null || !expected(level, hint)) {
      logs.push("ERROR difficulty hint of " + AUTOMA_LEVELS[level] + ": " + JSON.stringify(hint) + ", expected " + JSON.stringify(hints[level]));
    }
  });
}

// The Automa of the game just created, before any move: the level asked for and that level's starting VP (Automa spec §1 in
// a base game, LF p.12 in a Lost Fleet game). A miss is an ERROR line
function checkAutomaStart(g) {
  const automa = g.players.find((pl) => pl.id === AUTOMA);
  const label = AUTOMA_LEVELS[automaDifficulty];
  const want = STARTING_VP[lostFleet ? "lostFleet" : "base"][automaDifficulty];
  const level = automa?.automa?.difficulty;
  const points = automa?.state?.points;
  if (level === automaDifficulty && points === want) return logs.push("automa start: " + label + ", " + want + " VP checked");
  logs.push("ERROR automa start: the Automa has the level " + JSON.stringify(level) + " and " + JSON.stringify(points) + " VP, not " + automaDifficulty + " (" + label + ") and " + want + " VP");
}

// At the end of a whole game, for information only: each final tile's counts and VP for the player and the Automa, and the
// Automa's structures by kind on the map. Answers the line printed at the end. The VP are the view's display VP: the view
// ranks the seats without the neutral player, so they can differ from the VP the end of the game gave (RB p.7)
async function finalTilesAtEnd() {
  const g = await game();
  const scoring = g.boardState.scoringBoard;
  const entry = (tile, id) => tile.players.find((e) => e.player.id === id);
  const tiles = [scoring.finalScoring1, scoring.finalScoring2].map((tile) => ({ name: FINAL_TILES[tile.tileId] ?? JSON.stringify(tile.tileId), automa: entry(tile, AUTOMA), player: entry(tile, me) }));
  const both = (e) => (e ? e.count + " (" + e.points + " display VP)" : "none");
  logs.push("   final tiles: " + tiles.map((t) => t.name + ": player " + both(t.player) + ", Automa " + both(t.automa)).join("; "));
  const automaRace = g.players.find((pl) => pl.id === AUTOMA).raceId;
  const kinds = {};
  for (const h of hexesOf(g)) if (h.building?.raceId === automaRace) kinds[BUILDING_NAMES[h.building.type]] = (kinds[BUILDING_NAMES[h.building.type]] ?? 0) + 1;
  logs.push("   automa structures: " + JSON.stringify(kinds));
  return "automa final tiles: " + tiles.map((t) => t.name + " " + (t.automa ? t.automa.count : "none")).join(", ") + "\nwalk:solo: automa structures: " + JSON.stringify(kinds);
}

async function create() {
  if (setup) await createByApi();
  else await byForm();
  await p.getByRole("heading", { name }).waitFor({ timeout: 10000 });
  const slug = p.url().split("/game/")[1] || "";
  const bySlug = await api("api/GaiaProject/GameBySlug/" + slug, { token });
  if (bySlug.status !== 200 || !bySlug.json?.id) throw new Error("GameBySlug/" + slug + " answered " + JSON.stringify(bySlug));
  gameId = bySlug.json.id;
  fs.writeFileSync(W + "/game-id.txt", gameId);
  fs.writeFileSync(W + "/game-slug.txt", slug);
  // the game read back is the one asked for: the Automa in the second seat, the expansion (no key for a base game), the map
  const g = await game();
  const seats = g.players.map((pl) => pl.id);
  if (seats.length !== 2 || seats[0] !== me || seats[1] !== AUTOMA) throw new Error("the solo game has the players " + JSON.stringify(seats) + ", not the player then the Automa");
  if (lostFleet ? g.expansion !== 1 : "expansion" in g) throw new Error("the game read back has expansion " + JSON.stringify(g.expansion) + (lostFleet ? ", not 1" : ": a base game has none"));
  if (g.boardState?.map?.shape !== SHAPE) throw new Error("the game read back has map shape " + JSON.stringify(g.boardState?.map?.shape) + ", not " + SHAPE);
  // the dictated factions: the player's (none with WALK_PICK: it is picked later), and the Automa's when it is named
  const races = g.players.map((pl) => pl.raceId);
  if (sentSetup?.factions && races[0] !== sentSetup.factions[0]) throw new Error("the player has the faction " + races[0] + ", not the dictated " + sentSetup.factions[0]);
  if (setup && automaFaction !== null && races[1] !== automaFaction) throw new Error("the Automa has the faction " + races[1] + ", not " + automaFaction);
  checkAutomaStart(g);
  const marked = (await p.getByText("Lost Fleet", { exact: true }).count()) > 0;
  if (marked !== lostFleet) throw new Error(lostFleet ? 'the game page does not show "Lost Fleet"' : 'the page of a base game shows "Lost Fleet"');
  logs.push("ships read back: " + checkShipPieces(g, lostFleet, setup));
  logs.push("boards read back: " + checkBoardPieces(g, lostFleet, setup));
  // the solo game has no Twilight, so no artifact anywhere (LF p.11)
  logs.push("artifacts read back: " + checkArtifacts(g, lostFleet, setup));
  // the boosters and the round, final and advanced tiles, as the setup laid them (a base game holds none of the Lost Fleet's)
  logs.push("tiles read back: " + checkTiles(g, lostFleet, setup));
  // the base factions' changes of the Lost Fleet (the Ivits, the Bescods, the Lantids, the Gleens), before any income is paid;
  // with WALK_PICK the player has no faction yet, so they are checked on the first read of the game after the pick
  if (pickRace === null) logs.push(checkFactions(g, lostFleet));
  logs.push("created " + gameId + " (" + slug + "): players " + JSON.stringify(g.players.map((pl) => pl.id + " race " + pl.raceId)) + ", expansion " + JSON.stringify(g.expansion) + ", map shape " + g.boardState.map.shape);
  await p.screenshot({ path: W + "/solo-02-game-created.png" });
}

// The player's turn has come when the API names the player as the one to act and the page offers something to do; or the
// game is over. Answers the kind of turn, "ended" or null.
async function turn(ms) {
  let k = null;
  const back = await until(async () => {
    const g = await game();
    if (g.ended) return (k = "ended");
    if (g.activePlayer?.id !== me) return false;
    // the player's own moves are not announced: a status bar that starts with "Automa" announces the Automa's move for a
    // moment, and hides the player's commands until it ends
    const st = await status();
    if (st.includes("Executing") || /^Automa\b/.test(st)) return false;
    return (k = await kind());
  }, ms);
  return back ? k : null;
}

// how moves are chosen, as in 06-round.mjs: the preferred kinds in order; with WALK_FULL each round PER_ROUND moves, each
// the kind of VARIETY played least so far, then a pass
const prefer = ["end turn", "colonize", "research", "charge"];
const PER_ROUND = 3;
// no 'power action' and no 'booster': their terraforming kinds force a mine that often cannot be paid
const VARIETY = ["upgrade", "colonize", "research", "qic action", "federation", "tile", "gaia project", "ac - "];
const moves = {}, used = {};
const avoid = new Set(), excluded = new Set();
let forcePass = null, guard = 0, attempt = 0, lastN = 1, chosen = null, noProg = 0;

// the action that sends a shuttle to a ship, as the actions sheet names it
const isExplore = (t) => /^explore\b/i.test(t ?? "");
// the action that uses a ship's action space, and the moves the server mandates ("should upgrade a building", ...), as
// the actions sheet names them
const isShipAction = (t) => /^spaceship action$/i.test(t ?? "");
const isOwed = (t) => /^should\b/i.test(t ?? "");
// WALK_PREFER=ship-actions: the ship action spaces the player clicked and saw used right after its own move
// (round:ship-space; the Automa's covered spaces are in the same usedActions, so only the clicked space counts), the owed
// moves made after them, and whether the player's last move was a ship action
const shipUses = new Set();
let followUps = 0, afterShipAction = false, clickedSpace = null;
// a given mine (a ship's tile or token) is due while the actions sheet offers "Give up the mine": the mines built by a
// move chosen then are given mines; minesBefore is the player's mines when it was chosen
const isGiveUp = (t) => /^give up the mine$/i.test(t ?? "");
let givenMineDue = false, minesBefore = 0, givenMines = 0;
// WALK_PREFER=booster-action: the booster's action, the times the player used it (seen used right after its own move),
// whether the player's last move was that action, the hex its owed move aimed at and the power in the Gaia area before it
const isBoosterAction = (t) => /^use round booster$/i.test(t ?? "");
let boosterUses = 0, afterBoosterAction = false, boosterHex = null, gaiaAreaBefore = null;
// WALK_PREFER=race-action: the special action of the Gleens ("Gleens - +2 Range") or of the Space Giants ("SpaceGiants -
// Mine with 2 free steps") as the actions sheet names it, the times the player used it (seen used right after its own
// move), whether the player's last move was that action, the ship hexes the plain "Explore" offered before it (the usual
// range), the hex and the kind of the move it owed, the player's ore when it was chosen (the Space Giants' mine) and
// whether the player chose the conversions between the action and the move it owed
const isRaceAction = (t) => /(\+2 Range|Mine with 2 free steps)$/.test(t ?? "");
let raceUses = 0, afterRaceAction = false, shipsInUsualRange = [], raceHex = null, raceMoveExplores = false, raceOresBefore = null;
let raceConverted = false;
// WALK_PREFER=xenos-power: the round of the last exchange tried (once a round), the player's ore and power in area III
// before the exchange being made, and the exchanges seen in the game
let xenosRound = null, xenosBefore = null, xenosExchanges = 0;
// WALK_PREFER=ring: the Moweyds' institute action as the actions sheet names it ("PI - Power Ring"), the round the
// institute was first seen standing, the hex the ring aimed at with its building before the click, the hexes whose building
// had a ring before it, and the rings seen placed
const isRingAction = (t) => /Power Ring$/.test(t ?? "");
let instituteRound = null, ringHex = null, ringBefore = null, ringedBefore = [], ringsPlaced = 0;
// The Tinkeroids' tinkering tiles: the institute action as the actions sheet names it ("PI - Tinkering: <tile>"), the
// player's tile and resources read from the API before the action was clicked, whether a mine tile's owed mine is due, the
// tile actions seen used, and the rounds whose tile was seen chosen in the dialog or placed
const isTinkeringAction = (t) => /^PI - Tinkering/.test(t ?? "");
let tinkeringBefore = null, afterTinkeringMine = false, tinkeringUses = 0;
const tinkeringRounds = new Set();
const own = (g) => g.players.find((pl) => pl.id === me);
// the player plays the Tinkeroids with their tiles (a state without tiles plays without them)
const playsTinkering = (g) => own(g)?.raceId === TINKEROIDS && "tinkeringTiles" in (own(g).state ?? {});
// the player's box in the column of players, known by the username it shows: a click opens or closes its area
const playerBox = (username) => p.locator(".player-box").filter({ has: p.locator("p", { hasText: new RegExp("^\\s*" + username.replace(/[.*+?^${}()|[\]\\]/g, "\\$&") + "\\s*$") }) }).first();
const hexesOf = (g) => g.boardState.map.sectors.flatMap((sector) => sector.hexes);
// the player's buildings of a type on the map
const ownBuildings = (g, type) => hexesOf(g).filter((h) => h.building?.username === own(g).username && h.building.type === type);
const instituteStands = (g) => !!own(g).state.buildings.planetaryInstitute;
// WALK_PREFER=ring: the next upgrade on the way to the institute can be paid (RB p.13; LF art: the Moweyds' institute costs
// 6 credits and 4 ore): from a trading station the institute, else from a mine a trading station at its full price (6
// credits, 2 ore; a neighbour within 2 makes it cheaper, which is not counted)
const ringUpgradePayable = (g) => {
  const res = own(g).state.resources;
  if (ownBuildings(g, TRADING_STATION).length) return res.credits >= 6 && res.ores >= 4;
  return ownBuildings(g, MINE).length > 0 && res.credits >= 6 && res.ores >= 2;
};
// WALK_PREFER=institute: the next upgrade on the way to the institute can be paid. Every faction's institute costs what the
// Moweyds' does (6 credits and 4 ore, RB p.13), so the ring's test serves as it is
const instituteUpgradePayable = ringUpgradePayable;
// WALK_EXPECT_DARKANIANS_GAIN: the mine the walk clicked for the gain (its hex, the player's credits and the game's last action
// before the click), and the gains seen
let darkaniansMine = null, darkaniansGains = 0;
// a hex is in a new sector for the player when its tile is a space sector or a deep space tile (an interspace tile is no
// sector) holding no planet the player colonized: what the Darkanians' institute pays for (LF p.13)
const inNewSectorFor = (g, hexId) => {
  const sector = g.boardState.map.sectors.find((s) => s.hexes.some((h) => h.id === hexId));
  if (!sector || sector.tileKind === INTERSPACE) return false;
  return !sector.hexes.some((h) => h.building?.username === own(g).username && !NOT_COLONIZING.includes(h.building.type));
};
// What a mine of the Darkanians on the hex costs, as {credits, ores, qic}: the Q.I.C. of the range, 1 terraforming step on a
// standard planet and 3 on a protoplanet (LF p.13, p.10) at the player's ore a step, and the mine's 2 credits and 1 ore (RB
// p.11), which a mine on asteroids does not pay (LF p.10); null for another planet, which the walk leaves alone
const darkaniansMineCost = (g, hexId, requiredQics) => {
  const type = hexesOf(g).find((h) => h.id === hexId)?.planetType;
  const step = own(g).state.terraformingCost;
  const qic = requiredQics ?? 0;
  if (type >= 0 && type <= 6) return { credits: 2, ores: 1 + step, qic };
  if (type === NEW_PLANETS[1]) return { credits: 2, ores: 1 + 3 * step, qic };
  if (type === NEW_PLANETS[0]) return { credits: 0, ores: 0, qic };
  return null;
};
// The hexes of the "Colonize" offer in a new sector for the Darkanians that they can pay as their resources stand, with no
// conversion (the walk makes none before a mine): a refused mine would bar "Colonize" for the rest of a whole game
const payableNewSectorHexes = (g) => {
  const res = own(g).state.resources;
  const offer = (g.activePlayer?.availableActions ?? []).find((a) => a.description === "Colonize");
  return (offer?.interactionState?.clickableHexes ?? [])
    .filter((h) => {
      const cost = darkaniansMineCost(g, h.id, h.requiredQics);
      return cost && inNewSectorFor(g, h.id) && res.credits >= cost.credits && res.ores >= cost.ores && res.qic >= cost.qic;
    })
    .map((h) => h.id);
};
// the game's log as {player, message, actionId}, the groups and their sub-logs (the last 30 groups the view holds)
const logEntries = (g) =>
  (g.gameLogs ?? []).flatMap((l) => [
    { player: l.player, message: l.message, actionId: l.actionId },
    ...(l.subLogs ?? []).map((s) => ({ player: s.player, message: s.message, actionId: s.actionId ?? l.actionId })),
  ]);
const lastActionId = (g) => Math.max(0, ...logEntries(g).map((e) => e.actionId ?? 0));
// the player's mines on the map
const ownMines = (g) =>
  g.boardState.map.sectors.flatMap((sector) => sector.hexes).filter((h) => h.building?.username === own(g).username && h.building.type === MINE).length;
// WALK_PREFER=ship-pieces: a ship's tile the player can take when it upgrades to a research lab, on a ship it has a
// shuttle on and of a kind it does not own (LF p.10)
const shipTileInReach = (g) => {
  const tiles = own(g).state.technologyTiles.map((t) => t.id);
  return (g.boardState.ships ?? []).some(
    (s) => s.techTiles?.remaining > 0 && !tiles.includes(s.techTiles.type) && s.shuttles.some((sh) => sh.playerId === me)
  );
};
// Asked for a tech tile or a federation token with a ship's on offer (the status names the Ships view): the clickable
// layer of the ship's tile (WALK_SHIP_TILE when it is clickable, else the first) or token on the tab "Ships", with the
// reason; null, back on the step's own tab, when none is clickable there
async function shipPieceOnOffer() {
  const st = await status();
  const tile = st.includes("Select technology tile");
  if (!shipsViewHasMore(st) || !(tile || st.includes("Select an available Federation token"))) return null;
  await openTab("Ships");
  const piece = tile ? "[data-ship-tech-tile]" : "[data-ship-federation-token]";
  const layer = " .interactive-element.clickable";
  await p.locator(piece + layer).first().waitFor({ timeout: 5000 }).catch(() => {});
  const offered = await p.locator(piece).evaluateAll(
    (els, layer) => els.filter((e) => e.querySelector(layer.trim())).map((e) => e.getAttribute("data-ship-tech-tile") ?? e.getAttribute("data-ship-federation-token")),
    layer
  );
  if (!offered.length) {
    await openTab(tile ? "Research Board" : "Scoring Board");
    return null;
  }
  const n = tile && offered.includes(String(shipTile)) ? String(shipTile) : offered[0];
  const attr = tile ? "data-ship-tech-tile" : "data-ship-federation-token";
  return { target: p.locator("[" + attr + '="' + n + '"]' + layer), why: (tile ? "ship's tech tile " : "ship's federation token ") + n };
}

// WALK_PREFER=extension: asked for a tech tile, the clickable layer of the extension's tile on the tab "Scoring Board",
// with the reason; null, back on the research board, when it is not clickable there (the player lacks its condition, a
// green federation token or a standard tile to cover, or the tile is gone)
async function extensionTileOnOffer() {
  const st = await status();
  if (!st.includes("Select technology tile")) return null;
  await openTab("Scoring Board");
  const layer = "[data-extension-tile] .interactive-element.clickable";
  // the message names the Scoring Board when the tile is offered: then the page gets a few seconds to draw it
  if (st.includes("Scoring Board")) await p.locator(layer).first().waitFor({ timeout: 5000 }).catch(() => {});
  if (!(await p.locator(layer).count())) {
    await openTab("Research Board");
    return null;
  }
  const n = await p.locator("[data-extension-tile]").first().getAttribute("data-extension-tile");
  return { target: p.locator(layer).first(), why: "the extension's advanced tile " + n };
}

// the clickables as ship action spaces, <ship>-<space> (null for any other): a space's click layer sits in its
// .action-space, the three of a ship in order, the ships in the game's order
async function shipSpacesOffered(g) {
  return clickables().evaluateAll(
    (els, order) =>
      els.map((e) => {
        const space = e.closest(".action-space");
        const ship = space?.closest(".ship");
        if (!space || !ship) return null;
        const shipIndex = [...ship.parentElement.children].filter((c) => c.classList.contains("ship")).indexOf(ship);
        return order[shipIndex] + "-" + ([...ship.querySelectorAll(".action-space")].indexOf(space) + 1);
      }),
    (g.boardState.ships ?? []).map((ship) => ship.id)
  );
}

// WALK_PREFER=institute: an upgrade on the way to the institute aims at the player's trading station (to the institute), else
// its mine (to a trading station). WALK_EXPECT_DARKANIANS_GAIN: once the Darkanians' institute stands, a mine aims at a hex
// in a new sector for them that they can pay. With the reason; null to aim as usual
async function aimForInstitute(g) {
  const ids = await clickables().evaluateAll((els) => els.map((e) => e.getAttribute("data-hex-id")));
  if (preferInstitute && chosen === "Upgrade" && !instituteStands(g)) {
    const stations = new Set(ownBuildings(g, TRADING_STATION).map((h) => h.id));
    const mines = new Set(ownBuildings(g, MINE).map((h) => h.id));
    const station = ids.findIndex((id) => id !== null && stations.has(id));
    const mine = ids.findIndex((id) => id !== null && mines.has(id));
    const index = station >= 0 ? station : mine;
    if (index >= 0) return { index, why: (station >= 0 ? "own trading station " : "own mine ") + ids[index] };
  }
  if (expectDarkaniansGain && own(g).raceId === DARKANIANS && instituteStands(g) && /colonize/i.test(chosen ?? "")) {
    const payable = payableNewSectorHexes(g);
    const index = ids.findIndex((id) => id !== null && payable.includes(id));
    if (index >= 0) return { index, why: "a new sector for the Darkanians' institute, " + ids[index] };
  }
  return null;
}

// WALK_START_HEXES and WALK_PREFER: which of the clickables to aim at, read by the hex id the clickable shape of a hex
// carries, with the reason; null to click as usual
async function aim(g, inRounds) {
  // WALK_PREFER=institute and WALK_EXPECT_DARKANIANS_GAIN aim on their own, beside the ring's lines below, which stay as they are
  if (inRounds && (preferInstitute || expectDarkaniansGain) && !afterBoosterAction && !afterRaceAction) {
    const aimed = await aimForInstitute(g);
    if (aimed) return aimed;
  }
  if (!startHexes.length && !preferNewPlanets && !preferShips && !preferShipActions && !preferShipPieces && !preferRing && wantedBooster === null && !afterBoosterAction && !afterRaceAction) return null;
  if (wantedBooster !== null) {
    // WALK_BOOSTER: a booster on offer is known by the picture beside its clickable layer
    const boosters = await clickables().evaluateAll((els) =>
      els.map((e) => e.parentElement?.querySelector('img[src*="/RoundBoosters/"]')?.getAttribute("src")?.match(/\/RoundBoosters\/(\w+)\.webp/)?.[1] ?? null)
    );
    const index = boosters.indexOf(BOOSTER_PICTURES[wantedBooster]);
    if (index >= 0) return { index, why: "booster " + wantedBooster };
  }
  if (inRounds && afterBoosterAction) {
    // the move the booster's action owes: the first hex offered that needs no Q.I.C. in the game read from the API, else
    // the first offered
    const ids = await clickables().evaluateAll((els) => els.map((e) => e.getAttribute("data-hex-id")));
    const offered = (g.activePlayer?.availableActions ?? []).flatMap((a) => a.interactionState?.clickableHexes ?? []);
    const free = ids.findIndex((id) => id !== null && offered.some((h) => h.id === id && h.requiredQics === 0));
    const index = free >= 0 ? free : ids.findIndex((id) => id !== null);
    if (index >= 0) return { index, why: "the booster's move on " + ids[index] + (free >= 0 ? " (no Q.I.C.)" : " (the first offered)") };
  }
  if (inRounds && afterRaceAction) {
    // the move the race action owes: for the Gleens' exploration a ship only the action's 2 bring in reach (one the plain
    // "Explore" did not offer), else the first ship offered; for another move (the Space Giants' mine) the first hex offered
    const ids = await clickables().evaluateAll((els) => els.map((e) => e.getAttribute("data-hex-id")));
    const first = ids.findIndex((id) => id !== null);
    if (/explore/i.test(chosen ?? "")) {
      const ships = new Set(g.boardState.map.sectors.flatMap((sector) => sector.hexes).filter((h) => h.spaceship !== undefined && h.spaceship !== null).map((h) => h.id));
      const beyond = ids.findIndex((id) => id !== null && ships.has(id) && !shipsInUsualRange.includes(id));
      const ship = ids.findIndex((id) => id !== null && ships.has(id));
      const index = beyond >= 0 ? beyond : ship >= 0 ? ship : first;
      if (index >= 0) return { index, why: "the Gleens' exploration of " + ids[index] + (beyond >= 0 ? " (beyond the usual range)" : " (the first offered)") };
    } else if (first >= 0) return { index: first, why: "the race action's owed move on " + ids[first] + " (the first offered)" };
  }
  if (inRounds && preferShipActions && isShipAction(chosen)) {
    const spaces = await shipSpacesOffered(g);
    const wanted = shipSpaces.find((s) => spaces.includes(s));
    const index = wanted ? spaces.indexOf(wanted) : spaces.findIndex((s) => s !== null);
    return index >= 0 ? { index, why: "ship action " + spaces[index] + (wanted ? "" : " (the first offered)") } : null;
  }
  const ids = await clickables().evaluateAll((els) => els.map((e) => e.getAttribute("data-hex-id")));
  if (!inRounds) {
    // a starting hex already built on is not offered again, so the first one offered is the next in order
    const next = startHexes.find((h) => ids.includes(h));
    return next ? { index: ids.indexOf(next), why: "starting hex " + next } : null;
  }
  const hexes = g.boardState.map.sectors.flatMap((sector) => sector.hexes);
  if (preferShips && isExplore(chosen)) {
    const ships = new Map(hexes.filter((h) => h.spaceship !== undefined && h.spaceship !== null).map((h) => [h.id, h.spaceship]));
    // WALK_PREFER=ship-pieces with WALK_SHIP_TILE: the ship holding that tile first, so that it can be taken
    const tileShip = preferShipPieces && shipTile !== null ? g.boardState.ships?.find((s) => s.techTiles?.type === shipTile)?.id : undefined;
    const wanted = tileShip === undefined ? -1 : ids.findIndex((id) => id !== null && ships.get(id) === tileShip);
    const index = wanted >= 0 ? wanted : ids.findIndex((id) => id !== null && ships.has(id));
    return index >= 0 ? { index, why: "ship " + ids[index] + (wanted >= 0 ? " (it holds tile " + shipTile + ")" : "") } : null;
  }
  if (preferRing && isRingAction(chosen)) {
    const index = ids.findIndex((id) => id !== null);
    return index >= 0 ? { index, why: "the power ring on " + ids[index] + " (the first offered)" } : null;
  }
  if (preferRing && chosen === "Upgrade" && !instituteStands(g)) {
    // on the way to the institute: the trading station first (to the institute), else the mine (to a trading station)
    const stations = new Set(ownBuildings(g, TRADING_STATION).map((h) => h.id));
    const mines = new Set(ownBuildings(g, MINE).map((h) => h.id));
    const station = ids.findIndex((id) => id !== null && stations.has(id));
    const mine = ids.findIndex((id) => id !== null && mines.has(id));
    const index = station >= 0 ? station : mine;
    if (index >= 0) return { index, why: (station >= 0 ? "own trading station " : "own mine ") + ids[index] };
  }
  if (preferShipPieces && chosen === "Upgrade") {
    // a trading station first: its upgrade to a research lab takes a ship's tile
    const stations = new Set(hexes.filter((h) => h.building?.username === own(g).username && h.building.type === TRADING_STATION).map((h) => h.id));
    const station = ids.findIndex((id) => id !== null && stations.has(id));
    const index = station >= 0 ? station : ids.findIndex((id) => id !== null);
    return index >= 0 ? { index, why: (station >= 0 ? "own trading station " : "first building offered ") + ids[index] } : null;
  }
  if (!preferNewPlanets || !/colonize/i.test(chosen ?? "")) return null;
  const types = new Map(hexes.map((h) => [h.id, h.planetType]));
  for (const type of NEW_PLANETS) {
    const index = ids.findIndex((id) => id !== null && types.get(id) === type);
    if (index >= 0) return { index, why: (type === NEW_PLANETS[0] ? "asteroids " : "protoplanet ") + ids[index] };
  }
  return null;
}

// the player's mines on asteroids and on protoplanets, read from the game: what WALK_PREFER=new-planets aimed at. It counts
// the buildings that are still mines, so over a whole game its numbers are a lower bound: a mine upgraded later is not counted
async function newPlanetMines() {
  const g = await game();
  const username = g.players.find((pl) => pl.id === me).username;
  const mines = g.boardState.map.sectors
    .flatMap((sector) => sector.hexes)
    .filter((h) => h.building?.username === username && h.building.type === MINE);
  const [asteroids, protoplanets] = NEW_PLANETS.map((type) => mines.filter((h) => h.planetType === type).length);
  return { asteroids, protoplanets };
}

// The research board of a Lost Fleet game, on its tab. A tab is clicked by a dispatched event: a dialog of the game may
// lie over the tabs at the end of the walk, and the check does not depend on it
const openTab = (label) => p.locator("button.tab", { hasText: new RegExp("^\\s*" + label + "\\s*$") }).dispatchEvent("click");
// the Automa's tiles the page shows (their ship, side and power tokens) and its visible colonization overlays
const researchBoardOnPage = () =>
  p.evaluate(() => {
    const visible = (e) => e.getClientRects().length > 0;
    const tiles = [...document.querySelectorAll("[data-automa-ship-tile]")].filter(visible).map((t) => ({
      ship: Number(t.getAttribute("data-automa-ship-tile")),
      side: t.getAttribute("data-side"),
      marks: t.querySelectorAll("[data-automa-ship-mark]").length,
    }));
    return { tiles, overlays: [...document.querySelectorAll("[data-colonization-overlay]")].filter(visible).length };
  });
const automaTilesOf = (g) => g.boardState.researchBoard.automaShipTiles ?? [];

// When the rounds begin: three tiles, as many action side up as the API has (one, the setup's), one overlay. The page
// may still be catching up with the game, so it gets a few seconds
async function checkResearchBoardAtStart() {
  await openTab("Research Board");
  let want = null, page = null;
  const ok = await until(async () => {
    want = automaTilesOf(await game()).filter((t) => t.actionSide).length;
    page = await researchBoardOnPage();
    return page.tiles.length === 3 && page.tiles.filter((t) => t.side === "actions").length === want && page.overlays === 1;
  }, 10000);
  await p.screenshot({ path: W + "/solo-research-board-start.png" });
  await openTab("Map");
  const seen = "tiles " + JSON.stringify(page.tiles) + ", " + page.overlays + " overlays";
  if (!ok) logs.push("ERROR the research board when the rounds begin: " + seen + "; expected 3 tiles, " + want + " action side up, 1 overlay");
  else logs.push("   research board when the rounds begin: " + seen);
}

// At the end of the walk, where a tile the Automa turned and its power tokens can be seen: the page against the API, tile
// by tile (side and number of tokens). Answers the API's numbers as the line to print
async function checkAutomaTilesAtEnd() {
  await openTab("Research Board");
  let tiles = [], page = null;
  const same = await until(async () => {
    tiles = automaTilesOf(await game());
    page = await researchBoardOnPage();
    return (
      page.tiles.length === tiles.length &&
      tiles.every((t) => {
        const shown = page.tiles.find((s) => s.ship === t.ship);
        return shown && (shown.side === "actions") === t.actionSide && shown.marks === (t.marked?.length ?? 0);
      })
    );
  }, 15000);
  await p.screenshot({ path: W + "/solo-research-board-end.png" });
  await openTab("Map");
  if (!same) logs.push("ERROR the Automa's tiles on the page " + JSON.stringify(page.tiles) + " are not the API's " + JSON.stringify(tiles));
  else logs.push("   the Automa's tiles at the end: " + JSON.stringify(tiles));
  const marked = tiles.reduce((sum, t) => sum + (t.marked?.length ?? 0), 0);
  return tiles.filter((t) => t.actionSide).length + " action side up, " + marked + " spaces marked";
}

// When the rounds begin, on the tab "Ships": as many stacks of tech tiles and federation tokens as the API lists (an
// emptied stack is not drawn, so a stack counts while tiles remain). The page gets a few seconds to catch up
async function checkShipsAtStart() {
  await openTab("Ships");
  let want = null, page = null;
  const ok = await until(async () => {
    const ships = (await game()).boardState.ships ?? [];
    want = { stacks: ships.filter((s) => s.techTiles?.remaining > 0).length, tokens: ships.filter((s) => s.federationToken != null).length };
    page = await p.evaluate(() => ({
      stacks: document.querySelectorAll("[data-ship-tech-tile]").length,
      tokens: document.querySelectorAll("[data-ship-federation-token]").length,
    }));
    return page.stacks === want.stacks && page.tokens === want.tokens;
  }, 10000);
  await p.screenshot({ path: W + "/solo-ships-start.png" });
  await openTab("Map");
  if (!ok) logs.push("ERROR the Ships view when the rounds begin: " + JSON.stringify(page) + "; the API lists " + JSON.stringify(want));
  else logs.push("   Ships view when the rounds begin: " + JSON.stringify(page));
}

// The Economy tile's side, the player's Economy level and the VP of its income, and whether the extension's tile is still
// there, read from the game: the line a Lost Fleet game prints at the end
async function boards() {
  const g = await game();
  const st = own(g).state;
  const side = ["power", "vp"][g.boardState.researchBoard.economyTile] ?? "none";
  const tile = g.boardState.extension?.advancedTile !== undefined ? "there" : "taken";
  return "economy tile " + side + ", Economy level " + st.researchAdvancements.economy + ", income " + (st.income.points ?? 0) + " VP, extension tile " + tile;
}

// the player's ship tiles (9 to 11) and ship tokens (43 to 50), read from the game
async function shipPiecesTaken() {
  const st = own(await game()).state;
  const tiles = st.technologyTiles.filter((t) => t.id >= 9 && t.id <= 11).length;
  const tokens = st.federationTokens.filter((t) => t.id >= 43 && t.id <= 50).length;
  return { tiles, tokens };
}

// the ships the Automa has a shuttle on, read from the game: 1 is the one of the setup
async function automaShips() {
  const g = await game();
  return (g.boardState.ships ?? []).filter((ship) => ship.shuttles.some((s) => s.playerId === AUTOMA)).length;
}

// the player's shuttles on the ships, read from the game: what WALK_PREFER=ships aimed at
async function shuttlesOnShips() {
  const g = await game();
  return (g.boardState.ships ?? []).flatMap((ship) => ship.shuttles).filter((s) => s.playerId === me).length;
}

// After the move the booster GaiaProjectActionGainPower owes: the hex it aimed at is a Gaia planet holding the player's
// Gaiaformer (the view keeps the planet type Transdim and marks it wasGaiaformed), and the player's power tokens in the
// Gaia area are what they were before the action (an ERROR line otherwise).
// k is the kind of the move that followed the action: the owed one is a click on a hex
async function checkBoosterGaiaProject(k) {
  const g = await game();
  const pl = own(g);
  if (pl.state.roundBooster?.id !== GAIA_PROJECT_BOOSTER) return;
  if (k !== "click") return logs.push("ERROR the booster's Gaia project: the next move was a " + k + ", not the hex it owes");
  const hex = g.boardState.map.sectors.flatMap((sector) => sector.hexes).find((h) => h.id === boosterHex);
  const gaiaArea = pl.state.resources.power.gaiaArea;
  const seen = "hex " + boosterHex + " planet " + hex?.planetType + (hex?.wasGaiaformed ? " turned Gaia" : "") + ", building " + JSON.stringify(hex?.building ? { type: hex.building.type, username: hex.building.username } : null) + ", Gaia area " + gaiaAreaBefore + " -> " + gaiaArea;
  const ok = hex?.planetType === TRANSDIM && hex.wasGaiaformed && hex.building?.type === GAIAFORMER && hex.building.username === pl.username && gaiaArea === gaiaAreaBefore;
  logs.push(ok ? "   the booster's Gaia project: " + seen : "ERROR the booster's Gaia project: " + seen + "; expected a Gaia planet holding the player's Gaiaformer and the Gaia area unchanged");
}

// After the move the Gleens' action owed (LF p.11): where it explored, against the ships the plain "Explore" offered before;
// then the range bonus is gone and the action space is used in the game read from the API, and the tab "Ships" shows the
// action token on the Gleens' Exploration board (an ERROR line otherwise). For the Space Giants, checkSpaceGiantsMine. k is
// the kind of the move: the owed one is a click on a hex
async function checkRaceActionMove(k) {
  if (own(await game()).raceId === SPACE_GIANTS) return checkSpaceGiantsMine(k);
  if (k !== "click") return logs.push("ERROR the Gleens' action: the next move was a " + k + ", not the hex it owes");
  if (raceMoveExplores) logs.push("race action: explored " + raceHex + " (" + (shipsInUsualRange.includes(raceHex) ? "within" : "beyond") + " the usual range)");
  else logs.push("race action: the owed move on " + raceHex);
  const st = own(await game()).state;
  const seen = "rangeBoost " + JSON.stringify(st.rangeBoost ?? null) + ", raceActionSpace " + JSON.stringify(st.raceActionSpace ?? null);
  if (st.rangeBoost != null || st.raceActionSpace?.isAvailable !== false) logs.push("ERROR after the Gleens' action and its move: " + seen + "; expected no rangeBoost and the space used");
  else logs.push("   after the Gleens' action and its move: " + seen);
  await openTab("Ships");
  const token = '[data-exploration-action] img[src*="ActionToken"]';
  const shown = await until(async () => (await p.locator(token).count()) > 0, 10000);
  await p.screenshot({ path: W + "/solo-race-action-used.png" });
  await openTab("Map");
  if (!shown) logs.push("ERROR the tab Ships shows no action token on the Gleens' Exploration board after the action was used");
  else logs.push("   the tab Ships shows the action token on the Gleens' Exploration board");
}

// After the mine the Space Giants' action owed (LF p.11): the player's mine stands on the hex clicked, the 2 free steps are
// gone (no tempTerraformingSteps, or 0), the action space is used, the planet is neither asteroids nor a Gaia planet (a
// Transdim planet turned Gaia included: the free steps have nothing to terraform there), on a standard planet the ore
// dropped by the mine's own ore alone, and the tab "Ships" shows the action token on their Exploration board (an ERROR line
// otherwise). k is the kind of the move: the owed one is a click on a hex
async function checkSpaceGiantsMine(k) {
  if (k !== "click") return logs.push("ERROR the Space Giants' action: the next move was a " + k + ", not the mine it owes");
  const g = await game();
  const pl = own(g);
  const hex = g.boardState.map.sectors.flatMap((sector) => sector.hexes).find((h) => h.id === raceHex);
  logs.push("race action: the Space Giants' mine on " + raceHex + " (planet " + hex?.planetType + ", ore " + raceOresBefore + " -> " + pl.state.resources.ores + ")");
  const misses = [];
  if (!(hex?.building?.type === MINE && hex.building.username === pl.username)) misses.push("the building there is " + JSON.stringify(hex?.building ? { type: hex.building.type, username: hex.building.username } : null) + ", not the player's mine");
  if (pl.state.tempTerraformingSteps) misses.push("tempTerraformingSteps " + JSON.stringify(pl.state.tempTerraformingSteps) + ", not gone");
  if (pl.state.raceActionSpace?.isAvailable !== false) misses.push("raceActionSpace " + JSON.stringify(pl.state.raceActionSpace ?? null) + ", not used");
  if (hex?.planetType === NEW_PLANETS[0] || hex?.planetType === GAIA || (hex?.planetType === TRANSDIM && hex.wasGaiaformed)) misses.push("the planet takes no terraforming (asteroids or a Gaia planet)");
  // A standard planet (types 0-6) takes the Space Giants 2 terraforming steps (LF p.13), both free with the action (LF
  // p.11): the ore drops by the mine's 1 ore alone (RB p.11), unless the player converted between the action and the mine
  const standard = hex?.planetType >= 0 && hex.planetType <= 6;
  const oreDrop = raceOresBefore - pl.state.resources.ores;
  if (standard && !raceConverted && oreDrop !== 1) misses.push("the ore dropped by " + oreDrop + " on a standard planet, not by the mine's 1: a free step was charged");
  if (standard && raceConverted) logs.push("   the ore is not compared: the player converted between the action and the mine");
  if (misses.length) logs.push("ERROR after the Space Giants' action and its mine: " + misses.join("; "));
  else logs.push("   after the Space Giants' action and its mine: the mine stands, no free steps left, the action space used" + (standard && !raceConverted ? ", 1 ore paid" : ""));
  await openTab("Ships");
  const token = '[data-exploration-action="' + SPACE_GIANTS + '"] img[src*="ActionToken"]';
  const shown = await until(async () => (await p.locator(token).count()) > 0, 10000);
  await p.screenshot({ path: W + "/solo-race-action-used.png" });
  await openTab("Map");
  if (!shown) logs.push("ERROR the tab Ships shows no action token on the Space Giants' Exploration board after the action was used");
  else logs.push("   the tab Ships shows the action token on the Space Giants' Exploration board");
}

// After the Moweyds' ring (LF p.13), in the game read from the API: the institute's action space is used, the building on the
// hex clicked has the ring and a power value 2 higher than before the click, and no other building gained a ring; on the
// page, exactly one [data-power-ring="<hex>"] on the map, and the Moweyds' board (their player area, opened by a click on
// their box) shows the action token on [data-institute-action="17"]. Screenshots of the hex and of the board are kept for
// the look. A miss is an ERROR line. k is the kind of the move: the ring is a click on a hex
async function checkRingMove(k) {
  if (k !== "click") return logs.push("ERROR the power ring: the move was a " + k + ", not a click on a hex");
  const g = await game();
  const pl = own(g);
  const hexes = hexesOf(g);
  const building = hexes.find((h) => h.id === ringHex)?.building ?? null;
  const ringed = hexes.filter((h) => h.building?.powerRing).map((h) => h.id);
  const gained = ringed.filter((id) => !ringedBefore.includes(id));
  if (building?.powerRing) ringsPlaced++;
  const rings = hexesOf(g).filter((h) => h.building?.username === pl.username && h.building.powerRing).length;
  logs.push("power ring: on " + ringHex + " (" + (BUILDING_NAMES[ringBefore?.type] ?? JSON.stringify(ringBefore?.type)) + ", power value " + ringBefore?.powerValue + " -> " + building?.powerValue + "), rings " + rings);
  const misses = [];
  if (pl.state.planetaryInstituteActionSpace?.isAvailable !== false) misses.push("planetaryInstituteActionSpace " + JSON.stringify(pl.state.planetaryInstituteActionSpace ?? null) + ", not used");
  if (building?.powerRing !== true) misses.push("the building there has powerRing " + JSON.stringify(building?.powerRing ?? null) + ", not true");
  if (building?.powerValue !== (ringBefore?.powerValue ?? NaN) + 2) misses.push("its power value went " + ringBefore?.powerValue + " -> " + building?.powerValue + ", not up by 2");
  if (JSON.stringify(gained) !== JSON.stringify([ringHex])) misses.push("the buildings that gained a ring are " + JSON.stringify(gained) + ", not only " + ringHex);
  // the map: the ring drawn on its hex (the page gets a few seconds to catch up)
  const onMap = '[data-power-ring="' + ringHex + '"]';
  let drawn = 0;
  await until(async () => (drawn = await p.locator(onMap).count()) === 1, 10000);
  if (drawn !== 1) misses.push("the map holds " + drawn + " " + onMap + ", not 1");
  else {
    // the hex and its neighbours, for the look at the ring under the structure
    const box = await p.locator(onMap).locator("xpath=..").boundingBox().catch(() => null);
    if (box) await p.screenshot({ path: W + "/solo-ring-map.png", clip: { x: Math.max(0, box.x - box.width), y: Math.max(0, box.y - box.height), width: box.width * 3, height: box.height * 3 } });
  }
  await p.screenshot({ path: W + "/solo-ring-page.png" });
  // the Moweyds' board in their player area: the institute's action space with its token
  const name = new RegExp("^\\s*" + pl.username.replace(/[.*+?^${}()|[\]\\]/g, "\\$&") + "\\s*$");
  const playerBox = p.locator(".player-box").filter({ has: p.locator("p", { hasText: name }) }).first();
  await playerBox.click({ timeout: 10000 }).catch((e) => logs.push("ERROR the Moweyds' player box could not be opened after the power ring: " + e.message.split("\n")[0]));
  const space = '[data-institute-action="' + MOWEYDS + '"]';
  const tokenShown = await until(async () => (await p.locator(space + ' img[src*="ActionToken"]').filter({ visible: true }).count()) === 1, 10000);
  const board = p.locator('[data-faction-board="' + MOWEYDS + '"]').locator("xpath=../..");
  if (await board.count()) await board.first().screenshot({ path: W + "/solo-ring-board.png" }).catch(() => {});
  if (!tokenShown) misses.push("the Moweyds' board shows no action token on " + space + " (" + (await p.locator(space).count()) + " such spaces)");
  await playerBox.click({ timeout: 10000 }).catch(() => {});
  await openTab("Map");
  if (misses.length) logs.push("ERROR after the power ring on " + ringHex + ": " + misses.join("; "));
  else logs.push("   after the power ring: the action space used, the ring on " + ringHex + " in the API and on the map, the token on the Moweyds' board");
}

// The Tinkeroids' board on the page: their area opened by a click on their box, the board's own container (the picture
// [data-faction-board] and the pieces drawn over it), a screenshot of the board kept as `shot`, then the area closed again.
// `test` gets the container and answers whether the board is as it should be; it is polled for 10 s at most
async function onTinkeroidsBoard(username, shot, test) {
  const box = playerBox(username);
  let opened = true;
  await box.click({ timeout: 10000 }).catch((e) => {
    opened = false;
    logs.push("ERROR the Tinkeroids' player box could not be opened: " + e.message.split("\n")[0]);
  });
  const board = p.locator('[data-faction-board="' + TINKEROIDS + '"]').locator("xpath=..");
  const ok = opened && (await until(async () => test(board), 10000));
  if (await board.count()) await board.first().locator("xpath=..").screenshot({ path: W + "/" + shot }).catch(() => {});
  // the whole page with the area open: the tiles not yet placed, shown small under the board
  await p.screenshot({ path: W + "/" + shot.replace(/\.png$/, "-page.png") });
  if (opened) await box.click({ timeout: 10000 }).catch(() => {});
  await openTab("Map");
  return ok;
}

// The dialog "Choose a tinkering tile" (LF p.13): the tiles it offers must be the API's pendingDecision.tiles in order; before
// the choice of a round after the first the player holds no tile (the last one left with its round; tested with `in`, never
// by truthiness: tile 0 is a tile like any other). The tile taken: with WALK_PREFER=tinkering the one WALK_TINKERING_FIRST names
// when it is offered, else the first; then Confirm. After it, in the API, the tile is current and gone from tinkeringTiles,
// and the Tinkeroids' board shows it. Every wait is bounded; a miss is an ERROR line
async function chooseTinkeringTile(dlg) {
  const g = await game();
  const round = g.currentRound;
  const st = own(g).state;
  const misses = [];
  // rounds 3 and 6 leave one tile of the group, which is placed for the player: no dialog may open then (the author's call 2)
  if (round === 3 || round === 6) misses.push("a dialog opened in round " + round + ", where the last tile of the group is placed with none");
  if (round > 1 && "currentTinkeringTile" in st) misses.push("before the choice of round " + round + " the player still holds the tile " + tinkeringName(st.currentTinkeringTile));
  const want = g.activePlayer?.pendingDecision?.tiles;
  let offered = [];
  const same = await until(async () => {
    offered = await dlg.locator("button[data-tinkering-tile]").evaluateAll((els) => els.map((e) => Number(e.getAttribute("data-tinkering-tile"))));
    return Array.isArray(want) && JSON.stringify(offered) === JSON.stringify(want);
  }, 10000);
  if (!same) misses.push("the dialog offers " + JSON.stringify(offered) + ", the API's pendingDecision.tiles are " + JSON.stringify(want ?? null));
  const wanted = !preferTinkering ? [] : tinkeringFirst === "mine" ? MINE_TILES : [round <= 3 ? 1 : 4];
  const tile = offered.find((t) => wanted.includes(t)) ?? offered[0];
  // the first tile is the dialog's first button, as "Select a race" takes its first avatar
  const button = tile !== undefined ? dlg.locator('button[data-tinkering-tile="' + tile + '"]') : dlg.locator("button[aria-pressed]").first();
  await button.click({ timeout: 5000 });
  const pressed = await until(async () => (await button.getAttribute("aria-pressed", { timeout: 1000 }).catch(() => null)) === "true", 10000);
  if (!pressed) misses.push("the tile " + JSON.stringify(tile ?? null) + " clicked in the dialog was not pressed (aria-pressed \"true\") within 10 s");
  if (!fs.existsSync(W + "/solo-tinkering-dialog.png")) await p.screenshot({ path: W + "/solo-tinkering-dialog.png" });
  await dlg.getByRole("button", { name: "Confirm" }).click({ timeout: 5000 });
  let after = null;
  const placed = await until(async () => {
    after = own(await game()).state;
    return after.currentTinkeringTile === tile && Array.isArray(after.tinkeringTiles) && !after.tinkeringTiles.includes(tile);
  }, 10000);
  if (!placed) misses.push("after Confirm the API shows currentTinkeringTile " + JSON.stringify(after?.currentTinkeringTile ?? null) + " and tinkeringTiles " + JSON.stringify(after?.tinkeringTiles ?? null) + ", not the tile " + tile + " current and gone from the tiles");
  // the board: the dialog closes first, then the tile drawn over the institute's octagon, inside the board's own container (the
  // dialog's buttons carry data-tinkering-tile too)
  await dlg.waitFor({ state: "hidden", timeout: 10000 }).catch(() => misses.push("the dialog is still open 10 s after Confirm"));
  const selector = 'div.tinkering-tile[data-tinkering-tile="' + tile + '"]';
  const shown = await onTinkeroidsBoard(own(g).username, "solo-tinkering-board.png", async (board) => (await board.locator(selector).filter({ visible: true }).count()) === 1);
  if (!shown) misses.push("the Tinkeroids' board shows no " + selector);
  tinkeringRounds.add(round);
  if (misses.length) logs.push("ERROR the tinkering tile of round " + round + " (" + tinkeringName(tile) + "): " + misses.join("; "));
  else logs.push("tinkering tile: round " + round + " chose " + tinkeringName(tile));
}

// A round whose tile the walk did not see chosen in the dialog, on the player's first turn in it: in rounds 3 and 6 the last
// tile of the group is placed with no dialog (the author's call 2), and the walk logs it from the API; in any other round a
// tile on the board without a dialog is a choice not shown, an ERROR line. A round in its Actions (no decision of the round's
// start pending) with no tile on the board, while its group still holds one, is a tile never chosen nor placed: an ERROR line
function tinkeringPlacedWithoutDialog(g) {
  const round = g.currentRound;
  const st = own(g).state;
  if (tinkeringRounds.has(round) || ROUND_START_DECISIONS.includes(g.activePlayer?.pendingDecision?.type)) return;
  if (!("currentTinkeringTile" in st)) {
    // the group of rounds 1-3 is tiles 0-2, of rounds 4-6 tiles 3-5 (LF art Races/Tinkering)
    const group = (st.tinkeringTiles ?? []).filter((t) => (round <= 3 ? t < 3 : t >= 3));
    if (round >= 1 && group.length) {
      tinkeringRounds.add(round);
      logs.push("ERROR the tinkering tile of round " + round + ": none on the board in the Actions, while its group still holds " + JSON.stringify(group.map(tinkeringName)));
    }
    return;
  }
  tinkeringRounds.add(round);
  const tile = st.currentTinkeringTile;
  if ((round === 3 || round === 6) && !st.tinkeringTiles.includes(tile)) logs.push("tinkering tile: round " + round + " placed " + tinkeringName(tile));
  else logs.push("ERROR the tinkering tile of round " + round + ": " + tinkeringName(tile) + " is on the board with tinkeringTiles " + JSON.stringify(st.tinkeringTiles) + ", and the walk saw no dialog");
}

// After the Tinkeroids' tile action (LF p.13) and, for a mine tile, the mine it owed, in the game read from the API against
// the player read before the action was clicked: the institute's action space is used; a mine tile gave one mine more, the
// tile ChargeFourPower charged 4 power, area I emptied first (RB p.9), OneQic and TwoQic gave 1 and 2 Q.I.C., ThreeKnowledge 3
// knowledge, at most 15 (RB p.10); on the page the action token on the Tinkeroids' [data-institute-action="16"]. A miss is an
// ERROR line. k is the kind of the move checked: a mine tile's mine is a click on a hex
async function checkTinkeringMove(k) {
  const before = tinkeringBefore;
  tinkeringBefore = null;
  const g = await game();
  const pl = own(g);
  const res = pl.state.resources;
  const tile = before?.tile;
  const misses = [];
  const space = pl.state.planetaryInstituteActionSpace;
  if (space?.isAvailable === false) tinkeringUses++;
  else misses.push("planetaryInstituteActionSpace " + JSON.stringify(space ?? null) + ", not used");
  if (MINE_TILES.includes(tile)) {
    if (k !== "click") misses.push("the move after the action was a " + k + ", not the mine it owes");
    const mines = ownMines(g);
    if (mines !== before.mines + 1) misses.push("the player's mines went " + before.mines + " -> " + mines + ", not one more");
  } else if (tile === 1) {
    const fromI = Math.min(4, before.bowl1);
    const fromII = Math.min(4 - fromI, before.bowl2 + fromI);
    const want = [before.bowl1 - fromI, before.bowl2 + fromI - fromII, before.bowl3 + fromII];
    const seen = [res.power.bowl1, res.power.bowl2, res.power.bowl3];
    if (JSON.stringify(seen) !== JSON.stringify(want)) misses.push("power " + JSON.stringify([before.bowl1, before.bowl2, before.bowl3]) + " -> " + JSON.stringify(seen) + ", not " + JSON.stringify(want));
  } else if (tile === 2 || tile === 5) {
    const gain = tile === 2 ? 1 : 2;
    if (res.qic !== before.qic + gain) misses.push("Q.I.C. " + before.qic + " -> " + res.qic + ", not +" + gain);
  } else if (tile === 4) {
    const want = Math.min(15, before.knowledge + 3);
    if (res.knowledge !== want) misses.push("knowledge " + before.knowledge + " -> " + res.knowledge + ", not " + want);
  } else misses.push("no tinkering tile was in play before the action (" + JSON.stringify(tile ?? null) + ")");
  const token = '[data-institute-action="' + TINKEROIDS + '"] img[src*="ActionToken"]';
  const shown = await onTinkeroidsBoard(pl.username, "solo-tinkering-used.png", async () => (await p.locator(token).filter({ visible: true }).count()) === 1);
  if (!shown) misses.push("the Tinkeroids' board shows no action token on [data-institute-action=\"" + TINKEROIDS + "\"]");
  if (misses.length) logs.push("ERROR after the tinkering tile " + tinkeringName(tile) + " in round " + before?.round + ": " + misses.join("; "));
  else logs.push("tinkering: " + tinkeringName(tile) + " used in round " + before.round);
}

// After a mine of the Darkanians in a new sector for them, their institute standing (LF p.13): within 10 s the game's log holds
// the institute's gain for that move (an entry of the player's, later than the game's last action before the click), or else
// the credits the mine left (its 2 credits, RB p.11; none on asteroids, LF p.10) are 2 higher, at most 30. Knowledge is no
// measure: it stops at 15 (RB p.10). A mine not seen on the hex leaves nothing to check; a missing gain is an ERROR line
async function checkDarkaniansGain() {
  const { hex, credits, paid, lastAction } = darkaniansMine;
  // the credits the mine left, 2 higher with the gain (at most 30, RB p.10)
  const want = Math.min(30, credits - paid + 2);
  darkaniansMine = null;
  let g = null, inLog = false, mined = false;
  const seen = await until(async () => {
    g = await game();
    const pl = own(g);
    const building = hexesOf(g).find((h) => h.id === hex)?.building;
    mined = building?.type === MINE && building.username === pl.username;
    inLog = logEntries(g).some((e) => e.player === pl.username && (e.message ?? "").includes(DARKANIANS_GAIN_LOG) && (e.actionId ?? 0) > lastAction);
    return mined && (inLog || pl.state.resources.credits === want);
  }, 10000);
  const now = own(g).state.resources.credits;
  if (!mined) return logs.push("   darkanians institute: no mine of the player on " + hex + " after the move, nothing to check");
  if (!seen) return logs.push('ERROR darkanians institute: no gain on ' + hex + ': the game\'s log holds no "' + DARKANIANS_GAIN_LOG + '" after action ' + lastAction + ", and the credits went " + credits + " -> " + now + ", not " + want + " (" + paid + " paid for the mine, 2 gained)");
  darkaniansGains++;
  logs.push("darkanians institute: +2 credits +1 knowledge on " + hex);
  logs.push("   " + (inLog ? 'seen in the game\'s log ("' + DARKANIANS_GAIN_LOG + '")' : "seen in the credits, " + credits + " -> " + now) + ", gains so far " + darkaniansGains);
}

async function play() {
  let prevSnap = null;
  const limit = FULL ? FULL_MAX_STEPS : STEPS;
  // a race action or a mine tile taken as the last step leaves its move owed: the walk plays and checks that move too, one
  // step more
  // (the guard below still bounds the loop)
  for (let n = 1; done < limit || afterRaceAction || afterTinkeringMine; n++) {
    if (n > 4 * FULL_MAX_STEPS) throw new Error("too many tries: " + n);
    const k = await turn(60000);
    const g = await game();
    if (k === "ended" || g.ended) {
      ended = "ENDED after round " + g.currentRound + ": " + g.players.map((pl) => pl.username + " " + pl.state.points).join(", ");
      logs.push(ended);
      return;
    }
    if (!k) throw new Error("the turn did not come back to the player within 60 s: active " + JSON.stringify(g.activePlayer) + ', status "' + (await status()) + '"');
    const inRounds = g.currentPhase === ROUNDS;
    // the new factions' starting structures, once, on the first read of the game in the rounds, before the player's first move
    if (inRounds && !structuresChecked) {
      structuresChecked = true;
      logs.push(checkStartingStructures(g, startingVPs));
    }
    if (inRounds && !boardChecked && k !== "dialog") {
      boardChecked = true;
      if (lostFleet) {
        await checkResearchBoardAtStart();
        await checkShipsAtStart();
      }
      // the extension and the Economy tile on their tabs (a base game has neither)
      logs.push(await checkBoardPiecesOnPage(p, g, lostFleet));
      // each faction's own pieces in its player area or on its Exploration board: the Gleens', the Lantids', the new factions'
      logs.push(...(await checkFactionsOnPage(p, g, lostFleet)));
      // the tiles' pictures on the tabs Map, Research Board and Scoring Board: loaded, the revised ones in a Lost Fleet game
      logs.push(await checkTilePicturesOnPage(p, g, lostFleet));
      if (wantedBooster !== null) {
        const held = own(g).state.roundBooster?.id ?? null;
        logs.push("   the player's booster when the rounds begin: " + held);
        console.log("walk:solo: booster " + held);
      }
    }
    // the Tinkeroids' tile of a round placed without a dialog (rounds 3 and 6), on the player's first turn in it
    if (inRounds && k !== "dialog" && playsTinkering(g)) tinkeringPlacedWithoutDialog(g);
    prevSnap = await snap();
    logs.push((inRounds ? "step " + (done + 1) : "setup " + (setupMoves + 1)) + " round " + g.currentRound + " [" + k + '] status "' + (await status()) + '"');
    if (k === "dialog") {
      const title = await openDialog();
      const dlg = p.getByRole("dialog", { name: title, exact: true });
      logs.push('   dialog "' + title + '"');
      if (title === "Sort power incomes") {
        const btns = dlg.getByRole("button").filter({ hasNotText: /^\s*(Reset|Confirm)\s*$/ });
        const count = await btns.count();
        for (let j = 0; j < count; j++) {
          await btns.nth(j).click({ timeout: 5000 });
          await p.waitForTimeout(200);
        }
        await dlg.getByRole("button", { name: "Confirm" }).click({ timeout: 5000 });
      } else if (title === "Convert power from Bowl 2") {
        for (let j = 0; j < 20 && (await dlg.locator(".rectangle.active").count()); j++) {
          await dlg.locator(".rectangle.active").last().click();
          await p.waitForTimeout(150);
        }
        await dlg.getByRole("button", { name: "Confirm" }).click();
      } else if (title === "Select a race") {
        if (pickRace !== null) {
          // WALK_PICK: the avatar named as getRaceName names the faction, then its board as the dialog draws it: the new
          // factions have only their original boards (LF p.13)
          const faction = PICKABLE[pickRace];
          await dlg.locator('button[aria-pressed][aria-label="' + faction + '"]').click({ timeout: 5000 });
          let board = null;
          const drawn = await until(async () => {
            board = await dlg
              .locator("[data-race-board]")
              .first()
              // a short timeout: each poll of the bounded wait must not block for Playwright's default 30 s
              .evaluate((e) => ({ src: e.getAttribute("src"), loaded: e.complete && e.naturalWidth > 0 }), undefined, { timeout: 1000 })
              .catch(() => null);
            return !!board?.src?.includes("Boards_original/" + faction + ".webp") && board.loaded;
          }, 10000);
          await p.screenshot({ path: W + "/solo-picked.png" });
          if (drawn) logs.push("picked: " + faction + ", board Boards_original");
          else logs.push('ERROR the dialog "Select a race" draws ' + JSON.stringify(board) + " for " + faction + ", not its loaded Boards_original/" + faction + ".webp");
          // the terraforming board in the dialog (LF p.8: factions are chosen with it in view): seven spaces, the API's row in
          // order. A Lost Fleet game the walk created always has a row, so its absence is a miss too
          const row = (await game()).boardState?.terraformingRow;
          let spaces = null;
          const rowShown = await until(async () => {
            spaces = await dlg
              .locator("[data-terraforming-board]")
              .evaluateAll((els) => els.map((e) => [...e.querySelectorAll("[data-terraforming-space]")].map((s) => Number(s.getAttribute("data-planet-type")))));
            return Array.isArray(row) && row.length === 7 && spaces.length === 1 && JSON.stringify(spaces[0]) === JSON.stringify(row);
          }, 10000);
          if (rowShown) logs.push("terraforming board: 7 spaces checked");
          else logs.push('ERROR the dialog "Select a race" shows the terraforming boards ' + JSON.stringify(spaces) + "; the API's row is " + JSON.stringify(row));
          pickedNow = true;
        } else await dlg.locator("button[aria-pressed]").first().click();
        await dlg.getByRole("button", { name: "Confirm" }).click();
      } else if (title === "Choose a tinkering tile") {
        // the Tinkeroids' tile of the round (LF p.13), checked against the API before and after Confirm
        await chooseTinkeringTile(dlg);
      } else if (title === "Conversions" && xenosBefore) {
        // WALK_PREFER=xenos-power: 1 ore into a power token in area III, once, then Confirm; the exchange is a free action,
        // not a step, so the turn is played after it as usual
        const before = xenosBefore;
        xenosBefore = null;
        const exchange = dlg.locator('[data-conversion="xenos-power"]').first();
        if (!(await exchange.count()) || (await exchange.isDisabled())) {
          logs.push("ERROR the Xenos' exchange: the Conversions dialog has no enabled [data-conversion=\"xenos-power\"] with " + before.ores + " ore");
          await dlg.getByRole("button", { name: "Cancel" }).click({ timeout: 5000 }).catch(() => {});
        } else {
          await exchange.click({ timeout: 5000 });
          await p.waitForTimeout(200);
          await dlg.getByRole("button", { name: "Confirm" }).click({ timeout: 5000 });
          await until(async () => (await snap()) !== prevSnap, 20000);
          const res = own(await game()).state.resources;
          const seen = "ore " + before.ores + " -> " + res.ores + ", power in area III " + before.bowl3 + " -> " + res.power.bowl3;
          if (res.ores === before.ores - 1 && res.power.bowl3 === before.bowl3 + 1) {
            xenosExchanges++;
            logs.push("   the Xenos' exchange: " + seen + ", exchanges so far " + xenosExchanges);
            guard = 0;
            noProg = 0;
          } else {
            logs.push("ERROR the Xenos' exchange: " + seen + "; expected 1 ore less and 1 power token more in area III");
            // a dialog left open by a refused exchange is closed, so that the turn goes on
            if (await dlg.filter({ visible: true }).count()) await dlg.getByRole("button", { name: "Cancel" }).click({ timeout: 5000 }).catch(() => {});
          }
        }
        chosen = null;
        prevSnap = null;
        continue;
      } else {
        const pass = dlg.getByRole("button", { name: "Pass", exact: true });
        if (await pass.count()) await pass.click();
        else await dlg.getByRole("button", { name: "Cancel" }).click();
      }
    } else if (k === "actions") {
      await actionsBtn().click();
      const sheet = p.getByRole("dialog", { name: "Actions" });
      await sheet.waitFor({ timeout: 5000 });
      const items = sheet.locator("li button");
      const texts = (await items.allInnerTexts()).map((s) => s.trim());
      logs.push("   available actions: " + JSON.stringify(texts));
      let idx = -1;
      // WALK_PREFER=ships: exploring comes before every other action, in a full game too unless the player passes now;
      // WALK_PREFER=ship-actions puts a ship's action before it, and right after one the move it owes before anything
      // after the Gleens' action with WALK_PREFER=ships, the owed exploration first
      const owedExplore = afterRaceAction && preferShips ? texts.findIndex((t) => isOwed(t) && /explore/i.test(t)) : -1;
      const owed = owedExplore >= 0 ? owedExplore : afterShipAction || afterBoosterAction || afterRaceAction || afterTinkeringMine ? texts.findIndex((t) => isOwed(t)) : -1;
      // WALK_PREFER=tinkering: the Tinkeroids' tile action before every other preference
      const tinkeringAction = preferTinkering && inRounds ? texts.findIndex((t) => isTinkeringAction(t) && !excluded.has(t) && !avoid.has(t)) : -1;
      // WALK_PREFER=ring: once the institute stands, its power ring before every other preference; until then an upgrade the
      // player can pay, on the way to the institute
      const ringAction = preferRing && inRounds && instituteStands(g) ? texts.findIndex((t) => isRingAction(t) && !excluded.has(t) && !avoid.has(t)) : -1;
      const ringUpgrade = preferRing && inRounds && !instituteStands(g) && ringUpgradePayable(g) ? texts.findIndex((t) => t === "Upgrade" && !excluded.has(t) && !avoid.has(t)) : -1;
      // WALK_PREFER=institute: until the institute stands, an upgrade the player can pay, on the way to it
      const instituteUpgrade = preferInstitute && inRounds && !instituteStands(g) && instituteUpgradePayable(g) ? texts.findIndex((t) => t === "Upgrade" && !excluded.has(t) && !avoid.has(t)) : -1;
      // WALK_EXPECT_DARKANIANS_GAIN: once the Darkanians' institute stands, a mine they can pay in a new sector before the other
      // preferences; a "Colonize" refused earlier is chosen again then, its payment checked first
      const darkaniansColonize = expectDarkaniansGain && inRounds && own(g).raceId === DARKANIANS && instituteStands(g) && payableNewSectorHexes(g).length ? texts.findIndex((t) => t === "Colonize" && !excluded.has(t)) : -1;
      // WALK_PREFER=race-action: the Gleens' or the Space Giants' special action before every other preference
      const raceAction = preferRaceAction ? texts.findIndex((t) => isRaceAction(t) && !excluded.has(t) && !avoid.has(t)) : -1;
      // WALK_PREFER=booster-action: the booster's action before every other preference
      const boosterAction = preferBoosterAction ? texts.findIndex((t) => isBoosterAction(t) && !excluded.has(t) && !avoid.has(t)) : -1;
      const shipAction = texts.findIndex((t) => isShipAction(t) && !excluded.has(t) && !avoid.has(t));
      const explore = texts.findIndex((t) => isExplore(t) && !excluded.has(t) && !avoid.has(t));
      // WALK_PREFER=ship-pieces: an upgrade (to a research lab in the end) while a ship's tile is in reach
      const upgrade = preferShipPieces && shipTileInReach(g) ? texts.findIndex((t) => t === "Upgrade" && !excluded.has(t) && !avoid.has(t)) : -1;
      // a given mine is built when the server offers a planet for it, else given up
      const giveUp = texts.findIndex((t) => isGiveUp(t));
      givenMineDue = giveUp >= 0;
      minesBefore = ownMines(g);
      // WALK_PREFER=xenos-power: once a round, on the player's first turn with ore and nothing owed, the conversions first
      const conversions = texts.findIndex((t) => t === "Conversions");
      const ores = own(g).state.resources.ores;
      xenosBefore = null;
      const xenosTurn = preferXenosPower && inRounds && xenosRound !== g.currentRound && ores > 0 && conversions >= 0 && giveUp < 0 && owed < 0;
      if (xenosTurn) {
        idx = conversions;
        xenosRound = g.currentRound;
        xenosBefore = { ores, bowl3: own(g).state.resources.power.bowl3 };
      } else if (giveUp >= 0) {
        const build = texts.findIndex((t) => /colonize/i.test(t) && !excluded.has(t) && !avoid.has(t));
        idx = build >= 0 ? build : giveUp;
      } else if (owed >= 0) {
        idx = owed;
      } else if (tinkeringAction >= 0 && !(FULL && forcePass === g.currentRound)) {
        idx = tinkeringAction;
        // the player before the click, which the check after the action compares with
        const st = own(g).state;
        const res = st.resources;
        tinkeringBefore = { round: g.currentRound, tile: st.currentTinkeringTile, mines: ownMines(g), bowl1: res.power.bowl1, bowl2: res.power.bowl2, bowl3: res.power.bowl3, qic: res.qic, knowledge: res.knowledge };
        if (FULL) moves[g.currentRound] = (moves[g.currentRound] ?? 0) + 1;
      } else if (ringAction >= 0 && !(FULL && forcePass === g.currentRound)) {
        idx = ringAction;
        if (FULL) moves[g.currentRound] = (moves[g.currentRound] ?? 0) + 1;
      } else if (ringUpgrade >= 0 && !(FULL && forcePass === g.currentRound)) {
        idx = ringUpgrade;
        if (FULL) moves[g.currentRound] = (moves[g.currentRound] ?? 0) + 1;
      } else if (instituteUpgrade >= 0 && !(FULL && forcePass === g.currentRound)) {
        idx = instituteUpgrade;
        if (FULL) moves[g.currentRound] = (moves[g.currentRound] ?? 0) + 1;
      } else if (darkaniansColonize >= 0 && !(FULL && forcePass === g.currentRound)) {
        idx = darkaniansColonize;
        if (FULL) moves[g.currentRound] = (moves[g.currentRound] ?? 0) + 1;
      } else if (raceAction >= 0 && !(FULL && forcePass === g.currentRound)) {
        idx = raceAction;
        raceOresBefore = own(g).state.resources.ores;
        raceConverted = false;
        // the ships in the usual range: the hexes the plain "Explore" offers now (none when it is not offered)
        shipsInUsualRange = (g.activePlayer?.availableActions ?? [])
          .filter((a) => a.description === "Explore")
          .flatMap((a) => a.interactionState?.clickableHexes ?? [])
          .map((h) => h.id);
        logs.push("   ships in the usual range: " + JSON.stringify(shipsInUsualRange));
        if (FULL) moves[g.currentRound] = (moves[g.currentRound] ?? 0) + 1;
      } else if (boosterAction >= 0 && !(FULL && forcePass === g.currentRound)) {
        idx = boosterAction;
        gaiaAreaBefore = own(g).state.resources.power.gaiaArea;
        if (FULL) moves[g.currentRound] = (moves[g.currentRound] ?? 0) + 1;
      } else if (preferShipActions && shipAction >= 0 && !(FULL && forcePass === g.currentRound)) {
        idx = shipAction;
        if (FULL) moves[g.currentRound] = (moves[g.currentRound] ?? 0) + 1;
      } else if (preferShips && explore >= 0 && !(FULL && forcePass === g.currentRound)) {
        idx = explore;
        if (FULL) moves[g.currentRound] = (moves[g.currentRound] ?? 0) + 1;
      } else if (upgrade >= 0 && !(FULL && forcePass === g.currentRound)) {
        idx = upgrade;
        if (FULL) moves[g.currentRound] = (moves[g.currentRound] ?? 0) + 1;
      } else if (!FULL) {
        for (const pr of prefer) {
          idx = texts.findIndex((t) => !excluded.has(t) && t.toLowerCase().includes(pr));
          if (idx >= 0) break;
        }
      } else {
        // a terraforming power action or round booster forces a mine, and the game offers no conversion then
        const res = g.players.find((pl) => pl.id === me).state.resources;
        const poor = res.credits < 6 || res.ores < 6;
        if ((moves[g.currentRound] ?? 0) < PER_ROUND && guard < 4 && forcePass !== g.currentRound) {
          const order = [...VARIETY].sort((x, y) => (used[x] ?? 0) - (used[y] ?? 0)).filter((pr) => !(poor && (pr === "power action" || pr === "booster")));
          for (const pr of order) {
            idx = texts.findIndex((t) => !excluded.has(t) && !avoid.has(t) && t.toLowerCase().includes(pr));
            if (idx >= 0) {
              used[pr] = (used[pr] ?? 0) + 1;
              break;
            }
          }
          if (idx >= 0) moves[g.currentRound] = (moves[g.currentRound] ?? 0) + 1;
        }
      }
      if (idx < 0) idx = texts.findIndex((t) => t === "Pass");
      if (idx < 0) idx = 0;
      chosen = texts[idx];
      if (afterRaceAction && chosen === "Conversions") raceConverted = true;
      logs.push("   choosing: " + chosen);
      await items.nth(idx).click();
      await sheet.waitFor({ state: "hidden", timeout: 5000 });
      await p.waitForTimeout(1200);
      if (++guard > (FULL ? 12 : 8)) throw new Error("stuck choosing actions");
      // choosing from the sheet is not a move yet: the move is made on the page that follows
      prevSnap = null;
      continue;
    } else if (k === "click") {
      // WALK_PREFER=extension: the extension's tile, when it is offered, on the tab "Scoring Board"; then WALK_PREFER=ship-pieces:
      // a ship's tile or token on offer, on the tab "Ships"
      const piece = (inRounds && preferExtension ? await extensionTileOnOffer() : null) ?? (inRounds && preferShipPieces ? await shipPieceOnOffer() : null);
      const count = piece ? 1 : await clickables().count();
      if (!count) {
        if (++guard > 8) throw new Error("nothing to click: " + JSON.stringify(await status()));
        await p.waitForTimeout(800);
        prevSnap = null;
        continue;
      }
      lastN = count;
      // the move the booster's action owes: the status bar may still announce a phase of the game while the hexes can be
      // clicked, which hides the confirmation; the page gets a few seconds to ask for the hex first, so that the hex clicked
      // is the one the move takes
      if (inRounds && ((countBoosterActions && afterBoosterAction) || (countRaceActions && afterRaceAction) || afterTinkeringMine) && !piece) await until(async () => (await status()).startsWith("Select "), 10000);
      // aim only on the first attempt: after a refusal the aimed hex would be refused again, so the retries walk the hexes
      const aimed = piece ? { index: 0, why: piece.why } : attempt === 0 ? await aim(g, inRounds) : null;
      const pick = aimed?.index ?? attempt % count;
      if (inRounds && countShipActions && isShipAction(chosen)) clickedSpace = (await shipSpacesOffered(g))[pick] ?? null;
      if (inRounds && countBoosterActions && afterBoosterAction && !piece) boosterHex = await clickables().nth(pick).getAttribute("data-hex-id");
      if (inRounds && countRings && isRingAction(chosen) && !piece) {
        // the building on the hex before the ring, and the hexes already ringed, read from the API
        ringHex = await clickables().nth(pick).getAttribute("data-hex-id");
        const b = hexesOf(g).find((h) => h.id === ringHex)?.building;
        ringBefore = b ? { type: b.type, powerValue: b.powerValue } : null;
        ringedBefore = hexesOf(g).filter((h) => h.building?.powerRing).map((h) => h.id);
      }
      if (inRounds && countRaceActions && afterRaceAction && !piece) {
        raceHex = await clickables().nth(pick).getAttribute("data-hex-id");
        raceMoveExplores = /explore/i.test(chosen ?? "");
      }
      // WALK_EXPECT_DARKANIANS_GAIN: a mine of the Darkanians, their institute standing, in a new sector for them, with the
      // credits and the game's last action before it, which the check after the move compares with
      darkaniansMine = null;
      if (inRounds && expectDarkaniansGain && !piece && /colonize/i.test(chosen ?? "") && own(g).raceId === DARKANIANS && instituteStands(g)) {
        const hex = await clickables().nth(pick).getAttribute("data-hex-id");
        // the mine's credits: 2, none on asteroids (LF p.10)
        const paid = hexesOf(g).find((h) => h.id === hex)?.planetType === NEW_PLANETS[0] ? 0 : 2;
        if (hex && inNewSectorFor(g, hex)) darkaniansMine = { hex, credits: own(g).state.resources.credits, paid, lastAction: lastActionId(g) };
      }
      await (piece ? piece.target : clickables().nth(pick)).click({ force: true });
      await p.waitForTimeout(800);
      logs.push("   clicked #" + pick + " of " + count + (aimed ? " (" + aimed.why + ")" : "") + ' -> "' + (await status()) + '"');
      const conf = primaryBtn().filter({ hasNotText: /^\s*Actions\s*$/ });
      // a choice between commands before the confirmation (what to upgrade to, the satellites' Done)
      const choice = cmdBtns().filter({ hasNotText: /^\s*(cancel|abort|reset)\s*$/i });
      // one block chooses, never both: WALK_PREFER=institute's, unless ship-pieces is preferred too
      const instituteChooses = preferInstitute && !preferShipPieces;
      if (instituteChooses && !(await conf.count()) && (await choice.count())) {
        // WALK_PREFER=institute upgrades to the planetary institute, else to a trading station
        const named = (await choice.allInnerTexts()).map((t) => t.trim().toLowerCase());
        const wanted = ["planetary institute", "trading station"].map((b) => named.findIndex((t) => t.includes(b))).find((i) => i >= 0);
        const c = wanted ?? 0;
        logs.push("   choosing: " + (await choice.nth(c).innerText()).trim());
        await choice.nth(c).click();
        await p.waitForTimeout(800);
      }
      if ((FULL || preferShipPieces || preferRing) && !instituteChooses && !(await conf.count()) && (await choice.count())) {
        // WALK_PREFER=ship-pieces upgrades to a research lab, which takes a ship's tile, else to a trading station;
        // WALK_PREFER=ring to the planetary institute, else to a trading station
        const named = (await choice.allInnerTexts()).map((t) => t.trim().toLowerCase());
        const order = preferShipPieces ? ["research lab", "trading station"] : preferRing ? ["planetary institute", "trading station"] : [];
        const wanted = order.map((b) => named.findIndex((t) => t.includes(b))).find((i) => i >= 0);
        const c = wanted ?? 0;
        logs.push("   choosing: " + (await choice.nth(c).innerText()).trim());
        await choice.nth(c).click();
        await p.waitForTimeout(800);
      }
      if (await conf.count()) {
        logs.push("   pressing primary: " + (await conf.first().innerText()).trim());
        await conf.first().click();
      } else {
        if (++guard > 8) throw new Error("stuck after click");
        prevSnap = null;
        continue;
      }
    } else {
      const texts = (await cmdBtns().allInnerTexts()).map((s) => s.trim());
      logs.push("   commands: " + JSON.stringify(texts));
      let idx = -1;
      for (const pr of prefer) {
        idx = texts.findIndex((t) => t.toLowerCase().includes(pr));
        if (idx >= 0) break;
      }
      if (idx < 0) idx = (await cmdBtns().evaluateAll((els) => els.map((e) => e.hasAttribute("data-primary")))).lastIndexOf(true);
      if (idx < 0) idx = texts.length - 1;
      logs.push("   pressing: " + texts[idx]);
      await cmdBtns().nth(idx).click();
      // "Select" in the setup opens the dialog "Select a race" and makes no move: the dialog is the next step, so the walk
      // waits for it (10 s at most) rather than for a change of the game, which would log a step without progress
      if (!inRounds && /^select$/i.test(texts[idx]) && (await until(async () => !!(await openDialog()), 10000))) {
        if (++guard > 8) throw new Error("stuck opening a dialog");
        prevSnap = null;
        continue;
      }
    }
    await p.waitForTimeout(1500);
    if (/do not have|cannot|not allowed|invalid/i.test(await status())) {
      logs.push('   rejected: "' + (await status()) + '" -> Cancel, try another');
      // a refused Colonize built no mine: nothing for the Darkanians' gain to be checked against (nor after no progress, below)
      darkaniansMine = null;
      const cancel = p.locator("#statusBar button:not([disabled])", { hasText: "Cancel" }).filter({ visible: true });
      if (await cancel.count()) await cancel.first().click();
      await p.waitForTimeout(800);
      if (FULL || ++attempt >= Math.min(lastN, 6)) {
        const abort = p.locator("#statusBar button:not([disabled])", { hasText: "Abort" }).filter({ visible: true });
        if (await abort.count()) await abort.first().click();
        logs.push('   giving up on "' + chosen + '"');
        if (FULL) {
          // a refused move is never chosen again, and the player passes for the rest of the round
          if (chosen) avoid.add(chosen);
          forcePass = g.currentRound;
          if (++noProg >= 5) throw new Error("no progress: " + noProg + ' refused or unchanged steps in a row; status "' + (await status()) + '"');
        } else {
          excluded.add(chosen);
          if (excluded.size > 6) throw new Error("nothing works");
        }
        attempt = 0;
        chosen = null;
        await p.waitForTimeout(800);
      }
      prevSnap = null;
      continue;
    }
    // the move went in when the game changed; the Automa's reply follows before the turn comes back
    const changed = await until(async () => (await snap()) !== prevSnap, 20000);
    if (!changed) {
      logs.push("   no progress (" + (noProg + 1) + " in a row): the game is unchanged");
      darkaniansMine = null;
      if (++noProg >= 5) throw new Error('no progress: the game was unchanged after ' + noProg + ' steps in a row; status "' + (await status()) + '"');
      if (FULL && chosen && chosen !== "Pass") {
        avoid.add(chosen);
        forcePass = g.currentRound;
        logs.push('   stuck move "' + chosen + '": never again, the player passes now');
      }
      attempt = 0;
      excluded.clear();
      chosen = null;
      prevSnap = null;
      continue;
    }
    noProg = 0;
    if (pickedNow) {
      // the first read of the game after the pick, still in the setup: the faction asked for, then the factions' starting
      // values, before any income is paid
      pickedNow = false;
      const after = await game();
      if (own(after).raceId !== pickRace) throw new Error("the player has the faction " + own(after).raceId + " after the pick, not " + pickRace);
      if (after.currentPhase === ROUNDS) throw new Error("the rounds began before the factions were checked after the pick");
      logs.push(checkFactions(after, lostFleet));
    }
    if (givenMineDue) {
      const now = ownMines(await game());
      if (now > minesBefore) givenMines++;
      logs.push("   a given mine was due: " + (now > minesBefore ? "built" : "not built") + ", given mines built so far " + givenMines);
      givenMineDue = false;
    }
    if (inRounds && countShipActions) {
      // the space clicked counts when its ship lists it used now: the Automa never takes a space the player used, and a
      // space it had covered is not offered to the player
      if (isShipAction(chosen) && clickedSpace) {
        const now = await game();
        const [ship, space] = clickedSpace.split("-").map(Number);
        if (now.boardState.ships?.find((s) => s.id === ship)?.usedActions?.includes(space)) shipUses.add(now.currentRound + ":" + clickedSpace);
      }
      clickedSpace = null;
      // the move a space owes is the next one made on the page, whether the page went to it at once (the T F Mars'
      // terraforming step) or the actions sheet offered it ("should upgrade a building"); "End turn" is no owed move
      const followedUp = afterShipAction && k === "click";
      if (followedUp) followUps++;
      afterShipAction = isShipAction(chosen);
      if (afterShipAction || followedUp) logs.push("   ship actions used so far: " + JSON.stringify([...shipUses]) + ", owed moves made " + followUps);
    }
    if (inRounds && countBoosterActions) {
      // the move the booster's action owes is the next one made on the page; with the Gaia project booster the planet must
      // be a Gaia planet at once, holding the player's Gaiaformer, and no power token went to the Gaia area (LF p.14)
      if (afterBoosterAction) await checkBoosterGaiaProject(k);
      afterBoosterAction = false;
      boosterHex = null;
      if (isBoosterAction(chosen)) {
        const booster = own(await game()).state.roundBooster;
        if (booster?.used) {
          boosterUses++;
          afterBoosterAction = true;
        }
        logs.push("   booster " + booster?.id + " " + (booster?.used ? "used" : "NOT seen used") + ", booster actions so far " + boosterUses);
      }
    }
    if (inRounds && countRings) {
      // the institute, once, in the round it was built; then each ring, checked right after its move
      if (instituteRound === null && instituteStands(await game())) {
        instituteRound = g.currentRound;
        logs.push("institute: built in round " + instituteRound);
      }
      if (isRingAction(chosen)) await checkRingMove(k);
      ringHex = null;
      ringBefore = null;
    }
    if (inRounds && countRaceActions) {
      // the move the race action owes is the next one made on the page; after it the bonus or the free steps must be gone (LF p.11)
      if (afterRaceAction) await checkRaceActionMove(k);
      afterRaceAction = false;
      raceHex = null;
      raceMoveExplores = false;
      if (isRaceAction(chosen)) {
        const space = own(await game()).state.raceActionSpace;
        if (space?.isAvailable === false) {
          raceUses++;
          afterRaceAction = true;
        }
        logs.push("   race action " + (space?.isAvailable === false ? "used" : "NOT seen used") + ", race actions so far " + raceUses);
      }
    }
    if (inRounds && countTinkering) {
      // a mine tile's owed mine is the next move made on the page (the first hex offered); the other tiles are checked right
      // after the action, a mine tile after its mine
      if (afterTinkeringMine) await checkTinkeringMove(k);
      afterTinkeringMine = false;
      if (isTinkeringAction(chosen)) {
        const used = own(await game()).state.planetaryInstituteActionSpace?.isAvailable === false;
        if (used && MINE_TILES.includes(tinkeringBefore?.tile)) afterTinkeringMine = true;
        else await checkTinkeringMove(k);
      }
    }
    // WALK_PREFER=institute: the round the institute was built in, once (the ring's lines log it with WALK_PREFER=ring)
    if (inRounds && preferInstitute && !countRings && instituteRound === null && instituteStands(await game())) {
      instituteRound = g.currentRound;
      logs.push("institute: built in round " + instituteRound);
    }
    // WALK_EXPECT_DARKANIANS_GAIN: the institute's gain after a mine in a new sector, the move just made
    if (inRounds && darkaniansMine && k === "click") await checkDarkaniansGain();
    darkaniansMine = null;
    chosen = null;
    attempt = 0;
    guard = 0;
    excluded.clear();
    if (inRounds) done++;
    else setupMoves++;
    await p.screenshot({ path: W + "/solo" + n + ".png" });
  }
}

let newPlanets = null, shuttles = null, automaTiles = null, automaExplored = null, shipPieces = null, boardsLine = null, finalTilesLine = null;
try {
  await create();
  await play();
  // the race action counts when it is seen used, before the move it owes is checked: a walk that stopped in between never
  // checked that move
  if (afterRaceAction) logs.push("ERROR the race action's owed move was never made or checked: the walk stopped right after the action");
  if (afterTinkeringMine) logs.push("ERROR the tinkering tile's owed mine was never made or checked: the walk stopped right after the action");
  // a whole game of the Tinkeroids with their tiles: the tile of every round seen chosen in the dialog or placed (rounds 3, 6)
  if (ended && playsTinkering(await game())) {
    const unseen = [1, 2, 3, 4, 5, 6].filter((r) => !tinkeringRounds.has(r));
    if (unseen.length) logs.push("ERROR the tinkering tiles of rounds " + JSON.stringify(unseen) + " were never seen chosen or placed");
    else logs.push("   tinkering tiles: the tile of each of rounds 1-6 seen chosen or placed");
  }
  // the last step may have been the setup's last move: the rounds then begin after the loop. A walk that never reached them
  // checked no starting structure, which is an error when the game holds a new faction
  if (!structuresChecked) {
    const g = await game();
    if (g.currentPhase === ROUNDS) {
      structuresChecked = true;
      logs.push(checkStartingStructures(g, startingVPs));
    } else {
      const line = "starting structures: not checked, the rounds did not begin";
      logs.push(holdsNewFaction(g) ? "ERROR " + line : line);
    }
  }
  // information only: a miss here never fails the walk
  if (FULL && ended) finalTilesLine = await finalTilesAtEnd().catch((e) => "automa final tiles: not read (" + e.message + ")");
  if (lostFleet) {
    automaTiles = await checkAutomaTilesAtEnd();
    automaExplored = await automaShips();
    boardsLine = await boards();
  }
  if (preferNewPlanets || expectAsteroid) newPlanets = await newPlanetMines();
  if (preferShips || expectShuttle) shuttles = await shuttlesOnShips();
  if (countShipPieces) shipPieces = await shipPiecesTaken();
} catch (e) {
  logs.push("ERROR " + e.stack);
  await p.screenshot({ path: W + "/solo-error-p1.png" });
}
clearTimeout(stop);
logs.push("DONE " + done + " (setup moves " + setupMoves + ")");
await finish(logs, browser);
console.log("walk:solo: " + done + " steps");
if (ended) console.log("walk:solo: " + ended);
if (gameId) console.log("walk:solo: game " + gameId);
if (newPlanets) console.log("walk:solo: new planets: " + newPlanets.asteroids + " asteroid mines, " + newPlanets.protoplanets + " protoplanet mines");
if (shuttles !== null) console.log("walk:solo: ships: " + shuttles + " explored");
if (countShipActions) console.log("walk:solo: ship actions: " + shipUses.size + " used, " + followUps + " with a follow-up move");
if (countBoosterActions) console.log("walk:solo: booster actions: " + boosterUses);
if (countRaceActions) console.log("walk:solo: race actions: " + raceUses);
if (countXenosExchanges) console.log("walk:solo: xenos exchanges: " + xenosExchanges);
if (countTinkering) console.log("walk:solo: tinkering tiles: " + tinkeringUses + " used");
if (countRings) console.log("walk:solo: power rings: " + ringsPlaced + (instituteRound !== null ? ", institute built in round " + instituteRound : ", no institute"));
if (preferInstitute) console.log("walk:solo: institute: " + (instituteRound !== null ? "built in round " + instituteRound : "not built"));
if (expectDarkaniansGain) console.log("walk:solo: darkanians institute gains: " + darkaniansGains);
if (automaTiles !== null) console.log("walk:solo: automa tiles: " + automaTiles);
if (automaExplored !== null) console.log("walk:solo: automa: " + automaExplored + " ships explored");
if (boardsLine !== null) console.log("walk:solo: boards: " + boardsLine);
if (finalTilesLine !== null) console.log("walk:solo: " + finalTilesLine);
if (shipPieces !== null) console.log("walk:solo: ship pieces: " + shipPieces.tiles + " tech tiles, " + shipPieces.tokens + " federation tokens, " + givenMines + " given mines built");
if (process.exitCode) {
  console.error("walk:solo: failed (an ERROR line or a page error above)");
  process.exit(1);
}
// STEPS + 1 when the last step was a race action, whose owed move was played after it
if (FULL ? !ended : done < STEPS) {
  console.error(FULL ? "walk:solo: the game did not end" : "walk:solo: played " + done + " steps, expected at least " + STEPS);
  process.exit(1);
}
if (expectAsteroid && !newPlanets?.asteroids) {
  console.error("walk:solo: WALK_EXPECT_ASTEROID=1, but the player has no mine on asteroids");
  process.exit(1);
}
if (expectShuttle && !shuttles) {
  console.error("walk:solo: WALK_EXPECT_SHUTTLE=1, but the player has no shuttle on a ship");
  process.exit(1);
}
if (expectShipAction && !shipUses.size) {
  console.error("walk:solo: WALK_EXPECT_SHIP_ACTION=1, but the player used no ship's action");
  process.exit(1);
}
if (expectShipFollowUp && !followUps) {
  console.error("walk:solo: WALK_EXPECT_SHIP_FOLLOW_UP=1, but the player made no move a ship's action owed");
  process.exit(1);
}
if (expectBoosterAction && !boosterUses) {
  console.error("walk:solo: WALK_EXPECT_BOOSTER_ACTION=1, but the player used no round booster's action");
  process.exit(1);
}
if (expectRaceAction && !raceUses) {
  console.error("walk:solo: WALK_EXPECT_RACE_ACTION=1, but the player used no race action");
  process.exit(1);
}
if (expectRing && !ringsPlaced) {
  console.error("walk:solo: WALK_EXPECT_RING=1, but the player placed no power ring");
  process.exit(1);
}
if (expectTinkering && !tinkeringUses) {
  console.error("walk:solo: WALK_EXPECT_TINKERING=1, but the player used no tinkering tile's action");
  process.exit(1);
}
if (expectDarkaniansGain && !darkaniansGains) {
  console.error("walk:solo: WALK_EXPECT_DARKANIANS_GAIN=1, but the Darkanians' institute gain was never seen");
  process.exit(1);
}
if (expectXenosExchange && !xenosExchanges) {
  console.error("walk:solo: WALK_EXPECT_XENOS_EXCHANGE=1, but the player made no exchange of ore for power");
  process.exit(1);
}
if (expectShipTile && !shipPieces?.tiles) {
  console.error("walk:solo: WALK_EXPECT_SHIP_TILE=1, but the player took no ship's tech tile");
  process.exit(1);
}
if (expectGivenMine && !givenMines) {
  console.error("walk:solo: WALK_EXPECT_GIVEN_MINE=1, but the player built no given mine");
  process.exit(1);
}
if (expectAutomaExplored !== null && (automaExplored ?? 0) < expectAutomaExplored) {
  console.error("walk:solo: WALK_EXPECT_AUTOMA_EXPLORED=" + expectAutomaExplored + ", but the Automa explored " + (automaExplored ?? 0) + " ships");
  process.exit(1);
}
