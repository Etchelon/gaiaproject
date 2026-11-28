# Backend step 4: the last of MongoDB leaves the libraries — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A saved game is plain JSON written by `System.Text.Json`; no MongoDB, Newtonsoft or MoreLinq package is referenced by `Backend/Libraries` or `Backend/Server`; every recorded game still replays and no snapshot answer changes.

**Architecture:** A new serializer is added beside the MongoDB one and proven to carry exactly what the old one carries, on every recorded game state and on a reflection-built graph of every stored class. Then storage, recorder and tests switch to it and the recordings' stored documents are converted; then the MongoDB attributes, base class and package are deleted; then the two remaining single-use packages.

**Tech Stack:** .NET 11, `System.Text.Json` (polymorphism attributes, `AllowOutOfOrderMetadataProperties`), xunit; `MongoDB.Bson` 3.4.0 until Task 3.

**Spec:** `docs/superpowers/specs/2026-11-28-backend-step4-mongo-leftovers-design.md`. Read it before your task: its section "Today's format, precisely" and its section 1 are the rules of the format, member by member.

## Global Constraints

- Work on `develop/upgrade`, commit straight to it, never branch, never touch `main`, never push. Stage the paths you changed, never `git add -A`.
- Every commit message ends with the `Co-Authored-By:` line for the Claude model you are, the one your own session's attribution notice gives.
- No change to the game rules (`Backend/Libraries/Engine/Logic`, except the one MoreLinq call in Task 4), the views, the routes, the hub, the database schema or the website.
- A model class loses its MongoDB attributes and base class and gains only the `System.Text.Json` attributes the format needs. No member is renamed, retyped, added or removed (except where a task says so).
- No file under `Backend/Test/Server.Test/Snapshots/` changes in this step, and `UPDATE_SNAPSHOTS` is never set. Under `Recordings/`, only Task 2 changes files, and only the two stored documents of each first line.
- Local addresses: API `http://localhost:5080` (`dotnet run --project Backend/Server --launch-profile Server`), website `http://localhost:3000`, Supabase API `http://127.0.0.1:54321`. Never port 5000.
- Supabase commands only against the local stack, from the repository root (`npm run supabase:*`). Never `link`, `db push`, `--linked`. `npm run supabase:reset` is allowed where a task says so; do not stop the stack.
- A process you start is stopped before you finish; the ports are left free. Never run two walks at once.
- Out of scope, do not touch: `.github/workflows/`, `Dockerfile`, `README.md`, `Frontend/`.
- Do not run the `local-ci` skill inside a task, and do not run or check `caffeinate`.

## Review Focus

1. A game that has ended: its `Actions` are null in storage and must read back as an empty list. → Task 1 (proof on ended states) and Task 2 (replay of the three whole games).
2. A stored class no recording contains (auction state, the 28 action types nobody played, 8 decision types, a brainstone): the new format must carry every member. → Task 1, the reflection graph.
3. Postgres reorders the keys of the stored object, so the discriminator is not first when a game is read back. → Task 2, the database round-trip test with an action and a pending decision (it exists: it must keep passing against the real local database).
4. A date read back in another kind or precision changes the log timestamps the views print. → Task 1, the date pin; Task 2, snapshots unchanged.
5. The Bescods research action offers every track tied for lowest, not just one. → Task 4.

---

### Task 1: The new serializer, beside the old one, and the proof

**Files:**
- Rename: `Backend/Libraries/Engine/DataAccess/GameDocumentSerializer.cs` → `BsonGameDocumentSerializer.cs` (class renamed too; every caller updated: nothing changes behaviour)
- Create: `Backend/Libraries/Engine/DataAccess/GameDocumentSerializer.cs` (the new one), `GameIds.cs`; tests `Backend/Test/Engine.Test/DataAccess/StoredFormatGraphTests.cs`, `Backend/Test/Server.Test/StoredFormatProofTests.cs`
- Modify: model classes under `Backend/Libraries/Engine/Model` (attributes only)

**Interfaces:**
- Produces: `public static class GameDocumentSerializer { public static string ToJson<T>(T document); public static T FromJson<T>(string json); }` on `System.Text.Json`, following the spec's section 1 exactly; `public static class GameIds { public static string New(); }` (24 lowercase hex characters from random bytes); `BsonGameDocumentSerializer` with the old behaviour, still used by every production and test caller. Nothing uses the new serializer yet except the tests of this task.

