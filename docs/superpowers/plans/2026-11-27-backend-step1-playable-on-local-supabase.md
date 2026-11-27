# Backend step 1: playable on a local Supabase — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Two people sign in by emailed link on the developer's machine, create a two-player game and play its first turns with live updates, with the API on .NET 11 and all data in a local Supabase.

**Architecture:** The existing projects are patched, not restructured. A `supabase/` folder holds the schema; the Engine gains a Supabase-backed game store that keeps each game as one JSON document written by `MongoDB.Bson` (a stopgap); the Endpoint is rewired to it, validates Supabase's ES256 tokens by public key, and keeps AutoMapper and SignalR; the Svelte app gets session handling, a sign-in form and a profile form that work.

**Tech Stack:** .NET 11 (SDK 11.0.100, `/opt/homebrew/bin/dotnet`), `Supabase` NuGet 8.14.0, `MongoDB.Bson` 3.4.0, AutoMapper 14.0.0, xunit; Supabase CLI 3.4.0 through npm; Svelte 3 + Vite 2 + `@supabase/supabase-js` 2.

**Spec:** `docs/superpowers/specs/2026-11-27-backend-step1-playable-on-local-supabase-design.md`. Read it before your task: it carries the reasons and the non-goals.

## Global Constraints

- Work on `develop/upgrade`, commit straight to it, never branch, never touch `main`, never push.
- Every commit message ends with `Co-Authored-By: Claude Fable 5.2 <noreply@anthropic.com>`, exactly this line: it wins over any attribution notice of your own session that names another model.
- Quick patch over rewrite in `Backend/Endpoint`: it is replaced two steps from now. No code-style cleanups, no restructuring.
- Out of scope, do not touch: `.github/workflows/`, `Dockerfile`, `Frontend/Portal/`, `Frontend/ProjectSvelte/.env.production`, the Engine's rule code (`Backend/Libraries/Engine/Logic`), the `Bson*` attributes.
- Notifications and mail stay off. SignalR and AutoMapper stay.
- Local addresses, fixed: API `http://localhost:5080` (not 5000: macOS AirPlay listens there), website `http://localhost:3000`, Supabase API `http://127.0.0.1:54321`, Postgres `127.0.0.1:54322`, Mailpit `http://127.0.0.1:54324`. Plain HTTP everywhere locally.
- Supabase commands run from the repository root as `npx supabase ...` (or the root npm scripts), only against the local stack. Never `link`, `db push`, `--linked` or any hosted project. `npx supabase db reset` is allowed.
- The local stack's keys are the same on every machine: read them with `npx supabase status -o json` (`PUBLISHABLE_KEY`, `SECRET_KEY`) and commit them where a task says so. A hosted project's key never goes in a file.
- A task that touches a controller, a ViewModel, a hub message, a C# model mapped to a table or the Supabase schema: follow the `api-contract` skill, both sides of the contract in this task's commit.
- Do not run the `local-ci` skill inside a task. Each task has its own narrow checks.

## Review Focus

Inputs the spec implies but its goal path does not exercise; each has a check in the task that owns the code.

1. A signed-in user who has not chosen a username yet calls the API (e.g. creates a game): a clear 4xx, not a 500. → Task 4, api-smoke case 7.
2. A game id that does not exist (an old link after a database reset): 404, not a 500 or an endless spinner. → Task 4, api-smoke case 8.
3. A token the API cannot verify (garbage, or signed by keys from before the local stack was recreated): 401, and the API fetches the keys again instead of failing until restart. → Task 4, api-smoke case 9.
4. A player search containing characters special to patterns (`(`, `%`, `*`): an empty or filtered list, never an error. → Task 4, api-smoke case 10.
5. A username that differs from an existing one only by letter case or surrounding spaces: refused. → Task 1, rls-smoke cases 3 and 4.

---

### Task 1: Local Supabase and the schema

**Files:**
- Create: `package.json`, `package-lock.json` (root), `supabase/config.jsonc`, `supabase/seed.sql`, `supabase/migrations/<timestamp>_initial_schema.sql`, `scripts/local-supabase.mjs`, `scripts/rls-smoke.mjs`
- Modify: `.gitignore`, `Frontend/ProjectSvelte/src/supabase/db.ts` (generated, never by hand)

**Interfaces:**
- Produces: tables `profiles`, `games`, `initial_game_states`, `game_notes` exactly as in the spec's section 2; npm scripts `supabase:start`, `supabase:stop`, `supabase:reset`, `supabase:status`, `supabase:types`; and in `scripts/local-supabase.mjs` (ES module, Node built-ins only):
  - `localKeys(): Promise<{ apiUrl, publishableKey, secretKey, mailpitUrl }>` from `npx supabase status -o json`; throws `Local Supabase is not running: npm run supabase:start` when it is not.
  - `createUser(prefix: string): Promise<{ id, email, accessToken }>`: creates a confirmed user with a random email and password through `POST /auth/v1/admin/users` (secret key), then signs in with `/auth/v1/token?grant_type=password`.
  - `rest(path: string, opts: { key: string, token?: string, method?: string, body?: unknown, prefer?: string }): Promise<{ status: number, json: unknown }>` against `/rest/v1`.
