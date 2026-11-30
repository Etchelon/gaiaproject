# Rule tests for the base game Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Every rule of the base Gaia Project game is pinned by a test in a new `Backend/Test/Rules.Test` project, with expected values taken from the rulebook and FAQ, tied to a machine-checked checklist.

**Architecture:** A scenario helper (`RuleGame`) builds a game on the rulebook's fixed introductory map, stores it in an in-memory `IProvideGameData`, and plays moves through the server's own path, `GameManager.HandleAction(gameId, action)`. Rule tests are grouped by rulebook chapter, each tagged `[Trait("Rule", "<id>")]`; a guard test ties those traits to `CHECKLIST.md` in both directions. A Node script measures the rule tests' coverage and compares it with `COVERAGE-EXCEPTIONS.md`; a small .NET console turns a live game into a snapshot file.

**Tech Stack:** C# / .NET 11, xunit 2.9.3, the .NET test SDK's "Code Coverage" collector (cobertura output), Node 22 (no dependencies) for the coverage script.

**Spec:** `docs/superpowers/specs/2026-11-29-rule-tests-design.md` (read it before any task).

## Global Constraints

**Every task's implementer reads this section, the File structure, and Task 2's "Checklist format", "Known bugs" and "Later" paragraphs before starting, whatever task they were given.** Test classes live in namespace `Rules.Test.<Folder>` (for example `Rules.Test.Construction`), so `--filter "FullyQualifiedName~Rules.Test.Construction"` selects a chapter.

- Branch `chore/tests` (from `main`). Start commit: the commit that adds this plan; reviews and `local-ci` measure from it. Never push to, commit to or merge into `main`. Do not push at all unless the owner asks.
- Every commit message, in every task, ends with a blank line and:
  `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`
- **Expected values come from the rulebook and the FAQ, never from running the code and copying its output.** The referee: `~/Downloads/EN_Gaia_rulebook_lo.pdf` (24 pages, October 2017) and `~/Downloads/Gaia_FAQ_v1.0.pdf` (Errata and FAQ v1.0, 14 November 2017). Read them with the Read tool (`pages` parameter). Where the FAQ corrects the rulebook, the FAQ wins. Never copy their text into the repository and never add the PDFs to it: cite as `RB p.12` or `FAQ "<heading>"` and state the rule in your own words.
- Production code (`Backend/Libraries/**`, `Backend/Server/**`) changes only to make code testable, never in behaviour. Expected: no production change at all. Any change there must leave `dotnet test Backend/Test/Server.Test` passing with no file under `Backend/Test/Server.Test/` changed.
- `Backend/Test/Server.Test/` and `Backend/Test/Engine.Test/` are not modified (the solution file and CI may list the new project).
- A test that disagrees with the engine is **not** edited to match the engine. Re-read the rulebook and FAQ, re-check the test's setup; if the engine is still wrong, the test becomes a known bug (Task 2 says how).
- A move the engine refuses with a plain exception or `InvalidPhaseException` instead of `InvalidActionException` is a refusal, not a bug: add a line to `Backend/Test/Rules.Test/LATER.md`.
- UX matters (what the website offers, how errors read) are not rule tests. Note them in `LATER.md` if found; do not test them.
- No `Skip =` on any test, no commented-out tests, no `TODO` in test code.

## Review Focus

1. **A rule test that checks a value a shortcut set rather than one a move produced** (for example: give Taklons 6 ore, then assert 6 ore). Every rule test asserts a result of a played move, a played round end or a played game end, and its expected numbers must be derivable from the cited page. Reviewers check this on every chapter task.
2. **`Refuses` passing for a move the engine actually accepted**, or for a move refused only because it was sent as the wrong player. Task 1's helper self-tests pin both: `Refuses` on a legal move fails the test; `Play` as a non-active player is reported as such, not silently re-routed.
3. **A snapshot written by the hosted database** (Postgres `jsonb` reorders keys, so `$type` is not first) must load. Task 1 pins it with a self-test that loads a document whose `$type` keys come last.
4. **Checklist parsing edge cases:** duplicate ids, a trait on a class instead of a method, a `Rule` trait naming a row that does not exist, a `known-bug` row whose tests lack `Status=KnownBug`. Task 2's guard self-tests pin each.
5. **Compiler-generated members in the coverage report** (async state machines `<HandleAction>d__12`, lambdas `<Method>b__3_0`, local functions `<Method>g__Local|5_0`) must be attributed to the member they come from, or the exceptions file keyed by member cannot work. Task 3 pins it with a fixture report.

---

## File structure

