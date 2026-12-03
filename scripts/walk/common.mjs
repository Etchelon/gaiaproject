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
export async function api(path, { token, method = "GET", body } = {}) {
  const headers = { Authorization: "Bearer " + token };
  if (body !== undefined) headers["Content-Type"] = "application/json";
  const res = await fetch(API + "/" + path, { method, headers, body: body === undefined ? undefined : JSON.stringify(body) });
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
export const gameId = () => fs.readFileSync(W + "/game-id.txt", "utf8").trim();
export const gameSlug = () => fs.readFileSync(W + "/game-slug.txt", "utf8").trim();
export { chromium, latestLink };
