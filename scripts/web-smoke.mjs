// The new website's foundation smoke (Frontend/Web, on http://localhost:3001 until the switch-over): sign-in by
// mail with the link opened in another browser, the profile rendered on the server, a session whose access token
// ran out, the health address, the installable manifest, a signed-out visit. Needs the local Supabase, the API on
// http://localhost:5080 and the website running (pnpm dev in Frontend/Web). Usage: node scripts/web-smoke.mjs
import { execFileSync } from "node:child_process";
import fs from "node:fs";
import { fileURLToPath } from "node:url";
import { chromium } from "playwright";

const WEB = process.env.WEB_URL ?? "http://localhost:3001";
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

// The session cookie (possibly in chunks .0, .1, ...) with its expires_at moved into the past: the access token it
// holds is then treated as run out, and the server must refresh the session with the refresh token.
function expiredSessionCookie(cookies) {
  const chunks = cookies.filter(isAuthCookie).sort((a, b) => a.name.localeCompare(b.name, "en", { numeric: true }));
  const name = chunks[0].name.replace(/\.\d+$/, "");
  const raw = chunks.map((c) => c.value).join("");
  const session = JSON.parse(Buffer.from(raw.replace(/^base64-/, ""), "base64url").toString("utf8"));
  session.expires_at = Math.floor(Date.now() / 1000) - 60;
  const others = cookies.filter((c) => !isAuthCookie(c));
  return cookieHeader([...others, { name, value: "base64-" + Buffer.from(JSON.stringify(session)).toString("base64url") }]);
}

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
  check("the signed-out home lists everybody's games", home.status === 200 && home.body.includes("Ongoing games"));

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

  const expired = curl("/profile", expiredSessionCookie(cookies));
  check(
    "with the access token's expiry in the past, the same request still renders (and refreshes the session)",
    expired.status === 200 && expired.body.includes(username) && /set-cookie: sb-[^=]+-auth-token/.test(expired.headers),
    expired.status + "\n" + expired.headers
  );

  // the home page's list, read from the C# server through a query
  await second.goto(WEB + "/");
  await second.getByText("Waiting for you").waitFor({ timeout: 10000 });
  await second.waitForLoadState("networkidle");
  check("the signed-in home lists the games waiting for the user", true);

  // a second user, signed in the ordinary way in a context of its own, with a username
  const friend = await browser.newContext();
  const friendPage = await friend.newPage();
  current = friendPage;
  const friendEmail = "web-smoke-" + Date.now().toString(36) + "b@example.com";
  const friendName = "friend" + Date.now().toString(36);
  await friendPage.goto(WEB + "/login");
  await friendPage.waitForLoadState("networkidle");
  const friendSince = new Date(Date.now() - 1000);
  await friendPage.getByLabel("Your email").fill(friendEmail);
  await friendPage.getByRole("button", { name: "Send me a sign-in link" }).click();
  await friendPage.getByText("Check your inbox for the sign-in link.").waitFor({ timeout: 10000 });
  await friendPage.goto(await signInLink(friendEmail, friendSince));
  await friendPage.waitForURL(WEB + "/profile", { timeout: 10000 });
  await friendPage.waitForLoadState("networkidle");
  await friendPage.getByLabel("Choose your username").fill(friendName);
  await friendPage.getByRole("button", { name: "Save" }).click();
  await friendPage.getByText("Profile updated!").waitFor({ timeout: 10000 });

  // the first user creates a game with the second through the new-game page
  const gameName = "Smoke game " + Date.now().toString(36);
  current = second;
  await second.goto(WEB + "/games");
  await second.waitForLoadState("networkidle");
  await second.getByRole("link", { name: "New game" }).click();
  await second.waitForURL(WEB + "/new-game");
  await second.waitForLoadState("networkidle");
  check("Start stays disabled until a player and a name are given", await second.getByRole("button", { name: "Start" }).isDisabled());
  await second.getByRole("button", { name: "Search Player" }).click();
  await second.getByLabel("Search players").fill(friendName);
  await second.getByRole("button", { name: friendName, exact: true }).click();
  await second.getByRole("button", { name: "Done" }).click();
  await second.getByPlaceholder("Choose a game name (required)").fill(gameName);
  await second.getByRole("button", { name: "Start" }).click();
  await second.waitForURL(/\/game\/[0-9a-f]+$/, { timeout: 15000 });
  const gameId = second.url().split("/").pop();
  check("the new game is created and the browser goes to its page", (await second.content()).includes(gameId));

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
  current = second;

  // sign out from the side menu
  await second.getByRole("button", { name: "Open the menu" }).click();
  await second.getByRole("button", { name: "Sign out" }).click();
  await second.getByText("Welcome to Star Gate!").waitFor({ timeout: 10000 });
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
