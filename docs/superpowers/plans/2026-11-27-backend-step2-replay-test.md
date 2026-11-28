# Backend step 2: the replay test — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Games played locally are recorded, and a test replays a recording against the API over HTTP and fails with a readable difference when any answer changes.

**Architecture:** A browser walk script (Playwright) becomes a repository tool that plays the opening of a two-player game. A development-only recorder in `Backend/Endpoint` appends one JSON line per request to a file per game. A new test project hosts the real API in memory with fake storage and a test sign-in, and replays recordings line by line.

**Tech Stack:** .NET 11, xunit, `Microsoft.AspNetCore.Mvc.Testing` 11.0.0, Newtonsoft (the API's own JSON), Playwright 1.64.1 (Chromium), Node 26.

**Spec:** `docs/superpowers/specs/2026-11-27-backend-step2-replay-test-design.md`. Read it before your task: it carries the reasons, the exact content of a recording and the non-goals.

## Global Constraints

- Work on `develop/upgrade`, commit straight to it, never branch, never touch `main`, never push.
- Every commit message ends with the `Co-Authored-By:` line for the Claude model you are, the one your own session's attribution notice gives.
- No change to the game rules (`Backend/Libraries/Engine/Logic`), to any route, to the JSON the API sends, or to the database schema.
- The recorder never runs outside development: it exists only when `Recording:Directory` is a non-empty setting.
- Local addresses, fixed: API `http://localhost:5080` (not 5000: macOS AirPlay listens there), website `http://localhost:3000`, Supabase API `http://127.0.0.1:54321`, Mailpit `http://127.0.0.1:54324`. Plain HTTP.
- Supabase commands only against the local stack, from the repository root (`npm run supabase:*`). Never `link`, `db push`, `--linked`. Do not stop or reset the stack.
- A process you start (API, website) is stopped before you finish; ports 5080 and 3000 are left free.
- Out of scope, do not touch: `.github/workflows/`, `Dockerfile`, `Frontend/Portal/`, `.env.production`.
- Do not run the `local-ci` skill inside a task, and do not run or check `caffeinate`.

## Review Focus

1. A recording made in one time zone replays in another (the views print dates). → Task 3, step 8.
2. A rejected move in a recording: the replay gets the same refusal and the views do not change. → Task 1 makes every walk contain one; Task 3 replays it.
3. The recorder cannot write (bad folder): the game goes on. → Task 2, step 6.
4. A request with a nonsensical body (`{}`): the API answers as it did before this step, and the recorder writes a line without crashing. → Task 2, steps 1 and 5.
5. A replay that fails must say where: recording, line, viewer, JSON path, both values. → Task 3, step 7.

---

### Task 1: The walk becomes a repository tool

**Files:**
- Create: `scripts/walk/` (from the working scripts in `.superpowers/walk/`: `01-signin.mjs` … `07-list.mjs`, `common.mjs`, `pw.mjs`, `run-walk.sh`), with one entry point `scripts/walk/walk.mjs`
- Modify: root `package.json` and `package-lock.json`, `.gitignore`

**Interfaces:**
- Produces: `npm run walk` (root). It needs the local Supabase, the API and the website running, and says which one is missing in one line otherwise. With a fresh pair of users it signs both in through Mailpit, saves usernames, creates a two-player game, plays the setup phase and `STEPS` (default 12) turns of round 1, and ends with the line `walk: game <id>` and exit 0. Any failure exits non-zero.

- [ ] **Step 1:** Copy the scripts from `.superpowers/walk/` and read them. They import Playwright from another repository by absolute path and write into a scratch folder: replace both. Root `package.json`: devDependency `playwright` pinned to exactly `1.64.1` (its Chromium is already in this machine's Playwright cache; if the launch fails for a missing browser, `npx playwright install chromium`), script `"walk": "node scripts/walk/walk.mjs"`. Screenshots and browser storage states go to `.walk/` at the repository root; add `/.walk/` to `.gitignore`.
- [ ] **Step 2:** `walk.mjs` runs the whole sequence that `run-walk.sh` ran, as one command, after checking the three prerequisites (Mailpit answers; `GET http://localhost:5080/api/GaiaProject/AllGames?kind=active` is 200; `http://localhost:3000/` answers). The copied scripts catch errors, print `ERROR` and still exit 0, and the round loop stops silently when nobody can act: both must become failures. The walk prints `walk: <N> steps` and fails unless N equals `STEPS`.
- [ ] **Step 3: Four additions to the sequence**, each a few lines:
  1. Right after the game is created, the player who is **not** the active one (read `activePlayer` from `GET api/GaiaProject/Game/<id>`) posts a move through the API with their own session token: the fixed body `{ "Type": <the number of ActionType.PlaceInitialStructure in Frontend/ProjectSvelte/src/dto/enums.ts>, "HexId": "x" }` is enough, because the "You are not the active player" check runs before the body is used. The answer must be 200 with `handled: false`. Every recording made from a walk then contains a rejected move.
  2. At the end of the game part, player 1 (the creator) rolls the game back by one action through the API, the way the website does it (`GET api/GaiaProject/RollbackGameAtAction/<id>?actionId=<the id of the action before the last one>`; see how `Frontend/ProjectSvelte/src/game-page/store/GamePage.store.ts` gets the id): the answer must be 204. Every recording made from a walk then contains a successful rollback.
  3. Then player 2 opens the profile page, changes the first name and saves; the success toast shows, and after a reload the new first name is in the form.
  4. Last, player 1 opens the profile page and signs out from the menu; the menu then shows the anonymous entry ("Login to use all the features"), and no `pageerror` other than the known `rippleEffect.addRipple is not a function` occurred during the whole walk (count those, fail on any other).
- [ ] **Step 4:** Start the API and the website as `.claude/skills/local-dev/SKILL.md` says, run `npm run walk` twice in a row. Expected both times: exit 0, `walk: 12 steps` and a `walk: game <id>` line, with two different ids. Look at three of the screenshots in `.walk/` (a game mid-round, the profile after saving, the menu after sign-out): they show what their names say.
- [ ] **Step 5: Commit** (`chore: the two-player browser walk as npm run walk`). `git status --short` shows nothing left over.

### Task 2: The recorder

**Files:**
- Create: `Backend/Endpoint/Recording/` (the recorder's classes), `scripts/recording-smoke.mjs`
- Modify: `Backend/Endpoint/Program.cs`, `Backend/Endpoint/appsettings.Development.json`, `Backend/Endpoint/WorkerServices/GamesWorkerService.cs` (only to share the view mapping), `.gitignore`

**Interfaces:**
- Consumes: `scripts/local-supabase.mjs` (`localKeys`, `createUser`, `rest`), and `scripts/api-smoke.mjs` as the model for creating users, profiles and a game through the API.
- Produces: with `Recording:Directory` set, a file `<directory>/<game id>.jsonl`, one JSON object per line, exactly:
  - every line: `"seq"` (1-based position in the file) and `"kind"`;
  - `"kind": "created"`: `"gameId"`, `"createdBy"`, `"players"` (array of `{ "id", "username", "firstName", "middleName", "lastName", "avatar", "createdAt" }`, every player of the game), `"gameDocument"` and `"initialStateDocument"` (strings: the documents as `GameDocumentSerializer.ToJson` writes them, read back from storage), `"views"`;
  - `"kind": "action"`: `"playerId"`, `"request"` (the request body as JSON), `"status"` (HTTP status), `"response"` (the response body as JSON, `null` when there is none or the status is 5xx), and `"views"` only when the response says `handled: true`;
  - `"kind": "rollback"`: `"playerId"`, `"actionId"`, `"status"`, `"response"`, and `"views"` only when the status is 204;
  - `"views"`: an object with one entry per player id plus `"anonymous"`, each the JSON that `GET api/GaiaProject/Game/{id}` returns to that viewer at that moment, produced by the same code path and the same JSON settings as that route, from the game as read back from storage.
- Follow the `api-contract` skill: no route, ViewModel or JSON changes in this task; the recorder only observes.

- [ ] **Step 1: Write `scripts/recording-smoke.mjs` first.** It expects the API on 5080 started with the recorder on and takes the recordings folder as its argument (default `.recordings`). It creates users A and B with profiles and a game as `api-smoke.mjs` does, then: posts a move as the player who is not active (the fixed body `{ "Type": <ActionType.PlaceInitialStructure>, "HexId": "x" }`), posts `{}` to `Action/<id>` as A (a player of the game: an anonymous request is refused before the controller and writes no line), calls `RollbackGameAtAction/<id>?actionId=1` as B (not the creator, so it is refused). It notes each HTTP status it got, then reads `<folder>/<id>.jsonl` and asserts, exiting non-zero with the failing case's number:
  1. line 1 is `created`, `seq` 1, `players` has A and B with their usernames and a `createdAt`, both documents are non-empty strings that parse as JSON, `views` has exactly the keys A's id, B's id and `anonymous`, and `views.anonymous.id` is the game id;
  2. line 2 is the rejected move: `playerId` is the sender, `status` 200, `response.handled` false, no `views`;
  3. line 3 is the `{}` request: `status` equals the status the script itself received, no `views`;
  4. line 4 is the rollback: `playerId` B, `actionId` 1, `status` equals the status the script received (a refusal), no `views`;
  5. `seq` runs 1, 2, 3, 4 and every line is valid JSON on its own.
  Run it now against the API as it is: it fails at case 1 (no file).
- [ ] **Step 2: Build the recorder** as the spec's section 1 says. Decisions: it is an MVC filter that acts on `GaiaProjectController`'s `CreateGame`, `Action` and `RollbackGameAtAction`, registered in `Program.cs` only when `Recording:Directory` is non-empty (a relative value resolves against the content root); after the action has run it reads the game back through `IProvideGameData` (for `created`: also the initial state, and the players' profiles through `IProvideUserData`) and builds the views through the same method `GaiaProjectController.Game` uses; the lock per game id lives in a singleton (a filter added by type is built per request) and, for `Action` and `RollbackGameAtAction`, is held across the action itself, the read-back and the append, so two requests for one game cannot record each other's state; `seq` continues from the number of lines already in the file, so a restarted API keeps counting; every exception inside the recorder is caught and logged as a warning. A request the framework refuses before the controller runs (not signed in, a body that is not JSON) is not recorded.
- [ ] **Step 3:** `appsettings.Development.json`: `"Recording": { "Directory": "../../.recordings" }`. `.gitignore`: `/.recordings/`.
- [ ] **Step 4:** Start the API (`dotnet run --project Backend/Endpoint --launch-profile Endpoint`), `node scripts/recording-smoke.mjs` → `recording-smoke: 5/5 passed`. `node scripts/api-smoke.mjs` → 10/10 (its game is recorded too; that is fine).
- [ ] **Step 5:** The three requests of step 1 get the same answers with the recorder on as with it off: give the script a flag `--no-file-assertions` that only sends the requests and prints each status and body; restart the API with the environment variable `Recording__Directory=` (empty), run it with the flag, and compare with the recorder-on run (status and body for 2xx and 4xx; status only for a 5xx, whose body is a stack trace). With the recorder off, no file appears for that game.
- [ ] **Step 6: A recorder that cannot write does not break the game.** Restart the API with `Recording__Directory=/dev/null/nope`; `node scripts/api-smoke.mjs` → 10/10, `node scripts/recording-smoke.mjs --no-file-assertions` gets the same statuses as in step 5, and the API's log shows the recorder's warnings.
- [ ] **Step 7:** Restart the API normally, start the website, `npm run walk` → exit 0; `.recordings/<its game id>.jsonl` has a `created` line, a rejected `action` line (Task 1's deliberate one), at least 12 `action` lines with `views` holding three keys each, and a `rollback` line with status 204 and `views`. Stop both processes.
- [ ] **Step 8:** `dotnet build ./Backend/Endpoint/ -c Release` → 0 errors; `dotnet test ./Backend/Test/Engine.Test/ -c Release` → all pass.
- [ ] **Step 9: Commit** (`feat: development-only recorder of games played through the API`).

### Task 3: The replay test and the first recording

**Files:**
- Create: `Backend/Test/Endpoint.Test/Endpoint.Test.csproj`, `ReplayApplication.cs`, `TestAuthHandler.cs`, `Fakes/InMemoryGameData.cs`, `Fakes/InMemoryUserData.cs`, `Recording.cs`, `JsonContract.cs`, `JsonContractTests.cs`, `ReplayTests.cs`, `Recordings/opening-2p.jsonl.gz`, `scripts/recording-add.mjs`
- Modify: `Backend/Backend.sln`, root `package.json`, and `Backend/Endpoint/Program.cs` only if the test host needs it

**Interfaces:**
- Consumes: the recording format of Task 2 (its Interfaces block is the contract), `npm run walk`.
- Produces: `dotnet test ./Backend/Test/Endpoint.Test/`; `npm run recording:add -- <game id> <name>`, which gzips `.recordings/<game id>.jsonl` to `Backend/Test/Endpoint.Test/Recordings/<name>.jsonl.gz` and refuses to overwrite an existing name.
- `JsonContract`: `static string? FirstDifference(JToken expected, JToken actual)` returns `null` when the two are equal after normalisation, otherwise one line `<json path>: expected <value>, actual <value>`. Normalisation removes every property named `$type`, every `timestamp` property of a game log or sub-log, and `ended`; property order never matters, array order always does; two date-times are equal when they are the same instant, whatever offset they are written with (parse recordings and responses with `DateParseHandling.DateTimeOffset`). The ignored names live in one list in this class. `memberSince` and `created` are compared, never ignored.

- [ ] **Step 1: Failing tests `JsonContractTests`:** `EqualIgnoringPropertyOrder_ReturnsNull`; `DifferentNumber_NamesThePathAndBothValues` (`players[1].state.resources.ores: expected 4, actual 5`); `ArrayOrderMatters`; `MissingProperty_IsADifference` (in either direction); `TypeAnnotationsAreIgnored` (`$type` at any depth); `LogTimestampsAndEndedAreIgnored`; `ATimestampOutsideTheLogsIsCompared` (the game's `created`); `TheSameInstantWithAnotherOffsetIsEqual` (`2026-11-27T10:00:00Z` against `2026-11-27T11:00:00+01:00`).
- [ ] **Step 2:** Implement `JsonContract`; those tests pass.
- [ ] **Step 3: The test host.** `ReplayApplication : WebApplicationFactory<Program>` with: `Recording:Directory` empty (the recorder must not exist in the test host); the settings are given with `builder.UseSetting(...)`, which `Program.cs` sees before `Build()`: `Recording:Directory` empty and `Database:ProjectUrl` `http://127.0.0.1:9` (a dead port, so a hidden call to Supabase fails even while the local stack runs); the environment stays `Development`; the fakes are registered as single instances, one factory per recording; `IProvideGameData` → `InMemoryGameData` (keeps each game and initial state as the JSON text of `GameDocumentSerializer` and deserialises on every read; behaves like `SupabaseGameDataProvider` for the members a replay uses, throws `NotSupportedException` from the others); `IProvideUserData` → `InMemoryUserData` (the recording's players; notification members behave like the current stubs); the default authentication scheme replaced by `TestAuthHandler`, which turns the header `X-Test-User: <player id>` into a `NameIdentifier` claim and yields no identity without it. Whatever `Program.cs` reads from configuration before `Build()` is supplied so that nothing touches the network.
- [ ] **Step 3b: `scripts/recording-add.mjs`** and the root script `"recording:add": "node scripts/recording-add.mjs"`: arguments `<game id> <name>`; gzips `.recordings/<game id>.jsonl` to `Backend/Test/Endpoint.Test/Recordings/<name>.jsonl.gz`; exits non-zero with a clear message when the source is missing or the target exists. The test project copies `Recordings/*.jsonl.gz` to its output folder.
- [ ] **Step 4: Make the first recording.** Start the API and the website as `.claude/skills/local-dev/SKILL.md` says, `npm run walk`, then `npm run recording:add -- <id> opening-2p`; a second `recording:add` with the same name must refuse. Stop both. The compressed file is under 1 MB (report its size and the number of lines; if it is larger, report why before committing it).
- [ ] **Step 5: `ReplayTests.Replays(string recording)`**, a theory over every `Recordings/*.jsonl.gz` (found at run time, so adding a file adds a case): load the `created` line into the fakes; compare `GET api/GaiaProject/Game/<id>` for each player and without the header against `views`; then for every line in order: `action` → `POST api/GaiaProject/Action/<id>` with the recorded `request` as the recorded `playerId`, assert the status and (through `JsonContract`) the response, and when the line has `views`, compare all three again; when it has none, assert the three views equal the most recent recorded views (a refused move changes nothing); `rollback` → the GET route with the recorded `actionId`, same comparisons. A failure message is `<recording> line <seq> viewer <id|anonymous>: <FirstDifference>`.
  Also `ReplayTests.TheRecorderIsOffInTheTestHost` (the recorder's filter is not registered and no file is created under `.recordings/` by a replay).
- [ ] **Step 6:** `dotnet test ./Backend/Test/Endpoint.Test/ -c Release` → all pass. If the replay of `opening-2p` reports differences that are wall-clock time by nature, add those property names to `JsonContract`'s list with a one-line reason each; any other difference is a finding to understand, not a path to ignore: report it.
- [ ] **Step 7: Prove the net catches things.** Make one deliberate change in the mapping (for example swap two fields in `Backend/Endpoint/Mapping/Profiles.cs`, or change a resource amount in a view), run the replay: it must fail with a message naming the recording, the line, the viewer and the JSON path. Put that message in the report. Undo the change with `git checkout` and run again: passes. Do the same once with a rule constant under `Backend/Libraries/Engine` that an action of the opening uses (a building or research cost, an income; not a constant used only when a game is created, since the recording starts after creation): the replay fails too. These two temporary changes are the one allowed exception to "no change to the game rules"; `git status --short` is empty before you go on.
- [ ] **Step 8:** `TZ=Asia/Tokyo dotnet test ./Backend/Test/Endpoint.Test/ -c Release` and `TZ=America/New_York ...` → both pass.
- [ ] **Step 9:** `dotnet build Backend/Backend.sln -c Release` → 0 errors; `dotnet test ./Backend/Test/Engine.Test/ -c Release` → all pass.
- [ ] **Step 10: Commit** (`test: replay recorded games against the API; first recording, the opening of a 2-player game`).

### Task 4: Skills say what is true now

**Files:**
- Modify: `.claude/skills/local-ci/SKILL.md`, `.claude/skills/local-dev/SKILL.md`, `.claude/skills/dev-flow/SKILL.md`, `.claude/skills/api-contract/SKILL.md`

- [ ] **Step 1: `local-ci`:** the backend block gains `dotnet test ./Backend/Test/Endpoint.Test/ --configuration Release` (needs no Supabase; it also runs in the Docker fallback), and its introduction counts the checks correctly.
- [ ] **Step 2: `local-dev`:** games played against the local API are recorded to `.recordings/<game id>.jsonl` (git-ignored); `npm run recording:add -- <game id> <name>` turns one into a replay test; do not edit a profile while its game is being recorded; `npm run walk` plays the opening of a two-player game in two headless browsers and what it needs running.
- [ ] **Step 3: `dev-flow`:** Stage 3's sentence that the Endpoint has no tests, and the Red-flags row "Nothing tests the Endpoint or the Svelte app", become true again: the Endpoint is covered by the replay test (what the API answers for recorded games), the Core library and the Svelte app have no tests.
- [ ] **Step 4: `api-contract`:** in "Check what can be checked", add the replay test: it fails when a change alters what `Game/{id}` or `Action` answer for a recorded game; a deliberate contract change means re-recording (`npm run walk`, `recording:add` under the same name after deleting the old file), in the same commit.
- [ ] **Step 5:** Run once each command this task added to a skill: `dotnet test ./Backend/Test/Endpoint.Test/ --configuration Release` (passes), and `npm run recording:add -- x opening-2p` (must refuse: the name exists). Run nothing else from the skills. **Commit** (`docs: skills know the recorder, the replay test and the walk`).

### Task 5: Run the `local-ci` skill on the sides the diff selects

- [ ] **Step 1:** `npm run supabase:status` answers (start the stack as `local-dev` says if not). Run the `local-ci` skill with the base set to the commit before Task 1. Every row is `pass`.
