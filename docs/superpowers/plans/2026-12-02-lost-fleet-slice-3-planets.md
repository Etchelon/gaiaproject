# The Lost Fleet, slice 3: the new planets — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** In a Lost Fleet game a mine can be built on a protoplanet (3 terraforming steps, 6 VP) and on asteroids (an available Gaiaformer is retired for the rest of the game, the mine itself costs nothing). Both count as planet types. The Automa builds on them with the rulebook's step counts. The website offers them, shows retired Gaiaformers, and the robot builds such a mine.

**Architecture:** The cost of a mine on a new planet type is decided in `ColonizationUtils` before the per-faction terraforming table is read, so that table is untouched. A Gaiaformer gains a `Retired` flag (left out of the document when false). The three temporary guards slice 2 left ("Until the new planets are playable") go.

**Tech Stack:** C# / .NET 11 (Engine, Server, xunit), SvelteKit 5 (`Frontend/Web`), Playwright scripts (`scripts/walk`).

**Spec:** `docs/superpowers/specs/2026-12-02-lost-fleet-expansion-design.md` — sections "New planets (LF p.10)", "Constraints", "The Automa" (the line about asteroids and protoplanets), "Tests and the robot", row 3 of "Slices". Rulebook text: `.rulebook/lost-fleet.txt` (git-ignored; made by `pdftotext -layout ~/Downloads/GP_Exp_Rule_EN_V1_Web.pdf .rulebook/lost-fleet.txt` when missing).

**Branch:** `feat/lost-fleet-planets`, cut from `feat/lost-fleet-map` (slice 2). Start commit: `6fa739d`. Its pull request will target `epic/implement-lost-fleet`, never `main`; nothing is pushed and no pull request is opened by this plan. The `dev-flow` skill still names `develop/upgrade`: that branch is retired, ignore those lines.

## Global Constraints

- Enums are stored and sent as numbers and `Frontend/Web/src/lib/dto/enums.ts` mirrors them by order: new members are appended, never inserted.
- **Nothing new is written for a base game.** Every member this plan adds to a stored class or to a view model is nullable, or a bool/enum whose base value is the type's default, and carries `[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]` (`WhenWritingDefault` for a bool or such an enum). On the website the matching member is optional (`?:`). Each new stored member is copied in its class's `Clone()`. `Backend/Test/Engine.Test/DataAccess/StoredMembers.baseline.txt` is never edited.
- A base game has no asteroid and no protoplanet, so nothing here may change how a base game plays, is stored or is shown. The base rule tests, the base recordings and their snapshots stay green and are not edited. The two Lost Fleet recordings (`opening-2p-lost-fleet`, `opening-solo-lost-fleet`) are recorded again in Task 5. **A known exception to the `api-contract` rule "a change that breaks a recorded game records it again in the same commit":** from Task 2 until Task 5 the replay cases of these two recordings fail (their recorded views offered other hexes for a mine), because recording needs the running apps and the robot's new options, which arrive in Task 4. The branch is not pushed in between, and Task 5 ends with every case green.
- A task that touches a view model, an enum the website reads or what the views offer follows the `api-contract` skill: both sides in that task's commit.
- A move that is not allowed is refused the engine's usual way (handled false, a message), never by an exception.
- `ActionEffectsApplier` applies effects in a hand-written order: a new effect class is placed in it.
- **The local database is shared with the owner's other checkout, whose apps may be running on ports 5080 and 3000.** Never reset the database, never stop the stack, never kill a process this session did not start. This plan adds no migration. Robot runs use this checkout's apps on ports 5090 and 3010 (the `local-dev` skill, "Recordings and the walk").
- A task's own check is the narrow command its steps name. Nobody runs the `local-ci` skill before the last task.
- Every commit is made on `feat/lost-fleet-planets`; its message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below). Commits are signed by the repository's configuration: never pass `--no-gpg-sign`.
- Rule tests: one row of `Backend/Test/Rules.Test/CHECKLIST.md` per rule, ids `LF-PLANET-NN` in a new table `### New planets` under "## The Lost Fleet", expected values from the rulebook (`LF p.N`), never from the engine; tests in `Backend/Test/Rules.Test/LostFleet/` with `[Trait("Rule", id)]`; a test that is not a rule carries `[Trait("Kind", "Other")]`. Games come from `RuleGame.StartLostFleet(...)` on the known board `Boards.LostFleet(2)` (its doc comment draws it), arranged with the scenario shortcuts (`SkipSetupWithDefaults`, `Edit`, `EditGame`, `PlaceBuilding`). Never call `BoardShape` on a Lost Fleet map.
- Shell commands run from the repository root unless a step says otherwise. C# files use tabs. Comments say why, in plain English.

