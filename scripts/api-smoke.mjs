// Smoke test of the API (API_BASE_URL, default http://localhost:5080) against the local Supabase stack.
// Runs every case even after a failure.
import { randomBytes, randomUUID } from "node:crypto";
import { createUser, localKeys, rest } from "./local-supabase.mjs";

const API = process.env.API_BASE_URL ?? "http://localhost:5080";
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
const failed = [];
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

function check(n, ok, detail) {
  if (!ok) {
    console.error(`api-smoke: case ${n} failed: ${JSON.stringify(detail)}`);
    failed.push(n);
    return;
  }
  passed++;
}

const swapCase = (s) => [...s].map((c) => (c === c.toUpperCase() ? c.toLowerCase() : c.toUpperCase())).join("");

// 1
let res = await api("api/GaiaProject/AllGames?kind=active");
check(1, res.status === 200 && Array.isArray(res.json?.items) && typeof res.json?.hasMore === "boolean", res);
// 2
async function case2() {
  const anon = await api("api/GaiaProject/UserGames?kind=active");
  const asA = await api("api/GaiaProject/UserGames?kind=active", { token: A.accessToken });
  return { ok: anon.status === 401 && asA.status === 200 && Array.isArray(asA.json), anon, asA };
}
let c2 = await case2();
check(2, c2.ok, c2);
// 3
res = await api(`api/Users/Search/${encodeURIComponent(swapCase(B.username.slice(0, 4)))}`, { token: A.accessToken });
const ids = Array.isArray(res.json) ? res.json.map((u) => u.id) : [];
check(3, res.status === 200 && ids.includes(B.id) && !ids.includes(A.id), res);
// 4
const anonHub = await api("hubs/gaia/negotiate?negotiateVersion=1", { method: "POST" });
const aHub = await api(`hubs/gaia/negotiate?negotiateVersion=1`, { token: A.accessToken, method: "POST" });
check(4, anonHub.status === 404 && aHub.status === 404, { anonHub, aHub });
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
gameId = typeof res.json?.id === "string" && /^[0-9a-f]{24}$/.test(res.json.id) ? res.json.id : null;
check(5, res.status === 200 && gameId !== null, res);
// 6
const game = await api(`api/GaiaProject/Game/${gameId}`, { token: B.accessToken });
const names = Array.isArray(game.json?.players) ? game.json.players.map((p) => p.username).sort() : [];
const bGames = await api("api/GaiaProject/UserGames?kind=active", { token: B.accessToken });
const gameRow = await rest(`/games?id=eq.${gameId}&select=id`, { key: secret });
const initialRow = await rest(`/initial_game_states?game_id=eq.${gameId}&select=game_id`, { key: secret });
check(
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
check(7, res.status === 400 && /username/i.test(JSON.stringify(res.json)), res);
// 8
res = await api("api/GaiaProject/Game/000000000000000000000000");
check(8, res.status === 404, res);
// 9
res = await api("api/GaiaProject/UserGames?kind=active", { headers: { Authorization: "Bearer not-a-token" } });
c2 = await case2();
check(9, res.status === 401 && c2.ok, { res, c2 });
// 10
res = await api("api/Users/Search/%28%25*", { token: A.accessToken });
check(10, res.status === 200 && Array.isArray(res.json), res);

// 11
const gameNotes = `api/GaiaProject/GetNotes/${gameId}`;
res = await api(gameNotes, { token: A.accessToken });
check(11, res.status === 204 && res.json === null, res);
// 12
const saved = await api(`api/GaiaProject/SaveNotes/${gameId}`, { token: A.accessToken, method: "PUT", body: { notes: "hello" } });
const rawNotes = await fetch(`${API}/${gameNotes}`, { headers: { Authorization: `Bearer ${A.accessToken}` } });
const rawText = await rawNotes.text();
const bNotes = await api(gameNotes, { token: B.accessToken });
check(
  12,
  saved.status >= 200 && saved.status < 300 && rawNotes.status === 200 && /^text\/plain/.test(rawNotes.headers.get("content-type") ?? "") && rawText === "hello" && bNotes.status === 204,
  { saved, notes: { status: rawNotes.status, type: rawNotes.headers.get("content-type"), text: rawText }, bNotes },
);
// 13
res = await api(`api/GaiaProject/SaveNotes/${gameId}`, { token: A.accessToken, method: "PUT", body: { notes: null } });
check(13, res.status === 400, res);
// 14
const known = await api(`api/Users/Get/${B.id}`, { token: A.accessToken });
const unknown = await api(`api/Users/Get/${randomUUID()}`, { token: A.accessToken });
check(14, known.status === 200 && known.json?.username === B.username && unknown.status === 204, { known, unknown });
// 15
const unread = await api("api/Users/CountUnreadNotifications", { token: A.accessToken });
const list = await api(`api/Users/GetUserNotifications?earlierThan=${encodeURIComponent(new Date().toISOString())}`, { token: A.accessToken });
const read = await api("api/Users/SetNotificationRead/x", { token: A.accessToken, method: "PUT" });
check(15, unread.status === 200 && unread.json === 0 && list.status === 200 && Array.isArray(list.json) && list.json.length === 0 && read.status === 204, { unread, list, read });
// 16
res = await api(`api/GaiaProject/RollbackGameAtAction/${gameId}`, { token: A.accessToken });
check(16, res.status === 400 && res.json === "Action Id must be greater than 0", res);
// 17: replaces the cleanup through the database
const delB = await api(`api/GaiaProject/DeleteGame/${gameId}`, { token: B.accessToken, method: "DELETE" });
const delA = await api(`api/GaiaProject/DeleteGame/${gameId}`, { token: A.accessToken, method: "DELETE" });
const gone = await api(`api/GaiaProject/Game/${gameId}`, { token: A.accessToken });
check(17, delB.status === 401 && delA.status === 204 && gone.status === 404, { delB, delA, gone });

// 18: every read of a game reads the database (a row deleted behind the server's back is gone at once)
res = await api("api/GaiaProject/CreateGame", { token: A.accessToken, method: "POST", body: command });
const cacheGameId = typeof res.json?.id === "string" && /^[0-9a-f]{24}$/.test(res.json.id) ? res.json.id : null;
const before = await api(`api/GaiaProject/Game/${cacheGameId}`, { token: A.accessToken });
const rowDeleted = await rest(`/games?id=eq.${cacheGameId}`, { key: secret, method: "DELETE" });
const after = await api(`api/GaiaProject/Game/${cacheGameId}`, { token: A.accessToken });
check(18, cacheGameId !== null && before.status === 200 && rowDeleted.status >= 200 && rowDeleted.status < 300 && after.status === 404, { cacheGameId, before: before.status, rowDeleted, after });

const total = 18;
console.log(`api-smoke: ${passed}/${total} passed`);
if (failed.length > 0) {
  console.log(`failed: ${failed.join(", ")}`);
  process.exit(1);
}
