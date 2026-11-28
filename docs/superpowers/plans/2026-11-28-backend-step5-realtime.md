# Backend step 5: live updates through Supabase Realtime — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** An open game page learns that the game changed from a Supabase Realtime channel and fetches its own view; SignalR, the server's lists of users and its games cache are gone.

**Architecture:** A database trigger on `games` broadcasts `changed` on the private topic `game:<id>` after every update; two policies on `realtime.messages` let signed-in users listen and say "I am here" and nothing else. The website's game page owns one channel per game, recovers it itself when it breaks, and fetches `Game/{id}` through one queue. Then the server's hub, announcer, registries and cache are deleted. At every commit the website works against the server of the same commit.

**Tech Stack:** Supabase local stack (Realtime v2.177.1, CLI through the root `package.json`), `@supabase/supabase-js` 2.50.2 as installed in `Frontend/ProjectSvelte`, Svelte 3 + TypeScript, .NET 11, xunit, Playwright (the walk scripts).

**Spec:** `docs/superpowers/specs/2026-11-28-backend-step5-realtime-design.md`. Read it before your task: "Checked on the local stack" says what the library does and does not do, and section 3 is the website's behaviour rule by rule.

## Global Constraints

- Work on `develop/upgrade`, commit straight to it, never branch, never touch `main`, never push. Stage the paths you changed, never `git add -A`.
- Every commit message ends with the `Co-Authored-By:` line for the Claude model you are, the one your own session's attribution notice gives.
- The contract of this step, verbatim: topic `game:<id>`; event `changed`; payload `{ "gameId": "<id>" }`; channels are private; the presence key is the session's user id.
- No change to the game's HTTP routes, the views, the stored format or the rules. No file under `Backend/Test/Server.Test/Snapshots/` or `Recordings/` changes, and `UPDATE_SNAPSHOTS` is never set.
- `@supabase/supabase-js` stays at the installed 2.50.2. No new npm or NuGet dependency anywhere.
- No hook for tests in product code (nothing put on `window`, no test-only branch).
- Tasks 1 to 3 touch a contract between the sides: follow the `api-contract` skill, and keep the order of this plan (the website works at every commit).
- Local addresses: API `http://localhost:5080` (`dotnet run --project Backend/Server --launch-profile Server`), website `http://localhost:3000`, Supabase API `http://127.0.0.1:54321`, Postgres `127.0.0.1:54322`. Never port 5000.
- Supabase commands only against the local stack, from the repository root. Never `link`, `db push`, `--linked`. `npm run supabase:reset` only where a task says so; do not stop the stack.
- A process you start is stopped before you finish; ports 3000 and 5080 are left free. Never run two walks at once.
- Out of scope, do not touch: `.github/workflows/`, `Dockerfile`, `README.md`, `Frontend/Portal/`.
- A task that changes `Backend/` or the database runs both test projects whole (`dotnet test ./Backend/Test/Engine.Test/ -c Release`, `dotnet test ./Backend/Test/Server.Test/ -c Release`) rather than a narrow filter: together they take under a minute, `Engine.Test` is what talks to the local database, and the count of `Server.Test` is itself a check in Task 3.
- The checks added to the walk always run in `npm run walk` (not in `walk:full`), as its reload check does.
- Do not run the `local-ci` skill inside a task, and do not run or check `caffeinate`.
- The controller pastes this section into every dispatch: it binds every task.

## Review Focus

1. A connection that drops (Wi-Fi blip, laptop asleep): the library leaves the channel dead for good; the page must keep updating. → Task 1 case 9 (the rule, in the script), Task 2 step 6 (the page, in a browser).
2. Coming back to the browser tab calls Connect again on the web: it must not fetch again, restart a half-built move or replay the turn sound. → Task 2 step 6.
3. Realtime unreachable while the HTTP API works: the mover's own page must still show the move and leave "loading". → Task 2 step 6.
4. A game deleted while its page is open, and a 401 answered as an empty object: the page goes to not-found, and never puts an empty view in the store. → Task 2 step 3 (code) and step 6.
5. A user who signs out, or a signed-out visitor, on a game page: no channel, and no recovery loop retrying a refused join for ever. → Task 2 step 4 and step 6.

---

### Task 1: The database announces, and a script proves the channel's rules

