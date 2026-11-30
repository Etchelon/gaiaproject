# Forming a federation Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** "Form a federation" is offered only when a legal federation exists, shows up to 6 coloured suggestions on the map and in the status bar, keeps a manual mode checked by the server, and the engine refuses every federation the rulebook refuses.

**Architecture:** A pure search over an abstract hex graph (`FederationSearch`) finds and judges federations; an adapter (`FederationFinder`) builds that graph from a game and a player and words the refusals. The action handler, the server's view and a new read-only check route all go through the finder. The website's `FormFederationWorkflow` is rewritten on three small new board abilities: coloured dimmed rings, hover, and coloured status-bar buttons.

**Tech Stack:** .NET 11 (Engine library, minimal-API Server, xunit), SvelteKit/Svelte 5 remote functions, valibot, pnpm, Playwright walk scripts.

**Spec:** `docs/superpowers/specs/2026-11-30-federation-formation-design.md` (the source of truth: every task names the sections it implements; read them before starting).

## Global Constraints

- Branch `feat/federation-validation` (cut from `main`). Every task commits to it. Never commit to, push to or merge into `main`. Do not push. The `dev-flow` skill still names `develop/upgrade`: that branch is retired, this plan overrides it.
- Every commit message ends with the `Co-Authored-By:` line of the Claude model that made the commit, the one that session's attribution notice gives (the lines in this plan's commit blocks name the planning session's model: replace the model name with your own).
- The namespace is `FederationRules`, not `Federations`: a namespace of that name would hide the model class `GaiaProject.Engine.Model.Board.Federations`.
- The engine is the only judge of a federation. No TypeScript decides legality; the browser only groups and counts for display (spec "The flow", step 2).
- The posted action is unchanged: `FormFederation` with `SelectedBuildings`, `SelectedSatellites`, `SelectedFederationToken` (PascalCase keys). `ActionReader` and the stored format do not change.
- No table, column, policy or Realtime change.
- Refusal words pinned by rule tests, kept verbatim inside the messages: "another federation", "not connected", "doesn't have enough power", "fewer satellites", "fewer buildings".
- Numbers from the spec: at most 6 suggestions; 23 satellites in a game; needed power 7 (6 for the Xenos with their planetary institute); dimmed rings at about 45% opacity; colours `--federation-color-1` to `-6` starting at #ff9f1c, #ff4fd8, #ffe14d, #2ee6d6, #b388ff, #ffffff.
- The search is deterministic: the same position gives the same answer, whatever order its hexes and groups are given in. Its limit counts work steps, never a clock.
- Engine work is test-first (xunit): failing test, see it fail, implement, see it pass, commit. Website proof is `pnpm check` in `Frontend/Web` plus the running app where a task says so.
- Each task's verification is its narrow command; the whole run is Task 8's job.
- Known red from Task 3 until Task 7, in `Backend/Test/Server.Test` only: the recordings `full-2p-b` and `full-2p-basic` hold federation moves the new rules refuse, so every test that walks them fails (`ReplayTests.Replays` for those two, `GamesTests.EndedGame`, every `GameViewsTests` case, the `GameListsTests` cases of those two recordings). Task 7 records them again. No other test may be red, and no snapshot of those tests is rewritten before Task 7.
- Walk hooks stay: clickable hexes are `polygon.clickable`, commands are `#statusBar button`, the primary one has `data-primary`.
- C# style of the files touched: tabs, block namespaces in `Backend/Libraries`, file-scoped namespaces in `Backend/Server`.

## Review Focus

1. A stored game rolled back across a federation move (validation off) whose selection the new rules would refuse must still replay without throwing: Task 3, test `AFederationMoveReplaysWithValidationOff`.
2. The check route called with hex ids that are not on the map, with empty lists or with a missing list answers 200 with `valid` false and a reason, never a 500: Task 4, snapshot contexts "unknown hex" and "empty selection".
3. The satellites a player "can pay for" (`MaxSatellites`) must agree with what the cost check accepts, the Taklons' brainstone included: Task 2, test `MaxSatellitesIsWhatTheCostCheckAccepts`.
4. "Choose token" pressed twice while the check is out sends one check and moves on once: Task 6, guard in `GamePageStore.checkFederation` (shown by the "Checking..." bar having no command).
5. With every federation token pile empty the action is not offered even when a legal federation exists: Task 4, test `FormFederationIsNotOfferedWithoutATokenInTheSupply`.

## File map

- `Backend/Libraries/Engine/Logic/FederationRules/`: `FederationProblem.cs` (the abstract graph and its records), `FederationSearch.cs` (find and judge on that graph), `FederationFinder.cs` (from a game and a player; refusal messages)
- `Backend/Libraries/Engine/Logic/ActionHandlers/Rounds/FormFederationActionHandler.cs` (uses the finder), `Logic/Entities/Effects/IvitsFederationExpandedEffect.cs` (adds only what is new), `Logic/GameManager.cs` (`CheckFederation`)
- `Backend/Test/Engine.Test/Logic/FederationRules/`: `HexGraph.cs` (test helper), `FederationSearchTests.cs`, `FederationSearchExactnessTests.cs`, `FederationScene.cs` (test helper), `FederationFinderTests.cs`, `FormFederationHandlerTests.cs`, `CheckFederationTests.cs`
- `Backend/Test/Rules.Test/`: `Federations/*.cs`, `Races/IvitsTests.cs`, `CHECKLIST.md`, `KNOWN-BUGS.md`, `COVERAGE-EXCEPTIONS.md`, `LATER.md`
- `Backend/Libraries/ViewModels/AvailableActions/FormFederationInfoViewModel.cs` (replaces `IvitsExpandFederationInfoViewModel.cs`); `Backend/Server/Games/Views/ActivePlayerResolver.cs`, `Backend/Server/Games/GameCommandsEndpoints.cs`, `Backend/Server/Games/GamesService.cs`; `Backend/Test/Server.Test/GamesTests.cs`, `FederationViewsTests.cs`, `Recordings/`, `Snapshots/`
- `Frontend/Web/src/lib/`: `dto/interfaces.ts`, `server/api.ts`, `remote/game.remote.ts`; `game-page/workflows/types.ts`, `workflows/action-workflow.base.svelte.ts`, `store/selectors.ts`, `store/GamePage.store.svelte.ts`, `GamePage.context.ts`, `GamePage.svelte`, `game-board/map/hex/Hex.svelte`, `game-board/map/hex/Selector.svelte`, `status-bar/StatusBar.svelte`, `workflows/rounds-phase/federation-picking.ts` (new, plain functions), `workflows/rounds-phase/form-federation.workflow.ts` (rewritten); `Frontend/Web/src/routes/layout.css`
- `scripts/walk/06-round.mjs`

---

### Task 1: The search on an abstract graph

Spec: "Rules" R4 to R8 and "The Ivits"; "The search" (suggestion, order, exact, work limit).

**Files:**
- Create: `Backend/Libraries/Engine/Logic/FederationRules/FederationProblem.cs`, `FederationSearch.cs`
- Test: `Backend/Test/Engine.Test/Logic/FederationRules/HexGraph.cs`, `FederationSearchTests.cs`, `FederationSearchExactnessTests.cs`

**Interfaces:**
- Consumes: nothing from the engine (plain strings and ints).
- Produces (namespace `GaiaProject.Engine.Logic.FederationRules`, all public):

