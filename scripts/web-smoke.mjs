// The new website's foundation smoke (Frontend/Web, on http://localhost:3000): sign-in by
// mail with the link opened in another browser, the profile rendered on the server, a session whose access token
// ran out, the health address, the installable manifest, a signed-out visit, the lists and the new-game page, and the
// game page: server-rendered for a player, a spectator and a signed-out visitor, live for the first two. Needs the local
// Supabase, the API on http://localhost:5080 and the website running (pnpm dev in Frontend/Web).
// Usage: node scripts/web-smoke.mjs
import { execFileSync } from "node:child_process";
import fs from "node:fs";
import { fileURLToPath } from "node:url";
import { chromium } from "playwright";

const WEB = process.env.WEB_URL ?? "http://localhost:3000";
const API = process.env.API_BASE_URL ?? "http://localhost:5080";
const MAIL = "http://127.0.0.1:54324";
// Screenshots of a failure land in .web-smoke/ at the repository root (git-ignored).
const OUT = fileURLToPath(new URL("../.web-smoke", import.meta.url));

let passed = 0;
function check(name, ok, detail = "") {
  if (!ok) throw new Error(`${name} FAILED${detail ? ": " + detail : ""}`);
  passed++;
  console.log("ok " + passed + " - " + name);
}

// curl, as a client without a browser would ask: returns the status line, the headers and the body.
function curl(path, cookie) {
  const args = ["-s", "-i", WEB + path];
  if (cookie) args.push("-H", "Cookie: " + cookie);
  const out = execFileSync("curl", args, { encoding: "utf8", maxBuffer: 16 * 1024 * 1024 });
  const at = out.indexOf("\r\n\r\n");
  return { status: Number(out.split(" ")[1]), headers: out.slice(0, at).toLowerCase(), body: out.slice(at + 4) };
}

async function signInLink(email, since) {
  for (let i = 0; i < 40; i++) {
    const found = await (await fetch(MAIL + "/api/v1/search?query=" + encodeURIComponent("to:" + email))).json();
    const message = (found.messages ?? []).find((m) => new Date(m.Created) > since);
    if (message) {
      const full = await (await fetch(MAIL + "/api/v1/message/" + message.ID)).json();
      const link = (full.HTML ?? "").match(/href="([^"]*\/auth\/confirm[^"]*)"/);
      if (!link) throw new Error("the mail to " + email + " has no /auth/confirm link");
      return link[1].replaceAll("&amp;", "&");
    }
    await new Promise((r) => setTimeout(r, 500));
  }
  throw new Error("no mail for " + email);
}

const cookieHeader = (cookies) => cookies.map((c) => c.name + "=" + c.value).join("; ");
const isAuthCookie = (c) => /^sb-.+-auth-token(\.\d+)?$/.test(c.name);

// The session held by the cookie (possibly in chunks .0, .1, ...): its name and the parsed session.
function sessionCookie(cookies) {
  const chunks = cookies.filter(isAuthCookie).sort((a, b) => a.name.localeCompare(b.name, "en", { numeric: true }));
  const name = chunks[0].name.replace(/\.\d+$/, "");
  const raw = chunks.map((c) => c.value).join("");
  return { name, session: JSON.parse(Buffer.from(raw.replace(/^base64-/, ""), "base64url").toString("utf8")) };
}

// The session cookie with its expires_at moved into the past: the access token it holds is then treated as run out,
// and the server must refresh the session with the refresh token.
function expiredSessionCookie(cookies) {
  const { name, session } = sessionCookie(cookies);
  session.expires_at = Math.floor(Date.now() / 1000) - 60;
  const others = cookies.filter((c) => !isAuthCookie(c));
  return cookieHeader([...others, { name, value: "base64-" + Buffer.from(JSON.stringify(session)).toString("base64url") }]);
}

// The C# API called directly with a user's access token, as scripts/realtime-smoke.mjs does.
async function api(path, token, body) {
  const headers = { Authorization: "Bearer " + token };
  if (body !== undefined) headers["Content-Type"] = "application/json";
  const res = await fetch(API + "/" + path, { method: body === undefined ? "GET" : "POST", headers, body: body === undefined ? undefined : JSON.stringify(body) });
  const text = await res.text();
  let json = text || null;
  try {
    json = text ? JSON.parse(text) : null;
  } catch {} // a plain-text answer (an error body)
  return { status: res.status, json };
}

