# Backend step 4: the last of MongoDB leaves the libraries — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A saved game is plain JSON written by `System.Text.Json`; no MongoDB, Newtonsoft or MoreLinq package is referenced by `Backend/Libraries` or `Backend/Server`; every recorded game still replays and no snapshot answer changes.

**Architecture:** A new serializer is added beside the MongoDB one and proven to carry exactly what the old one carries, on every recorded game state and on a reflection-built graph of every stored class. Then storage, recorder and tests switch to it and the recordings' stored documents are converted; then the MongoDB attributes, base class and package are deleted; then the two remaining single-use packages.

**Tech Stack:** .NET 11, `System.Text.Json` (polymorphism attributes, `AllowOutOfOrderMetadataProperties`), xunit; `MongoDB.Bson` 3.4.0 until Task 5.

**Spec:** `docs/superpowers/specs/2026-11-28-backend-step4-mongo-leftovers-design.md`. Read it before your task: its section "Today's format, precisely" and its section 1 are the rules of the format, member by member.

## Global Constraints

- Work on `develop/upgrade`, commit straight to it, never branch, never touch `main`, never push. Stage the paths you changed, never `git add -A`.
- Every commit message ends with the `Co-Authored-By:` line for the Claude model you are, the one your own session's attribution notice gives.
- No change to the game rules, the views, the routes, the hub, the database schema or the website.
- A model class loses its MongoDB attributes and base class and gains only the `System.Text.Json` attributes the format needs. No member is renamed, retyped, added or removed (except where a task says so).
- No file under `Backend/Test/Server.Test/Snapshots/` changes in this step, and `UPDATE_SNAPSHOTS` is never set; under `Recordings/`, only Task 4 changes files, and only the two stored documents of each first line. Task 7 has the one stated exception to both (a new recording and the snapshots of its game lists).
- Each task runs both test projects whole rather than a narrow filter: the replays and snapshots are the judge of this step, and both projects run in under a minute.
- The only place `Backend/Libraries/Engine/Logic` changes is the one MoreLinq call in Task 6.
- Local addresses: API `http://localhost:5080` (`dotnet run --project Backend/Server --launch-profile Server`), website `http://localhost:3000`, Supabase API `http://127.0.0.1:54321`. Never port 5000.
- Supabase commands only against the local stack, from the repository root (`npm run supabase:*`). Never `link`, `db push`, `--linked`. `npm run supabase:reset` is allowed where a task says so; do not stop the stack.
- A process you start is stopped before you finish; the ports are left free. Never run two walks at once.
- Out of scope, do not touch: `.github/workflows/`, `Dockerfile`, `README.md`, `Frontend/`.
- Do not run the `local-ci` skill inside a task, and do not run or check `caffeinate`.

## Review Focus

1. A game that has ended: its `Actions` are null in storage and must read back as an empty list. → Task 2 (`AnEndedGamesActionsComeBackEmpty`), Task 3 (ended states) and Task 4 (replay of the three whole games).
2. A stored class no recording contains (auction state, the 28 action types nobody played, 8 decision types, a brainstone): the new format must carry every member. → Task 2, the reflection graphs.
3. Postgres reorders the keys of the stored object, so the discriminator is not first when a game is read back. → Task 4, the database round-trip test with an action and a pending decision (it exists: it must keep passing against the real local database).
4. A date read back in another kind or precision changes the log timestamps the views print. → Task 2, the date test; Task 4, snapshots unchanged.
5. The Bescods research action offers every track tied for lowest, not just one. → Task 6.

---

### Task 1: The old serializer gets its real name

**Files:**
- Rename: `Backend/Libraries/Engine/DataAccess/GameDocumentSerializer.cs` → `BsonGameDocumentSerializer.cs` (the class too)
- Modify: every caller (`SupabaseGameDataProvider`, `Backend/Server/Recording/RecordingFilter.cs`, the tests and fakes)

**Interfaces:**
- Produces: `BsonGameDocumentSerializer.ToJson<T>/FromJson<T>`, the MongoDB serializer under its new name. The name `GameDocumentSerializer` is free for the next task.

