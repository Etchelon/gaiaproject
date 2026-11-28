// Helpers for scripts that talk to the local Supabase stack (Node built-ins only).
import { execFile } from "node:child_process";
import { randomBytes } from "node:crypto";
import { promisify } from "node:util";

const run = promisify(execFile);
const NOT_RUNNING = "Local Supabase is not running: npm run supabase:start";

export async function localKeys() {
  let status;
  try {
    const { stdout } = await run("npx", ["supabase", "status", "-o", "json"], { maxBuffer: 10 * 1024 * 1024 });
    status = JSON.parse(stdout);
  } catch {
    throw new Error(NOT_RUNNING);
  }
  if (!status.API_URL || !status.PUBLISHABLE_KEY || !status.SECRET_KEY) {
    throw new Error(NOT_RUNNING);
  }
  return {
    apiUrl: status.API_URL,
    publishableKey: status.PUBLISHABLE_KEY,
    secretKey: status.SECRET_KEY,
    mailpitUrl: status.MAILPIT_URL ?? "http://127.0.0.1:54324",
  };
}

async function parse(res) {
  const text = await res.text();
  let json = null;
  if (text) {
    try {
      json = JSON.parse(text);
    } catch {
      json = text;
    }
  }
  return { status: res.status, json };
}

export async function createUser(prefix) {
  const { apiUrl, publishableKey, secretKey } = await localKeys();
  const suffix = randomBytes(6).toString("hex");
  const email = `${prefix}-${suffix}@example.com`;
  const password = randomBytes(16).toString("hex");
  const created = await parse(
    await fetch(`${apiUrl}/auth/v1/admin/users`, {
      method: "POST",
      headers: { apikey: secretKey, Authorization: `Bearer ${secretKey}`, "Content-Type": "application/json" },
      body: JSON.stringify({ email, password, email_confirm: true }),
    }),
  );
  if (created.status !== 200 && created.status !== 201) {
    throw new Error(`createUser failed: ${created.status} ${JSON.stringify(created.json)}`);
  }
  const signedIn = await parse(
    await fetch(`${apiUrl}/auth/v1/token?grant_type=password`, {
      method: "POST",
      headers: { apikey: publishableKey, "Content-Type": "application/json" },
      body: JSON.stringify({ email, password }),
    }),
  );
  if (signedIn.status !== 200) {
    throw new Error(`sign in failed: ${signedIn.status} ${JSON.stringify(signedIn.json)}`);
  }
  return { id: created.json.id, email, accessToken: signedIn.json.access_token, refreshToken: signedIn.json.refresh_token };
}

export async function rest(path, { key, token, method = "GET", body, prefer } = {}) {
  const { apiUrl } = await localKeys();
  const headers = { apikey: key, Authorization: `Bearer ${token ?? key}` };
  if (body !== undefined) headers["Content-Type"] = "application/json";
  if (prefer) headers.Prefer = prefer;
  return parse(
    await fetch(`${apiUrl}/rest/v1${path}`, {
      method,
      headers,
      body: body === undefined ? undefined : JSON.stringify(body),
    }),
  );
}