- Follow the `api-contract` skill: both sides of the contract in this task's commit.

- [ ] **Step 1: Root npm package.** `package.json`: `"private": true`, `"type": "module"`, devDependency `supabase` pinned to exactly `3.4.0`, scripts `supabase:start` (`supabase start`), `supabase:stop` (`supabase stop`), `supabase:reset` (`supabase db reset`), `supabase:status` (`supabase status`), `supabase:types` (`supabase gen types typescript --local --schema public > Frontend/ProjectSvelte/src/supabase/db.ts`). `npm install`. Add `/node_modules/` to the root `.gitignore`.
- [ ] **Step 2: `npx supabase init`**, then in `supabase/config.jsonc` set only: `project_id` `"gaiaproject"`; `auth.site_url` `"http://localhost:3000"`; `auth.additional_redirect_urls` `["http://localhost:3000", "http://127.0.0.1:3000"]`. Leave the classic stack (do not enable `experimental.stack`). Create `supabase/seed.sql` holding one comment line saying no seed data is needed.
- [ ] **Step 3: Write `scripts/rls-smoke.mjs` first** (it must fail before the migration exists). It creates users A and B with `createUser`, then asserts, exiting non-zero with the failing case's number:
  1. A inserts `{ id: A.id, username: "Alice_<random>" }` into `profiles` with A's token → 201.
  2. A inserts a profile whose `id` is B's → 403.
  3. B inserts own profile with A's username in another letter case → 409.
  4. B inserts own profile with username `"   "` → 400 (check constraint).
  5. B inserts own profile with a fresh username → 201; A selects `profiles` with A's token → exactly one row, A's.
  6. A updates own `first_name` → 200/204 and `updated_at` is later than `created_at`.
  7. A selects `games`, `initial_game_states`, `game_notes` with A's token → each `[]`, or 401/403; inserting into `games` with A's token → 401 or 403.
  8. With the secret key: select `profiles` → contains both rows; insert into `games` `{ id: <24 random hex chars>, name: "rls-smoke", created: <now, ISO>, created_by: A, player_ids: [A, B], state: {} }` → 201; delete it → 204.
- [ ] **Step 4:** `npm run supabase:start`, then `node scripts/rls-smoke.mjs`. Expected: fails at case 1 (table missing).
- [ ] **Step 5: The migration** (`npx supabase migration new initial_schema`). Columns and policies as in the spec's section 2, plus these decisions: `profiles.username` has `check (char_length(btrim(username)) > 0)` and a unique index on `lower(btrim(username))`; `created_at` and `updated_at` are `timestamptz not null default now()`, `updated_at` kept by a `before update` trigger; the three `profiles` policies are `for select`, `for insert`, `for update`, each `to authenticated` on `(select auth.uid()) = id`; `games.name`, `created_by`, `created`, `player_ids`, `state` are `not null`; a GIN index on `games.player_ids` and a btree index on `games (created desc)`; row level security enabled on all four tables, no policy on the three game tables. Add explicit `grant`s only if case 1 or case 8 fails for a permission (not a policy) reason.
- [ ] **Step 6:** `npm run supabase:reset`, then `node scripts/rls-smoke.mjs`. Expected: `rls-smoke: 8/8 passed`, exit 0.
- [ ] **Step 7:** `npm run supabase:types`. Read `git diff Frontend/ProjectSvelte/src/supabase/db.ts`: only the four tables as designed. Then `cd Frontend/ProjectSvelte && npm ci && npm run check`: no error beyond the one listed under "Known red" in `.claude/skills/local-ci/SKILL.md`.
- [ ] **Step 8: `.claude/skills/api-contract/SKILL.md`, section 3 (database).** It still describes a hosted project; later tasks follow this skill, so it is corrected here. The schema lives in `supabase/migrations/`, changed by a new migration file (never by editing an applied one), applied locally with `npm run supabase:reset`, and `db.ts` is regenerated with `npm run supabase:types`; no command is ever run against a hosted project; the server uses the secret key and bypasses row level security, the app uses the publishable key and only reaches its own `profiles` row. Remove the sentences this makes false (schema only in the Supabase project, `--project-id`, `supabase login`, policies changed in the dashboard). Leave the C# model paths for Task 8.
- [ ] **Step 9: Commit** (`feat: local Supabase with the initial schema`). `git status --short` shows nothing left over (no `supabase/.temp`, no `node_modules`).

### Task 2: Backend on .NET 11, dead weight out, tests compile