**Files:**
- Create: `supabase/migrations/<timestamp>_game_changed_broadcast.sql` (made with `npm exec -- supabase migration new game_changed_broadcast`)
- Create: `scripts/realtime-smoke.mjs`
- Modify: `scripts/local-supabase.mjs` (`createUser` also returns `refreshToken`, the sign-in answer's `refresh_token`; existing callers ignore it)
- Unchanged, proven so: `Frontend/ProjectSvelte/src/supabase/db.ts`

Follow the `api-contract` skill: both sides of the contract in this task's commit (here: the migration and the script that pins it; the website follows in Task 2).

**Interfaces:**
- Produces: the trigger and the two policies of the spec's sections 1 and 2; `node scripts/realtime-smoke.mjs` (`API_BASE_URL` as in `api-smoke`), which prints one line per failed case and exits 1 if any failed, and runs every case even after a failure.
- Produces, inside the script: a small function that keeps a channel alive by the spec's recovery rule (remove the channel and make a new one after 1, 2, 5, then every 10 seconds; `realtime.setAuth()` before each join). Task 2 writes the same rule in the website.

- [ ] **Step 1: The script first, cases 1 to 9 of the spec's section 6**, numbered as there. It imports `createUser`, `localKeys` and `rest` from `scripts/local-supabase.mjs`, and `@supabase/supabase-js` from `Frontend/ProjectSvelte/node_modules` through `createRequire` (the package's main entry; its ESM build does not load from plain node), with a clear message when it is not installed. Three users (two players, one outsider), each with a supabase-js client of its own (`persistSession: false`, then `auth.setSession({ access_token, refresh_token })`: a client without a session joins as signed-out and is refused). One game made through the API with `api-smoke`'s create command (`factionSelectionMode: 1`). No existing script makes a handled action or a successful rollback, so:
  - **the real action:** the active player (`Game/{id}` → `activePlayer.id`) posts `{ Type: 1, Race: <the first of availableRaces> }` (select a faction) to `api/GaiaProject/Action/{id}` and is answered `handled: true`; the races are in the select-faction entry of `activePlayer.availableActions[].interactionState.availableRaces` (read the same way in `Frontend/ProjectSvelte/src/game-page/workflows/utils.ts`);
  - **the rollback:** the game's **creator** calls `api/GaiaProject/RollbackGameAtAction/{id}?actionId=1` → 204 (anyone else is refused);
  - **the refused action:** the same action posted by the player who is not active → `handled: false`.
  Cases 5 and 6 first require that every listener is subscribed, or they pass for the wrong reason. Case 8: after `auth.refreshSession()` the script waits up to 30 seconds for the client's Realtime token (`client.realtime.accessTokenValue`) to equal the new access token, fails if it never does, then checks that `changed` still arrives for an action. It deletes the game (its row, through `rest` with the secret key), then the users, in a `finally`.
- [ ] **Step 2: Run it against the current server, before the migration.** Expected: case 1 passes (nobody may subscribe yet, signed-out included) and every case that needs a subscribed listener fails. Keep the output for the report.
- [ ] **Step 3: The migration.** A trigger function in `public` (returns `trigger`, `set search_path = ''`, execute revoked from `public`, `anon`, `authenticated`) calling `realtime.send(jsonb_build_object('gameId', new.id), 'changed', 'game:' || new.id, true)`; a trigger on `public.games`, after update, for each row; a select policy on `realtime.messages` for `authenticated` on topics starting with `game:`; an insert policy for `authenticated` on the same topics where `extension = 'presence'`. A short `--` comment above each object says what it is for. Apply it with `npm exec -- supabase migration up`.
- [ ] **Step 4: Run the script.** Expected: 9 of 9. Then see three cases fail for their own reason and restore each time: case 3 with the trigger dropped (by hand in `psql`, then re-created); case 6 with the insert policy made permissive; case 9 with the script's remove-and-recreate switched off. Keep the three outputs for the report.
- [ ] **Step 5: From scratch.** `npm run supabase:reset` (the local games are test games), then `npm run supabase:types` → `git diff --stat Frontend/ProjectSvelte/src/supabase/db.ts` is empty; `node scripts/rls-smoke.mjs` → 8 of 8; with the API running: `node scripts/api-smoke.mjs` → 17 of 17, `node scripts/realtime-smoke.mjs` → 9 of 9; `dotnet test ./Backend/Test/Engine.Test/ -c Release` → all pass (it uses the local database).
- [ ] **Step 6: Commit** (`feat: the database announces a changed game on a private Realtime channel`). The message ends with your own `Co-Authored-By:` line.

