// The game page played on the new website (Frontend/Web, http://localhost:3000) by two browsers,
// through its own workflows, status bar, dialogs and board: a game is created, both players pick their factions in the
// race dialog, place their first structures and take their starting boosters, the first actions of round 1 are played,
// then the creator rolls the game back from the log. Every move must show on the other player's page without a reload,
// and the mover's page must leave "Executing..." by itself. Needs the local Supabase, the API on http://localhost:5080
// and the website running (pnpm dev in Frontend/Web). Usage: node scripts/web-play.mjs (ROUND_MOVES=4 by default);
// EXPANSION=lost-fleet makes the first game a Lost Fleet one.
import fs from "node:fs";
import { fileURLToPath } from "node:url";
import { chromium } from "playwright";

const WEB = process.env.WEB_URL ?? "http://localhost:3000";
const API = process.env.API_BASE_URL ?? "http://localhost:5080";
const MAIL = "http://127.0.0.1:55324";
const ROUND_MOVES = Number(process.env.ROUND_MOVES ?? 4);
const LOST_FLEET = process.env.EXPANSION === "lost-fleet";
// Screenshots of a failure land in .web-smoke/ at the repository root (git-ignored).
const OUT = fileURLToPath(new URL("../.web-smoke", import.meta.url));

let passed = 0;
function check(name, ok, detail = "") {
  if (!ok) throw new Error(`${name} FAILED${detail ? ": " + detail : ""}`);
  passed++;
  console.log("ok " + passed + " - " + name);
}
const log = (...a) => console.log("   " + a.join(" "));

// The sign-in link of the mail, on the website at WEB: Supabase may mail its own default address, so the link is rebuilt
// from the query string that holds the token_hash.
async function signInLink(email, since) {
  for (let i = 0; i < 40; i++) {
    const found = await (await fetch(MAIL + "/api/v1/search?query=" + encodeURIComponent("to:" + email))).json();
    const message = (found.messages ?? []).find((m) => new Date(m.Created) > since);
    if (message) {
      const full = await (await fetch(MAIL + "/api/v1/message/" + message.ID)).json();
      const link = (full.HTML ?? "").match(/href="([^"]*token_hash=[^"]*)"/);
      if (!link) throw new Error("the mail to " + email + " has no link with a token_hash");
      return WEB + "/auth/confirm?" + new URL(link[1].replaceAll("&amp;", "&")).search.slice(1);
    }
    await new Promise((r) => setTimeout(r, 500));
  }
  throw new Error("no mail for " + email);
}

const cookieHeader = (cookies) => cookies.map((c) => c.name + "=" + c.value).join("; ");
const isAuthCookie = (c) => /^sb-.+-auth-token(\.\d+)?$/.test(c.name);

// The session held by the cookie (possibly in chunks .0, .1, ...): its name and the parsed session.
function sessionCookie(cookies) {
  const chunks = cookies.filter(isAuthCookie).sort((a, b) => a.name.localeCompare(b.name, "en", { numeric: true }));
  const name = chunks[0].name.replace(/\.\d+$/, "");
  const raw = chunks.map((c) => c.value).join("");
  return { name, session: JSON.parse(Buffer.from(raw.replace(/^base64-/, ""), "base64url").toString("utf8")) };
}

// The C# API called directly with a user's access token, as scripts/realtime-smoke.mjs does.
async function api(path, token, body) {
  const headers = { Authorization: "Bearer " + token };
  if (body !== undefined) headers["Content-Type"] = "application/json";
  const res = await fetch(API + "/" + path, { method: body === undefined ? "GET" : "POST", headers, body: body === undefined ? undefined : JSON.stringify(body) });
  const text = await res.text();
  let json = text || null;
  try {
    json = text ? JSON.parse(text) : null;
  } catch {} // a plain-text answer (an error body)
  return { status: res.status, json };
}

// Signs a new user in by mail in a context of its own and gives them a username.
async function signUp(browser, prefix) {
  const context = await browser.newContext();
  const page = await context.newPage();
  current = page;
  const email = "web-smoke-" + Date.now().toString(36) + prefix + "@example.com";
  const name = prefix + Date.now().toString(36);
  await page.goto(WEB + "/login");
  await page.waitForLoadState("networkidle");
  const since = new Date(Date.now() - 1000);
  await page.getByLabel("Your email").fill(email);
  await page.getByRole("button", { name: "Send me a sign-in link" }).click();
  await page.getByText("Check your inbox for the sign-in link.").waitFor({ timeout: 10000 });
  await page.goto(await signInLink(email, since));
  await page.waitForURL(WEB + "/profile", { timeout: 10000 });
  await page.waitForLoadState("networkidle");
  await page.getByLabel("Choose your username").fill(name);
  await page.getByRole("button", { name: "Save" }).click();
  await page.getByText("Profile updated!").waitFor({ timeout: 10000 });
  return { context, page, name };
}