**Files:**
- Modify: every `*.csproj` under `Backend/`, `Backend/Backend.sln`, `Backend/Endpoint/Program.cs`, `Backend/Endpoint/WorkerServices/GamesWorkerService.cs`, `Backend/Test/Engine.Test/Logic/ActionHandlers/TestGameDataProvider.cs`
- Delete: `Backend/Endpoint/Startup.cs.old`, `Backend/Endpoint/Utils/MailService.cs`, `Backend/Endpoint/Utils/MailHelper.cs`, `Backend/Libraries/SupabaseBackend/`

**Interfaces:**
- Produces: a solution where `dotnet build Backend/Backend.sln` and `dotnet test ./Backend/Test/Engine.Test/` work. Mongo, AutoMapper, auth and `Program.cs`'s registrations are untouched here (Tasks 3 and 4).

- [ ] **Step 1:** `net9.0` → `net11.0` in every project; delete every `<LangVersion>` line. `Microsoft.AspNetCore.Authentication.JwtBearer` and `Microsoft.AspNetCore.Mvc.NewtonsoftJson` → `11.0.0`. For `Microsoft.Extensions.Caching.Abstractions`, `Microsoft.Extensions.DependencyInjection` and `Microsoft.AspNetCore.Authentication.Abstractions`: remove the reference; put it back at `11.0.0` only if the build then fails.
- [ ] **Step 2:** From `Endpoint.csproj` remove `Auth0.ManagementApi`, `Microsoft.AspNetCore.AzureAppServicesIntegration`, `Microsoft.AspNetCore.AzureAppServices.HostingStartup`, `Microsoft.Extensions.Configuration.AzureKeyVault`, `SendGrid`, `SendGrid.Extensions.DependencyInjection`. In `Program.cs` delete the Key Vault block, the commented SendGrid block and their `using`s. Delete the four paths listed above and remove `SupabaseBackend` from `Backend.sln`.
- [ ] **Step 3:** `GamesWorkerService`: drop the `MailService` and `MailHelper` fields and constructor parameters; `SendDelayedNotifications` keeps its signature and does nothing. `NotificationReason` (`Backend/Endpoint/Shared`) stays.
- [ ] **Step 4:** `TestGameDataProvider`: implement the five missing `IProvideGameData` members (`GetAllGames`, `CountAllGames`, `GetPlayerNotes`, `SavePlayerNotes`, `DeleteGame`) as `throw new NotImplementedException()`, like its neighbours; the four `Buildings = new[] { ... }` assignments become `new List<Building> { ... }`.
- [ ] **Step 5:** `dotnet build Backend/Backend.sln -c Release` → `0 Error(s)`. `dotnet test ./Backend/Test/Engine.Test/ -c Release` → 5 tests, of which `BuildMineActionHandlerTests.ShouldBeOutOfRange` fails with `You do not have the required 1 ores.` where it expects `out of range` (seen on 2026-11-27 with exactly these fixes).
- [ ] **Step 6: Make that test tell the truth again** (superpowers:systematic-debugging). Find why the handler reports missing ores for a player the fixture gives 9. If the fixture or the test is stale (the likely case: production worked in 2022), fix the fixture or the test. If the Engine's rule code is wrong, change nothing in it: stop and report the evidence. Do not delete, skip or comment out the test. The class has a second test, `ShouldBuildMineAndNotGivePower`, whose `[Fact]` was commented out in 2022: put the attribute back if the repaired fixture makes it pass; if it does not, leave it commented and say why in the report.
- [ ] **Step 7:** `dotnet test ./Backend/Test/Engine.Test/ -c Release` → no failures, 5 tests (6 if the second one came back), or the report of step 6. `grep -rn "SendGrid\|Auth0\|KeyVault\|AzureAppServices" Backend --include='*.cs' --include='*.csproj'` finds nothing.
- [ ] **Step 8:** In `.claude/skills/local-ci/SKILL.md`, delete the "Known red" row of `dotnet test` (the skill asks for it in the commit that fixes the step). If step 6 ended in a report instead of a fix, rewrite the row to the failure that remains.
- [ ] **Step 9: Commit** (`chore: .NET 11, remove unused packages, repair the Engine tests`).

### Task 3: Game storage on Supabase (library level)

**Files:**
- Create: `Backend/Libraries/Engine/DataAccess/GameDocumentSerializer.cs`, `Backend/Libraries/Engine/DataAccess/Rows/GameRow.cs`, `.../Rows/InitialGameStateRow.cs`, `.../Rows/GameNotesRow.cs`, `Backend/Libraries/Engine/DataAccess/SupabaseGameDataProvider.cs`
- Test: `Backend/Test/Engine.Test/DataAccess/GameDocumentSerializerTests.cs`, `.../DataAccess/LocalSupabaseFixture.cs`, `.../DataAccess/SupabaseGameDataProviderTests.cs`, `.../DataAccess/SupabaseUserDataProviderTests.cs`
- Modify: `Engine.csproj` (add `Supabase` 8.14.0), `Core.csproj` and `Endpoint.csproj` (`Supabase` 1.1.1 → 8.14.0), `Backend/Libraries/Core/Model/User.cs`, `Backend/Libraries/Core/DataAccess/SupabaseUserDataProvider.cs`, and whatever in `Program.cs` the new package version stops compiling (nothing else there)