## The rules of this slice (LF p.10, p.12)

- **Protoplanet.** A mine needs 3 terraforming steps, for every faction. Free steps (from a power action, a booster, a tech tile) count as on any planet, and each step still costs the player's ore per step. The builder gets 6 VP at once. The mine's own cost is paid as usual.
- **Asteroids.** A mine needs an available Gaiaformer and no terraforming. That Gaiaformer is retired for the rest of the game: it is not placed on the asteroid and never comes back. The mine's own cost (1 ore and 2 credits) is not paid. Range, and Q.I.C. for range, work as for any mine.
- Both are planet types: with them a player can have up to 11 kinds.
- Everything else about the mine is the base action: power to neighbours, the round's scoring tile, federations, the "and pass" option.
- **Automa (LF p.12):** in its "build a mine" tie-break asteroids count as 2 terraforming steps and protoplanets as 3. The Automa pays nothing and retires nothing.
- **Author's calls, to show the owner** (the rulebook is silent): (1) the Lantids' mine on a planet another player colonized stays what it is in the base game on the new planets too: the mine's cost, no terraforming, no Gaiaformer, no 6 VP and no new planet type; (2) the cost of a Gaia project follows the level reached on the research track (the engine reads it from the number of Gaiaformers gained there), so retiring a Gaiaformer does not change it; a retired Gaiaformer counts as a Gaiaformer nowhere else; (3) a mine that follows free terraforming steps (a terraforming power action or booster) cannot be an asteroid mine, exactly as it cannot be a mine on a Gaia planet today: asteroids take no terraforming.

Not in this slice (rows marked `not-implemented`): no VP for a starting structure on a protoplanet and no Gaiaformer for a starting structure on asteroids (the new factions, slice 7); retired Gaiaformers not counting for a booster (slice 5); the artifact that builds on an asteroid without a Gaiaformer (slice 4); the colonization overlay on the research board (slice 4).

## Review Focus

