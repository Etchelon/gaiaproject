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
export const gameId = () => fs.readFileSync(W + "/game-id.txt", "utf8").trim();
export { chromium, latestLink };