### Task 2: The website listens on the channel

**Files:**
- Create: the game page's live service and its fetch queue, under `Frontend/ProjectSvelte/src/game-page/` (names are yours)
- Delete: `src/utils/hub-client.ts`, `src/game-page/GamePageSignalRConnection.service.ts`
- Modify: `src/game-page/index.svelte`, `GamePage.svelte`, `GamePage.context.ts`, `store/GamePage.store.ts` (the connection state type, `executePlayerAction`, `rollbackGameAtAction`), `store/selectors.ts`, `src/utils/selectors.ts`, `src/app/index.svelte`, `src/app/App.context.ts`, `src/auth/auth-service.ts`, `src/utils/http-client.ts` (its error for a failed request carries the HTTP status, so the queue can tell a 404; nothing else about it changes), `package.json`, `package-lock.json` (`@microsoft/signalr` leaves; nothing is added)
- Modify: `scripts/walk/` (the checks of step 6)

Follow the `api-contract` skill: both sides of the contract in this task's commit (the website side of Task 1's contract; the server's hub stays, unused, until Task 3).

**Interfaces:**
- Consumes: Task 1's topic, event, payload and policies; `realtime-smoke.mjs`'s recovery function as the model of the rule.
- Produces: a game page that never talks to `hubs/gaia`. The page's context keeps giving components what they read today (`store.hubState`'s `connectionState` and `onlineUsers`, a connect and a disconnect), under names of your choice, with every reader updated.

