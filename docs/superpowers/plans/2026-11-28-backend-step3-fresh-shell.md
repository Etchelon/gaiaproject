# Backend step 3: the fresh shell — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A new project `Backend/Server` (minimal APIs, System.Text.Json, hand-written mapping) answers exactly as `Backend/Endpoint` does, proven by replaying recorded games against both and by comparing both side by side; then the old project is deleted.

**Architecture:** The game rules (`Backend/Libraries/Engine`), the data providers and the ViewModel classes are reused unchanged. The new project is built next to the old one in slices: users, game lists, game views, commands, then live updates and the recorder. The test project hosts both servers in memory on fake storage: recordings are replayed against each, and a differential test compares their answers route by route. The old project stays runnable until the last slice passes.

**Tech Stack:** .NET 11 (ASP.NET Core minimal APIs, System.Text.Json, JWT bearer, SignalR), the `Supabase` client 8.14.0 for the existing providers, xunit, `Microsoft.AspNetCore.Mvc.Testing`, `Microsoft.AspNetCore.SignalR.Client` (tests only).

**Spec:** `docs/superpowers/specs/2026-11-28-backend-step3-fresh-shell-design.md`. Read it before your task. Its section 2 (the contract: who may call, parameters and defaults, the answers that are easy to get wrong, JSON, requests, live updates, the "Deliberate differences" table) and its appendix (what AutoMapper did without being asked) are requirements, not background.

## Global Constraints

- Work on `develop/upgrade`, commit straight to it, never branch, never touch `main`, never push. Stage the paths you changed, never `git add -A`.
- Every commit message ends with the `Co-Authored-By:` line for the Claude model you are, the one your own session's attribution notice gives.
- No change to the game rules (`Backend/Libraries/Engine/Logic`), the stored game format, the data providers' behaviour, the database schema, or the website (`Frontend/`).
- The ViewModel classes keep their members and names; they may gain `System.Text.Json` attributes.
- Until Task 10, `Backend/Endpoint` is not modified (except where a task says so) and must keep building and passing its tests: it is the reference.
- The new server's packages: JWT bearer and `Supabase` only. No AutoMapper, no Newtonsoft, no MoreLinq in `Backend/Server`.
- A difference between the two servers is a bug in the new one, unless it is a row of the spec's "Deliberate differences" table. Never make a comparison pass by ignoring a value: `JsonContract`'s masking rules do not grow in this step.
- Local addresses, fixed: old API `http://localhost:5080`; the new server uses `http://localhost:5081` until Task 8 gives it 5080; website `http://localhost:3000`; Supabase API `http://127.0.0.1:54321`; Mailpit `http://127.0.0.1:54324`. Never port 5000 (macOS AirPlay).
- Supabase commands only against the local stack, from the repository root (`npm run supabase:*`). Never `link`, `db push`, `--linked`. Do not stop or reset the stack (Task 8 has one stated exception).
- A process you start is stopped before you finish; the ports are left free.
- Out of scope, do not touch: `.github/workflows/`, `Dockerfile`, `README.md`, `Frontend/`, `.env.production`.
- Do not run the `local-ci` skill inside a task, and do not run or check `caffeinate`.

## Review Focus

1. A list the old mapping turned from null into `[]`: the website iterates it without a null check. → Tasks 4 and 5 compare every state of every recording; Task 5 adds a test with a game whose optional collections are null.
2. A request the app sends without an optional parameter (`alsoUnread`, `actionId`, `includeSelf`, `userId`, `page`, `pageSize`): today's answer, never a new 400. → Tasks 3, 4 and 6, differential cases.
3. `GetNotes` with no notes and `Users/Get` of an unknown user: 204 with no body. → Tasks 3 and 6, differential cases.
4. A signed-in visitor without a profile, and an anonymous visitor: every route answers as the old server does. → Tasks 3, 4, 5 and 6, differential cases with a profile-less user and with no header.
5. A token the server cannot verify, and Supabase down at startup: 401, the server starts anyway, and it recovers when Supabase comes up. → Task 8.

