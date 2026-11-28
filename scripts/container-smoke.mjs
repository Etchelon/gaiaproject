// Builds the server image and runs it against the local Supabase stack (needs Docker and the stack).
// Starts containers named gaiaproject-smoke-<case> and removes each by that exact name, whatever happened.
import { execFile, spawn } from "node:child_process";
import { dirname, resolve } from "node:path";
import { fileURLToPath } from "node:url";
import { promisify } from "node:util";
import { createUser, localKeys } from "./local-supabase.mjs";

const exec = promisify(execFile);
const root = resolve(dirname(fileURLToPath(import.meta.url)), "..");
const IMAGE = "gaiaproject-server:smoke";
const BASE = "http://localhost:5081";
const ALLOWED = "https://game.example";
const names = new Set();
const failed = [];

const sleep = (ms) => new Promise((r) => setTimeout(r, ms));
const docker = (...args) => exec("docker", args, { maxBuffer: 64 * 1024 * 1024 });
const fail = (n, detail) => {
  console.error(`container-smoke: case ${n} failed: ${detail}`);
  if (!failed.includes(n)) failed.push(n);
};

async function remove(name) {
  await docker("rm", "-f", name).catch(() => {});
}

// Starts gaiaproject-smoke-<name> (settings = environment variables, port = "host:container" or none)
async function start(name, settings, port) {
  const full = `gaiaproject-smoke-${name}`;
  names.add(full);
  await remove(full);
  const args = ["run", "-d", "--name", full];
  if (port) args.push("-p", port);
  for (const [k, v] of Object.entries(settings)) if (v !== undefined) args.push("-e", `${k}=${v}`);
  await docker(...args, IMAGE);
  return full;
}

const logs = async (name) => {
  const { stdout, stderr } = await docker("logs", name);
  return stdout + stderr;
};

async function waitFor(fn, ms) {
  const end = Date.now() + ms;
  for (;;) {
    const value = await fn().catch(() => null);
    if (value) return value;
    if (Date.now() > end) return null;
    await sleep(300);
  }
}

const healthy = (base) => waitFor(async () => (await fetch(`${base}/healthz`)).status === 200, 30000);

function child(script, env) {
  return new Promise((done) => {
    const p = spawn("node", [resolve(root, "scripts", script)], { cwd: root, env: { ...process.env, ...env }, stdio: ["ignore", "pipe", "pipe"] });
    let out = "";
    p.stdout.on("data", (d) => (out += d));
    p.stderr.on("data", (d) => (out += d));
    p.on("close", (code) => done({ code, out }));
  });
}

async function attempt(n, fn) {
  try {
    await fn();
  } catch (e) {
    fail(n, e.message);
  }
}