1. A base game is untouched: no `Retired` key in a base document or view, and the base tests and replays do not move. Tests in Task 1.
2. A retired Gaiaformer never comes back: not at the start of the next round, not when a Gaia project ends, not when a new Gaiaformer is gained on the research track, not through the Bal T'aks' conversion. Tests in Tasks 1 and 2.
3. A mine on asteroids without an available Gaiaformer (none unlocked, all on Gaia projects, all retired, a Bal T'aks one already converted) is refused with a message and offered by no view. Tests in Task 2.
4. The cost shown and the cost paid agree: the hexes the server offers as payable for a mine are exactly those the engine then accepts, for asteroids and protoplanets, with and without Q.I.C. for range. Test in Task 2 (server).
5. The Automa never throws when asteroids or protoplanets are among its candidates. Test in Task 3.

---

### Task 1: A Gaiaformer can be retired

Follow the `api-contract` skill: both sides of the contract in this task's commit.

**Files:**
- Modify: `Backend/Libraries/Engine/Model/Players/Gaiaformer.cs`, `Backend/Libraries/Engine/Logic/Utils/GaiaformingUtils.cs`
- Modify: `Backend/Libraries/ViewModels/Players/GaiaFormerViewModel.cs`, `Backend/Server/Games/Views/PlayerViews.cs`
- Modify: `Frontend/Web/src/lib/dto/interfaces.ts` (`GaiaformerDto`); the components that draw a player's Gaiaformers (`rg -l "availableGaiaformers" Frontend/Web/src`: `InitializedPlayerBox.svelte`, `PlayerBoard.svelte`, `ConversionsDialog.svelte`, `utils/miscellanea.ts`)
- Create: `Backend/Test/Engine.Test/Logic/Utils/GaiaformingUtilsTests.cs` (or add to the existing test file of that class if there is one)

**Interfaces — produces:**

```csharp
// Gaiaformer
[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
public bool Retired { get; set; }          // copied in Clone()

// GaiaformingUtils
/// Retires the Gaiaformer a Gaia project would send next (the available one with the highest id): it stays
/// unlocked, is no longer available, stands on no hex, and never comes back.
public static PlayerState RetireGaiaformer(PlayerInGame player)   // throws InvalidOperationException when none is available
public static bool HasAvailableGaiaformer(PlayerState state)      // unlocked, available and not retired

// GaiaformerViewModel: [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool Retired
// GaiaformerDto: retired?: boolean
```

Every place of the Engine and the Server that asks for an available Gaiaformer (`rg -n "gf.Unlocked && gf.Available|Unlocked && gf.Available" Backend`) must not count a retired one; since a retired Gaiaformer has `Available == false` they already do not, and a test below pins it. `GetActualCostForGaiaProject` keeps counting unlocked Gaiaformers, retired ones included (author's call 2). The views: the list `AvailableGaiaformers` keeps holding every unlocked Gaiaformer, a retired one with `Retired` true; the computed `UsableGaiaformers` does not count a retired one (it is not available) and **`UnlockedGaiaformers` must not count it either** (today it is the length of the list: make it the unlocked ones that are not retired). On the website a retired Gaiaformer is drawn where the player's Gaiaformers are drawn, dimmed and struck through, with the title text "Retired on asteroids" (`PlayerBoard.svelte` filters its Gaiaformers by `available || spentInGaiaArea` today: a retired one must be drawn too); it never counts as usable, and the "usable / unlocked" numbers of `InitializedPlayerBox.svelte` and `countActivatableActions` in `utils/miscellanea.ts` follow the two computed counts.

- [ ] **Step 1: Write the failing tests**

```csharp
// GaiaformingUtilsTests.cs — a player state with three unlocked Gaiaformers made as Factory.InitialPlayerState makes them
[Fact] public void RetiringTakesTheAvailableGaiaformerWithTheHighestId()
[Fact] public void ARetiredGaiaformerIsUnlockedButNeitherAvailableNorOnAHex()
[Fact] public void ARetiredGaiaformerIsNotAnAvailableOne()            // HasAvailableGaiaformer false when the others are busy
[Fact] public void RetiringWithNoAvailableGaiaformerThrows()
[Fact] public void GainingAGaiaformerOnTheResearchTrackLeavesARetiredOneRetired()
// through the gain the research track really uses (ResourceUtils.ApplyGain with the gain that unlocks a Gaiaformer:
// find it with rg -n "UnlockGaiaformer" Backend/Libraries/Engine), not through GaiaformingUtils.UnlockGaiaformer alone
[Fact] public void TheCostOfAGaiaProjectStillCountsARetiredGaiaformer() // 3 unlocked, 1 retired: still 3 tokens
[Fact] public void ARetiredGaiaformerIsStoredAndABaseOneIsWrittenAsBefore()
// ToJson of a retired Gaiaformer holds "Retired":true and reads back retired; ToJson of a fresh one has no "Retired"
```

And in `Backend/Test/Server.Test/GameViewsTests.cs`: `ABaseGamesGaiaformersNameNoRetirement` — in the views of a recorded base game no Gaiaformer object has the key `retired`; and `ARetiredGaiaformerIsShownRetiredAndCountedNowhere` — a game (a recorded one read from storage, changed in memory as the file's other tests change theirs, or built as `PayableColonizationTests` builds its games) whose player has 2 unlocked Gaiaformers, one retired: the view's list holds both, one with `retired` true, `usableGaiaformers` is 1 and `unlockedGaiaformers` is 1.

- [ ] **Step 2:** Run to see them fail (compile error), **Step 3:** implement, **Step 4:** run `dotnet test ./Backend/Test/Engine.Test/ --filter "Category!=LocalSupabase"`, `dotnet test ./Backend/Test/Server.Test/`, `cd Frontend/Web && pnpm check`: PASS, 0 errors, no recording or snapshot changed.

- [ ] **Step 5: Commit**

```bash
git add Backend Frontend/Web/src
git commit -m "feat: a Gaiaformer can be retired" -m "Asteroids will use one up for the rest of the game. Nothing of it is written for a base game." -m "<co-author line>"
```

---

### Task 2: Mines on protoplanets and on asteroids

Follow the `api-contract` skill: both sides of the contract in this task's commit. (What the views offer changes; a new kind of move event is mirrored on the website.)

**Files:**
- Modify: `Backend/Libraries/Engine/Logic/Utils/ColonizationUtils.cs`, `Backend/Libraries/Engine/Logic/Utils/TerraformationUtils.cs` (`GetBaseTerraformingCost`)
- Modify: `Backend/Libraries/Engine/Logic/ActionHandlers/Rounds/ColonizePlanetActionHandler.cs`, `Backend/Libraries/Engine/Logic/Board/Map/HexesExtensions.cs` (`Colonizable`)
- Create: `Backend/Libraries/Engine/Logic/Entities/Effects/GaiaformerRetiredEffect.cs`; Modify: `Backend/Libraries/Engine/Logic/ActionEffectsApplier.cs` (its order)
- Modify: `Backend/Libraries/Engine/Enums/MoveEventKind.cs` and whatever turns state changes into move events (`Backend/Libraries/Engine/Logic/Utils/MoveEventDiff.cs` or the effect itself, as the neighbouring kinds do); `Frontend/Web/src/lib/dto/enums.ts` and the website code that reads `MoveEventKind` (`rg -n "MoveEventKind\." Frontend/Web/src`)
- Modify: `Backend/Server/Games/Views/ActivePlayerResolver.cs`, `Backend/Server/Games/Views/PayableColonization.cs` (what is offered as payable)
- Modify: the website's "build a mine" workflow in `Frontend/Web/src/lib/game-page/workflows/` (`rg -l "ColonizePlanet" Frontend/Web/src/lib/game-page/workflows`)
- Modify: `Backend/Test/Rules.Test/CHECKLIST.md`; Create: `Backend/Test/Rules.Test/LostFleet/NewPlanetsTests.cs`; Modify: `Backend/Test/Rules.Test/LostFleet/MapSpacesTests.cs` (remove the "cannot be colonized yet" test), `Backend/Test/Server.Test/PayableColonizationTests.cs`

**Interfaces:**
- Consumes: `Gaiaformer.Retired`, `GaiaformingUtils.RetireGaiaformer`, `HasAvailableGaiaformer` (Task 1).
- Produces (behaviour, all in a Lost Fleet game; a base game has no such hex):
  - `TerraformationUtils.GetBaseTerraformingCost(race, PlanetType.Protoplanet)` is `ThreeSteps` for every race, and for `PlanetType.Asteroids` `ZeroSteps`, both answered before the per-race table is read.
  - `ColonizationUtils`: for an asteroid hex the cost of a mine is only the Q.I.C. for the range (no terraforming, no mine cost) and `CanPayColonizationCost` refuses without an available Gaiaformer with `"You need an available Gaiaformer to build a mine on asteroids."`; `public static bool RetiresAGaiaformer(PlayerInGame player, Hex hex)` says whether this mine uses one up (an asteroid hex, and not the Lantids' mine beside another player's). For a protoplanet hex the cost is the terraforming of 3 steps (net of the free steps, as for any planet) plus the mine.
  - `ColonizePlanetActionHandler`: on asteroids it adds a `GaiaformerRetiredEffect`; on a protoplanet (not for the Lantids' mine beside another player's) a `PointsGain(6, "Protoplanet")`. The three guards marked `// Until the new planets are playable` in `HexesExtensions.Colonizable` and in this handler are removed (the third, in `AutomaChoices`, goes in Task 3).
  - `GaiaformerRetiredEffect`: applies `GaiaformingUtils.RetireGaiaformer` to the acting player, writes the log line `"Retires a Gaiaformer."` and records a move event of the new kind `MoveEventKind.GaiaformerRetired` (appended; with the player and the hex), as the neighbouring effects record theirs. The website's mirror gets the member; where the website maps a kind to a text or an animation it treats this one like the kind for a mine being built or, if kinds are listed exhaustively, shows the text "retires a Gaiaformer".
  - What the server offers for a mine. A protoplanet is offered like any other planet (the plain "build a mine" offer of `ActivePlayerResolver` is not filtered by cost today, and stays so). An asteroid hex is offered only when the player has an available Gaiaformer. Where the server does filter by what might be paid (the mine that follows a power action or a booster, through `PayableColonization.MightPay`), an asteroid's cost is its Q.I.C. for the range, and for the Bal T'aks the Gaiaformer to retire is not also counted as a Q.I.C. they could convert (`PayableColonization` counts available Gaiaformers as Q.I.C. for them: one fewer for an asteroid).
  - **A mine that follows free terraforming steps** (the player holds temporary steps from a terraforming power action or booster): asteroids are left out and refused there exactly as Gaia planets are today (find how the offer and the handler treat a Gaia planet while `TempTerraformationSteps` is set, and treat asteroids the same way; author's call 3).
  - Website (these two texts only for a hex that holds no other player's structure; the Lantids' mine beside another player's keeps today's text): the confirmation of a mine on an asteroid hex says, in the status text of the workflow, `Build a mine on the asteroids? One of your Gaiaformers is retired for the rest of the game.`; on a protoplanet `Build a mine on the protoplanet? It takes 3 terraforming steps and gives 6 VP.`; other planets as today.

- [ ] **Step 1: Add the checklist table** `### New planets`:

```markdown
| Id | Rule | Source | Status |
|----|------|--------|--------|
| LF-PLANET-01 | A mine on a protoplanet needs 3 terraforming steps, whatever the faction | LF p.10 | tested |
| LF-PLANET-02 | Free terraforming steps count for a protoplanet as for any planet | LF p.10; RB p.10 | tested |
| LF-PLANET-03 | Building a mine on a protoplanet gives 6 VP at once | LF p.10 | tested |
| LF-PLANET-04 | A mine on asteroids needs an available Gaiaformer; without one it cannot be built | LF p.10 | tested |
| LF-PLANET-05 | The Gaiaformer used for asteroids is not placed on them and cannot be used any more for the rest of the game | LF p.10 | tested |
| LF-PLANET-06 | A mine on asteroids needs no terraforming and its build cost of 1 ore and 2 credits is not paid | LF p.10 | tested |
| LF-PLANET-07 | Asteroids and protoplanets are planet types of their own: a player can have colonized up to 11 types | LF p.3; LF p.10 | tested |
| LF-PLANET-08 | A mine on a new planet is in every other respect a normal mine: range and Q.I.C. for range, power for the neighbours, the round's scoring tile | LF p.10; RB p.10 | tested |
| LF-PLANET-09 | The Automa counts asteroids as 2 terraforming steps and protoplanets as 3 when it chooses where to build a mine | LF p.12 | not-implemented |
| LF-PLANET-10 | A starting structure on a protoplanet gives no VP | LF p.10 | not-implemented |
| LF-PLANET-11 | A faction that starts on asteroids uses up no Gaiaformer for its starting structure | LF p.7 | not-implemented |
```

(Task 3 turns LF-PLANET-09 to `tested`. Check the page numbers against `.rulebook/lost-fleet.txt` and correct a wrong one.)

- [ ] **Step 2: Write the failing tests** (`NewPlanetsTests.cs`). The fixed board has asteroids on interspace and deep-space hexes and protoplanets on both; pick hexes from the drawing in `Boards.LostFleet`'s doc comment and say in the class summary which hexes the tests use and why. Arrange range by placing one of the player's mines next to the target with `PlaceBuilding`, resources and Gaiaformers with `Edit`.

```csharp
[Theory][Trait("Rule", "LF-PLANET-01")]
[InlineData(Race.Terrans)] [InlineData(Race.Xenos)] [InlineData(Race.Geodens)] [InlineData(Race.Ivits)]
public void AMineOnAProtoplanetTakesThreeStepsForEveryFaction(Race race)
// ore per step 3 (the starting value), ore set to 9 + 1 and credits to 2: the mine is built and the player has 0 ore and
// 0 credits left; with ore 9 (one short) the move is refused cleanly

[Fact][Trait("Rule", "LF-PLANET-02")] public void FreeStepsCountOnAProtoplanet()
// with 2 temporary free steps (as the "2 terraforming steps" power action leaves them: Edit TempTerraformationSteps = 2)
// the mine costs 1 step of ore plus the mine

[Fact][Trait("Rule", "LF-PLANET-03")] public void AMineOnAProtoplanetGivesSixVictoryPoints()
// points after = points before + 6 (choose a round whose scoring tile gives nothing for a mine or for steps: set the
// round's tile with EditGame to one that scores trading stations)

[Fact][Trait("Rule", "LF-PLANET-04")] public void AMineOnAsteroidsNeedsAnAvailableGaiaformer()
// refused cleanly with "available Gaiaformer": (a) no Gaiaformer unlocked; (b) the only one stands on a transdim
// planet; (c) the only one is retired; (d) the Bal T'aks' only one was converted to a Q.I.C. this round (moved to
// their Gaia area). Accepted with one unlocked and available.

[Fact][Trait("Rule", "LF-PLANET-05")] public void TheGaiaformerUsedForAsteroidsIsGoneForTheRestOfTheGame()
// after the mine: that Gaiaformer is Retired, not Available, on no hex; the asteroid hex holds the mine and no Gaiaformer;
// a StartGaiaProjectAction with no other Gaiaformer is refused; after SkipToRound(next) it is still retired and not
// available. With a second Gaiaformer standing on a Gaia project: when that project ends and the player builds the mine
// there, that Gaiaformer comes back and the retired one stays retired. For the Bal T'aks: a Gaiaformer converted to a
// Q.I.C. comes back in the next round's Gaia phase while a retired one stays retired.

[Fact][Trait("Rule", "LF-PLANET-06")] public void AMineOnAsteroidsCostsNoOreNoCreditsAndNoTerraforming()
// ore and credits are the same before and after; it is accepted with 0 ore and 0 credits; with a round scoring tile
// that pays per terraforming step (PointsPerTerraformingStep2) it gives no such points

[Fact][Trait("Rule", "LF-PLANET-07")] public void AsteroidsAndProtoplanetsAreTheirOwnPlanetTypes()
// after one mine on each, KnownPlanetTypes holds Asteroids and Protoplanet beside the home type; a player arranged
// (with Edit) to know the seven standard types, Gaia and the lost planet, who then builds on asteroids and on a
// protoplanet, counts 11 types through the final scoring tile's count (FinalScoringTileType.KnownPlanetTypes)

[Fact][Trait("Rule", "LF-PLANET-08")] public void AMineOnANewPlanetIsOtherwiseANormalMine()
// an asteroid 3 away with range 1: refused without Q.I.C., accepted with 1 Q.I.C. which is spent; a neighbour's
// structure next to the new mine gets the usual offer to charge power; a round scoring tile that pays for mines pays
// (pin the round's tile with EditGame: StartLostFleet deals the round tiles at random)

[Fact][Trait("Kind", "Other")] public void TheLantidsBesideAnotherPlayersMineOnANewPlanetBuildAsOnAnyOther()
// author's call 1: the Lantids' mine on an asteroid hex another player colonized costs the mine (1 ore, 2 credits),
// retires no Gaiaformer and needs none; on a protoplanet it gives no 6 VP and adds no planet type
```

```csharp
// Server.Test/PayableColonizationTests.cs (as the file's other tests build their games)
[Fact] public void AnAsteroidIsOfferedOnlyWithAnAvailableGaiaformer()
[Fact] public void AProtoplanetIsOfferedLikeAnyPlanet()
[Fact] public void AnOfferedNewPlanetIsAcceptedWhenTheResourcesAreThere()
// a player with plenty of ore, credits and Q.I.C. and an available Gaiaformer: every asteroid and protoplanet hex
// offered for a mine is accepted by the engine (a fresh copy of the game per hex); without a Gaiaformer no asteroid
// hex is offered and the move on one is refused
[Fact] public void TheBalTaksGaiaformerIsNotCountedTwiceForAnAsteroid()
// MightPay for an asteroid that needs 1 Q.I.C. for its range: the Bal T'aks with 0 Q.I.C. and exactly one available
// Gaiaformer cannot pay (the Gaiaformer is the one to retire); with two available Gaiaformers they can
[Fact] public void AMineAfterFreeTerraformingStepsIsNeverOnAsteroids()
// with temporary steps pending the asteroid hexes are not offered and a ColonizePlanetAction on one is refused cleanly
```

- [ ] **Step 3:** Run to see them fail (the moves are refused with "cannot be colonized yet"). **Step 4:** implement. **Step 5:** run `dotnet test ./Backend/Test/Rules.Test/ --filter "Status!=KnownBug"`, `dotnet test ./Backend/Test/Engine.Test/ --filter "Category!=LocalSupabase"`, `dotnet test ./Backend/Test/Server.Test/`, `cd Frontend/Web && pnpm check`. Expected: Rules PASS; Engine PASS except, possibly, the slice-2 test `TheAutomaPlaysARoundOnTheLostFleetMap` only if it asserts something this task changed (it should not: the Automa's guard is still in place); Server PASS for every base case — the replay cases of the two Lost Fleet recordings now fail, because their recorded views offered other hexes for a mine (the known exception of the Global Constraints; Task 5 records them again): list exactly which cases fail in the report; any other failing case is a real failure. 0 website errors.

- [ ] **Step 6: Commit**

```bash
git add Backend Frontend/Web/src
git commit -m "feat: mines on protoplanets and on asteroids" -m "A protoplanet takes 3 terraforming steps and gives 6 VP; asteroids retire a Gaiaformer and the mine costs nothing. The two Lost Fleet recordings are recorded again by a later commit of this slice." -m "<co-author line>"
```

---

### Task 3: The Automa builds on the new planets

**Files:**
- Modify: `Backend/Libraries/Engine/Logic/Automa/AutomaChoices.cs` (the candidates near line 58 and `TerraformingSteps`)
- Modify: `Backend/Test/Rules.Test/CHECKLIST.md` (LF-PLANET-09 to `tested`); Create: `Backend/Test/Rules.Test/LostFleet/AutomaNewPlanetsTests.cs`
- Modify: `Backend/Test/Rules.Test/Scenario/RuleGame.cs` (a solo start), `Backend/Test/Rules.Test/Guard/ScenarioSelfTests.cs`
- Modify: `Backend/Test/Engine.Test/Logic/Automa/SoloCreationTests.cs` (the slice-2 test that asserts the Automa stands on no new planet)

**Interfaces — produces:** `RuleGame.StartLostFleetSolo(Race person, Race automa)` in the scenario helper: a solo Lost Fleet game created through `GameManager.CreateGame` on `Boards.LostFleet(1)` with the person's faction dictated and the Automa's named (difficulty `AutomaDifficulty.Automa`), in the state creation leaves it (Rules.Test has no solo start today: `StartLostFleet` takes exactly 2 races); a self-test in `ScenarioSelfTests` (Kind=Helper) that it gives the known board with the Automa as second player. The Automa's mine candidates include asteroids and protoplanets again (the guard marked `// Until the new planets are playable` goes); `TerraformingSteps` answers 2 for `Asteroids` and 3 for `Protoplanet` for every faction (LF p.12), before the per-race table is read. The Automa's mine on a new planet is placed as on any planet (`AutomaStepApplier`): no Gaiaformer, no cost, no 6 VP (the Automa scores by its cards), and the planet type is added to its known types.

- [ ] **Step 1: Write the failing tests**

```csharp
[Fact][Trait("Rule", "LF-PLANET-09")] public void TheAutomaCountsAsteroidsAsTwoStepsAndProtoplanetsAsThree()
// three positions on the known solo board (RuleGame.StartLostFleetSolo), arranged with EditGame so that exactly two
// empty planets lie in the Automa's range (clear the planet type of every other hex in its range, give the Automa one
// mine, put the person's mine at the same distance from both candidates) and no other tie-break decides (set the
// final tiles to ones that prefer nothing here); the choice is asked from the same public function AutomaChoicesTests
// of Engine.Test calls for a mine (read that file for the call and its arguments):
//  - an asteroid and a planet that costs the Automa's faction 3 steps: it builds on the asteroid
//  - an asteroid and a planet that costs 1 step: it builds on the 1-step planet
//  - a protoplanet and a planet that costs 2 steps: it builds on the 2-step planet
// read how the existing tests of AutomaChoices arrange a position and name the candidates
```

and change `TheAutomaPlaysARoundOnTheLostFleetMap`: it no longer asserts that no Automa mine stands on asteroids or a protoplanet; it plays its 20 games to the start of round 3 instead of round 2 and still asserts that nothing throws.

- [ ] **Step 2:** fail, **Step 3:** implement, **Step 4:** run `dotnet test ./Backend/Test/Rules.Test/ --filter "Status!=KnownBug"` and `dotnet test ./Backend/Test/Engine.Test/ --filter "Category!=LocalSupabase"`: PASS.
- [ ] **Step 5: Commit**

```bash
git add Backend
git commit -m "feat(engine): the Automa builds on asteroids and protoplanets" -m "They count as 2 and 3 terraforming steps when it chooses where to build." -m "<co-author line>"
```

---

### Task 4: The robot can aim at a hex, and the new mine is looked at in a browser

**Files:**
- Modify: `Frontend/Web/src/lib/game-page/game-board/map/hex/Hex.svelte` (one attribute), `scripts/walk/solo.mjs`, `.claude/skills/local-dev/SKILL.md`
- Create: `scripts/fixtures/setups/lost-fleet-solo-planets.json`
- Modify, only if the look shows a fault: the website files of Tasks 1 and 2

**Interfaces — produces:**
- The clickable polygon of a hex carries `data-hex-id="{hex.id}"` (nothing on the page says today which hex a highlighted space is).
- `solo.mjs` learns four variables, all documented in `local-dev`: `WALK_SETUP=<file>` (it posts the create command to the API with the `automa` options and the file's setup instead of using the form, as `03-create.mjs` does for 2 players); `WALK_AUTOMA_FACTION=<number>` (the Automa's faction in that command; without it the Automa's faction is random); `WALK_START_HEXES=<id,id,...>` (hex ids the person's starting structures go on, in order, when they are offered); `WALK_PREFER=new-planets` (among the hexes offered for a mine, an asteroid hex first, then a protoplanet hex, read from the game through the API by `data-hex-id`).
- `scripts/fixtures/setups/lost-fleet-solo-planets.json`: `"factions":[1]` (the Terrans, who start with a Gaiaformer and 1 Q.I.C.) and the dictated solo map of `Boards.LostFleet(1)` (or a legal variation of it) such that an asteroid hex lies within 3 spaces of a Terra planet. The Terrans are blue and the Automa may not have the person's colour: every run with this file names `WALK_AUTOMA_FACTION=11` (the Geodens).

- [ ] **Step 1:** Add the attribute; write the four variables and the fixture; say in the report which Terra hexes the start goes on (`WALK_START_HEXES`) and which asteroid hex is then in reach.
- [ ] **Step 2:** Start this checkout's apps on ports 5090 and 3010 (the `local-dev` skill, "Recordings and the walk"). Run `WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-planets.json WALK_AUTOMA_FACTION=11 WALK_START_HEXES=<the two hexes> WALK_PREFER=new-planets STEPS=6 pnpm walk:solo` with the two port variables in front, until a mine of the person stands on asteroids (read it from the API). Take a screenshot of the confirmation step and of the player's board afterwards (`.walk/asteroid-confirm.png`, `.walk/asteroid-after.png`; a short throwaway Playwright script is fine for the screenshots) and read them: the confirmation text is the one of Task 2, the mine stands on the asteroids, one Gaiaformer is drawn retired, the log says "Retires a Gaiaformer.". Fix what is wrong on the website and look again.
- [ ] **Step 3:** `cd Frontend/Web && pnpm check && pnpm build`; stop what you started (ports 5090 and 3010 free).
- [ ] **Step 4: Commit**

```bash
git add scripts Frontend/Web/src .claude/skills/local-dev/SKILL.md
git commit -m "test: the robot can aim at a hex and prefer the new planets" -m "A hex's clickable shape carries its id, and a solo setup puts asteroids in the Terrans' reach." -m "<co-author line>"
```

If the apps cannot be started: commit Step 1 and report that the look is owed.

---

### Task 5: The robot builds on a new planet, and the Lost Fleet games are recorded again

**Files:** `scripts/walk/solo.mjs` (a count and a check; the variables of Task 4 exist), `.claude/skills/local-dev/SKILL.md`; the two Lost Fleet recordings and their snapshot folders under `Backend/Test/Server.Test`; a new recording `solo-asteroid-lost-fleet`.

- [ ] **Step 1:** `solo.mjs`: with `WALK_PREFER=new-planets` it prints at the end `walk:solo: new planets: <a> asteroid mines, <p> protoplanet mines` (read from the game through the API: the person's mines on hexes whose planet type is Asteroids or Protoplanet), and with `WALK_EXPECT_ASTEROID=1` it exits 1 when `<a>` is 0. Document both in `local-dev`. (A protoplanet mine by the robot is not required in this slice: 3 steps cost more ore than the robot's weak play gathers early; the whole-game run below reports whether it happened, and the robot's end targets of the design are checked with the larger maps.)
- [ ] **Step 2:** Start this checkout's apps on ports 5090 and 3010. Run, each with the two port variables in front:

```bash
WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-planets.json WALK_AUTOMA_FACTION=11 WALK_START_HEXES=<as in Task 4's report> WALK_PREFER=new-planets WALK_EXPECT_ASTEROID=1 STEPS=12 pnpm walk:solo   # game C
WALK_EXPANSION=lost-fleet pnpm walk:solo          # game A, 8 steps
WALK_EXPANSION=lost-fleet pnpm walk               # game B: its 12 steps of the opening must pass (its live checks fail on main too)
WALK_EXPANSION=lost-fleet WALK_FULL=1 WALK_PREFER=new-planets pnpm walk:solo   # a whole game: must print walk:solo: ENDED; report its new-planets line
```

- [ ] **Step 3:** Replace the recordings `opening-2p-lost-fleet` (game B) and `opening-solo-lost-fleet` (game A) and their snapshot folders as Task 6 of slice 2 did (delete, `pnpm recording:add <id> <name>`, `UPDATE_SNAPSHOTS=1 dotnet test ./Backend/Test/Server.Test/ --filter "FullyQualifiedName~GameListsTests"`), add `solo-asteroid-lost-fleet` (game C) the same way, check with `git status --short Backend/Test/Server.Test` that only files of these three recordings are listed, then `dotnet test ./Backend/Test/Server.Test/`: every case passes.
- [ ] **Step 4:** Stop what you started; ports free. **Step 5: Commit** (`git add scripts .claude/skills/local-dev/SKILL.md Backend/Test/Server.Test`; message `"test: the robot builds a mine on asteroids, and the Lost Fleet games are recorded again"` with the co-author line).

If the apps cannot be started: commit Step 1 only and report that the recordings are owed and which Server.Test cases still fail.

---

### Task 6: The checks CI runs

- [ ] **Step 1:** `pnpm rules:coverage`: it exits 1 as before this plan; compare its uncovered members with a run on an export of the start commit `6fa739d` (`git archive` into a scratch folder). No member of `Logic/Utils/ColonizationUtils.cs`, `Logic/Utils/GaiaformingUtils.cs`, `Logic/Entities/Effects/GaiaformerRetiredEffect.cs` or `Logic/ActionHandlers/Rounds/ColonizePlanetActionHandler.cs` may be new in the list, and no other member may be new without a truthful row in `COVERAGE-EXCEPTIONS.md` (a row's reason must name the arm it covers and why no rule test reaches it; prefer writing the rule test). Commit before the next step.
- [ ] **Step 2:** With a clean tree, run the `local-ci` skill on the sides the diff selects, with base `6fa739d`. It is the last thing run.
- [ ] **Step 3:** Report the `local-ci` table, the coverage comparison, what the robot ran and what it did not.