---

### Task 1: The test harness can host two servers

**Files:**
- Modify: `Backend/Test/Endpoint.Test/` (`ReplayApplication.cs`, `ReplayTests.cs`, `JsonContract.cs`, `JsonContractTests.cs`, `Fakes/InMemoryGameData.cs`, `Fakes/InMemoryUserData.cs`, `Endpoint.Test.csproj`)
- Create: `Backend/Test/Endpoint.Test/Fakes/InMemoryGameDataTests.cs`

**Interfaces:**
- Produces:
  - `ReplayApplication<TMarker> : WebApplicationFactory<TMarker>` (the server under test is the assembly of `TMarker`); `abstract class ReplayTestsBase<TMarker>` holding the replay theory, with `class EndpointReplayTests : ReplayTestsBase<GaiaProject.Endpoint.Hubs.GaiaHub>` as today's concrete class. The recorder-off test stays Endpoint-only, in its own class. Nothing in the base classes names a type of `Backend/Endpoint`.
  - `InMemoryGameData` and `InMemoryUserData` implement **every** member of `IProvideGameData` and `IProvideUserData` with the real providers' semantics (read `SupabaseGameDataProvider` and `SupabaseUserDataProvider`): `CreateGame` assigns a 24-hex id and stores the initial state; `GetUserGames`; `GetAllGames` (newest first, paged); `CountAllGames`; notes (get of none is null, save twice keeps the last); `DeleteGame` removes the game, its initial state and its notes; `GetAllUsers`.
  - `void InMemoryGameData.CopyFrom(InMemoryGameData other)` and `void InMemoryUserData.CopyFrom(InMemoryUserData other)`: replace this instance's content with a copy of the other's (games, initial states, notes; users), so one server's storage can be loaded into another's at any moment, also after a game has ended and lost its initial state.
  - `JsonContract.FirstDifference(JToken expected, JToken actual, bool strict = false)`: with `strict: true` nothing is masked except `$type` (log timestamps and `ended` are compared as values).

- [ ] **Step 1:** Failing tests: `InMemoryGameDataTests`, mirroring the names and assertions of `Backend/Test/Engine.Test/DataAccess/SupabaseGameDataProviderTests.cs` for the members above, plus `CopyFrom_IsIndependentOfItsSource` (a later change to either side does not show in the other) and `CopyFrom_AfterAGameEnded_CopiesItWithoutInitialState`; in `JsonContractTests`: `Strict_ComparesLogTimestampsAndEnded`, `Strict_StillIgnoresTypeAnnotations`.
- [ ] **Step 2:** Implement; then the generic host and base class. The test project gets an explicit `Newtonsoft.Json` package reference at the Endpoint's version (13.0.4; a lower one fails the build with NU1605).
- [ ] **Step 3:** `dotnet test ./Backend/Test/Endpoint.Test/ -c Release` → all pass, with the same replay cases as before under the new class name.
- [ ] **Step 4: Commit** (`test: the replay harness takes the server under test as a parameter`). The message ends with your own `Co-Authored-By:` line.

### Task 2: A wider net before the rewrite

**Files:**
- Modify: `scripts/api-smoke.mjs`, `scripts/recording-smoke.mjs`
- Create: recordings under `Backend/Test/Endpoint.Test/Recordings/`