- [ ] **Step 1: Read** the spec's section 3 and the files above. Note in your report every place that reads `connectionState` or `onlineUsers`. Before changing anything, run `npm run check` in `Frontend/ProjectSvelte` and record its error count (expected: 0).
- [ ] **Step 2: The fetch queue**, exactly the five outcomes of section 3 ("One queue for fetching the game"): one request at a time and at most one more queued; a different view is applied (close the workflow, then `gameUpdated`); an equal view only clears the "loading" marks; a failed request keeps the view and logs a warning; 404 goes to `/not-found`; an answer without a game in it (the HTTP client's `{}` after a 401 or 403) is never stored.
- [ ] **Step 3: Who asks for a fetch:** the channel on `changed`; the channel each time it becomes subscribed; the store after its own action or rollback was answered as handled.
- [ ] **Step 4: The channel**, exactly section 3 ("The channel"): Connect is safe to call any number of times; `await supabase.realtime.setAuth()` before every join; private channel, presence key = the session's user id; track presence and ask for a fetch on becoming subscribed; on `CHANNEL_ERROR`, `TIMED_OUT` or an unasked `CLOSED`: warn, remove the channel, make a new one after 1, 2, 5, then every 10 seconds; no channel and no recovery without a signed-in session (a session that ends stops the recovery); Disconnect stops pending recovery, untracks and removes the channel. The connection state follows the spec's rule. The online list is the keys of the presence state.
- [ ] **Step 5: SignalR leaves the website:** the two files, every import of `@microsoft/signalr` and of `HubClient`, the token factory handed to the hub in `AuthService`, the package (`npm uninstall @microsoft/signalr` in `Frontend/ProjectSvelte`, so the lock file follows). `git grep -n -i signalr -- Frontend/ProjectSvelte/src Frontend/ProjectSvelte/package.json` → nothing. `npm ls @supabase/supabase-js` → still 2.50.2. `npm run check` → no more errors than step 1's count; `npm run build` → succeeds.
- [ ] **Step 6: In two real browsers.** `npm run walk` → exits 0 (its round never reloads the pages, so it passes only if the channel works). Then add the checks below to the walk; they always run in `npm run walk` (not in `walk:full`), each writes a log line and **throws** on failure (the existing reload check only logs; do not copy that). Only Playwright is used, no hook in the website. What the installed Playwright (1.64) needs:
  - `page.routeWebSocket` catches only sockets opened after it is set: set it before `page.goto`, in the same step process; forward with `connectToServer()`, keep the route object to `close()` the page's side later, and block new sockets with a flag the handler reads (a route cannot be removed). Do not use `setOffline`.
  - Count Realtime sockets and joins by URL (`/realtime/`; a join is a frame whose event is `phx_join`): Vite's own socket on port 3000 is not one of them.
  - The walk's `finish()` drops log lines containing "WebSocket": word the log lines accordingly.
  - The round step finds the mover by looking at both pages: the checks speak of "the mover" and "the other player".

  The checks:
  1. **Dropped connection:** the other player's Realtime socket is closed under the page; the mover moves; the other player's page shows the move within 20 seconds without a reload.
  2. **Tab switch:** `visibilitychange` is fired three times on a subscribed page: the count of `Game/{id}` requests and of Realtime sockets and joins does not grow.
  3. **Realtime unreachable:** with the mover's Realtime socket closed and new ones blocked, the mover moves: their own page shows the move and is not left on "loading".
  4. **Deleted game:** with the page open, the game is deleted through the API and the socket dropped: the page ends on `/not-found`. (Use a game made for this check, not the walk's.)
  5. **Signed out:** (a) a signed-out browser opens the game's address: no join is sent in 30 seconds; (b) a subscribed player signs out from the menu, as `11-signout.mjs` does, and the socket is then dropped: no join is sent in the next 30 seconds.
  Each check must be seen failing once for its reason, then pass: 1 with the recovery switched off; 2 with Connect always re-making the channel; 3 without the store's own fetch; 4 without the 404 outcome; 5b with the service's session check removed (5a cannot fail today, the page never connects a signed-out visitor: say so in the report rather than forcing it). `npm run walk` → exits 0 with the checks in it.
- [ ] **Step 7:** With the API running: `node scripts/realtime-smoke.mjs` → 9 of 9; `node scripts/api-smoke.mjs` → 17 of 17 (the hub is still there).
- [ ] **Step 8: Commit** (`feat: the game page gets live updates from Supabase Realtime; SignalR leaves the website`). The message ends with your own `Co-Authored-By:` line.

### Task 3: The server loses the hub

**Files:**
- Delete: `Backend/Server/Live/` (four files), `Backend/Server/Games/IGameAnnouncer.cs`, `Backend/Test/Server.Test/PushTests.cs`, `Backend/Test/Server.Test/AnnouncementTests.cs`
- Modify: `Backend/Server/Games/GamesService.cs` (the three `Announce` calls and the method), `Backend/Server/Program.cs` (`AddSignalR`, the two registries, the announcer, `MapHub`), `Backend/Server/Auth/SignIn.cs` (the token in the query string), `Backend/Test/Server.Test/Server.Test.csproj` (`Microsoft.AspNetCore.SignalR.Client`), `Backend/Test/Server.Test/AuthorizationTests.cs` and every test helper that registers or fakes an announcer, `scripts/api-smoke.mjs` (case 4)

Follow the `api-contract` skill: both sides of the contract in this task's commit (the website stopped using the hub in Task 2; this removes the server side and everything that pins it).

**Interfaces:**
- Consumes: a website that no longer calls `hubs/gaia`.
- Produces: `hubs/gaia/negotiate` answers 404. `CachedGameDataProvider` stays registered until Task 4 (the hub was its only caller of `FlushGame`).

- [ ] **Step 1: The failing checks first.** A test of its own (not in the class of 401 cases): `POST hubs/gaia/negotiate?negotiateVersion=1` → 404, with and without a user. `api-smoke` case 4 becomes: that request answers 404 for a signed-in and a signed-out caller. Run both: they fail (401 and 200 today).
- [ ] **Step 2: Delete and unhook** everything in the list. `GamesService` keeps its three operations and loses the announcement; the logger stays only if something still logs.
- [ ] **Step 3:** `git grep -n -i -e signalr -e IGameAnnouncer -e ActiveGamesRegistry -e ActiveUsersRegistry -e GaiaHub -- Backend scripts` → nothing. `dotnet build Backend/Backend.sln -c Release` → 0 errors. `dotnet test ./Backend/Test/Server.Test/ -c Release` → all pass; report the count before and after (the deleted classes' tests leave, the new one arrives; no other test may disappear). `dotnet test ./Backend/Test/Engine.Test/ -c Release` → all pass.
- [ ] **Step 4: For real,** with the API and the website running: `node scripts/api-smoke.mjs` → 17 of 17; `node scripts/realtime-smoke.mjs` → 9 of 9; `node scripts/recording-smoke.mjs` → 5 of 5; `npm run walk` → exits 0 (Task 2's checks are part of it).
- [ ] **Step 5: Commit** (`refactor!: the SignalR hub, its announcer and its registries are gone`). The message ends with your own `Co-Authored-By:` line.

### Task 4: The games cache goes

**Files:**
- Delete: `Backend/Libraries/Engine/DataAccess/CachedGameDataProvider.cs`
- Modify: `Backend/Server/Program.cs` (`IProvideGameData` is `SupabaseGameDataProvider`; `AddMemoryCache` leaves), `Backend/Libraries/Engine/Engine.csproj` (the caching package reference, if it has one and nothing else uses it), `scripts/api-smoke.mjs` (a new case 18)

**Interfaces:**
- Produces: every read of a game reads the database.

- [ ] **Step 1: The failing case first.** `api-smoke` case 18: a game is read through `Game/{id}`, its row is then deleted straight in the database (the secret key, as a second server would), and `Game/{id}` is read again → 404. The case makes a game of its own with the script's create command (case 17 has already deleted the shared one) and deletes its row with `rest("/games?id=eq.<id>", { key: secret, method: "DELETE" })`. Run against the current server: it fails (the cached game is answered).
- [ ] **Step 2: Remove the cache.** `git grep -n -e CachedGameDataProvider -e IMemoryCache -e AddMemoryCache -- Backend` → nothing.
- [ ] **Step 3:** `dotnet build Backend/Backend.sln -c Release` → 0 errors; both test projects → all pass, no snapshot changed. With the API running: `api-smoke` → 18 of 18; `realtime-smoke` → 9 of 9; `recording-smoke` → 5 of 5.
- [ ] **Step 4: Commit** (`refactor!: games are read from the database every time; the in-memory cache is gone`). The message ends with your own `Co-Authored-By:` line.

### Task 5: The whole thing, for real

**Files:** none committed, unless a check fails and shows a defect of this step (then stop and report it; do not fix it here).

- [ ] **Step 1:** `npm run walk` → exits 0, and its last lines name every step as passed; keep enough of the output to show it.
- [ ] **Step 2:** `npm run walk:full` → a whole game ends (`.walk/full.log` ends with the game over). Its recording replays: add it with `npm run recording:add`, run `dotnet test ./Backend/Test/Server.Test/ -c Release --filter "FullyQualifiedName~ReplayTests|FullyQualifiedName~StoredFormatProofTests"` → all pass (the whole project would fail on the new recording's missing game-list snapshots, which this step does not add), then remove what was added again (`git status --short` shows nothing under `Backend/Test`).
- [ ] **Step 3: Measure** the finished game's row: its size, and the time of three reads through the Supabase API and of three `Game/{id}` requests through the server. Report the numbers.
- [ ] **Step 4:** Both processes stopped, ports free, the stack left running.

### Task 6: Skills say what is true now

**Files:** `.claude/skills/api-contract/SKILL.md`, `.claude/skills/local-dev/SKILL.md`, `.claude/skills/dev-flow/SKILL.md`, `.claude/skills/dev-flow/references/review-prompts.md`; `.claude/skills/local-ci/SKILL.md` only if it names the hub.

- [ ] **Step 1:** The spec's section 7, place by place. `api-contract`'s live-updates section states the contract of this plan's Global Constraints verbatim, where each side lives (the migration; the website's service), the two policies, that only the database announces, and that the website recovers a dropped channel itself and why. `local-dev` gains, under "Recordings and the walk", a line for the three scripts that need more than the stack (`api-smoke`, `realtime-smoke`, `recording-smoke`), each with what it needs running.
- [ ] **Step 2:** `git grep -n -i -e signalr -e "hubs/gaia" -e GaiaHub -e HubAnnouncer -e "hub message" -e "hub's" -- .claude/skills` → nothing, or only a line that says the hub is gone.
- [ ] **Step 3: Commit** (`docs: skills describe live updates through Supabase Realtime`). The message ends with your own `Co-Authored-By:` line.

### Task 7: Run the `local-ci` skill on the sides the diff selects

- [ ] **Step 1:** Run the `local-ci` skill exactly as written on the range from this plan's base commit (the controller names it in the dispatch) to HEAD (it selects the backend, the website and the database). Report its table. Fix nothing: a failure is the result of this task.
