# The website, rewritten on SvelteKit — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A new website in `Frontend/Web` (SvelteKit 3, Svelte 5, remote functions, server-rendered, installable) does everything the current one does; then the current website, the React app, Auth0 and Capacitor are deleted.

**Architecture:** The browser talks only to the website's own Node server (and to Supabase for sign-in and live updates); that server calls the C# server with the user's token through remote functions. The new app is built beside the old one, stage by stage, and takes over when the two-browser play script passes on it.

**Tech Stack:** SvelteKit 3.4 + `adapter-node`, Svelte 5 (runes, experimental async), Vite 8, TypeScript 6, Tailwind 4, Bits UI, svelte-sonner, valibot, `@supabase/ssr`, pnpm 12 with a 14-day minimum release age, Playwright (the walk scripts).

**Spec:** `docs/superpowers/specs/2026-11-28-frontend-sveltekit-rewrite-design.md`. Read it before your task, and `docs/superpowers/specs/2026-11-28-frontend-facts.md` (the documentation brief: versions, APIs, sources) before writing any SvelteKit or Svelte code.

## Global Constraints

- Work on `develop/upgrade`, commit straight to it, never branch, never touch `main`, never push. Stage the paths you changed and commit with `git commit -- <paths>` or after `git add <paths>`; never `git add -A`.
- Every commit message ends with the `Co-Authored-By:` line for the Claude model you are, the one your own session's attribution notice gives.
- **The framework is newer than you remember.** Names, versions and configuration come from the facts brief and the official documentation it links (`https://svelte.dev/docs/kit/…`, `https://svelte.dev/docs/svelte/…`; plain-text versions for agents are listed in the brief). When code does not compile or behave as you expect, read the documentation page before trying variations.
- Idiomatic means the documentation's way: runes, snippets, `$app/state`, remote functions (`query`, `command`, `form`) with validated arguments, `await` in components. No stores for new state, no `load` functions or `+server` endpoints where a remote function does the job (exceptions: `/healthz`, `/auth/confirm`), no state, data or utility library.
- Every remote function checks the signed-in user itself. Only the server-only API module knows the C# server's address and routes; the browser never calls the C# server.
- Dependencies: only the spec's list (section 7). Anything more is named with its reason in your report. Installed with pnpm under the 14-day minimum release age; never loosen or bypass the age setting; if a wanted version is too young, take the newest allowed one and say so.
- No change under `Backend/`, `supabase/migrations/` or `.github/workflows/`. `supabase/config.jsonc` and `supabase/templates/` change only for the sign-in email (Task 1). The old site (`Frontend/ProjectSvelte`) is not edited before Task 5 and keeps working until then.
- The look follows the old site: same layout, colours and assets; the old components are the reference.
- Local addresses: the new site on `http://localhost:3001` until Task 5, then `http://localhost:3000`; the old site `http://localhost:3000` until Task 5; API `http://localhost:5080` (`dotnet run --project Backend/Server --launch-profile Server`); Supabase `http://127.0.0.1:54321`; sign-in mails at `http://127.0.0.1:54324`. Never port 5000.
- Supabase commands only against the local stack. Never `link`, `db push`, `--linked`. Never stop, remove or restart the stack's containers (`supabase_*_gaiaproject`). A config change is applied the way the `local-dev` skill says; if that needs a stack restart, do exactly that and wait until it is healthy again.
- A process you start is stopped before you finish; the ports you used are left free. Never run two walks at once.
- No secret in a committed file: the local stack's publishable key and addresses may be committed in the new app's local env file; nothing else.
- Each task ends with: `pnpm check` (svelte-check) → 0 errors, `pnpm build` → succeeds, and its own proof below; the report gives the built client size per route (compressed) where the task added pages.
- Do not run the `local-ci` skill inside a task (Task 7 does), and do not run or check `caffeinate`.
- If the task is too large to finish well in one go, finish a coherent part, commit it, and report exactly what is left: a partial, working, honestly reported result is the right outcome, a rushed whole is not.
- The controller pastes this section into every dispatch: it binds every task.

