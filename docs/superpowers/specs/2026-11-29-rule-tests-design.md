# Rule tests for the base game

Date: 2026-11-29. Branch: `chore/tests`, from `main`. Brainstormed with
the owner; the decisions marked "owner" are theirs, the rest are the
author's calls and are listed at the end.

## Why

The owner wants to add The Lost Fleet expansion. Expansion code touches the
same rules the base game uses (income, actions, scoring, races), so before
any of it is written, every base-game rule must be pinned by a test that
says what the rulebook says. Then a Lost Fleet change that breaks a
base-game rule fails a test with the rule's name on it.

What exists today does not do that:

| What | Tests | Share of the Engine's rules code they run (lines / branches) |
|---|---|---|
| `Engine.Test`, hand-written | 25 | 23% / 13% |
| `Server.Test`, replays of 5 recorded 2-player games | 180 | 68% / 57% |

The replays pin what the server *did* when the games were recorded, by a
browser script with no understanding of the rules (owner). A rule that was
already wrong is frozen in as correct, and whole areas never run: the race
auction, Ambas' swap, Firaks' downgrade, Itars' power-for-tile, merging
federations, Ivits expanding a federation, power returning from the Gaia
area, Bescods' and Bal T'aks' abilities, among others.

## Goals

1. **A rule checklist** that lists every rule of the base game, one line
   per rule, with its rulebook reference.
2. **A rule test project** whose tests check those rules, with expected
   values taken from the rulebook, never from what the code does today.
3. **"Total" is checkable by a machine:** every checklist line has a test
   and every rule test names a checklist line; that is the definition of
   done. Coverage is the flashlight that finds rules the checklist missed:
   the rule tests alone run every line and branch of the rules code, or the
   uncovered code is listed with a reason (see "Done means").
4. **A scenario helper** (owner chose this approach) that drives the real
   engine from a fixed starting point through a readable script of moves
   and checks, and that can also start from a **snapshot**: a saved game
   state in a file, so the owner can reproduce a moment from a real game
   as a new test (owner).

## Non-goals

- **No website tests.** End-to-end and workflow unit tests for
  `Frontend/Web` are a later, separate project (owner).
