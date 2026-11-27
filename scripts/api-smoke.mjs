// Smoke test of the API (http://localhost:5080) against the local Supabase stack.
import { randomBytes } from "node:crypto";
import { createUser, localKeys, rest } from "./local-supabase.mjs";

const API = "http://localhost:5080";
const { secretKey: secret } = await localKeys();
const rand = () => randomBytes(4).toString("hex");
const A = await createUser("api-alice");
const B = await createUser("api-bob");
const C = await createUser("api-carol");
A.username = `Alice_${rand()}`;
B.username = `Bob_${rand()}`;
for (const u of [A, B]) {
  const res = await rest("/profiles", { key: secret, method: "POST", body: { id: u.id, username: u.username } });
  if (res.status !== 201) throw new Error(`profile for ${u.email} failed: ${JSON.stringify(res)}`);
}
let passed = 0;
let gameId = null;

async function api(path, { token, method = "GET", body, headers = {} } = {}) {
  const h = { ...headers };
  if (token) h.Authorization = `Bearer ${token}`;
  if (body !== undefined) h["Content-Type"] = "application/json";
  const res = await fetch(`${API}/${path}`, { method, headers: h, body: body === undefined ? undefined : JSON.stringify(body) });
  const text = await res.text();
  let json = text;
  try {
    json = text ? JSON.parse(text) : null;
  } catch {}
  return { status: res.status, json };
}

async function cleanup() {
  if (gameId) await rest(`/games?id=eq.${gameId}`, { key: secret, method: "DELETE" });
}

async function check(n, ok, detail) {
  if (!ok) {
    console.error(`api-smoke: case ${n} failed: ${JSON.stringify(detail)}`);
    await cleanup();
    process.exit(n);
  }
  passed++;
}

const swapCase = (s) => [...s].map((c) => (c === c.toUpperCase() ? c.toLowerCase() : c.toUpperCase())).join("");

// 1
let res = await api("api/GaiaProject/AllGames?kind=active");
await check(1, res.status === 200 && Array.isArray(res.json?.items) && typeof res.json?.hasMore === "boolean", res);
// 2
async function case2() {
  const anon = await api("api/GaiaProject/UserGames?kind=active");
  const asA = await api("api/GaiaProject/UserGames?kind=active", { token: A.accessToken });
  return { ok: anon.status === 401 && asA.status === 200 && Array.isArray(asA.json), anon, asA };
}
let c2 = await case2();
await check(2, c2.ok, c2);
// 3
res = await api(`api/Users/Search/${encodeURIComponent(swapCase(B.username.slice(0, 4)))}`, { token: A.accessToken });
const ids = Array.isArray(res.json) ? res.json.map((u) => u.id) : [];
await check(3, res.status === 200 && ids.includes(B.id) && !ids.includes(A.id), res);
// 4
const anonHub = await api("hubs/gaia/negotiate?negotiateVersion=1", { method: "POST" });
const aHub = await api(`hubs/gaia/negotiate?negotiateVersion=1&access_token=${A.accessToken}`, { method: "POST" });
await check(4, anonHub.status === 401 && aHub.status === 200, { anonHub, aHub });
// 5: the new-game page's defaults for two players; GameManager.CreateGame adds the creator itself
const command = {
  playerIds: [B.id],
  options: {
    factionSelectionMode: 1, // RaceSelectionMode.TurnOrder
    turnOrderSelectionMode: 0, // TurnOrderSelectionMode.Random
    auction: false,
    rotateSectorsInSetup: false,
    mapShape: 1, // selectedUsers.length
    startingVPs: 10,
    gameName: `api-smoke ${rand()}`,
  },
};
res = await api("api/GaiaProject/CreateGame", { token: A.accessToken, method: "POST", body: command });
gameId = typeof res.json === "string" && /^[0-9a-f]{24}$/.test(res.json) ? res.json : null;
await check(5, res.status === 200 && gameId !== null, res);
// 6
const game = await api(`api/GaiaProject/Game/${gameId}`, { token: B.accessToken });
const names = Array.isArray(game.json?.players) ? game.json.players.map((p) => p.username).sort() : [];
const bGames = await api("api/GaiaProject/UserGames?kind=active", { token: B.accessToken });
const gameRow = await rest(`/games?id=eq.${gameId}&select=id`, { key: secret });
const initialRow = await rest(`/initial_game_states?game_id=eq.${gameId}&select=game_id`, { key: secret });
await check(
  6,
  game.status === 200 &&
    game.json.players.length === 2 &&
    JSON.stringify(names) === JSON.stringify([A.username, B.username].sort()) &&
    bGames.status === 200 &&
    bGames.json.some((g) => g.id === gameId) &&
    gameRow.json?.length === 1 &&
    initialRow.json?.length === 1,
  { game: { status: game.status, players: game.json?.players?.map((p) => p.username) }, bGames, gameRow, initialRow },
);
// 7
res = await api("api/GaiaProject/CreateGame", { token: C.accessToken, method: "POST", body: { ...command, playerIds: [A.id] } });
await check(7, res.status === 400 && /username/i.test(JSON.stringify(res.json)), res);
// 8
res = await api("api/GaiaProject/Game/000000000000000000000000");
await check(8, res.status === 404, res);
// 9
res = await api("api/GaiaProject/UserGames?kind=active", { headers: { Authorization: "Bearer not-a-token" } });
c2 = await case2();
await check(9, res.status === 401 && c2.ok, { res, c2 });
// 10
res = await api("api/Users/Search/%28%25*", { token: A.accessToken });
await check(10, res.status === 200 && Array.isArray(res.json), res);

await cleanup();
console.log(`api-smoke: ${passed}/10 passed`);
