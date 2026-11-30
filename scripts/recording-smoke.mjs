// Checks the development recorder (Backend/Server/Recording) against the API on API_BASE_URL (default http://localhost:5080),
// started with Recording:Directory set. Usage: node scripts/recording-smoke.mjs [folder] [--no-file-assertions]
// The folder (default .recordings) is where the API writes; --no-file-assertions only sends the requests
// and prints what came back, to compare a run with the recorder on and one with it off.
import { randomBytes } from "node:crypto";
import { readFile } from "node:fs/promises";
import { join } from "node:path";
import { createUser, localKeys, rest } from "./local-supabase.mjs";

const API = process.env.API_BASE_URL ?? "http://localhost:5080";
const PLACE_INITIAL_STRUCTURE = 3; // ActionType.PlaceInitialStructure in Frontend/Web/src/lib/dto/enums.ts
const args = process.argv.slice(2);
const noFileAssertions = args.includes("--no-file-assertions");
const folder = args.find((a) => !a.startsWith("--")) ?? ".recordings";

const { secretKey: secret } = await localKeys();
const rand = () => randomBytes(4).toString("hex");
const A = await createUser("rec-alice");
const B = await createUser("rec-bob");
A.username = `Alice_${rand()}`;
B.username = `Bob_${rand()}`;
for (const u of [A, B]) {
  const res = await rest("/profiles", { key: secret, method: "POST", body: { id: u.id, username: u.username } });
  if (res.status !== 201) throw new Error(`profile for ${u.email} failed: ${JSON.stringify(res)}`);
}

async function api(path, { token, method = "GET", body } = {}) {
  const headers = {};
  if (token) headers.Authorization = `Bearer ${token}`;
  if (body !== undefined) headers["Content-Type"] = "application/json";
  const res = await fetch(`${API}/${path}`, { method, headers, body: body === undefined ? undefined : JSON.stringify(body) });
  const text = await res.text();
  let json = text;
  try {
    json = text ? JSON.parse(text) : null;
  } catch {}
  return { status: res.status, json };
}

// The new-game page's defaults for two players, as in api-smoke.mjs
const command = {
  playerIds: [B.id],
  options: {
    factionSelectionMode: 1,
    turnOrderSelectionMode: 0,
    auction: false,
    rotateSectorsInSetup: false,
    mapShape: 1,
    startingVPs: 10,
    gameName: `recording-smoke ${rand()}`,
  },
};
const created = await api("api/GaiaProject/CreateGame", { token: A.accessToken, method: "POST", body: command });
const gameId = typeof created.json?.id === "string" && /^[0-9a-f]{24}$/.test(created.json.id) ? created.json.id : null;
if (created.status !== 200 || !gameId) throw new Error(`CreateGame failed: ${JSON.stringify(created)}`);
console.log(`recording-smoke: game ${gameId}`);

const game = await api(`api/GaiaProject/Game/${gameId}`, { token: A.accessToken });
const idle = game.json.activePlayer.id === A.id ? B : A;
const sent = {
  rejected: await api(`api/GaiaProject/Action/${gameId}`, {
    token: idle.accessToken,
    method: "POST",
    body: { Type: PLACE_INITIAL_STRUCTURE, HexId: "x" },
  }),
  empty: await api(`api/GaiaProject/Action/${gameId}`, { token: A.accessToken, method: "POST", body: {} }),
  rollback: await api(`api/GaiaProject/RollbackGameAtAction/${gameId}?actionId=1`, { token: B.accessToken }),
};
await rest(`/games?id=eq.${gameId}`, { key: secret, method: "DELETE" });

// A solo game: the Automa's seat has no profile (Taklons at Ultoma, as in Backend/Test/Server.Test/AutomaTests.cs)
const soloCommand = {
  playerIds: [],
  options: { ...command.options, mapShape: 2, gameName: `recording-smoke solo ${rand()}`, automa: { faction: 3, difficulty: 3 } },
};
const solo = await api("api/GaiaProject/CreateGame", { token: A.accessToken, method: "POST", body: soloCommand });
const soloId = typeof solo.json?.id === "string" && /^[0-9a-f]{24}$/.test(solo.json.id) ? solo.json.id : null;
if (solo.status !== 200 || !soloId) throw new Error(`CreateGame (solo) failed: ${JSON.stringify(solo)}`);
await rest(`/games?id=eq.${soloId}`, { key: secret, method: "DELETE" });

if (noFileAssertions) {
  for (const [name, res] of Object.entries(sent)) {
    console.log(`${name}: ${res.status} ${res.status >= 500 ? "(5xx body not compared)" : JSON.stringify(res.json)}`);
  }
  process.exit(0);
}

async function recorded(id) {
  let text = "";
  try {
    text = await readFile(join(folder, `${id}.jsonl`), "utf8");
  } catch {}
  const raw = text.split("\n").filter((l) => l !== "");
  const lines = raw.map((l) => {
    try {
      return JSON.parse(l);
    } catch {
      return null;
    }
  });
  return { raw, lines };
}
const { raw, lines } = await recorded(gameId);
let passed = 0;
function check(n, ok, detail) {
  if (!ok) {
    console.error(`recording-smoke: case ${n} failed: ${JSON.stringify(detail)}`);
    process.exit(n);
  }
  passed++;
}
const sameKeys = (o, keys) => !!o && JSON.stringify(Object.keys(o).sort()) === JSON.stringify([...keys].sort());
const isJsonText = (s) => {
  if (typeof s !== "string" || s === "") return false;
  try {
    JSON.parse(s);
    return true;
  } catch {
    return false;
  }
};

// 1
const [l1, l2, l3, l4] = lines;
const player = (u) => l1?.players?.find((p) => p.id === u.id);
check(
  1,
  l1?.kind === "created" &&
    l1.seq === 1 &&
    [A, B].every((u) => player(u)?.username === u.username && !!player(u)?.createdAt) &&
    isJsonText(l1.gameDocument) &&
    isJsonText(l1.initialStateDocument) &&
    sameKeys(l1.views, [A.id, B.id, "anonymous"]) &&
    l1.views.anonymous?.id === gameId,
  { lines: raw.length, kind: l1?.kind, seq: l1?.seq, players: l1?.players, views: l1?.views && Object.keys(l1.views) },
);
// 2
check(
  2,
  l2?.kind === "action" && l2.playerId === idle.id && l2.status === 200 && l2.response?.handled === false && !("views" in l2),
  l2,
);
// 3
check(3, l3?.kind === "action" && l3.playerId === A.id && l3.status === sent.empty.status && !("views" in l3), { line: l3, got: sent.empty.status });
// 4
check(
  4,
  l4?.kind === "rollback" && l4.playerId === B.id && l4.actionId === 1 && l4.status === sent.rollback.status && !("views" in l4),
  { line: l4, got: sent.rollback.status },
);
// 5
check(5, lines.length === 4 && lines.every((l, i) => l !== null && l.seq === i + 1), { seqs: lines.map((l) => l?.seq ?? null) });

// 6
const [s1] = (await recorded(soloId)).lines;
check(
  6,
  s1?.kind === "created" &&
    s1.seq === 1 &&
    s1.players?.length === 1 &&
    s1.players[0].id === A.id &&
    isJsonText(s1.gameDocument) &&
    sameKeys(s1.views, [A.id, "Automa", "anonymous"]),
  { kind: s1?.kind, seq: s1?.seq, players: s1?.players, views: s1?.views && Object.keys(s1.views) },
);

console.log(`recording-smoke: ${passed}/6 passed`);