```
Backend/Test/Rules.Test/
  Rules.Test.csproj                  references Engine and Core; copies Snapshots/*.json and CHECKLIST.md to output
  CHECKLIST.md                       the rule list (Task 2 format, Task 4 content)
  KNOWN-BUGS.md                      engine breaks a rule (Task 2 format)
  LATER.md                           non-rule findings for the smoothing round
  COVERAGE-EXCEPTIONS.md             uncovered members with a reason (Task 3 format, Task 14 content)
  Scenario/
    RuleGame.cs                      the helper: start, skip ahead, play, refuse, check, snapshot I/O
    Boards.cs                        fixed boards (introductory map, fixed tiles)
    InMemoryGameData.cs              copy of Server.Test/Fakes/InMemoryGameData.cs, namespace changed
    NoUsers.cs                       IProvideUserData stub for GameManager's UserManager
    RuleCheckException.cs            failure with player, field, expected, actual and the moves played
  Guard/
    ChecklistGuardTests.cs           ties CHECKLIST.md and the Rule traits together
    ScenarioSelfTests.cs             tests of the helper itself (trait Kind=Helper, not Rule)
  Snapshots/                         snapshot files (*.json)
  Setup/ Turns/ Power/ Construction/ Gaia/ Research/ Technology/ Federations/ Scoring/ Races/ Variants/
                                     rule tests, one folder per rulebook chapter
Backend/Tools/Snapshot/
  Snapshot.csproj, Program.cs        live game -> Snapshots/<name>.json
scripts/rules-coverage.mjs           coverage + exceptions comparison + known-bug check
scripts/rules-coverage.test.mjs      fixture tests for the script (node --test)
scripts/fixtures/rules-coverage/     a small cobertura report and exceptions file
```

Modified: `Backend/Backend.sln` (two projects), `.github/workflows/ci.yml` (one step), `.claude/skills/local-ci/SKILL.md` (one line), root `package.json` (two scripts).

---

### Task 1: The rule test project and the scenario helper

**Files:**
- Create: `Backend/Test/Rules.Test/Rules.Test.csproj`, `Scenario/RuleGame.cs`, `Scenario/Boards.cs`, `Scenario/InMemoryGameData.cs`, `Scenario/NoUsers.cs`, `Scenario/RuleCheckException.cs`, `Guard/ScenarioSelfTests.cs`, `Construction/MineTests.cs`, `Snapshots/self-test-reordered.json`
- Modify: `Backend/Backend.sln`, `.github/workflows/ci.yml`, `.claude/skills/local-ci/SKILL.md`

