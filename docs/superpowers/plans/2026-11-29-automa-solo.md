# Solo play against the Automa Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A signed-in player creates a game with no other player and plays it to the end against the official Automa, which the server plays by itself, for all 7 Automa factions and all 5 difficulties.

**Architecture:** The Automa is one more `PlayerInGame` (id `"Automa"`) with an empty wallet and an `AutomaState` (six pre-shuffled decks, four setup cards, a draw counter) dealt in `CreateGame`. Its moves are two payload-less stored actions (`AutomaSetupAction`, `AutomaTurnAction`) that `GameManager` applies in a loop while the Automa is active, so replay and rollback deal the same cards. What the Automa does is decided by pure functions in `Backend/Libraries/Engine/Logic/Automa/` (rule tables, selection helpers, per-action choices, a turn planner) and applied through `RawStateChangeEffect`s that reuse the person's map effects, so `ActionEffectsApplier`'s single-instance effect types are never emitted twice.

**Tech Stack:** .NET 11 (Engine library, minimal-API Server, xunit), SvelteKit/Svelte 5 remote functions, valibot, pnpm.

**Spec:** `docs/superpowers/specs/2026-11-29-automa-solo-design.md` (the source of truth: every task names the sections it implements; read them before starting).

## Global Constraints

- Branch `feat/automa` (cut from `main`). Every task commits to `feat/automa`. Never commit to, push to or merge into `main`. Do not push.
- Every commit message ends with exactly this line: `Co-Authored-By: Claude Fable 5.2 <noreply@anthropic.com>`
- New test files only: no existing test file, recording (`Backend/Test/Server.Test/Recordings/`) or snapshot (`Backend/Test/Server.Test/Snapshots/`) is edited. `Backend/Test/Server.Test` passes with them untouched. (Another session adds a `Rules.Test` project on branch `chore/tests`; do not touch it.)
- A game between people behaves exactly as before; the only exception is a shared fault, fixed in a commit of its own (Task 3, and any further one under the rule of spec section 8 "Shared faults", named in the final report).
- No action draws a random number: every shuffle happens in `GameManager.CreateGame`.
- The Automa never holds, gains or spends credits, ore, knowledge, Q.I.C., power, technology tiles or federation tokens, and never has a pending decision.
- Every request ends with a person as `ActivePlayerId`, or with the game over.
- The browser never learns the Automa's decks or setup cards.
- Engine work is test-first (xunit, `Backend/Test/Engine.Test`): failing test, see it fail, implement, see it pass, commit. Website proof is `pnpm check` in `Frontend/Web`.
- Each task's verification is its narrow command; the whole run is Task 13's job.
- Decision-card numbers, faction rows, round-tile VP and difficulty rules are copied from spec section 1 verbatim; tests carry the spec's values.

## Review Focus

1. A person's refused move in a solo game (wrong hex, not their turn) plays no Automa turn and saves nothing: Task 7, test `RefusedPersonMovePlaysNoAutomaTurn`.
2. A solo game viewed anonymously, by a stranger and in both game lists answers 200 although the Automa has no profile, with `avatarUrl` null: Task 10, test `SoloGameIsViewableByEveryone`.
3. Rolling back to an action id that is one of the Automa's own actions ends on a person's turn, equal to the state after the last Automa action of that run: Task 9, test `RollbackToAnAutomaActionEndsOnThePersonsTurn`.
4. A Transdim planet holding the person's gaiaformer is never "empty" for the Automa: Task 5, test `GaiaformerIsNotEmpty`.
5. A crafted `SelectRace` for a faction of the Automa's colour is refused even though the website never offers it: Task 4, test `SelectRaceRefusesTheAutomasColour`.

## File map

