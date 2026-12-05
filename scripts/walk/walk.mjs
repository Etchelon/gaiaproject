// The browser walk: sign-in, profile, game creation, the setup phase and STEPS turns of round 1, with two seats (or more).
// Needs the local Supabase, the API on WALK_API_URL (http://localhost:5080 by default) and the website (Frontend/Web) on
// WALK_APP_URL (http://localhost:3000 by default). Usage: pnpm walk (STEPS=12 by default).
// WALK_EXPANSION=lost-fleet creates a Lost Fleet game; WALK_SETUP=<a JSON file holding a setup> creates it by the API with
// that setup (03-create.mjs). WALK_SEATS=<2|3|4> (2 by default; another value exits 2): the game's seats, one browser each
// (p1 to p4, alice, bob, carol and dave); with more than 2 the live-update checks and 13-refused.mjs are not run (they test a
// page against one other page in a two-player game of their own, not the seats).
// WALK_PREFER=artifacts: every round call (06-round.mjs) examines an artifact and explores (the Twilight first) whenever it
// can, before its usual choices, and the walk prints "walk: artifacts: p1 <n>, p2 <m>[, p3 <k>[, p4 <l>]]" after the first one; with
// WALK_EXPECT_ARTIFACT=1 that call fails when no player took one. WALK_START_HEXES=<id,id,...>: the hexes the starting
// structures go on (06-round.mjs). WALK_EXPECT_TINKERING_DIALOG=1: once the API's game shows the tile of round 1 chosen, the first
// round call (06-round.mjs) must already have met the dialog "Choose a tinkering tile" on the Tinkeroids' player's page (LF
// p.13), else it logs an ERROR line and the walk exits 1; the walk prints "walk: tinkering dialog: ..." after that call.
// pnpm walk:full (WALK_FULL=1) rolls back once after those turns, then plays on until the game is over; a short walk rolls
// back once too (09-rollback.mjs), unless its game is still in the setup phase, where the page offers no rollback.
// pnpm walk also runs the live-update checks (06-round.mjs with LIVE=1, then 12-live.mjs); both modes run 13-refused.mjs (the
// page after a move the server refuses); with 2 seats only, both. The walk prints "walk: game <id>" as soon as the game is
// created, so that a walk stopped later still names it, and again at the end.
import { spawnSync } from "node:child_process";
import fs from "node:fs";
import { fileURLToPath } from "node:url";
import { W, APP, API, api, accessToken, gameId, SEATS, TAGS } from "./common.mjs";

const SETUP = 0; // GamePhase.Setup

const STEPS = Number(process.env.STEPS ?? 12);
const FULL = process.env.WALK_FULL === "1";
const PREFER = process.env.WALK_PREFER || null;
if (PREFER !== null && PREFER !== "artifacts") {
  console.error("walk: WALK_PREFER knows the value artifacts only, not " + JSON.stringify(PREFER));
  process.exit(2);
}
// 06-round.mjs checks the artifact only when it plays for artifacts, so the check alone would pass without testing anything
if (process.env.WALK_EXPECT_ARTIFACT === "1" && PREFER !== "artifacts") {
  console.error("walk: WALK_EXPECT_ARTIFACT=1 needs WALK_PREFER=artifacts, or no artifact is ever sought");
  process.exit(2);
}
const PREFS = PREFER === "artifacts" ? "end turn,examine,explore,colonize,research,charge" : "end turn,colonize,research,charge";
// Hard limits, so a walk that goes wrong cannot run or fill the disk for hours: a wall-clock limit for the whole walk
// (WALK_TIMEOUT_MIN), a cap on the turns of a full game, and a cap on screenshots (WALK_MAX_SCREENSHOTS, in common.mjs).
const LIMIT_MIN = Number(process.env.WALK_TIMEOUT_MIN ?? (FULL ? 40 : 12));
const FULL_MAX_STEPS = 400;
const deadline = Date.now() + LIMIT_MIN * 60_000;
const dir = (f) => fileURLToPath(new URL(f, import.meta.url));

async function up(name, url, how) {
  try {
    await fetch(url);
  } catch {
    console.error("walk: " + name + " does not answer at " + url + " (" + how + ")");
    process.exit(2);
  }
}
async function apiOk() {
  try {
    return (await fetch(API + "/api/GaiaProject/AllGames?kind=active")).status === 200;
  } catch {
    return false;
  }
}
await up("Mailpit (local Supabase)", "http://127.0.0.1:55324/", "pnpm supabase:start");
if (!(await apiOk())) {
  console.error("walk: the API does not answer 200 at " + API + " (dotnet run --project Backend/Server --launch-profile Server, or WALK_API_URL)");
  process.exit(2);
}
await up("the website", APP + "/healthz", "pnpm dev in Frontend/Web, or WALK_APP_URL");

fs.rmSync(W, { recursive: true, force: true });
fs.mkdirSync(W, { recursive: true });