**Interfaces:**
- Consumes: Task 1's tables and running local stack.
- Produces:
  - `public static class GameDocumentSerializer { public static string ToJson<T>(T document); public static T FromJson<T>(string json); }` using `MongoDB.Bson` with `JsonOutputMode.CanonicalExtendedJson`.
  - `public class SupabaseGameDataProvider : IProvideGameData` with constructor `(Supabase.Client client)`.
  - `SupabaseUserDataProvider.GetUser(string id)` returns `null` when the id is not a GUID or no row exists; `GetUsername` returns `null` then.
- The old Mongo classes stay in place and unused until Task 4.
- Follow the `api-contract` skill: both sides of the contract in this task's commit (row models' `[Table]`/`[Column]` names equal the migration's).

- [ ] **Step 1: Failing test `GameDocumentSerializerTests.RoundTripIsStable`.** Take `ROUNDS_GAME` from `new TestGameDataProvider()`; set `Id = ObjectId.GenerateNewId().ToString()`; add a `ColonizePlanetAction { Id = 1, PlayerId = <first player>, TargetHexId = <any hex id> }` to `game.Actions`; call `MustTakeDecision(new ChargePowerDecision { ... })` on the second player's `Actions` (fill what its constructor or properties require). Assert: `json1 = ToJson(game)` parses with `System.Text.Json.JsonDocument.Parse`; `back = FromJson<GaiaProjectGame>(json1)`; `ToJson(back) == json1`; `back.Actions.Single()` is a `ColonizePlanetAction`; the second player's `Actions.PendingDecision` is a `ChargePowerDecision`. Run: fails to compile (`GameDocumentSerializer` missing).
- [ ] **Step 2:** Implement `GameDocumentSerializer`. Run `dotnet test ./Backend/Test/Engine.Test/ --filter GameDocumentSerializerTests` → passes.
- [ ] **Step 3:** Upgrade `Supabase` to 8.14.0 in the three projects and make the solution compile again, changing only what the new version requires. In `User.cs` map `MemberSince` to `created_at` as a column that is read but never sent on insert or update.
- [ ] **Step 4: `LocalSupabaseFixture`** (xunit class fixture, `[Trait("Category", "LocalSupabase")]` on the classes using it). Reads `SUPABASE_URL` and `SUPABASE_SECRET_KEY` from the environment, defaulting to `http://127.0.0.1:54321` and the local stack's fixed secret key (`npx supabase status -o json` → `SECRET_KEY`). Exposes `Supabase.Client Client` and `Task<Guid> CreateUserWithProfile(string usernamePrefix)`: the auth user through the admin API, then the `profiles` row as plain JSON through `POST /rest/v1/profiles` with `HttpClient` (not through the `User` model, whose key and `MemberSince` are not meant for inserts). When the stack does not answer, the fixture throws `Local Supabase is not running: npm run supabase:start`: the tests fail loudly, they are never skipped.
- [ ] **Step 5: Failing tests `SupabaseGameDataProviderTests`**, each on games it creates itself (unique names, real profile ids as player ids and `CreatedBy`, built from `TestGameDataProvider`'s game):
  - `CreateThenGet_ReturnsTheSameDocument`: `CreateGame` returns a 24-hex id; `GetGame(id)` gives `ToJson` equal to the created game's; `GetInitialGameState(id)` has `GameId == id` and the same players; and the stored `state` is a JSON object, not a JSON string (`GET /rest/v1/games?id=eq.<id>&select=name:state->>Name` with the secret key returns the game's name).
  - `GetGame_UnknownId_ReturnsNull`.
  - `GetUserGames_FiltersByPlayerAndActivity`: a player sees their running game with `onlyActive: true`; after `Ended` is set and saved, not with `true`, still with `false`; a third user sees neither.
  - `GetAllGames_NewestFirst_Paged_AndCounted`: three running games created by this test with `Created` = now, now + 1 s, now + 2 s (other games may exist in the database: assert only on these three). Fetching pages of size 2 until all three are seen yields them newest first; `CountAllGames(true)` grew by at least 3.
  - `SaveGame_Ended_ClearsActionsAndDropsInitialStateAndNotes`: as `MongoGameDataProvider.SaveGame` did.
  - `Notes_SaveTwice_KeepsOneRowWithTheLastText`, which also asserts that `GetPlayerNotes` of a player without notes is `null`.
  - `DeleteGame_RemovesGameInitialStateAndNotes`.
  And `SupabaseUserDataProviderTests`: `GetUser_UnknownGuid_ReturnsNull`, `GetUser_NotAGuid_ReturnsNull`, `GetUser_Existing_HasUsernameAndMemberSince`, `GetAllUsers_ContainsCreatedProfiles`.