**Interfaces:**
- Consumes: `npm run walk:full` (plays a whole game until it ends; already in the repository) and `npm run recording:add`.
- Produces: both smoke scripts take the API address from the environment variable `API_BASE_URL` (default `http://localhost:5080`). `api-smoke` runs **every** case even after a failure and ends with `api-smoke: <passed>/<total> passed` plus, when any failed, `failed: <numbers>` and a non-zero exit. Added cases, numbered after the existing ten:
  11. `GET api/GaiaProject/GetNotes/<game>` as A before any note → 204, empty body.
  12. `PUT SaveNotes/<game>` `{ notes: "hello" }` as A → 2xx; `GetNotes` → 200, `text/plain`, `hello`; B's `GetNotes` → 204.
  13. `PUT SaveNotes/<game>` `{ notes: null }` → 400.
  14. `GET api/Users/Get/<B's id>` → 200 with B's username; `Get/<a random uuid>` → 204.
  15. `CountUnreadNotifications` → 200 and `0`; `GetUserNotifications?earlierThan=<now>` (no `alsoUnread`) → 200 and `[]`; `PUT SetNotificationRead/x` → 204.
  16. `GET RollbackGameAtAction/<game>` without `actionId` as A → 400 with the JSON string `"Action Id must be greater than 0"`.
  17. `DELETE DeleteGame/<game>` as B → 401; as A → 204; then `Game/<game>` → 404. (This replaces the cleanup through the database.)

- [ ] **Step 1:** Add the cases, the run-all behaviour and the environment variable. Start the old API as `.claude/skills/local-dev/SKILL.md` says; `node scripts/api-smoke.mjs` → `17/17 passed`. If a new case shows the old server answering differently from what this plan says, the old server is right: correct the case, and list every such correction in the report (later tasks copy these answers).
- [ ] **Step 2:** Two more full games with other factions: with the old API and the website running, `npm run walk:full` and `npm run recording:add -- <id> full-2p-b`, then again for `full-2p-c`. Each must contain a faction no committed recording has (`gunzip -c <file> | head -1 | jq '[.views.anonymous.players[].raceId]'`); repeat a walk whose pair adds nothing. `dotnet test ./Backend/Test/Endpoint.Test/ -c Release` → all pass. Report each recording's size, line count and factions; a file above 5 MB is not committed.
- [ ] **Step 3: Commit** (`test: api-smoke covers notes, users, notifications and delete; two more recorded games`). The message ends with your own `Co-Authored-By:` line.

### Task 3: The new project, with sign-in and the users routes

**Files:**
- Create: `Backend/Server/Server.csproj`, `Program.cs`, `ServerAssembly.cs`, `Properties/launchSettings.json`, `appsettings.json`, `appsettings.Development.json`, `Auth/` (key retrieval, the signed-in user), `Json/` (the serializer setup), `Users/UsersEndpoints.cs`, `Users/UserViews.cs`; `Backend/Test/Endpoint.Test/TwoServers.cs`, `UsersDifferentialTests.cs`
- Modify: `Backend/Backend.sln`, `Backend/Test/Endpoint.Test/Endpoint.Test.csproj`, the notification ViewModels (attributes only)

**Interfaces:**
- Consumes: Task 1's `ReplayApplication<TMarker>`, `CopyFrom`, strict `JsonContract`.
- Produces:
  - `public sealed class ServerAssembly` in namespace `GaiaProject.Server` (the marker type for test hosts); the launch profile `Server` on `http://localhost:5081`; the same setting names as the old server.
  - The five `api/Users/*` routes.
  - `CurrentUser` (scoped): `string? Id`, `string? Username`, built from the `NameIdentifier` claim through `IProvideUserData`, with a null username when there is no profile, and no id when nobody is signed in.
  - `TwoServers` (test helper): starts the old and the new server in memory, each with its own fakes, both loaded with the same content; `Task<(HttpResponseMessage old, HttpResponseMessage @new)> Send(HttpMethod method, string path, string? asUser, object? body = null)`; `Task AssertSame(...)` with the same parameters, which compares: the status always; the content type and the body only for 2xx, and for 400/401 whose content type is not `application/problem+json` (for those, status and content type only); a JSON body through `JsonContract` in strict mode; a `text/plain` or empty body as text. It exposes both servers' fakes, so a test can copy one storage into the other.
- Follow the `api-contract` skill: both sides of the contract in this task's commit. (Here the website is the other side and does not change: check its callers still match.)