- [ ] **Step 1: The proof first** (it fails to compile, then fails). In `Server.Test`, `StoredFormatProofTests`, a theory over every recording: take the two documents of the `created` line, then replay the recording and after every line take the game document from the in-memory storage (and the initial-state document while it exists). For each old text `t` of type `T`: `o1 = Bson.FromJson<T>(t)`; `n = New.ToJson(o1)`; `o2 = New.FromJson<T>(n)`; assert `Bson.ToJson(o2) == Bson.ToJson(o1)` (check 1); assert that at every level of the JSON tree the member names of `n` equal those of `Bson.ToJson(o1)` with `_id` → `Id` and `_t` → `$type` (check 2: compare the two trees structurally; a discriminator's value is the class name in `n` and the last element of the array, or the string, in the old text). A failure names the recording, the line and the JSON path.
- [ ] **Step 2: The reflection graph** (`Engine.Test`, `StoredFormatGraphTests`): starting from `GaiaProjectGame` and `InitialGaiaProjectGameState`, build objects in which every reachable class is instantiated, every settable member (non-public setters included) has a non-default value, every list has at least one element, and every list or member typed as one of the three polymorphic bases (`PlayerAction`, `PendingDecision`, `Income`) is exercised with one instance of **each** concrete subclass found by reflection, except `NullAction`. Run checks 1 and 2 on them. Also: `EveryDateReadBackIsUtcWithWholeMilliseconds` (a local-kind date with ticks goes in; what comes back is UTC, same instant truncated to the millisecond) and `PendingDecisionPlayerIdIsStored`.
- [ ] **Step 3:** Implement `GameDocumentSerializer` and `GameIds`, and add the `System.Text.Json` attributes to the model classes, guided by the failing checks: `[JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]` and one `[JsonDerivedType(typeof(X), nameof(X))]` per subclass on the three bases; ignore-when-null and ignore-when-default one for one beside each `[BsonIgnoreIfNull]` and `[BsonIgnoreIfDefault]`; `[JsonIgnore]` beside a `[BsonIgnore]` on a settable member; `[JsonInclude]` on `PendingDecision.PlayerId`; `[JsonConstructor]` on `Building`'s private constructor. The MongoDB attributes all stay for now.
- [ ] **Step 4:** `dotnet test ./Backend/Test/Server.Test/ -c Release` and `dotnet test ./Backend/Test/Engine.Test/ -c Release` → all pass. Then prove the proof can fail, twice, undoing each change afterwards: remove one ignore-when-null attribute from `GaiaProjectGame.Actions` (the proof must fail on an ended state); make the new serializer write read-only properties (check 2 must fail naming a computed member such as `Hex.Id`).
- [ ] **Step 5: Commit** (`feat(engine): a System.Text.Json game serializer beside the MongoDB one, proven equivalent on every recorded state`). The message ends with your own `Co-Authored-By:` line.

### Task 2: Switch storage to the new format

**Files:**
- Create: `Backend/Test/Server.Test/RecordingConverter.cs` (one-off, removed by Task 3)
- Modify: `Backend/Libraries/Engine/DataAccess/SupabaseGameDataProvider.cs`, `Backend/Server/Recording/RecordingFilter.cs`, `Backend/Test/Server.Test/Fakes/InMemoryGameData.cs` and the tests that read stored documents, the four files under `Backend/Test/Server.Test/Recordings/`

**Interfaces:**
- Consumes: Task 1's `GameDocumentSerializer` (new), `BsonGameDocumentSerializer` (old), `GameIds`.
- Produces: every reader and writer of a stored game uses the new serializer and `GameIds.New()`; recordings whose `gameDocument` and `initialStateDocument` are in the new format.
- Follow the `api-contract` skill: both sides of the contract in this task's commit. (The `state` column's content changes; no table, column, C# row model or website type does.)

- [ ] **Step 1: The converter.** A test-project utility that runs only when the environment variable `CONVERT_RECORDINGS=1` is set: for each `Recordings/*.jsonl.gz` in the **source** folder, rewrite the first line so that each of the two document strings becomes `GameDocumentSerializer.ToJson(BsonGameDocumentSerializer.FromJson<T>(text))`, leave every other byte of every other line as it is, and write the file back gzipped. Without the variable it does nothing and passes.
- [ ] **Step 2:** Run it once. Then switch the callers: `SupabaseGameDataProvider`, `RecordingFilter`, `InMemoryGameData`, and any test that parses a stored document; ids come from `GameIds.New()`. `StoredFormatProofTests` (Task 1) read old-format recordings and no longer can: reduce them to what still holds on converted recordings (every stored document, after every line, round-trips through the new serializer to identical text) and keep the reflection graph tests as they are.
- [ ] **Step 3:** `dotnet test ./Backend/Test/Server.Test/ -c Release` → all pass, with `git status --short` showing no change under `Snapshots/` and, under `Recordings/`, the four files modified. Check one recording by hand: `gunzip -c ... | head -1 | jq -r .gameDocument | head -c 300` shows plain JSON (no `$oid`, no `$numberInt`), and `gunzip -c ... | sed -n 2p` equals the same line at `HEAD`.
- [ ] **Step 4: The real database.** `npm run supabase:reset` (old-format rows would break the game lists), delete `.recordings/*.jsonl` (old-format local recordings, not in git), then `dotnet test ./Backend/Test/Engine.Test/ -c Release` → all pass, including `CreateSaveGet_WithActionAndPendingDecision_SurvivesTheDatabase` (the discriminator survives Postgres reordering the keys).
- [ ] **Step 5: For real.** Start the API; `node scripts/api-smoke.mjs` → 17/17; `node scripts/recording-smoke.mjs` → 5/5; stop it.
- [ ] **Step 6: Commit** (`feat!: games are stored as plain System.Text.Json documents; recordings converted`). The message ends with your own `Co-Authored-By:` line.

### Task 3: MongoDB leaves

**Files:**
- Delete: `Backend/Libraries/Engine/DataAccess/BsonGameDocumentSerializer.cs`, `Backend/Libraries/Common/Database/MongoEntity.cs`, `Backend/Libraries/Common/Database/Abstractions/IMongoEntity.cs`, `Backend/Libraries/Core/Model/GameNotes.cs`, `Backend/Test/Server.Test/RecordingConverter.cs`
- Modify: every model file with a `Bson*` attribute or `using MongoDB` (79 under `Backend/Libraries/Engine/Model`, 2 under `Core/Model`), the `.csproj` of Common, Core and Engine, `Backend/Server/Users/UserViews.cs`, the tests that use `ObjectId` or the old serializer

**Interfaces:**
- Consumes: Task 2's state (nothing reads or writes the old format any more).
- Produces: no reference to MongoDB anywhere under `Backend/`.
- Follow the `api-contract` skill: both sides of the contract in this task's commit. (`NotificationViewModel.Timestamp` is filled from `DateCreated`; no notification is ever returned, so no answer changes.)

- [ ] **Step 1:** Remove every `[Bson…]` attribute and `using MongoDB…` from the model classes. Classes that inherited `MongoEntity` get `public string Id { get; set; }` and lose the base class; `Notification` and `GameNotification` keep their members and get no JSON attributes; `UserViews` takes the notification's timestamp from `DateCreated`.
- [ ] **Step 2:** Delete the listed files and the `MongoDB.Bson` package references. In the tests, `ObjectId.GenerateNewId().ToString()` becomes `GameIds.New()`; the checks that compared against the old serializer are deleted; the reflection graph tests stay as a round trip through the new serializer (object → text → object → text gives the same text, every member name present).
- [ ] **Step 3:** `git grep -n -i -e "mongo" -e "bson" -- Backend ':(exclude)Backend/Test/Server.Test/Snapshots' ':(exclude)Backend/Test/Server.Test/Recordings'` → nothing. `dotnet build Backend/Backend.sln -c Release` → 0 errors. `dotnet test ./Backend/Test/Engine.Test/ -c Release` and `dotnet test ./Backend/Test/Server.Test/ -c Release` → all pass; no change under `Snapshots/` or `Recordings/`.
- [ ] **Step 4: Commit** (`refactor!: MongoDB.Bson, its attributes and MongoEntity are gone`). The message ends with your own `Co-Authored-By:` line.

### Task 4: Newtonsoft and MoreLinq leave the Engine

**Files:**
- Modify: `Backend/Libraries/Engine/Logic/Board/Map/MapService.cs`, `Backend/Libraries/Engine/Logic/ActionHandlers/Rounds/BescodsResearchProgressActionHandler.cs`, `Backend/Libraries/Engine/Engine.csproj`, `Backend/Test/Engine.Test/Logic/Utils/MapServiceTests.cs`
- Create: `Backend/Test/Engine.Test/Logic/Utils/MapDataGolden.json` and its test; a test for the Bescods rule

**Interfaces:**
- Produces: `Engine.csproj` without `Newtonsoft.Json` and `morelinq`. `Backend/Test/Server.Test` keeps its own explicit `Newtonsoft.Json` reference (test-only).

- [ ] **Step 1: Golden file first, with the current loader.** A test that, for every map shape the loader supports, loads the map data through `MapService` exactly as the game does and serialises what was loaded to a stable JSON text; with the environment variable `WRITE_MAP_GOLDEN=1` it writes `MapDataGolden.json`, otherwise it compares with it. Write the file now, while Newtonsoft still loads the data, and commit it with this task.
- [ ] **Step 2:** `MapService` loads with `System.Text.Json` (names read case-insensitively). The golden test passes without the variable.
- [ ] **Step 3: The Bescods rule.** Read `BescodsResearchProgressActionHandler`: MoreLinq's `MinBy` returns **all** elements with the minimal key. Write a failing-then-passing test for "two research tracks tied for the lowest step are both offered" (build the game from `TestGameDataProvider`'s fixture with a Bescods player), then replace the call with: the minimum, then every element equal to it. If building that fixture is out of proportion, test the selection as a small pure function extracted from the handler and say so in the report.
- [ ] **Step 4:** Remove both packages from `Engine.csproj` and the dead `using MoreLinq.Extensions` from `MapServiceTests.cs`. `git grep -n -e "Newtonsoft" -e "MoreLinq" -- Backend/Libraries Backend/Server` → nothing. `dotnet build Backend/Backend.sln -c Release` → 0 errors; both test projects pass; no change under `Snapshots/`.
- [ ] **Step 5: Commit** (`refactor: the Engine reads its map data with System.Text.Json and needs neither Newtonsoft nor MoreLinq`). The message ends with your own `Co-Authored-By:` line.