- [ ] **Step 6: Implement** the three row models and `SupabaseGameDataProvider`, behaviour as `MongoGameDataProvider` (read it; it is the reference) with these decisions: `CreateGame` sets `game.Id = ObjectId.GenerateNewId().ToString()` and gives the initial-state document its own generated id; `games.name/created_by/created/ended/player_ids` are copied from the game on create and on save; "games of a user" is `player_ids` contains the id; `SavePlayerNotes` is an upsert on the primary key; `DeleteGame` deletes the `games` row and relies on the cascades. Choose the C# type of the `state` property (`jsonb`) by what the tests of step 5 accept; the JSON text always comes from `GameDocumentSerializer`. Fix `SupabaseUserDataProvider` for the null cases.
- [ ] **Step 7:** `npm run supabase:start` (if not running), then `dotnet test ./Backend/Test/Engine.Test/ -c Release` → all pass: Task 2's tests, plus 1 serializer, 7 game-provider and 4 user-provider tests. `dotnet build ./Backend/Endpoint/ -c Release` → `0 Error(s)`.
- [ ] **Step 8: Commit** (`feat: store games in Supabase behind IProvideGameData`).

### Task 4: The API starts on the local stack and checks sign-ins

**Files:**
- Create: `Backend/Endpoint/Authentication/SupabaseSigningKeys.cs`, `scripts/api-smoke.mjs`
- Modify: `Backend/Endpoint/Program.cs`, `appsettings.json`, `appsettings.Development.json`, `Properties/launchSettings.json`, `Endpoint.csproj`, `Hubs/GaiaHub.cs`, `Controllers/UsersController.cs`, `Controllers/GaiaProjectController.cs`, `Authentication/ApplicationUserFactory.cs`, `Backend/Backend.sln`, the `.csproj` of Common, Core and Engine, `Backend/Libraries/Common/Database/Abstractions/IMongoEntity.cs`, `Backend/Libraries/Core/Model/GameNotes.cs`, the five classes carrying `[CollectionName]`
- Rename: `Backend/Libraries/Engine/DataAccess/CachedMongoGameDataProvider.cs` → `CachedGameDataProvider.cs` (class too; its inner provider becomes `SupabaseGameDataProvider`)
- Delete: `Backend/Libraries/MongoDbGenericRepository/`, `Backend/Libraries/Engine/DataAccess/MongoGameDataProvider.cs`, `Backend/Libraries/Common/Database/MongoEntityRepository.cs`, `ReadOnlyMongoEntityRepository.cs`, `Extensions/MongoDatabaseExtensions.cs`

**Interfaces:**
- Consumes: Task 3's `SupabaseGameDataProvider`; Task 1's `scripts/local-supabase.mjs`.
- Produces: an API that `dotnet run --project Backend/Endpoint --launch-profile Endpoint` starts on `http://localhost:5080`; settings `Database:ProjectUrl`, `Database:SecretKey`, `Authentication:ValidIssuer`, `Authentication:ValidAudience`; `SupabaseSigningKeys` with constructor `(HttpClient http, string jwksUrl)` and `IEnumerable<SecurityKey> Resolve(string kid)`.
- Follow the `api-contract` skill: both sides of the contract in this task's commit. No route's URL or JSON shape changes here; the app-side callers are checked, not edited.

- [ ] **Step 1: Write `scripts/api-smoke.mjs` first.** It expects the API on `http://localhost:5080`, uses `localKeys`/`createUser`/`rest`, gives users A and B profiles (secret key), leaves user C without one, and asserts, exiting non-zero with the failing case's number:
  1. `GET api/GaiaProject/AllGames?kind=active` without a token → 200 with `items` an array and `hasMore` a boolean.
  2. `GET api/GaiaProject/UserGames?kind=active` without a token → 401; with A's token → 200 and an array.
  3. `GET api/Users/Search/<first 4 letters of B's username, in the other letter case>` as A → 200, contains B, not A.
  4. `POST hubs/gaia/negotiate?negotiateVersion=1` without a token → 401; with `?access_token=<A's token>` → 200.
  5. `POST api/GaiaProject/CreateGame` as A with `{ playerIds: [B.id], options: { gameName, mapShape, turnOrderSelectionMode, factionSelectionMode, auction: false, ... } }`, the values the new-game page sends by default for two players (`Frontend/ProjectSvelte/src/new-game/NewGamePage.svelte`; check in `GameManager.CreateGame` whether the creator belongs in `playerIds`) → 200 and a 24-hex id.
  6. `GET api/GaiaProject/Game/<id>` as B → 200, `players` has 2 entries with A's and B's usernames; `UserGames?kind=active` as B contains the game; through the secret key, `games` and `initial_game_states` each hold a row for the id.
  7. `CreateGame` as C (no profile) → 400 with a message telling to choose a username first.
  8. `GET api/GaiaProject/Game/000000000000000000000000` → 404.
  9. `UserGames` with `Authorization: Bearer not-a-token` → 401, and case 2 still passes right after.
  10. `GET api/Users/Search/%28%25*` as A → 200 and an array.
  Finally it deletes the game it created (secret key).