// Signs a new user in by mail in a context of its own and gives them a username.
async function signUp(browser, prefix) {
  const context = await browser.newContext();
  const page = await context.newPage();
  current = page;
  const email = "web-smoke-" + Date.now().toString(36) + prefix + "@example.com";
  const name = prefix + Date.now().toString(36);
  await page.goto(WEB + "/login");
  await page.waitForLoadState("networkidle");
  const since = new Date(Date.now() - 1000);
  await page.getByLabel("Your email").fill(email);
  await page.getByRole("button", { name: "Send me a sign-in link" }).click();
  await page.getByText("Check your inbox for the sign-in link.").waitFor({ timeout: 10000 });
  await page.goto(await signInLink(email, since));
  await page.waitForURL(WEB + "/profile", { timeout: 10000 });
  await page.waitForLoadState("networkidle");
  await page.getByLabel("Choose your username").fill(name);
  await page.getByRole("button", { name: "Save" }).click();
  await page.getByText("Profile updated!").waitFor({ timeout: 10000 });
  return { context, page, name };
}

// Records a page's Realtime sockets and whether the game's channel was joined (the server's ok to the join).
function watchRealtime(page, gameId) {
  const seen = { sockets: 0, joined: false };
  page.on("websocket", (ws) => {
    if (!ws.url().includes("/realtime/")) return;
    seen.sockets++;
    ws.on("framereceived", ({ payload }) => {
      const text = String(payload);
      if (text.includes('"phx_reply"') && text.includes("realtime:game:" + gameId) && text.includes('"ok"')) seen.joined = true;
    });
  });
  return seen;
}

const RACES = ["", "Terrans", "Lantids", "Taklons", "Ambas", "Gleens", "Xenos", "Ivits", "HadschHallas", "Bescods", "Firaks", "Geodens", "BalTaks", "Nevlas", "Itars"];