**Interfaces:**
- Produces (all in namespace `Rules.Test.Scenario`):
  - `static RuleGame RuleGame.Start(params Race[] racesInTurnOrder)` — 2 to 4 races; players get ids `"P1"`..`"P4"` in that order; board `Boards.Introductory(n)`; options `FactionSelectionMode = Random`, `Auction = false`, `RotateSectorsInSetup = false`, `StartingVPs = 10`, `MapShape` the introductory shape. Races are assigned before `Factory.InitialSetupPhase` and `Factory.InitialPlayerState(race, turnOrder)` run, exactly as `GameManager.CreateGame` does after randomizing. The game is in `SetupSubPhase.InitialPlacement`.
  - `static RuleGame RuleGame.StartWithoutRaces(int players, GameOptions options)` — introductory board, players `"P1"`..; no race assigned and no `PlayerState` built; `Factory.InitialSetupPhase` decides the sub-phase from the options (`SelectRaces`, `Auction` or `LastPlayerAssemblesMap`). For the race selection, auction and sector rotation variants (Task 5), which create player state through their own effects.
  - `static RuleGame RuleGame.Create(CreateGameCommand command, string createdBy)` — goes through `GameManager.CreateGame` (with `NoUsers`), so the engine's own randomizing runs. Board positions are then random: tests using it check properties only (turn order is a permutation, races are distinct, starting VPs), never hexes or tiles.
  - `static RuleGame RuleGame.FromSnapshot(string name)` — loads `Snapshots/<name>.json` with `GameDocumentSerializer.FromJson<GaiaProjectGame>`.
  - `RuleGame SkipSetup(IReadOnlyDictionary<Race, string[]> startingHexIds, IReadOnlyDictionary<Race, RoundBoosterType> boosters)` — **plays** the real setup actions (`PlaceInitialStructureAction`, `SelectStartingRoundBoosterAction`) in the order the engine asks for them, so the game reaches round 1 actions by the engine's own rules.
  - `RuleGame SkipSetupWithDefaults()` — `SkipSetup` with defaults from `Boards`, chosen by seat, not by race: the k-th player to place takes the k-th default hex of its home planet type on that map, and the k-th player to pick a booster takes the k-th booster still free.
  - `RuleGame SkipToRound(int round)` — **plays** passes (each player passes with the first free booster) until round `round` reaches its action phase, resolving any decision with its first option. Income and Gaia phases run by the engine's own rules on the way.
  - `RuleGame Edit(Race race, Action<PlayerState> change)` and `RuleGame EditGame(Action<GaiaProjectGame> change)` — shortcuts: load, change, save. No rule runs.
  - `RuleGame PlaceBuilding(Race race, string hexId, BuildingType type)` — shortcut that puts a building on a hex and keeps derived state (`Buildings` counts, `KnownPlanetTypes`, `ColonizedSectors`, `Incomes`) consistent, as the engine would after building it. `IncomeUtils` is `internal`: update incomes through the public effect, `new IncomeVariationEffect(IncomeSource.Buildings) { PlayerId = id }.ApplyTo(game)` — no `InternalsVisibleTo`, no production change.
  - `RuleGame GiveTechnologyTile(Race race, int tileId, bool advanced, StandardTechnologyTileType? covered = null)` — shortcut through the public `AcquireTechnologyTileEffect` (then the matching `IncomeVariationEffect`), so a tile's income is consistent.
  - `HandleActionResult Play(Race race, PlayerAction action)` — sets `action.PlayerId`, calls `GameManager.HandleAction(gameId, action)`; throws `RuleCheckException` when the result is a failure or an exception escapes (message: who, what, the engine's message, the moves so far).
  - `Refusal Refuses(Race race, PlayerAction action, string? messageContains = null)` — passes only when the engine returns `Failure` or throws, **and** the stored document is byte-identical before and after (`GameDocumentSerializer.ToJson`). Fails with "the engine accepted the move" otherwise. When the race is not the active player, fails with "<race> is not the active player (<active> is)" so a test cannot pass by asking the wrong player. Returns `record Refusal(bool Clean, string Message, Type? ExceptionType)`: `Clean` is true for an `InvalidActionException` failure; a test whose refusal is not clean adds a line to `LATER.md`.
  - `Refusal RefusesOutOfTurn(Race race, PlayerAction action)` — for the rule "only the active player acts": requires that `race` is **not** active, plays it, and checks the same refusal and unchanged state.
  - `GaiaProjectGame Game` (fresh load from the store), `PlayerInGame Player(Race race)`, `Hex Hex(string hexId)`, `Race ActiveRace`.
  - `void Expect<T>(string what, T expected, T actual)` — throws `RuleCheckException` with `what`, both values and the moves played.
  - `void SaveSnapshot(string path)` — writes `Game` with `GameDocumentSerializer.ToJson` (Task 13's console writes the same format through the same serializer).
  - `static class Boards`: `BoardState Introductory(int players)` (the only board for now: the spec's "small catalogue" starts with this one and grows when a test needs another); `IReadOnlyList<string> DefaultStartingHexes(int players, PlanetType home)` in a fixed order per map (the rulebook's first-game placements when it gives them, otherwise legal home-planet hexes far enough apart).
- Consumes: `GameManager(ILogger<GameManager>, IProvideGameData, UserManager)`, `UserManager(IProvideUserData)`, `Factory`, `MapService(int, MapShape)`, `GameDocumentSerializer`.

`Boards.Introductory(n)` follows `Backend/Test/Engine.Test/Logic/ActionHandlers/TestBoardProvider.cs` (copy, do not reference): `MapService` with `IntroductoryGame2P` / `IntroductoryGame34P` (no shuffle, rotation 0), scoring tiles, final scoring tiles, research board, boosters (`players + 3`) and federation tokens chosen deterministically, final-scoring counts starting at 0 (not random). Where the rulebook prescribes the first-game setup (RB p.4-5), use it.

- [ ] **Step 1: Create the project.** `Rules.Test.csproj` like `Engine.Test.csproj` (net11.0, xunit 2.9.3, xunit.runner.visualstudio 3.1.1, Microsoft.NET.Test.Sdk 17.14.1, `<Nullable>enable</Nullable>`), references `../../Libraries/Engine/Engine.csproj` and `../../Libraries/Core/Core.csproj`, `Microsoft.Extensions.Logging.Abstractions` for `NullLogger` if not already transitive; `CHECKLIST.md` and `Snapshots/*.json` copied to output (`PreserveNewest`). Add it to `Backend/Backend.sln` with `dotnet sln Backend/Backend.sln add Backend/Test/Rules.Test/Rules.Test.csproj`.

- [ ] **Step 2: Write the helper's self-tests** in `Guard/ScenarioSelfTests.cs`, class trait `[Trait("Kind", "Helper")]`:

```csharp
[Fact] public void StartPutsTheGameInInitialPlacement()
{
    var g = RuleGame.Start(Race.Terrans, Race.Taklons);
    Assert.Equal(GamePhase.Setup, g.Game.CurrentPhaseId);
    Assert.Equal(SetupSubPhase.InitialPlacement, g.Game.Setup.SubPhase);
}
[Fact] public void SkipSetupReachesRoundOneActions()
{
    var g = RuleGame.Start(Race.Terrans, Race.Taklons).SkipSetupWithDefaults();
    Assert.Equal(GamePhase.Rounds, g.Game.CurrentPhaseId);
    Assert.Equal(1, g.Game.Rounds.CurrentRound);
    Assert.Equal(RoundSubPhase.Actions, g.Game.Rounds.SubPhase);
}
[Fact] public void RefusesFailsWhenTheEngineAcceptsTheMove()   // a legal mine build passed to Refuses
    => Assert.Throws<RuleCheckException>(() => /* Refuses(legal ColonizePlanetAction) */);
[Fact] public void RefusesNamesTheActivePlayerWhenAskedForTheWrongOne()
    // message contains "is not the active player"
[Fact] public void PlayReportsAFailureWithTheEngineMessage()
    // an out-of-range ColonizePlanetAction through Play throws RuleCheckException containing "out of range"
[Fact] public void SnapshotRoundTripsAndLoadsReorderedTypeKeys()
    // SaveSnapshot to a temp file, FromSnapshot-equivalent load gives the same ToJson;
    // the raw text of Snapshots/self-test-reordered.json never has "$type" as the first key of an object
    // (assert with a regex over "{\s*\"\$type\""), and RuleGame.FromSnapshot("self-test-reordered") loads it
[Theory] [MemberData(nameof(SameColourPairsAnd3And4PlayerGames))]
public void SkipSetupWithDefaultsWorksForAnySeating(Race[] races)
    // Terrans+Lantids, Taklons+Ambas, Gleens+Xenos... (every same-colour pair), plus one 3- and one 4-player game:
    // SkipSetupWithDefaults reaches round 1 actions
[Fact] public void SkipToRoundReachesTheActionPhaseOfThatRound()
    // SkipToRound(3): CurrentRound 3, SubPhase Actions
[Fact] public void RefusesOutOfTurnRequiresAnInactivePlayer()
    // on the active player it throws RuleCheckException
[Fact] public void StartWithoutRacesHonoursTheOptions()
    // FactionSelectionMode TurnOrder -> SelectRaces; Auction + Random -> Auction
[Fact] public void CreateGoesThroughTheEngine()
    // RuleGame.Create(2 players, Random modes): distinct races, turn order 1..2
[Fact] public void TheBoardIsTheSameEveryTime()
    // two Starts with the same races give identical ToJson of BoardState
```

- [ ] **Step 3: Run them to see them fail.** `dotnet test Backend/Test/Rules.Test` — expected: build errors (types missing).

- [ ] **Step 4: Implement `Scenario/*`.** `InMemoryGameData`: copy `Backend/Test/Server.Test/Fakes/InMemoryGameData.cs`, change the namespace, add `Put(GaiaProjectGame)` for `Start`/`FromSnapshot`/shortcuts. `NoUsers`: `IProvideUserData` whose `GetUsername(id)` returns `id` and the rest throw `NotSupportedException`. `Snapshots/self-test-reordered.json`: produce it from a `SkipSetupWithDefaults` game by moving every `"$type"` key to the end of its object (one-off, by a throwaway snippet; commit only the JSON).

- [ ] **Step 5: Run the self-tests.** `dotnet test Backend/Test/Rules.Test --filter Kind=Helper` — expected: all passed, none skipped.

- [ ] **Step 6: Prove the helper with three rule tests** in `Construction/MineTests.cs` (traits `ACT-MINE-01`, `ACT-MINE-02`, `ACT-MINE-03` — Task 4 gives them their final rows; until then Task 2's guard does not exist). Read RB p.10-11 ("Build a Mine") first and take the numbers from there:
  - building a mine on the race's home planet type costs 1 ore and 2 credits;
  - each terraforming step costs the ore the race's terraforming level says (3 at level 0), and Terrans need N steps from their home type to the target type per the terraforming wheel;
  - a planet beyond navigation range is refused.

- [ ] **Step 7: Run them.** `dotnet test Backend/Test/Rules.Test` — expected: all pass. A failure is investigated per the Global Constraints, not patched; if the engine is wrong, add `[Trait("Status", "KnownBug")]` now and report it — Task 2 adds its ledger row.

- [ ] **Step 8: Wire CI and local-ci.** `.github/workflows/ci.yml`, job `backend`, after "Server tests":
```yaml
      - name: Rule tests (without known bugs)
        run: dotnet test Backend/Test/Rules.Test --configuration Release --no-build --filter "Status!=KnownBug"
```
  `.claude/skills/local-ci/SKILL.md`: in the sentence "the Server build plus the two test builds reach every project the solution lists", say "three"; backend block, after the Server.Test line:
  `dotnet test ./Backend/Test/Rules.Test/ --configuration Release --filter "Status!=KnownBug" # the rule tests; known bugs are listed by pnpm rules:coverage`, and the same line in the "Backend without a local SDK" block (docker form). Update the skill's opening paragraph and the workflow's header comment to mention the rule tests.

- [ ] **Step 9: Verify.** `dotnet build Backend/Backend.sln --configuration Release` and `dotnet test Backend/Test/Rules.Test --configuration Release --filter "Status!=KnownBug"` — both exit 0.

- [ ] **Step 10: Commit.** `git add Backend/Test/Rules.Test Backend/Backend.sln .github/workflows/ci.yml .claude/skills/local-ci/SKILL.md` — message `test(rules): rule test project and scenario helper` plus the co-author line.

---

### Task 2: Checklist format, guard test, known bugs and later lists

**Files:**
- Create: `Backend/Test/Rules.Test/CHECKLIST.md`, `KNOWN-BUGS.md`, `LATER.md`, `Guard/ChecklistGuardTests.cs`, `Guard/ChecklistParser.cs`, `Guard/TraitScan.cs`
- Test: `Guard/ChecklistGuardTests.cs`

**Interfaces:**
- Consumes: Task 1's project.
- Produces: the checklist format every later task writes to; `ChecklistParser.Parse(string markdown) -> IReadOnlyList<ChecklistRow>` with `record ChecklistRow(string Id, string Rule, string Source, string Status)`; `TraitScan.RuleTests(IEnumerable<Type> types) -> IReadOnlyList<(string TestName, string RuleId, bool KnownBug)>` (the real guard passes `typeof(ChecklistGuardTests).Assembly.GetTypes()`; self-tests pass private nested fixture classes, which xunit does not discover and the real scan skips because they are not public).

**Checklist format.** One markdown table per rulebook chapter, under a `## <Chapter>` heading, columns exactly `| Id | Rule | Source | Status |`. Status is one of `tested`, `known-bug`, `not-implemented`, `todo`. `todo` is a working status only: Task 14 removes the last one. Ids: `SETUP-`, `TURN-`, `POWER-`, `ACT-MINE-`, `ACT-UPGRADE-`, `ACT-GAIA-`, `ACT-FED-`, `ACT-RESEARCH-`, `ACT-POWERQIC-`, `ACT-SPECIAL-`, `ACT-PASS-`, `FREE-`, `RESEARCH-`, `TILE-STD-`, `TILE-ADV-`, `FEDTOKEN-`, `BOOST-`, `SCORE-ROUND-`, `SCORE-FINAL-`, `SCORE-END-`, `INCOME-`, `GAIAPHASE-`, `RACE-<RACE>-`, `VAR-`, then a two-digit number.

**Known bugs.** A test showing the engine breaking a rule keeps its rulebook values and gets `[Trait("Status", "KnownBug")]` on the method; its row's status is `known-bug`; `KNOWN-BUGS.md` gets a row `| Id | What the rulebook says | What the engine does | Test |` under `## Broken`. A rule the engine does not implement at all has no test; its row is `not-implemented` and `KNOWN-BUGS.md` gets `| Id | What the rulebook says |` under `## Not implemented`.

**Later.** `LATER.md`: a list, one line per finding: what, where (handler or file), why it is not a rule.

- [ ] **Step 1: Write the guard's self-tests** (trait `Kind=Helper`) against in-memory markdown and a fake trait list:
  - `ParserReadsRowsUnderEveryHeading` — two chapters, three rows → 3 rows with the right ids and statuses.
  - `ParserRejectsDuplicateIds` — throws, message names the id.
  - `ParserRejectsAnUnknownStatus`.
  - `ScanIgnoresTraitsOnClasses` — a `Rule` trait on a class is reported as an error ("put Rule traits on test methods").
  - `MismatchReportsEveryProblemAtOnce` — a trait naming a missing row, a `tested` row with no test, a `known-bug` row whose test lacks `Status=KnownBug`, a `Status=KnownBug` test whose row is `tested`, a `not-implemented` row with a test: all five in one message.

- [ ] **Step 2: Run, see them fail** (`dotnet test Backend/Test/Rules.Test --filter Kind=Helper` → build errors).

- [ ] **Step 3: Implement `ChecklistParser`, `TraitScan` (reflection over `[Trait]` via `CustomAttributeData` on public methods with `[Fact]`/`[Theory]`) and a `Mismatches(rows, tests) -> IReadOnlyList<string>` function.**

- [ ] **Step 4: Add the real guard** `[Fact, Trait("Kind","Guard")] public void ChecklistAndTestsAgree()` reading `CHECKLIST.md` from the output directory: `Assert.Empty(Mismatches(...))` with the list joined into the failure message. `todo` rows may have tests or not; every other rule applies.

- [ ] **Step 5: Seed `CHECKLIST.md`** with the chapter headings and the three `ACT-MINE` rows of Task 1 (`tested`, sources from RB p.10-11), and empty `KNOWN-BUGS.md` (headings `## Broken` and `## Not implemented`) / `LATER.md` with one paragraph each saying what goes there. If Task 1 marked a known bug, add its ledger row now.

- [ ] **Step 6: Verify.** `dotnet test Backend/Test/Rules.Test` — all pass.

- [ ] **Step 7: Commit** — `test(rules): checklist guard, known bugs and later lists` plus the co-author line.

---

### Task 3: The coverage command

**Files:**
- Create: `scripts/rules-coverage.mjs`, `scripts/rules-coverage.test.mjs`, `scripts/fixtures/rules-coverage/coverage.cobertura.xml`, `scripts/fixtures/rules-coverage/COVERAGE-EXCEPTIONS.md`, `Backend/Test/Rules.Test/COVERAGE-EXCEPTIONS.md`
- Modify: root `package.json` (`"rules:coverage": "node scripts/rules-coverage.mjs"`, `"rules:coverage:test": "node --test scripts/rules-coverage.test.mjs"`)

**Interfaces:**
- Produces: `pnpm rules:coverage`, which (1) runs `dotnet test Backend/Test/Rules.Test --filter "Status!=KnownBug" --collect "Code Coverage;Format=cobertura" --results-directory <tmp>`; (2) reads the newest `*.cobertura.xml`; (3) keeps package `GaiaProject.Engine` only, dropping files under `DataAccess/` and `Commands/`; (4) groups uncovered lines and partly covered branches by `(file relative to Backend/Libraries/Engine, member)`; (5) compares with `Backend/Test/Rules.Test/COVERAGE-EXCEPTIONS.md`; (6) runs `dotnet test Backend/Test/Rules.Test --filter "Status=KnownBug"` with a TRX logger and lists any known-bug test that **passed**; (7) counts `todo` rows in `CHECKLIST.md`. Prints line and branch rates, then three lists: uncovered members not in the exceptions file, listed members now fully covered, known-bug tests that pass; then the `todo` count. Exit 0 when all three lists are empty and `todo` is 0; exit 1 when the run worked and found gaps; exit 2 when it could not run (build or test failure, no report found, unreadable exceptions file).
- Exceptions format: `| File | Member | Reason | Note |`, Reason one of `dead`, `not a rule`, `known bug`; Member is the C# member name as written in source (`HandleAction`, `get_ActivePlayerId` is written `ActivePlayerId`, constructors `.ctor`).

- [ ] **Step 1: Cut the fixture from a real report.** Run `dotnet test Backend/Test/Engine.Test --filter "Category!=LocalSupabase" --collect "Code Coverage;Format=cobertura" --results-directory <scratch>` and copy into `coverage.cobertura.xml` a handful of real `<class>` elements, unedited: `GaiaProject.Engine.Logic.GameManager`, its async state machine `GaiaProject.Engine.Logic.GameManager.<HandleAction>d__N` (nested classes are joined with `.`, names are XML-escaped as `&lt;`/`&gt;`), a closure class `…<>c__DisplayClassN_M` with a local function `<PerformUpkeep>g__GotoActions|…` and a lambda `<PerformUpkeep>b__…`, one fully covered class and one `DataAccess/` class. The fixture exceptions file lists one of the uncovered members and the fully covered one.

- [ ] **Step 2: Add the two `package.json` scripts and write `scripts/rules-coverage.test.mjs`** with `node:test`, testing the pure functions the script exports (`parseCobertura(xml)` which decodes XML entities, `memberOf(className, methodName)`, `compare(uncovered, exceptions)`), with the names exactly as the fixture has them:
  - `memberOf('GaiaProject.Engine.Logic.GameManager.<HandleAction>d__N', 'MoveNext') === 'HandleAction'`
  - the closure's local function and lambda both map to `'PerformUpkeep'`
  - `memberOf('GaiaProject.Engine.Logic.GameManager', 'get_ActivePlayerId') === 'ActivePlayerId'`
  - `compare` on the fixture: the unlisted uncovered members are exactly the expected list, the listed fully covered member is reported as now covered, nothing from `DataAccess/` appears.

- [ ] **Step 3: Run, see them fail** — `pnpm rules:coverage:test` → module not found.

- [ ] **Step 4: Implement `scripts/rules-coverage.mjs`** — no dependencies; regex/tokenizer parse of cobertura is enough (the format is flat); when run directly (`import.meta.url` is the entry), do the full run; exported functions for the tests.

- [ ] **Step 5: Verify.** `pnpm rules:coverage:test` passes; `pnpm rules:coverage` exits **1** (not 2) and its output contains the line and branch rates and the three list headings (gaps are expected until Task 14).

- [ ] **Step 6: Commit** — `test(rules): coverage command and exceptions file` plus the co-author line.

---

### Task 4: The full checklist from the rulebook

**Files:**
- Modify: `Backend/Test/Rules.Test/CHECKLIST.md`, `Backend/Test/Rules.Test/Construction/MineTests.cs` (only if the `ACT-MINE` ids are renumbered)

Read the whole rulebook (24 pages) and the whole FAQ, then write every rule as a row with status `todo` (the three `ACT-MINE` rows stay `tested`, renumbered if needed together with their traits). Do not open the engine's code for this task: the checklist follows the rules, not the code. Coverage (spec, "The checklist") at least:

- setup for 2, 3 and 4 players, starting resources and buildings per race are `RACE-` rows; initial placement order (each player one mine in turn order, then reverse order, Xenos' third mine, Ivits' planetary institute last), starting booster selection in reverse turn order;
- round structure: income, Gaia phase, action phase, cleanup; turn order, passing, next round's order by passing order;
- each of the 8 actions, every rule on its own row (costs, range, QIC range boost, terraforming steps and the wheel, neighbour power offers and their cost in VP, structure counts, upgrades and their costs with and without neighbours, research lab/academy tech tiles, planetary institute and academies' abilities, Gaia projects and Gaiaformers, Transdim and Gaia planets, the lost planet);
- free actions: every conversion on the player board, burning power, using power from bowl III;
- power: bowls, gaining power, power tokens, the Gaia area;
- the research board: 6 tracks, costs, each level's reward, level 5 needs a federation token and is exclusive, the lost planet at navigation 5, the terraforming federation token;
- every standard technology tile (9), every advanced technology tile (15) and the covering rule;
- federations: total power value, satellites and their cost, adjacency, buildings already in a federation, every federation token type, gaining and using tokens;
- every round booster (10), every round scoring tile (10), every final scoring tile (6) and ties, research points at game end, converting leftover resources to points at game end;
- each of the 14 races: start resources and buildings, special ability, planetary institute, special actions, anything the FAQ says about them;
- variants (`VAR-`): race auction, race selection modes (random, turn order), turn order selection modes, starting VPs option, the 3-player map always X-shaped with 8 sectors, sector rotation in setup; source "game option" or "README".

- [ ] **Step 1: Read RB p.1-24 and FAQ.** Note every rule.
- [ ] **Step 2: Write the rows.** Each Source cell is `RB p.N`, `FAQ "<heading>"` or both.
- [ ] **Step 3: Verify.** `dotnet test Backend/Test/Rules.Test --filter Kind=Guard` passes (ids unique, statuses valid, three `tested` rows match Task 1's traits).
- [ ] **Step 4: Commit** — `test(rules): the base game's rule checklist` plus the co-author line.

---

### Tasks 5 to 12: rule tests, one chapter each

Every chapter task follows the same steps; only its folder, its checklist prefixes and its pages differ. A task **may add rows** it finds missing (the guard keeps them honest) and must not delete or reword a row without a line in its commit message saying why.

| Task | Folder(s) | Checklist prefixes |
|---|---|---|
| 5 | `Setup/`, `Variants/` | `SETUP-`, `VAR-` (variants use `StartWithoutRaces` or `Create`; `Create` randomizes the board, so check properties only) |
| 6 | `Turns/`, `Power/` | `TURN-`, `POWER-`, `FREE-`, `INCOME-`, `GAIAPHASE-`, `ACT-PASS-` |
| 7 | `Construction/`, `Gaia/` | `ACT-MINE-`, `ACT-UPGRADE-`, `ACT-GAIA-` |
| 8 | `Research/`, `Technology/` | `ACT-RESEARCH-`, `RESEARCH-`, `TILE-STD-`, `TILE-ADV-`, `ACT-POWERQIC-`, `ACT-SPECIAL-` |
| 9 | `Federations/` | `ACT-FED-`, `FEDTOKEN-` |
| 10 | `Scoring/` | `BOOST-`, `SCORE-ROUND-`, `SCORE-FINAL-`, `SCORE-END-` |
| 11 | `Races/` | `RACE-TERRANS-`, `RACE-LANTIDS-`, `RACE-TAKLONS-`, `RACE-AMBAS-`, `RACE-GLEENS-`, `RACE-XENOS-`, `RACE-IVITS-` (one file per race) |
| 12 | `Races/` | `RACE-HADSCHHALLAS-`, `RACE-BESCODS-`, `RACE-FIRAKS-`, `RACE-GEODENS-`, `RACE-BALTAKS-`, `RACE-NEVLAS-`, `RACE-ITARS-` (one file per race) |

**Interfaces:** Consumes Task 1's `RuleGame` and Task 2's formats. Produces tests only.

- [ ] **Step 1: Read the pages** of the rulebook and the FAQ entries the task's rows cite.
- [ ] **Step 2: For each `todo` row of the task's prefixes, write the test(s).** Method name says the rule in words (`MineOnHomePlanetCostsOneOreAndTwoCredits`); `[Trait("Rule", "<id>")]`; a comment with the source (`// RB p.10`). Arrange with `Start`/`SkipSetup`/`Edit`/`PlaceBuilding`; act by `Play` (or by playing passes to reach a round end or the game end); assert with `Expect` on values the move produced. Refusals with `Refuses`. Rules that only happen between moves (income, Gaia phase, round scoring, final scoring) are reached by playing, never by setting the result.
- [ ] **Step 3: Run the chapter.** `dotnet test Backend/Test/Rules.Test --filter "FullyQualifiedName~Rules.Test.<Folder>"`.
- [ ] **Step 4: Handle each failure** per the Global Constraints: re-read, re-check; then either fix the test (it was wrong about the rule) or mark the known bug (trait, row status, `KNOWN-BUGS.md` row). Refusals by plain exception → `LATER.md`.
- [ ] **Step 5: Set each finished row to `tested` / `known-bug` / `not-implemented`** (a rule the engine does not implement at all: no test, row `not-implemented`, a row in `KNOWN-BUGS.md` under `## Not implemented`).
- [ ] **Step 6: Verify.** `dotnet test Backend/Test/Rules.Test --filter "Status!=KnownBug"` passes, guard included; `pnpm rules:coverage` runs (still non-zero; note the uncovered members in the task report so later tasks see the trend).
- [ ] **Step 7: Commit** — `test(rules): <chapter> rules` plus the co-author line.

Tasks 11 and 12 may commit once per race; each is reviewed once.

---

### Task 13: The snapshot command

**Files:**
- Create: `Backend/Tools/Snapshot/Snapshot.csproj`, `Backend/Tools/Snapshot/Program.cs`, `Backend/Test/Rules.Test/Snapshots/README.md`, one snapshot-based test in `Backend/Test/Rules.Test/<chapter>/`
- Modify: `Backend/Backend.sln`, root `package.json` (`"rules:snapshot": "dotnet run --project Backend/Tools/Snapshot --"`), `.claude/skills/local-ci/SKILL.md` (add `dotnet build ./Backend/Tools/Snapshot/ --configuration Release` to the backend block and its docker twin, since the Server and test builds do not reach it)

**Needs the environment:** Step 2 needs the local Supabase stack, the API and the website running (`local-dev` skill) to create a game to snapshot.

**Interfaces:**
- Produces: `pnpm rules:snapshot <gameId> <name> [actionNumber]`. Reads `SUPABASE_URL` and `SUPABASE_SECRET_KEY` from the environment, defaulting to the local stack's values the way `scripts/local-supabase.mjs` finds them (`supabase status -o json`, keys `API_URL` and `SECRET_KEY`). The console cannot reference `Rules.Test`: it has its own `IProvideUserData` stub and finds `Backend/Test/Rules.Test/Snapshots/` from the repository root (`git rev-parse --show-toplevel`), not from the working directory. Creates `new Supabase.Client(url, key, new SupabaseOptions { AutoConnectRealtime = false })` as `Backend/Server/Program.cs` does, then `SupabaseGameDataProvider`. Without an action number: `GetGame`; with one: `GameManager.GetGameAtAction(gameId, n, persist: false)` (rollback's path, which also applies a pass that immediately followed). Refuses an ended game with "ended games keep neither actions nor initial state; snapshot a game in progress". Writes `Backend/Test/Rules.Test/Snapshots/<name>.json` with `GameDocumentSerializer.ToJson`; refuses to overwrite an existing file.
- Consumes: `RuleGame.FromSnapshot` (Task 1).

- [ ] **Step 1: Implement the console.** No secret is ever written to a file or printed.
- [ ] **Step 2: Prove it against the local Supabase** (start it per the `local-dev` skill if down): create and play a short game with `pnpm walk` or the local site, run the command with and without an action number, check both files load with `RuleGame.FromSnapshot`.
- [ ] **Step 3: Commit one snapshot and one test that uses it** (a rule already on the checklist, its trait added alongside the existing test of that row). Delete the other proof file.
- [ ] **Step 4: Write `Snapshots/README.md`**: when to use a snapshot, the command, the env vars, "never edit a snapshot by hand", ended games cannot be snapshotted.
- [ ] **Step 5: Verify.** `dotnet build Backend/Backend.sln`, `dotnet test Backend/Test/Rules.Test --filter "Status!=KnownBug"`.
- [ ] **Step 6: Commit** — `test(rules): snapshot command for live games` plus the co-author line.

---

### Task 14: Close the gaps

**Files:**
- Modify: `Backend/Test/Rules.Test/CHECKLIST.md`, `COVERAGE-EXCEPTIONS.md`, `KNOWN-BUGS.md`, `LATER.md`, rule tests as needed

- [ ] **Step 1: Run `pnpm rules:coverage`.**
- [ ] **Step 2: For every unlisted uncovered member,** decide: a rule the checklist missed (add the row with its source, write the test, Steps 2-5 of the chapter tasks), or an exception (`dead`, `not a rule` per the spec's list: rollback and its pass step, game lists, notes, deletion, create-game validation, logging, defensive checks a valid game cannot trigger; `known bug`). Turn structure is a rule, never an exception.
- [ ] **Step 3: Remove listed members now covered; confirm no known-bug test passes; no `todo` row remains.**
- [ ] **Step 4: Verify.** `pnpm rules:coverage` exits 0; `dotnet test Backend/Test/Server.Test` passes and `git diff --stat <start>..HEAD -- Backend/Test/Server.Test Backend/Test/Engine.Test Backend/Libraries Backend/Server` shows nothing (or only testability seams, each named in the report).
- [ ] **Step 5: Commit** — `test(rules): coverage exceptions and final checklist` plus the co-author line.

---

### Task 15: Run the `local-ci` skill on the sides the diff selects

Base: the start commit, the commit that adds this plan. The diff selects the backend (`Backend/**`) and the frontend (root `package.json` changed): run both. Report the table.