```csharp
public sealed record FederationGroup(IReadOnlyList<string> HexIds, int PowerValue);

public sealed class FederationProblem
{
	public IReadOnlyList<FederationGroup> Groups { get; init; }            // the groups that may join (spec: usable groups)
	public IReadOnlyList<string> RootHexIds { get; init; }                 // the Ivits' existing federation; empty otherwise
	public IReadOnlyCollection<string> Spaces { get; init; }               // hexes where a new satellite may go
	public IReadOnlyDictionary<string, IReadOnlyList<string>> Neighbours { get; init; } // for every hex id named above
	public int NeededPower { get; init; }
	public int MaxSatellites { get; init; }                                // Find lists nothing above it; Judge ignores it
}

/// Groups: indexes into FederationProblem.Groups, ascending. Satellites: hex ids, ordinal order.
public sealed record LegalFederation(IReadOnlyList<int> Groups, IReadOnlyList<string> Satellites, int PowerValue);
public sealed record FederationSearchResult(IReadOnlyList<LegalFederation> Federations, bool Complete);

public enum FederationVerdict { Legal, NotConnected, NotEnoughPower, FewerSatellites, FewerBuildings }
/// Groups: the selected groups after closure (R5). MinimumSatellites: the fewest that connect them (R6); -1 when not connected.
public sealed record FederationJudgement(FederationVerdict Verdict, IReadOnlyList<int> Groups, int PowerValue, int MinimumSatellites);

public static class FederationSearch
{
	public const int DefaultWorkLimit = 2_000_000; // work steps; tune in step 6
	public static FederationSearchResult Find(FederationProblem problem, int workLimit = DefaultWorkLimit);
	public static FederationJudgement Judge(FederationProblem problem, IReadOnlyCollection<int> selectedGroups, IReadOnlyCollection<string> satellites);
}
```

  `Find` returns every legal federation (not only 6), in the spec's order: fewest satellites, lowest power value, fewest hexes, then the sorted comma-joined hex ids in ordinal order. With `RootHexIds`, every federation contains the root; `Groups` and `PowerValue` count only what is added, and a federation that adds nothing (`Groups` empty, no satellite) is listed when `NeededPower` is 0 or less and no group touches the root.

