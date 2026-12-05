import fs from "node:fs";
import { fileURLToPath } from "node:url";
import { chromium, latestLink } from "./pw.mjs";

// Screenshots, browser storage states and the game id live in .walk/ at the repository root.
export const W = fileURLToPath(new URL("../../.walk", import.meta.url));
fs.mkdirSync(W, { recursive: true });
// The website the walk drives (Frontend/Web): WALK_APP_URL overrides the address.
export const APP = (process.env.WALK_APP_URL ?? "http://localhost:3000").replace(/\/$/, "");
// The API the walk calls (Backend/Server): WALK_API_URL overrides the address.
export const API = (process.env.WALK_API_URL ?? "http://localhost:5080").replace(/\/$/, "");
// The seats of the walk's game (WALK_SEATS, 2 when unset or empty, 3 or 4): every script of the walk reads it, so a bad value stops
// the first one. TAGS names each seat's browser, p1 the creator's.
const seatsValue = process.env.WALK_SEATS || "2";
export const SEATS = Number(seatsValue);
if (!Number.isInteger(SEATS) || SEATS < 2 || SEATS > 4) {
  console.error("walk: WALK_SEATS knows the values 2, 3 and 4 only, not " + JSON.stringify(seatsValue));
  process.exit(2);
}
export const TAGS = ["p1", "p2", "p3", "p4"].slice(0, SEATS);
// At most this many screenshots per walk (about 1.3 MB each); .walk/ is emptied when a walk starts.
const MAX_SCREENSHOTS = Number(process.env.WALK_MAX_SCREENSHOTS ?? 120);
const screenshots = () => fs.readdirSync(W).filter((f) => f.endsWith(".png")).length;