### Task 5: The whole thing, for real

**Files:**
- Create: one recording under `Backend/Test/Server.Test/Recordings/`

- [ ] **Step 1:** Start the API and the website as `.claude/skills/local-dev/SKILL.md` says. `node scripts/rls-smoke.mjs` → 8/8; `node scripts/api-smoke.mjs` → 17/17; `node scripts/recording-smoke.mjs` → 5/5; `npm run walk` → exit 0, `walk: 12 steps`.
- [ ] **Step 2:** `npm run walk:full` → a line starting `walk: ENDED` (at most 2 runs; a no-progress stop is the walk's known weakness, not this step's: run once more). Look at two screenshots in `.walk/`: a mid-game board and the final state. `npm run recording:add -- <game id> full-2p-json`; `dotnet test ./Backend/Test/Server.Test/ -c Release` → all pass, the new recording included. Its first line's documents are plain JSON.
- [ ] **Step 3:** Stop both processes. **Commit** (`test: a whole game recorded on the plain-JSON storage replays`). The message ends with your own `Co-Authored-By:` line.

### Task 6: Skills say what is true now

**Files:**
- Modify: `.claude/skills/api-contract/SKILL.md`, `.claude/skills/local-dev/SKILL.md`

- [ ] **Step 1: `api-contract`, the database section:** `games.state` and `initial_game_states.state` hold the game as plain JSON written by `GameDocumentSerializer` (`Backend/Libraries/Engine/DataAccess`): which members are stored (settable properties and fields; read-only properties never), the three polymorphic families with their `$type` member and the rule that a new subclass must be added to its base class's `[JsonDerivedType]` list (a test fails otherwise), and that changing a stored class changes the format of games already saved: the round-trip tests and the recordings are what notice.
- [ ] **Step 2: `local-dev`:** local games saved before a change of the stored format cannot be read (the game lists fail as a whole): `npm run supabase:reset` and delete `.recordings/*.jsonl`.
- [ ] **Step 3:** `git grep -n -i -e "mongo" -e "bson" -- .claude/skills` → nothing. **Commit** (`docs: skills describe the plain-JSON game storage`). The message ends with your own `Co-Authored-By:` line.

### Task 7: Run the `local-ci` skill on the sides the diff selects

- [ ] **Step 1:** `git status --short` is empty and `npm run supabase:status` answers. Run the `local-ci` skill with the base set to the commit before Task 1. Every row is `pass`.