- [ ] **Step 1: Failing differential tests** for the users area, on fakes filled with three users taken from a recording (two with profiles, one without): `Users/Get` known and unknown (204); `Search` with a 1-character filter, a matching filter in another letter case, `includeSelf=true`, a filter of special characters; the three notification routes, including `GetUserNotifications` without `alsoUnread`; each route also anonymous (401 from both) and as the profile-less user.
- [ ] **Step 2:** The project: minimal APIs; CORS copied from the old `Program.cs`; `System.Text.Json` options as the spec's "JSON" paragraph says; the Supabase client and the existing providers registered as the old server registers them. JWT bearer: `AddAuthentication(JwtBearerDefaults.AuthenticationScheme)` only (do not set the authenticate or challenge scheme separately: the test host replaces the default scheme); issuer and audience from settings; the keys through `options.ConfigurationManager`, a `ConfigurationManager<OpenIdConnectConfiguration>` whose retriever downloads Supabase's key set (`<Database:ProjectUrl>/auth/v1/.well-known/jwks.json`) with an `HttpDocumentRetriever { RequireHttps = false }` (the local stack is plain HTTP), `RefreshInterval` 30 seconds, `AutomaticRefreshInterval` 10 minutes; the `access_token` query parameter accepted only for paths under `/hubs`.
- [ ] **Step 3:** The users routes with hand-written `UserViews`: `UserViewModel` is a field-for-field copy (`Guid` id as string; a null avatar stays null: the avatar fallback of the appendix belongs to the player views, not here). The notification array's elements are written with their actual class's members.
- [ ] **Step 4:** `dotnet test ./Backend/Test/Endpoint.Test/ -c Release` → all pass. `dotnet build Backend/Backend.sln -c Release` → 0 errors.
- [ ] **Step 5:** For real: start the new server (`dotnet run --project Backend/Server --launch-profile Server`); with a token from `scripts/local-supabase.mjs`'s `createUser`, `Search` answers 200; without a token 401; with `Authorization: Bearer nonsense` 401. Stop it.
- [ ] **Step 6: Commit** (`feat: Backend/Server, the new shell: sign-in and the users routes`). The message ends with your own `Co-Authored-By:` line.

### Task 4: Game lists, and the proof that views are equal

**Files:**
- Create: `Backend/Server/Games/Views/GameInfoViews.cs`, `Backend/Server/Games/GameQueriesEndpoints.cs`; `Backend/Test/Endpoint.Test/ViewParityTests.cs`
- Modify: test helpers as needed

**Interfaces:**
- Consumes: Task 3's project, `CurrentUser`, JSON setup, `TwoServers`.
- Produces: `GameViews.Info(GaiaProjectGame game, IReadOnlyDictionary<string, User?> users) : GameInfoViewModel` (static, no container, no I/O); a helper that loads the profiles of every user a game mentions once (one `GetUser` per distinct id) into that dictionary; the routes `GET api/GaiaProject/UserGames` and `AllGames`; and `ViewParityTests`, whose `Game/<id>` half fails until Task 5.
- Follow the `api-contract` skill: both sides of the contract in this task's commit. (Here the website is the other side and does not change: check its callers still match.)

- [ ] **Step 1: The proof first.** `ViewParityTests`, a theory over every recording: replay it against the **old** server (as the replay test does); after the `created` line and after every later line, copy the old server's storage into the new server's (`CopyFrom`) and compare, old against new, in strict mode: (a) `ListsAreEqual`: at the `created` line, at four evenly spaced lines and at the last line, `UserGames` for each player with `kind` `waiting`, `finished` and `active`, with and without `userId`, and `AllGames` with `kind` `active` and `finished`, without paging parameters and with `page=0&pageSize=1`, each also as a signed-in stranger and (for `AllGames`) anonymous; (b) `GameViewsAreEqual`: after every line, `Game/<id>` for each player, the anonymous visitor and a signed-in stranger. Both fail now.
- [ ] **Step 2:** `GameViews.Info` and the two list routes, with the parameters and defaults of the spec's section 2. The appendix applies (players in stored order here; the avatar fallback; `Points` 10 without state; null collections become empty arrays).
- [ ] **Step 3:** `dotnet test ./Backend/Test/Endpoint.Test/ -c Release --filter "FullyQualifiedName!~GameViewsAreEqual"` → all pass; `GameViewsAreEqual` fails only because `Game/<id>` does not exist on the new server (Task 5). Say so in the report.
- [ ] **Step 4: Commit** (`feat(server): game lists; the view-parity proof is in place`). The message ends with your own `Co-Authored-By:` line.