async function until(test, ms) {
  const end = Date.now() + ms;
  while (Date.now() < end) {
    if (await test()) return true;
    await new Promise((r) => setTimeout(r, 250));
  }
  return !!(await test());
}

// What the new site shows, found the way the play script will find it: the status bar (#statusBar, once mounted), its
// command buttons (data-primary marks the one to confirm with), the clickable board elements, the dialogs by title.
const status = async (p) => (await p.locator("#statusBar").innerText().catch(() => "?")).replace(/\s+/g, " ").trim();
const statusButtons = (p) => p.locator("#statusBar button").filter({ visible: true });
const primaryButton = (p) => p.locator("#statusBar button[data-primary]").filter({ visible: true });
const clickables = (p) => p.locator("polygon.clickable, .interactive-element.clickable").filter({ visible: true });
const dialog = (p, title) => p.getByRole("dialog", { name: title });
// the boards, the player boxes and the logs as text: any move changes it
const board = async (p) => p.locator(".game-view").innerText().catch(() => "?");

// Holds a page's Realtime sockets so a check can close them under the page (drop) or refuse new ones (blocked). Call it
// before page.goto. Remote calls are counted too: commands are POSTs to /_app/remote/ (moves, performAction, apart:
// the page also POSTs markSeen after a move), query refreshes GETs.
async function watch(p) {
  const w = { open: [], blocked: false, posts: 0, moves: 0, gets: 0, joins: {}, leaves: {} };
  await p.routeWebSocket(/\/realtime\//, (ws) => {
    if (w.blocked) return ws.close();
    const server = ws.connectToServer();
    // Phoenix frames [join_ref, ref, topic, event, payload]: the joins and leaves of each topic are counted
    ws.onMessage((m) => {
      try {
        const [, , topic, event] = JSON.parse(String(m));
        if (event === "phx_join") w.joins[topic] = (w.joins[topic] ?? 0) + 1;
        if (event === "phx_leave") w.leaves[topic] = (w.leaves[topic] ?? 0) + 1;
      } catch {} // binary frames carry broadcasts only
      server.send(m);
    });
    server.onMessage((m) => ws.send(m));
    w.open.push([ws, server]);
  });
  p.on("request", (r) => {
    if (!r.url().includes("/_app/remote/")) return;
    if (r.method() === "POST") {
      w.posts++;
      if (r.url().endsWith("/performAction")) w.moves++;
    }
    else w.gets++;
  });
  w.drop = async () => {
    for (const [ws, server] of w.open.splice(0)) {
      await ws.close().catch(() => {});
      await server.close().catch(() => {});
    }
  };
  return w;
}