## Review Focus

1. A magic link opened in a different browser than the one that asked for it (a phone's mail app): sign-in must still work. → Task 1.
2. A signed-in page asked for with an expired access token in the cookie: the server refreshes the session and renders, it does not bounce to sign-in or "unauthorized". → Task 1.
3. A dropped connection, a tab switch, leaving the page, a failed session read: the seven live checks of the walk. → Task 3 (rules), Task 5 (the checks on the new site).
4. A half-built move when another player's change arrives with an identical view, or when the player's own action is still being sent: not thrown away, not double-sent. → Task 4, Task 5.
5. A spectator (signed in, not a player) and a signed-out visitor on a game page: both see the game; neither can act; the signed-out one gets no live channel. → Task 3.

---

### Task 1: Foundation

**Files:** Create `Frontend/Web/` (the SvelteKit project), `pnpm-workspace.yaml` (the workspace and the age rule), `supabase/templates/magic_link.html`; modify `supabase/config.jsonc` (the template; the site URL and redirect list gain `http://localhost:3001`), `.gitignore`.

Follow the `api-contract` skill: this task adds the new app's copy of the DTO types and its only caller of the C# routes.

**Produces (later tasks build on these; name them in your report with their paths):** the server-only API module (`api.get/post` with the user's token, error mapping); `locals.user`; a `requireUser()` for remote functions; the browser Supabase client; the layout shell (header, side menu, sign-in button, toasts); the UI primitives wrapped once (button, dialog, menu, list item, input, radio group, tabs, spinner) so pages never import Bits UI directly; the DTO types; the date and collection helpers that replace luxon and lodash where a one-liner does not.

- [ ] **Step 1:** Scaffold with the official tool (`sv create`), SvelteKit 3, TypeScript, `adapter-node`, Tailwind 4, both experimental flags, dev server on port 3001. `pnpm-workspace.yaml` at the repository root with the spec's three age settings and `Frontend/Web` as a package. Prove the age rule bites: asking for a version published less than 14 days ago fails (show the output), then leave only allowed versions.
- [ ] **Step 2:** Sign-in as the spec's section 3: `hooks.server.ts`, `locals`, the sign-in page and its `form`, `/auth/confirm`, sign-out, the email template and config. The first-login "choose a username" flow and the profile page (read and save through the server with the user's own rights).
- [ ] **Step 3:** The shell and the home page as the old site shows them; `/unauthorized`, the not-found page, `/healthz`.
- [ ] **Step 4:** The server-only API module and one real use: the home page's lists read through a `query` (whatever the old home page shows of the user's games).
- [ ] **Step 5:** Installable: manifest, icons from `Frontend/ProjectSvelte/AppIcons.zip`, meta tags, the minimal service worker of the spec's section 6.
- [ ] **Step 6: Proof.** A script `scripts/web-smoke.mjs` (Playwright, the style of the walk's sign-in step): asks for a link, reads it from the mail catcher, opens it **in a second browser context** and is signed in there; `curl` of `/profile` with that context's cookies returns HTML containing the username; with the access-token cookie's expiry forced into the past the same request still renders; `/healthz` → `ok`; the manifest is served and names both icon sizes; a signed-out request for `/profile` is redirected to sign-in. `pnpm check`, `pnpm build`.
- [ ] **Step 7: Commit** (`feat(web): a SvelteKit foundation beside the old site: sign-in on the server, the shell, the installable manifest`). The message ends with your own `Co-Authored-By:` line.

### Task 2: Lists and new game

**Files:** under `Frontend/Web/src` only (routes `/games`, `/new-game`; `games.remote.ts`, `users.remote.ts`).

Follow the `api-contract` skill for every C# route this task starts calling.

- [ ] **Step 1:** The user's games and all games (active and finished), list items as the old ones (`src/games/` of the old site), "load more" on the paged route. Server-rendered.
- [ ] **Step 2:** New game: the form of the old page (players search, options, balancing method, the date fields), as a `form` or `command`; on success the browser goes to the new game's page (a placeholder page until Task 3).
- [ ] **Step 3: Proof.** Extend `scripts/web-smoke.mjs`: two users; one creates a game with the other through the page; both see it in their lists; the server-rendered HTML of `/games` contains the game's name. `pnpm check`, `pnpm build`.
- [ ] **Step 4: Commit** (`feat(web): game lists and the new-game page`). The message ends with your own `Co-Authored-By:` line.

### Task 3: The game page, read-only and live

**Files:** under `Frontend/Web/src` only (route `/game/[id]`, the board, logs, turn order, status bar, layouts; `game.remote.ts`; the live service).

Follow the `api-contract` skill for the game view's types.

- [ ] **Step 1:** The game query (`Game/{id}` for the viewer) and the server-rendered page: everything the old game page shows without interaction (`game-board/`, `logs/`, `turn-order/`, `status-bar/`, `desktop/`, `mobile/` of the old site), components ported one for one, in runes.
- [ ] **Step 2:** The live service by the rules of `docs/superpowers/specs/2026-11-28-backend-step5-realtime-design.md` section 3 and the old site's `GamePageLive.service.ts` and `GameFetchQueue.ts` (they are the reference implementation, with the fixes of the step 5 review in them): private channel, presence and the online dots, our own recovery, nothing after the page is left, no re-fetch on a tab switch, "fetch" = refresh the game query, an equal view changes nothing on screen.
- [ ] **Step 3: Proof.** Extend `scripts/web-smoke.mjs`: a game made through the API is opened by a player, a spectator and a signed-out visitor: all three get the server-rendered board (the HTML contains a player's name and the round); a real action posted through the API (as `scripts/realtime-smoke.mjs` does) shows on the player's and the spectator's open pages within 5 seconds without a reload; the signed-out page opens no Realtime join. `pnpm check`, `pnpm build`; report the game route's client size.
- [ ] **Step 4: Commit** (`feat(web): the game page, server-rendered and live`). The message ends with your own `Co-Authored-By:` line.

### Task 4: The game page, interactive

**Files:** under `Frontend/Web/src` only (the workflows, the dialogs, the action and rollback commands, notes, settings).

- [ ] **Step 1:** The workflows of the old site (`game-page/workflows/`: the base class, setup phase, rounds phase) as plain classes holding `$state`: same states, same transitions, same texts, no rxjs. The interactive board states (what can be clicked, when) as `$derived` from the workflow and the view.
- [ ] **Step 2:** The dialogs (`game-page/dialogs/`), the action commands (`Action/{id}`), rollback, player notes and settings, each a `command` or `form` that refreshes the game query; the "loading" marks and the rules of the old fetch queue about a player's own action (the mover never depends on the channel; an action is never sent twice).
- [ ] **Step 3: Proof.** With two browsers on the new site (a short script in the style of the walk's round step, or the walk's own steps pointed at port 3001 if that is quicker): a game is created, both players pick factions and place their first structures, a round's first actions are played, one rollback is made by the creator; each move shows on the other page without a reload. `pnpm check`, `pnpm build`; report the game route's client size.
- [ ] **Step 4: Commit** (`feat(web): playing a game on the new site: workflows, dialogs, actions`). The message ends with your own `Co-Authored-By:` line.

### Task 5: Switch-over

**Files:** `scripts/walk/` and `scripts/web-smoke.mjs`; delete `Frontend/ProjectSvelte/`, `Frontend/Portal/`; root `package.json`, lock files; `Frontend/Web` (port); `supabase/config.jsonc` (site URL back to port 3000); `.claude/skills/` (`local-dev`, `local-ci`, `api-contract`, `dev-flow` and its review prompts); `README.md`; `.gitignore`.

Follow the `api-contract` skill: the DTO types' only home is now the new app; the skill must say so.

- [ ] **Step 1:** Port the walk to the new site: all 12 steps and the 7 live checks, same intent, new selectors (prefer roles and visible text over structure). Run `walk` and `walk:full` against the new site on port 3001 until both exit 0. A check that cannot be ported as it is (for example one that counted `Game/{id}` requests from the browser, which no longer exist) is re-expressed on what the new site does (the remote function's request), never dropped; say which.
- [ ] **Step 2:** Only then: the new site moves to port 3000; `Frontend/ProjectSvelte` (with its `android` and `ios` folders) and `Frontend/Portal` are deleted; the root moves to pnpm (scripts keep their names: `pnpm walk`, `pnpm walk:full`, `pnpm supabase:*`, `pnpm container:smoke`, `pnpm recording:add`), the `package-lock.json` files go, the age rule covers the root's tools too. `git grep -n -i -e auth0 -e capacitor -e ionic -e lodash -e luxon -e rxjs -e signalr -- . ':!docs' ':!pnpm-lock.yaml'` → nothing, or only lines that say these are gone.
- [ ] **Step 3:** Skills and README say what is true: how to run the new site, pnpm, the proofs (`web-smoke`, the walk), where the DTO types live, the website's settings (`src/env.ts`), that the website needs a Node host, that the two GitHub workflows still describe the old Azure deployment of a folder that no longer exists.
- [ ] **Step 4: Proof.** From a clean install (`pnpm install --frozen-lockfile`): `pnpm check`, `pnpm build`; `pnpm walk` → exits 0; `pnpm walk:full` → a whole game ends; `node scripts/web-smoke.mjs`, `node scripts/api-smoke.mjs`, `node scripts/realtime-smoke.mjs` → all pass; `dotnet test` of both test projects → all pass (nothing under `Backend/` changed).
- [ ] **Step 5: Commit** (`feat!: the SvelteKit site takes over; the old Svelte app, the React app, Auth0 and Capacitor are deleted`). The message ends with your own `Co-Authored-By:` line.

### Task 6: The known faults

**Files:** under `Frontend/Web/src`; `scripts/walk/` for a check per fault.

- [ ] **Step 1:** For each fault of the spec's section 9, first show it or show it cannot occur on the new site (a walk check or a short script that fails while the fault exists): the covered "sort incomes" box of the second player; the notification timer multiplying at every return to the tab; the throw to "unauthorized" when a token cannot be read for a moment; a terraform action or booster the player cannot pay for leaving them stuck with only "abort"; colonize offering planets the player cannot afford.
- [ ] **Step 2:** Fix each in the website. **If a fix needs the C# server's rules or answers to change, do not change them: stop that fault there and report what the server answers, what the page needs, and the smallest server change that would do.**
- [ ] **Step 3: Proof.** Each check now passes; `pnpm walk` → exits 0; `pnpm check`, `pnpm build`.
- [ ] **Step 4: Commit** (`fix(web): the known page and game-flow faults`). The message ends with your own `Co-Authored-By:` line.

### Task 7: Size, images, versions, and the standard checks

**Files:** `Frontend/Web`; `.claude/skills/local-ci/SKILL.md` if its website steps need correcting.

- [ ] **Step 1:** Measure the built client per route (compressed) and what each dependency costs; remove or lazy-load what a route does not need; the game page's code loads only on the game page. Report before and after, and the old site's 1.17 MB main script as the reference.
- [ ] **Step 2:** Images under the new app's static assets: converted to a modern format at sensible sizes where nothing visible is lost; the font as woff2. Report the folder's size before and after.
- [ ] **Step 3:** `pnpm outdated` → everything at the newest version the age rule allows (TypeScript on 6.x); `pnpm audit` → report what remains and why.
- [ ] **Step 4:** Run the `local-ci` skill exactly as written on the range from this plan's base commit (the controller names it) to HEAD and report its table; then `pnpm walk` once more → exits 0.
- [ ] **Step 5: Commit** (`perf(web): smaller client code and assets; versions current`). The message ends with your own `Co-Authored-By:` line.