### Task 5: The game view in plain code

**Files:**
- Create: `Backend/Server/Games/Views/` (one file per area: board and map, players, research, scoring, logs, and the active-player part ported from `Backend/Endpoint/Mapping/Resolvers/ActivePlayerResolver.cs`); `Backend/Test/Endpoint.Test/GameViewsTests.cs`
- Modify: `Backend/Server/Games/GameQueriesEndpoints.cs`, ViewModel classes that need `[JsonDerivedType]`

**Interfaces:**
- Consumes: Task 4's `GameViews.Info`, the profile dictionary helper, `ViewParityTests`.
- Produces: `GameViews.State(GaiaProjectGame game, string? viewerId, IReadOnlyDictionary<string, User?> users) : GameStateViewModel` and the route `GET api/GaiaProject/Game/{id}` (anonymous allowed; a token, when sent, picks the viewer; unknown game → 404).
- Follow the `api-contract` skill: both sides of the contract in this task's commit. (Here the website is the other side and does not change: check its callers still match.)

- [ ] **Step 1:** Port the mapping. Work through `Backend/Endpoint/Mapping/Profiles.cs` map by map and resolver by resolver; every line of the spec's appendix is a requirement. `ActivePlayerResolver` moves with the smallest edits that remove Newtonsoft and MoreLinq; the Ivits `AdditionalData` keeps PascalCase keys (`JsonSerializer.Serialize` with default options). `PendingDecisionViewModel`'s subclasses are written with their own members (`[JsonDerivedType]` without a discriminator).
- [ ] **Step 2:** `GameViewsTests.NullCollectionsBecomeEmptyArrays`: take a recorded game document, set its optional collections to null, load it into both servers and compare `Game/<id>` for every viewer in strict mode.
- [ ] **Step 3:** `dotnet test ./Backend/Test/Endpoint.Test/ -c Release` → all pass, `GameViewsAreEqual` included: every state of every recording, for every viewer.
- [ ] **Step 4: Commit** (`feat(server): the game view built in plain code, equal to the old mapping on every recorded state`). The message ends with your own `Co-Authored-By:` line.

### Task 6: Actions and the rest of the games routes

**Files:**
- Create: `Backend/Server/Games/GameCommandsEndpoints.cs`, `Games/ActionReader.cs` (ported from `Backend/Endpoint/WorkerServices/ActionMapper.cs`), `Games/GamesService.cs`, `Games/IGameAnnouncer.cs`; `Backend/Test/Endpoint.Test/ServerReplayTests.cs`, `GamesDifferentialTests.cs`

**Interfaces:**
- Consumes: Task 5's `GameViews`.
- Produces: `POST CreateGame`, `POST Action/{gameId}`, `GET RollbackGameAtAction/{id}`, `GET GetNotes/{gameId}`, `PUT SaveNotes/{gameId}`, `DELETE DeleteGame/{id}`, answering as the spec's section 2 says. `IGameAnnouncer` with `Task GameChanged(GaiaProjectGame game)`, called by `GamesService` after a handled action, after a rollback, and after `CreateGame` when the first active player is not the creator; never after a refused action or a delete; not awaited by the request. Its only implementation for now does nothing: Task 7 plugs the hub in.
- Follow the `api-contract` skill: both sides of the contract in this task's commit. (Here the website is the other side and does not change: check its callers still match.)