**What "legal" means here** (the spec's R4 to R8 on this graph). For a set of groups X (plus the root, when there is one):
- `f(X)`: the fewest spaces that connect X when every other group may be touched or walked through for free.
- X is *formable* when some connection of X with `f(X)` spaces touches no group outside X. A connection touches a group when one of its spaces, or a root hex, is next to one of the group's hexes: a group next to the root is in every X.
- The connection kept for a legal X: among its connections with `f(X)` spaces that touch nothing outside X, the one with the lowest sum of the ranks of its spaces, a space's rank being its position among all space ids in ordinal order (give a space the cost `BIG + rank`); a tie that remains is broken the same way on every run. With one satellite this is the lowest id.
- X is legal when its power reaches `NeededPower`, it is formable, and no proper subset of X (still holding the root) reaches `NeededPower`, is formable, and has a smaller `f`.
- `Judge`: add to the selection every group touching one of its hexes, one of its satellites or a root hex, repeatedly (closure); then, in this order, `NotConnected` (groups, root and satellites are not one connected set), `NotEnoughPower`, `FewerSatellites` (more satellites than `f`), `FewerBuildings` (the subset rule), else `Legal`.

- [ ] **Step 1: Write the test helper `HexGraph`**

In `HexGraph.cs` (namespace `Engine.Test.Logic.FederationRules`): a builder for small problems, so the tests read as pictures.

```csharp
/// new HexGraph().Group("A", 4, "a").Group("B", 3, "b").Space("s").Link("a", "s").Link("s", "b").Problem(neededPower: 7, maxSatellites: 5)
internal sealed class HexGraph
{
	public HexGraph Group(string name, int power, params string[] hexIds);   // hexes of one group are linked to each other in the order given
	public HexGraph Root(params string[] hexIds);
	public HexGraph Space(params string[] hexIds);
	public HexGraph Link(string a, string b);                                // both ways
	public HexGraph Path(params string[] hexIds);                            // links each to the next; unknown ids become spaces
	public FederationProblem Problem(int neededPower = 7, int maxSatellites = 10);
	public int IndexOf(string groupName);
	/// "A+B:s" style text of a federation: group names joined by +, a colon, satellites joined by commas
	public string Describe(LegalFederation federation);
	/// A hexagon of hexes of the given radius with ids "q,r", neighbours by axial coordinates, all spaces
	public static HexGraph Hexagon(int radius);
}
```

- [ ] **Step 2: Write the failing tests in `FederationSearchTests.cs`**

One `[Fact]` each; `Describe` gives the expected text. Graphs are built with `Path` unless said.

| Test | Graph | Expected |
|---|---|---|
| `ASingleGroupWithEnoughPowerNeedsNoSatellite` | A(7); and, as a second case, A(11) (RB p.14's third picture) | Find: `"A:"` only, in both |
| `TooLittlePowerGivesNothing` | A(3), B(3), Path a-s-b | Find: empty, `Complete` true |
| `TwoGroupsASpaceApartAreJoinedByOneSatellite` | A(4), B(3), Path a-s-b | Find: `"A+B:s"`, power 7 |
| `TheShortestConnectionIsTheOnlyOne` | A(4), B(3), Path a-s-b and Path a-t1-t2-b | Find: `"A+B:s"`; Judge({A,B},{t1,t2}): `FewerSatellites`, `MinimumSatellites` 1 |
| `ANeedlessGroupWithItsSatelliteIsRefused` (RB p.14, "not allowed") | AB(5) on hexes a, b; C(2); D(1); Path b-s-c; Path a-t-d | Find: `"AB+C:s"` only; Judge({AB,C,D},{s,t}): `FewerBuildings` |
| `MorePlanetsForTheSameSatellitesAreAllowed` (RB p.14, red and blue) | PT(5) on hexes p, t; T2(2) on hex u; M(1); Path t-b1-b2-u; Path t-r1-r2-u; Link r1-m | Find, in order: `"PT+T2:b1,b2"` (7), `"PT+T2+M:r1,r2"` (8). `Describe` joins group names in the order the groups were declared |
| `AnOwnPlanetOnTheShortestWayJoins` (the owner's example) | P(4), C(4), M(1); Path p-s1-s2-c; Link s1-m; Path p-t1-t2-t3-c | Find: `"P+C+M:s1,s2"` (9) only; Judge({P,C},{t1,t2,t3}): `FewerSatellites` with 2; Judge({P,C},{s1,s2}): `Legal`, `Groups` = P, C, M, power 9 |
| `ThreeGroupsOfFourGiveThreePairs` | A(4), B(4), C(4); Path a-x-b; Path b-y-c; Path a-z-c | Find: `"A+B:x"`, `"A+C:z"`, `"B+C:y"`; Judge({A,B,C},{x,y}): `FewerBuildings` |
| `OneFederationPerSetOfGroups` | A(4), B(3); Path a-s1-b; Path a-s2-b | Find: exactly one federation, one satellite |
| `TheSameAnswerWhateverTheOrderOfTheInput` | the graph of `ThreeGroupsOfFourGiveThreePairs`, built twice with `Space` and `Link` calls in reverse order (same group order) | the two `Find` results describe the same federations in the same order with the same satellites |
| `FederationsAreOrderedBySatellitesThenPowerThenHexes` | A(7); B(4), C(3), Path b-s-c; D(5), E(3), Path d-u-e | Find: `"A:"`, `"B+C:s"`, `"D+E:u"` |
| `NothingAboveTheSatellitesThePlayerCanPayFor` | A(4), B(3), Path a-s1-s2-b; `maxSatellites: 1` | Find: empty; Judge({A,B},{s1,s2}): `Legal` |
| `AStraySatelliteIsNotConnected` | A(4), B(3), Path a-s-b; Space z (no link) | Judge({A,B},{s,z}): `NotConnected`, `MinimumSatellites` -1 |
| `TheIvitsExpandTheirFederation` | Root r; A(3), Path r-s-a; B(4) with no link; `neededPower: 3` | Find: one federation, `Groups` = A, satellites s, power 3 |
| `AnExpansionThatNeedsNoPowerMayAddNothing` | Root r; A(3), Path r-s-a; G(1), Link r-g; `neededPower: 0` | Find: one federation, `Groups` = G, no satellite (the touching group joins by closure); Judge({},{}): `Legal` with `Groups` = G; Judge({A},{s}): `FewerBuildings` |
| `ATinyWorkLimitStopsTheSearch` | the graph of `ThreeGroupsOfFourGiveThreePairs`; `workLimit: 1` | `Complete` false, no exception |

- [ ] **Step 3: Run them to see them fail**

Run: `dotnet test ./Backend/Test/Engine.Test/ --filter "FullyQualifiedName~FederationSearchTests"`
Expected: build error, `FederationSearch` does not exist.

- [ ] **Step 4: Implement `FederationProblem.cs` and `FederationSearch.cs`**

The algorithm is yours, within these rules: exact; deterministic (sort groups' hexes, spaces and neighbours by ordinal id before searching); every unit of work counted against `workLimit`, and when it runs out `Find` returns what it has with `Complete` false. One that fits:

```text
nodes: one node per group (cost 0), one for the root (cost 0), one per space (cost 1); edges from Neighbours
terminals: the groups (and the root). dp[mask][v] = fewest spaces of a tree that spans the terminals of mask and ends in v
  (Dreyfus-Wagner: merge two sub-masks at v, then relax along edges with a 0/1 shortest path); drop any value above MaxSatellites
f(X) = min over v of dp[X][v]
formable(X): run the same search for X alone on the graph without the groups outside X and without the spaces next to
  them; formable when its result equals f(X). (Shortcut: rebuild one tree for f(X); if it touches nothing outside X, it is formable.)
legal(X): power(X) >= NeededPower, formable(X), and no proper subset X' with power >= NeededPower, formable, f(X') < f(X)
```

- [ ] **Step 5: Write the exactness test, see it fail or pass honestly**

`FederationSearchExactnessTests.FindAgreesWithBruteForce`: for seeds 1 to 200, on `HexGraph.Hexagon(2)` (19 hexes), place 3 to 5 single-hex or two-hex groups of power 1 to 4 on random hexes (two groups never adjacent: merge or re-draw), the rest spaces, `neededPower` 7, `maxSatellites` 5. Half the seeds also make one random hex the root with `neededPower` 3. The brute force is written in the test from the definitions above, sharing no code with `FederationSearch`: enumerate every set of at most 5 spaces, take the groups it touches plus every subset of groups, keep the connected ones, derive `f`, formable and legal by definition. Assert that the set of (group set, satellite count) pairs equals `Find`'s, and that `Find`'s satellites for each do connect its groups and touch no other group.

Run: `dotnet test ./Backend/Test/Engine.Test/ --filter "FullyQualifiedName~FederationSearch"`
Expected: PASS (all of step 2 and this one).

- [ ] **Step 6: Speed test and the work limit's value**

`FederationSearchTests.ALateGamePositionIsSearchedWithinTheWorkLimit`: on `HexGraph.Hexagon(7)` (169 hexes), 12 single-hex groups of power 1 to 3 spread at least two hexes apart (fixed seed), `maxSatellites` 8: `Find` with `DefaultWorkLimit` returns `Complete` true, and so does `Find(problem, FederationSearch.DefaultWorkLimit / 4)`. Set `DefaultWorkLimit` so that a search that exhausts it takes about 250 ms on this machine (measure once with a `Stopwatch` in a scratch run; the test itself asserts no time). If 12 groups cannot be searched within a quarter of such a limit, first make the search cheaper (cut every partial tree above `MaxSatellites`, skip subsets whose power cannot reach `NeededPower`), then lower the test to 10 groups (the spec's number); if 10 do not fit either, stop and report.

Run: `dotnet test ./Backend/Test/Engine.Test/ --filter "FullyQualifiedName~FederationSearch"`
Expected: PASS.

- [ ] **Step 7: Commit**

```bash
git add Backend/Libraries/Engine/Logic/FederationRules Backend/Test/Engine.Test/Logic/FederationRules
git commit -m "feat(engine): exact search for legal federations on a hex graph

Co-Authored-By: Claude Fable 5.2 <noreply@anthropic.com>"
```

---

### Task 2: The finder: from a game and a player

Spec: "Rules" (words used, R1 to R3, R9, "The Ivits"); "Judging a selection" (the table); "The search" (order, the first 6).

**Files:**
- Create: `Backend/Libraries/Engine/Logic/FederationRules/FederationFinder.cs`
- Test: `Backend/Test/Engine.Test/Logic/FederationRules/FederationScene.cs`, `FederationFinderTests.cs`

**Interfaces:**
- Consumes: Task 1's types; `GaiaProjectGame` (`BoardState.Map.Hexes`, `GetPlayer(id)`), `Hex` (`Id`, `Row`, `Column`, `PlanetType`, `Buildings`), `Building` (`PlayerId`, `Type`, `PowerValueInFederation`), `PlayerState.Federations` (`HexIds`), `PlayerState.Buildings` (`Satellites`, `PlanetaryInstitute`), `MapService.GetAdjacentHexes(Hex)`, `FederationTokenUtils.CanIvitsTakeMoreTokens(player, federation)`, `PowerTokensCost.Remove(n, player)`, `ResourcesCost`, `ResourceUtils.CanPayCost(cost, new ActionContext(new NullAction { PlayerId = id }, game), out reason)` (as `FormFederationActionHandler` uses them today).
- Produces (namespace `GaiaProject.Engine.Logic.FederationRules`):

```csharp
public sealed record FederationSuggestion(IReadOnlyList<string> Buildings, IReadOnlyList<string> Satellites, int PowerValue);
public sealed record FederationSuggestions(IReadOnlyList<FederationSuggestion> Suggestions, bool MoreExist, bool Complete)
{
	/// Whether the action has something to offer (the token supply is the caller's check)
	public bool Offers(bool canTakeTokenWithoutExpanding) => Suggestions.Count > 0 || !Complete || canTakeTokenWithoutExpanding;
}
/// Buildings: the structure hexes of the federation after closure (Ivits expansion: only those added). Filled as far
/// as the selection can be read even when IsLegal is false. Error: null when legal.
public sealed record FederationSelection(bool IsLegal, string Error, IReadOnlyList<string> Buildings, IReadOnlyList<string> Satellites, int PowerValue);

public sealed class FederationFinder
{
	public const int MaxSuggestions = 6;
	public const int SatellitesInGame = 23;
	public FederationFinder(GaiaProjectGame game, string playerId);
	public int NeededPower { get; }
	public bool CanTakeTokenWithoutExpanding { get; }   // the Ivits, needed power 0
	public int MaxSatellites { get; }                    // the largest n <= satellites left for which the cost check accepts n
	public IReadOnlyList<FederationGroup> Groups { get; }   // usable groups (R3), hexes in ordinal order, groups by first hex
	public IReadOnlyList<string> SatelliteHexes { get; }    // spaces of R2 and R3, not next to an unusable group; ordinal order
	public FederationSuggestions Suggest(int workLimit = FederationSearch.DefaultWorkLimit);
	public FederationSelection Judge(IEnumerable<string> selectedBuildings, IEnumerable<string> selectedSatellites);
}
```

  `Judge` never throws on bad input (unknown hex ids, null lists, duplicates). Its checks and messages follow the spec's table, steps 1 to 10, in that order; the pinned words appear verbatim. `SelectedBuildings` may list any hex of a group: the whole group joins. For an Ivits expansion with needed power 0, an empty selection is legal.

- [ ] **Step 1: Write the test helper `FederationScene`**

A game on the 2-player introductory map (as `TestBoardProvider` builds it: `new MapService(2, MapShape.IntroductoryGame2P)`, unrotated, so hex ids are fixed) with one player whose structures the test places. Read `TestGameDataProvider.cs` and `Backend/Test/Engine.Test/Logic/Automa/SoloGames.cs` first and reuse how they build a `GaiaProjectGame` and a `PlayerInGame`.

```csharp
internal sealed class FederationScene
{
	public static FederationScene For(Race race);
	public FederationScene Build(string hexId, BuildingType type);          // Building.Factory.Create on the hex, counted in State.Buildings; a Lost Planet also sets the hex's PlanetType, as BuildingDeployedEffect does
	public FederationScene Power(int bowl1, int bowl2, int bowl3);
	public FederationScene Qic(int qic);
	public FederationScene SatellitesBuilt(int count);
	public FederationScene ExistingFederation(params string[] hexIds);      // Federation.FromBuildings on hexes already built; satellites placed on the spaces among them
	public FederationScene OtherPlayerBuilds(Race race, string hexId, BuildingType type);
	public FederationScene Token(FederationTokenType type);                 // a federation token the player owns
	public FederationScene Brainstone(BrainstoneLocation location);         // the Taklons' brainstone
	public GaiaProjectGame Game { get; }
	public string PlayerId { get; }
	public FederationFinder Finder();
}
```

Map facts the tests use (RB p.4; from `Backend/Test/Rules.Test/Federations/FederationSteps.cs`): 3-16 touches the planet 3-18 and the spaces 3-13 and 3-14; 3-14 touches 3-12 and 3-18; 3-13 touches 4-0, which touches 4-4; 3-10 touches 3-12 and is joined to 3-18 by the spaces 3-17 and 3-15; 4-18 touches none of 3-16, 3-18, 3-12, 3-14. Before writing a test that needs another fact, print the neighbours with `MapService.GetAdjacentHexes` in a scratch test and use what it says.

- [ ] **Step 2: Write the failing tests in `FederationFinderTests.cs`**

Terrans unless said; PI = planetary institute (3), TS = trading station (2), power tokens 4/0/0.

| Test | Scene | Expected |
|---|---|---|
| `GroupsAreAdjacentLooseStructures` | PI 3-16, TS 3-18, TS 3-12 | `Groups`: {3-16, 3-18} power 5 and {3-12} power 2 |
| `TheBaseFederationIsSuggested` | same | `Suggest`: one suggestion, Buildings 3-12, 3-16, 3-18, Satellites 3-14, power 7; `MoreExist` false, `Complete` true |
| `JudgeAcceptsTheBaseFederation` | same | Judge([3-16, 3-18, 3-12], [3-14]): legal, `Error` null |
| `SelectingOneHexOfAGroupTakesTheGroup` | same | Judge([3-16, 3-12], [3-14]): legal, Buildings 3-12, 3-16, 3-18 |
| `AHexThatIsNotALooseStructureIsRefused` | same | Judge([3-16, 3-18, 2-0], []): refused, `Error` names 2-0; Judge with id "nowhere": refused, no exception |
| `AStructureAlreadyInAFederationIsRefused` | same plus `ExistingFederation(3-16, 3-18, 3-14, 3-12)`, academies 4-0 and 4-4 | Judge([3-16, 4-0, 4-4], [3-13]): `Error` contains "another federation" |
| `ASatelliteOnAPlanetIsRefused`, `TheSameSpaceTwiceIsRefused`, `ASpaceHoldingTheOwnSatelliteIsRefused` | base scene; the planet 3-12 as satellite; [3-14, 3-14]; a second scene with an existing federation whose satellite hex is selected again | refused, each with its own message |
| `AFederationNextToAnotherOwnFederationIsRefused` | academies on 4-0 and 4-4, then `ExistingFederation(4-0, 4-4, 3-13)` (3-13 touches 3-16); PI 3-16, TS 3-18, TS 3-12 loose | Judge(base, [3-14]): refused, `Error` contains "next to one of your federations"; `Groups` does not hold {3-16, 3-18}; `SatelliteHexes` holds no neighbour of 4-0, 4-4 or 3-13; `Suggest`: none |
| `PlanetsApartAreNotConnected` | base | Judge(base, []): `Error` contains "not connected" |
| `TooLittlePowerIsRefused` | PI 3-16, TS 3-18 | Judge([3-16, 3-18], []): `Error` contains "doesn't have enough power"; `Suggest`: none |
| `MoreSatellitesThanNeededAreRefused` | PI 3-16, TS 3-18, TS 3-10 | Judge(all three, [3-14, 3-9, 3-7]): `Error` contains "fewer satellites"; with [3-17, 3-15]: legal |
| `ANeedlessPlanetIsRefused` | base plus TS 4-0 | Judge([3-16, 3-18, 4-0, 3-12], [3-13, 3-14]): `Error` contains "fewer buildings"; `Suggest` holds {3-16, 3-18, 4-0}+[3-13] and {3-16, 3-18, 3-12}+[3-14], not the four together |
| `TheXenosNeedSixWithTheirInstitute` | Xenos: PI 3-16, TS 3-18, mine 3-12 | `NeededPower` 6; base selection legal |
| `SatellitesThePlayerCannotPayForAreNotSuggested` | base, `Power(0, 0, 0)` | `MaxSatellites` 0; `Suggest`: none; Judge(base, [3-14]): refused with the cost's message |
| `MaxSatellitesIsWhatTheCostCheckAccepts` | Taklons, base structures, `Power(0, 0, 0)` with the brainstone in area I | `MaxSatellites` equals the largest n for which `ResourceUtils.CanPayCost(PowerTokensCost.Remove(n, player), ...)` is true (the test computes it the same way and also asserts it is 1) |
| `NoSatelliteIsLeftAfterTwentyThree` | base, `SatellitesBuilt(23)`, `Power(4, 0, 0)` | `MaxSatellites` 0; Judge(base, [3-14]): `Error` "You have no satellites left" |
| `TheIvitsPayWithQic` | Ivits: base structures, `Power(0, 0, 0)`, `Qic(1)` | `MaxSatellites` 1; base suggested |
| `AnIvitsExpansionAddsToTheirFederation` | Ivits with the structures and the first federation of `IvitsTests.WithFirstFederation` (Rules.Test: read its arrangement and its `Expansion()`), one federation token | `NeededPower` 7; `Suggest`: Buildings only the added hexes, power 7; Judge of a group not connected to the federation: "not connected" |
| `AnIvitsFederationWorthOneMoreTokenNeedsNothing` | that scene with the federation enlarged to 14 (as `IvitsTests.TheTerraformingLevelFiveTokenDoesNotRaiseAnIvitsExpansion` arranges it, without the level-5 token), one federation token, and no mine on 2-1 | `CanTakeTokenWithoutExpanding` true; Judge([], []): legal, Buildings empty. With the mine on 2-1 (next to 2-0, in the federation): Judge([], []) is legal with Buildings 2-1 and power 1 |
| `ALantidsMineOnASharedPlanetCounts` | Lantids: `OtherPlayerBuilds(Terrans, 3-12, Mine)`, then Lantids mines on 3-12 and on 3-10 (next to it); PI 3-16, TS 3-18 | `Groups` holds {3-10, 3-12} with power 2; Judge([3-16, 3-18, 3-12], [3-14]) is legal with power 7 |
| `TheLostPlanetCounts` | a Lost Planet structure of the player on a space next to a loose group | it is part of that group with value 1, and its hex is not in `SatelliteHexes` |
| `AtMostSixSuggestionsAndAFlag` | a scene with at least 7 legal federations (single mines and trading stations spread over the map with plenty of tokens; find hexes with the scratch print) | `Suggestions.Count` 6, `MoreExist` true, in the order of Task 1 |
| `ATinyWorkLimitKeepsWhatWasFound` | that scene, `Suggest(workLimit: 10)` | `Complete` false, no exception; `Offers(false)` true |
| `TheActionIsOfferedWhenThereIsSomethingToDo` | `new FederationSuggestions(...)` built by hand | `Offers(canTakeTokenWithoutExpanding)`: true with a suggestion; true when `Complete` is false; true when the argument is true; false with no suggestion, `Complete` true and the argument false |

- [ ] **Step 3: Run them to see them fail**

Run: `dotnet test ./Backend/Test/Engine.Test/ --filter "FullyQualifiedName~FederationFinderTests"`
Expected: build error, `FederationFinder` does not exist.

- [ ] **Step 4: Implement `FederationFinder`**

- Loose structures: hexes holding a building of the player that is not a satellite and not a gaiaformer, in none of `player.State.Federations`. Value: that building's `PowerValueInFederation`. Do not use `MapService.GetBuildingCluster` (it walks through satellites and federated hexes).
- A group with a hex next to a hex of an existing own federation is unusable, for every faction but the Ivits. For the Ivits with a federation, `RootHexIds` is that federation's hexes.
- Spaces: `PlanetType == null`, no satellite and no space station of the player, not next to an existing own federation (not for the Ivits), not next to an unusable group.
- Needed power and `CanTakeTokenWithoutExpanding`: as `FormFederationActionHandler.GetRequiredPower` and `ActivePlayerResolver.GetFormFederationAction` compute them today.
- `Judge` does the closure over all loose groups (unusable ones included, so that R3 can refuse), then hands the usable part to `FederationSearch.Judge` and words the verdict. The "fewer satellites" message carries `MinimumSatellites`.
- `Suggest`: `FederationSearch.Find` with `MaxSatellites`, the first `MaxSuggestions`, `MoreExist` when there are more.

- [ ] **Step 5: Run the tests to see them pass**

Run: `dotnet test ./Backend/Test/Engine.Test/ --filter "FullyQualifiedName~Federation"`
Expected: PASS.

- [ ] **Step 6: Commit**

```bash
git add Backend/Libraries/Engine/Logic/FederationRules Backend/Test/Engine.Test/Logic/FederationRules
git commit -m "feat(engine): the federation finder judges selections and suggests federations

Co-Authored-By: Claude Fable 5.2 <noreply@anthropic.com>"
```

---

### Task 3: The handler uses the finder; the rule tests are retired

Spec: "Judging a selection" (the three paragraphs after the table); "Applying a legal federation"; "Tests and proof", rule tests.

**Files:**
- Modify: `Backend/Libraries/Engine/Logic/ActionHandlers/Rounds/FormFederationActionHandler.cs`, `Backend/Libraries/Engine/Logic/Entities/Effects/IvitsFederationExpandedEffect.cs`
- Modify: `Backend/Test/Rules.Test/Federations/SatelliteTests.cs`, `FederationShapeTests.cs`, `Backend/Test/Rules.Test/Races/IvitsTests.cs`, `CHECKLIST.md`, `KNOWN-BUGS.md`, `COVERAGE-EXCEPTIONS.md`, `LATER.md`
- Test: `Backend/Test/Engine.Test/Logic/FederationRules/FormFederationHandlerTests.cs`

**Interfaces:**
- Consumes: `FederationFinder(game, playerId).Judge(selectedBuildings, selectedSatellites)` and `FederationSelection` (Task 2).
- Produces: nothing new for later tasks; `FormFederationActionHandler` keeps its class name and the action its shape.

- [ ] **Step 1: Write the failing engine tests**

In `FormFederationHandlerTests.cs`, on a `FederationScene` game (Task 2), calling the handler as `GameManager.HandleAction` does (`ToggleActionValidation`, `Handle`):
- `TheFederationHoldsTheWholeGroupsAndTheSatellites`: base scene, action selecting 3-16 and 3-12 with satellite 3-14, validation on: the `FederationCreatedEffect` holds 3-12, 3-14, 3-16, 3-18.
- `AFederationMoveReplaysWithValidationOff`: base scene, action selecting 3-16, 3-18, 3-12 with no satellite (refused with validation on), validation off: no exception, a `FederationCreatedEffect` with 3-12, 3-16, 3-18.
- `APlanetWithoutAStructureIsRefusedCleanly`: selection [3-16, 3-18, 2-0], validation on: an `InvalidActionException` whose message names 2-0 (today `HasEnoughPower` throws `InvalidOperationException`).

Run: `dotnet test ./Backend/Test/Engine.Test/ --filter "FullyQualifiedName~FormFederationHandlerTests"`
Expected: the first and the third FAIL. The second passes already today (through `GetBuildingCluster`): it is a guard for the rewrite, not a red test.

- [ ] **Step 2: Rewrite the handler on the finder**

`InitializeImpl` keeps `_selection = new FederationFinder(game, Player.Id).Judge(action.SelectedBuildings, action.SelectedSatellites)`. `Validate`: refuse with `_selection.Error` when not legal; then the token pile check as today (same message). `HandleImpl`: the federated hexes are `_selection.Buildings` and `_selection.Satellites`; the cost counts `_selection.Satellites`; the effects and their order are today's. Delete `HasHoles`, `HasNeedlessBuildings`, `HasNeedlessSatellites`, `HasEnoughPower`, `SelectedBuildingsAreInAnotherFederation`, `CanPayForSatellites`, `GetRequiredPower` and the commented-out block: the finder owns those rules.

- [ ] **Step 3: Fix `IvitsFederationExpandedEffect`**

It adds to the federation only the hexes not already in `HexIds`, and to `TotalPowerValue` and `NumBuildings` only what those hexes bring (a satellite's hex brings no power and no building).

- [ ] **Step 4: Run the engine tests**

Run: `dotnet test ./Backend/Test/Engine.Test/ --filter "FullyQualifiedName~Federation"`
Expected: PASS.

- [ ] **Step 5: Retire the known bugs**

Remove `[Trait("Status", "KnownBug")]` from the tests of ACT-FED-09, 11, 12, 13, 15, 16, 17, 20, 23, RACE-IVITS-06 and RACE-IVITS-09. Do not change what they expect, with two exceptions the spec names ("Tests and proof"):
- ACT-FED-20, `ANewFederationCannotTouchAnotherOwnFederation`: new arrangement. `Base()` is formed first; then, with academies on 4-0 and 4-4 and a research lab on 3-6, `Form({4-0, 4-4, 3-6}, {3-13, 3-11})` is refused and `Form({4-0, 4-4, 3-6}, {2-15, 3-8})` is formed. Check on the map that 2-15 and 3-8 connect those three and touch no hex of the first federation; if not, choose the spaces that do, with the fewest satellites.
- RACE-IVITS-07, `AnIvitsExpansionMustBringTheFederationToSevenTimesTokensPlusOne`: the arrangement has no mine on 2-1 in this test (2-1 touches 2-0, so it is the same group), so that the academies on 2-7 and 2-0 bring 13 and the refusal "doesn't have enough power" stands. Change only this test's arrangement, not `WithFirstFederation` for the others.

Run: `dotnet test ./Backend/Test/Rules.Test/ --filter "Status!=KnownBug"`
Expected: PASS, the eleven included. Any other federation test that now fails is a finding: fix the finder, not the test; if the test's arrangement breaks a rule of the spec, stop and report it.

- [ ] **Step 6: Bring the rule-test papers in step**

For each of the eleven: its `CHECKLIST.md` row becomes `tested`, its `KNOWN-BUGS.md` row goes. In `COVERAGE-EXCEPTIONS.md`, every row naming `FormFederationActionHandler` is removed or rewritten for the new code, and the rows of other files that name one of the eleven ids are updated. In `LATER.md`, remove the line about `FormFederationActionHandler.HasEnoughPower` throwing `InvalidOperationException`.

Run: `pnpm rules:coverage`
Expected: exit 0. Code of `Logic/FederationRules` or of the handler that no rule test reaches gets a rule test under its checklist row or a `COVERAGE-EXCEPTIONS.md` row saying why, until it exits 0.

Run: `dotnet test ./Backend/Test/Rules.Test/ --filter "Status=KnownBug"`
Expected: every remaining test fails (none of the eleven is listed).

Do not run or repair `Backend/Test/Server.Test` in this task: from this commit on, the tests named under "Known red" in Global Constraints fail, and Task 7 owns them. Say so in the report.

- [ ] **Step 7: Commit**

```bash
git add Backend/Libraries/Engine Backend/Test/Engine.Test Backend/Test/Rules.Test
git commit -m "fix(engine): forming a federation follows the rulebook

Co-Authored-By: Claude Fable 5.2 <noreply@anthropic.com>"
```

---

### Task 4: The offered action and the check route

Spec: "The contract" (both subsections); "The search", "When it runs".

Follow the `api-contract` skill: both sides of the contract in this task's commit.

**Files:**
- Create: `Backend/Libraries/ViewModels/AvailableActions/FormFederationInfoViewModel.cs`; delete `IvitsExpandFederationInfoViewModel.cs`
- Modify: `Backend/Server/Games/Views/ActivePlayerResolver.cs` (`GetFormFederationAction`), `Backend/Libraries/Engine/Logic/GameManager.cs`, `Backend/Server/Games/GamesService.cs`, `Backend/Server/Games/GameCommandsEndpoints.cs`
- Modify: `Frontend/Web/src/lib/dto/interfaces.ts`, `Frontend/Web/src/lib/server/api.ts`, `Frontend/Web/src/lib/remote/game.remote.ts`, `Frontend/Web/src/lib/game-page/workflows/rounds-phase/form-federation.workflow.ts` (the type's new name only)
- Test: `Backend/Test/Engine.Test/Logic/FederationRules/CheckFederationTests.cs`, `Backend/Test/Server.Test/GamesTests.cs`, `Backend/Test/Server.Test/FederationViewsTests.cs` (new), snapshots under `Backend/Test/Server.Test/Snapshots/`

**Interfaces:**
- Consumes: `FederationFinder` (Task 2).
- Produces, C#:

```csharp
// GaiaProject.ViewModels.AvailableActions; serialized into AvailableActionViewModel.AdditionalData with JsonSerializer.Serialize (PascalCase), as today
public class FormFederationInfoViewModel
{
	public class SuggestionViewModel { public List<string> Buildings { get; set; } public List<string> Satellites { get; set; } public int PowerValue { get; set; } }
	public class GroupViewModel { public List<string> HexIds { get; set; } public int PowerValue { get; set; } }
	public int RequiredPower { get; set; }
	public bool CanTakeMoreTokens { get; set; }
	public int MaxSatellites { get; set; }
	public List<SuggestionViewModel> Suggestions { get; set; }
	public bool MoreSuggestionsExist { get; set; }
	public bool SearchComplete { get; set; }
	public List<GroupViewModel> Groups { get; set; }
	public List<string> SatelliteHexes { get; set; }
}

// GameManager
public async Task<(bool valid, string errorMessage)> CheckFederation(string gameId, string playerId, IEnumerable<string> selectedBuildings, IEnumerable<string> selectedSatellites);
// GamesService: the same signature, forwarding

// GameCommandsEndpoints
public sealed record FederationCheckAnswer(bool Valid, string? ErrorMessage);
public sealed class CheckFederationData { public List<string>? SelectedBuildings { get; set; } public List<string>? SelectedSatellites { get; set; } }
// games.MapPost("CheckFederation/{gameId}", CheckFederation);   (no .Recorded())
```

- Produces, TypeScript:

```ts
// lib/dto/interfaces.ts (replaces IvitsExpandFederationInfoDto)
export interface FederationSuggestionDto { Buildings: string[]; Satellites: string[]; PowerValue: number }
export interface FederationGroupDto { HexIds: string[]; PowerValue: number }
export interface FormFederationInfoDto {
	RequiredPower: number; CanTakeMoreTokens: boolean; MaxSatellites: number;
	Suggestions: FederationSuggestionDto[]; MoreSuggestionsExist: boolean; SearchComplete: boolean;
	Groups: FederationGroupDto[]; SatelliteHexes: string[];
}
// lib/server/api.ts, in routes
checkFederation: (gameId: string) => `api/GaiaProject/CheckFederation/${encodeURIComponent(gameId)}`,
// lib/remote/game.remote.ts
export interface FederationCheckAnswer { valid: boolean; errorMessage?: string | null }
export const checkFederation = command(
	v.object({ gameId, selectedBuildings: v.array(v.string()), selectedSatellites: v.array(v.string()) }),
	async ({ gameId, selectedBuildings, selectedSatellites }) => { /* requireUser('command'); api.post<FederationCheckAnswer>(routes.checkFederation(gameId), { selectedBuildings, selectedSatellites }) */ }
);
```

- [ ] **Step 1: Write the failing engine test for `GameManager.CheckFederation`**

`CheckFederationTests` (build the `GameManager` on a stored `FederationScene` game the way `Backend/Test/Engine.Test/Logic/Automa/SoloStore.cs` stores games for its tests): a legal selection by the active player gives `(true, null)`; a selection that is not connected gives `false` with "not connected"; the same legal selection by the other player gives `false` with "You are not the active player"; a game still in setup and a game that has ended give `false` with a reason and no exception; nothing is saved (the store's save count is unchanged).

Run: `dotnet test ./Backend/Test/Engine.Test/ --filter "FullyQualifiedName~CheckFederationTests"`
Expected: build error, `CheckFederation` does not exist.

- [ ] **Step 2: Implement `GameManager.CheckFederation` and the `GamesService` forwarder**

Load the game with `GetGame` (not `LoadGame`, which throws for an ended game). Refuse, in this order: the game has ended ("The game is over"); the game is not in its rounds phase ("The game is still in its setup"); the caller is not `ActivePlayerId` ("You are not the active player"); then `new FederationFinder(game, playerId).Judge(...)`. Null lists count as empty. Save nothing.

Run the test of step 1. Expected: PASS.

- [ ] **Step 3: Write the failing server tests**

In `GamesTests.cs`, a test `CheckFederation` in the style of `Notes()` (mid-game storage, `SnapshotServer`, `AssertSnapshot` with contexts): "anonymous" (no user), "not the active player", "empty selection" (the active player, both lists empty), "unknown hex" (`{"selectedBuildings":["nowhere"],"selectedSatellites":[]}`), "missing list" (`{}`), "no body", "unknown game" (a game id that does not exist: 404), and "ended game" on a game walked to its end from the recording `full-2p-new` (it holds no federation move, so it stays as it is through Task 7; `EndedGame()` shows how a recording is walked to its end, on `full-2p-basic`, which is known red).

In a new file `Backend/Test/Server.Test/FederationViewsTests.cs`, the tests `FormFederationCarriesItsInfo` and `FormFederationIsNotOfferedWithoutATokenInTheSupply`. They ask `Game/{id}` as the active player for a game the test prepares: read `GameViewsTests.cs` and `Fakes/InMemoryGameData` for how a game document reaches the test server. Use the document of the recording `opening-2p` at its last line (the Geodens are the active player; `full-2p-b` and `full-2p-basic` are known red), edited: the active player's starting mines are removed and its structures are a planetary institute and a trading station next to each other and a trading station one space from both, power tokens 4/0/0, no federation. That map's sectors are rotated: find three such planets and the space between them with `MapService.GetAdjacentHexes`, and use their ids where the lines below say 3-16, 3-18, 3-12 and 3-14. A third test, `ALegalSelectionIsValid`: on that game, `CheckFederation` with those three structures and that satellite answers `valid` true. With the base structures and tokens, the active player's `availableActions` hold `FormFederation` whose `additionalData`, parsed, has `RequiredPower` 7, one suggestion (Buildings 3-12, 3-16, 3-18; Satellites 3-14; PowerValue 7), `MoreSuggestionsExist` false, `SearchComplete` true, `Groups` of two, `MaxSatellites` 4; with every pile of `BoardState.Federations.Tokens` at 0 remaining, no `FormFederation` action.

Run: `dotnet test ./Backend/Test/Server.Test/ --filter "FullyQualifiedName~CheckFederation|FullyQualifiedName~FormFederation"`
Expected: FAIL (404 on the route; the old `additionalData`).

- [ ] **Step 4: Implement the route and the offered action**

- `GameCommandsEndpoints.CheckFederation`: missing body as `MissingBody`; `gameManager.GetGame(gameId) == null` gives `TypedResults.NotFound()`; else 200 with `FederationCheckAnswer`.
- `ActivePlayerResolver.GetFormFederationAction(player, game)`: build a `FederationFinder`, call `Suggest()`. Offer the action when a token is left in the supply and (a suggestion exists, or the search is not complete, or `CanTakeTokenWithoutExpanding`). `Description`: "Form a federation"; for the Ivits "Form your federation" without a federation and "Expand your federation" with one, as today. `InteractionState.ClickableHexes`: the hexes of `finder.Groups`. `AdditionalData`: the serialized `FormFederationInfoViewModel`, for every faction. The search runs for every viewer (the `Reason` line must read the same for all).
- Website: the DTO, the route string, the remote function; in `form-federation.workflow.ts` only rename `IvitsExpandFederationInfoDto` to `FormFederationInfoDto` so that it compiles (Task 6 rewrites the file).

- [ ] **Step 5: Snapshots, then the narrow runs**

```bash
UPDATE_SNAPSHOTS=1 dotnet test ./Backend/Test/Server.Test/ --configuration Release   # ends with a failure by design
git status --short Backend/Test/Server.Test/Snapshots                              # read every changed and new file
git checkout -- Backend/Test/Server.Test/Snapshots                                 # undoes the rewritten snapshots of the known-red tests; the new, untracked files of this task stay
git status --short Backend/Test/Server.Test/Snapshots                              # only new files of GamesTests' CheckFederation and of FederationViewsTests remain
dotnet test ./Backend/Test/Server.Test/ --configuration Release
dotnet build ./Backend/Server/ --configuration Release
cd Frontend/Web && pnpm check
```

Before the `git checkout`, look at the modified (not new) snapshot files: each must belong to a test named under "Known red" in Global Constraints; a modified snapshot of any other test is a finding to fix, not to check out. Expected after it: the build and `pnpm check` pass; in `Server.Test` everything passes except the known-red tests. Say in the report which tests are red and that Task 7 owns them.

- [ ] **Step 6: Commit**

```bash
git add Backend Frontend/Web/src
git commit -m "feat: the offered federation action carries suggestions, and a route checks a selection

Co-Authored-By: Claude Fable 5.2 <noreply@anthropic.com>"
```

---

### Task 5: What the board learns

Spec: "The website", "What the board learns".

**Files:**
- Modify: `Frontend/Web/src/lib/game-page/workflows/types.ts`, `workflows/action-workflow.base.svelte.ts`, `store/selectors.ts`, `store/GamePage.store.svelte.ts`, `GamePage.context.ts`, `GamePage.svelte`, `game-board/map/hex/Hex.svelte`, `game-board/map/hex/Selector.svelte`, `status-bar/StatusBar.svelte`, `Frontend/Web/src/routes/layout.css`

**Interfaces:**
- Consumes: `checkFederation` and `FederationCheckAnswer` (Task 4).
- Produces:

```ts
// workflows/types.ts
export interface Command { nextState: number; text?: string; isPrimary?: boolean; data?: any;
	/** a CSS colour: the status bar draws its ring icon in it before the text */ color?: string;
	/** the text on a phone, when the full one is too long */ shortText?: string }
export interface InteractiveElement { id?: Identifier; type: InteractiveElementType; state: InteractiveElementState; notes?: string;
	/** ring colours (CSS colours); several: the ring is split in equal arcs. None: today's ring */ colors?: string[];
	/** the ring at reduced opacity */ dimmed?: boolean }

// workflows/action-workflow.base.svelte.ts (no-ops in the base class)
elementHovered(_id: Identifier | null, _type: InteractiveElementType): void {}
commandHovered(_command: Command | null): void {}

// store/selectors.ts: InteractionState gains
colors?: string[]; dimmed: boolean;

// GamePage.context.ts: GamePageContext gains
elementHovered: (id: Identifier | null, type: InteractiveElementType) => void;

// store/GamePage.store.svelte.ts
isCheckingFederation: boolean;   // $state, false
/** Asks the server whether the selection is legal (CheckFederation/{id}). One call at a time: a second one while the
 *  first is out resolves to null. A failed call resolves to { valid: false, errorMessage: 'Could not check the federation, try again' }. */
checkFederation(selectedBuildings: string[], selectedSatellites: string[]): Promise<FederationCheckAnswer | null>;
commandHovered(command: Command | null): void;   // hands it to the active workflow
```

- CSS: `--federation-color-1` to `--federation-color-6` in `layout.css` next to `--selectable-color`, with the values of Global Constraints.

- [ ] **Step 1: Types, selectors, base class, context, store** as the Interfaces block says. `GamePage.svelte` sets `elementHovered` in the context as it sets `elementSelected`.

- [ ] **Step 2: `Selector.svelte` and `Hex.svelte`**

`Selector` gains `colors?: string[]` and `dimmed?: boolean`: with colours, it draws the ring as `colors.length` equal arcs, arc i in `colors[i]`, starting at the top, at opacity 0.45 when dimmed and 1 otherwise, with the stroke one pixel thicker when not dimmed; without colours it draws today's ring. `Hex` passes them from `interactionState`, and on its `polygon` reports `pointerenter` and `pointerleave` to `elementHovered(hex.id | null, InteractiveElementType.Hex)` only when `clickable` and `event.pointerType === 'mouse'`. The polygon keeps its `clickable` class.

- [ ] **Step 3: `StatusBar.svelte`**

A command with `color` shows, before its text, an inline SVG ring (a circle outline, 14 px, stroke in that colour). On the small layout (`isMobile`) a command shows `shortText ?? text`. Mouse entering and leaving a command button calls `store.commandHovered(cmd)` and `store.commandHovered(null)` (mouse only). The commands' container wraps (`flex-wrap`, centred). While `store.isCheckingFederation` the message is "Checking..." and no command is shown, as for "Executing...".

- [ ] **Step 4: Verify**

Run: `cd Frontend/Web && pnpm check`
Expected: 0 errors. Nothing uses the new abilities yet, so the running app looks as before.

- [ ] **Step 5: Commit**

```bash
git add Frontend/Web/src
git commit -m "feat(web): coloured dimmed rings, hover and coloured commands for the board

Co-Authored-By: Claude Fable 5.2 <noreply@anthropic.com>"
```

---

### Task 6: The federation workflow

Spec: "The website", "The flow" (all of it, with the status-bar sketch).

**Files:**
- Create: `Frontend/Web/src/lib/game-page/workflows/rounds-phase/federation-picking.ts`
- Modify (rewrite): `Frontend/Web/src/lib/game-page/workflows/rounds-phase/form-federation.workflow.ts`

**Interfaces:**
- Consumes: Task 5's `Command.color`, `Command.shortText`, `InteractiveElement.colors`, `InteractiveElement.dimmed`, `elementHovered`, `commandHovered`, `store.checkFederation`; Task 4's `FormFederationInfoDto`.
- Produces (`federation-picking.ts`, plain functions with no Svelte in them):

```ts
export const FEDERATION_COLORS: string[];   // 'var(--federation-color-1)' ... '-6'
/** every hex of suggestion i (its Buildings and Satellites) */
export function suggestionHexes(s: FederationSuggestionDto): string[];
/** indexes of the suggestions that contain the hex, ascending */
export function suggestionsAt(suggestions: FederationSuggestionDto[], hexId: string): number[];
/** the suggestion a click on the hex picks: the only one; or, when several contain it, the next one after the picked
 *  one going round, or the first when the picked one does not contain the hex */
export function pickAt(suggestions: FederationSuggestionDto[], picked: number | null, hexId: string): number | null;
/** the rings while picking: one element per hex of any suggestion, Enabled. A hex of the hovered suggestion shows that
 *  colour alone, not dimmed; else a hex of the picked one shows that colour alone, not dimmed; else all the colours of
 *  the suggestions that contain it, dimmed */
export function pickingRings(suggestions: FederationSuggestionDto[], picked: number | null, hovered: number | null): InteractiveElement[];
/** adjacency of two hexes, as MapService.FindHexesWithinDistance: |dc| <= 1 and |dr| + |dc| <= 2, not the same hex */
export function areAdjacent(a: HexDto, b: HexDto): boolean;
/** the groups in the manual selection: those the player selected plus, repeatedly, every group next to a selected
 *  satellite or to a hex of a group already in; forced: the ones that are in only because of that */
export function closeManualSelection(groups: FederationGroupDto[], hexes: Map<string, HexDto>, selectedGroups: Set<number>, satellites: Set<string>): { groups: Set<number>; forced: Set<number> };
```

- [ ] **Step 1: Write `federation-picking.ts`** as the Interfaces block says.

- [ ] **Step 2: Rewrite `FormFederationWorkflow`**

States and their commands (ids are the workflow's own):

| State | View | Message | Commands |
|---|---|---|---|
| Picking | Map | "Pick a federation"; plus " (more exist: use Select manually)" when `MoreSuggestionsExist`; plus " (more may exist: use Select manually)" when `SearchComplete` is false | one per suggestion: text `Federation N`, shortText `N`, color `FEDERATION_COLORS[N-1]`; "Select manually"; "Abort"; and "Choose token" (primary) once one is picked |
| Manual | Map | `Power P / R - Satellites S (you can pay for M)` with P the power of the groups in the selection, R `RequiredPower`, S the satellites selected, M `MaxSatellites`; after a refused check, the server's reason; when the flow started here, first "The suggestions could not be worked out: select the federation yourself" | "Choose token" (primary); "Suggestions" when there is at least one; "Abort" |
| Token | ScoringBoard | "Select an available Federation token" | "Back" |
| Confirm | (unchanged) | "Proceed with forming the Federation you selected?" | Reset, Cancel, Confirm (`CommonCommands`) |

Behaviour, each line from the spec:
- Start: Token when `CanTakeMoreTokens`; Manual when `Suggestions` is empty; Picking otherwise.
- Picking: `getInteractiveElements` returns `pickingRings(...)`. `elementHovered`: a hex in exactly one suggestion hovers it; any other hex or null clears the hover. `commandHovered`: a federation command hovers its suggestion; anything else clears. `elementSelected` on a hex: `pickAt`. A federation command picks its suggestion; picking the picked one again changes nothing.
- Manual: clickable (today's ring) are the hexes of `Groups` and `SatelliteHexes`; the hexes in the selection are `Selected`. A click on a group's hex toggles the group (a forced group does not toggle); a click on a satellite hex toggles it. The selection shown and counted is `closeManualSelection`'s.
- "Choose token" in Manual: `await this.store.checkFederation(buildings, satellites)` with `buildings` every hex of every group in the closed selection; null (a call already out) does nothing; `valid` goes to Token; otherwise stay in Manual with `errorMessage` as the message.
- Token: `interactionState.clickableFederations` as today (`gotoTokenSelection`); selecting a token goes to Confirm. "Back" returns to Picking or Manual, whichever the player came from, selection kept (for `CanTakeMoreTokens` there is no "Back").
- Confirm: Reset returns to the starting state with nothing picked or selected; Cancel returns to Token; Confirm posts `{ Type: ActionType.FormFederation, SelectedBuildings, SelectedSatellites, SelectedFederationToken }` with the picked suggestion's lists or the manual lists as sent to the check (empty lists for `CanTakeMoreTokens`).
- Abort: `cancelAction()`.
- The Ivits: the browser does not know the hexes of their existing federation, so the manual count shows only the power of the selected groups against `RequiredPower`; the server judges the rest.

- [ ] **Step 3: Verify the types and the build**

Run: `cd Frontend/Web && pnpm check && pnpm build`
Expected: 0 errors, the build ends.

- [ ] **Step 4: Verify in the running app**

Start the apps as the `local-dev` skill says. Reach a position where the active player has at least two suggestions that share a hex: play a game with `pnpm walk:full` until "Form a federation" is offered, or edit a local game's document by hand (local Supabase, table `games`, column `state`: the game as JSON; add structures of the active player to hexes of `BoardState.Map.Hexes` and count them in the player's `State.Buildings`, as `Backend/Test/Rules.Test/Scenario/RuleGame.cs` `PlaceBuilding` does in C#). With Playwright (the root `playwright` package; `scripts/walk/common.mjs` shows how the walk signs in), take screenshots into the session's scratchpad at 1280 px and at 390 px wide of: the picking state (dimmed rings, a split ring on a shared hex, the coloured buttons); a hover on a hex of one suggestion and on a button (1280 px only); a pick, then a click on a shared hex twice (the pick moves on and comes back round); manual mode with a refused check (its reason in the bar) and an accepted one; the token step and "Back". Look at each screenshot. Adjust the six colours, the opacity and the ring thickness in `layout.css` and `Selector.svelte` until each federation is told apart from the others, from blue, green and red, and from the map.

Report every listed behaviour as seen (with its screenshot's path) or not seen (with the reason). A behaviour that could not be reached is reported as not checked, never as working.

- [ ] **Step 5: Commit**

```bash
git add Frontend/Web/src
git commit -m "feat(web): pick a suggested federation on the map or build one by hand

Co-Authored-By: Claude Fable 5.2 <noreply@anthropic.com>"
```

---

### Task 7: The walk and the recordings

Spec: "Tests and proof", server tests and website (the walk).

Follow the `api-contract` skill (section 4): the recordings and their snapshots in this task's commit.

**Files:**
- Modify: `scripts/walk/06-round.mjs` (only if the walk cannot form a federation any more)
- Replace: `Backend/Test/Server.Test/Recordings/full-2p-b.jsonl.gz`, `full-2p-basic.jsonl.gz`; the snapshots under `Backend/Test/Server.Test/Snapshots/` that belong to them

**Interfaces:**
- Consumes: the running app with Tasks 1 to 6.
- Produces: a green `Backend/Test/Server.Test`.

- [ ] **Step 1: Make the walk form a federation**

Read `scripts/walk/06-round.mjs`. In the picking state the hexes stay clickable after a pick, so a walk that clicks a clickable hex whenever one exists would cycle for ever: when the status bar has a `button[data-primary]`, the walk presses it before it clicks another hex. Change the script only as far as that needs. Run `pnpm walk` (the `local-dev` skill says what must be running).
Expected: the walk ends without an error.

- [ ] **Step 2: Find out how the two recordings were made**

`git log --follow --format='%h %s' -- Backend/Test/Server.Test/Recordings/full-2p-b.jsonl.gz Backend/Test/Server.Test/Recordings/full-2p-basic.jsonl.gz`, the README and `scripts/recording-add.mjs` say whether each came from `pnpm walk:full`. One that a person played cannot be made again by the walk: stop this task and report it, with the recording's name, before replacing anything.

- [ ] **Step 3: Record them again**

For each of the two: `pnpm walk:full`, delete the old file, `pnpm recording:add -- <game id> <same name>`. At least one of the two new recordings holds a `FormFederation` action (`gzcat <file> | grep -c SelectedFederationToken` prints more than 0); if three runs of the walk form none, report it and keep the last recordings.

- [ ] **Step 4: Snapshots and the whole Server test project**

```bash
UPDATE_SNAPSHOTS=1 dotnet test ./Backend/Test/Server.Test/ --configuration Release   # ends with a failure by design
git status --short Backend/Test/Server.Test/Snapshots
dotnet test ./Backend/Test/Server.Test/ --configuration Release
```

Before the update run, delete the folders `Backend/Test/Server.Test/Snapshots/GameListsTests/full-2p-b line *` and `full-2p-basic line *`: they are named after lines of the old recordings, the update run never deletes a folder, and a snapshot no request used fails the normal run. Expected changes, and no others: those `GameListsTests` folders (old ones gone, new ones written), `GamesTests/EndedGame`, the `GameViewsTests` folders. Expected: the last run passes, every recording and every test named under "Known red" included.

- [ ] **Step 5: Commit**

```bash
git add scripts/walk Backend/Test/Server.Test
git commit -m "test: the walk forms a federation with the new flow; two recordings made again

Co-Authored-By: Claude Fable 5.2 <noreply@anthropic.com>"
```

---

### Task 8: The whole run

- [ ] **Step 1:** Run the `local-ci` skill on the sides the diff selects. The base is the commit the branch was cut from, `1907afc` (`git merge-base main HEAD`). Report its table.