- [ ] **Step 1:** Rename the class and file and update every caller. Nothing else changes.
- [ ] **Step 2:** `git grep -nw GameDocumentSerializer -- Backend` → nothing (a caller left behind would silently switch to the new serializer in the next task and still compile). `dotnet build Backend/Backend.sln -c Release` → 0 errors; `dotnet test ./Backend/Test/Server.Test/ -c Release` and `dotnet test ./Backend/Test/Engine.Test/ -c Release` → all pass.
- [ ] **Step 3: Commit** (`refactor: the MongoDB game serializer is named for what it is`). The message ends with your own `Co-Authored-By:` line.

### Task 2: The new serializer, and every stored class through it

**Files:**
- Create: `Backend/Libraries/Engine/DataAccess/GameDocumentSerializer.cs`, `GameIds.cs`; `Backend/Test/Engine.Test/DataAccess/StoredFormat.cs` (the two checks as reusable helpers), `StoredFormatGraphTests.cs`
- Modify: model classes under `Backend/Libraries/Engine/Model` (attributes only)

**Interfaces:**
- Consumes: Task 1's `BsonGameDocumentSerializer`.
- Produces:
  - `public static class GameDocumentSerializer { public static string ToJson<T>(T document); public static T FromJson<T>(string json); }` on `System.Text.Json`, following the spec's section 1 exactly. No production code uses it yet.
  - `public static class GameIds { public static string New(); }`: 24 lowercase hex characters from random bytes.
  - `StoredFormat.AssertEquivalent<T>(T fromOldFormat, string context)` (public, in `Engine.Test`, which `Server.Test` will reference in Task 3): check 1: `n = New.ToJson(o1)`, `o2 = New.FromJson<T>(n)`, assert `Bson.ToJson(o2) == Bson.ToJson(o1)`; check 2: the JSON tree of `n` and the tree of `Bson.ToJson(o1)` have the same member names at every level, where: an old object whose only member name starts with `$` (`$numberInt`, `$numberLong`, `$date`, `$oid`) counts as one value; `_id` corresponds to `Id`; `_t` corresponds to `$type`, its value being the class name (the string, or the last element of the array), **except** that an old `_t` on an object whose declared type is not one of the three polymorphic bases is ignored (MongoDB writes it for `List<PowerIncome>` and `List<PowerTokenIncome>` inside `SortIncomesDecision`; the new format needs no marker there). A failure message carries `context` and the JSON path.