- [ ] **Step 1: Failing tests.** `ServerReplayTests : ReplayTestsBase<ServerAssembly>` (every recording against the new server). `GamesDifferentialTests`, on storage loaded from a recording mid-game and, where noted, after a full game has ended: notes (none → 204; save; read; another player → 204; `{ notes: null }` → 400); `DeleteGame` as non-creator and as creator; rollback without `actionId`, as non-creator, as creator; delete and rollback of an **ended** game (500 from both); `CreateGame` as a profile-less user (400, text) and as a normal user (status and content type; then the old server's storage copied into the new one and `Game/<id>` compared for every viewer); a game created with `factionSelectionMode: 1`, then a `SelectRace` action sent to both and the views compared (its log text carries the player's username); an action with `{}` (it is `Type` 0, which fails for missing data: 500 from both) and one with an unknown `Type` (500 from both); the three "Deliberate differences" that concern these routes (unknown game → 404; rollback and delete by a creator without a profile → decided on the stored creator id).
- [ ] **Step 2:** Implement. `GamesService` stamps every action with the player's id and current username before the Engine's `GameManager` handles it, as `GamesWorkerService` does; the old service's notification calls are stubs today and are not carried over. The action body is read with `System.Text.Json`, case-insensitively and leniently (a number written as a string binds), into the existing request classes of `Backend/Libraries/ViewModels/Actions`.
- [ ] **Step 3:** `dotnet test ./Backend/Test/Endpoint.Test/ -c Release` → all pass: every recording replays against both servers.
- [ ] **Step 4:** For real: start the new server on 5081; `API_BASE_URL=http://localhost:5081 node scripts/api-smoke.mjs` → `16/17 passed`, `failed: 4` (the hub does not exist yet); any other failing case is a bug. Stop the server.
- [ ] **Step 5: Commit** (`feat(server): actions, game creation, rollback, notes and delete; recordings replay against the new shell`). The message ends with your own `Co-Authored-By:` line.

### Task 7: Live updates and the recorder

**Files:**
- Create: `Backend/Server/Live/GaiaHub.cs`, `Live/ActiveGamesRegistry.cs`, `Live/ActiveUsersRegistry.cs`, `Live/HubAnnouncer.cs`, `Backend/Server/Recording/` (the recorder as an endpoint filter); `Backend/Test/Endpoint.Test/PushTests.cs`
- Modify: `Backend/Server/Program.cs`, `Endpoint.Test.csproj` (`Microsoft.AspNetCore.SignalR.Client`)

**Interfaces:**
- Consumes: Task 6's `IGameAnnouncer`.
- Produces: the hub at `hubs/gaia` with the same members, messages and payloads as the old one (spec, "Live updates"); the recorder writing the same line format as `Backend/Endpoint/Recording` when `Recording:Directory` is set.
- Follow the `api-contract` skill: both sides of the contract in this task's commit. (Here the website is the other side and does not change: check its callers still match.)