- `Backend/Libraries/Engine/Enums/AutomaDifficulty.cs`, `Enums/ActionType.cs` (two values appended)
- `Backend/Libraries/Engine/Logic/Automa/`: `AutomaCards.cs` (decision cards), `AutomaFactions.cs` (faction cards), `AutomaRules.cs` (round-tile VP, difficulty, scoring counts), `AutomaSelection.cs` (distance, board order, numbered selection, tie-break narrowing), `AutomaDecks.cs` (dealing), `AutomaSteps.cs` (step records), `AutomaChoices.cs` (what each action picks), `AutomaStepApplier.cs` (applies a step), `AutomaPlanner.cs` (one card turn), `AutomaSetup.cs` (starting mines and booster), `AutomaDeck.cs` (drawing and passing), `AutomaTurnException.cs`
- `Backend/Libraries/Engine/Model/AutomaOptions.cs`, `Model/Players/AutomaState.cs` (with `AutomaRoundDeck`), `Model/Actions/AutomaSetupAction.cs`, `Model/Actions/AutomaTurnAction.cs`
- `Backend/Libraries/Engine/Logic/ActionHandlers/Setup/AutomaSetupActionHandler.cs`, `Logic/ActionHandlers/Rounds/AutomaTurnActionHandler.cs`
- `Backend/Test/Engine.Test/Logic/Automa/`: test helpers `SoloStore.cs`, `SoloGames.cs`, `ScriptedPerson.cs` and one test class per task
- `Backend/Libraries/ViewModels/Players/AutomaViewModel.cs` (with `AutomaCardViewModel`); `Backend/Test/Server.Test/AutomaTests.cs`
- `Frontend/Web/src/lib/dto/enums.ts`, `Frontend/Web/src/lib/dto/interfaces.ts` (each mirror in the task that adds its C# side), `Frontend/Web/src/lib/game-page/game-board/players/AutomaPlayerBox.svelte`

---

### Task 1: Rule data and selection helpers

Spec: section 1 (all three tables and "Difficulty"), section 5 ("Words used below": distance; "Tie-breaks"; "Directional selection"; "Numbered selection").

**Files:**
- Create: `Backend/Libraries/Engine/Enums/AutomaDifficulty.cs`
- Create: `Backend/Libraries/Engine/Logic/Automa/AutomaCards.cs`, `AutomaFactions.cs`, `AutomaRules.cs`, `AutomaSelection.cs`
- Test: `Backend/Test/Engine.Test/Logic/Automa/AutomaRuleDataTests.cs`, `Backend/Test/Engine.Test/Logic/Automa/AutomaSelectionTests.cs`

**Interfaces:**
- Consumes: `Hex` (`Row`, `Column`), `MapService.FindHexesWithinDistance(Hex, int, bool skipSelf = true)`, `RaceUtils.GetColor(Race)`, `RoundScoringTileType`, `ResearchTrackType`, `Race`.
- Produces (namespace `GaiaProject.Engine.Enums`): `public enum AutomaDifficulty { Automalein, Automa, Automaechtig, Ultoma, Alptrauma }` (values 0 to 4, this order).
- Produces (namespace `GaiaProject.Engine.Logic.Automa`, all public):
  - `enum AutomaAction { Upgrade, BuildMine, PowerQic, ResearchHighest, ResearchRandom, FactionAction }`, `enum AutomaDirection { Left, Right }`, `enum AutomaFinalTile { None, Top, Bottom }`
  - `sealed record DecisionCard(int Number, bool Starting, AutomaAction Action, int Vp, bool PassX, int PassBooster, int SetupBooster, AutomaFinalTile FinalTile, int Range, AutomaDirection Direction, int Count, AutomaDirection CountDirection)` (`Vp` is 0 for the two Faction action cards, whose VP come from the faction card)
  - `static class AutomaCards { IReadOnlyList<DecisionCard> All; DecisionCard Get(int number); }`
  - `enum AutomaStepKind { BuildMine, UpgradeElseBuildMine, FiraksUpgrade, PowerQic, ResearchRandom, ResearchGaiaProject }`, `enum MineTieBreak { None, TransdimPlanet, NearestToPerson }`, `enum AutomaOngoing { None, GeodensFirstPlanetType, HadschHallasTradingStation, XenosDoublePowerQic, FiraksResearchAfterResearchLab }`
  - `sealed record FactionStep(AutomaStepKind Kind, int? Range = null, MineTieBreak TieBreak = MineTieBreak.None)`
  - `sealed record FactionCard(Race Race, ResearchTrackType? SetupTrack, int StartingMines, IReadOnlyList<FactionStep> Steps, int Vp, AutomaOngoing Ongoing, int OngoingVp)`
  - `static class AutomaFactions { IReadOnlyList<FactionCard> All; FactionCard Get(Race race); bool Plays(Race race); }`
  - `static class AutomaRules { int PassVp(RoundScoringTileType tile, int round); IReadOnlyList<int> StartingCards(AutomaDifficulty d); IReadOnlyList<int> RemovedCards(AutomaDifficulty d); int StartingVp(AutomaDifficulty d); int WithDifficulty(int vp, AutomaDifficulty d); }`
  - `static class AutomaSelection { int Distance(Hex a, Hex b); IReadOnlyList<Hex> BoardOrder(IEnumerable<Hex> hexes); Hex Directional(IReadOnlyList<Hex> candidates, AutomaDirection direction); int NumberedIndex(int count, int number, AutomaDirection direction); IReadOnlyList<T> Prefer<T>(IReadOnlyList<T> candidates, Func<T, bool> preferred); IReadOnlyList<T> Fewest<T>(IReadOnlyList<T> candidates, Func<T, int?> key); }`

Rules the code must follow: `Distance` = `max(|ΔColumn|, (|ΔRow| + |ΔColumn|) / 2)`. `BoardOrder` = `Column` ascending, then `Row` descending. `Directional`: `Right` = first in board order, `Left` = last. `NumberedIndex`: `-1` when `count` is 0; `Right` gives `(number - 1) % count`; `Left` gives `count - 1 - (number - 1) % count`. `Prefer` keeps the candidates the predicate accepts, or all of them when it accepts none. `Fewest` keeps the candidates with the smallest non-null key, or all of them when every key is null. `WithDifficulty` adds 1 to a gain above 0 under `Alptrauma`, otherwise returns `vp`. Faction rows (spec table, in its order): Terrans (setup Gaiaformation, steps `ResearchGaiaProject`, `BuildMine(4, TransdimPlanet)`, VP 2, none); Geodens (Terraformation; `ResearchRandom`, `PowerQic`; 1; `GeodensFirstPlanetType` 2); Hadsch Hallas (Economy; `UpgradeElseBuildMine(3)`; 1; `HadschHallasTradingStation` 3); Xenos (ArtificialIntelligence, 3 starting mines; `BuildMine(2)`, `PowerQic`; 2; `XenosDoublePowerQic`); Itars (none; `PowerQic`, `PowerQic`; 4; none); Taklons (none; `BuildMine(3, NearestToPerson)`, `PowerQic`; 2; none); Firaks (none; `FiraksUpgrade`; 2; `FiraksResearchAfterResearchLab`). Every other faction has 2 starting mines.

- [ ] **Step 1: Write the failing rule-data tests** in `AutomaRuleDataTests`:

```csharp
[Fact] public void SeventeenDecisionCards()
{
    Assert.Equal(Enumerable.Range(1, 17), AutomaCards.All.Select(c => c.Number));
    Assert.Equal(new[] { 1, 2, 4, 5, 7, 13 }, AutomaCards.All.Where(c => c.Starting).Select(c => c.Number));
    Assert.Equal(4, AutomaCards.All.Count(c => c.Action == AutomaAction.Upgrade));
    Assert.Equal(3, AutomaCards.All.Count(c => c.Action == AutomaAction.BuildMine));
    Assert.Equal(4, AutomaCards.All.Count(c => c.Action == AutomaAction.PowerQic));
    Assert.Equal(2, AutomaCards.All.Count(c => c.Action == AutomaAction.ResearchHighest));
    Assert.Equal(2, AutomaCards.All.Count(c => c.Action == AutomaAction.ResearchRandom));
    Assert.Equal(2, AutomaCards.All.Count(c => c.Action == AutomaAction.FactionAction));
    Assert.Equal(new[] { 1, 2, 3, 5, 8, 10, 12, 16 }, AutomaCards.All.Where(c => c.PassX).Select(c => c.Number));
}
[Fact] public void CardRowsAsPrinted()
{
    Assert.Equal(new DecisionCard(1, true, AutomaAction.Upgrade, 1, true, 1, 1, AutomaFinalTile.Top, 4, AutomaDirection.Right, 1, AutomaDirection.Right), AutomaCards.Get(1));
    Assert.Equal(new DecisionCard(8, false, AutomaAction.BuildMine, 3, true, 2, 3, AutomaFinalTile.Bottom, 4, AutomaDirection.Left, 1, AutomaDirection.Left), AutomaCards.Get(8));
    Assert.Equal(new DecisionCard(13, true, AutomaAction.FactionAction, 0, false, 3, 3, AutomaFinalTile.None, 2, AutomaDirection.Left, 2, AutomaDirection.Left), AutomaCards.Get(13));
    Assert.Equal(new DecisionCard(15, false, AutomaAction.ResearchHighest, 1, false, 1, 5, AutomaFinalTile.Top, 2, AutomaDirection.Left, 2, AutomaDirection.Right), AutomaCards.Get(15));
    Assert.Equal(new DecisionCard(17, false, AutomaAction.ResearchRandom, 2, false, 1, 2, AutomaFinalTile.Bottom, 2, AutomaDirection.Right, 5, AutomaDirection.Right), AutomaCards.Get(17));
}
[Fact] public void SevenFactionsOnePerColour()
{
    Assert.Equal(new[] { Race.Terrans, Race.Geodens, Race.HadschHallas, Race.Xenos, Race.Itars, Race.Taklons, Race.Firaks }, AutomaFactions.All.Select(f => f.Race));
    Assert.Equal(7, AutomaFactions.All.Select(f => RaceUtils.GetColor(f.Race)).Distinct().Count());
    Assert.Equal(new[] { 2, 1, 1, 2, 4, 2, 2 }, AutomaFactions.All.Select(f => f.Vp));
    Assert.Equal(new ResearchTrackType?[] { ResearchTrackType.Gaiaformation, ResearchTrackType.Terraformation, ResearchTrackType.Economy, ResearchTrackType.ArtificialIntelligence, null, null, null }, AutomaFactions.All.Select(f => f.SetupTrack));
    Assert.Equal(new[] { 2, 2, 2, 3, 2, 2, 2 }, AutomaFactions.All.Select(f => f.StartingMines));
    Assert.Equal(new FactionStep(AutomaStepKind.BuildMine, 3, MineTieBreak.NearestToPerson), AutomaFactions.Get(Race.Taklons).Steps[0]);
    Assert.Equal((AutomaOngoing.HadschHallasTradingStation, 3), (AutomaFactions.Get(Race.HadschHallas).Ongoing, AutomaFactions.Get(Race.HadschHallas).OngoingVp));
    Assert.False(AutomaFactions.Plays(Race.Lantids));
}
[Theory]
[InlineData(RoundScoringTileType.PointsPerTerraformingStep2, 4, 6)] [InlineData(RoundScoringTileType.PointsPerResearchStep2, 2, 4)]
[InlineData(RoundScoringTileType.PointsPerMine2, 4, 6)] [InlineData(RoundScoringTileType.PointsPerTradingStation3, 3, 6)]
[InlineData(RoundScoringTileType.PointsPerTradingStation4, 3, 6)] [InlineData(RoundScoringTileType.PointsPerGaiaPlanet3, 2, 2)]
[InlineData(RoundScoringTileType.PointsPerGaiaPlanet4, 2, 2)] [InlineData(RoundScoringTileType.PointsPerBigBuilding5, 0, 5)]
[InlineData(RoundScoringTileType.PointsPerBigBuilding5Bis, 0, 5)] [InlineData(RoundScoringTileType.PointsPerFederation5, 0, 5)]
public void RoundTileVpWhenPassing(RoundScoringTileType tile, int early, int late)
{
    foreach (var round in new[] { 1, 2, 3 }) Assert.Equal(early, AutomaRules.PassVp(tile, round));
    foreach (var round in new[] { 4, 5, 6 }) Assert.Equal(late, AutomaRules.PassVp(tile, round));
}
[Fact] public void Difficulties()
{
    Assert.Equal(new[] { 1, 4, 5, 7, 13 }, AutomaRules.StartingCards(AutomaDifficulty.Automalein));
    Assert.Equal(new[] { 1, 2, 4, 5, 7, 13 }, AutomaRules.StartingCards(AutomaDifficulty.Automa));
    Assert.Equal(new[] { 1, 2, 4, 5, 7, 9, 13 }, AutomaRules.StartingCards(AutomaDifficulty.Automaechtig));
    Assert.Equal(new[] { 1, 2, 4, 5, 7, 9, 13, 15 }, AutomaRules.StartingCards(AutomaDifficulty.Ultoma));
    Assert.Equal(new[] { 1, 2, 4, 5, 7, 9, 13, 15 }, AutomaRules.StartingCards(AutomaDifficulty.Alptrauma));
    Assert.Equal(new[] { 2 }, AutomaRules.RemovedCards(AutomaDifficulty.Automalein));
    Assert.Empty(AutomaRules.RemovedCards(AutomaDifficulty.Ultoma));
    Assert.Equal(0, AutomaRules.StartingVp(AutomaDifficulty.Automalein));
    Assert.Equal(10, AutomaRules.StartingVp(AutomaDifficulty.Alptrauma));
    Assert.Equal(4, AutomaRules.WithDifficulty(3, AutomaDifficulty.Alptrauma));
    Assert.Equal(0, AutomaRules.WithDifficulty(0, AutomaDifficulty.Alptrauma));
    Assert.Equal(3, AutomaRules.WithDifficulty(3, AutomaDifficulty.Ultoma));
}
```

- [ ] **Step 2: Write the failing selection tests** in `AutomaSelectionTests`. Hexes come from `new MapService(2, MapShape.IntroductoryGame2P).Map` (fixed layout); `At(r, c)` = the hex with that `Row` and `Column`. The centre sector covers rows 8 to 16, columns 5 to 9.

```csharp
[Fact] public void DistanceAsTheMapMeasuresIt()
{
    Assert.Equal(0, AutomaSelection.Distance(At(12, 7), At(12, 7)));
    Assert.Equal(1, AutomaSelection.Distance(At(12, 7), At(10, 7)));
    Assert.Equal(1, AutomaSelection.Distance(At(12, 7), At(11, 8)));
    Assert.Equal(2, AutomaSelection.Distance(At(12, 7), At(10, 9)));
    Assert.Equal(2, AutomaSelection.Distance(At(12, 7), At(12, 9)));
    Assert.Equal(3, AutomaSelection.Distance(At(12, 7), At(16, 9)));
}
[Fact] public void DistanceIsTheSmallestRangeThatReaches()
{
    // every ordered pair of distinct hexes of the map: Distance(a, b) is the least d >= 1 with b in FindHexesWithinDistance(a, d)
}
[Fact] public void BoardOrderReadsColumnsLeftToRightEachFromTheBottomUp()
{
    var order = AutomaSelection.BoardOrder(new[] { At(10, 9), At(10, 5), At(12, 5) });
    Assert.Equal(new[] { At(12, 5), At(10, 5), At(10, 9) }, order);
    Assert.Equal(At(12, 5), AutomaSelection.Directional(order, AutomaDirection.Right));
    Assert.Equal(At(10, 9), AutomaSelection.Directional(order, AutomaDirection.Left));
}
[Theory]
[InlineData(4, 5, AutomaDirection.Left, 3)]   // the rulebook's example: "5 left" with four free spaces picks the rightmost one
[InlineData(4, 1, AutomaDirection.Right, 0)] [InlineData(4, 5, AutomaDirection.Right, 0)]
[InlineData(4, 1, AutomaDirection.Left, 3)] [InlineData(4, 2, AutomaDirection.Left, 2)]
[InlineData(2, 3, AutomaDirection.Left, 1)] [InlineData(0, 1, AutomaDirection.Right, -1)]
public void NumberedSelectionWrapsAround(int count, int number, AutomaDirection direction, int index)
    => Assert.Equal(index, AutomaSelection.NumberedIndex(count, number, direction));
[Fact] public void ATieBreakNobodySatisfiesChangesNothing()
{
    Assert.Equal(new[] { 1, 2, 3 }, AutomaSelection.Prefer(new[] { 1, 2, 3 }, x => x > 5));
    Assert.Equal(new[] { 2, 3 }, AutomaSelection.Prefer(new[] { 1, 2, 3 }, x => x >= 2));
    Assert.Equal(new[] { 3, 3 }, AutomaSelection.Fewest(new[] { 5, 3, 3, 4 }, x => x));
    Assert.Equal(new[] { 5, 3 }, AutomaSelection.Fewest(new[] { 5, 3 }, _ => (int?)null));
}
```

- [ ] **Step 3: Run them to see them fail**

Run: `dotnet test ./Backend/Test/Engine.Test/ --filter "FullyQualifiedName~Engine.Test.Logic.Automa.AutomaRuleDataTests|FullyQualifiedName~Engine.Test.Logic.Automa.AutomaSelectionTests"`
Expected: build FAIL, the `AutomaCards`, `AutomaFactions`, `AutomaRules`, `AutomaSelection` and `AutomaDifficulty` types do not exist.

- [ ] **Step 4: Implement** the enum, the three tables (one static readonly list each, rows in the spec's order) and the helpers with the signatures above.

- [ ] **Step 5: Run the same command.** Expected: PASS.

- [ ] **Step 6: Commit**

```bash
git add Backend/Libraries/Engine/Enums/AutomaDifficulty.cs Backend/Libraries/Engine/Logic/Automa Backend/Test/Engine.Test/Logic/Automa
git commit -m "feat(engine): the Automa's rule tables and selection helpers" -m "Co-Authored-By: Claude Fable 5.2 <noreply@anthropic.com>"
```

### Task 2: Stored model and solo creation

Spec: sections 2 and 3, and section 8's `SupabaseGameDataProvider` bullet.

Follow the `api-contract` skill: both sides of the contract in this task's commit. (The stored format of `games.state` / `initial_game_states.state` and what goes into `games.player_ids` change: their other side is the round-trip tests. `GameOptions` is the CreateGame body, `GameOptions` in `Frontend/Web/src/lib/dto/interfaces.ts`: its `automa` member and the `AutomaDifficulty` enum are mirrored on the website in this commit.)

**Files:**
- Create: `Backend/Libraries/Engine/Model/AutomaOptions.cs`, `Backend/Libraries/Engine/Model/Players/AutomaState.cs`, `Backend/Libraries/Engine/Logic/Automa/AutomaDecks.cs`
- Modify: `Backend/Libraries/Engine/Model/GameOptions.cs` (member + `Clone()`), `Backend/Libraries/Engine/Model/PlayerInGame.cs` (constant, member, `IsAutoma`, `Clone()`)
- Modify: `Backend/Libraries/Engine/Logic/Utils/Factory.cs` (`InitialAutomaState`)
- Modify: `Backend/Libraries/Engine/Logic/Board/BoardRandomizer.cs` (constructor flag, `RandomizeFederations`)
- Modify: `Backend/Libraries/Engine/Logic/GameManager.cs` (`ValidateCreateGameCommand`, `CreateGame`)
- Modify: `Backend/Libraries/Engine/DataAccess/SupabaseGameDataProvider.cs` (`ToRow`: `PlayerIds`)
- Modify: `Frontend/Web/src/lib/dto/enums.ts` (`AutomaDifficulty`), `Frontend/Web/src/lib/dto/interfaces.ts` (`AutomaOptionsDto`, `GameOptions.automa`)
- Create (test helper): `Backend/Test/Engine.Test/Logic/Automa/SoloStore.cs`
- Test: `Backend/Test/Engine.Test/Logic/Automa/AutomaDecksTests.cs`, `Backend/Test/Engine.Test/Logic/Automa/SoloCreationTests.cs`, `Backend/Test/Engine.Test/DataAccess/SupabaseSoloGameTests.cs`

**Interfaces:**
- Consumes (Task 1): `AutomaDifficulty`; `AutomaRules.StartingCards(AutomaDifficulty)`, `RemovedCards(AutomaDifficulty)`, `StartingVp(AutomaDifficulty)`; `AutomaFactions.All`, `Get(Race)`, `Plays(Race)`, `FactionCard.SetupTrack`.
- Produces:
  - `public class AutomaOptions { public Race? Faction { get; set; } public AutomaDifficulty Difficulty { get; set; } = AutomaDifficulty.Automa; public AutomaOptions Clone(); }` (namespace `GaiaProject.Engine.Model`)
  - `GameOptions`: `[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public AutomaOptions Automa { get; set; }`, copied by `Clone()` as `Automa?.Clone()`
  - `public class AutomaRoundDeck { public List<int> Cards { get; set; } = new(); public AutomaRoundDeck Clone(); }` and `public class AutomaState { public List<AutomaRoundDeck> Decks { get; set; } = new(); public List<int> SetupCards { get; set; } = new(); public int Drawn { get; set; } public AutomaState Clone(); }` (both in `Model/Players/AutomaState.cs`, namespace `GaiaProject.Engine.Model.Players`; `Decks[r - 1].Cards` is round r's deck, top card first). Not a `List<List<int>>`: `StoredFormatGraphTests` (not to be edited) would read the inner `List<int>` as a stored class and fail on its settable `Capacity`.
  - `PlayerInGame`: `public const string AutomaId = "Automa";`, `[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public AutomaState Automa { get; set; }`, `public bool IsAutoma => Id == AutomaId;` (no setter: never stored); `Clone()` copies `Automa?.Clone()`
  - `Factory.InitialAutomaState(Race faction, AutomaDifficulty difficulty) : PlayerState`
  - `public static class AutomaDecks { public static AutomaState Deal(AutomaDifficulty difficulty, Random random); }`
  - `BoardRandomizer(IEnumerable<string> playerIds, bool useCustomMap = false, bool soloAgainstAutoma = false)`
  - Website (`Frontend/Web/src/lib/dto`): `export enum AutomaDifficulty { Automalein, Automa, Automaechtig, Ultoma, Alptrauma }` in `enums.ts`; `export interface AutomaOptionsDto { faction: Race | null; difficulty: AutomaDifficulty; }` and `GameOptions.automa?: AutomaOptionsDto` in `interfaces.ts`
  - Test helper `SoloStore` (namespace `Engine.Test.Logic.Automa`): `public const string PersonId = "11111111-1111-4111-8111-111111111111";`, `public GameManager Manager { get; }` (built with `NullLogger<GameManager>.Instance`, an in-memory `IProvideGameData` and an `IProvideUserData` whose `GetUsername(id)` answers `"Solo"` for `PersonId` and `"User-" + id[..4]` otherwise), `Task<GaiaProjectGame> Stored(string id)`, `string StoredJson(string id)`, `Task<InitialGaiaProjectGameState> InitialState(string id)`, `void Mutate(string id, Action<GaiaProjectGame> change)`, `static CreateGameCommand Solo(Race? faction, AutomaDifficulty difficulty, RaceSelectionMode mode = RaceSelectionMode.TurnOrder, bool rotateSectors = false)`. Its game store keeps every document as `GameDocumentSerializer` JSON and reads it back on every call, and writes the initial state in `CreateGame` from the game it is given, as `SupabaseGameDataProvider` does.

What `InitialAutomaState` returns: `CurrentRoundTurnOrder = 2`, `Points = AutomaRules.StartingVp(difficulty)`, six `ResearchAdvancements` (one per `ResearchTrackType`) at 0 except the faction's `SetupTrack` at 1 (no reward), `Resources = new PlayerResources()` (all zero, `Power` present, `Brainstone` null), `Buildings = DeployedBuildings.None()`, every list empty (`Gaiaformers`, `Incomes`, tiles, federations, tokens), `RoundBooster` null.

What `Deal` does: take the cards of 1..17 not in `StartingCards(d)` and not in `RemovedCards(d)`, shuffle them with `random` and keep the first six (the set-aside cards, not stored). Round r's set = starting cards + the first r set-aside cards; `Decks[r - 1] = new AutomaRoundDeck { Cards = that set shuffled with random }`. `SetupCards` = the first four of 1..17 shuffled with `random`. `Drawn = 0`. Use only `random.Next` (no `ThreadSafeRandom`) so a seed gives one deal.

What the solo branch of `CreateGame` does (when `command.Options.Automa != null`): `Auction = false`; the person (`InitialOrder = 1`) and the Automa seat (`Id = Username = PlayerInGame.AutomaId`, `InitialOrder = 2`, `RaceId = Options.Automa.Faction ?? one of AutomaFactions.All drawn with ThreadSafeRandom`, `State = Factory.InitialAutomaState(...)`, `Automa = AutomaDecks.Deal(difficulty, new Random(ThreadSafeRandom.ThisThreadsRandom.Next()))`, `Actions = new ActionState()`); no `RandomizePlayersOrder`; in `RaceSelectionMode.Random` the person gets a race drawn among the 12 whose `RaceUtils.GetColor` differs from the Automa's (not `RaceUtils.RandomizeRaces`); `new BoardRandomizer(ids, soloAgainstAutoma: true)`; the loop that sets `player.State = Factory.InitialPlayerState(...)` skips `IsAutoma`. `command.PlayerIds` may be null or empty in a solo game. With `soloAgainstAutoma` every federation pile's quantity is one lower (`NumberOfFederationTokensPerType - 1`, and the pile on the terraforming track one lower again). Games between people take none of these branches.

`ValidateCreateGameCommand` messages (exact): no other player and no `Automa`: `"A game needs at least one other player, or the Automa."`; `Automa` with other players: `"The Automa only plays solo games."`; faction not in `AutomaFactions`: `"The Automa can only play Terrans, Geodens, Hadsch Hallas, Xenos, Itars, Taklons or Firaks."`; difficulty not a defined `AutomaDifficulty`: `"Unknown Automa difficulty."`. More than 3 other players keeps its message. A null `Options` is refused like no `Automa`.

- [ ] **Step 1: Write the test helper `SoloStore`** with the members above (it compiles only once Step 4's types exist; that is expected).

- [ ] **Step 2: Write the failing tests.** `AutomaDecksTests`:

```csharp
[Theory]
[InlineData(AutomaDifficulty.Automalein, 6)] [InlineData(AutomaDifficulty.Automa, 7)] [InlineData(AutomaDifficulty.Automaechtig, 8)]
[InlineData(AutomaDifficulty.Ultoma, 9)] [InlineData(AutomaDifficulty.Alptrauma, 9)]
public void DeckSizesOfEveryRound(AutomaDifficulty difficulty, int roundOne)
    => Assert.Equal(Enumerable.Range(roundOne, 6), AutomaDecks.Deal(difficulty, new Random(3)).Decks.Select(d => d.Cards.Count));
[Theory] [MemberData(nameof(AllDifficultiesAndSeeds))]   // the five difficulties x seeds 0..19
public void EachRoundIsThePreviousPlusOneSetAsideCard(AutomaDifficulty difficulty, int seed)
{
    var state = AutomaDecks.Deal(difficulty, new Random(seed));
    Assert.Superset(AutomaRules.StartingCards(difficulty).ToHashSet(), state.Decks[0].Cards.ToHashSet());
    for (var r = 1; r < 6; r++)
    {
        var added = state.Decks[r].Cards.Except(state.Decks[r - 1].Cards).ToList();
        Assert.Single(added);
        Assert.Superset(state.Decks[r - 1].Cards.ToHashSet(), state.Decks[r].Cards.ToHashSet());
        Assert.DoesNotContain(added[0], AutomaRules.StartingCards(difficulty));
        Assert.DoesNotContain(added[0], AutomaRules.RemovedCards(difficulty));
    }
    Assert.Equal(state.Decks[5].Cards.Count, state.Decks[5].Cards.Distinct().Count());
    Assert.Equal(4, state.SetupCards.Distinct().Count());
    Assert.All(state.SetupCards, c => Assert.InRange(c, 1, 17));
    Assert.Equal(0, state.Drawn);
}
[Fact] public void AutomaleinNeverDealsCardTwo() // seeds 0..19: no deck holds 2
[Fact] public void ASeedGivesOneDeal() // Deal(Ultoma, new Random(7)) twice: equal GameDocumentSerializer.ToJson
[Fact] public void DecksAreShuffled() // over seeds 0..19 the round-6 decks of Automa come in more than one order
```

`SoloCreationTests` (every game made through `new SoloStore().Manager.CreateGame(SoloStore.Solo(...), SoloStore.PersonId)`):

```csharp
[Fact] public async Task CreatesASoloGame()   // Solo(Race.Taklons, AutomaDifficulty.Ultoma), Options.Auction set to true before the call
{
    Assert.Equal(2, game.Players.Count);
    var person = game.Players.Single(p => p.Id == SoloStore.PersonId);
    var automa = game.Players.Single(p => p.IsAutoma);
    Assert.Equal((1, 2), (person.InitialOrder, automa.InitialOrder));
    Assert.Equal(("Automa", "Automa", Race.Taklons), (automa.Id, automa.Username, automa.RaceId));
    Assert.False(game.Options.Auction);
    Assert.Equal((10, 2), (automa.State.Points, automa.State.CurrentRoundTurnOrder));
    Assert.All(automa.State.ResearchAdvancements, a => Assert.Equal(0, a.Steps));
    Assert.Equal(new[] { 0, 0, 0, 0, 0, 0, 0 }, new[] { automa.State.Resources.Credits, automa.State.Resources.Ores, automa.State.Resources.Knowledge, automa.State.Resources.Qic, automa.State.Resources.Power.Bowl1, automa.State.Resources.Power.Bowl2, automa.State.Resources.Power.Bowl3 });
    Assert.Equal(new[] { 9, 10, 11, 12, 13, 14 }, automa.Automa.Decks.Select(d => d.Cards.Count));
    Assert.Null(person.Automa);
    Assert.Equal(MapShape.Standard2P, game.BoardState.Map.Shape);
    Assert.Equal(SetupSubPhase.SelectRaces, game.Setup.SubPhase);
    Assert.Equal(SoloStore.PersonId, game.ActivePlayerId);
}
[Fact] public async Task FactionSetupLevelOnly()          // Solo(Race.HadschHallas, AutomaDifficulty.Automalein): Economy 1, other tracks 0, Points 0
[Fact] public async Task FederationPilesHoldOneTokenFewer() // solo: the terraforming-track pile (first) 1, every other pile 2; a 2-person game: 2 and 3
[Fact] public async Task RandomFactionIsOneOfTheSeven()    // Solo(null, ...) x 30: AutomaFactions.Plays(automa.RaceId.Value)
[Fact] public async Task RandomModeDealsThePersonAnotherColour() // Solo(null, Automa, RaceSelectionMode.Random) x 50: person has a race, its colour differs from the Automa's
[Fact] public async Task RefusesTheAutomaWithOtherPlayers()   // Exception message contains "The Automa only plays solo games."
[Fact] public async Task RefusesNoPlayerAndNoAutoma()         // PlayerIds = [], no Automa: message contains "A game needs at least one other player, or the Automa." and not "not yet supported"
[Fact] public async Task RefusesAFactionOutsideTheSeven()     // Faction = Race.Lantids
[Fact] public async Task RefusesAnUnknownDifficulty()        // Difficulty = (AutomaDifficulty)7
[Fact] public async Task GamesBetweenPeopleAreUnchanged()   // 1 other player: no IsAutoma seat, Options.Automa null, no player has Automa, the stored JSON holds no "Automa" key
[Fact] public async Task TheAutomaSurvivesTheStore()        // the stored document read back (store.Stored) equals the returned game by GameDocumentSerializer.ToJson; the initial state holds the Automa's decks
```

`SupabaseSoloGameTests` (`[Trait("Category", "LocalSupabase")]`, `IClassFixture<LocalSupabaseFixture>`): `PlayerIdsHoldPeopleOnly`: a game whose players are a fresh profile (`fixture.CreateUserWithProfile`) and an Automa seat (`Id = PlayerInGame.AutomaId`, `State = Factory.InitialAutomaState(Race.Firaks, AutomaDifficulty.Automa)`) is created through `new SupabaseGameDataProvider(fixture.Client).CreateGame` without an error; `games?id=eq.{id}&select=player_ids` answers exactly `[<the profile's id>]`; `GetGame(id)` gives back both seats.

- [ ] **Step 3: Run to see them fail**

Run: `dotnet test ./Backend/Test/Engine.Test/ --filter "FullyQualifiedName~Engine.Test.Logic.Automa.AutomaDecksTests|FullyQualifiedName~Engine.Test.Logic.Automa.SoloCreationTests"`
Expected: build FAIL (missing `AutomaDecks`, `AutomaOptions`, `PlayerInGame.IsAutoma` ...).

- [ ] **Step 4: Implement** the members and branches described above, and the website mirrors; read `GameOptions`/`AutomaOptions` and `AutomaDifficulty` next to their mirrors (camelCase names, same member order).

- [ ] **Step 5: Run the same command.** Expected: PASS. `cd Frontend/Web && pnpm check` → 0 errors. Then with the local Supabase running (`local-dev` skill): `dotnet test ./Backend/Test/Engine.Test/ --filter "FullyQualifiedName~SupabaseSoloGameTests|FullyQualifiedName~StoredFormatGraphTests"` → PASS (`StoredFormatGraphTests` covers `AutomaOptions` and `AutomaState` by itself; do not edit it).

- [ ] **Step 6: Commit**

```bash
git add Backend/Libraries/Engine Backend/Test/Engine.Test/Logic/Automa Backend/Test/Engine.Test/DataAccess/SupabaseSoloGameTests.cs Frontend/Web/src/lib/dto
git commit -m "feat(engine): create a solo game with the Automa's seat and its dealt decks" -m "Co-Authored-By: Claude Fable 5.2 <noreply@anthropic.com>"
```

### Task 3: Shared fault: the Taklons leech hands the turn on

Spec: section 8, "Shared faults" (the known one). A commit of its own.

**Files:**
- Modify: `Backend/Libraries/Engine/Logic/ActionHandlers/Rounds/TaklonsLeechActionHandler.cs` (`HandleImpl`)
- Test: `Backend/Test/Engine.Test/Logic/ActionHandlers/Rounds/TaklonsLeechHandOffTests.cs`

**Interfaces:**
- Consumes: `TurnOrderUtils.GetNextPlayer(string playerId, GaiaProjectGame game, bool onlyActive, bool backwards = false)`, `PassTurnToPlayerEffect(string targetPlayer, ActionType? mandatoryAction = null)`, `TaklonsLeechDecision(int chargeablePowerBeforeToken, int chargeablePowerAfterToken)`, `PendingDecision.ForPlayer(string)`, `TestGameDataProvider` (existing helper, used as it is: `new TestGameDataProvider().GetGame("ROUNDS_GAME")` gives a fresh two-player game with `"Player1"` current and `"Player2"` inactive).
- Produces: nothing new; `TaklonsLeechActionHandler` behaves like `ChargePowerActionHandler` at the top of `HandleImpl`.

- [ ] **Step 1: Write the failing tests** (each on a fresh `new TestGameDataProvider().GetGame("ROUNDS_GAME")`; `Player1.Actions.AutoPassAfterPendingDecisions = true` unless stated; `Player2.Actions.MustTakeDecision(new TaklonsLeechDecision(1, 2).ForPlayer("Player2"))`; the action is `new TaklonsLeechAction { Id = 1, PlayerId = "Player2", Accepted = true, ChargeFirstThenToken = true }`, handled by `new TaklonsLeechActionHandler().Handle` and applied with `new ActionEffectsApplier().ApplyActionEffects`):

```csharp
[Fact] public void AnsweringTheLastLeechPassesTheTurn()
{
    Assert.Equal("Player2", Assert.Single(effects.OfType<PassTurnToPlayerEffect>()).PlayerId);
    Assert.Equal("Player2", newState.CurrentPlayerId);
    Assert.Empty(newState.PendingDecisions);
}
[Fact] public void DecliningPassesTheTurnToo()          // Accepted = false: same two assertions on CurrentPlayerId and PendingDecisions
[Fact] public void WithoutAutoPassTheTurnStays()       // AutoPassAfterPendingDecisions = false: no PassTurnToPlayerEffect, CurrentPlayerId == "Player1"
```

- [ ] **Step 2: Run to see them fail**

Run: `dotnet test ./Backend/Test/Engine.Test/ --filter "FullyQualifiedName~TaklonsLeechHandOffTests"`
Expected: FAIL in `AnsweringTheLastLeechPassesTheTurn` and `DecliningPassesTheTurnToo` (no `PassTurnToPlayerEffect`).

- [ ] **Step 3: Implement**: the same four lines `ChargePowerActionHandler.HandleImpl` starts with (last pending decision and `game.CurrentPlayer.Actions.AutoPassAfterPendingDecisions` → `PassTurnToPlayerEffect(TurnOrderUtils.GetNextPlayer(game.CurrentPlayerId, game, true))`), placed before the `if (!action.Accepted)` return.

- [ ] **Step 4: Run** the same command → PASS; then `dotnet test ./Backend/Test/Server.Test/ --configuration Release --filter "FullyQualifiedName~ReplayTests"` → PASS with no recording or snapshot changed (`git status` shows none).

- [ ] **Step 5: Commit**

```bash
git add Backend/Libraries/Engine/Logic/ActionHandlers/Rounds/TaklonsLeechActionHandler.cs Backend/Test/Engine.Test/Logic/ActionHandlers/Rounds/TaklonsLeechHandOffTests.cs
git commit -m "fix(engine): hand the turn on after a Taklons leech, as after a power charge" -m "A person who built and passed with a pending Taklons leech stayed current: the turn never moved on. Only games that stalled change." -m "Co-Authored-By: Claude Fable 5.2 <noreply@anthropic.com>"
```

### Task 4: Guards and the setup hand-offs

Spec: section 8 (guards, the sort of `Players` loops and `RaceId` branches), section 7 last bullet (faction selection, the Automa's colour), section 2 (`RotateSectorsInSetup`: the person rotates).

**Files:**
- Modify: `Backend/Libraries/Engine/Logic/Utils/PowerManagementUtils.cs` (`GetChargePowerEffects`: skip a player with `IsAutoma`)
- Modify: `Backend/Libraries/Engine/Logic/GameManager.cs` (`PerformUpkeep` Income and Gaia cases; `UpdateFinalScorings` `CountElements`; `PerformFinalScoring` remaining resources and auction loops)
- Modify: `Backend/Libraries/Engine/Logic/Utils/PointUtils.cs` (`CountElements`)
- Modify: `Backend/Libraries/Engine/Logic/Automa/AutomaRules.cs` (`StructuresOnPlanets`)
- Modify: `Backend/Libraries/Engine/Logic/ActionHandlers/Setup/SelectRaceActionHandler.cs` (`Validate`)
- Modify: `Backend/Libraries/Engine/Logic/Utils/Factory.cs` (`InitialSetupPhase`: the sector-rotating player)
- Create (test helper): `Backend/Test/Engine.Test/Logic/Automa/SoloGames.cs`
- Test: `Backend/Test/Engine.Test/Logic/Automa/AutomaGuardTests.cs`

**Interfaces:**
- Consumes (Task 2): `PlayerInGame.AutomaId`, `PlayerInGame.IsAutoma`, `PlayerInGame.Automa`, `AutomaState`, `AutomaOptions`, `GameOptions.Automa`, `Factory.InitialAutomaState(Race, AutomaDifficulty)`, `AutomaDecks.Deal(AutomaDifficulty, Random)`, `SoloStore` (`Manager`, `Solo(...)`, `Stored`, `PersonId`). Existing helper `TestBoardProvider(IEnumerable<string> playerUsernames)` (two names: the fixed `IntroductoryGame2P` map; round tiles 1 to 6 in `RoundScoringTileType` order; `FinalScoring1` = `BuildingsInAFederation`, `FinalScoring2` = `BuildingsOnTheMap`; the first five boosters of `RoundBoosterType`).
- Produces:
  - `AutomaRules.StructuresOnPlanets(PlayerState state) : int` (mines + trading stations + research labs + planetary institute + both academies)
  - Test helper `SoloGames` (namespace `Engine.Test.Logic.Automa`): `public const string PersonId = "Person";`; `static GaiaProjectGame Rounds(Race automaFaction, Race personRace, AutomaDifficulty difficulty = AutomaDifficulty.Automa, int round = 1)` (players: the person, `Factory.InitialPlayerState(personRace, 1)`, current with `MustTakeMainAction()`; the Automa, `Factory.InitialAutomaState` + `AutomaDecks.Deal(difficulty, new Random(1))`; `Options = new GameOptions { Automa = new AutomaOptions { Faction = automaFaction, Difficulty = difficulty } }`; `CurrentPhaseId = Rounds`, `Rounds = { SubPhase = Actions, CurrentRound = round }`; board from `new TestBoardProvider(new[] { PersonId, PlayerInGame.AutomaId }).Board` with every hex's `PlanetType` set to null; booster 0 held by the person, booster 1 by the Automa); `static Hex At(GaiaProjectGame game, int row, int column)`; `static Hex Planet(GaiaProjectGame game, int row, int column, PlanetType type)` (sets the type, returns the hex); `static void Build(GaiaProjectGame game, string playerId, int row, int column, BuildingType type)` (when the hex has no `PlanetType`, first sets the owner's home type, `TerraformationUtils.GetRaceNativePlanetType(owner.RaceId)`, so that every building stands on a planet: `GetBuildingsWithinDistance` and the Automa-planet rules ignore typeless hexes; then adds `Building.Factory.Create` to the hex and counts it in the owner's `DeployedBuildings`, `ColonizedSectors` and `KnownPlanetTypes`, a Transdim planet as Gaia); `static void Deck(GaiaProjectGame game, int round, params int[] cards)` (replaces the Automa's `Decks[round - 1].Cards`). In Tasks 5, 6 and 8, "the Automa has a mine at (12, 7)" means `Build(game, PlayerInGame.AutomaId, 12, 7, BuildingType.Mine)` on its home type unless a type is named.

Guards to write (spec section 8): `PerformUpkeep` Income: `ResetForNewRound()` for everyone, the resource income, power income and sort-incomes decision skip `IsAutoma`; Gaia: the per-player return of power skips `IsAutoma` (the Transdim loop, the turn-order rollover and the round counter are untouched); `PerformFinalScoring`: research VP include the Automa, "Remaining resources" and "Auction costs" skip it; both `CountElements` give `BuildingsInAFederation` as `Math.Max(0, AutomaRules.StructuresOnPlanets(player.State) - 1)` for the Automa; `GetChargePowerEffects` never yields an effect for the Automa. `SelectRaceActionHandler.Validate`, in a game with `Options.Automa` set: a race whose `RaceUtils.GetColor` equals the Automa's is refused with `"This faction has the colour of the Automa."` (the non-auction hand-off already skips the Automa, which has a race from creation). `Factory.InitialSetupPhase` with `RotateSectorsInSetup`: `AdjustSectors` goes to the last player in turn order who is not `IsAutoma` (unchanged for people).

- [ ] **Step 1: Write the helper `SoloGames`** with the members above.

- [ ] **Step 2: Write the failing tests** in `AutomaGuardTests`:

```csharp
[Fact] public void AnAutomaAtZeroVpIsNotHandedFreePower()
{   // SoloGames.Rounds(Race.Geodens, Race.Terrans); Automa Points = 0; Automa mine at (12, 7) on Volcanic; Terra planet at (10, 7)
    var effects = PowerManagementUtils.GetChargePowerEffects(SoloGames.At(game, 10, 7), new MapService(game.BoardState.Map), new ColonizePlanetAction { Id = 1, PlayerId = SoloGames.PersonId }, game);
    Assert.DoesNotContain(effects, e => e.PlayerId == PlayerInGame.AutomaId || (e as PendingDecisionEffect)?.Decision.PlayerId == PlayerInGame.AutomaId);
}
[Fact] public void ATaklonsAutomaWithAnInstituteIsNeverAskedToLeech() // SoloGames.Rounds(Race.Taklons, Race.Terrans); Automa planetary institute at (12, 7) on Swamp; same call and assertion
[Fact] public void BuildingsInAFederationCountsTheAutomasStructuresMinusOne()
{   // FinalScoring1 = BuildingsInAFederation; Automa: Mines 3, TradingStations 1, PlanetaryInstitute true
    var (first, _) = PointUtils.ProcessFinalScorings(game);
    Assert.Equal(4, first.Single(p => p.PlayerId == PlayerInGame.AutomaId).Count);
}
[Fact] public void AnAutomaWithNoStructureCountsZero()   // same tile, nothing built: Count 0
[Fact] public async Task SelectRaceRefusesTheAutomasColour()
{   // SoloStore: CreateGame(Solo(Race.Taklons, AutomaDifficulty.Automa)); person sends SelectRaceAction { Race = Race.Ambas }
    Assert.False(result.Handled);
    Assert.Equal("This faction has the colour of the Automa.", result.ErrorMessage);
}
[Fact] public async Task SelectRaceHandsOnToThePersonsFirstMine() // person picks Race.Terrans: handled; Setup.SubPhase == InitialPlacement; ActivePlayerId == SoloStore.PersonId
[Fact] public async Task ThePersonRotatesTheSectors()      // Solo(Race.Firaks, Automa, TurnOrder, rotateSectors: true): ActivePlayerId == PersonId and its PossibleActions == [ActionType.AdjustSectors]
```

- [ ] **Step 3: Run to see them fail**

Run: `dotnet test ./Backend/Test/Engine.Test/ --filter "FullyQualifiedName~Engine.Test.Logic.Automa.AutomaGuardTests"`
Expected: FAIL: the Automa gets a 1-power gain, a leech decision, a count of 0 for its federation tile, `Ambas` is accepted, and the Automa is asked to rotate.

- [ ] **Step 4: Implement the guards** listed above.

- [ ] **Step 5: Sort the rest.** Run `rg -n "\.Players\b|RaceId ==|RaceId !=|RaceId switch|== Race\." Backend/Libraries/Engine/Logic Backend/Server/Games` and sort every hit reached while going over all players into "includes the Automa" or "people only"; give a guard to any "people only" hit that reads a wallet, an income, a gaiaformer, a decision or a profile and that the list above does not cover. Known "includes the Automa": `StartRoundsPhaseEffect`, `PlayerPassedEffect`, `TurnOrderUtils`, `ResearchUtils.CanPlayerAdvanceToLevel5` (looks at every player: a person cannot reach level 5 where the Automa stands on 5), the round-end rollover, both final scoring tiles, research VP, `CalculatePlayersPlacement`, `PlaceInitialStructureActionHandler.DetermineNextPlayer` (the third Xenos mine is the one shared race rule). Server views are Task 10's. Write the sorted list in the commit body.

- [ ] **Step 6: Run** the Step 3 command → PASS; `dotnet build ./Backend/Server/` → 0 errors. The income and remaining-resources guards are proven by Task 9's invariants: no Automa log line without an `ActionId` before the "Final Scoring" line (an unguarded income logs the Automa's zero gains with no action id) and no Automa line saying "leftover resources". The Gaia guard has no visible effect today (the Automa's Gaia area is always 0); it is kept so the rule holds if that changes.

- [ ] **Step 7: Commit**

```bash
git add Backend/Libraries/Engine Backend/Test/Engine.Test/Logic/Automa
git commit -m "feat(engine): keep the Automa out of incomes, power charging and leftover scoring" -m "<the sorted list of Step 5>" -m "Co-Authored-By: Claude Fable 5.2 <noreply@anthropic.com>"
```

### Task 5: What each action picks, and applying a step

Spec: section 5 ("Words used below", "Build a mine", "Upgrade", "Power/Q.I.C. action", "Research"); author's calls 6, 10, 14.

**Files:**
- Create: `Backend/Libraries/Engine/Logic/Automa/AutomaSteps.cs`, `AutomaChoices.cs`, `AutomaStepApplier.cs`
- Test: `Backend/Test/Engine.Test/Logic/Automa/AutomaChoicesTests.cs`, `Backend/Test/Engine.Test/Logic/Automa/AutomaStepApplierTests.cs`

**Interfaces:**
- Consumes (Task 1): `DecisionCard` (`Range`, `Direction`, `Count`, `CountDirection`, `FinalTile`), `AutomaFinalTile`, `MineTieBreak`, `AutomaSelection.Distance/BoardOrder/Directional/NumberedIndex/Prefer/Fewest`, `AutomaCards.Get(int)`. (Task 2) `PlayerInGame.IsAutoma`. (Task 4) `SoloGames` helper. Existing: `TerraformationUtils.GetBaseTerraformingCost(Race, PlanetType)` (`(int)` of `ZeroSteps..ThreeSteps` is 0..3), `BuildingUtils.HasSpareBuildingsOfType(BuildingType, PlayerInGame)`, `BuildingUtils.NumMines` (8), `BuildingDeployedEffect(BuildingType type, string hexId, BuildingType? removedBuildingType = null)`, `HexColonizedEffect(PlanetType? type, string sector)`, `ResearchUtils.MaxSteps` (5).
- Produces (namespace `GaiaProject.Engine.Logic.Automa`):
  - `public abstract record AutomaStep;` `public sealed record BuildMineStep(string HexId) : AutomaStep;` `public sealed record UpgradeStep(string HexId, BuildingType From, BuildingType To) : AutomaStep;` `public sealed record PowerQicStep(PowerActionType? Power, QicActionType? Qic) : AutomaStep;` (exactly one set) `public sealed record ResearchStep(ResearchTrackType Track, bool TakesAdvancedTile) : AutomaStep;`
  - `public enum UpgradeList { Standard, Firaks }`
  - `public static class AutomaChoices`: `BuildMineStep ChooseMine(GaiaProjectGame game, DecisionCard support, int? range = null, MineTieBreak tieBreak = MineTieBreak.None)`; `UpgradeStep ChooseUpgrade(GaiaProjectGame game, DecisionCard support, UpgradeList list = UpgradeList.Standard)`; `PowerQicStep ChoosePowerQic(GaiaProjectGame game, DecisionCard support)`; `ResearchStep ChooseResearch(GaiaProjectGame game, DecisionCard support, bool highest)`; `ResearchStep ResearchOn(GaiaProjectGame game, ResearchTrackType track)`; `IReadOnlyList<Hex> PersonPlanets(GaiaProjectGame game)`; `IReadOnlyList<Hex> AutomaPlanets(GaiaProjectGame game)`. Each `Choose` returns null when its condition fails or nothing is valid, and never changes `game`. The Automa is `game.Players.Single(p => p.IsAutoma)`.
  - `public static class AutomaStepApplier { public static void Apply(GaiaProjectGame game, AutomaStep step); }` (changes `game` in place).

The rules the code follows (spec section 5): *the person's planet* = a hex holding a person's `Mine`, `TradingStation`, `ResearchLab`, `PlanetaryInstitute`, `AcademyLeft`, `AcademyRight` or `LostPlanet` (a Lantids mine on an Automa planet counts; a gaiaformer does not). *Empty planet* = `PlanetType` set and `Buildings` empty. **Mine**: condition `Mines < BuildingUtils.NumMines`; valid = empty planets with `Distance` ≤ `range ?? support.Range` from some Automa planet; narrow in order: (a) `tieBreak` (`TransdimPlanet`: `Prefer` Transdim; `NearestToPerson`: `Fewest` distance to the nearest person's planet, null when there is none); (b) the final tile `support.FinalTile` names (`Top` = `FinalScoring1`, `Bottom` = `FinalScoring2`, `None` skips): `Sectors` → `Prefer` a `SectorId` with no Automa planet, `KnownPlanetTypes` → `Prefer` a type (Transdim counted as Gaia) not in the Automa's `KnownPlanetTypes`, `GaiaPlanets` → `Prefer` Gaia or Transdim, other tiles nothing; (c) `Fewest` terraforming steps (Gaia 1, Transdim 2, else the race's table); (d) `Fewest` distance to the person's planets; (e) `Directional(support.Direction)`. **Upgrade**: `Standard` list = TS→PI, Mine→TS, RL→academy, TS→RL; `Firaks` list = TS→PI, RL→TS, Mine→TS, RL→academy, TS→RL; take the first entry with such a structure of the Automa and the target in supply (`HasSpareBuildingsOfType`; academy = `AcademyLeft` while free, else `AcademyRight`); among its hexes `Fewest` distance to the person's planets, then `Directional(support.Direction)`. **Power/Q.I.C.**: valid = available `PowerActions` in enum order then available `QicActions` in enum order; `NumberedIndex(count, support.Count, support.CountDirection)`. **Research**: a track is valid at level 0 to 3; at 4 with `IsAdvancedTileAvailable`; at 4 with the tile gone and no player at 5. `highest` keeps the valid tracks at the Automa's highest level; then `NumberedIndex` in `ResearchTrackType` order; `TakesAdvancedTile` = level 4 and the tile is there. `ResearchOn` = the same validity for one track, no numbered selection.

`Apply`: `BuildMineStep`: decide the satellite first (no Automa structure on a hex at `Distance` 1 → `Buildings.Satellites += 1`), then apply `new HexColonizedEffect(type, hex.SectorId) { PlayerId = AutomaId }` (Transdim passed as Gaia) and `new BuildingDeployedEffect(BuildingType.Mine, hexId) { PlayerId = AutomaId }` with `ApplyTo(game)`, and set `WasGaiaformed = true` on a Transdim hex. `UpgradeStep`: `BuildingDeployedEffect(To, hexId, From == ResearchLab && To == TradingStation ? ResearchLab : null)`. `PowerQicStep`: the space's `IsAvailable = false`. `ResearchStep`: `TakesAdvancedTile` → the track's `IsAdvancedTileAvailable = false`; otherwise the Automa's `Steps += 1`. No cost, no VP, no income, no technology tile, no federation token, no Lost Planet.

All boards below come from `SoloGames.Rounds(...)` with planets placed by `SoloGames.Planet` and buildings by `SoloGames.Build`; the Automa is Geodens (home Volcanic) unless stated and has a mine at (12, 7). Cards: 1 (range 4, right, top, 1 right), 2 (range 2, right, bottom, 2 right), 3 (3 right), 4 (range 2, left, none, 4 left), 5 (5 left), 6 (range 2, right, top), 7 (4 right).

- [ ] **Step 1: Write the failing choice tests** in `AutomaChoicesTests` (`Hex(r, c)` = `SoloGames.At(game, r, c).Id`):

```csharp
[Fact] public void MineGoesWithinRange()               // Terra at (10,9) [distance 2] and (16,9) [3], card 4 → Hex(10,9)
[Fact] public void NothingInRangeGivesNull()           // only (16,9), card 4 → null
[Fact] public void EightMinesGiveNull()                // Automa Buildings.Mines = 8, Terra at (10,9) → null
[Fact] public void GaiaformerIsNotEmpty()              // Transdim at (10,9) holding a person's Gaiaformer building → null
[Fact] public void FewestTerraformingSteps()           // Desert (10,7) [Geodens 1 step], Ice (10,9) [3], card 4 → Hex(10,7)
[Fact] public void GaiaCountsOneTransdimTwo()          // Transdim (10,7), Gaia (10,9), Swamp (14,9) [2], card 4 → Hex(10,9)
[Fact] public void SectorsTilePrefersAnotherSector()   // FinalScoring1 = Sectors; Oxide (10,9) and Oxide (13,10) [other sector, distance 3]; card 1 → Hex(13,10)
[Fact] public void KnownTypesTilePrefersANewType()     // FinalScoring2 = KnownPlanetTypes; Automa knows Desert; Desert (10,7), Oxide (10,9); card 2 → Hex(10,9)
[Fact] public void GaiaTileComesBeforeTerraforming()   // FinalScoring1 = GaiaPlanets; Desert (10,7), Transdim (10,9); card 1 → Hex(10,9)
[Fact] public void NearestToThePersonBreaksTies()      // Desert (10,7) and (14,7); person mine at (16,7); card 4 → Hex(14,7)
[Fact] public void DirectionDecidesTheRest()           // Desert (10,7) and (14,7), no person planet: card 4 (left) → Hex(10,7); card 6 (right, top = BuildingsInAFederation) → Hex(14,7)
[Fact] public void FactionTieBreakTransdimFirst()      // Automa Terrans with a mine at (12,7) on Terra; Ice (10,7) [1 step], Transdim (10,9); ChooseMine(game, card 4, 4, MineTieBreak.TransdimPlanet) → Hex(10,9)
[Fact] public void UpgradeFollowsThePriorityList()
{   // Automa TS at (10,7), mine at (12,7)
    Assert.Equal(new UpgradeStep(Hex(10, 7), BuildingType.TradingStation, BuildingType.PlanetaryInstitute), AutomaChoices.ChooseUpgrade(game, AutomaCards.Get(4)));
    // Automa Buildings.PlanetaryInstitute = true (the TS turned into it): next is Mine→TS at (12,7)
}
[Fact] public void AcademyLeftThenRight()              // the Automa's only structures: a RL at (12,7) and its PI (Buildings.PlanetaryInstitute = true): To == AcademyLeft; with AcademyLeft already true: To == AcademyRight
[Fact] public void NoSupplySkipsAnEntry()              // mine at (12,7), TradingStations = 4, a RL at (10,7): RL→AcademyLeft
[Fact] public void UpgradeTieBreaksDistanceThenDirection() // mines (10,7) and (14,7); person mine at (16,7) → Hex(14,7); without it, card 4 → Hex(10,7)
[Fact] public void FiraksListDowngradesALabBeforeAMine() // Automa Firaks: PI built, RL at (10,7), mine at (12,7): Firaks list → UpgradeStep(Hex(10,7), ResearchLab, TradingStation); Standard list → Mine→TS at (12,7)
[Fact] public void NothingToUpgradeGivesNull()         // the Automa's only structures: a PI at (12,7), academies at (8,7) and (16,7) → null
[Fact] public void PowerQicNumberedOverTenSpaces()     // all available: card 3 → PowerQicStep(PowerActionType.Gain2Ores, null); card 5 → PowerQicStep(PowerActionType.Gain1TerraformingStep, null)
[Fact] public void TakenSpacesAreSkipped()             // the 7 power spaces taken: card 5 → PowerQicStep(null, QicActionType.RescoreFederationBonus); all 10 taken → null
[Fact] public void ResearchRandomOverValidTracks()     // all tracks at 0, card 7 → ResearchStep(Gaiaformation, false)
[Fact] public void ResearchHighestKeepsTheTopLevel()   // Economy 2, Science 2, rest 0; card 2, highest → ResearchStep(Science, false)
[Fact] public void LevelFourTakesTheAdvancedTile()     // Navigation 4, others 5 (not valid), tile there → ResearchStep(Navigation, true)
[Fact] public void LevelFourWithoutTileNeedsAFreeTop() // Navigation 4, tile gone: nobody at 5 → ResearchStep(Navigation, false); person at Navigation 5 → that track not valid
```

- [ ] **Step 2: Write the failing applier tests** in `AutomaStepApplierTests`:

```csharp
[Fact] public void AMineOnTransdimBecomesGaia()
{   // Transdim at (10,9) (distance 2 from (12,7): no adjacent Automa structure)
    AutomaStepApplier.Apply(game, new BuildMineStep(Hex(10, 9)));
    Assert.True(SoloGames.At(game, 10, 9).WasGaiaformed);
    Assert.Equal((2, 1, 1), (automa.State.Buildings.Mines, automa.State.GaiaPlanets, automa.State.Buildings.Satellites));
    Assert.Contains(PlanetType.Gaia, automa.State.KnownPlanetTypes);
}
[Fact] public void AMineNextToTheAutomaNeedsNoSatellite()   // Desert at (10,7) (adjacent to (12,7)): Satellites stays 0
[Fact] public void AFiraksDowngradeSwapsALabForAStation()   // RL at (10,7): UpgradeStep(.., ResearchLab, TradingStation) → ResearchLabs -1, TradingStations +1, the hex's building is a TradingStation
[Fact] public void APowerSpaceBecomesUnavailable()         // PowerQicStep(Gain3Knowledge, null): that space IsAvailable false, the others true
[Fact] public void ResearchTakesTheTileOrAdvances()        // ResearchStep(Navigation, true): IsAdvancedTileAvailable false, Steps unchanged; ResearchStep(Economy, false): Steps +1
[Fact] public void TheWalletStaysEmpty()                   // after every step above: Credits, Ores, Knowledge, Qic, all three bowls 0; no tiles; no federation tokens
```

- [ ] **Step 3: Run to see them fail**

Run: `dotnet test ./Backend/Test/Engine.Test/ --filter "FullyQualifiedName~Engine.Test.Logic.Automa.AutomaChoicesTests|FullyQualifiedName~Engine.Test.Logic.Automa.AutomaStepApplierTests"`
Expected: build FAIL (the step records, `AutomaChoices`, `AutomaStepApplier` do not exist).

- [ ] **Step 4: Implement** the records, choices and applier as described.

- [ ] **Step 5: Run the same command.** Expected: PASS.

- [ ] **Step 6: Commit**

```bash
git add Backend/Libraries/Engine/Logic/Automa Backend/Test/Engine.Test/Logic/Automa
git commit -m "feat(engine): what the Automa picks for each action, and how a step is applied" -m "Co-Authored-By: Claude Fable 5.2 <noreply@anthropic.com>"
```

### Task 6: One card turn: faction actions, ongoing abilities, VP

Spec: section 1 (faction table: actions, VP, ongoing abilities), section 5 ("Build a mine" step 5, "Faction action", "VP"); author's calls 7 and 8.

**Files:**
- Create: `Backend/Libraries/Engine/Logic/Automa/AutomaPlanner.cs`
- Test: `Backend/Test/Engine.Test/Logic/Automa/AutomaPlannerTests.cs`

**Interfaces:**
- Consumes (Task 1): `DecisionCard`, `AutomaAction`, `AutomaCards.Get`, `FactionCard` (`Steps`, `Vp`, `Ongoing`, `OngoingVp`), `FactionStep`, `AutomaStepKind`, `AutomaOngoing`, `AutomaFactions.Get`, `AutomaRules.WithDifficulty`. (Task 5) `AutomaChoices.ChooseMine/ChooseUpgrade/ChoosePowerQic/ChooseResearch/ResearchOn`, `UpgradeList`, the step records, `AutomaStepApplier.Apply`. (Task 4) `SoloGames`.
- Produces:
  - `public sealed record AutomaVp(int Points, string Source);`
  - `public sealed record AutomaTurnPlan(IReadOnlyList<AutomaStep> Steps, IReadOnlyList<AutomaVp> Vp, string Summary);` (`Summary` describes what was done, e.g. `"builds a mine in sector 3"`, or why nothing was, e.g. `"no power or Q.I.C. action left"`; `Vp` holds only gains above 0, already raised by `WithDifficulty`)
  - `public static class AutomaPlanner { public static AutomaTurnPlan PlanCardTurn(GaiaProjectGame game, DecisionCard action, DecisionCard support); }`

How it plans: work on `game.Clone()` (the input never changes); choose a step, `AutomaStepApplier.Apply` it to the clone, then the next, so a second step sees the first (Itars' second Power/Q.I.C. picks among the spaces still free). Card actions: `BuildMine` → `ChooseMine(support)`, else `ChooseUpgrade(support)`; `Upgrade` → `ChooseUpgrade(support)`; `PowerQic` → `ChoosePowerQic(support)`, a second time with the same support card when the faction's `Ongoing` is `XenosDoublePowerQic`; `ResearchHighest`/`ResearchRandom` → `ChooseResearch(support, highest)`; `FactionAction` → each `FactionStep` in order: `BuildMine` → `ChooseMine(support, step.Range, step.TieBreak)`, else `ChooseUpgrade(support)`; `UpgradeElseBuildMine` → `ChooseUpgrade(support)`, else `ChooseMine(support, step.Range)`; `FiraksUpgrade` → `ChooseUpgrade(support, UpgradeList.Firaks)`; `PowerQic` → once (never doubled); `ResearchRandom` → `ChooseResearch(support, false)`; `ResearchGaiaProject` → `ResearchOn(game, Gaiaformation)`; a step giving null is skipped. Ongoing abilities after every step, card or faction action: `GeodensFirstPlanetType` → a `BuildMineStep` on a type (Transdim as Gaia) the Automa had not colonized → `AutomaVp(OngoingVp, "Geodens ability")`; `HadschHallasTradingStation` → an `UpgradeStep` with `To == TradingStation` → `AutomaVp(3, "Hadsch Hallas ability")`; `FiraksResearchAfterResearchLab` → an `UpgradeStep` with `To == ResearchLab` is followed by `ChooseResearch(support, false)`. VP: a card action gains `action.Vp` (source `"card {n}"`) even when no step was found; a faction action gains the faction card's `Vp` (source `"faction action"`) instead. Every gain goes through `WithDifficulty` with the game's `Options.Automa.Difficulty`, each one separately.

- [ ] **Step 1: Write the failing tests** in `AutomaPlannerTests` (boards as in Task 5; `Card(n)` = `AutomaCards.Get(n)`):

```csharp
[Fact] public void ABuildWithNothingInRangeUpgradesInstead()
{   // Geodens, mine at (12,7), no planet: PlanCardTurn(game, Card(4), Card(2))
    Assert.Equal(new AutomaStep[] { new UpgradeStep(Hex(12, 7), BuildingType.Mine, BuildingType.TradingStation) }, plan.Steps);
    Assert.Equal(new[] { new AutomaVp(1, "card 4") }, plan.Vp);
}
[Fact] public void CardVpComeEvenWhenNothingHappens()  // every power and Q.I.C. space taken: PlanCardTurn(game, Card(12), Card(4)) → Steps empty, Vp [(3, "card 12")]
[Fact] public void CardSevenGivesNoVp()                // PlanCardTurn(game, Card(7), Card(1)) under Alptrauma → Vp empty
[Fact] public void AlptraumaRaisesEachGain()           // Geodens, Alptrauma, Desert at (10,7) never colonized: PlanCardTurn(game, Card(6), Card(4)) → Vp [(4, "card 6"), (3, "Geodens ability")]
[Fact] public void TerransResearchGaiaProjectThenMine() // Terrans (mine at (12,7) on Terra), Ice (10,7), Transdim (10,9): Card(9) with Card(4) → [ResearchStep(Gaiaformation, false), BuildMineStep(Hex(10,9))], Vp [(2, "faction action")]
[Fact] public void GeodensResearchRandomThenPowerQic() // Card(13) with Card(7) → [ResearchStep(Gaiaformation, false), PowerQicStep(PowerActionType.Gain7Credits, null)], Vp [(1, "faction action")]
[Fact] public void HadschHallasUpgradeOrBuild()        // Card(9) with Card(4); mine at (12,7): [UpgradeStep(.., Mine, TradingStation)], Vp [(1, "faction action"), (3, "Hadsch Hallas ability")]; only a PI at (12,7) and academies at (8,7) and (16,7), Oxide at (14,9): [BuildMineStep(Hex(14,9))], Vp [(1, "faction action")]
[Fact] public void XenosFactionActionIsNotDoubled()    // Xenos (mine at (12,7) on Desert), Desert at (10,7); Card(9) with Card(2): [BuildMineStep(Hex(10,7)), one PowerQicStep], Vp [(2, "faction action")]
[Fact] public void XenosCardPowerQicIsDoubled()        // Card(5) with Card(3): two PowerQicSteps, Gain2Ores then the third free space of the remaining nine; Vp [(1, "card 5")]
[Fact] public void ItarsTwoPowerQicWithOneSupportCard() // Card(9) with Card(3): [PowerQicStep(Gain2Ores, null), PowerQicStep(Gain7Credits, null)], Vp [(4, "faction action")]; with one space left: one step, Vp still [(4, ...)]
[Fact] public void TaklonsBuildNearestToThePersonThenPowerQic() // Taklons (mine at (12,7) on Swamp), Titanium at (10,7) and (14,7), person mine at (16,7), Card(9) with Card(3): [BuildMineStep(Hex(14,7)), PowerQicStep(Gain2Ores, null)], Vp [(2, "faction action")]
[Fact] public void FiraksOwnListThenResearchAfterALab() // Card(9) with Card(4) for Firaks with PI built and a mine at (12,7) → [UpgradeStep(Hex(12,7), Mine, TradingStation)], Vp [(2, "faction action")]; Card(1) with Card(4), PI and both academies built, a TS at (12,7) only → [UpgradeStep(Hex(12,7), TradingStation, ResearchLab), ResearchStep(ArtificialIntelligence, false)], Vp [(1, "card 1")]
[Fact] public void PlanningChangesNothing()            // GameDocumentSerializer.ToJson(game) before == after PlanCardTurn for each test board above
```

(The exact power space of `GeodensResearchRandomThenPowerQic` and `XenosCardPowerQicIsDoubled` follows from Task 5's numbered selection: card 7 = 4 right → index 3 = `Gain7Credits`; card 3 = 3 right → index 2 = `Gain2Ores`, then index 2 of the remaining nine = `Gain7Credits`. Write the values as constants in the test.)

- [ ] **Step 2: Run to see them fail**

Run: `dotnet test ./Backend/Test/Engine.Test/ --filter "FullyQualifiedName~Engine.Test.Logic.Automa.AutomaPlannerTests"`
Expected: build FAIL (`AutomaPlanner` does not exist).

- [ ] **Step 3: Implement `PlanCardTurn`** as described.

- [ ] **Step 4: Run the same command.** Expected: PASS.

- [ ] **Step 5: Commit**

```bash
git add Backend/Libraries/Engine/Logic/Automa/AutomaPlanner.cs Backend/Test/Engine.Test/Logic/Automa/AutomaPlannerTests.cs
git commit -m "feat(engine): plan one Automa card turn: faction actions, ongoing abilities and VP" -m "Co-Authored-By: Claude Fable 5.2 <noreply@anthropic.com>"
```

### Task 7: The Automa's actions, its setup and the loop

Spec: section 4 (the two actions, "The loop", "From the browser" engine side, "Failure"), section 7 (starting mines, starting booster); author's calls 11 and 13.

Follow the `api-contract` skill: both sides of the contract in this task's commit. (`ActionType` is mirrored in `Frontend/Web/src/lib/dto/enums.ts`; the two new `PlayerAction` subclasses are stored `$type` members of `games.state`.)

**Files:**
- Modify: `Backend/Libraries/Engine/Enums/ActionType.cs` (append `AutomaSetup`, `AutomaTurn`), `Frontend/Web/src/lib/dto/enums.ts` (`ActionType`: `AutomaSetup, AutomaTurn` appended after `AcceptOrDeclineLastStep`)
- Create: `Backend/Libraries/Engine/Model/Actions/AutomaSetupAction.cs`, `Backend/Libraries/Engine/Model/Actions/AutomaTurnAction.cs`
- Modify: `Backend/Libraries/Engine/Model/Actions/PlayerAction.cs` (two `[JsonDerivedType]` entries)
- Create: `Backend/Libraries/Engine/Logic/Automa/AutomaSetup.cs`, `Backend/Libraries/Engine/Logic/Automa/AutomaTurnException.cs`, `Backend/Libraries/Engine/Logic/ActionHandlers/Setup/AutomaSetupActionHandler.cs`
- Modify: `Backend/Libraries/Engine/Logic/ActionHandlers/Setup/PlaceInitialStructureActionHandler.cs` (`DetermineNextPlayer` becomes a public static)
- Modify: `Backend/Libraries/Engine/Logic/GameManager.cs` (`PlayAutoma` and its three call sites)
- Test: `Backend/Test/Engine.Test/Logic/Automa/AutomaSetupTests.cs`, `Backend/Test/Engine.Test/Logic/Automa/SoloSetupFlowTests.cs`

**Interfaces:**
- Consumes (Task 1): `AutomaSelection.Distance/Fewest/Directional`, `AutomaCards.Get` (`Direction`, `SetupBooster`). (Task 2) `AutomaState.SetupCards`, `PlayerInGame.IsAutoma/AutomaId`, `SoloStore` (`Manager`, `Solo`, `Stored`, `StoredJson`, `InitialState`, `Mutate`). (Task 4) `SoloGames`. Existing: `TerraformationUtils.GetRaceNativePlanetType(Race)`, `AcquireRoundBoosterEffect(RoundBoosterType booster, RoundBoosterType? previousBooster)`, `PassTurnToPlayerEffect`, `GotoSubphaseEffect(SetupSubPhase)`, `HexColonizedEffect`, `BuildingDeployedEffect`.
- Produces:
  - `ActionType.AutomaSetup` (`[AvailableInPhase(GamePhase.Setup)]`, `[Description("play the Automa's setup")]`, value 31) and `ActionType.AutomaTurn` (`[AvailableInPhase(GamePhase.Rounds)]`, `[Description("play the Automa's turn")]`, value 32), appended after `AcceptOrDeclineLastStep`
  - `public class AutomaSetupAction : PlayerAction` and `public class AutomaTurnAction : PlayerAction`, no payload; each has `[JsonIgnore] public string Summary { get; set; }` (set by its handler, never stored) and `ToString() => Summary ?? "plays its turn"`
  - `public static class AutomaSetup { Hex CentreHex(Map map); Hex ChooseStartingMine(GaiaProjectGame game); RoundBoosterType ChooseStartingBooster(GaiaProjectGame game); }`
  - `public static string PlaceInitialStructureActionHandler.DetermineNextPlayer(GaiaProjectGame game, PlayerInGame placingPlayer)` (same body; `_player` becomes the parameter)
  - `public class AutomaTurnException : Exception { public AutomaTurnException(GaiaProjectGame game, Exception inner); }` (message: `"The Automa's move failed in game {Id}: round {CurrentRound or 0}, cards drawn {Drawn}, action card {n or none}, support card {n or none}"`; with deck = `Decks[round - 1].Cards` of the current round and d = `Drawn`, the action card is `deck[d - 1]` and the support card `deck[d - 2]` when d ≥ 2, else none)
  - `GameManager`: `private GaiaProjectGame PlayAutoma(GaiaProjectGame game)`

`AutomaSetup` rules: `CentreHex` = the hex at `Row` 12, `Column` 7 (sector position (8, 5) of the two-player layout plus hex `Index` 9's offset (4, 2)). `ChooseStartingMine`: empty planets of the Automa's native type, `Fewest` `Distance` to `CentreHex`, then `Directional` with `AutomaCards.Get(SetupCards[k]).Direction` where k = the Automa's mines on the map (0, 1, 2); throws `InvalidOperationException` when there is none. `ChooseStartingBooster`: the untaken boosters of `AvailableRoundBooster` in array order, the one at position `AutomaCards.Get(SetupCards[3]).SetupBooster` (1 to 5).

`AutomaSetupActionHandler` (`ActionHandlerBase<AutomaSetupAction>`): `Validate`: the current player is the Automa and the sub-phase is `InitialPlacement` or `SelectRoundBoosters`. `InitialPlacement`: `HexColonizedEffect(hex.PlanetType, hex.SectorId)`, `BuildingDeployedEffect(Mine, hex.Id)` (no income effect, no satellite), then `DetermineNextPlayer(game, Player)` → `PassTurnToPlayerEffect(next, PlaceInitialStructure)`, or when null `PassTurnToPlayerEffect(last in turn order, SelectStartingRoundBooster)` + `GotoSubphaseEffect(SelectRoundBoosters)`, as `PlaceInitialStructureActionHandler` does; `Summary` = `"places a starting mine in sector {SectorNumber + 1}"`. `SelectRoundBoosters`: `AcquireRoundBoosterEffect(booster, null)`, then the hand-off of `SelectStartingRoundBoosterActionHandler` (the previous player in turn order picks, or `StartRoundsPhaseEffect` when the Automa is first); `Summary` = `"takes the round booster {Description}"`.

`PlayAutoma`: `while (game.Ended == null && game.ActivePlayer?.IsAutoma == true)` apply `new AutomaSetupAction` (phase `Setup`) or `new AutomaTurnAction` (phase `Rounds`) with `PlayerId = PlayerUsername = PlayerInGame.AutomaId` through the private `HandleAction(game, action)`; any exception becomes `AutomaTurnException(game, ex)`, logged with `_logger.LogError` (game id and cards in the message) and thrown; more than 200 actions in one call throws `AutomaTurnException` too. Call sites: the public `HandleAction(string, PlayerAction)` after the person's action and before the one `SaveGame` (an `AutomaTurnException` is not caught by the `InvalidActionException` catch, so nothing is saved and the route answers 500); `GetGameAtAction` after the replay and the `nextAction` hand-off, before `persist`; `CreateGame` after `_gameDataProvider.CreateGame(newGame)` (which writes the initial state), then `SaveGame` when the loop applied anything, and the returned game is the one after the loop. Never in the private per-action `HandleAction`.

- [ ] **Step 1: Write the failing unit tests** in `AutomaSetupTests`:

```csharp
[Fact] public void TheCentreHexIsIndexNineOfTheCentreSector()
{
    var centre = AutomaSetup.CentreHex(new MapService(2, MapShape.Standard2P).Map);
    Assert.Equal((9, 3), (centre.Index, centre.SectorNumber));
}
[Fact] public void StartingMineNearestTheCentre()      // SoloGames.Rounds(Race.Geodens, ...), no Automa building, Volcanic at (10,7) [1] and (16,7) [2] → (10,7)
[Fact] public void StartingMineTieUsesItsSetupCard()   // Volcanic at (10,7) and (14,7): SetupCards[0] = 4 (left) → (10,7); SetupCards[0] = 1 (right) → (14,7); with one Automa mine already placed, SetupCards[1] decides
[Fact] public void NoNativePlanetThrows()              // no Volcanic planet → InvalidOperationException
[Fact] public void StartingBoosterAtTheSetupPosition() // every booster untaken: SetupCards[3] = 5 → AvailableRoundBooster[4].Id; SetupCards[3] = 3 → AvailableRoundBooster[2].Id
```

- [ ] **Step 2: Write the failing flow tests** in `SoloSetupFlowTests` (`SoloStore`; the person's starting mine is the first empty hex of its native type in `Map.Hexes` order, its booster the first untaken one; after every request `Stored(id)` is read):

```csharp
[Fact] public async Task TheAutomaPlacesAfterThePersonsFirstMine()
{   // Solo(Race.Geodens, Automa); SelectRace Terrans; PlaceInitialStructure
    Assert.Equal(2, automa.State.Buildings.Mines);
    Assert.Equal(SoloStore.PersonId, game.ActivePlayerId);
    Assert.Equal(new[] { ActionType.AutomaSetup, ActionType.AutomaSetup }, game.Actions.TakeLast(2).Select(a => a.Type));
}
[Fact] public async Task TheAutomaPicksItsBoosterFirstThenThePersonThenRoundOne()
{   // ... second person mine: Automa.State.RoundBooster set, ActivePlayerId == PersonId, sub-phase SelectRoundBoosters;
    // person's booster: CurrentPhaseId == Rounds, CurrentRound == 1, CurrentPlayerId == PersonId
}
[Fact] public async Task AXenosAutomaPlacesThreeMines()  // Solo(Race.Xenos, ...): Mines == 3 before the boosters
[Fact] public async Task APersonPlayingIvitsLetsTheAutomaPlaceFirst() // SelectRace Ivits: after that request the Automa has 2 mines and the person must place its planetary institute
[Fact] public async Task APersonDealtIvitsAtCreation()   // Solo(null, Automa, RaceSelectionMode.Random), created again (at most 300 times) until the person's race is Ivits:
{   // the returned and stored game: Automa Mines == 2, ActivePlayerId == PersonId, two AutomaSetup actions;
    // InitialState(id): the Automa has 0 mines (rollback replays the two actions on it)
}
[Fact] public async Task RefusedPersonMovePlaysNoAutomaTurn() // the person's mine on a hex of another type: Handled false, StoredJson(id) unchanged
[Fact] public async Task AnAutomaFailureFailsTheWholeRequest()
{   // Solo(Race.Geodens, AutomaDifficulty.Automa); Mutate: every Volcanic hex's PlanetType set to null; the person (Ivits) selects its race
    var ex = await Assert.ThrowsAsync<AutomaTurnException>(() => store.Manager.HandleAction(id, selectIvits));
    Assert.Contains(id, ex.Message);
    Assert.Equal(before, store.StoredJson(id));
}
[Fact] public async Task APersonCannotPostTheAutomasAction() // HandleAction(id, new AutomaSetupAction { PlayerId = SoloStore.PersonId }) while the person is active → Handled false
```

- [ ] **Step 3: Run to see them fail**

Run: `dotnet test ./Backend/Test/Engine.Test/ --filter "FullyQualifiedName~Engine.Test.Logic.Automa.AutomaSetupTests|FullyQualifiedName~Engine.Test.Logic.Automa.SoloSetupFlowTests"`
Expected: build FAIL (`AutomaSetup`, `AutomaSetupAction`, `AutomaTurnException` do not exist).

- [ ] **Step 4: Implement** the enum values, the two action classes and their `[JsonDerivedType(typeof(...), nameof(...))]` entries, `AutomaSetup`, the handler, the static `DetermineNextPlayer`, `AutomaTurnException` and `PlayAutoma` with its three call sites, and the two values in the website's `ActionType` (read the two enums side by side: same names, same order). (No `AutomaTurnAction` handler yet: Task 8. These tests stop at round 1 with the person current.)

- [ ] **Step 5: Run** the same command → PASS; `dotnet test ./Backend/Test/Engine.Test/ --filter "FullyQualifiedName~StoredFormatGraphTests"` → PASS; `dotnet test ./Backend/Test/Server.Test/ --configuration Release --filter "FullyQualifiedName~ReplayTests"` → PASS, no recording or snapshot changed; `cd Frontend/Web && pnpm check` → 0 errors.

- [ ] **Step 6: Commit**

```bash
git add Backend/Libraries/Engine Backend/Test/Engine.Test/Logic/Automa Frontend/Web/src/lib/dto/enums.ts
git commit -m "feat(engine): the Automa places its starting mines and booster, played in a loop after each move" -m "Co-Authored-By: Claude Fable 5.2 <noreply@anthropic.com>"
```

### Task 8: Card turns and passing

Spec: section 4 ("How its turn ends", "Several steps in one turn", the pass never through `PassActionHandler`), section 5 ("VP"), section 6 (all), section 9 ("Log"); author's call 9.

**Files:**
- Create: `Backend/Libraries/Engine/Logic/Automa/AutomaDeck.cs`, `Backend/Libraries/Engine/Logic/ActionHandlers/Rounds/AutomaTurnActionHandler.cs`
- Modify: `Backend/Libraries/Engine/Logic/Entities/Effects/AcquireRoundBoosterEffect.cs` (solo: a returned booster moves to the end)
- Test: `Backend/Test/Engine.Test/Logic/Automa/AutomaDeckTests.cs`, `Backend/Test/Engine.Test/Logic/Automa/AutomaTurnTests.cs`

**Interfaces:**
- Consumes (Task 1): `AutomaCards.Get` (`PassX`, `PassBooster`), `AutomaRules.PassVp`, `AutomaRules.WithDifficulty`. (Task 2) `AutomaState` (`Decks`, `Drawn`). (Task 5) `AutomaStepApplier.Apply`, `BuildMineStep`, `UpgradeStep`. (Task 6) `AutomaPlanner.PlanCardTurn`, `AutomaTurnPlan`, `AutomaVp`. (Task 7) `AutomaTurnAction` (`Summary`), `ActionType.AutomaTurn`, `SoloStore`, `SoloGames`. Existing: `RawStateChangeEffect(Func<ActionContext, (GaiaProjectGame newState, string description)>)` (any number per action, applied in order on the new state), `PointsGain(int points, string source)`, `LogEffect(string message)`, `PlayerPassedEffect`, `PassTurnToPlayerEffect`, `NextTurnEffect`, `AutoPassAfterPendingDecisionsEffect`, `PendingDecisionEffect`, `PowerManagementUtils.GetChargePowerEffects(Hex, MapService, PlayerAction, GaiaProjectGame)`, `TurnOrderUtils.GetNextPlayer`.
- Produces:
  - `public sealed record AutomaDraw(int Drawn, int? ActionCard, int SupportCard, bool Passes);`
  - `public static class AutomaDeck { public static AutomaDraw Draw(AutomaState state, int round); public static RoundBoosterType PassBooster(GaiaProjectGame game, DecisionCard support); public static (int? Action, int? Support, int[] Discard, int CardsLeft) Shown(AutomaState state, int round); }`
  - `AutomaTurnActionHandler : ActionHandlerBase<AutomaTurnAction>`

`Draw` (deck = `Decks[round - 1].Cards`): `Drawn == 0` → `(2, deck[1], deck[0], false)`; `Drawn == deck.Count` → `(Drawn, null, deck[Drawn - 1], true)`; otherwise card = `deck[Drawn]`: when `Drawn >= deck.Count - 3` and the card has `PassX` → `(Drawn + 1, null, deck[Drawn - 1], true)`, else `(Drawn + 1, card, deck[Drawn - 1], false)`. `PassBooster`: the untaken boosters in array order, the one at `support.PassBooster` (1 to 3). `Shown` (for the view, Task 10): with `round` clamped to 1..6 and d = `Drawn`: `Action = d >= 2 ? deck[d - 1] : null`, `Support = d >= 2 ? deck[d - 2] : null`, `Discard = deck[0 .. max(0, d - 2))`, `CardsLeft = deck.Count - d`.

The handler: `Validate`: phase `Rounds`, the current player is the Automa, no pending decision. A card turn: one `RawStateChangeEffect` setting `Drawn`, one per plan step calling `AutomaStepApplier.Apply`, one `PointsGain(vp.Points, vp.Source)` per `AutomaVp`, `LogEffect`s for removed advanced tiles, the person's charge effects from `GetChargePowerEffects` on the hex of the plan's `BuildMineStep` or `UpgradeStep` (computed on the game before the turn), then the end: some `PendingDecisionEffect` among them → `AutoPassAfterPendingDecisionsEffect`; otherwise `PassTurnToPlayerEffect(TurnOrderUtils.GetNextPlayer(AutomaId, game, true))` (the Automa itself when the person has passed). Never both. `Summary` = `"plays card {action} with support card {support}: {plan.Summary}"`. A pass: `PointsGain(WithDifficulty(PassVp(tile of the round, round)), "round scoring tile")` when above 0; in rounds 1 to 5 `AcquireRoundBoosterEffect(PassBooster(game, support), the Automa's booster)` and a `LogEffect("takes the round booster ...")`; a `RawStateChangeEffect` setting `Drawn = 0`; `PlayerPassedEffect`; then, as `PassActionHandler`: the person has not passed → `PassTurnToPlayerEffect(person)`, else in rounds 1 to 5 `NextTurnEffect`. `Summary` = `"passes (card {n} carries the pass mark)"` or `"passes (no card left)"`. Nothing of `PointUtils.GetPointsUponPassing` applies.

`AcquireRoundBoosterEffect.ApplyTo`: when `game.Options?.Automa != null` and `PreviousBooster` has a value, the returned tile moves to the end of `AvailableRoundBooster` (both the person's pass and the Automa's). Games between people unchanged.

- [ ] **Step 1: Write the failing deck tests** in `AutomaDeckTests` (`State(drawn: d)` = a new `AutomaState` whose `Decks[0].Cards` is `[4, 8, 1, 2, 7, 5, 13]`, five more `AutomaRoundDeck`s with any cards, and `Drawn = d`):

```csharp
[Fact] public void TheFirstTurnDrawsTwo()          => Assert.Equal(new AutomaDraw(2, 8, 4, false), AutomaDeck.Draw(State(drawn: 0), 1));
[Fact] public void ALaterTurnDrawsOne()            => Assert.Equal(new AutomaDraw(3, 1, 8, false), AutomaDeck.Draw(State(drawn: 2), 1)); // card 1 has the X but is not in the bottom three
[Fact] public void ABottomCardWithoutTheMarkIsPlayed() => Assert.Equal(new AutomaDraw(5, 7, 2, false), AutomaDeck.Draw(State(drawn: 4), 1));
[Fact] public void ABottomCardWithTheMarkPasses()  => Assert.Equal(new AutomaDraw(6, null, 7, true), AutomaDeck.Draw(State(drawn: 5), 1));
[Fact] public void AnEmptyDeckPasses()             => Assert.Equal(new AutomaDraw(7, null, 13, true), AutomaDeck.Draw(State(drawn: 7), 1));
[Fact] public void ThePanelShowsTheLastTwoCards()  => // Shown(State(drawn: 4), 1) is (2, 1, [4, 8], 3); Shown(State(drawn: 0), 1) is (null, null, [], 7)
```

- [ ] **Step 2: Write the failing turn tests** in `AutomaTurnTests` (hand-made games: `SoloGames.Rounds`, the Automa made current with `MustTakeMainAction()` and the person's `TurnPassed()`; the action `new AutomaTurnAction { Id = 1, PlayerId = PlayerInGame.AutomaId }` handled by `new AutomaTurnActionHandler().Handle` and applied by `new ActionEffectsApplier().ApplyActionEffects`):

```csharp
[Fact] public void ACardTurnBuildsAndScores()
{   // Geodens, mine at (12,7), Terra at (10,9); Deck(1, 4, 8, ...): card 8 (Build a mine, 3 VP) with support 4 (range 2)
    Assert.Equal(2, automa.State.Buildings.Mines);
    Assert.Equal(13 + 2, automa.State.Points);      // 10 + 3 card VP + 2 Geodens first Terra
    Assert.Equal(2, automa.Automa.Drawn);
    Assert.StartsWith("plays card 8 with support card 4: ", newState.GameLogs.Last(l => l.ActionId == 1).Message);
    Assert.Equal(SoloGames.PersonId, newState.CurrentPlayerId);
}
[Fact] public void BuildingNextToThePersonWaitsForTheirAnswer()
{   // Geodens mine at (12,7); the person's trading station at (10,9) (distance 2; the person is offered the power value of its OWN nearest building, so a mine would give a free 1 power and no decision) with power in bowl 1; Deck(1, 4, 1): card 1 upgrades (12,7) to a trading station
    Assert.Equal(SoloGames.PersonId, newState.ActivePlayerId);
    Assert.Equal(PlayerInGame.AutomaId, newState.CurrentPlayerId);
    Assert.True(automa.Actions.AutoPassAfterPendingDecisions);
    // then the person's ChargePowerAction { Accepted = true } (handler + applier): CurrentPlayerId == PersonId, no pending decision
}
[Fact] public void AfterThePersonPassedTheAutomaKeepsPlaying() // person HasPassed: after a card turn CurrentPlayerId == AutomaId
[Fact] public void PassingOnAnEmptyDeck()
{   // round 1 (tile PointsPerTerraformingStep2), Drawn == deck count, previous action card = support
    Assert.Equal(10 + 4, automa.State.Points);
    Assert.True(automa.HasPassed);
    Assert.Equal(1, automa.State.NextRoundTurnOrder);
    Assert.Equal(0, automa.Automa.Drawn);
    Assert.Equal(oldBooster, newState.BoardState.RoundBoosters.AvailableRoundBooster.Last().Id);
    Assert.Equal(expectedBooster, automa.State.RoundBooster.Id);   // the support card's PassBooster-th untaken booster before the pass
    Assert.Equal(SoloGames.PersonId, newState.CurrentPlayerId);
}
[Fact] public void PassingOnABottomCardWithTheMark()   // Deck(1, 4, 8, 1, 2, 7, 5, 13), Drawn 5: passes, Points + 4, no card VP for card 5
[Fact] public void AlptraumaPassVpAreOneMore()         // Alptrauma, round 1: Points + 5
[Fact] public void RoundSixPassTakesNoBooster()        // round 6 (tile PointsPerGaiaPlanet3): Points + 2, RoundBooster unchanged, booster row order unchanged
[Fact] public void TwoPowerStepsInOneTurnDoNotThrow()  // Itars, Deck(1, 3, 9): two power spaces unavailable after the turn, Points + 4
[Fact] public void APersonsReturnedBoosterGoesToTheEndInASoloGame() // PassActionHandler for the person (round 1, untaken booster): their old booster is AvailableRoundBooster.Last()
[Fact] public void BoosterOrderIsUnchangedBetweenPeople()          // new TestGameDataProvider().GetGame("ROUNDS_GAME"), Player1 passes: order of AvailableRoundBooster ids unchanged
[Fact] public async Task ThePersonsPassPlaysTheAutomaToTheEndOfTheRound() // SoloStore through setup (as Task 7's flow), the person passes at once in round 1: after that one request CurrentRound == 2 and CurrentPlayerId == PersonId (first to pass, first to play); the Automa's AutomaTurn actions are stored between the two
```

- [ ] **Step 3: Run to see them fail**

Run: `dotnet test ./Backend/Test/Engine.Test/ --filter "FullyQualifiedName~Engine.Test.Logic.Automa.AutomaDeckTests|FullyQualifiedName~Engine.Test.Logic.Automa.AutomaTurnTests"`
Expected: build FAIL (`AutomaDeck`, `AutomaTurnActionHandler` do not exist).

- [ ] **Step 4: Implement** `AutomaDeck`, the handler and the booster-row rule as described.

- [ ] **Step 5: Run** the same command → PASS; `dotnet test ./Backend/Test/Server.Test/ --configuration Release --filter "FullyQualifiedName~ReplayTests"` → PASS, no recording or snapshot changed.

- [ ] **Step 6: Commit**

```bash
git add Backend/Libraries/Engine Backend/Test/Engine.Test/Logic/Automa
git commit -m "feat(engine): the Automa's card turns and passes" -m "Co-Authored-By: Claude Fable 5.2 <noreply@anthropic.com>"
```

### Task 9: Whole solo games and replay

Spec: section 11 ("Whole solo games", "Replay"), section 4 ("The loop"), the Anti-goals.

**Files:**
- Create (test helper): `Backend/Test/Engine.Test/Logic/Automa/ScriptedPerson.cs`
- Test: `Backend/Test/Engine.Test/Logic/Automa/SoloGameTests.cs`, `Backend/Test/Engine.Test/Logic/Automa/SoloReplayTests.cs`

**Interfaces:**
- Consumes (Task 2): `SoloStore` (`Manager`, `Solo`, `Stored`, `StoredJson`, `Mutate`, `PersonId`), `AutomaFactions.All`. (Task 7) `ActionType.AutomaSetup/AutomaTurn`. Existing: `GameManager.HandleAction(string, PlayerAction) : Task<HandleActionResult>`, `GameManager.GetGameAtAction(string id, int actionId, bool persist = false)`, `MapService.GetHexesColonizableBy(PlayerInGame)`, `GameDocumentSerializer.ToJson`.
- Produces: `ScriptedPerson` (namespace `Engine.Test.Logic.Automa`): `public ScriptedPerson(SoloStore store, string gameId, Race race, bool buildNextToTheAutoma = false)`; `Task<GaiaProjectGame> PlayToTheEnd(int maxRequests = 400)`; `Task<GaiaProjectGame> PlayUntil(Func<GaiaProjectGame, bool> stop)`; `IReadOnlyList<(PlayerAction Sent, GaiaProjectGame After)> Requests`. Each request is `HandleAction` with one action; after each it checks the invariants below and fails the test on a broken one.

The scripted person: SelectRace → its `race`; PlaceInitialStructure → the first empty hex of its native type in `Map.Hexes` order (the Ivits' institute the same way); SelectStartingRoundBooster and Pass → the first untaken booster (no booster in round 6); ChargePower → accept; TaklonsLeech → accept, charge first; SortIncomes → `SortedIncomes = [0 .. PowerIncomes.Count + PowerTokenIncomes.Count)` (an Ivits institute gives both); any other decision → fail the test naming it (the races used never meet one). Its main action: with `buildNextToTheAutoma`, a `ColonizePlanetAction { AndPass = true }` on the first hex of `GetHexesColonizableBy(person)` with `requiredQics == 0` at `Distance` ≤ 2 of an Automa building; when none or the move is refused (`Handled == false`), `Pass`. Without it, always `Pass`.

Invariants after every request (spec Anti-goals and section 11): no exception; `game.Ended != null || !game.ActivePlayer.IsAutoma`; the Automa's credits, ores, knowledge, Q.I.C., bowls 1 to 3 and Gaia area are 0, its tiles, federations and federation tokens are empty; the Automa never has `PendingDecision`; no log line or sub-line of the Automa contains `"leftover resources"`; no log line or sub-line of the Automa without an `ActionId` comes before the `"Final Scoring"` system line (proves Task 4's income guard: an unguarded income logs the Automa's zero gains with no action id; the final scoring's own lines for the Automa come after it).

- [ ] **Step 1: Write `ScriptedPerson`.**

- [ ] **Step 2: Write the tests.** `SoloGameTests`:

```csharp
[Theory]
[InlineData(Race.Terrans, AutomaDifficulty.Automalein, Race.Geodens)] [InlineData(Race.Geodens, AutomaDifficulty.Automa, Race.Terrans)]
[InlineData(Race.HadschHallas, AutomaDifficulty.Automaechtig, Race.Gleens)] [InlineData(Race.Xenos, AutomaDifficulty.Ultoma, Race.Ambas)]
[InlineData(Race.Itars, AutomaDifficulty.Alptrauma, Race.Bescods)] [InlineData(Race.Taklons, AutomaDifficulty.Automa, Race.Lantids)]
[InlineData(Race.Firaks, AutomaDifficulty.Ultoma, Race.HadschHallas)]
public async Task EachFactionPlaysAWholeGame(Race automa, AutomaDifficulty difficulty, Race person)
{
    var game = await new ScriptedPerson(store, id, person).PlayToTheEnd();
    Assert.NotNull(game.Ended);
    Assert.Equal(6, game.Rounds.CurrentRound);
    Assert.All(game.Players, p => Assert.NotNull(p.Placement));
    Assert.Contains(game.GameLogs, l => l.Message == "Final Scoring");
}
[Fact] public async Task ThePersonBuildsNextToTheAutoma()  // Solo(Race.Taklons, Automa), person Itars (white; Itars decide even on 1 power, other races with only mines get it free), buildNextToTheAutoma: ends; at least one person ColonizePlanet was handled and at least one ChargePower answered
[Fact] public async Task APersonPlayingIvits()             // Solo(Race.Geodens, Automa), person Ivits: ends
[Fact] public async Task ALeechAfterAnAutomaBuildPlaysNoSecondAutomaTurn()
{   // Solo(Race.Geodens, Automa), person Taklons, played by ScriptedPerson.PlayUntil(g => g.CurrentPhaseId == GamePhase.Rounds) (round 1, the person current).
    // Then Mutate: the person gets a planetary institute (hex building + Buildings.PlanetaryInstitute) at distance 2 of an empty planet E that is
    // within 2 of an Automa mine, and E is the only empty planet within 2 of any Automa planet (null the types of the others); bowls (0, 0, 5) with
    // the brainstone in bowl 3 (so a TaklonsLeechDecision, not a ChargePowerDecision); an empty Swamp planet F the person reaches with no Q.I.C.,
    // credits >= 2 and ores >= 1; the Automa's Decks[0].Cards start with 4, 8 (support 4: range 2; action 8: Build a mine) and Drawn = 0.
    // Request 1 (sent with store.Manager.HandleAction, not the script): ColonizePlanetAction { TargetHexId = F, AndPass = true }, which ends the
    // person's turn without passing the round: exactly one AutomaTurn is stored (the mine on E) and ActivePlayerId == PersonId on a TaklonsLeechDecision.
    // Request 2: TaklonsLeechAction { Accepted = true, ChargeFirstThenToken = true }: no AutomaTurn is stored and CurrentPlayerId == PersonId
    // (GetNextPlayer from the Automa reaches the person, who has not passed the round).
}
[Fact] public async Task ItarsAndXenosTakeTwoStepsOfOneKind() // Mutate the Automa's Decks[0].Cards (Drawn = 0) at the start of round 1: Itars [5, 9, ...] (faction action: two power spaces), Xenos [3, 5, ...] (card 5 doubled): no exception, two more power spaces unavailable after that turn
```

`SoloReplayTests`:

```csharp
[Fact] public async Task RollbackGivesTheStateItHadThere()
{   // a Geodens Automa game played by a building person until round 3 begins; for every request k whose next stored action is not a PassTurn
    // or a Conversions: Normalized(await Manager.GetGameAtAction(id, lastActionIdOf(k))) == Normalized(Requests[k].After)
}
[Fact] public async Task PlayingOnFromARollbackGivesTheSameAutomaTurns()
{   // the same game; at three earlier requests: GetGameAtAction(id, lastActionIdOf(k), persist: true), then send the person's later actions again
    // (fresh copies, Id 0): every Automa action that follows has the same Type and the final Normalized state equals the first run's
}
[Fact] public async Task RollbackToAnAutomaActionEndsOnThePersonsTurn()
{   // rollback to the id of an AutomaTurn action followed by more Automa actions: ActivePlayer is the person, and the state equals
    // the one after the last Automa action of that run
}
```

`Normalized(game)` = `GameDocumentSerializer.ToJson` after removing the `GameLogs` entries before the first entry that has an `ActionId`, and setting every remaining `GameLog.Timestamp` (and those of `SubLogs`) to `default`. The removal is for an existing difference that has nothing to do with the Automa: `CreateGame` logs the setup sub-phase, but `InitialGaiaProjectGameState` keeps no logs, so a game rebuilt by `GetGameAtAction` never has that first line. If a comparison fails on a member the Automa never touches, stop: that is a shared fault (spec section 8 rule), to be reported, not worked around.

- [ ] **Step 3: Run**

Run: `dotnet test ./Backend/Test/Engine.Test/ --filter "FullyQualifiedName~Engine.Test.Logic.Automa.SoloGameTests|FullyQualifiedName~Engine.Test.Logic.Automa.SoloReplayTests"`
Expected: PASS. A failure here is a fault in Tasks 2 to 8: fix it in the task's code (with a test in that task's test file when it is a rule), never by loosening an invariant.

- [ ] **Step 4: Commit**

```bash
git add Backend/Test/Engine.Test/Logic/Automa Backend/Libraries/Engine
git commit -m "test(engine): whole solo games for the seven Automa factions, rollback and replay" -m "Co-Authored-By: Claude Fable 5.2 <noreply@anthropic.com>"
```

### Task 10: Server views and the contract with the website

Spec: section 9 (all), section 8 (`GameViews.LoadUsers` / `PlayerInfo`, `ActivePlayerResolver`), section 4 ("From the browser"), section 11 ("Server").

Follow the `api-contract` skill: both sides of the contract in this task's commit.

**Files:**
- Create: `Backend/Libraries/ViewModels/Players/AutomaViewModel.cs` (`AutomaViewModel`, `AutomaCardViewModel`)
- Modify: `Backend/Libraries/ViewModels/Players/PlayerInGameViewModel.cs` (`Automa`)
- Modify: `Backend/Server/Games/Views/PlayerViews.cs` (`PlayerInGame`; the card texts; `PlanetaryInstituteActionSpace`, `RightAcademyActionSpace`, `RaceActionSpace` give null for the Automa)
- Modify: `Backend/Server/Games/Views/BoardViews.cs` (`Building`: the Automa's buildings get `Username = "Automa"`, not a profile lookup that gives null)
- Modify: `Backend/Server/Games/Views/GameInfoViews.cs` (`LoadUsers`, `PlayerInfo`)
- Modify: `Backend/Server/Games/Views/ActivePlayerResolver.cs` (`Resolve`)
- Modify: `Backend/Server/Games/ActionReader.cs` (`IsPlayedByTheServer`), `Backend/Server/Games/GameCommandsEndpoints.cs` (`Action`)
- Modify: `Frontend/Web/src/lib/dto/interfaces.ts` (`AutomaCardDto`, `AutomaDto`, `PlayerInGameDto.automa`, `PlayerInfoDto.avatarUrl`, `AUTOMA_PLAYER_ID`)
- Test: `Backend/Test/Server.Test/AutomaTests.cs`

**Interfaces:**
- Consumes (Task 1): `AutomaCards.Get(int)` and `DecisionCard` (`Action`, `Vp`, `Range`, `Direction`, `Count`, `CountDirection`), `AutomaAction`, `AutomaDirection`, `AutomaFactions.Get(Race).Vp`. (Task 2) `PlayerInGame.AutomaId`, `IsAutoma`, `Automa` (`AutomaState`, `AutomaRoundDeck.Cards`), `GameOptions.Automa` (`Difficulty`); website `AutomaDifficulty` (enums.ts). (Task 7) `ActionType.AutomaSetup` (31), `ActionType.AutomaTurn` (32), already mirrored in enums.ts. (Task 8) `AutomaDeck.Shown(AutomaState state, int round) : (int? Action, int? Support, int[] Discard, int CardsLeft)`. Server.Test: `SnapshotServer(InMemoryGameData, InMemoryUserData)` with `Send(HttpMethod, string path, string? asUser, object? body = null)` and `GameData`; `Recording.Load("opening-2p")` (`Players`, `Created`); `new InMemoryUserData((JArray)recording.Created["players"]!)`; `JsonContract.Parse(string)`.
- Produces:
  - `public class AutomaCardViewModel { public int Number { get; set; } public string Text { get; set; } }` and `public class AutomaViewModel { public AutomaDifficulty Difficulty { get; set; } public int CardsLeft { get; set; } public List<int> Discard { get; set; } public AutomaCardViewModel ActionCard { get; set; } public AutomaCardViewModel SupportCard { get; set; } }` (the two cards are written as null when there is none)
  - `PlayerInGameViewModel`: `[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public AutomaViewModel Automa { get; set; }`, filled only for the Automa's seat from `AutomaDeck.Shown(player.Automa, round)` and `game.Options.Automa.Difficulty`, where `round` = `game.Rounds?.CurrentRound ?? 1`, plus 1 when the Automa has passed and the round is below 6 (after its pass the panel shows the next round's deck); never the decks or the setup cards
  - The card texts, composed in `PlayerViews.cs` from `AutomaCards.Get(number)`: action card `"{words} · {Vp} VP"` with words `Upgrade`, `Build a mine`, `Power/Q.I.C.`, `Research highest`, `Research random`, and for the two faction-action cards `"Faction action · {AutomaFactions.Get(automa.RaceId).Vp} VP"`; support card `"range {Range} · dir {left|right} · {Count} {left|right}"` (e.g. card 8 as action: `"Build a mine · 3 VP"`; card 4 as support: `"range 2 · dir left · 4 left"`)
  - `ActionReader.IsPlayedByTheServer(JsonElement action) : bool` (the `Type` is `AutomaSetup` or `AutomaTurn`); the `Action` endpoint checks it before `Read` and answers `TypedResults.Text("The Automa's moves are played by the server.", statusCode: StatusCodes.Status400BadRequest)`
  - `LoadUsers` never looks up `PlayerInGame.AutomaId`; `PlayerInfo` gives the Automa `Id = "Automa"`, `Username = "Automa"`, `AvatarUrl = null`, race, colour, points, active and placement as for anyone, without a profile
  - `ActivePlayerResolver.Resolve`: when the current player `IsAutoma` (and no decision is pending) → `new ActivePlayerInfoViewModel { Id, Username, RaceId, Reason = "Automa is playing", AvailableActions = [] }`
  - Website (`Frontend/Web/src/lib/dto/interfaces.ts`): `export interface AutomaCardDto { number: number; text: string; }`; `export interface AutomaDto { difficulty: AutomaDifficulty; cardsLeft: number; discard: number[]; actionCard: AutomaCardDto | null; supportCard: AutomaCardDto | null; }`; `PlayerInGameDto.automa?: AutomaDto`; `PlayerInfoDto.avatarUrl: string | null`; `export const AUTOMA_PLAYER_ID = 'Automa';` (in `interfaces.ts`, mirroring `PlayerInGame.AutomaId`)

- [ ] **Step 1: Write the failing tests** in `AutomaTests` (namespace `Server.Test`; storage `new InMemoryGameData()` and the users of `opening-2p`; the creator is `recording.Players[0]`; a solo game is created with the body `{"playerIds":[],"options":{"gameName":"solo","factionSelectionMode":1,"turnOrderSelectionMode":0,"auction":false,"rotateSectorsInSetup":false,"mapShape":2,"startingVPs":10,"automa":{"faction":3,"difficulty":3}}}`, i.e. Taklons, Ultoma):

```csharp
[Theory] [InlineData(31)] [InlineData(32)]
public async Task APostedAutomaActionIsABadRequest(int type)
    => Assert.Equal(HttpStatusCode.BadRequest, (await server.Send(HttpMethod.Post, $"api/GaiaProject/Action/{gameId}", creator, $$"""{"Type":{{type}}}""")).StatusCode);
[Fact] public async Task NoOtherPlayerAndNoAutomaIsStillRefused()   // {"playerIds":[],"options":{"gameName":"x"}} → 500
[Fact] public async Task ASoloGameIsCreatedAndShowsTheAutomasSeat()
{   // POST CreateGame → 200 with id and slug; GET Game/{id} as the creator → 200
    var automa = players.Single(p => (string)p["id"] == "Automa");
    Assert.Equal(new[] { "actionCard", "cardsLeft", "difficulty", "discard", "supportCard" }, ((JObject)automa["automa"]).Properties().Select(p => p.Name).OrderBy(n => n));
    Assert.Equal((3, 9), ((int)automa["automa"]["difficulty"], (int)automa["automa"]["cardsLeft"]));
    Assert.Null(players.Single(p => (string)p["id"] == creator)["automa"]);      // the key is absent, not null
    Assert.DoesNotContain("decks", body, StringComparison.OrdinalIgnoreCase);
    Assert.DoesNotContain("setupCards", body, StringComparison.OrdinalIgnoreCase);
}
[Fact] public async Task SoloGameIsViewableByEveryone()       // Game/{id} anonymous and as a stranger, GameBySlug/{slug}, AllGames?kind=active, UserGames?kind=active as the creator: all 200; the lists' Automa entry has "avatarUrl": null
[Fact] public async Task ThePersonPlaysOnThroughTheRoute()    // POST Action {"Type":1,"Race":1} (SelectRace Terrans) → handled true; GET Game/{id}: activePlayer.id == creator
[Fact] public async Task TheResolverOffersTheAutomaNothing()  // a stored solo game whose Automa is made current: new ActivePlayerResolver().Resolve(game, creator) → Id "Automa", AvailableActions empty
[Fact] public async Task TheAutomasCardsAndBuildingsAreShown()
{   // the created solo game read from server.GameData, changed by hand and stored back with server.GameData.SaveGame: the Automa's
    // Decks[0].Cards = [4, 8, then the rest of that deck], Drawn = 2, and an Automa mine (Building.Factory.Create) on an empty Swamp hex; GET Game/{id}:
    Assert.Equal((8, "Build a mine · 3 VP"), ((int)automa["automa"]["actionCard"]["number"], (string)automa["automa"]["actionCard"]["text"]));
    Assert.Equal((4, "range 2 · dir left · 4 left"), ((int)automa["automa"]["supportCard"]["number"], (string)automa["automa"]["supportCard"]["text"]));
    Assert.Empty((JArray)automa["automa"]["discard"]);
    // the map hex of that mine: building.username == "Automa"
}
```

- [ ] **Step 2: Run to see them fail**

Run: `dotnet test ./Backend/Test/Server.Test/ --configuration Release --filter "FullyQualifiedName~Server.Test.AutomaTests"`
Expected: FAIL (a 500 instead of 400; no `automa` key; `PlayerInfo` throws "has no profile"; the Automa's building has a null username).

- [ ] **Step 3: Implement the backend side** as listed.

- [ ] **Step 4: Implement the website side** (`interfaces.ts`) and read the two sides next to each other: names in camelCase, `automa` optional on both, each card `{ number, text } | null`. Fix the type errors `avatarUrl: string | null` causes (`PlayerChip.svelte` already falls back to `DEFAULT_AVATAR`).

- [ ] **Step 5: Verify**

Run: `dotnet test ./Backend/Test/Server.Test/ --configuration Release` → PASS in full, and `git status --short Backend/Test/Server.Test` lists only `AutomaTests.cs` (recordings and snapshots untouched: the new key is never written for people). `cd Frontend/Web && pnpm check` → 0 errors.

- [ ] **Step 6: Commit**

```bash
git add Backend/Libraries/ViewModels Backend/Server/Games Backend/Test/Server.Test/AutomaTests.cs Frontend/Web/src/lib/dto
git commit -m "feat: the Automa's seat in the game views, and the website's DTOs for it" -m "Co-Authored-By: Claude Fable 5.2 <noreply@anthropic.com>"
```

### Task 11: Website: the new-game page

Spec: section 10 ("New game page"), section 9 ("Request").

Follow the `api-contract` skill: both sides of the contract in this task's commit. (The CreateGame request body built in `lib/remote` changes; its C# side, `GameOptions.Automa` and the empty player list, landed in Task 2.)

**Files:**
- Modify: `Frontend/Web/src/lib/remote/games.remote.ts` (`createGame`)
- Modify: `Frontend/Web/src/routes/new-game/+page.svelte`

**Interfaces:**
- Consumes (Task 2): `AutomaDifficulty` (`#lib/dto/enums.js`), `AutomaOptionsDto`, `GameOptions.automa` (`#lib/dto/interfaces.js`); existing `Race`, `MapShape`, `CreateGameCommand`. Engine side (Task 2): `CreateGame` accepts `playerIds: []` with `options.automa`.
- Produces: `createGame`'s input gains `automa: AutomaOptionsDto | null`; with `automa` set it sends `playerIds: []`, `options.automa`, `options.mapShape = MapShape.Standard2P`, `auction: false`; without it, exactly today's body.

- [ ] **Step 1: The schema.** In `createGame`: `automa: v.nullable(v.object({ faction: v.nullable(v.enum(Race)), difficulty: v.enum(AutomaDifficulty) }))`; `playerIds` keeps `v.maxLength(3)` and loses `v.minLength(1)`; the object gets `v.check(({ automa, playerIds }) => automa !== null || playerIds.length >= 1, 'Add at least 1 player.')` (forwarded to `playerIds`) and `v.check(({ automa, playerIds }) => automa === null || playerIds.length === 0, 'The Automa only plays solo games.')`.

- [ ] **Step 2: The page.** A switch "Play solo against the Automa" at the top of panel 1 (an `OptionCard` pair or a checkbox styled like the page's controls). On: the player search, the invited seats, the empty seats and the "Auction" balancing card are hidden (a chosen auction falls back to "None"); a seat shows "Automa" with the cog icon (Task 12 adds it to `ShellIcon`; until then any existing icon); two choices appear, as `OptionCard` radio groups: faction — "Random" (null, preselected), then Terrans, Geodens, Hadsch Hallas, Xenos, Itars, Taklons, Firaks; difficulty — Automalein "easier: one card fewer, starts at 0 VP", Automa "standard" (preselected), Automaechtig "one more card", Ultoma "two more cards", Alptrauma "two more cards and +1 VP on every gain". `canStart` = not creating, starting VPs valid, and solo on or one invited player. The summary shows "Players: you and the Automa" and the faction and difficulty when solo. `start()` sends `automa: solo ? { faction, difficulty } : null` and `playerIds: solo ? [] : ...`.

- [ ] **Step 3: Verify.** `cd Frontend/Web && pnpm check` → 0 errors and 0 warnings beyond those already reported on `HEAD~`.

- [ ] **Step 4: Commit**

```bash
git add Frontend/Web/src/lib/remote/games.remote.ts Frontend/Web/src/routes/new-game/+page.svelte
git commit -m "feat(web): create a solo game against the Automa" -m "Co-Authored-By: Claude Fable 5.2 <noreply@anthropic.com>"
```

### Task 12: Website: the Automa in the game page and the lists

Spec: section 10 ("Game page", "Game lists", the last two bullets), section 9 ("Log", "Recognising the seat elsewhere"); author's call 16.

**Files:**
- Create: `Frontend/Web/src/lib/game-page/game-board/players/AutomaPlayerBox.svelte`
- Modify: `Frontend/Web/src/lib/game-page/game-board/players/PlayerBox.svelte`, `Frontend/Web/src/lib/game-page/desktop/DesktopView.svelte` (`showPlayerArea`), `Frontend/Web/src/lib/game-page/mobile/PlayerBoxOrArea.svelte` (`toggle`), `Frontend/Web/src/lib/components/games/PlayerChip.svelte`, `Frontend/Web/src/lib/components/ShellIcon.svelte` (a `cog` path), `README.md` (line 11)

**Interfaces:**
- Consumes (Task 10): `AutomaDto` (`actionCard`/`supportCard`: `AutomaCardDto | null` = `{ number, text }`, the text composed by the server), `PlayerInGameDto.automa`, `AUTOMA_PLAYER_ID`; (Task 2) `AutomaDifficulty`; existing `RoundBooster.svelte` (`booster`, `withPlayerInfo`), `getRaceColors`, `getRaceName` (`#lib/utils/race-utils.js`), `ShellIcon` (`name`).
- Produces: `AutomaPlayerBox.svelte` with props `{ player: PlayerInGameDto }`. The website holds no copy of the card table.

- [ ] **Step 1: The panel.** `PlayerBox` renders `AutomaPlayerBox` when `player.automa` is set, in place of the resources box. Layout as the spec's sketch: header "Automa · {faction} · {difficulty name}" on the faction colour with the VP on the right; "Booster:" the `RoundBooster` tile when `state.roundBooster` is set, "Cards left: {cardsLeft}"; "Action: {actionCard.number}  {actionCard.text}" when `actionCard` is set; "Support: {supportCard.number}  {supportCard.text}" when `supportCard` is set (the server's text printed as it comes); "Discard: {numbers joined by ', '}" when not empty; a passed Automa gets the same dimmed look as a passed player.

- [ ] **Step 2: No faction board.** In `DesktopView` a click on the Automa's box does not open a `PlayerArea`; in `PlayerBoxOrArea` the toggle does nothing for the Automa (`player.id === AUTOMA_PLAYER_ID`).

- [ ] **Step 3: Lists.** `PlayerChip` shows the cog icon in the portrait circle for `player.id === AUTOMA_PLAYER_ID` (the faction ring stays). Add `cog` to `ShellIcon`'s paths.

- [ ] **Step 4: README.** Line 11 becomes "It is possible to play with 2 to 4 people, or alone against the Automa."

- [ ] **Step 5: Verify.** `cd Frontend/Web && pnpm check` → 0 errors. Then, with `local-dev` running, create a solo game, place the starting mines and play into round 2: the panel shows the cards, the log shows "plays card ... with support card ...", the Automa's structures and markers appear in its colour. (Or say in the report that this was not done.)

- [ ] **Step 6: Commit**

```bash
git add Frontend/Web/src README.md
git commit -m "feat(web): the Automa's panel, its seat in the lists, and the README" -m "Co-Authored-By: Claude Fable 5.2 <noreply@anthropic.com>"
```

### Task 13: Run the `local-ci` skill on the sides the diff selects

Spec: section 11 ("Games between people", "Stored format", "Running site").

- [ ] **Step 1:** Run the `local-ci` skill with the base `main` (`git diff --name-only main...HEAD` selects backend and frontend). When it reports the local Supabase down, start the stack as the `local-dev` skill says and rerun from the failed step. Report its table verbatim.
- [ ] **Step 2:** Confirm `git diff --name-only main...HEAD -- Backend/Test/Server.Test/Recordings Backend/Test/Server.Test/Snapshots` prints nothing.

---

## Open points noticed while planning

1. **Where `CreateGame` runs the loop.** Spec section 4 says "at the end of `CreateGame` before the game is stored". The store's `CreateGame` writes the initial state from the game it is given, and rollback replays the stored actions on that initial state: an Automa move made before storing would be in both and be played twice. The plan stores first (initial state = before any Automa move), then runs the loop, then saves once more when the loop applied anything (Task 7).
2. **"The next unused `SetupCards` entry".** Read as: the Automa's k-th starting mine (k = 0, 1, 2) uses entry k, whether or not an earlier mine needed a tie-break; entry 3 is the booster's (Task 7).
3. **The cards' words.** Settled by the updated spec section 9: the view sends each shown card as `{ number, text }` composed by the server from `AutomaCards` (Task 10); the website keeps no copy of the table. Left to the plan: the faction-action card's text is `"Faction action · {faction VP} VP"` (the card itself prints no VP), and card 7 reads `"Research random · 0 VP"`.
4. **`avatarUrl` of the Automa.** "No avatar" is written as `null`, so `PlayerInfoDto.avatarUrl` becomes `string | null` on the website (Task 10).
5. **`GameOptions.Automa` is written only when set** (`WhenWritingNull`), like `PlayerInGame.Automa`, so stored documents of games between people do not change (Task 2).
6. **The log's main line.** `ActionEffectsApplier` logs `action.ToString()` and the two Automa actions carry no payload. The plan gives them a `[JsonIgnore] Summary` set by their handler (never stored, set again on replay) (Task 7).
7. **`ActivePlayerResolver` with the Automa current** answers the Automa as active player with no actions and the reason "Automa is playing", not a null active player (Task 10).
8. **Rolling back to one of the Automa's own actions** replays that action and, through the loop at the end of `GetGameAtAction`, the Automa actions that followed it in the same run, up to the person's turn (Tasks 7 and 9).
9. **Ongoing abilities inside a faction action.** The spec does not say whether they apply there. The plan applies them to every step: a Hadsch Hallas faction upgrade to a trading station gains the faction VP and the 3 VP; a Firaks faction upgrade to a research lab is followed by a Research random (Task 6).
10. **Satellites for starting mines.** The satellite rule is under "Build a mine"; the plan adds no satellite for the Automa's starting mines (Tasks 5 and 7).
11. **Transdim in "planet type" rules.** For the KnownPlanetTypes tie-break and the Geodens "first on that planet type" bonus, a Transdim planet counts as Gaia, since it becomes one at once (Tasks 5 and 6).
12. **The person's random faction** is drawn among the 12 factions not of the Automa's colour (not through `RaceUtils.RandomizeRaces`, which cannot exclude a colour) (Task 2).
13. **The colour check on `SelectRace`** is added for solo games only; games between people keep today's Engine check (same race only), as the anti-goals require (Task 4).
14. **"Exactly one Automa turn follows" the Taklons leech** (spec section 11) is read as: the person's turn-ending request plays one Automa turn, and the leech answer plays none, the person being current again (Task 9).
15. **A runaway loop.** The spec does not bound the loop; the plan fails the request with `AutomaTurnException` after 200 Automa actions in one call (Task 7).
16. **What the panel shows outside a card turn.** With `Drawn = 0` there is no action, support or discard. In setup the deck shown is round 1's; after the Automa passed (rounds 1 to 5) it is the next round's, which the Automa will play (Task 10). Both are the deck's full size as cards left.
