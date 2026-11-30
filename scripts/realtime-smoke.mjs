// Smoke test of live updates (API_BASE_URL, default http://localhost:5080) against the local Supabase stack:
// the private channel game:<id>, its presence, and the "changed" the database announces after a save.
// Uses the website's own supabase-js, so the version tested is the version shipped.
// Runs every case even after a failure.
import { randomBytes } from "node:crypto";
import { createRequire } from "node:module";
import { fileURLToPath } from "node:url";
import { createUser, localKeys, rest } from "./local-supabase.mjs";

const API = process.env.API_BASE_URL ?? "http://localhost:5080";
const require = createRequire(import.meta.url);
let createClient;
try {
  ({ createClient } = require(fileURLToPath(new URL("../Frontend/Web/node_modules/@supabase/supabase-js", import.meta.url))));
} catch {
  throw new Error("@supabase/supabase-js is not installed: pnpm install");
}

const { apiUrl, publishableKey, secretKey: secret } = await localKeys();
const rand = () => randomBytes(4).toString("hex");
const sleep = (ms) => new Promise((resolve) => setTimeout(resolve, ms));
let passed = 0;
const failed = [];

function check(n, ok, detail) {
  if (!ok) {
    console.error("realtime-smoke: case " + n + " failed: " + JSON.stringify(detail));
    failed.push(n);
    return;
  }
  passed++;
}

async function until(test, ms) {
  const end = Date.now() + ms;
  while (Date.now() < end) {
    if (test()) return true;
    await sleep(50);
  }
  return test();
}