// A failed step still names the game once 03-create.mjs has written its id (its board checks run after that), so that the
// game of a walk that stops can be found
function stop() {
  if (fs.existsSync(W + "/game-id.txt")) console.log("walk: game " + gameId());
  process.exit(1);
}
// The game's phase read from the API, within 30 s and within the walk's limit: a read that fails or hangs stops the walk
async function phaseBeforeRollback() {
  let read;
  try {
    read = await api("api/GaiaProject/Game/" + gameId(), { token: accessToken("p1"), timeout: Math.max(1000, Math.min(30_000, deadline - Date.now())) });
  } catch (e) {
    console.error("walk: the game could not be read before the rollback: " + (e?.name === "TimeoutError" ? "no answer in time" : e?.message ?? e));
    stop();
  }
  if (read.status !== 200) {
    console.error("walk: the game could not be read before the rollback: " + JSON.stringify(read));
    stop();
  }
  return read.json.currentPhase;
}
function step(script, args = [], env = {}) {
  const left = deadline - Date.now();
  // SIGTERM, not SIGKILL: Playwright closes its browsers when the script is asked to stop
  const r = spawnSync("node", [dir(script), ...args], {
    encoding: "utf8",
    maxBuffer: 64 * 1024 * 1024,
    env: { ...process.env, ...env },
    timeout: Math.max(1000, left),
    killSignal: "SIGTERM",
  });
  process.stdout.write(r.stdout ?? "");
  process.stderr.write(r.stderr ?? "");
  if (r.error?.code === "ETIMEDOUT" || r.signal) {
    console.error("walk: stopped, the walk ran past its limit of " + LIMIT_MIN + " minutes (in " + script + "); WALK_TIMEOUT_MIN allows more");
    stop();
  }
  if (r.status !== 0) {
    console.error("walk: " + script + " failed (exit " + r.status + ")");
    stop();
  }
  return r.stdout ?? "";
}

const ts = Date.now().toString(36).slice(-6);
const name = "Walk game " + ts;
// each seat's player: walk<n>-<ts>@example.com, named alice, bob, carol or dave and the same ts
const NAMES = { p1: "alice", p2: "bob", p3: "carol", p4: "dave" };
TAGS.forEach((tag, i) => {
  step("01-signin.mjs", [tag, "walk" + (i + 1) + "-" + ts + "@example.com", "x"]);
  step("02-profile.mjs", [tag, NAMES[tag] + ts]);
});
step("03-create.mjs", [...TAGS.slice(1).map((tag) => NAMES[tag] + ts), name]);
console.log("walk: game " + gameId());
step("08-reject.mjs");
const round = step("06-round.mjs", [String(STEPS), "replay", PREFS]);
if (PREFER === "artifacts") {
  const artifacts = round.match(/^artifacts: (.*?)\r?$/m);
  console.log("walk: artifacts: " + (artifacts ? artifacts[1] : "not logged"));
}
if (process.env.WALK_EXPECT_TINKERING_DIALOG === "1") {
  const seen = round.match(/^tinkering dialog: (.*?)\r?$/m);
  console.log("walk: tinkering dialog: " + (seen ? seen[1] : "not logged"));
}
const played = round.match(/^DONE (\d+)$/m);
const n = played ? Number(played[1]) : -1;
console.log("walk: " + n + " steps");
if (n !== STEPS) {
  console.error("walk: played " + n + " steps, expected " + STEPS);
  process.exit(1);
}
if (!FULL) step("06-round.mjs", ["2", "replay-reload", PREFS], { RELOAD: "p1" });
// the live checks and the refused move test one page against one other page, in a two-player game: 2 seats only
if (SEATS > 2) console.log("walk: live checks and the refused move run with 2 seats only");
if (!FULL && SEATS === 2) step("06-round.mjs", ["3", "live", PREFS], { LIVE: "1" });
// each player finds the game in their games list (active games only) and opens it from there
for (const tag of TAGS) step("07-list.mjs", [tag, name]);
if (FULL) {
  // an ended game cannot be rolled back: roll back mid-game, then play until the game is over
  step("09-rollback.mjs");
  const ended = step("06-round.mjs", [String(FULL_MAX_STEPS), "full", PREFS], { FULL: "1" }).match(/^ENDED .*$/m);
  if (!ended) {
    console.error("walk: the game did not end");
    process.exit(1);
  }
  console.log("walk: " + ended[0]);
} else {
  // the page offers a rollback in the rounds only (canRollback in DesktopView.svelte); a short walk with 3 or 4 seats
  // can end its turns still in the setup phase, where there is no button to press. With 2 seats a game still in its
  // setup phase is a fault, and 09-rollback stops the walk on it as before
  if (SEATS > 2 && (await phaseBeforeRollback()) === SETUP) console.log("walk: rollback skipped, the game is still in its setup phase (the page offers it in the rounds only)");
  else step("09-rollback.mjs");
}
step("10-rename.mjs");
if (SEATS === 2) step("13-refused.mjs");
if (!FULL && SEATS === 2) step("12-live.mjs");
step("11-signout.mjs");
console.log("walk: game " + gameId());