export function attachLogs(p, tag, sink) {
  p.on("console", (m) => sink.push(tag + " [" + m.type() + "] " + m.text()));
  p.on("pageerror", (e) => sink.push(tag + " [pageerror] " + e.message));
  p.on("requestfailed", (r) => sink.push(tag + " [reqfailed] " + r.url() + " " + r.failure()?.errorText));
  p.on("response", (r) => {
    if (r.status() >= 400) sink.push(tag + " [http " + r.status() + "] " + r.request().method() + " " + r.url());
  });
}
export async function open(browser, tag, sink, storage) {
  const ctx = await browser.newContext({ viewport: { width: 1600, height: 1000 }, ...(storage ? { storageState: storage } : {}) });
  const p = await ctx.newPage();
  attachLogs(p, tag, sink);
  // past the cap only the screenshots of an error are still taken
  const shoot = p.screenshot.bind(p);
  p.screenshot = async (options = {}) => {
    if (options.path && !options.path.includes("-error-") && screenshots() >= MAX_SCREENSHOTS) return undefined;
    return shoot(options);
  };
  return { ctx, p };
}
// Ends a script: prints its log, fails on an ERROR line or on any pageerror.
export async function finish(logs, browser) {
  const noise = /attribute|\[vite\]|WebSocket|wav/;
  console.log(logs.filter((l) => !noise.test(l)).join("\n"));
  const bad = logs.filter((l) => l.includes("[pageerror]"));
  if (bad.length) console.log("UNEXPECTED PAGEERRORS:\n" + bad.join("\n"));
  if (logs.some((l) => l.startsWith("ERROR")) || bad.length) process.exitCode = 1;
  await browser.close();
}
// The website keeps the session in a cookie sb-<ref>-auth-token (in chunks .0, .1, ... when it is long), its value
// "base64-" + the session's JSON in base64url.
export const isAuthCookie = (c) => /^sb-.+-auth-token(\.\d+)?$/.test(c.name);
export function readSession(cookies) {
  const chunks = cookies.filter(isAuthCookie).sort((a, b) => a.name.localeCompare(b.name, "en", { numeric: true }));
  if (!chunks.length) return null;
  const raw = chunks.map((c) => c.value).join("");
  return JSON.parse(Buffer.from(raw.replace(/^base64-/, ""), "base64url").toString("utf8"));
}
// The session's cookies with expires_at moved into the past (the access token then counts as run out), one cookie
// in place of the chunks: what a context's addCookies takes, after its clearCookies of the old ones.
export function expiredSessionCookies(cookies) {
  const chunks = cookies.filter(isAuthCookie);
  const session = readSession(cookies);
  session.expires_at = Math.floor(Date.now() / 1000) - 60;
  const value = "base64-" + Buffer.from(JSON.stringify(session)).toString("base64url");
  const { name, value: _, ...rest } = chunks[0];
  const size = 3180;
  if (value.length <= size) return [{ ...rest, name: name.replace(/\.\d+$/, ""), value }];
  const base = name.replace(/\.\d+$/, "");
  return Array.from({ length: Math.ceil(value.length / size) }, (_, i) => ({ ...rest, name: base + "." + i, value: value.slice(i * size, (i + 1) * size) }));
}
// The access token of a signed-in player, from the session cookie of the saved browser storage state.
export function accessToken(tag) {
  const state = JSON.parse(fs.readFileSync(W + "/" + tag + "-state.json", "utf8"));
  const session = readSession(state.cookies);
  if (!session) throw new Error("no session for " + tag);
  return session.access_token;
}
// The page's requests for the game: the website's server fetches GameBySlug/{slug} from the API when the page refreshes
// its game query (a GET to /_app/remote/.../getGameBySlug, which the pattern below matches); the browser never calls the API itself.
export const isGameRequest = (r) => r.method() === "GET" && /\/_app\/remote\/[^?]*getGame/.test(r.url());
export const userId = (tag) => JSON.parse(Buffer.from(accessToken(tag).split(".")[1], "base64url").toString()).sub;
// timeout (ms, optional): the call throws a TimeoutError when the API has not answered in full by then
export async function api(path, { token, method = "GET", body, timeout } = {}) {
  const headers = { Authorization: "Bearer " + token };
  if (body !== undefined) headers["Content-Type"] = "application/json";
  const signal = timeout === undefined ? undefined : AbortSignal.timeout(timeout);
  const res = await fetch(API + "/" + path, { method, headers, body: body === undefined ? undefined : JSON.stringify(body), signal });
  const text = await res.text();
  let json = text;
  try {
    json = text ? JSON.parse(text) : null;
  } catch {}
  return { status: res.status, json };
}
// Counts a page's Realtime sockets, joins (also by topic) and accepted joins, can close its socket or block new ones, and
// can hold back what the server sends by `delay` ms. Call it before p.goto: only sockets opened after it are seen. Vite's
// own socket (the dev server's) is not a Realtime socket.
export async function watchRealtime(p) {
  const rt = { sockets: 0, joins: 0, topics: {}, subscribed: 0, blocked: false, delay: 0, open: [] };
  // Phoenix frames: an object (protocol 1.0.0) or an array [join_ref, ref, topic, event, payload] (2.0.0, the
  // website's realtime-js); binary frames carry broadcasts only
  const frame = (m) => {
    try {
      const f = JSON.parse(String(m));
      return Array.isArray(f) ? { join_ref: f[0], ref: f[1], topic: f[2], event: f[3], payload: f[4] } : f;
    } catch {
      return {};
    }
  };
  await p.routeWebSocket(/\/realtime\//, (ws) => {
    rt.sockets++;
    if (rt.blocked) return ws.close();
    const server = ws.connectToServer();
    const joinRefs = new Set();
    ws.onMessage((m) => {
      const f = frame(m);
      if (f.event === "phx_join") {
        rt.joins++;
        rt.topics[f.topic] = (rt.topics[f.topic] ?? 0) + 1;
        joinRefs.add(f.ref);
      }
      server.send(m);
    });
    server.onMessage((m) => {
      const f = frame(m);
      if (f.event === "phx_reply" && joinRefs.has(f.ref) && f.payload?.status === "ok") rt.subscribed++;
      if (!rt.delay) return ws.send(m);
      setTimeout(() => {
        try {
          ws.send(m);
        } catch {}
      }, rt.delay);
    });
    rt.open.push([ws, server]);
  });
  // closes the page's Realtime socket under it (a route cannot be removed: new sockets go through unless blocked)
  rt.drop = async () => {
    for (const [ws, server] of rt.open.splice(0)) {
      await ws.close().catch(() => {});
      await server.close().catch(() => {});
    }
  };
  return rt;
}
// Polls test (sync or async) every 500 ms until it holds or ms have passed; answers whether it held.
export async function until(test, ms) {
  const end = Date.now() + ms;
  while (Date.now() < end) {
    if (await test()) return true;
    await new Promise((r) => setTimeout(r, 500));
  }
  return !!(await test());
}
// The pieces on the ships of a game just created (LF p.6, p.11): a federation token (43 to 50) on every ship, all
// different, and a stack of 4 standard tech tiles (9 to 11) on every ship but the Twilight (ship 0, which has no place for
// one), all different; with a setup that names `ships`, the named ones. A base game has no ships. Throws on a miss, as the
// walks' other creation checks do; answers what it saw, for the log.
export function checkShipPieces(game, lostFleet, setup) {
  const board = game.boardState ?? {};
  if (!lostFleet) {
    if ("ships" in board) throw new Error("the base game read back has ships");
    return "no ships";
  }
  const ships = board.ships ?? [];
  if (!ships.length) throw new Error("the Lost Fleet game read back has no ships");
  const seen = JSON.stringify(ships.map((s) => ({ ship: s.id, techTiles: s.techTiles, federationToken: s.federationToken })));
  const tokens = ships.map((s) => s.federationToken);
  if (tokens.some((t) => !(t >= 43 && t <= 50)) || new Set(tokens).size !== tokens.length)
    throw new Error("the ships read back do not each hold a different federation token of 43 to 50: " + seen);
  const TWILIGHT = 0;
  const badStack = ships.some((s) =>
    s.id === TWILIGHT ? s.techTiles != null : !(s.techTiles?.total === 4 && s.techTiles.type >= 9 && s.techTiles.type <= 11)
  );
  const tiles = ships.filter((s) => s.techTiles != null).map((s) => s.techTiles.type);
  if (badStack || new Set(tiles).size !== tiles.length)
    throw new Error("the ships read back do not each hold a different stack of 4 tiles of 9 to 11 (none on the Twilight): " + seen);
  if (setup?.ships) {
    const named = (s) => setup.ships.find((n) => n.ship === s.id);
    const same = setup.ships.length === ships.length && ships.every((s) => named(s) && named(s).federationToken === s.federationToken && (named(s).techTile ?? null) === (s.techTiles?.type ?? null));
    if (!same) throw new Error("the ships read back hold " + seen + ", not the pieces the setup names " + JSON.stringify(setup.ships));
  }
  return seen;
}
// The scoring board extension and the adjusted Economy tile of a game just created (LF p.5, p.6): in a Lost Fleet game the
// extension holding an advanced tile that none of the research board's six areas holds, on the side a setup names
// (`extensionSide`), else on its 25 VP side (0) with 2 seats or solo and on side 0 or 1 (Shuttles), drawn, with 3 or 4 (the
// seats counted as the API lists its players, the Automa included); and the Economy tile on side 0 (power) or 1 (VP); with
// a setup that names `economyTile` or `extraAdvancedTile`, those. A base game has neither key. Throws on a miss, as the
// walks' other creation checks do; answers what it saw, for the log.
export function checkBoardPieces(game, lostFleet, setup) {
  const board = game.boardState ?? {};
  const research = board.researchBoard ?? {};
  if (!lostFleet) {
    if ("extension" in board || "economyTile" in research) throw new Error("the base game read back has a scoring board extension or an Economy tile");
    return "no extension, no Economy tile";
  }
  const extension = board.extension;
  const onBoard = (research.tracks ?? []).map((t) => t.advancedTileType);
  const seen = JSON.stringify({ extension, economyTile: research.economyTile, researchBoardAdvancedTiles: onBoard });
  // a side is a number, 0 among them: compared with includes, never by truthiness (null in a setup leaves the side drawn)
  const named = setup?.extensionSide !== undefined && setup.extensionSide !== null;
  const sides = named ? [setup.extensionSide] : (game.players ?? []).length >= 3 ? [0, 1] : [0];
  if (!Number.isInteger(extension?.side) || !sides.includes(extension.side) || extension.advancedTile == null || onBoard.includes(extension.advancedTile))
    throw new Error("the Lost Fleet game read back has no extension on side " + sides.join(" or ") + (named ? " (named by the setup)" : "") + " with a seventh advanced tile: " + seen);
  if (![0, 1].includes(research.economyTile)) throw new Error("the Lost Fleet game read back has no Economy tile of side 0 or 1: " + seen);
  if (setup?.economyTile !== undefined && research.economyTile !== setup.economyTile)
    throw new Error("the Economy tile read back is not the side " + setup.economyTile + " the setup names: " + seen);
  if (setup?.extraAdvancedTile !== undefined && extension.advancedTile !== setup.extraAdvancedTile)
    throw new Error("the extension's tile read back is not the tile " + setup.extraAdvancedTile + " the setup names: " + seen);
  return "extension side " + extension.side + (named ? " (named by the setup)" : " (drawn)") + ", " + seen;
}
// The same pieces on the page: in a Lost Fleet game the tab "Research Board" holds exactly one [data-economy-tile] of the
// API's side, and the tab "Scoring Board" exactly one [data-scoring-extension], it of the API's side ([data-side], so that
// the Shuttles side is proven on the page too), with one [data-extension-tile] of the API's tile inside; a base game none
// of the three. Then back to "Map". Answers an ERROR line on a miss, else a line for the
// log. A tab is clicked by a dispatched event, as solo.mjs clicks them; only what is drawn counts (the map's minimap of the
// research board is not drawn on the other tabs)
export async function checkBoardPiecesOnPage(p, game, lostFleet) {
  const tab = (label) => p.locator("button.tab", { hasText: new RegExp("^\\s*" + label + "\\s*$") }).dispatchEvent("click");
  const drawn = (selector) => p.evaluate((s) => [...document.querySelectorAll(s)].filter((e) => e.getClientRects().length > 0).length, selector);
  const side = game.boardState.researchBoard?.economyTile;
  const tile = game.boardState.extension?.advancedTile;
  const extensionSide = game.boardState.extension?.side;
  let economy = null, scoring = null;
  await tab("Research Board");
  // the board's own tracks first, so that a base game's count of 0 is not taken before the board is drawn
  await p.locator(".research-board > .tracks").first().waitFor({ state: "attached", timeout: 10000 }).catch(() => {});
  const economyOk = await until(async () => {
    economy = { tiles: await drawn("[data-economy-tile]"), ofSide: await drawn('[data-economy-tile="' + side + '"]') };
    return lostFleet ? economy.tiles === 1 && economy.ofSide === 1 : economy.tiles === 0;
  }, 10000);
  await tab("Scoring Board");
  await p.locator(".scoring-board").first().waitFor({ state: "attached", timeout: 10000 }).catch(() => {});
  const scoringOk = await until(async () => {
    scoring = {
      extensions: await drawn("[data-scoring-extension]"),
      ofSide: await drawn('[data-scoring-extension][data-side="' + extensionSide + '"]'),
      tiles: await drawn("[data-extension-tile]"),
      ofTileInside: await drawn('[data-scoring-extension] [data-extension-tile="' + tile + '"]'),
    };
    return lostFleet
      ? scoring.extensions === 1 && scoring.ofSide === 1 && scoring.tiles === 1 && scoring.ofTileInside === 1
      : scoring.extensions + scoring.tiles === 0;
  }, 10000);
  await tab("Map");
  const seen = "Economy tile " + JSON.stringify(economy) + ", scoring board " + JSON.stringify(scoring);
  if (economyOk && scoringOk) return "   boards on the page: " + seen;
  return (
    "ERROR the boards on the page: " + seen + "; expected " +
    (lostFleet ? "one Economy tile of side " + side + " and one extension of side " + extensionSide + " holding the tile " + tile : "no Economy tile and no extension")
  );
}
// The Twilight's artifacts of a game just created (LF p.6, p.11): in a Lost Fleet game of 2 to 4 players the Twilight (ship 0)
// holds `artifacts` with one entry per player, none null, all different, each an ArtifactType of 0 to 12; in a solo Lost Fleet game (no
// Twilight) no ship has the key; no other ship and no player has it; with a setup that names `artifacts`, those in that
// order. A base game has no ships. Throws on a miss, as the walks' other creation checks do; answers what it saw, for the log.
export function checkArtifacts(game, lostFleet, setup) {
  const board = game.boardState ?? {};
  if (!lostFleet) {
    if ("ships" in board) throw new Error("the base game read back has ships");
    return "no ships";
  }
  const TWILIGHT = 0;
  const ships = board.ships ?? [];
  const twilight = ships.find((s) => s.id === TWILIGHT);
  const holders = ships.filter((s) => "artifacts" in s).map((s) => s.id);
  const players = (game.players ?? []).filter((pl) => pl.state && "artifacts" in pl.state).map((pl) => pl.username);
  const seen = JSON.stringify({ twilight: twilight ? twilight.artifacts ?? null : "no Twilight", shipsWithArtifacts: holders, playersWithArtifacts: players });
  if (players.length) throw new Error("players of the game just created hold artifacts: " + seen);
  if (!twilight) {
    if (holders.length) throw new Error("a ship of the Lost Fleet game without the Twilight holds artifacts: " + seen);
    return seen;
  }
  if (holders.some((id) => id !== TWILIGHT)) throw new Error("a ship other than the Twilight holds artifacts: " + seen);
  const artifacts = twilight.artifacts;
  const seats = (game.players ?? []).length;
  const good = Array.isArray(artifacts) && artifacts.length === seats && artifacts.every((a) => Number.isInteger(a) && a >= 0 && a <= 12) && new Set(artifacts).size === artifacts.length;
  if (!good) throw new Error("the Twilight read back does not hold " + seats + " different artifacts of 0 to 12: " + seen);
  if (setup?.artifacts && JSON.stringify(artifacts) !== JSON.stringify(setup.artifacts))
    throw new Error("the Twilight read back holds " + JSON.stringify(artifacts) + ", not the artifacts the setup names " + JSON.stringify(setup.artifacts));
  return seen;
}
// The same artifacts on the page, in a Lost Fleet game only (a base game has no tab "Ships"): the tab "Ships" holds one
// drawn [data-artifact="<n>"] for each artifact the API lists on its ships and no other. Then back to "Map". Answers an
// ERROR line on a miss, else a line for the log. The tab is clicked by a dispatched event, as checkBoardPiecesOnPage does
export async function checkArtifactsOnPage(p, game, lostFleet) {
  if (!lostFleet) return "   artifacts on the page: not checked in a base game";
  const tab = (label) => p.locator("button.tab", { hasText: new RegExp("^\\s*" + label + "\\s*$") }).dispatchEvent("click");
  const want = (game.boardState.ships ?? []).flatMap((s) => s.artifacts ?? []).filter((a) => a !== null).sort((a, b) => a - b);
  let page = null;
  await tab("Ships");
  // the ships first, so that a count of 0 is not taken before the view is drawn
  await p.locator(".ship").first().waitFor({ state: "attached", timeout: 10000 }).catch(() => {});
  const ok = await until(async () => {
    page = await p.evaluate(() =>
      [...document.querySelectorAll("[data-artifact]")].filter((e) => e.getClientRects().length > 0).map((e) => Number(e.getAttribute("data-artifact"))).sort((a, b) => a - b)
    );
    return JSON.stringify(page) === JSON.stringify(want);
  }, 10000);
  await tab("Map");
  if (ok) return "   artifacts on the page: " + JSON.stringify(page);
  return "ERROR the artifacts on the page: " + JSON.stringify(page) + "; the API lists " + JSON.stringify(want);
}
// The round boosters, round and final scoring tiles and advanced tech tiles of a game just created (LF p.3: a Lost Fleet
// game shuffles its new ones in with the base game's): a base game holds no booster above 9, no round tile above 9, no final
// tile above 5 and no advanced tile above 14; with a setup that names one of the four lists, the game holds that list in
// that order. Throws on a miss, as the walks' other creation checks do; answers what it saw, for the log.
export function checkTiles(game, lostFleet, setup) {
  const board = game.boardState ?? {};
  const scoring = board.scoringBoard ?? {};
  const held = (game.players ?? []).map((pl) => pl.state?.roundBooster?.id).filter((id) => id !== undefined && id !== null);
  const tiles = {
    roundBoosters: [...(board.availableRoundBoosters ?? []).map((b) => b.id), ...held],
    roundScoringTiles: [...(scoring.scoringTiles ?? [])].sort((a, b) => a.roundNumber - b.roundNumber).map((t) => t.tileId),
    finalScoringTiles: [scoring.finalScoring1?.tileId, scoring.finalScoring2?.tileId],
    advancedTiles: (board.researchBoard?.tracks ?? []).map((t) => t.advancedTileType),
  };
  const seen = JSON.stringify(tiles);
  if (!lostFleet) {
    const BASE_MAX = { roundBoosters: 9, roundScoringTiles: 9, finalScoringTiles: 5, advancedTiles: 14 };
    const beyond = Object.keys(BASE_MAX).filter((k) => tiles[k].some((t) => !(t >= 0 && t <= BASE_MAX[k])));
    if (beyond.length) throw new Error("the base game read back holds a tile of the Lost Fleet in " + beyond.join(", ") + ": " + seen);
  }
  for (const key of Object.keys(tiles)) {
    if (!setup?.[key]) continue;
    // a booster taken in the setup leaves the board's list: then the order is lost, the set is not
    const order = key === "roundBoosters" && held.length ? (l) => [...l].sort((a, b) => a - b) : (l) => l;
    if (JSON.stringify(order(tiles[key])) !== JSON.stringify(order(setup[key])))
      throw new Error("the game read back holds the " + key + " " + JSON.stringify(tiles[key]) + ", not the ones the setup names " + JSON.stringify(setup[key]));
  }
  return seen;
}
// The tiles' pictures on the page, on the tabs "Map", "Research Board" and "Scoring Board" (clicked by a dispatched event, as
// checkBoardPiecesOnPage clicks them; only what is drawn counts): every picture of the boards (an address holding /Boards/)
// has loaded and no address holds "undefined"; in a Lost Fleet game the three components about planet types show their
// revised pictures (LF p.3): no address ends with TECtyp.webp, ADVtyp.webp or FINtyp.webp, and the page shows TECtypLF,
// ADVtypLF or FINtypLF when the game holds the standard tile 2, the advanced tile 11 or the final tile 2; a base game shows
// no revised picture. Then back to "Map". Answers an ERROR line on a miss, else "tile pictures: <n> checked".
export async function checkTilePicturesOnPage(p, game, lostFleet) {
  const tab = (label) => p.locator("button.tab", { hasText: new RegExp("^\\s*" + label + "\\s*$") }).dispatchEvent("click");
  const pictures = () =>
    p.evaluate(() =>
      [...document.querySelectorAll("img")]
        .filter((e) => e.getAttribute("src")?.includes("/Boards/") && e.getClientRects().length > 0)
        .map((e) => ({ src: e.getAttribute("src"), loaded: e.complete && e.naturalWidth > 0 }))
    );
  const seen = new Map();
  for (const label of ["Map", "Research Board", "Scoring Board"]) {
    await tab(label);
    let shown = [];
    // the pictures get a few seconds to load; one that never does is reported below
    await until(async () => (shown = await pictures()).length > 0 && shown.every((s) => s.loaded), 10000);
    for (const s of shown) seen.set(s.src, (seen.get(s.src) ?? true) && s.loaded);
  }
  await tab("Map");
  const addresses = [...seen.keys()];
  const misses = [];
  if (!addresses.length) misses.push("no picture of the boards is drawn");
  for (const [src, loaded] of seen) {
    if (!loaded) misses.push("not loaded: " + src);
    if (src.includes("undefined")) misses.push("an address holds undefined: " + src);
  }
  const research = game.boardState.researchBoard ?? {};
  const scoring = game.boardState.scoringBoard ?? {};
  const standard = [...(research.tracks ?? []).map((t) => t.standardTiles?.type), ...(research.freeStandardTiles ?? []).map((t) => t.type)];
  const advanced = [...(research.tracks ?? []).map((t) => t.advancedTileType), game.boardState.extension?.advancedTile];
  const final = [scoring.finalScoring1?.tileId, scoring.finalScoring2?.tileId];
  const revised = [
    { name: "TECtyp", held: standard.includes(2) },
    { name: "ADVtyp", held: advanced.includes(11) },
    { name: "FINtyp", held: final.includes(2) },
  ];
  if (lostFleet) {
    for (const { name, held } of revised) {
      const old = addresses.filter((a) => a.endsWith("/" + name + ".webp"));
      if (old.length) misses.push("the base picture in a Lost Fleet game: " + old.join(", "));
      if (held && !addresses.some((a) => a.endsWith("/" + name + "LF.webp"))) misses.push("the game holds " + name + " but the page shows no " + name + "LF.webp");
    }
  } else {
    const lf = addresses.filter((a) => a.includes("typLF"));
    if (lf.length) misses.push("a revised picture in a base game: " + lf.join(", "));
  }
  if (misses.length) return "ERROR the tile pictures: " + misses.join("; ");
  return "tile pictures: " + addresses.length + " checked";
}
// Race numbers of the four base factions whose Exploration board changes them (LF p.8, p.11)
const LANTIDS = 2, GLEENS = 5, IVITS = 7, BESCODS = 9;
// The side of the Lantids' adjustment tile in a Lost Fleet game, by its seats: the API's players, the Automa counted, as
// BaseFactionChanges.LantidsInstituteTile(game) counts them (LF p.8). 0 (SoloAndTwoPlayers) with 2 seats or solo, 1
// (ThreePlayers) with 3, null with 4, where the tile is not used and the board's own ability stands. Side 0 is a value:
// the answer is compared with === null, never by truthiness. checkFactions and checkFactionsOnPage both ask it
const lantidsSide = (game) => {
  const seats = (game.players ?? []).length;
  return seats <= 2 ? 0 : seats === 3 ? 1 : null;
};
// The four new factions of the Lost Fleet (Race numbers, LF p.13)
const DARKANIANS = 15, TINKEROIDS = 16, MOWEYDS = 17, SPACE_GIANTS = 18;
const NEW_FACTIONS = [DARKANIANS, TINKEROIDS, MOWEYDS, SPACE_GIANTS];
export const holdsNewFaction = (game) => (game.players ?? []).some((pl) => NEW_FACTIONS.includes(pl.raceId));
const RESEARCH_AREAS = ["terraformation", "navigation", "artificialIntelligence", "gaiaformation", "economy", "science"];
// What the new factions' boards print, with the bonus of their starting levels (LF art Races/Boards_original/<faction>.webp;
// Navigation 1 adds a Q.I.C., RB p.6). The Darkanians' and the Moweyds' credits, ore and knowledge are provisional: their
// pictures are cut above the resource track, and these are the other implementation's values until the owner's scans come
const NEW_FACTION_START = {
  [DARKANIANS]: { credits: 15, ores: 7, knowledge: 3, qic: 2, bowl1: 4, bowl2: 2, levels: ["navigation", "economy"] },
  [TINKEROIDS]: { credits: 15, ores: 4, knowledge: 2, qic: 1, bowl1: 4, bowl2: 2, levels: ["science"] },
  [MOWEYDS]: { credits: 15, ores: 6, knowledge: 5, qic: 2, bowl1: 4, bowl2: 4, levels: ["gaiaformation"] },
  [SPACE_GIANTS]: { credits: 15, ores: 6, knowledge: 3, qic: 2, bowl1: 4, bowl2: 4, levels: ["navigation"] },
};
// The home planet type (a PlanetType number: 0 Terra, 1 Swamp, 2 Desert, 3 Oxide, 4 Titanium, 5 Volcanic, 6 Ice) of each of
// the fourteen base factions by Race number (RB p.2): the colours of the terraforming board (LF p.8)
const HOME_TYPE = { 1: 0, 2: 0, 3: 1, 4: 1, 5: 2, 6: 2, 7: 3, 8: 3, 9: 4, 10: 4, 11: 5, 12: 5, 13: 6, 14: 6 };
// The Tinkeroids' six tinkering tiles (LF p.2; LF art Races/Tinkering), as TinkeringTileType numbers in order
const TINKERING_TILES = [0, 1, 2, 3, 4, 5];
// The base factions' changes in a game just created, before any income is paid (LF p.8, p.11): in a Lost Fleet game the
// Ivits start with 2 and 2 power tokens, the Bescods with 3 knowledge, the Lantids have 1 power token of income and their
// adjustment tile on the side of the game's seats (lantidsSide: 0 with 2 seats or solo, 1 with 3, no key with 4), the
// Gleens a race action space; in a base game the Ivits start with 2 and 4,
// the Bescods with 1 knowledge, the Lantids have no token income and no tile, the Gleens no action space, and no player has
// the key lantidsInstituteTile. The new factions (LF p.13) start with what their boards print (NEW_FACTION_START), level 1
// in their areas and 0 in the others, the Space Giants with a race action space (LF p.11) and the others without one; the
// Tinkeroids and the Moweyds have threeStepPlanetTypes, 3 different standard types holding the home type of every base
// faction in the game, the Automa's included (LF p.8); no other player has that key. The Tinkeroids have tinkeringTiles
// [0,1,2,3,4,5] and no currentTinkeringTile (LF p.2, p.13); no other player has either key.
// Every player with a state is checked. Throws on a miss, as the walks' other creation checks do; answers the line for the log.
export function checkFactions(game, lostFleet) {
  const players = (game.players ?? []).filter((pl) => pl.state);
  const misses = [];
  for (const pl of players) {
    const st = pl.state;
    const who = pl.username + " (race " + pl.raceId + ")";
    const want = (what, seen, expected) => {
      if (seen !== expected) misses.push(who + ": " + what + " " + JSON.stringify(seen) + ", not " + JSON.stringify(expected));
    };
    // the side 0 is a number like any other: the key is tested with `in`, never by truthiness
    const hasTile = "lantidsInstituteTile" in st;
    if (!lostFleet && hasTile) misses.push(who + ": the key lantidsInstituteTile in a base game");
    if (pl.raceId === IVITS) {
      want("power tokens in area I", st.resources?.power?.bowl1, 2);
      want("power tokens in area II", st.resources?.power?.bowl2, lostFleet ? 2 : 4);
    } else if (pl.raceId === BESCODS) {
      want("knowledge", st.resources?.knowledge, lostFleet ? 3 : 1);
    } else if (pl.raceId === LANTIDS) {
      want("power token income", st.income?.powerTokens, lostFleet ? 1 : 0);
      if (lostFleet) {
        const side = lantidsSide(game);
        want("lantidsInstituteTile", hasTile ? st.lantidsInstituteTile : "no such key", side === null ? "no such key" : side);
      }
    } else if (pl.raceId === GLEENS) {
      const space = st.raceActionSpace ?? null;
      if (lostFleet ? !(space?.kind === "race" && space.type === GLEENS) : space !== null)
        misses.push(who + ": raceActionSpace " + JSON.stringify(space) + ", not " + (lostFleet ? '{ kind: "race", type: ' + GLEENS + " }" : "null"));
    } else if (NEW_FACTIONS.includes(pl.raceId)) {
      const start = NEW_FACTION_START[pl.raceId];
      for (const key of ["credits", "ores", "knowledge", "qic"]) want(key, st.resources?.[key], start[key]);
      want("power tokens in area I", st.resources?.power?.bowl1, start.bowl1);
      want("power tokens in area II", st.resources?.power?.bowl2, start.bowl2);
      for (const area of RESEARCH_AREAS) want("level in " + area, st.researchAdvancements?.[area], start.levels.includes(area) ? 1 : 0);
      // the Space Giants' special action sits on their Exploration board (LF p.11); no other new faction has one
      const space = st.raceActionSpace ?? null;
      const wantsSpace = pl.raceId === SPACE_GIANTS && lostFleet;
      if (wantsSpace ? !(space?.kind === "race" && space.type === SPACE_GIANTS) : space !== null)
        misses.push(who + ": raceActionSpace " + JSON.stringify(space) + ", not " + (wantsSpace ? '{ kind: "race", type: ' + SPACE_GIANTS + " }" : "null"));
    }
    // the key is tested with `in`: it is left out for every faction but the two of the terraforming board
    const threeStep = "threeStepPlanetTypes" in st ? st.threeStepPlanetTypes : "no such key";
    if (pl.raceId === TINKEROIDS || pl.raceId === MOWEYDS) {
      const homes = players.map((o) => HOME_TYPE[o.raceId]).filter((t) => t !== undefined);
      const good =
        Array.isArray(threeStep) &&
        threeStep.length === 3 &&
        new Set(threeStep).size === 3 &&
        threeStep.every((t) => Number.isInteger(t) && t >= 0 && t <= 6) &&
        homes.every((t) => threeStep.includes(t));
      if (!good) misses.push(who + ": threeStepPlanetTypes " + JSON.stringify(threeStep) + ", not 3 different standard types holding the base factions' home types " + JSON.stringify([...new Set(homes)]));
    } else if (threeStep !== "no such key") misses.push(who + ": the key threeStepPlanetTypes " + JSON.stringify(threeStep));
    // the Tinkeroids start with their six tinkering tiles (LF p.2, p.13) and none on their board, which is chosen at the start
    // of round 1; no other player has either key. Tested with `in`, never by truthiness: tile 0 is a tile like any other
    const tiles = "tinkeringTiles" in st ? st.tinkeringTiles : "no such key";
    const current = "currentTinkeringTile" in st ? st.currentTinkeringTile : "no such key";
    if (pl.raceId === TINKEROIDS) {
      if (JSON.stringify(tiles) !== JSON.stringify(TINKERING_TILES)) misses.push(who + ": tinkeringTiles " + JSON.stringify(tiles) + ", not " + JSON.stringify(TINKERING_TILES));
      if (current !== "no such key") misses.push(who + ": currentTinkeringTile " + JSON.stringify(current) + " before round 1");
    } else {
      if (tiles !== "no such key") misses.push(who + ": the key tinkeringTiles " + JSON.stringify(tiles));
      if (current !== "no such key") misses.push(who + ": the key currentTinkeringTile " + JSON.stringify(current));
    }
  }
  // with both factions of the terraforming board, they share only the base factions' colours (the duplicate cubes, LF p.8):
  // the rest of each one's types come from the row, a cube to one or the other, so nothing else is in both
  const tinkeroids = players.find((pl) => pl.raceId === TINKEROIDS)?.state.threeStepPlanetTypes;
  const moweyds = players.find((pl) => pl.raceId === MOWEYDS)?.state.threeStepPlanetTypes;
  if (Array.isArray(tinkeroids) && Array.isArray(moweyds)) {
    const shared = [...new Set(tinkeroids.filter((t) => moweyds.includes(t)))].sort((a, b) => a - b);
    const homes = [...new Set(players.map((o) => HOME_TYPE[o.raceId]).filter((t) => t !== undefined))].sort((a, b) => a - b);
    if (JSON.stringify(shared) !== JSON.stringify(homes))
      misses.push("the Tinkeroids' and the Moweyds' three-step types share " + JSON.stringify(shared) + ", not exactly the base factions' home types " + JSON.stringify(homes));
  }
  if (misses.length) throw new Error("the factions of the game read back: " + misses.join("; "));
  return "factions: " + players.length + " checked";
}
// BuildingType and PlanetType numbers, and the T F Mars' Spaceship number, for the new factions' starting structures
const MINE = 0, PLANETARY_INSTITUTE = 2, ASTEROIDS = 10, PROTOPLANET = 11, TF_MARS = 2;
// The starting structure of each new faction (LF p.7, p.13): its planet type and its building
const STARTING_STRUCTURE = {
  [DARKANIANS]: { planet: ASTEROIDS, building: MINE },
  [TINKEROIDS]: { planet: ASTEROIDS, building: PLANETARY_INSTITUTE },
  [MOWEYDS]: { planet: PROTOPLANET, building: MINE },
  [SPACE_GIANTS]: { planet: PROTOPLANET, building: MINE },
};
// The new factions' starting structures once the rounds begin, before any move of round 1 (LF p.7, p.8, p.13): each has
// exactly one structure on the map, on asteroids for the Darkanians and the Tinkeroids, on a protoplanet for the Moweyds and
// the Space Giants, a planetary institute for the Tinkeroids and a mine for the others; the Moweyds have exactly one shuttle,
// on the T F Mars, and no other new faction has one; their points are still the starting VP (nothing is gained on a
// protoplanet nor paid for the shuttle). Throws on a miss; answers the line for the log.
export function checkStartingStructures(game, startingVPs = 10) {
  const hexes = (game.boardState?.map?.sectors ?? []).flatMap((s) => s.hexes ?? []);
  const ships = game.boardState?.ships ?? [];
  const news = (game.players ?? []).filter((pl) => NEW_FACTIONS.includes(pl.raceId));
  const misses = [];
  for (const pl of news) {
    const who = pl.username + " (race " + pl.raceId + ")";
    const want = STARTING_STRUCTURE[pl.raceId];
    const own = hexes.filter((h) => h.building?.raceId === pl.raceId).map((h) => ({ hex: h.id, planetType: h.planetType, building: h.building.type }));
    if (own.length !== 1 || own[0].planetType !== want.planet || own[0].building !== want.building)
      misses.push(who + ": the structures " + JSON.stringify(own) + ", not one building " + want.building + " on the planet type " + want.planet);
    const shuttles = ships.flatMap((s) => (s.shuttles ?? []).filter((sh) => sh.playerId === pl.id).map(() => s.id));
    const wantShuttles = pl.raceId === MOWEYDS ? [TF_MARS] : [];
    if (JSON.stringify(shuttles) !== JSON.stringify(wantShuttles))
      misses.push(who + ": shuttles on the ships " + JSON.stringify(shuttles) + ", not " + JSON.stringify(wantShuttles));
    if (pl.state?.points !== startingVPs) misses.push(who + ": " + JSON.stringify(pl.state?.points) + " points, not " + startingVPs);
  }
  if (misses.length) throw new Error("the new factions' starting structures: " + misses.join("; "));
  return "starting structures: " + news.length + " checked";
}
// The terraforming board (LF p.8) on the tab "Ships": in a Lost Fleet game one drawn [data-terraforming-board] holding seven
// [data-terraforming-space] whose data-planet-type, in order, are the API's boardState.terraformingRow. Every Lost Fleet game
// the robot creates has a row (GameManager.CreateGame lays one, every fixture too), so a Lost Fleet game without the row in
// the API, or without the board on the tab, is a miss, never "a game without a row". A base game has neither the key nor a
// board anywhere. Then back to "Map". Answers an ERROR line on a miss, else the line "terraforming board on Ships: checked".
// The tab is clicked by a dispatched event, as checkBoardPiecesOnPage does
export async function checkTerraformingBoardOnPage(p, game, lostFleet) {
  const tab = (label) => p.locator("button.tab", { hasText: new RegExp("^\\s*" + label + "\\s*$") }).dispatchEvent("click");
  const row = game.boardState?.terraformingRow;
  if (!lostFleet) {
    const boards = await p.locator("[data-terraforming-board]").count();
    if (row !== undefined || boards) return "ERROR the terraforming board of a base game: row " + JSON.stringify(row) + ", " + boards + " boards on the page; expected neither";
    return "   terraforming board on Ships: checked, none in a base game";
  }
  if (!Array.isArray(row) || row.length !== 7) return "ERROR the terraforming board: the API's boardState.terraformingRow is " + JSON.stringify(row) + " in a Lost Fleet game the robot created, not a row of 7";
  await tab("Ships");
  let shown = null;
  const ok = await until(async () => {
    shown = await p.evaluate(() => {
      const boards = [...document.querySelectorAll("[data-terraforming-board]")].filter((e) => e.getClientRects().length > 0);
      return {
        boards: boards.length,
        types: boards.length ? [...boards[0].querySelectorAll("[data-terraforming-space]")].map((e) => Number(e.getAttribute("data-planet-type"))) : [],
      };
    });
    return shown.boards === 1 && JSON.stringify(shown.types) === JSON.stringify(row);
  }, 10000);
  await tab("Map");
  if (!ok) return "ERROR the terraforming board on the tab Ships: " + JSON.stringify(shown) + "; expected one board with the API's row " + JSON.stringify(row);
  return "   terraforming board on Ships: checked, row " + JSON.stringify(row);
}
// The same changes on the page of a game just created: with the Gleens or the Space Giants in a Lost Fleet game the tab
// "Ships" holds exactly one drawn [data-exploration-action="<raceId>"] for each of them (5, 18); with the Lantids their
// player area, opened by a click on their box as a person opens it, holds in a Lost Fleet game the tile of the side of the
// game's seats, as checkFactions wants it (lantidsSide): exactly one drawn [data-lantids-institute="0"] with 2 seats or
// solo, exactly one [data-lantids-institute="1"] with 3, and no [data-lantids-institute] at all with 4; in a base game none
// at all; a base game has neither anywhere (it has no tab "Ships"). Each new faction's area, opened the same way, holds exactly one drawn
// [data-faction-board="<raceId>"] (no other), its picture loaded, and, for the Tinkeroids and the Moweyds, exactly three drawn
// [data-three-step-type], the API's threeStepPlanetTypes in its order (none for the other two). Then the area is closed and
// the tab is "Map" again. Last, the terraforming board on the tab "Ships" (checkTerraformingBoardOnPage). Answers the lines for
// the log: one ERROR line on a miss, else the factions' line and the terraforming board's. A tab is clicked by a dispatched
// event, as checkBoardPiecesOnPage does
export async function checkFactionsOnPage(p, game, lostFleet) {
  const tab = (label) => p.locator("button.tab", { hasText: new RegExp("^\\s*" + label + "\\s*$") }).dispatchEvent("click");
  const drawn = (selector) => p.evaluate((s) => [...document.querySelectorAll(s)].filter((e) => e.getClientRects().length > 0).length, selector);
  const races = (game.players ?? []).map((pl) => pl.raceId);
  const seen = {};
  const misses = [];
  // the factions whose Exploration board holds a special action (LF p.11)
  const withAction = [GLEENS, SPACE_GIANTS].filter((r) => races.includes(r));
  if (lostFleet && withAction.length) {
    await tab("Ships");
    await p.locator(".ship").first().waitFor({ state: "attached", timeout: 10000 }).catch(() => {});
    const ok = await until(async () => {
      // each faction's own space is counted on its own: one drawn for each, whatever the other draws
      seen.explorationActions = {};
      for (const r of withAction) seen.explorationActions[r] = await drawn('[data-exploration-action="' + r + '"]');
      return withAction.every((r) => seen.explorationActions[r] === 1);
    }, 10000);
    if (!ok) misses.push("the tab Ships holds " + JSON.stringify(seen.explorationActions) + ", not one action space for each of the races " + JSON.stringify(withAction));
    await tab("Map");
  }
  // the Automa's box shows "Automa · <faction> · ...", not a username, and solo.mjs runs this check too: an Automa playing the
  // Lantids is left out (its tile is checked through the API by checkFactions)
  const lantids = (game.players ?? []).find((pl) => pl.raceId === LANTIDS && pl.id !== "Automa");
  if (lantids) {
    // the Lantids' box in the column of players, known by the username it shows
    const name = new RegExp("^\\s*" + lantids.username.replace(/[.*+?^${}()|[\]\\]/g, "\\$&") + "\\s*$");
    const box = p.locator(".player-box").filter({ has: p.locator("p", { hasText: name }) }).first();
    await box.click({ timeout: 10000 });
    // the board first, so that a base game's count of 0 is not taken before the area is drawn
    await p.locator('img[src*="/Races/Boards_"]').first().waitFor({ state: "visible", timeout: 10000 }).catch(() => {});
    // null: no tile at all (a base game, or 4 seats); side 0 is a side like 1
    const side = lostFleet ? lantidsSide(game) : null;
    const ok = await until(async () => {
      seen.lantids = { tiles: await drawn("[data-lantids-institute]"), ofSide: side === null ? 0 : await drawn('[data-lantids-institute="' + side + '"]') };
      return side === null ? seen.lantids.tiles === 0 : seen.lantids.tiles === 1 && seen.lantids.ofSide === 1;
    }, 10000);
    if (!ok)
      misses.push(
        "the Lantids' area holds " + JSON.stringify(seen.lantids) + ", not " +
          (side !== null ? "one tile of side " + side : lostFleet ? "no tile (" + game.players.length + " seats)" : "no tile")
      );
    // a second click on the box closes the area
    await box.click({ timeout: 10000 }).catch(() => {});
    await tab("Map");
  }
  // each new faction's area, opened as the Lantids' is: its original board, and the three-step types the API lists (the
  // Tinkeroids and the Moweyds) in the API's order
  for (const pl of (game.players ?? []).filter((o) => NEW_FACTIONS.includes(o.raceId))) {
    const name = new RegExp("^\\s*" + pl.username.replace(/[.*+?^${}()|[\]\\]/g, "\\$&") + "\\s*$");
    const box = p.locator(".player-box").filter({ has: p.locator("p", { hasText: name }) }).first();
    await box.click({ timeout: 10000 });
    await p.locator("[data-faction-board]").first().waitFor({ state: "visible", timeout: 10000 }).catch(() => {});
    const threeStep = pl.raceId === TINKEROIDS || pl.raceId === MOWEYDS;
    const types = threeStep ? pl.state?.threeStepPlanetTypes ?? [] : [];
    let shown = null;
    const ok = await until(async () => {
      shown = {
        boards: await drawn("[data-faction-board]"),
        ofRace: await drawn('[data-faction-board="' + pl.raceId + '"]'),
        // the picture itself has loaded, as checkTilePicturesOnPage asks of the boards' pictures
        loaded: await p.evaluate(
          (s) => [...document.querySelectorAll(s)].filter((e) => e.getClientRects().length > 0).some((e) => e.complete && e.naturalWidth > 0),
          '[data-faction-board="' + pl.raceId + '"]'
        ),
        threeStepTypes: await p.evaluate(() =>
          [...document.querySelectorAll("[data-three-step-type]")].filter((e) => e.getClientRects().length > 0).map((e) => Number(e.getAttribute("data-three-step-type")))
        ),
      };
      const typesOk = JSON.stringify(shown.threeStepTypes) === JSON.stringify(types) && shown.threeStepTypes.length === (threeStep ? 3 : 0);
      return shown.boards === 1 && shown.ofRace === 1 && shown.loaded && typesOk;
    }, 10000);
    seen["race " + pl.raceId] = shown;
    if (!ok) misses.push(pl.username + "'s area (race " + pl.raceId + ") holds " + JSON.stringify(shown) + ", not one loaded board of race " + pl.raceId + " and the three-step types " + JSON.stringify(types));
    await box.click({ timeout: 10000 }).catch(() => {});
    await tab("Map");
  }
  if (!lostFleet) {
    // anywhere: drawn or not
    seen.anywhere = { actions: await p.locator("[data-exploration-action]").count(), tiles: await p.locator("[data-lantids-institute]").count() };
    if (seen.anywhere.actions + seen.anywhere.tiles) misses.push("the page of a base game holds " + JSON.stringify(seen.anywhere));
  }
  // the terraforming board on the tab Ships (LF p.8), its own line on success
  const terraforming = await checkTerraformingBoardOnPage(p, game, lostFleet);
  if (terraforming.startsWith("ERROR ")) misses.push(terraforming.slice("ERROR ".length));
  if (misses.length) return ["ERROR the factions on the page: " + misses.join("; ")];
  return ["   factions on the page: " + JSON.stringify(seen), terraforming];
}
// The deep space tiles a Lost Fleet board shows, by its MapShape number (LF p.2, p.4-5): 6 on the 1- and 2-player boards
// (LostFleet1P, LostFleet2P), all 8 on the 3- and 4-player boards (LostFleet3P, LostFleet4P). TileKind.Interspace is 2
const DEEP_SPACE_TILES = { 7: 6, 8: 6, 9: 8, 10: 8 };
const INTERSPACE = 2;
// The board drawn on the tab "Map" of a game just created, base or Lost Fleet (03-create.mjs, once per walk). Every selector
// is scoped to the main map, the .map that Map.svelte draws in MainView.svelte's .main-view, never a minimap; and only a drawn
// one counts (the mobile layout's map is not drawn on the walk's desktop page). Checked:
// - the main map holds one hex ([data-hex-id], Hex.svelte's polygon) for each hex of the API's boardState.map, each id once;
// - every hex's box lies inside the .map's box, with 1 pixel of tolerance;
// - no two hex centres are closer than half the smallest hex width (neighbours are 0.866 widths apart), so tiles laid over
//   each other or stacked at 0,0 fail;
// - every picture inside a .sector has loaded (naturalWidth > 0), and no address holds "undefined";
// - a Lost Fleet game shows Sectors/DeepSpace/ 8 times (6 on the 1- and 2-player boards) and Sectors/Interspace/ once per
//   interspace sector of the API; a base game neither.
// The page gets 10 s to draw and load it all. A page error (Map.svelte's "Shape <n> not handled") fails the script through
// finish. Takes p1-11-map.png. Answers an ERROR line naming the first miss, else "map: <n> hexes, <s> tiles checked"
export async function checkMapOnPage(p, game) {
  const tab = (label) => p.locator("button.tab", { hasText: new RegExp("^\\s*" + label + "\\s*$") }).dispatchEvent("click");
  const map = game.boardState.map;
  const ids = map.sectors.flatMap((s) => s.hexes.map((h) => h.id));
  const lostFleet = game.expansion === 1;
  const wantDeepSpace = lostFleet ? DEEP_SPACE_TILES[map.shape] : 0;
  const wantInterspace = map.sectors.filter((s) => s.tileKind === INTERSPACE).length;
  const read = () =>
    p.evaluate(() => {
      const maps = [...document.querySelectorAll(".main-view .map")].filter((e) => e.getClientRects().length > 0);
      if (maps.length !== 1) return { maps: maps.length };
      const box = maps[0].getBoundingClientRect();
      const hexes = [...maps[0].querySelectorAll("[data-hex-id]")].map((e) => {
        const r = e.getBoundingClientRect();
        return { id: e.getAttribute("data-hex-id"), left: r.left, top: r.top, right: r.right, bottom: r.bottom, width: r.width };
      });
      const sectors = maps[0].querySelectorAll(".sector").length;
      const images = [...maps[0].querySelectorAll(".sector img")].map((e) => ({ src: e.getAttribute("src") ?? "", loaded: e.complete && e.naturalWidth > 0 }));
      return { maps: 1, box: { left: box.left, top: box.top, right: box.right, bottom: box.bottom }, hexes, sectors, images };
    });
  // the misses of what the page shows, in the order of the list above: the first is the one reported
  const judge = (shown) => {
    if (shown.maps !== 1) return ["the tab Map draws " + shown.maps + " main maps, not 1"];
    const misses = [];
    const { box, hexes, images } = shown;
    const drawnTimes = new Map();
    for (const h of hexes) drawnTimes.set(h.id, (drawnTimes.get(h.id) ?? 0) + 1);
    if (hexes.length !== ids.length) {
      // name the first hex of the API's map that the page does not draw, so that a short count says where it falls short
      const missing = ids.find((id) => !drawnTimes.has(id));
      misses.push(hexes.length + " hexes drawn, the API's map has " + ids.length + (missing === undefined ? "" : "; the first not drawn: hex " + missing));
    }
    for (const id of ids) if (drawnTimes.get(id) !== 1) misses.push("hex " + id + " drawn " + (drawnTimes.get(id) ?? 0) + " times, not once");
    for (const id of drawnTimes.keys()) if (!ids.includes(id)) misses.push("hex " + id + " drawn, not in the API's map");
    const outside = hexes.find((h) => h.left < box.left - 1 || h.top < box.top - 1 || h.right > box.right + 1 || h.bottom > box.bottom + 1);
    if (outside) misses.push("hex " + outside.id + " lies outside the map's box: " + JSON.stringify({ hex: outside, map: box }));
    const centre = (h) => ({ x: (h.left + h.right) / 2, y: (h.top + h.bottom) / 2 });
    const smallest = Math.min(...hexes.map((h) => h.width));
    if (hexes.length && !(smallest > 0)) misses.push("hex " + hexes.find((h) => !(h.width > 0)).id + " is drawn with no width");
    else
      for (let i = 0; i < hexes.length && misses.length < 20; i++)
        for (let j = i + 1; j < hexes.length; j++) {
          const a = centre(hexes[i]), b = centre(hexes[j]);
          const apart = Math.hypot(a.x - b.x, a.y - b.y);
          if (apart < 0.5 * smallest) {
            misses.push("hexes " + hexes[i].id + " and " + hexes[j].id + " have their centres " + apart.toFixed(1) + " px apart, under half the smallest hex width " + smallest.toFixed(1) + " px");
            break;
          }
        }
    for (const i of images) {
      if (!i.loaded) misses.push("a tile picture has not loaded: " + i.src);
      if (i.src.includes("undefined")) misses.push("a tile picture's address holds undefined: " + i.src);
    }
    const deepSpace = images.filter((i) => i.src.includes("Sectors/DeepSpace/")).length;
    const interspace = images.filter((i) => i.src.includes("Sectors/Interspace/")).length;
    if (lostFleet && wantDeepSpace === undefined) misses.push("the Lost Fleet game's map has the shape " + map.shape + ", not a Lost Fleet board");
    else if (deepSpace !== wantDeepSpace) misses.push(deepSpace + " deep space pictures, not " + wantDeepSpace);
    if (interspace !== wantInterspace) misses.push(interspace + " interspace pictures, not " + wantInterspace + " (the API's interspace sectors)");
    return misses;
  };
  await tab("Map");
  let shown = null, misses = [];
  await until(async () => (misses = judge((shown = await read()))).length === 0, 10000);
  await p.screenshot({ path: W + "/p1-11-map.png" });
  if (misses.length) return "ERROR the map on the page: " + misses[0] + (misses.length > 1 ? " (and " + (misses.length - 1) + " more misses)" : "");
  return "map: " + shown.hexes.length + " hexes, " + shown.sectors + " tiles checked";
}
export const gameId = () =>fs.readFileSync(W + "/game-id.txt", "utf8").trim();
export const gameSlug = () => fs.readFileSync(W + "/game-slug.txt", "utf8").trim();
export { chromium, latestLink };