async function api(path, { token, method = "GET", body } = {}) {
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

async function signedInClient(user) {
  const client = createClient(apiUrl, publishableKey, { auth: { persistSession: false, autoRefreshToken: false } });
  const { error } = await client.auth.setSession({ access_token: user.accessToken, refresh_token: user.refreshToken });
  if (error) throw new Error("setSession failed: " + error.message);
  return client;
}

// Keeps a game's channel alive by the recovery rule the website uses: when the channel reports an error, a timeout
// or a close nobody asked for, remove it and make a new one after 1, 2, 5, then every 10 seconds, with
// realtime.setAuth() before each join (the library does not recover a channel by itself).
function keepAlive(client, topic, presenceKey) {
  const live = { status: "new", joins: 0, events: [], presence: [], channel: null };
  let attempt = 0;
  let timer = null;
  let stopped = false;

  async function join() {
    timer = null;
    if (stopped) return;
    await client.realtime.setAuth();
    if (stopped) return;
    const channel = client.channel(topic, { config: { private: true, presence: { key: presenceKey } } });
    live.channel = channel;
    channel.on("broadcast", { event: "changed" }, (message) => live.events.push(message.payload));
    channel.on("presence", { event: "sync" }, () => {
      live.presence = Object.keys(channel.presenceState());
    });
    channel.subscribe((status) => {
      if (live.channel !== channel) return;
      live.status = status;
      if (status === "SUBSCRIBED") {
        attempt = 0;
        live.joins++;
        channel.track({ at: Date.now() });
      } else if (status === "CHANNEL_ERROR" || status === "TIMED_OUT" || status === "CLOSED") {
        recover(channel);
      }
    });
  }

  function recover(channel) {
    if (stopped || timer) return;
    live.channel = null;
    client.removeChannel(channel);
    const delay = [1, 2, 5][attempt] ?? 10;
    attempt++;
    timer = setTimeout(join, delay * 1000);
  }

  live.stop = async () => {
    stopped = true;
    clearTimeout(timer);
    const channel = live.channel;
    live.channel = null;
    if (channel) {
      await channel.untrack();
      await client.removeChannel(channel);
    }
  };
  join();
  return live;
}

const A = await createUser("rt-alice");
const B = await createUser("rt-bob");
const C = await createUser("rt-carol");
A.username = "Alice_" + rand();
B.username = "Bob_" + rand();
let gameId = null;
const clients = {};
const L = {};
let signedOut = null;

try {
  for (const u of [A, B]) {
    const res = await rest("/profiles", { key: secret, method: "POST", body: { id: u.id, username: u.username } });
    if (res.status !== 201) throw new Error("profile for " + u.email + " failed: " + JSON.stringify(res));
  }
  const command = {
    playerIds: [B.id],
    options: {
      factionSelectionMode: 1, // RaceSelectionMode.TurnOrder
      turnOrderSelectionMode: 0, // TurnOrderSelectionMode.Random
      auction: false,
      rotateSectorsInSetup: false,
      mapShape: 1,
      startingVPs: 10,
      gameName: "realtime-smoke " + rand(),
    },
  };
  const created = await api("api/GaiaProject/CreateGame", { token: A.accessToken, method: "POST", body: command });
  gameId = typeof created.json?.id === "string" && /^[0-9a-f]{24}$/.test(created.json.id) ? created.json.id : null;
  if (gameId === null) throw new Error("CreateGame failed: " + JSON.stringify(created));
  const topic = "game:" + gameId;
  const users = { [A.id]: A, [B.id]: B };

  // The active player selects the first available faction: the real action of the cases (200, handled true)
  async function selectFaction(asUser) {
    const view = await api("api/GaiaProject/Game/" + gameId, { token: A.accessToken });
    const active = users[view.json?.activePlayer?.id];
    const mine = await api("api/GaiaProject/Game/" + gameId, { token: active.accessToken });
    const select = mine.json.activePlayer.availableActions.find((a) => a.type === 1);
    const race = select.interactionState.availableRaces[0];
    const who = asUser ?? active;
    const res = await api("api/GaiaProject/Action/" + gameId, { token: who.accessToken, method: "POST", body: { Type: 1, Race: race } });
    return { active: active.id, res };
  }
  // The creator goes back to the state after the first action, so the second player can select a faction again
  async function rollback() {
    const res = await api("api/GaiaProject/RollbackGameAtAction/" + gameId + "?actionId=1", { token: A.accessToken });
    await sleep(1500);
    return res;
  }
  const names = () => Object.keys(L);
  const allSubscribed = () => names().every((n) => L[n].status === "SUBSCRIBED");
  const counts = () => Object.fromEntries(names().map((n) => [n, L[n].events.length]));
  // Runs the trigger, then waits until the listeners (all by default) hold a new message, or the time is up
  async function receive(trigger, who = names(), ms = 5000) {
    const before = counts();
    const result = await trigger();
    const got = await until(() => who.every((n) => L[n].events.length > before[n]), ms);
    return { got, result, payloads: Object.fromEntries(who.map((n) => [n, L[n].events.slice(before[n])])) };
  }
  const only = (payloads) => Object.values(payloads).every((p) => p.length > 0 && p.every((x) => x.gameId === gameId));

  clients.A = await signedInClient(A);
  clients.B = await signedInClient(B);
  clients.C = await signedInClient(C);
  L.A = keepAlive(clients.A, topic, A.id);
  L.B = keepAlive(clients.B, topic, B.id);
  L.C = keepAlive(clients.C, topic, C.id);
  await until(allSubscribed, 15000);

  // 1: a client with no session is refused
  try {
    signedOut = createClient(apiUrl, publishableKey, { auth: { persistSession: false } });
    const statuses = [];
    const channel = signedOut.channel(topic, { config: { private: true } });
    channel.subscribe((status, err) => statuses.push([status, err?.message ?? null]));
    await until(() => statuses.some(([s]) => s === "CHANNEL_ERROR" || s === "SUBSCRIBED"), 10000);
    check(1, statuses.some(([s]) => s === "CHANNEL_ERROR") && !statuses.some(([s]) => s === "SUBSCRIBED"), statuses);
  } catch (e) {
    check(1, false, String(e));
  }

  // 2: presence, and a leaving client disappears
  try {
    const seeEachOther = await until(() => L.A.presence.includes(B.id) && L.B.presence.includes(A.id), 10000);
    const before = { A: L.A.presence, B: L.B.presence };
    await L.B.stop();
    const gone = await until(() => !L.A.presence.includes(B.id), 10000);
    check(2, seeEachOther && gone && L.A.presence.includes(A.id), { before, afterLeave: L.A.presence });
    L.B = keepAlive(clients.B, topic, B.id);
    await until(allSubscribed, 15000);
  } catch (e) {
    check(2, false, String(e));
  }

  // 3: a real action, and Game/{id} asked at that moment shows its result
  try {
    let seen = null;
    const r = await receive(async () => selectFaction(), ["A", "B"]);
    if (r.got) {
      const view = await api("api/GaiaProject/Game/" + gameId, { token: A.accessToken });
      seen = view.json?.players?.find((p) => p.id === r.result.active)?.raceId ?? null;
    }
    check(3, r.result.res.status === 200 && r.result.res.json?.handled === true && r.got && only(r.payloads) && seen !== null, { ...r, seen });
  } catch (e) {
    check(3, false, String(e));
  }

  // 4: a rollback by the creator
  try {
    const r = await receive(async () => rollback(), ["A", "B"]);
    check(4, r.result.status === 204 && r.got && only(r.payloads), r);
  } catch (e) {
    check(4, false, String(e));
  }

  // 5: a refused action (by the player who is not active) announces nothing
  try {
    const subscribed = allSubscribed();
    const before = counts();
    const view = await api("api/GaiaProject/Game/" + gameId, { token: A.accessToken });
    const activeId = view.json.activePlayer.id;
    const notActive = activeId === A.id ? B : A;
    const active = users[activeId];
    const mine = await api("api/GaiaProject/Game/" + gameId, { token: active.accessToken });
    const race = mine.json.activePlayer.availableActions.find((a) => a.type === 1).interactionState.availableRaces[0];
    const res = await api("api/GaiaProject/Action/" + gameId, { token: notActive.accessToken, method: "POST", body: { Type: 1, Race: race } });
    await sleep(2000);
    check(5, subscribed && res.status === 200 && res.json?.handled === false && names().every((n) => L[n].events.length === before[n]), { subscribed, res, before, after: counts() });
  } catch (e) {
    check(5, false, String(e));
  }

  // 6: a client's own broadcast is not delivered to the others
  try {
    const subscribed = allSubscribed();
    const before = counts();
    const sent = await L.A.channel?.send({ type: "broadcast", event: "changed", payload: { gameId } });
    await sleep(2000);
    check(6, subscribed && names().every((n) => L[n].events.length === before[n]), { subscribed, sent, before, after: counts() });
  } catch (e) {
    check(6, false, String(e));
  }

  // 7: the user who is not a player receives "changed" too
  try {
    const r = await receive(async () => selectFaction(), ["A", "B", "C"]);
    check(7, r.result.res.json?.handled === true && r.got && only(r.payloads), r);
    await rollback();
  } catch (e) {
    check(7, false, String(e));
  }

  // 8: a refreshed session reaches the Realtime connection, and "changed" still arrives
  try {
    const old = clients.A.realtime.accessTokenValue;
    await sleep(1100); // a token made in the same second as the old one is the same token
    const { data, error } = await clients.A.auth.refreshSession();
    const fresh = data?.session?.access_token;
    const held = !error && fresh && fresh !== old && (await until(() => clients.A.realtime.accessTokenValue === fresh, 30000));
    const r = await receive(async () => selectFaction(), ["A"]);
    check(8, held && r.got && only(r.payloads), { error: error?.message, held, got: r.got });
    await rollback();
  } catch (e) {
    check(8, false, String(e));
  }

  // 9: a socket closed under the channel is recovered, and the next "changed" arrives
  try {
    const joins = L.B.joins;
    // the library keeps its WebSocket inside the phoenix socket (a private field); a missing one must not pass as "recovered"
    const conn = clients.B.realtime.socketAdapter?.socket?.conn;
    if (!conn) throw new Error("the Realtime WebSocket was not found in this supabase-js version");
    conn.close();
    const back = await until(() => L.B.joins > joins && L.B.status === "SUBSCRIBED", 20000);
    const r = await receive(async () => selectFaction(), ["B"], 20000);
    check(9, back && r.got && only(r.payloads), { back, got: r.got, status: L.B.status });
  } catch (e) {
    check(9, false, String(e));
  }
} finally {
  for (const live of Object.values(L)) await live.stop().catch(() => {});
  if (signedOut) await signedOut.removeAllChannels().catch(() => {});
  if (gameId) await rest("/games?id=eq." + gameId, { key: secret, method: "DELETE" }).catch(() => {});
  for (const u of [A, B, C]) {
    await rest("/profiles?id=eq." + u.id, { key: secret, method: "DELETE" }).catch(() => {});
    await fetch(apiUrl + "/auth/v1/admin/users/" + u.id, {
      method: "DELETE",
      headers: { apikey: secret, Authorization: "Bearer " + secret },
    }).catch(() => {});
  }
}

const total = 9;
console.log("realtime-smoke: " + passed + "/" + total + " passed");
if (failed.length > 0) {
  console.log("failed: " + failed.join(", "));
  process.exit(1);
}
process.exit(0);