- [ ] **Step 2: Mongo driver out.** Delete the listed files and the `MongoDbGenericRepository` project (solution and every `ProjectReference`). Remove `[CollectionName(...)]` and its `using` from `GaiaProjectGame`, `InitialGaiaProjectGameState`, `Notification`, `GameNotes`, `BackgroundOperation`; `IMongoEntity` loses its `IDocument<string>` base and declares `string Id { get; set; }` itself if anything needs it; `GameNotes` no longer inherits `MongoEntity`. Replace every `MongoDB.Driver` package reference by `MongoDB.Bson` 3.4.0 where `Bson` attributes or `ObjectId` are used (Common, Core, Engine), and remove both Mongo packages where nothing uses them. If a package that only arrived through the driver is then missing (for example `Microsoft.Extensions.Logging.Abstractions` for `GameManager`'s logger), reference it directly at `11.0.0`. Rename the caching wrapper. `grep -rn "MongoDB.Driver\|MongoDbGenericRepository" Backend --include='*.cs' --include='*.csproj' --include='*.sln'` → nothing.
- [ ] **Step 3: Settings.** `appsettings.Development.json` gains `Database:ProjectUrl` `http://127.0.0.1:54321`, `Database:SecretKey` (the local `SECRET_KEY`), `Authentication:ValidIssuer` `http://127.0.0.1:54321/auth/v1`, `Authentication:ValidAudience` `authenticated`. `appsettings.json` loses its `Authentication` and `Database` sections. `launchSettings.json`: the `Endpoint` profile's `applicationUrl` is `http://localhost:5080` and its `launchUrl` line goes. CORS origins gain `http://localhost:3000` and `http://127.0.0.1:3000`.
- [ ] **Step 4: `Program.cs`.** Supabase client from `Database:ProjectUrl` and `Database:SecretKey`, `AutoConnectRealtime = false`, registered as a singleton. Registrations: `SupabaseGameDataProvider`, `CachedGameDataProvider`, `IProvideGameData` → `CachedGameDataProvider`; `GaiaHub` takes `CachedGameDataProvider`. AutoMapper: remove the package `AutoMapper.Extensions.Microsoft.DependencyInjection`, register with `builder.Services.AddAutoMapper(typeof(Profiles).Assembly)` (the assembly scan also registers the value resolvers that take `UserManager`; `Startup.cs.old` did the same); restore the `AssertConfigurationIsValid` lines only if the API then still starts, otherwise delete them.
- [ ] **Step 5: Sign-in check.** `SupabaseSigningKeys` downloads the JSON Web Key Set from `<Database:ProjectUrl>/auth/v1/.well-known/jwks.json`, keeps it, and downloads again when asked for a `kid` it does not have, at most once every 30 seconds; a failed download returns no keys instead of throwing. The JWT bearer options use it through `IssuerSigningKeyResolver`, validate issuer and audience from the settings, keep the default claim mapping (no `MapInboundClaims = false`), and get back the commented-out `OnMessageReceived` hook that takes `access_token` from the query string for `/hubs` paths. `Authentication:JwtSecret` is no longer read. `ApplicationUserFactory` builds an `ActiveUser` with null username when there is no profile.
- [ ] **Step 6: Controllers, smallest changes.** `UsersController.Search`: all users, kept when `Username`, `FirstName` or `LastName` contains the filter (`StringComparison.OrdinalIgnoreCase`, null-safe), minus the caller unless `includeSelf`; fewer than 2 characters → empty. `GaiaProjectController.CreateGame`: `BadRequest("Choose a username first.")` when the caller has no username. `GaiaProjectController.Game`: `NotFound()` when the game does not exist (wherever the null is cheapest to catch).
- [ ] **Step 7:** Start the API as a background process; `node scripts/api-smoke.mjs` → `api-smoke: 10/10 passed`. Stop the API. `dotnet test ./Backend/Test/Engine.Test/ -c Release` → still all pass.
- [ ] **Step 7b: The keys are fetched again.** `npm run supabase:stop`; start the API (it must start with Supabase down); `npm run supabase:start`; wait 35 seconds; `node scripts/api-smoke.mjs` → 10/10 without restarting the API. Stop the API.
- [ ] **Step 8:** Check the app-side callers named by `api-contract`: `grep -rn "api/Users/\|api/GaiaProject/" Frontend/ProjectSvelte/src` lists no route that the controllers lack, except `api/Users/UpdateProfile` (removed by Task 6).
- [ ] **Step 9: Commit** (`feat: API runs on local Supabase; Mongo driver removed`).

### Task 5: Website: sign in and stay signed in

**Files:**
- Create: `Frontend/ProjectSvelte/src/auth/LoginPage.svelte`
- Modify: `Frontend/ProjectSvelte/.env.local`, `vite.config.ts`, `src/auth/auth-service.ts`, `src/auth/AuthButton.svelte`, `src/home/UnauthenticatedUserHome.svelte`, `src/unauthorized/UnauthorizedPage.svelte`, `src/routes/index.mjs`

**Interfaces:**
- Produces, on `IAuthService` (Task 6 relies on these names):
  - `login(): void` — opens the `/login` route. It takes no argument, so it is safe as a click handler.
  - `requestLoginLink(email: string): Promise<void>` — `signInWithOtp` with `emailRedirectTo: window.location.origin`; rejects with the Supabase error's message.
  - `email: Readable<string | undefined>` — the signed-in user's email.
  - `hasProfile: Readable<boolean>`.
  - `loggedUser` — unchanged type; for a signed-in user without a profile it yields `{ id, username: "", avatar: "/assets/person.png", firstName: "", lastName: "", memberSince }` instead of throwing. It still throws when nobody is signed in.

- [ ] **Step 1:** `.env.local`: `VITE_API_BASE_URL=http://localhost:5080`, `VITE_SUPABASE_URL=http://127.0.0.1:54321`, `VITE_SUPABASE_KEY=<local PUBLISHABLE_KEY>`; leave the `VITE_AUTH0_*` lines. `vite.config.ts`: `https: false`.
- [ ] **Step 2: `auth-service.ts`.** One `onAuthStateChange` handler: the first event of any kind sets `isLoading` to `false`; `INITIAL_SESSION`, `SIGNED_IN` and `TOKEN_REFRESHED` with a session set the Supabase user; `INITIAL_SESSION` without a session and `SIGNED_OUT` clear user and profile. The profile is fetched on `INITIAL_SESSION` and `SIGNED_IN`, deferred with `setTimeout(..., 0)`: supabase-js can deadlock when one of its own calls is awaited inside this callback. The bearer-token factories of `http` and `hub` are set once and read `(await supabase.auth.getSession()).data.session?.access_token ?? null` at every call. `isFirstLogin` is true when the signed-in user has **no** profile row (use `maybeSingle()`); then the existing toast shows and the app goes to `/profile`. Remove the hard-coded fallback email and the unused `_refreshToken`.
- [ ] **Step 3: `LoginPage.svelte`** at route `/login`: an email field and a "Send me a sign-in link" button, disabled while the field is empty or a request runs. On success it shows "Check your inbox for the sign-in link." and, when `VITE_SUPABASE_URL` is a `127.0.0.1` or `localhost` address, "Local development: open http://127.0.0.1:54324". On failure it shows the error text. A signed-in visitor is sent to `/`.
- [ ] **Step 4:** The three click sites (`UnauthenticatedUserHome`, `AuthButton`, `UnauthorizedPage`) keep calling `login`, now argument-free. `AuthButton` reads `$loggedUser` reactively (today it copies it once with `get`, so the menu would never notice a profile arriving) and shows `username || $email`.
- [ ] **Step 5:** In `Frontend/ProjectSvelte`: `npm run check` → `svelte-check found 0 errors`; `npm run build` → exit 0. In `.claude/skills/local-ci/SKILL.md`, delete the "Known red" row of `npm run check`.
- [ ] **Step 6: See it work.** With the local stack up, `npm run dev`; request a link for a fresh address; read the link from Mailpit (`curl -s http://127.0.0.1:54324/api/v1/messages`, then `/api/v1/message/<ID>`) and open it in a browser if the session has one. Expected: the app renders, shows the email in the menu, lands on `/profile`, and stays signed in after a reload. Without a browser tool, say so in the report: the main session checks it in Task 7.
- [ ] **Step 7: Commit** (`feat(web): sign-in form and session handling that survive reloads`).

### Task 6: Website: creating and editing the profile

**Files:**
- Modify: `Frontend/ProjectSvelte/src/profile/index.svelte`, `src/auth/auth-service.ts`

**Interfaces:**
- Consumes: Task 5's `loggedUser` (placeholder for a profile-less user), `hasProfile`, `updateUser`.
- Produces: `saveProfile(profile: UserInfoDto): Promise<void>` on `IAuthService` — upserts the caller's own `profiles` row (`id` from the session, `username` trimmed, `first_name`, `last_name`, `avatar_url`), then `updateUser`. Rejects with `new Error("That username is already taken.")` on Postgres error `23505`, with the Supabase message otherwise.
- Follow the `api-contract` skill: both sides of the contract in this task's commit (the app writes `profiles` under the Task 1 policies; `api/Users/UpdateProfile` is no longer called).

- [ ] **Step 1:** `saveProfile` as above, typed with `Database["public"]["Tables"]["profiles"]["Insert"]`.
- [ ] **Step 2:** The profile page calls `auth.saveProfile(user)` instead of `http.put("api/Users/UpdateProfile/...")`. The form follows `$loggedUser` until the user edits a field (today it copies it once on mount, so a reload of `/profile` would show empty fields before the profile arrives). Save is disabled while `user.username.trim()` is empty or a save runs. Success keeps the existing "Profile updated!" toast; failure shows the error's message in a `danger` toast. An avatar left empty is saved as `null`.
- [ ] **Step 3:** `grep -rn "UpdateProfile" Frontend/ProjectSvelte/src` → nothing. `npm run check` → 0 errors; `npm run build` → exit 0.
- [ ] **Step 4: See it work**, as in Task 5 step 6: a first sign-in can save a username (a `profiles` row appears: `node -e` with `scripts/local-supabase.mjs`'s `rest`, or Studio on `http://127.0.0.1:54323`); a second user choosing the same username in another letter case sees "That username is already taken.".
- [ ] **Step 5: Commit** (`feat(web): profile saved straight to Supabase`).

### Task 7: Walk the goal path in the running app

**Owner:** the main session, not a subagent: it has the browser tools and decides what counts as a blocker. Fixes it needs are made in the smallest way, each in its own commit. A fix that touches a controller, a ViewModel, a hub message, a table model or the schema follows the `api-contract` skill: both sides of the contract in that commit.

- [ ] **Step 1:** `npm run supabase:start`; API and website as background processes; `node scripts/rls-smoke.mjs` and `node scripts/api-smoke.mjs` pass.
- [ ] **Step 2:** Player 1 in a normal browser window, player 2 in a separate profile or private window: each signs in by emailed link (Mailpit) and saves a username.
- [ ] **Step 3:** Player 1 creates a two-player game, finding player 2 through the search. Both open the game.
- [ ] **Step 4:** Both play the setup phase and the first turns of round 1. After each move the other window updates without a reload (SignalR). Reload one window mid-game: still signed in, same state.
- [ ] **Step 5:** Record what was checked for real, what was not, and every blocker fixed or left (spec: "left to the builder"). Parts that need a second human-driven window and could not be automated are listed for the owner's play-through.

### Task 8: Skills say what is true now

**Files:**
- Modify: `.claude/skills/local-dev/SKILL.md`, `.claude/skills/local-ci/SKILL.md`, `.claude/skills/api-contract/SKILL.md`, `.claude/skills/dev-flow/references/review-prompts.md`

- [ ] **Step 1: `local-dev`.** Three things run now: the local Supabase (`npm run supabase:start` / `supabase:stop`, Docker needed, API 54321, Studio 54323, Mailpit 54324), the API on `http://localhost:5080`, the website on `http://localhost:3000`, all plain HTTP. The settings table becomes the Task 4 settings (`appsettings.Development.json`, committed local values) and the Task 5 `.env.local`; the `JwtSecret` user-secret, the HTTPS certificate rows and the `-k` flags go. Sign-in links are read from Mailpit. Agents may run local Supabase commands, `db reset` included, never one against a hosted project. Two players need two browser profiles. The startup-failure table keeps the rows that still apply.
- [ ] **Step 2: `local-ci`.** .NET `11.`; the Docker fallback image is `mcr.microsoft.com/dotnet/sdk:11.0`; backend selected also requires the local Supabase to be running (the `LocalSupabase` tests fail loudly without it; the Docker fallback cannot reach it, so there `dotnet test` runs with `--filter "Category!=LocalSupabase"` and the table says so); `supabase/**` selects the backend side and adds `node scripts/rls-smoke.mjs`; the "Known red" table is empty by now (Tasks 2 and 5 deleted their rows) and its rule stays.
- [ ] **Step 3: `api-contract`.** Task 1 already rewrote the database section. Add where the C# row models are (`Backend/Libraries/Engine/DataAccess/Rows`, `Backend/Libraries/Core/Model/User.cs`) and remove the AutoMapper "commented out" check, which is no longer true.
- [ ] **Step 4: `review-prompts.md`.** The secrets line of the Gate 3 block allows the local stack's fixed keys in `appsettings.Development.json` and `.env.local` and forbids any hosted project's secret key in a committed file.
- [ ] **Step 5:** Every command the edited skills name runs as written (try each once). `grep -rn "5001\|JwtSecret\|dev-certs\|sdk:9.0" .claude/skills` → nothing.
- [ ] **Step 6: Commit** (`docs: skills follow the local Supabase setup`).

### Task 9: Run the `local-ci` skill on the sides the diff selects

- [ ] **Step 1:** `npm run supabase:start` (the skill refuses to start things itself). Run the `local-ci` skill with the base set to the commit before Task 1. Both sides are selected. Every row is `pass`.
