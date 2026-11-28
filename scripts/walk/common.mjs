import fs from "node:fs";
import { fileURLToPath } from "node:url";
import { chromium, latestLink } from "./pw.mjs";

// Screenshots, browser storage states and the game id live in .walk/ at the repository root.
export const W = fileURLToPath(new URL("../../.walk", import.meta.url));
fs.mkdirSync(W, { recursive: true });
export const APP = "http://localhost:3000";
export const API = "http://localhost:5080";
const KNOWN_PAGEERROR = "rippleEffect.addRipple is not a function";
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
// Ends a script: prints its log, fails on an ERROR line or on a pageerror other than the known one.
export async function finish(logs, browser) {
  const noise = /attribute|\[vite\]|WebSocket|addRipple|wav/;
  console.log(logs.filter((l) => !noise.test(l)).join("\n"));
  const bad = logs.filter((l) => l.includes("[pageerror]") && !l.includes(KNOWN_PAGEERROR));
  if (bad.length) console.log("UNEXPECTED PAGEERRORS:\n" + bad.join("\n"));
  if (logs.some((l) => l.startsWith("ERROR")) || bad.length) process.exitCode = 1;
  await browser.close();
}
// The access token of a signed-in player, from the saved browser storage state.
export function accessToken(tag) {
  const state = JSON.parse(fs.readFileSync(W + "/" + tag + "-state.json", "utf8"));
  for (const o of state.origins) for (const e of o.localStorage) if (e.name.includes("auth-token")) return JSON.parse(e.value).access_token;
  throw new Error("no session for " + tag);
}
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
// own socket (port 3000) is not a Realtime socket.
export async function watchRealtime(p) {
  const rt = { sockets: 0, joins: 0, topics: {}, subscribed: 0, blocked: false, delay: 0, open: [] };
  const frame = (m) => {
    try {
      return JSON.parse(String(m));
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
export { chromium, latestLink };