const browser = await chromium.launch();
let current = null;
const errors = [];
try {
  const A = await signUp(browser, "alice");
  const B = await signUp(browser, "bob");
  const creator = sessionCookie(await A.context.cookies(WEB)).session;
  const other = sessionCookie(await B.context.cookies(WEB)).session;
  const made = await api("api/GaiaProject/CreateGame", creator.access_token, {
    playerIds: [other.user.id],
    // the players pick their factions in turn order; no auction, no sector rotation
    options: { factionSelectionMode: 1, turnOrderSelectionMode: 0, auction: false, rotateSectorsInSetup: false, mapShape: 1, startingVPs: 10, gameName: "Play smoke " + Date.now().toString(36), ...(LOST_FLEET ? { expansion: 1 } : {}) },
  });
  const gameId = made.json?.id;
  const gameSlug = made.json?.slug;
  if (made.status !== 200 || typeof gameId !== "string" || typeof gameSlug !== "string") throw new Error("CreateGame failed: " + JSON.stringify(made));
  log("game " + gameId);
  const game = async () => (await api("api/GaiaProject/Game/" + gameId, creator.access_token)).json;
  const snap = async () => JSON.stringify(await game(), (k, v) => (k === "timestamp" ? undefined : v));
  const created = await game();
  check(LOST_FLEET ? "the game is a Lost Fleet one (expansion 1)" : "the game is a base game (no expansion)", LOST_FLEET ? created.expansion === 1 : !("expansion" in created), JSON.stringify(created.expansion));

  const P = { [creator.user.id]: A.page, [other.user.id]: B.page };
  const name = new Map([[A.page, A.name], [B.page, B.name]]);
  const W = new Map();
  for (const p of [A.page, B.page]) {
    current = p;
    W.set(p, await watch(p));
    p.on("pageerror", (e) => errors.push(name.get(p) + ": " + e.message));
    await p.goto(WEB + "/game/" + gameSlug);
    await p.waitForLoadState("networkidle");
    await p.locator("#statusBar").waitFor({ timeout: 10000 });
    await p.evaluate(() => (window.__notReloaded = true));
  }
  const activePage = async () => P[(await game()).activePlayer.id];

  // the server renders the move the view starts: the active player's race choice, with its button
  const firstId = (await game()).activePlayer.id;
  const firstContext = firstId === creator.user.id ? A.context : B.context;
  const html = await (await fetch(WEB + "/game/" + gameSlug, { headers: { Cookie: cookieHeader(await firstContext.cookies(WEB)) } })).text();
  check("the server renders the first player's move (its status and its Select button)", /Select your race to play in 1st position/.test(html) && />Select<\/button>/.test(html.replace(/<!--[^>]*-->/g, "")));
  const otherPage = (p) => (p === A.page ? B.page : A.page);

  // After a move: the mover's page leaves "Executing..." by itself, the other page shows the new status, neither reloads.
  async function moved(what, mover, before) {
    const o = otherPage(mover);
    const moverDone = await until(
      async () =>
        !(await status(mover)).includes("Executing") &&
        (await snap()) !== before.snap &&
        ((await status(mover)) !== before.moverStatus || (await board(mover)) !== before.moverBoard),
      10000
    );
    const shown = await until(async () => (await status(o)) !== before.other || (await board(o)) !== before.board, 10000);
    const notReloaded = (await mover.evaluate(() => window.__notReloaded === true)) && (await o.evaluate(() => window.__notReloaded === true));
    check(what + ": handled, the mover's page goes on and the other page shows it without a reload", moverDone && shown && notReloaded,
      JSON.stringify({ moverDone, shown, notReloaded, mover: await status(mover), other: await status(o), otherBefore: before.other }));
  }
  const beforeMove = async (mover) => ({
    snap: await snap(),
    other: await status(otherPage(mover)),
    board: await board(otherPage(mover)),
    moverBoard: await board(mover),
    moverStatus: await status(mover)
  });

  // 1. factions: "Select" opens the race dialog; a race, then Confirm
  const RACES = ["", "Terrans", "Lantids", "Taklons", "Ambas", "Gleens", "Xenos", "Ivits", "HadschHallas", "Bescods", "Firaks", "Geodens", "BalTaks", "Nevlas", "Itars"];
  for (let i = 0; i < 2; i++) {
    const p = await activePage();
    current = p;
    await until(async () => /^Select your race to play in (1st|2nd) position/.test(await status(p)), 10000);
    const st = await status(p);
    check(name.get(p) + "'s status asks for a race (" + st + ")", /^Select your race to play in (1st|2nd) position Select$/.test(st), st);
    const before = await beforeMove(p);
    await statusButtons(p).filter({ hasText: "Select" }).click();
    const dlg = dialog(p, "Select a race");
    await dlg.waitFor({ timeout: 5000 });
    check("the race dialog opens (status \"" + (await status(p)) + "\")", (await status(p)) === "Waiting for selection...");
    const race = dlg.locator("button[aria-pressed]").first();
    const raceName = await race.getAttribute("aria-label");
    await race.click();
    await dlg.getByRole("button", { name: "Confirm" }).click();
    await moved(name.get(p) + " picks " + raceName, p, before);
    check("the other page shows " + raceName, await otherPage(p).getByText(raceName, { exact: true }).first().isVisible());
  }

  // 2. first structures, 3. starting boosters: a clickable element, then the primary command (Confirm)
  const setupStep = /initial structure|available round boosters/;
  for (let i = 0; i < 8; i++) {
    const p = await activePage();
    current = p;
    await until(async () => setupStep.test(await status(p)), 5000);
    const st = await status(p);
    if (!setupStep.test(st)) break;
    const before = await beforeMove(p);
    const n = await clickables(p).count();
    await clickables(p).first().click({ force: true });
    const asked = await status(p);
    log(name.get(p) + ": \"" + st + "\" -> clicked 1 of " + n + " -> \"" + asked + "\"");
    check("a click on the board moves the workflow on (" + asked + ")", /^(Place the structure on the selected hex\?|Select booster .+\?) Cancel Confirm$/.test(asked), asked);
    if (i === 0) {
      // a new view of the same game (here: the channel made again after its socket closed, then a fetch) leaves the
      // half-built move as it is
      const gets = W.get(p).gets;
      await W.get(p).drop();
      const fetched = await until(() => W.get(p).gets > gets, 15000);
      await p.waitForTimeout(1000);
      check("an equal view fetched meanwhile keeps the half-built move", fetched && (await status(p)) === asked, JSON.stringify({ fetched, now: await status(p) }));
      // a double click sends the move once
      const moves = W.get(p).moves;
      await primaryButton(p).dblclick();
      await moved(name.get(p) + " places a structure (double click)", p, before);
      check("the double-clicked move was sent once", W.get(p).moves - moves === 1, String(W.get(p).moves - moves));
      continue;
    }
    await primaryButton(p).click();
    await moved(name.get(p) + (st.includes("structure") ? " places a structure" : " takes a booster"), p, before);
  }
  const setupOver = await game();
  check("the setup is over: round 1", setupOver.currentPhase === 1 && setupOver.currentRound === 1, JSON.stringify({ phase: setupOver.currentPhase, round: setupOver.currentRound }));

  // The player who is not to move writes notes (the Notes tab is opened empty first, as a player does the first time)
  const writer = otherPage(await activePage());
  const notesText = "my notes " + Date.now().toString(36);
  current = writer;
  await writer.getByRole("button", { name: "Notes", exact: true }).click();
  await writer.locator("textarea[aria-label=Notes]").fill("");
  await writer.locator("textarea[aria-label=Notes]").fill(notesText);
  await writer.locator("[aria-label=Saved]").waitFor({ timeout: 10000 });

  // 4. round 1: the Actions sheet, the board, the commands (Charge, End turn, ...)
  const prefer = ["Colonize", "Research", "End turn", "Charge"];
  let done = 0, attempt = 0, guard = 0;
  while (done < ROUND_MOVES) {
    if (++guard > 40) throw new Error("round moves: stuck; statuses " + (await status(A.page)) + " / " + (await status(B.page)));
    const p = await activePage();
    current = p;
    await until(async () => (await statusButtons(p).count()) > 0 || (await clickables(p).count()) > 0, 10000);
    const st = await status(p);
    const before = await beforeMove(p);
    if (await statusButtons(p).filter({ hasText: /^Actions$/ }).count()) {
      await statusButtons(p).filter({ hasText: /^Actions$/ }).click();
      const sheet = dialog(p, "Actions");
      await sheet.waitFor({ timeout: 5000 });
      const items = sheet.locator("li button");
      const texts = (await items.allInnerTexts()).map((t) => t.trim());
      let idx = -1;
      for (const pr of prefer) if ((idx = texts.findIndex((t) => t.startsWith(pr))) >= 0) break;
      if (idx < 0) idx = texts.indexOf("Pass");
      log(name.get(p) + ": actions " + JSON.stringify(texts) + " -> " + texts[idx]);
      await items.nth(idx).click();
      await sheet.waitFor({ state: "hidden", timeout: 5000 });
      continue;
    }
    // the first round move is made with the mover's Realtime unreachable: the mover's page refreshes itself
    if (done === 0 && !W.get(p).blocked) {
      W.get(p).blocked = true;
      await W.get(p).drop();
    }
    if (await clickables(p).count()) {
      const n = await clickables(p).count();
      await clickables(p).nth(attempt % n).click({ force: true });
      log(name.get(p) + ": \"" + st + "\" -> clicked " + (attempt % n) + " of " + n + " -> \"" + (await status(p)) + "\"");
      if (!(await primaryButton(p).count())) continue;
      await primaryButton(p).last().click();
    } else {
      const texts = (await statusButtons(p).allInnerTexts()).map((t) => t.trim());
      let idx = -1;
      for (const pr of prefer) if ((idx = texts.findIndex((t) => t.startsWith(pr))) >= 0) break;
      if (idx < 0) idx = texts.length - 1;
      log(name.get(p) + ": \"" + st + "\" -> pressing " + texts[idx]);
      await statusButtons(p).nth(idx).click();
    }
    await until(async () => !(await status(p)).includes("Executing"), 10000);
    if (/do not have|cannot|not allowed|invalid/i.test(await status(p))) {
      log("refused: \"" + (await status(p)) + "\" -> Cancel");
      await statusButtons(p).filter({ hasText: "Cancel" }).first().click();
      attempt++;
      continue;
    }
    await moved("round 1, move " + (done + 1) + " by " + name.get(p) + (W.get(p).blocked ? " (its Realtime unreachable)" : ""), p, before);
    W.get(p).blocked = false;
    done++;
    attempt = 0;
    if (done === 1) {
      // the other player moved: the view went back to the map; the Notes tab shows what was saved, not the empty text it
      // was first opened with
      current = writer;
      const onMap = await until(async () => (await writer.locator("textarea[aria-label=Notes]").count()) === 0, 5000);
      await writer.getByRole("button", { name: "Notes", exact: true }).click();
      const reopened = await writer.locator("textarea[aria-label=Notes]").inputValue();
      check("the notes written before the other player's move are shown when the tab is opened again", onMap && reopened === notesText, JSON.stringify({ onMap, reopened, notesText }));
    }
  }

  // 5. the creator rolls the game back from the log, to just after the action before the last one
  current = A.page;
  const view = await game();
  const logs = view.gameLogs.toReversed().filter((l) => !l.isSystem && l.actionId !== null);
  const index = logs.findIndex((l) => l.actionId !== logs[0].actionId);
  const target = logs[index].actionId;
  const lastMessage = logs[0].message;
  // the log shows a move as its events (icons), not as the server's message: the creator's rollback buttons (one per
  // move) and the other player's whole game view stand for "the move is shown"
  const rollbackButtons = (p) => p.getByRole("button", { name: "Rollback to this action" }).count();
  const shownBefore = { a: await rollbackButtons(A.page), b: await board(B.page) };
  check("only the creator's log offers the rollback", (await A.page.getByRole("button", { name: "Rollback to this action" }).count()) > 0 && (await B.page.getByRole("button", { name: "Rollback to this action" }).count()) === 0);
  await A.page.getByRole("button", { name: "Rollback to this action" }).nth(index).click();
  const prompt = dialog(A.page, "Rollback game state?");
  await prompt.waitFor({ timeout: 5000 });
  await prompt.getByRole("button", { name: "Yes" }).click();
  await prompt.waitFor({ state: "hidden", timeout: 10000 });
  const rolled = await until(async () => Math.max(...(await game()).gameLogs.map((l) => l.actionId ?? 0)) === target, 10000);
  check("the rollback is handled: the game's last action is " + target, rolled);
  for (const [who, p] of [["creator", A.page], ["other player", B.page]]) {
    const gone = await until(async () => (who === "creator" ? (await rollbackButtons(p)) < shownBefore.a : (await board(p)) !== shownBefore.b), 10000);
    const notReloaded = await p.evaluate(() => window.__notReloaded === true);
    check("the " + who + "'s page drops the rolled-back move (\"" + lastMessage + "\") without a reload", gone && notReloaded, JSON.stringify({ gone, notReloaded }));
  }
  // 6. from one game's page straight to another's by a link of the app (no reload): the second game's board, its live
  // moves, and nothing of the first game's channel left. A link of the app is put into the page, since the game page has
  // none: the router follows any anchor.
  current = A.page;
  const link = async (p, href) => {
    await p.evaluate((h) => {
      const a = document.createElement("a");
      a.href = h;
      a.id = "test-link";
      a.textContent = h;
      document.body.append(a);
      a.click();
      a.remove();
    }, href);
  };
  let gameB = null, slugB = null;
  for (let i = 0; i < 12 && gameB === null; i++) {
    const made2 = await api("api/GaiaProject/CreateGame", creator.access_token, {
      playerIds: [other.user.id],
      options: { factionSelectionMode: 1, turnOrderSelectionMode: 0, auction: false, rotateSectorsInSetup: false, mapShape: 1, startingVPs: 10, gameName: "Second game " + Date.now().toString(36) + i },
    });
    const id2 = made2.json?.id;
    // the other player must be the one to move there
    if ((await api("api/GaiaProject/Game/" + id2, creator.access_token)).json.activePlayer.id === other.user.id) { gameB = id2; slugB = made2.json.slug; }
  }
  if (gameB === null) throw new Error("no second game where the other player moves first");
  const topicA = "realtime:game:" + gameId;
  const topicB = "realtime:game:" + gameB;
  const wA = W.get(A.page);
  const joinsA = wA.joins[topicA] ?? 0;
  await link(A.page, "/game/" + slugB);
  await A.page.waitForURL(WEB + "/game/" + slugB, { timeout: 10000 });
  await A.page.locator("#statusBar").waitFor({ timeout: 10000 });
  const reference = await A.context.newPage();
  await reference.goto(WEB + "/game/" + slugB);
  await reference.waitForLoadState("networkidle");
  await reference.locator("#statusBar").waitFor({ timeout: 10000 });
  const shownB = await until(async () => (await status(A.page)) === (await status(reference)) && (await board(A.page)) === (await board(reference)), 10000);
  check("a link from one game's page to another's shows the second game's board", shownB && (await A.page.evaluate(() => window.__notReloaded === true)),
    JSON.stringify({ a: await status(A.page), ref: await status(reference) }));
  await reference.close();
  const joinedB = await until(async () => (wA.joins[topicB] ?? 0) >= 1, 10000);
  await A.page.waitForTimeout(3000);
  check("the first game's channel was left and not joined again, the second game's was joined once",
    (wA.leaves[topicA] ?? 0) >= 1 && (wA.joins[topicA] ?? 0) === joinsA && joinedB && wA.joins[topicB] === 1,
    JSON.stringify({ leavesA: wA.leaves[topicA], joinsA: wA.joins[topicA], joinsBefore: joinsA, joinsB: wA.joins[topicB] }));

  // the other player moves in the second game; the first player's page shows it without a reload
  await B.page.goto(WEB + "/game/" + slugB);
  await B.page.waitForLoadState("networkidle");
  await B.page.locator("#statusBar").waitFor({ timeout: 10000 });
  const beforeB = { status: await status(A.page), board: await board(A.page) };
  current = B.page;
  await statusButtons(B.page).filter({ hasText: "Select" }).click();
  const raceDialog = dialog(B.page, "Select a race");
  await raceDialog.waitFor({ timeout: 5000 });
  const raceB = raceDialog.locator("button[aria-pressed]").first();
  const raceBName = await raceB.getAttribute("aria-label");
  await raceB.click();
  await raceDialog.getByRole("button", { name: "Confirm" }).click();
  current = A.page;
  const seen = await until(async () => (await status(A.page)) !== beforeB.status && (await board(A.page)) !== beforeB.board && (await A.page.getByText(raceBName, { exact: true }).count()) > 0, 15000);
  check("a move in the second game shows on the first player's page without a reload (" + raceBName + ")", seen && (await A.page.evaluate(() => window.__notReloaded === true)),
    JSON.stringify({ before: beforeB.status, now: await status(A.page) }));

  // lists are fresh after navigating away and back: a game made meanwhile is in /games when it is entered again
  await A.page.goto(WEB + "/games");
  await A.page.waitForLoadState("networkidle");
  const lateName = "Late game " + Date.now().toString(36);
  const late = await api("api/GaiaProject/CreateGame", creator.access_token, {
    playerIds: [other.user.id],
    options: { factionSelectionMode: 1, turnOrderSelectionMode: 0, auction: false, rotateSectorsInSetup: false, mapShape: 1, startingVPs: 10, gameName: lateName },
  });
  if (late.status !== 200) throw new Error("CreateGame failed: " + JSON.stringify(late));
  await link(A.page, "/game/" + slugB);
  await A.page.waitForURL(WEB + "/game/" + slugB, { timeout: 10000 });
  await link(A.page, "/games");
  await A.page.waitForURL(WEB + "/games", { timeout: 10000 });
  check("the games list is fresh when entered again", await until(async () => (await A.page.getByText(lateName).count()) > 0, 10000), lateName);

  check("no page error", errors.length === 0, errors.join("\n"));
  console.log("web-play: " + passed + " checks passed");
} catch (e) {
  fs.mkdirSync(OUT, { recursive: true });
  await current?.screenshot({ path: OUT + "/play-failure.png" }).catch(() => {});
  console.error(e.message);
  if (errors.length) console.error("page errors:\n" + errors.join("\n"));
  console.error("web-play: failed after " + passed + " checks (screenshot in .web-smoke/)");
  process.exitCode = 1;
} finally {
  await browser.close();
}