- **No rule fixes.** A rule test that finds a bug logs it; the fix is a
  later change, decided by the owner (owner: "when coverage is total we
  can start ironing out").
- **No UX improvements,** such as not offering a terraform action no planet
  in reach can afford. The rule is enforced, just late; that is UX, not a
  rule breakage (owner). Tests of that kind, when they come, get their own
  label and never mix with rule tests.
- **No Lost Fleet code.** The helper is shaped so expansion content can
  plug in later; nothing of the expansion is built.
- **No change to the recorded replays.** `Server.Test` stays green and
  untouched throughout; it is the proof that nothing in the engine changed
  behaviour.

## Anti-goals

- Expected values copied from the code's current output. That is another
  photocopy, the thing this project replaces.
- Rule tests mixed with other kinds of tests, so that a failure no longer
  says "a rule is broken" (owner).
- Coverage reached by tests that run code without checking a rule.
- A test edited to match the code when the code disagrees with the rulebook.

## Constraints

- The engine is `Backend/Libraries/Engine` (C#, .NET 11). The pipeline the
  server uses for a move is `GameManager.HandleAction(gameId, action)`,
  which loads the game through `IProvideGameData`, runs the action's
  handler, applies the effects, resolves pending decisions, income, round
  ends and final scoring.
- The engine shuffles with no seed (`BoardRandomizer`, `MapService`,
  `GameManager.RandomizeRaces/RandomizePlayersOrder`). Rule tests must
  not depend on chance.
- Game state is stored as JSON by `GameDocumentSerializer` (one game
  document per game, plus its initial state). A snapshot uses that format,
  so a document copied from the database is a valid snapshot as is.
- **Production code may change only to make it testable, never in
  behaviour**: an `InternalsVisibleTo`, a seam to pass a ready-made board,
  a constructor overload. The unchanged replays prove it.
- **The referee** (owner): the official English rulebook, 24 pages, dated
  October 2017 (`~/Downloads/EN_Gaia_rulebook_lo.pdf` on the owner's
  machine), and the official "Errata and FAQ Version 1.0" of 14 November
  2017 (`~/Downloads/Gaia_FAQ_v1.0.pdf`). Where the FAQ corrects or
  clarifies the rulebook, the FAQ wins. Both stay out of the repository
  (copyrighted): the checklist and the tests cite them as `RB p.12` or
  `FAQ "Gaia Project"` and say the rule in our own words, never copying
  their text.
- Commits end with the session's `Co-Authored-By:` line.

## Approaches

The owner picked **2**.

1. **Hand-built states per test** (how the 25 existing tests work): build
   a game state by hand, run one handler, check. Precise, but slow to
   write, easy to build impossible states, and it skips everything that
   runs between moves (income, round end, final scoring), which are rules
   too.
2. **A scenario helper on the real engine (chosen).** A test starts a real
   game on a fixed map with fixed tiles, skips to the moment it needs, plays
   moves through the same pipeline the server uses, and checks the result.
   Covers between-move rules, reads like a game report, and new races and
   tiles add scripts rather than machinery. Costs the helper up front.
   Small pure calculations (points, income, research steps, terraform
   costs) also get direct tests where a script would be overkill.
3. **Scenario data files** run by one runner. Writable without code, but a
   mini language to maintain and harder failures to read.

## Design

### 1. The rule test project

A new xunit project, `Backend/Test/Rules.Test`, referencing the Engine.
Only rule tests live there, so running it measures rule coverage and
nothing else inflates it.

- Folders follow the rulebook's structure: setup, round structure, the
  actions, the research board, federations, Gaia projects, income, scoring
  (round, final, end-game research), one folder per race, the variants
  (below).
- Every test carries the trait `Rule` with its checklist id, for example
  `[Trait("Rule", "RACE-TAKLONS-02")]`. A test may check several lines,
  one trait each.
- Test names say the rule in words, so a failure reads as the rule.
- The project is added to `Backend/Backend.sln`, to the `Backend` job of
  `.github/workflows/ci.yml` and to the `local-ci` skill, excluding
  known-bug tests (section 5).

The 25 existing `Engine.Test` tests stay where they are. The rule project
covers their rules again on its own terms; whether to retire them is left
for later.

### 2. The checklist

`Backend/Test/Rules.Test/CHECKLIST.md`: one table row per rule.

| Column | Content |
|---|---|
| Id | stable, chapter-prefixed: `SETUP-03`, `ACT-MINE-02`, `RACE-TAKLONS-02`, `TILE-STD-04`, `BOOST-07`, `SCORE-ROUND-05`, `VAR-AUCTION-01` |
| Rule | the rule in our own words, one sentence |
| Source | rulebook page and section (or the variant's description) |
| Status | `tested`, `known-bug` or `not-implemented` |

It covers, at least: game setup for 2, 3 and 4 players; turn order and
passing; each of the 8 actions and every free action (conversions, power
burning, the power bowls and charging power, including declining it);
terraforming costs and the terraforming track; navigation range and QIC
range boosts; building and upgrading costs, the power value of buildings,
and the neighbour power offer; Gaia projects and Gaia planets; the research
board, its 6 tracks, level 5 and the federation token it costs; standard
and advanced technology tiles, every one; federations, every token, and
the federation rules (value, adjacency, satellites); every round booster;
every round scoring tile and the end-of-round bonuses; income; the final
scoring tiles and the research points at the end; each of the 14 races,
every line of their faction board (start, special ability, planetary
institute, special action); lost planet placement.

**Variants.** Rules the app has that the rulebook does not (the race
auction, turn order selection modes, race selection modes, the 3-player
map always in the X shape with 8 sectors, per the README) are listed
with the prefix `VAR-` and the source "game option", and tested the same
way. Behaviour that is neither a rule nor a variant is not on the list.

A rule the engine does not implement at all is `not-implemented` and has
no test; it is reported, not built.

### 3. The scenario helper

Lives in `Rules.Test` (a folder of its own). What it must let a test do,
in words; the C# shape is the builder's:

- **Start fresh:** pick 2 to 4 races and their order, on a fixed map, with
  fixed round scoring, final scoring, technology tiles, boosters and
  federation tokens. A small catalogue of named fixed boards is enough;
  any board can be overridden per test.
- **Start from a snapshot:** load a game document JSON file
  (`GameDocumentSerializer` format) from `Rules.Test/Snapshots/`, and go on
  from there with the same moves and checks as a fresh start.
- **Skip ahead:** finish setup with given starting structures and boosters;
  jump to a round and sub-phase; set a player's resources, power bowls,
  research levels, buildings or tiles directly. The game stores derived
  data (income, known planet types, colonized sectors, Gaia planets, final
  scoring counts), so a shortcut that places a building or a tile may call
  the engine's own calculators to keep that data consistent. Those
  calculators are rules with checklist rows and tests of their own; a
  shortcut never stands in for the rule a test checks.
- **Play moves** as a named player through `GameManager.HandleAction` (the
  server's own path, with an in-memory `IProvideGameData`), including the
  answers to pending decisions such as a power offer.
- **Check** any part of the state: resources, power bowls, points,
  buildings on a hex, research levels, tiles, federations, pending
  decisions, whose turn, the phase; and that a move is **refused**.
  Refused means: the move is rejected and the stored game is unchanged,
  whatever the exception type, and its message is checked when the test
  names one. Today only some illegal moves throw `InvalidActionException`
  (which the server turns into a clean failure); others throw plain
  exceptions or `InvalidPhaseException`. That difference is how the
  refusal is reported, not a rule, so it is not a known bug: the builder
  lists the moves refused by a plain exception in
  `Rules.Test/LATER.md`, the list of non-rule findings for the "smoothing"
  round.
- **Report clearly:** a failed check names the player, the field, the
  expected and the actual value, plus the moves played so far.
- **Grow:** adding a race, a tile or a board later (Lost Fleet) means
  adding data and scripts, not changing the helper's core.

**Producing a snapshot** (owner: "when I encounter a bug in a live game I
can point a test to that"). The case it serves: a game in progress on the
hosted app hits a bug and stops there, since nobody plays on from a bugged
position. A small developer command takes a game id and, optionally, an
action number. It reads that game and its initial state from the Supabase
the developer points it at (URL and key from the environment, never
committed; the local one by default), and writes the game document to
`Rules.Test/Snapshots/<name>.json`: the stored document as it is when no
action number is given, or the actions replayed with the engine up to that
number, the same way rollback does. It refuses an ended game: ended games
keep neither their actions nor their initial state. Snapshots are never
edited by hand (owner). A test that uses one says which rule it pins, like
any other.

### 4. Done means

1. Every `CHECKLIST.md` row is `tested`, `known-bug` or
   `not-implemented`, and every rule test's `Rule` trait names a row. A
   test in `Rules.Test` enforces both directions by reading the file and
   the traits, so the checklist cannot drift.
2. Coverage of `GaiaProject.Engine`, measured by running `Rules.Test`
   alone, excluding `DataAccess/` and `Commands/` (storage and requests,
   not rules), is 100% of lines and branches, **or** the uncovered code is
   listed in `Rules.Test/COVERAGE-EXCEPTIONS.md` with one reason:
   *dead* (no rule can reach it), *not a rule* or *known bug*. Dead code is
   listed, not deleted, in this project.
   - Entries are keyed by file and member (method, property or
     constructor), not by line number, so they survive edits; one entry
     covers a whole member or names the branch in words.
   - *Not a rule* covers game management the app adds around the rules:
     rollback (`GetGameAtAction` and its "also apply the pass that
     followed" step), game lists, notes, deletion, create-game request
     validation, logging and defensive checks a valid game cannot trigger.
     These are pinned by `Server.Test`, not by rule tests. The turn
     structure (free actions before ending a turn, auto-pass) is a rule and
     is not an exception.
3. One command, run by hand, produces the coverage report (the .NET test
   SDK's own collector already works here: `dotnet test --collect "Code
   Coverage;Format=cobertura"`) and compares it with the exceptions file:
   it lists uncovered members not in the file, and listed members that are
   now covered. CI runs the rule tests; it does not run this comparison or
   gate on the percentage.
4. `Server.Test` passes unchanged.

### 5. Known bugs

When a rule test shows the engine breaking the rulebook:

- The test stays as the rulebook says. It gets the trait
  `Status=KnownBug` and its checklist row the status `known-bug`.
- CI and `local-ci` run the rule tests with
  `--filter "Status!=KnownBug"`, so the suite stays green without hiding
  anything: a separate run of `--filter "Status=KnownBug"` lists them all,
  and each must fail (one that passes means the bug was fixed and the trait
  should go). The coverage command of section 4 also runs this and reports
  any known-bug test that passes; CI does not.
- `Rules.Test/KNOWN-BUGS.md` lists each one: the checklist id, what the
  rulebook says, what the engine does, the test name.

## Order of work

1. The helper, its fixed boards, the in-memory storage, the checklist guard
   test, the coverage command, CI and `local-ci` wiring; proved by a few
   rule tests of the core actions.
2. The checklist, written in full from the rulebook before the bulk of the
   tests, so the tests follow the rules and not the code.
3. Rule tests, chapter by chapter; the coverage report after each chapter
   points at what the checklist missed.
4. The snapshot command, with one snapshot-based test to prove it.
5. Coverage exceptions and the known-bug list, final pass.

## Left to the builder

- The helper's C# shape (fluent builder, plain methods, records), how
  "skip ahead" changes state, how fixed boards are described.
- How `GameManager` is driven from the tests (the in-memory store may be a
  copy of `Server.Test`'s or moved to a shared place), and the smallest
  testability seams it needs in production code.
- The coverage command's form (a script, a `pnpm` script at the root, a
  documented line) and the uncovered-lines summary.
- The snapshot command's form (a .NET console, a test-only entry point, a
  Node script), as long as it uses the engine to replay.
- How tests are split into files and classes inside each chapter.

## The author's calls (not decided by the owner)

- A separate project rather than a folder in `Engine.Test`, so the rule
  coverage is measured by rule tests alone.
- The checklist format, its ids and the guard test that ties tests to it.
- Variants as `VAR-` checklist lines.
- Known bugs as a trait excluded from CI plus a ledger, rather than skipped
  tests.
- Coverage scope (Engine minus `DataAccess/` and `Commands/`), the
  exceptions file, and no CI gate on the percentage.
- The existing 25 tests stay.
- Coverage is the flashlight, the checklist the definition of done;
  shortcuts may call the engine's calculators for derived data.
- "Refused" means rejected with the game unchanged, whatever the exception;
  how cleanly the server reports it goes to `LATER.md`, not to known bugs.
- Exceptions keyed by file and member; game management (rollback, lists,
  notes, deletion, create validation) is *not a rule*; the comparison runs
  by hand, not in CI.
- The snapshot command reads from a Supabase the developer chooses, the
  local one by default; it refuses ended games.