try {
  const { secretKey } = await localKeys();
  const settings = {
    Database__ProjectUrl: "http://host.docker.internal:54321",
    Database__SecretKey: secretKey,
    Authentication__ValidIssuer: "http://127.0.0.1:54321/auth/v1",
    App__AllowedOrigins: ALLOWED,
  };

  console.log("container-smoke: building " + IMAGE);
  try {
    await docker("build", "-t", IMAGE, root);
  } catch (e) {
    throw new Error(`the image did not build: ${String(e.stderr ?? e.message).split("\n").filter(Boolean).slice(-6).join(" | ")}`);
  }

  // Cases 1 to 5: the main container
  const main = await start("1", settings, "5081:8080");
  const up = await healthy(BASE);
  if (!up) fail(1, `/healthz did not answer 200 within 30 seconds; log: ${(await logs(main)).slice(-600)}`);
  else {
    for (const [n, script] of [[2, "api-smoke.mjs"], [3, "realtime-smoke.mjs"]]) {
      await attempt(n, async () => {
        const { code, out } = await child(script, { API_BASE_URL: BASE });
        if (code !== 0) fail(n, `${script} exited ${code}: ${out.trim().split("\n").slice(-6).join(" | ")}`);
      });
    }
    await attempt(4, async () => {
      const from = async (origin) => (await fetch(`${BASE}/healthz`, { headers: { Origin: origin } })).headers.get("access-control-allow-origin");
      const allowed = await from(ALLOWED);
      const refused = await from("http://localhost:3000");
      if (allowed !== ALLOWED) fail(4, `${ALLOWED} got Access-Control-Allow-Origin ${allowed}`);
      if (refused !== null) fail(4, `http://localhost:3000 got Access-Control-Allow-Origin ${refused}`);
    });
    await attempt(5, async () => {
      const uid = (await docker("exec", main, "id", "-u")).stdout.trim();
      if (uid === "0") fail(5, "the process runs as root");
      const found = (await docker("exec", main, "sh", "-c", "find / -name appsettings.Development.json -not -path '/proc/*' 2>/dev/null; true")).stdout.trim();
      if (found) fail(5, `the image holds ${found}`);
    });
  }
  await remove(main);

  // Case 6: a missing or bad setting stops the start, and the log names it
  const bad = [
    ["secret", "Database__SecretKey", { Database__SecretKey: "" }],
    ["notaurl", "Database__ProjectUrl", { Database__ProjectUrl: "not-a-url" }],
    ["plainhttp", "Database__ProjectUrl", { Database__ProjectUrl: "http://example.com" }],
    ["origins", "App__AllowedOrigins", { App__AllowedOrigins: undefined }],
  ];
  for (const [label, spelling, change] of bad) {
    await attempt(6, async () => {
      const name = await start(`6-${label}`, { ...settings, ...change });
      const state = await waitFor(async () => {
        const { stdout } = await docker("inspect", "-f", "{{.State.Status}} {{.State.ExitCode}}", name);
        const [status, code] = stdout.trim().split(" ");
        return status === "exited" ? Number(code) : null;
      }, 10000);
      if (state === null) fail(6, `${label}: the container had not exited after 10 seconds`);
      else if (state === 0) fail(6, `${label}: the container exited with code 0`);
      const log = await logs(name);
      if (!log.includes(spelling)) fail(6, `${label}: the log does not hold ${spelling}: ${log.slice(-400)}`);
      await remove(name);
    });
  }

  // Case 7: PORT
  await attempt(7, async () => {
    const name = await start("7", { ...settings, PORT: "9090" }, "5081:9090");
    if (!(await healthy(BASE))) fail(7, `/healthz did not answer on PORT=9090; log: ${(await logs(name)).slice(-600)}`);
    await remove(name);
  });

  // Case 8: a wrong issuer starts, and a refused signed-in request says why in the log
  await attempt(8, async () => {
    const name = await start("8", { ...settings, Authentication__ValidIssuer: "https://wrong.example/auth/v1" }, "5081:8080");
    if (!(await healthy(BASE))) return fail(8, `/healthz did not answer; log: ${(await logs(name)).slice(-600)}`);
    const before = (await logs(name)).length;
    const user = await createUser("container-smoke");
    const res = await fetch(`${BASE}/api/Users/CountUnreadNotifications`, { headers: { Authorization: `Bearer ${user.accessToken}` } });
    if (res.status !== 401) fail(8, `a signed-in request got ${res.status}, expected 401`);
    const added = await waitFor(async () => {
      const added = (await logs(name)).slice(before);
      return /IDX10205|Failed to validate the token/.test(added) ? added : null;
    }, 5000);
    if (!added) fail(8, "the log gained no line saying why the token was refused");
    await remove(name);
  });

  const { stdout } = await docker("image", "inspect", "-f", "{{.Size}}", IMAGE);
  console.log(`container-smoke: image ${IMAGE} is ${(Number(stdout) / 1e6).toFixed(0)} MB`);
} catch (e) {
  fail("setup", e.message);
} finally {
  for (const name of names) await remove(name);
}

if (failed.length) {
  console.error(`container-smoke: ${failed.length} failed (cases ${failed.join(", ")})`);
  process.exit(1);
}
console.log("container-smoke: 8 of 8 cases passed");