- [ ] **Step 1: Tests first** (`StoredFormatGraphTests`; they fail to compile, then fail):
  - `AFullGraphIsEquivalent`: built by reflection from `GaiaProjectGame` and `InitialGaiaProjectGameState`: every reachable class instantiated (`Activator.CreateInstance(type, nonPublic: true)`: `Building` has only a private constructor), every settable member non-default (non-public setters included), every list with at least one element, recursion stopped at depth 2 (a log has sub-logs), the two roots given a valid 24-hex `Id` (the old serializer rejects anything else). Every member or list typed as `PlayerAction`, `PendingDecision` or `Income` is exercised with one instance of **each** concrete subclass found by reflection, except `NullAction`: a list holds them all; a single-valued member (a player's pending decision) is covered by building one graph per subclass, or one player per subclass. Each graph goes through `StoredFormat.AssertEquivalent`.
  - `AnEmptyGraphIsEquivalent`: the same roots with every nullable member null and every `bool` false (only what a parameterless construction needs is kept): this is where "leave it out when null / when false" is tested, member by member.
  - `AnEndedGamesActionsComeBackEmpty`: a game with `Actions = null` → `ToJson` has no `Actions` member → `FromJson` gives an empty list, not null.
  - `ADateComesBackAsUtcMilliseconds`: theory over a local-kind and an unspecified-kind date with sub-millisecond ticks: what comes back is UTC, the same instant MongoDB would give, truncated to the millisecond; and a text date written as `…650Z`, `…65Z` and `…+00:00` reads to the same instant.
  - `PendingDecisionPlayerIdIsStored`.
  - `NoComputedMemberIsWritten`: for every stored class, by reflection, the members the new serializer writes are exactly its settable properties and public fields minus those marked `[JsonIgnore]`; a get-only property, **including one typed as a collection** (`GaiaProjectGame.PendingDecisions` is a computed `IEnumerable`, and `System.Text.Json`'s option for read-only properties does not cover collection types), is never written.
- [ ] **Step 2:** Implement `GameDocumentSerializer` and `GameIds`; add the attributes, guided by the failing tests: `[JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]` and one `[JsonDerivedType(typeof(X), nameof(X))]` per stored subclass on the three bases; ignore-when-null and ignore-when-default one for one beside each `[BsonIgnoreIfNull]` and `[BsonIgnoreIfDefault]`; `[JsonIgnore]` beside a `[BsonIgnore]` on a settable member; `[JsonInclude]` on `PendingDecision.PlayerId`; `[JsonConstructor]` on `Building`'s private constructor. Setter-less properties are dropped for every type by a type-info modifier in the serializer's options (not by attributes on 60 members). The MongoDB attributes all stay for now.
- [ ] **Step 3:** `dotnet test ./Backend/Test/Engine.Test/ -c Release` → all pass. Prove two tests can fail, undoing each change afterwards: remove the ignore-when-null attribute from `GaiaProjectGame.Actions` (`AnEndedGamesActionsComeBackEmpty` and `AnEmptyGraphIsEquivalent` fail); remove the type-info modifier (`NoComputedMemberIsWritten` fails naming a computed member).
- [ ] **Step 4: Commit** (`feat(engine): a System.Text.Json game serializer beside the MongoDB one; every stored class round-trips through both`). The message ends with your own `Co-Authored-By:` line.

### Task 3: The proof on every recorded state

**Files:**
- Create: `Backend/Test/Server.Test/StoredFormatProofTests.cs`
- Modify: `Backend/Test/Server.Test/Server.Test.csproj` (a reference to `Engine.Test` for `StoredFormat`, or the helper moved to a place both test projects can use: say which)

**Interfaces:**
- Consumes: Task 2's `StoredFormat.AssertEquivalent`.
- Produces: `StoredFormatProofTests.EveryRecordedStateIsEquivalent(recording)`.

- [ ] **Step 1:** A theory over every recording: the two documents of the `created` line (read with `BsonGameDocumentSerializer`), then, replaying the recording with the test host as the replay test does (`SnapshotServer.Replay` or `ReplayTests`' loop), after every line the game the in-memory storage holds (`GetGame`, which reads the stored old-format text) and its initial state while it exists. Each goes through `StoredFormat.AssertEquivalent` with the recording name and line as context. The three whole games end, so ended states (no `Actions` in the stored text) are covered.
- [ ] **Step 2:** `dotnet test ./Backend/Test/Server.Test/ -c Release` → all pass. If a state fails, the fault is in the new serializer or its attributes (Task 2's files): fix it there and add the case to `StoredFormatGraphTests`.
- [ ] **Step 3: Commit** (`test: every state of every recorded game is equivalent in the new stored format`). The message ends with your own `Co-Authored-By:` line.

### Task 4: Switch storage to the new format

**Files:**
- Create: `Backend/Test/Server.Test/RecordingConverter.cs` (one-off, removed by Task 5)
- Modify: `Backend/Libraries/Engine/DataAccess/SupabaseGameDataProvider.cs`, `Backend/Server/Recording/RecordingFilter.cs`, `Backend/Test/Server.Test/Fakes/InMemoryGameData.cs` and the tests that read stored documents, the four files under `Backend/Test/Server.Test/Recordings/`

**Interfaces:**
- Consumes: `GameDocumentSerializer` (new, Task 2), `BsonGameDocumentSerializer` (old, Task 1), `GameIds`, `StoredFormatProofTests` (Task 3).
- Produces: every reader and writer of a stored game uses the new serializer and `GameIds.New()`; recordings whose `gameDocument` and `initialStateDocument` are in the new format.
- Follow the `api-contract` skill: both sides of the contract in this task's commit. (The `state` column's content changes; no table, column, C# row model or website type does.)

- [ ] **Step 1: The converter.** A test-project utility that runs only when the environment variable `CONVERT_RECORDINGS=1` is set (run it with `--filter RecordingConverter`): for each `Recordings/*.jsonl.gz` in the project's **source** folder (found the way the snapshot helper finds the project folder, not the test's output folder), rewrite the first line so that each of the two document strings becomes `GameDocumentSerializer.ToJson(BsonGameDocumentSerializer.FromJson<T>(text))`, and write the file back gzipped. Every other line is copied as bytes. The first line is edited with `System.Text.Json.Nodes` and written with `JavaScriptEncoder.UnsafeRelaxedJsonEscaping`, UTF-8 without BOM, `\n` line ends: do not pass it through Newtonsoft (it rewrites the dates of the other members). Without the variable the utility does nothing and passes.
- [ ] **Step 2:** Run it once. Prove it for all four files against `HEAD` (`git show HEAD:<file> | gunzip`): lines 2 to the end are byte-identical; line 1, parsed, equals `HEAD`'s line 1 in every member except `gameDocument` and `initialStateDocument`. Then switch the callers: `SupabaseGameDataProvider`, `RecordingFilter`, `InMemoryGameData`, and the tests that parse stored documents (`GameViewsTests`' helper that reads the last stored document, `InMemoryGameDataTests`' sample game); ids come from `GameIds.New()`. `StoredFormatProofTests` (Task 3) read old-format recordings and no longer can: reduce it to what still holds on converted recordings: for every stored document after every line, with `o` read by the new serializer, `New.ToJson(New.FromJson(New.ToJson(o))) == New.ToJson(o)` (a second-generation comparison: an ended game's stored text has no `Actions`, its rewrite has an empty list). The graph tests of Task 2 stay as they are.
- [ ] **Step 3:** `dotnet test ./Backend/Test/Server.Test/ -c Release` → all pass, with `git status --short` showing no change under `Snapshots/` and, under `Recordings/`, the four files modified. `gunzip -c <one recording> | head -1 | jq -r .gameDocument | head -c 300` shows plain JSON (no `$oid`, no `$numberInt`).
- [ ] **Step 4: The real database.** `npm run supabase:reset` (old-format rows would break the game lists), delete `.recordings/*.jsonl` (old-format local recordings, not in git), then `dotnet test ./Backend/Test/Engine.Test/ -c Release` → all pass, including `CreateSaveGet_WithActionAndPendingDecision_SurvivesTheDatabase` (the discriminator survives Postgres reordering the keys).
- [ ] **Step 5: For real.** Start the API; `node scripts/api-smoke.mjs` → 17/17; `node scripts/recording-smoke.mjs` → 5/5; stop it.
- [ ] **Step 6: Commit** (`feat!: games are stored as plain System.Text.Json documents; recordings converted`). The message ends with your own `Co-Authored-By:` line.

### Task 5: MongoDB leaves

**Files:**
- Delete: `Backend/Libraries/Engine/DataAccess/BsonGameDocumentSerializer.cs`, `Backend/Libraries/Common/Database/MongoEntity.cs`, `Backend/Libraries/Common/Database/Abstractions/IMongoEntity.cs`, `Backend/Libraries/Core/Model/GameNotes.cs`, `Backend/Test/Server.Test/RecordingConverter.cs`
- Modify: every model file with a `Bson*` attribute or `using MongoDB` (79 under `Backend/Libraries/Engine/Model`; `Notification.cs` under `Core/Model`), the `.csproj` of Common, Core and Engine, `Backend/Server/Users/UserViews.cs`, the tests that use `ObjectId` or the old serializer (`StoredFormat.cs`, `StoredFormatGraphTests.cs`, `StoredFormatProofTests.cs`, `InMemoryGameData.cs`, `InMemoryGameDataTests.cs`, `SupabaseGameDataProviderTests.cs`, `GameDocumentSerializerTests.cs`)

**Interfaces:**
- Consumes: Task 4's state (nothing reads or writes the old format any more).
- Produces: no reference to MongoDB anywhere under `Backend/`.
- Follow the `api-contract` skill: both sides of the contract in this task's commit. (`NotificationViewModel.Timestamp` is filled from `DateCreated`; no notification is ever returned, so no answer changes.)

- [ ] **Step 1:** Remove every `[Bson…]` attribute and `using MongoDB…` from the model classes, and `using GaiaProject.Common.Database;` where only `MongoEntity` needed it (`GaiaProjectGame.cs`, `InitialGaiaProjectGameState.cs`, `Notification.cs`). Classes that inherited `MongoEntity` get `public string Id { get; set; }` and lose the base class; `Notification` and `GameNotification` keep their members and get no JSON attributes; `UserViews` takes the notification's timestamp from `DateCreated`.
- [ ] **Step 2:** Delete the listed files and the `MongoDB.Bson` package references. In the tests, `ObjectId.GenerateNewId().ToString()` becomes `GameIds.New()`; the checks that compared against the old serializer are deleted; the graph tests stay as a round trip through the new serializer alone: `New.ToJson(New.FromJson(New.ToJson(o))) == New.ToJson(o)`, and the members written for each class equal its stored member set computed by reflection (settable properties and public fields, minus `[JsonIgnore]`), which `NoComputedMemberIsWritten` already asserts. `AnEndedGamesActionsComeBackEmpty`, the date test and `PendingDecisionPlayerIdIsStored` stay.
- [ ] **Step 3:** `git grep -n -i -e "mongo" -e "bson" -- Backend ':(exclude)Backend/Test/Server.Test/Snapshots' ':(exclude)Backend/Test/Server.Test/Recordings'` → nothing. `dotnet build Backend/Backend.sln -c Release` → 0 errors. `dotnet test ./Backend/Test/Engine.Test/ -c Release` and `dotnet test ./Backend/Test/Server.Test/ -c Release` → all pass; no change under `Snapshots/` or `Recordings/`.
- [ ] **Step 4: Commit** (`refactor!: MongoDB.Bson, its attributes and MongoEntity are gone`). The message ends with your own `Co-Authored-By:` line.

### Task 6: Newtonsoft and MoreLinq leave the Engine

**Files:**
- Modify: `Backend/Libraries/Engine/Logic/Board/Map/MapService.cs`, `Backend/Libraries/Engine/Logic/ActionHandlers/Rounds/BescodsResearchProgressActionHandler.cs`, `Backend/Libraries/Engine/Engine.csproj`, `Backend/Test/Engine.Test/Logic/Utils/MapServiceTests.cs`
- Create: `Backend/Test/Engine.Test/Logic/Utils/MapDataGolden.json` and its test; a test for the Bescods rule

**Interfaces:**
- Produces: `Engine.csproj` without `Newtonsoft.Json` and `morelinq`. `Backend/Test/Server.Test` keeps its own explicit `Newtonsoft.Json` reference (test-only).

- [ ] **Step 1: Golden file first, with the current loader.** `MapService` loads its data file into a private field (`_mapData`) and then builds a map with random rotations, so the golden file pins the **loaded data**, not a built map: a test constructs a `MapService`, reads `_mapData` by reflection and serialises that object with `System.Text.Json` (indented, fields and properties as they are) to a stable text. With the environment variable `WRITE_MAP_GOLDEN=1` it writes `MapDataGolden.json` into the test project's **source** folder (next to the test file, found from the test assembly's location upwards); otherwise it reads that file from the same place and compares. Write the file now, while Newtonsoft still loads the data, and commit it with this task.
- [ ] **Step 2:** `MapService` loads with `System.Text.Json` (names read case-insensitively). The golden test passes without the variable.
- [ ] **Step 3: The Bescods rule.** Read `BescodsResearchProgressActionHandler`: MoreLinq's `MinBy` returns **all** elements with the minimal key. Write a test for "two research tracks tied for the lowest step are both offered" (the game from `TestGameDataProvider`'s `ROUNDS_GAME` with a Bescods player; call the handler's `Handle` and read the decision it produces): it passes on today's code. Replace the MoreLinq call with `System.Linq`'s `MinBy` and see the test fail (that is the trap); then write "the minimum, then every element equal to it" and see it pass.
- [ ] **Step 4:** Remove both packages from `Engine.csproj` and the dead `using MoreLinq.Extensions` from `MapServiceTests.cs`. `git grep -n -i -e "using Newtonsoft" -e "using MoreLinq" -e "MoreLinq\." -- Backend/Libraries Backend/Server` → nothing (comments in `Backend/Server` that mention Newtonsoft as history stay), and `git grep -n -i -e "Newtonsoft" -e "morelinq" -- 'Backend/Libraries/*.csproj' 'Backend/Libraries/**/*.csproj' 'Backend/Server/*.csproj'` → nothing. `dotnet build Backend/Backend.sln -c Release` → 0 errors; both test projects pass; no change under `Snapshots/`.
- [ ] **Step 5: Commit** (`refactor: the Engine reads its map data with System.Text.Json and needs neither Newtonsoft nor MoreLinq`). The message ends with your own `Co-Authored-By:` line.

### Task 7: The whole thing, for real

**Files:**
- Create: one recording under `Backend/Test/Server.Test/Recordings/`

- [ ] **Step 1:** Start the API and the website as `.claude/skills/local-dev/SKILL.md` says. `node scripts/rls-smoke.mjs` → 8/8; `node scripts/api-smoke.mjs` → 17/17; `node scripts/recording-smoke.mjs` → 5/5; `npm run walk` → exit 0, `walk: 12 steps`.
- [ ] **Step 2:** `npm run walk:full` → a line starting `walk: ENDED` (at most 2 runs; a no-progress stop is the walk's known weakness, not this step's: run once more). Look at two screenshots in `.walk/`: a mid-game board and the final state. `npm run recording:add -- <game id> full-2p-json`. Its first line's documents are plain JSON.
- [ ] **Step 2b: The one exception to the snapshot rule.** The game-list tests run over every recording and need snapshot files for the new one. Run `UPDATE_SNAPSHOTS=1 dotnet test ./Backend/Test/Server.Test/ -c Release --filter GameListsTests` (it ends with the by-design failure saying snapshots were written); `git status --short` must show **only added** files under `Snapshots/GameListsTests/full-2p-json line …` and the new recording: any modified or deleted snapshot is a bug to report, not to commit. Then `dotnet test ./Backend/Test/Server.Test/ -c Release` → all pass.
- [ ] **Step 3:** Stop both processes. **Commit** (`test: a whole game recorded on the plain-JSON storage replays`). The message ends with your own `Co-Authored-By:` line.

### Task 8: Skills say what is true now

**Files:**
- Modify: `.claude/skills/api-contract/SKILL.md`, `.claude/skills/local-dev/SKILL.md`

- [ ] **Step 1: `api-contract`, the database section:** `games.state` and `initial_game_states.state` hold the game as plain JSON written by `GameDocumentSerializer` (`Backend/Libraries/Engine/DataAccess`): which members are stored (settable properties and public fields; a property without a setter never, whatever its type; members left out when null or false, and why a missing `Actions` must read back as an empty list), the three polymorphic families with their `$type` member and the rule that a new subclass must be added to its base class's `[JsonDerivedType]` list (a test fails otherwise), and that changing a stored class changes the format of games already saved: the round-trip tests and the recordings are what notice.
- [ ] **Step 2: `local-dev`:** local games saved before a change of the stored format cannot be read (the game lists fail as a whole): `npm run supabase:reset` and delete `.recordings/*.jsonl`.
- [ ] **Step 3:** `git grep -n -i -e "mongo" -e "bson" -- .claude/skills` → only `dev-flow/SKILL.md`'s sentence that this branch moves the app from Auth0 and MongoDB to Supabase, which stays true. **Commit** (`docs: skills describe the plain-JSON game storage`). The message ends with your own `Co-Authored-By:` line.

### Task 9: Run the `local-ci` skill on the sides the diff selects

- [ ] **Step 1:** `git status --short` is empty and `npm run supabase:status` answers. Run the `local-ci` skill with the base set to the commit before Task 1. Every row is `pass`.
