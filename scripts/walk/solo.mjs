// The solo browser walk: one player signs in, creates a game against the Automa on the new-game form (Automa faction
// Random, difficulty as preset, factions Random), then plays the setup and STEPS turns of the rounds (8 by default). The
// server plays the Automa's turns itself, so after each move the walk waits until the turn comes back to the player.
// Needs what pnpm walk needs (walk.mjs: the local Supabase, the API on WALK_API_URL, the website on WALK_APP_URL).
// Usage: pnpm walk:solo. WALK_EXPANSION=lost-fleet creates a Lost Fleet game. WALK_FULL=1 plays on until the game is over
// (at most 400 turns) and prints the scores. Its turns are logged live to .walk/solo.log.
import { spawnSync } from "node:child_process";
import fs from "node:fs";
import { fileURLToPath } from "node:url";
import { W, APP, API, chromium, open, finish, api, accessToken, userId, until } from "./common.mjs";

const STEPS = Number(process.env.STEPS ?? 8);
const FULL = process.env.WALK_FULL === "1";
const lostFleet = process.env.WALK_EXPANSION === "lost-fleet";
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
if (!(await answers("http://127.0.0.1:54324/"))) {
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
const status = async () => (await p.locator("#statusBar").innerText().catch(() => "?")).replace(/\s+/g, " ").trim();
const clickables = () => p.locator("polygon.clickable, .interactive-element.clickable").filter({ visible: true });
const DIALOGS = ["Sort power incomes", "Convert power from Bowl 2", "Conversions", "Select a race"];
async function openDialog() {
  for (const t of DIALOGS) if (await p.getByRole("dialog", { name: t, exact: true }).filter({ visible: true }).count()) return t;
  return null;
}
const actionsBtn = () => p.locator("#statusBar button", { hasText: /^\s*Actions\s*$/ }).filter({ visible: true });
const cmdBtns = () => p.locator("#statusBar button:not([disabled])").filter({ visible: true });
const primaryBtn = () => p.locator("#statusBar button[data-primary]:not([disabled])").filter({ visible: true });
async function kind() {
  if (await openDialog()) return "dialog";
  if (await clickables().count()) return "click";
  if (await actionsBtn().count()) return "actions";
  if (await cmdBtns().count()) return "commands";
  return null;
}

let gameId = null, done = 0, setupMoves = 0, ended = null;
const token = accessToken("p1");
const me = userId("p1");
const game = async () => (await api("api/GaiaProject/Game/" + gameId, { token })).json;
// the game as the API shows it, without its timestamps: a move counts only when this changed
const snap = async () => JSON.stringify(await game(), (k, v) => (k === "timestamp" ? undefined : v));

async function create() {
  await p.goto(APP + "/games");
  await p.waitForLoadState("networkidle");
  await p.getByRole("link", { name: "New game" }).click();
  await p.waitForURL(APP + "/new-game");
  await p.waitForLoadState("networkidle");
  await p.getByRole("checkbox", { name: "Play solo against the Automa" }).check();
  await p.getByLabel("Game name").fill(name);
  if (lostFleet) await p.getByRole("radio", { name: "The Lost Fleet" }).click();
  // two groups offer "Random" in a solo game: the Automa's faction and the player's
  await p.getByRole("radiogroup", { name: "Automa faction" }).getByRole("radio", { name: "Random" }).click();
  await p.getByRole("radiogroup", { name: "Factions" }).getByRole("radio", { name: "Random" }).click();
  await p.screenshot({ path: W + "/solo-01-new-game-form.png" });
  await p.getByRole("button", { name: "Launch game" }).click();
  await p.waitForURL(/\/game\/[a-z0-9-]+-[0-9]{6}$/, { timeout: 15000 });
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
  const marked = (await p.getByText("Lost Fleet", { exact: true }).count()) > 0;
  if (marked !== lostFleet) throw new Error(lostFleet ? 'the game page does not show "Lost Fleet"' : 'the page of a base game shows "Lost Fleet"');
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

async function play() {
  let prevSnap = null;
  const limit = FULL ? FULL_MAX_STEPS : STEPS;
  for (let n = 1; done < limit; n++) {
    if (n > 4 * FULL_MAX_STEPS) throw new Error("too many tries: " + n);
    const k = await turn(60000);
    const g = await game();
    if (k === "ended" || g.ended) {
      ended = "ENDED after round " + g.currentRound + ": " + g.players.map((pl) => pl.username + " " + pl.state.points).join(", ");
      logs.push(ended);
      return;
    }
    if (!k) throw new Error("the turn did not come back to the player within 60 s: active " + JSON.stringify(g.activePlayer) + ', status "' + (await status()) + '"');
    prevSnap = await snap();
    const inRounds = g.currentPhase === ROUNDS;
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
        await dlg.locator("button[aria-pressed]").first().click();
        await dlg.getByRole("button", { name: "Confirm" }).click();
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
      if (!FULL) {
        for (const pr of prefer) {
          idx = texts.findIndex((t) => !excluded.has(t) && t.toLowerCase().includes(pr));
          if (idx >= 0) break;
        }
      } else {
        // a terraforming power action or round booster forces a mine, and the game offers no conversion then
        const own = g.players.find((pl) => pl.id === me).state.resources;
        const poor = own.credits < 6 || own.ores < 6;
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
      logs.push("   choosing: " + chosen);
      await items.nth(idx).click();
      await sheet.waitFor({ state: "hidden", timeout: 5000 });
      await p.waitForTimeout(1200);
      if (++guard > (FULL ? 12 : 8)) throw new Error("stuck choosing actions");
      // choosing from the sheet is not a move yet: the move is made on the page that follows
      prevSnap = null;
      continue;
    } else if (k === "click") {
      const count = await clickables().count();
      lastN = count;
      await clickables().nth(attempt % count).click({ force: true });
      await p.waitForTimeout(800);
      logs.push("   clicked #" + (attempt % count) + " of " + count + ' -> "' + (await status()) + '"');
      const conf = primaryBtn().filter({ hasNotText: /^\s*Actions\s*$/ });
      // a choice between commands before the confirmation (what to upgrade to, the satellites' Done)
      const choice = cmdBtns().filter({ hasNotText: /^\s*(cancel|abort|reset)\s*$/i });
      if (FULL && !(await conf.count()) && (await choice.count())) {
        logs.push("   choosing: " + (await choice.first().innerText()).trim());
        await choice.first().click();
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
    }
    await p.waitForTimeout(1500);
    if (/do not have|cannot|not allowed|invalid/i.test(await status())) {
      logs.push('   rejected: "' + (await status()) + '" -> Cancel, try another');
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
    chosen = null;
    attempt = 0;
    guard = 0;
    excluded.clear();
    if (inRounds) done++;
    else setupMoves++;
    await p.screenshot({ path: W + "/solo" + n + ".png" });
  }
}

try {
  await create();
  await play();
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
if (process.exitCode) {
  console.error("walk:solo: failed (an ERROR line or a page error above)");
  process.exit(1);
}
if (FULL ? !ended : done !== STEPS) {
  console.error(FULL ? "walk:solo: the game did not end" : "walk:solo: played " + done + " steps, expected " + STEPS);
  process.exit(1);
}