const browser = await chromium.launch();
const asker = await browser.newContext();
const opener = await browser.newContext();
const page = await asker.newPage();
let current = page;
try {
  // the health address and the manifest
  const health = curl("/healthz");
  check("/healthz answers ok", health.status === 200 && health.body.trim() === "ok", health.status + " " + health.body);
  const home = curl("/");
  check("pages link the manifest", home.body.includes('rel="manifest"'));
  const manifest = curl("/manifest.webmanifest");
  const sizes = manifest.status === 200 ? JSON.parse(manifest.body).icons.map((i) => i.sizes) : [];
  check("the manifest is served and names both icon sizes", sizes.includes("192x192") && sizes.includes("512x512"), JSON.stringify(sizes));

  // signed out
  const signedOut = curl("/profile");
  check("a signed-out /profile is redirected to sign-in", [302, 303, 307].includes(signedOut.status) && /\nlocation: \/login\r?\n/.test(signedOut.headers + "\n"), signedOut.status + "\n" + signedOut.headers);
  const signedOutNew = curl("/new-game");
  check("a signed-out /new-game is redirected to sign-in on the server", [302, 303, 307].includes(signedOutNew.status) && /\nlocation: \/login\r?\n/.test(signedOutNew.headers + "\n"), signedOutNew.status + "\n" + signedOutNew.headers);
  check("the signed-out home lists everybody's games", home.status === 200 && home.body.includes("Games in progress") && (home.body.includes('href="/game/') || home.body.includes("Nothing here!")));

  // ask for a link in one browser...
  const email = "web-smoke-" + Date.now().toString(36) + "@example.com";
  const username = "smoke" + Date.now().toString(36);
  await page.goto(WEB + "/login");
  await page.waitForLoadState("networkidle"); // hydrated: the form submits without a page reload
  const since = new Date(Date.now() - 1000);
  await page.getByLabel("Your email").fill(email);
  await page.getByRole("button", { name: "Send me a sign-in link" }).click();
  await page.getByText("Check your inbox for the sign-in link.").waitFor({ timeout: 10000 });
  check("the sign-in form sends a link", true);
  const link = await signInLink(email, since);

  // ...and open it in another
  const second = await opener.newPage();
  current = second;
  await second.goto(link);
  await second.waitForURL(WEB + "/profile", { timeout: 10000 });
  await second.waitForLoadState("networkidle");
  check("the link opened in a second browser signs it in (first login: the profile page)", await second.getByText("It's your first login").isVisible());
  check("the browser that asked is still signed out", !(await asker.cookies()).some(isAuthCookie));

  // the first login: choose a username, saved through the website's server
  await second.getByLabel("Choose your username").fill(username);
  await second.getByLabel("Your first name").fill("Smoke");
  await second.getByRole("button", { name: "Save" }).click();
  await second.getByText("Profile updated!").waitFor({ timeout: 10000 });
  check("the profile is saved", true);

  // the server renders the profile for that browser's cookies
  const cookies = await opener.cookies(WEB);
  const profile = curl("/profile", cookieHeader(cookies));
  check("curl /profile with the second browser's cookies renders the username", profile.status === 200 && profile.body.includes(username), String(profile.status));
  check("a page rendered for a signed-in user is private, no-store", /\ncache-control: private, no-store\r?\n/.test(profile.headers + "\n"), profile.headers);

  const expired = curl("/profile", expiredSessionCookie(cookies));
  check(
    "with the access token's expiry in the past, the same request still renders (and refreshes the session)",
    expired.status === 200 && expired.body.includes(username) && /set-cookie: sb-[^=]+-auth-token/.test(expired.headers),
    expired.status + "\n" + expired.headers
  );

  // the home page's list, read from the C# server through a query
  await second.goto(WEB + "/");
  await second.getByRole("heading", { name: "Your turn" }).waitFor({ timeout: 10000 });
  await second.waitForLoadState("networkidle");
  check("the signed-in home lists the games waiting for the user", true);

  // a second user, signed in the ordinary way in a context of its own, with a username
  const { context: friend, page: friendPage, name: friendName } = await signUp(browser, "friend");

  // the first user creates a game with the second through the new-game page
  current = second;
  await second.goto(WEB + "/games");
  await second.waitForLoadState("networkidle");
  await second.getByRole("link", { name: "New game" }).click();
  await second.waitForURL(WEB + "/new-game");
  await second.waitForLoadState("networkidle");
  check("Launch game stays disabled until a player is added", await second.getByRole("button", { name: "Launch game" }).isDisabled());
  await second.getByLabel("Search players").fill(friendName);
  await second.getByRole("button", { name: friendName, exact: true }).click();

  // the name field opens with a random name; the dice button draws another; a launch with the field left empty keeps the last one
  const nameField = second.getByLabel("Game name");
  await nameField.waitFor();
  await second.waitForFunction(() => document.querySelector("#game-name")?.value.length > 0, null, { timeout: 10000 });
  let gameName = await nameField.inputValue();
  check("the Game name field opens filled with a random name", gameName.trim().length > 0, gameName);
  let changed = false;
  for (let i = 0; i < 6 && !changed; i++) {
    const before = await nameField.inputValue();
    await second.getByRole("button", { name: "Draw another name" }).click();
    try {
      await second.waitForFunction((old) => document.querySelector("#game-name")?.value !== old, before, { timeout: 3000 });
      changed = true;
    } catch {}
  }
  check("Draw another name changes the name", changed);
  gameName = await nameField.inputValue();
  await second.getByRole("button", { name: "You can give it a name instead" }).click();
  check("giving a name instead empties the field", (await nameField.inputValue()) === "");
  await second.getByRole("button", { name: "Launch game" }).click();
  await second.waitForURL(/\/game\/[a-z0-9-]+-[0-9]{6}$/, { timeout: 15000 });
  await second.getByRole("heading", { name: gameName }).waitFor({ timeout: 10000 });
  check("an empty name launches a game named after the last random name", gameName.trim().length > 0);
  check("the new game is created and the browser goes to its page", true);

  // both see it in their lists; the server renders the name in /games
  const mine = curl("/games", cookieHeader(await opener.cookies(WEB)));
  check("the creator's /games is rendered with the game's name", mine.status === 200 && mine.body.includes(gameName), String(mine.status));
  const theirs = curl("/games", cookieHeader(await friend.cookies(WEB)));
  check("the other player's /games is rendered with the game's name", theirs.status === 200 && theirs.body.includes(gameName), String(theirs.status));
  const anonymous = curl("/games");
  check("a signed-out /games is redirected to sign-in", [302, 303, 307].includes(anonymous.status) && /\nlocation: \/login\r?\n/.test(anonymous.headers + "\n"), String(anonymous.status));
  current = friendPage;
  await friendPage.goto(WEB + "/games");
  await friendPage.getByText(gameName).waitFor({ timeout: 10000 });
  check("the other player sees the game in the browser's list too", true);
  await friendPage.getByRole("link", { name: "Finished" }).click();
  await friendPage.waitForURL(WEB + "/games?kind=finished");
  await friendPage.getByText("Nothing here!").waitFor({ timeout: 10000 });
  check("the finished tab lists nothing for a new game", !(await friendPage.getByText(gameName).count()));

  // the game page: a game made through the API, opened by a player, a spectator and a signed-out visitor
  const creator = sessionCookie(await opener.cookies(WEB)).session;
  const other = sessionCookie(await friend.cookies(WEB)).session;
  const tokens = { [creator.user.id]: creator.access_token, [other.user.id]: other.access_token };
  const made = await api("api/GaiaProject/CreateGame", creator.access_token, {
    playerIds: [other.user.id],
    options: { factionSelectionMode: 1, turnOrderSelectionMode: 0, auction: false, rotateSectorsInSetup: false, mapShape: 1, startingVPs: 10, gameName: "Live smoke " + Date.now().toString(36) },
  });
  const liveId = made.json?.id;
  const liveSlug = made.json?.slug;
  if (made.status !== 200 || typeof liveId !== "string" || typeof liveSlug !== "string") throw new Error("CreateGame failed: " + JSON.stringify(made));
  const { context: spectator, page: spectatorPage } = await signUp(browser, "spect");
  const anonymousContext = await browser.newContext();
  const anonymousPage = await anonymousContext.newPage();
  const view = (await api("api/GaiaProject/Game/" + liveId, creator.access_token)).json;
  const rendered = (cookie) => {
    const res = curl("/game/" + liveSlug, cookie);
    return res.status === 200 && res.body.includes(username) && res.body.includes(friendName) && res.body.includes("Round " + view.currentRound);
  };
  check("a player gets the server-rendered board (the players' names, the round)", rendered(cookieHeader(await opener.cookies(WEB))));
  check("a spectator gets the server-rendered board", rendered(cookieHeader(await spectator.cookies(WEB))));
  check("a signed-out visitor gets the server-rendered board", rendered());

  const pages = { player: second, spectator: spectatorPage, anonymous: anonymousPage };
  const realtime = {};
  for (const [who, p] of Object.entries(pages)) {
    current = p;
    realtime[who] = watchRealtime(p, liveId);
    await p.goto(WEB + "/game/" + liveSlug);
    await p.waitForLoadState("networkidle");
    await p.evaluate(() => (window.__notReloaded = true));
  }
  const deadline = Date.now() + 15000;
  while (!(realtime.player.joined && realtime.spectator.joined) && Date.now() < deadline) await new Promise((r) => setTimeout(r, 100));
  if (!realtime.player.joined || !realtime.spectator.joined) throw new Error("the game's channel was not joined: " + JSON.stringify(realtime));

  // a real action, posted through the API by the active player: they select the first faction offered
  const activeId = view.activePlayer.id;
  const activesView = (await api("api/GaiaProject/Game/" + liveId, tokens[activeId])).json;
  const race = activesView.activePlayer.availableActions.find((a) => a.type === 1).interactionState.availableRaces[0];
  const before = { player: await second.getByText(RACES[race], { exact: true }).count(), spectator: await spectatorPage.getByText(RACES[race], { exact: true }).count() };
  const acted = await api("api/GaiaProject/Action/" + liveId, tokens[activeId], { Type: 1, Race: race });
  if (acted.json?.handled !== true) throw new Error("the action was not handled: " + JSON.stringify(acted));
  for (const who of ["player", "spectator"]) {
    current = pages[who];
    const shown = await pages[who].getByText(RACES[race], { exact: true }).first().waitFor({ timeout: 5000 }).then(() => true, () => false);
    const notReloaded = await pages[who].evaluate(() => window.__notReloaded === true);
    check("the " + who + "'s open page shows the action within 5 seconds, without a reload", before[who] === 0 && shown && notReloaded, JSON.stringify({ before: before[who], shown, notReloaded }));
  }
  current = anonymousPage;
  await anonymousPage.waitForTimeout(2000);
  check("the signed-out page opens no Realtime connection", realtime.anonymous.sockets === 0, JSON.stringify(realtime.anonymous));
  current = second;

  // sign out from the side menu
  await second.getByRole("button", { name: "Open the menu" }).click();
  await second.getByRole("button", { name: "Sign out" }).click();
  await second.getByText("Welcome to Gaia Project Online!").waitFor({ timeout: 10000 });
  check("sign-out from the menu signs the browser out", !(await opener.cookies(WEB)).some((c) => isAuthCookie(c) && c.value));

  console.log("web-smoke: " + passed + " checks passed");
} catch (e) {
  fs.mkdirSync(OUT, { recursive: true });
  await current.screenshot({ path: OUT + "/failure.png" }).catch(() => {});
  console.error(e.message);
  console.error("web-smoke: failed after " + passed + " checks (screenshot in .web-smoke/)");
  process.exitCode = 1;
} finally {
  await browser.close();
}