- [ ] **Step 1: Failing test `PushTests`**, the same test body run against each server (`PushTestsBase<TMarker>`): two SignalR clients connect through the in-memory server (long polling over the test server's handler, the test sign-in header) for the two players of a recorded game; each calls `JoinGame` and receives `SetOnlineUsers`; the one who joined first receives `UserJoinedGame` when the second joins; the first recorded action whose response says `handled: true` is posted as its `playerId`; within 5 seconds each client receives `GameStateChanged`, and its payload (a JSON string) equals that player's `Game/<id>` view through `JsonContract` in its normal (not strict) mode; the creator then rolls back one action and both receive `GameStateChanged` again; after `LeaveGame` the other receives `UserLeftGame`. It passes for the old server and fails for the new one.
- [ ] **Step 2:** Port the hub, the registries and the announcer: who is notified and with which view is in the spec's "Live updates" paragraph; the player id is the SignalR user id, no profile lookup.
- [ ] **Step 3:** Port the recorder; a test that it is off in the new server's test host. Everything passes.
- [ ] **Step 4:** For real, on 5081: `API_BASE_URL=http://localhost:5081 node scripts/api-smoke.mjs` → `17/17 passed`; `API_BASE_URL=http://localhost:5081 node scripts/recording-smoke.mjs` → `5/5 passed`. Stop the server.
- [ ] **Step 5: Commit** (`feat(server): the hub and the recorder`). The message ends with your own `Co-Authored-By:` line.

### Task 8: The new server takes over

**Files:**
- Modify: `Backend/Server/Properties/launchSettings.json` (5080), `Backend/Endpoint/Properties/launchSettings.json` (5081); one recording added

- [ ] **Step 1:** Swap the ports: the new server's profile `Server` listens on 5080, the old one's on 5081.
- [ ] **Step 2:** Start the new server (`dotnet run --project Backend/Server --launch-profile Server`) and the website. `node scripts/api-smoke.mjs` → 17/17; `node scripts/recording-smoke.mjs` → 5/5; `npm run walk` → exit 0 with `walk: 12 steps`; `npm run walk:full` → the game ends.
- [ ] **Step 3: Cross-check.** Add the full game just played on the **new** server as the recording `full-2p-new` and run `dotnet test ./Backend/Test/Endpoint.Test/ -c Release`: it replays against the **old** server too.
- [ ] **Step 4: Supabase down.** This step is the one exception to "do not stop the stack"; first check with `docker ps` and `lsof -nP -iTCP:3000,5080,5081 -sTCP:LISTEN` that nothing but your own processes uses it. Stop your server; `npm run supabase:stop`; start the new server (it must start); a request with `Authorization: Bearer nonsense` → 401 (this makes the server try and fail to fetch the keys); `npm run supabase:start`; without restarting the server, `node scripts/api-smoke.mjs` → 17/17 within one minute of the stack being up.
- [ ] **Step 5:** Stop everything you started. **Commit** (`feat: Backend/Server is the API on port 5080; a game recorded on it replays on the old shell`). The message ends with your own `Co-Authored-By:` line.

### Task 9: Freeze what the side-by-side tests know

**Files:**
- Create: `Backend/Test/Endpoint.Test/Snapshots/` and `SnapshotTests.cs`
- Modify: the differential test classes

**Interfaces:**
- Produces: one snapshot file per differential case (users, lists, games routes): the storage it starts from (a recording name and line), the request (method, path, user, body), and the answer (status, content type, body). `SnapshotTests` sends each request to the **new** server and compares as `TwoServers.AssertSame` does. A missing snapshot file fails the test. Snapshots are written only when the environment variable `UPDATE_SNAPSHOTS=1` is set, and in this task only by a run that also asserts old equals new for the same request.

- [ ] **Step 1:** Make every differential case go through one helper that, besides comparing old and new, can write the snapshot. Cases whose answer holds a value that differs per run (the id `CreateGame` returns) keep the comparison they have and store no body. The list and stranger comparisons of `ViewParityTests` are snapshotted at the same points they run today; its per-line `Game/<id>` half is not (the replay covers it).
- [ ] **Step 2:** `UPDATE_SNAPSHOTS=1 dotnet test ./Backend/Test/Endpoint.Test/ -c Release` writes the files while every old-against-new comparison passes; then a plain run passes; then delete one snapshot file: the run fails naming it; restore it.
- [ ] **Step 3: Commit** (`test: snapshots of every side-by-side case, taken while old and new agree`). The message ends with your own `Co-Authored-By:` line. Put `git rev-parse HEAD` after the commit in your report: it is the last commit with both servers and the proof.

### Task 10: The old shell goes

**Files:**
- Delete: `Backend/Endpoint/`
- Rename: `Backend/Test/Endpoint.Test` → `Backend/Test/Server.Test`
- Modify: `Backend/Backend.sln`, the test project, `Backend/Libraries/Common` (unused classes), `scripts/recording-add.mjs` (its target folder), messages in `scripts/walk/walk.mjs` and `scripts/recording-smoke.mjs`, `.claude/skills/api-contract/SKILL.md` (one line)

**Interfaces:**
- Consumes: Task 9's commit hash (given in the dispatch).
- Follow the `api-contract` skill: both sides of the contract in this task's commit. (Here the website is the other side and does not change: check its callers still match.)

- [ ] **Step 1:** `git rm -r Backend/Endpoint` and its solution entry; remove from the tests everything that needs the old server (the Endpoint replay class, the old halves of the differential and push tests, `TwoServers`' old side, `ViewParityTests`): what remains is the replay against the new server, the snapshot tests, the push test, the unit tests. `git mv` the test project to `Backend/Test/Server.Test` (folder, project file, solution entry, namespaces), then `rm -rf` the untracked `bin`/`obj` folders left at the old paths.
- [ ] **Step 2:** `scripts/recording-add.mjs` writes to `Backend/Test/Server.Test/Recordings`; the scripts' messages name `Backend/Server`.
- [ ] **Step 3:** In `Common`: delete each of the spec's candidates (section 6) that `git grep` shows unused; leave the rest.
- [ ] **Step 4:** In `api-contract`'s section on checks add: "The last commit that still contains the old server (`Backend/Endpoint`) and the side-by-side tests is `<Task 9's hash>`: from a checkout of that commit, any recording can be replayed against the old server."
- [ ] **Step 5:** `git grep -n -e "Backend/Endpoint" -e "GaiaProject\.Endpoint" -e "Endpoint\.Test" -e "AutoMapper" -- Backend scripts package.json` → nothing. `dotnet build Backend/Backend.sln -c Release` → 0 errors. `dotnet test ./Backend/Test/Engine.Test/ -c Release` and `dotnet test ./Backend/Test/Server.Test/ -c Release` → all pass. `npm run recording:add -- x opening-2p` refuses and creates no folder. Start the server, `node scripts/api-smoke.mjs` → 17/17, stop it.
- [ ] **Step 6: Commit** (`refactor!: delete Backend/Endpoint; AutoMapper and the MVC-Newtonsoft bridge are gone`). The message ends with your own `Co-Authored-By:` line.

### Task 11: Skills say what is true now

**Files:**
- Modify: `.claude/skills/local-dev/SKILL.md`, `local-ci/SKILL.md`, `api-contract/SKILL.md`, `dev-flow/SKILL.md`, `update-branch/SKILL.md`

- [ ] **Step 1:** Every path and command that names `Backend/Endpoint` or `Endpoint.Test` names `Backend/Server` or `Server.Test` (`dotnet run --project Backend/Server --launch-profile Server`; `dotnet build ./Backend/Server/`; `dotnet test ./Backend/Test/Server.Test/`). `local-ci` says that the GitHub workflow still builds the deleted project and will fail on `main` until deployment is rebuilt.
- [ ] **Step 2: `api-contract`, the HTTP and live-updates sections,** rewritten for the new shell: routes are declared explicitly in `Backend/Server/Games/*Endpoints.cs` and `Users/UsersEndpoints.cs` (the route string is the URL; a C# name no longer is); who may call is each endpoint's own authorization setting; views are built in `Backend/Server/Games/Views` in plain code, so a new ViewModel property stays at its default until a line there assigns it, and the replay and snapshot tests are what notice; JSON is `System.Text.Json` (camelCase, enums as numbers, `[JsonDerivedType]` for the two polymorphic members); the hub is `Backend/Server/Live/GaiaHub.cs`; a deliberate change of an answer means updating its snapshot (`UPDATE_SNAPSHOTS=1`) in the same commit. Remove what is no longer true (AutoMapper, `Profiles.cs`, `[controller]/[action]`, the `ASP0023` note, `TypeNameHandling`).
- [ ] **Step 3:** `git grep -n "Endpoint" -- .claude/skills` shows only uses of the ordinary word. Run once: `dotnet build ./Backend/Server/ --configuration Release` and `dotnet test ./Backend/Test/Server.Test/ --configuration Release`. **Commit** (`docs: skills follow the new server project`). The message ends with your own `Co-Authored-By:` line.

### Task 12: Run the `local-ci` skill on the sides the diff selects

- [ ] **Step 1:** `git status --short` is empty and `npm run supabase:status` answers. Run the `local-ci` skill with the base set to the commit before Task 1. Every row is `pass`.
