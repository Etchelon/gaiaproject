// Row level security smoke test against the local Supabase stack.
import { randomBytes } from "node:crypto";
import { createUser, localKeys, rest } from "./local-supabase.mjs";

const { publishableKey: pub, secretKey: secret } = await localKeys();
const A = await createUser("alice");
const B = await createUser("bob");
const rand = () => randomBytes(4).toString("hex");
const aName = `Alice_${rand()}`;
const rep = "return=representation";
let passed = 0;

function check(n, ok, detail) {
  if (!ok) {
    console.error(`rls-smoke: case ${n} failed: ${JSON.stringify(detail)}`);
    process.exit(n);
  }
  passed++;
}
const asA = (path, o = {}) => rest(path, { key: pub, token: A.accessToken, ...o });
const asB = (path, o = {}) => rest(path, { key: pub, token: B.accessToken, ...o });

// 1
let res = await asA("/profiles", { method: "POST", body: { id: A.id, username: aName } });
check(1, res.status === 201, res);
// 2
res = await asA("/profiles", { method: "POST", body: { id: B.id, username: `Mallory_${rand()}` } });
check(2, res.status === 403, res);
// 3
res = await asB("/profiles", { method: "POST", body: { id: B.id, username: aName.toUpperCase() } });
check(3, res.status === 409, res);
// 4
res = await asB("/profiles", { method: "POST", body: { id: B.id, username: "   " } });
check(4, res.status === 400, res);
// 5
res = await asB("/profiles", { method: "POST", body: { id: B.id, username: `Bob_${rand()}` } });
const own = res.status === 201;
const list = await asA("/profiles?select=*");
check(5, own && list.status === 200 && list.json.length === 1 && list.json[0].id === A.id, { res, list });
// 6
res = await asA(`/profiles?id=eq.${A.id}`, { method: "PATCH", body: { first_name: "Alice" }, prefer: rep });
const row = Array.isArray(res.json) ? res.json[0] : undefined;
check(6, (res.status === 200 || res.status === 204) && row && new Date(row.updated_at) > new Date(row.created_at), res);
// 7
let ok = true;
const seen = [];
for (const t of ["games", "initial_game_states", "game_notes", "game_last_seen"]) {
  const g = await asA(`/${t}?select=*`);
  seen.push(g);
  ok &&= (g.status === 200 && Array.isArray(g.json) && g.json.length === 0) || g.status === 401 || g.status === 403;
}
const gameId = randomBytes(12).toString("hex");
const game = { id: gameId, name: "rls-smoke", slug: "rls-smoke-000000", created: new Date().toISOString(), created_by: A.id, player_ids: [A.id, B.id], state: {} };
const denied = await asA("/games", { method: "POST", body: game });
check(7, ok && (denied.status === 401 || denied.status === 403), { seen, denied });
// 8
const profiles = await rest("/profiles?select=id", { key: secret });
const ids = Array.isArray(profiles.json) ? profiles.json.map((p) => p.id) : [];
const ins = await rest("/games", { key: secret, method: "POST", body: game });
const del = await rest(`/games?id=eq.${gameId}`, { key: secret, method: "DELETE" });
check(8, ids.includes(A.id) && ids.includes(B.id) && ins.status === 201 && del.status === 204, { profiles, ins, del });

console.log(`rls-smoke: ${passed}/8 passed`);
