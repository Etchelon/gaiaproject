# What Just Happened Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Animate the last move on the board, announce it in the status bar, recap missed turns and draw the log with icons, all from structured move events the engine records.

**Architecture:** The engine records an ordered list of `MoveEvent`s on each top-level `GameLog` (a spawned decision's on its own sub-log, upkeep's on the phase's system log), stored inside `games.state`. The server exposes them on the log view models, adds `GameLogs/{id}`, and keeps a per-player last-seen action id in a new `game_last_seen` table (written by `MarkSeen`, clamped by rollback). The website diffs the shown log with every new view, plays the new entries' events on an overlay that finds board elements by a `data-anim` key, announces each entry, and on opening (or the tab coming back) compares with the last-seen id to animate one turn or open a recap.

**Tech Stack:** .NET 11 (Engine, Server, xunit), Supabase Postgres, SvelteKit with Svelte 5.57 (runes, `{@attach}`, `svelte/motion` `Tween` and `prefersReducedMotion`, `svelte/reactivity` `SvelteSet`/`SvelteMap`), the Web Animations API.

**Spec:** `docs/superpowers/specs/2026-12-01-what-just-happened-design.md` (approved; this plan does not change its decisions).

## Global Constraints

- Every task commits to `feat/what-just-happened`, never to `main`; every commit message ends with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.
- A move's animation never holds up the next action: "The whole move plays in at most about 1.5 seconds and the viewer's buttons are usable during it." The overlay takes no pointer events.
- Glow: "the glow fades after about 3 seconds, and a faint outline stays on the last move's pieces until the next move arrives."
- Announcement: "starts with the animation and stays 3 seconds in total"; "If it is the viewer's turn, the command buttons appear at once: only the message text waits." Format: the player's name in their race colour, then the move's short description with icons; the Automa is "Automa" in its faction's colour; system entries read "Income phase", "Gaia phase", "Final scoring".
- Reduced motion (`prefersReducedMotion` from `svelte/motion`): "nothing flies or counts; changed pieces appear in place with the glow, numbers change with the flash only."
- Number flash: green when a shown number rises, red when it falls; a display effect on any change, not driven by events.
- "No new library: Svelte transitions and the Web Animations API." No sounds.
- Events live inside `games.state` (no events table). Old games are not backfilled: entries without events keep their text and animate nothing.
- Rollback: the board is shown as it is, no animation, no recap.
- Recap: never in live play; opens on 2 or more missed **turns** (the log's `Turn`); spawned decisions and system entries never count.
- Live rule: solo game, every new move animated one after another (each within the cap); any other game, only the last move (plus the system entries after it).
- `game_last_seen (game_id text references games on delete cascade, user_id uuid references profiles, action_id int not null, updated_at timestamptz)`, primary key `(game_id, user_id)`; RLS enabled, no policy; `select, insert, update, delete` granted to `service_role` only.
- Routes, exactly: `GET api/GaiaProject/GameLogs/{id}?afterActionId=` (anonymous), `GET api/GaiaProject/LastSeen/{gameId}` (signed in), `POST api/GaiaProject/MarkSeen/{gameId}` body `{ actionId }` (signed in).
- Enums the website reads are mirrored in `Frontend/Web/src/lib/dto/enums.ts` in the same member order.
- The local Supabase stack is shared by every worktree: apply the new migration with `pnpm exec supabase migration up` (local, non-destructive), never `pnpm supabase:reset`; never any command against a hosted project.

## Review Focus

1. **A move arrives while the previous one still plays** (a fast opponent, the Automa's chain): the running playback finishes at once (sprites removed, hidden pieces shown), then the new move plays; nothing stays hidden or doubled. Pinned in Task 6 (running-app step 6).
2. **A piece whose target is not on screen** (phone with the map scrolled away, desktop on another tab): no sprite is left over and no piece stays hidden after the move, also when the viewer switches view mid-move. Pinned in Task 6 (running-app step 6).
3. **A tab hidden for several moves comes back**: no backlog of animations; one turn animates, two or more open the recap; nothing was reported seen while hidden. Pinned in Task 9 (running-app step 5).
4. **A rollback with the page open, and the next move after it**: the board is shown as is with no animation; the clamp means the next real move is not counted as already seen. Pinned in Task 4 (`RollbackClampsLastSeen`) and Task 9 (running-app step 5).
5. **An old game without events** (and system entries such as "Income Phase" without events): the log shows the server's text, nothing animates, the recap lists text lines and still counts turns. Pinned in Task 5 (running-app step 4) and Task 9 (step 5).

## Shared decisions

### The event (Engine, stored; Task 1)

`Backend/Libraries/Engine/Model/MoveEvent.cs`, one flat class (no new `$type` family). Every member except `Kind` is nullable and `[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]`:
`Kind` (`MoveEventKind`), `PlayerId`, `HexId`, `OtherHexId`, `HexIds` (`List<string>`), `SatelliteHexIds` (`List<string>`), `Building` / `FromBuilding` (`BuildingType?`), `Track` (`ResearchTrackType?`), `FromLevel` / `ToLevel` (`int?`), `Tile` (`int?`, the standard or advanced tile type's value), `Advanced` (`bool?`), `CoveredTile` (`StandardTechnologyTileType?`), `Token` (`FederationTokenType?`), `Space` (`ActionSpaceKind?`), `SpaceId` (`int?`), `Booster` (`RoundBoosterType?`), `Resource` (`MoveResource?`), `Amount` (`int?`, signed), `Temporary` (`bool?`), `From` / `To` (`PowerPools.BrainstoneLocation?`: `Removed` stands for the supply), `VpPaid` (`int?`), `Race` (`Race?`), `Source` (`string`). `public MoveEvent Clone()` copies the lists.

`Backend/Libraries/Engine/Enums/MoveEventKind.cs` holds three enums, in this order (the website mirrors them in Task 3):

- `MoveEventKind`: `BuildingPlaced, BuildingUpgraded, BuildingsSwapped, GaiaformerPlaced, PlanetTurnedGaia, LostPlanetPlaced, SpaceStationPlaced, FederationFormed, FederationExpanded, FederationTokenTaken, FederationTokenUsed, FederationTokenRescored, ResearchStep, TechnologyTileTaken, LostPlanetTaken, ActionSpaceUsed, ActionSpacesReset, RoundBoosterTaken, RoundBoosterReturned, Passed, ResourceChanged, PowerCharged, PowerMoved, BrainstoneMoved, NavigationRangeChanged, TerraformingCostChanged, GaiaformerUnlocked, GaiaformersMoved, RaceSelected, SectorsAdjusted`
- `MoveResource`: `Credits, Ores, Knowledge, Qic, Points`
- `ActionSpaceKind`: `Power, Qic, RaceAction, RoundBooster, StandardTile, AdvancedTile, PlanetaryInstitute, RightAcademy`

### Where each event is recorded

| Code | Records |
|---|---|
| `BuildingDeployedEffect.ApplyTo` | `LostPlanet` → `LostPlanetPlaced(HexId)`; `IvitsSpaceStation` → `SpaceStationPlaced(HexId)`; `Gaiaformer` → `GaiaformerPlaced(HexId)`; `Satellite` → nothing (the federation event carries it); the player had a building on the hex → `BuildingUpgraded(HexId, FromBuilding, Building)` (also gaiaformer → mine and the Firaks downgrade); otherwise `BuildingPlaced(HexId, Building)` |
| `AmbasBuildingsSwappedEffect` | `BuildingsSwapped(HexId = planetary institute's hex, OtherHexId = mine's hex)` |
| `FederationCreatedEffect` | `FederationFormed(HexIds = hexes with the player's structures, SatelliteHexIds = hexes with the player's satellites or space stations)` |
| `IvitsFederationExpandedEffect`, `EnlargeFederationEffect`, `MergeFederationsEffect` | `FederationExpanded(HexIds, SatelliteHexIds)` of the hexes added |
| `FederationTokenTakenEffect` | `FederationTokenTaken(Token)` |
| `TechnologyTrackBonusTakenEffect` | Terraformation → `FederationTokenTaken(Token = track's token, Track)`; Navigation → `LostPlanetTaken(Track)` |
| `RescoreFederationTokenActionHandler` | a new `RecordEventEffect(MoveEvent)` (applied with the `LogEffect`s) → `FederationTokenRescored(Token)` |
| `AcquireTechnologyTileEffect` | `TechnologyTileTaken(Tile, Advanced, CoveredTile)` |
| `PowerActionUsedEffect` / `QicActionUsedEffect` | `ActionSpaceUsed(Space = Power / Qic, SpaceId)` |
| `SpecialActionUsedEffect` | `ActionSpaceUsed(Space from SpecialActionType, SpaceId = ElementId)`, `PlayerId` = the current player |
| `AcquireRoundBoosterEffect` | `RoundBoosterReturned(PreviousBooster)` when there is one, then `RoundBoosterTaken(Booster)` |
| `PlayerPassedEffect` | `Passed` |
| `RaceSelectedEffect` / `MapAdjustedEffect` | `RaceSelected(Race)` / `SectorsAdjusted` |
| `Gain.ApplyTo` | `PowerGain` → `PowerCharged(Amount = Power, VpPaid = SpentPoints)`; `ResourcesGain.PowerTokens > 0` → `PowerMoved(Amount, From = Removed, To = Bowl1)`; then `MoveEventDiff.Between` of the player's state before and after (points left out for a `PowerGain` with `SpentPoints`: `VpPaid` carries them) |
| `Cost.ApplyTo` | `ResourcesCost.Power > 0` → `PowerMoved(Amount, Bowl3 → Bowl1)`; `PowerTokensCost` → one `PowerMoved` per bowl with tokens (`→ GaiaArea` or `→ Removed`); then the diff |
| `ConversionEffect` | burn → `PowerMoved(Amount = BurnedPower, Bowl2 → Bowl3, Source = "burn")`; `PowerMovedToGaiaArea` → `PowerMoved(Bowl3 → GaiaArea)`; `GaiaformersMovedToGaiaArea` → `GaiaformersMoved(Amount, To = GaiaArea)`; spent power and new tokens as for costs and gains; then one diff over the whole effect |
| `PowerReturnsFromGaiaAreaEffect` | `PowerMoved(Amount, GaiaArea → Bowl1)`, then the diff (brainstone) |
| `AutomaStepApplier.Apply` | mine and upgrade through `BuildingDeployedEffect` (given the action id); `ActionSpaceUsed(Power / Qic)`; `ResearchStep`; advanced tile removed → `TechnologyTileTaken(Tile = the track's advanced tile, Advanced = true)` |
| `GameManager.PerformUpkeep` | income gains → `PowerCharged` / `PowerMoved` / diff; Gaia phase → `PlanetTurnedGaia(HexId)` per hex, `PowerMoved(GaiaArea → Bowl1` or `Bowl2` for the Terrans`)`, `GaiaformersMoved(From = GaiaArea)` for the Bal T'aks, diff; end of round → `ActionSpacesReset` on the triggering move; final scoring → a diff per scoring step with `Source` = the step's system message |
| not recorded | `HexColonizedEffect`, `ChangePowerValue*`, `Bescods…`, `IncomeVariationEffect`, `ClearTempStatsEffect`, turn and phase effects, `PendingDecisionEffect`, auction effects: what they change on screen (counts, income, turn order) follows from a recorded event |

`MoveEventDiff.Between(string playerId, PlayerState before, PlayerState after, string source, bool includePoints = true): List<MoveEvent>` (`Backend/Libraries/Engine/Logic/Utils/MoveEventDiff.cs`, pure) yields, in this order: `ResourceChanged` per resource with a non-zero delta (Credits, Ores, Knowledge, Qic, then Points), `ResearchStep` per track whose level changed, `NavigationRangeChanged` (`Range` delta; `RangeBoost` delta with `Temporary = true`), `TerraformingCostChanged` (`TerraformingCost` delta; `TempTerraformationSteps` delta with `Temporary = true`), `GaiaformerUnlocked` per newly unlocked gaiaformer, `FederationTokenUsed(Token)` per token whose `UsedForTechOrAdvancedTile` turned true, `BrainstoneMoved(From, To)` when the brainstone's location changed. Amounts are `after − before` (so the caps of 30 credits and 15 ores/knowledge are respected).

### Where an event is filed (Task 1)

`GaiaProjectGame.RecordEvent(int? actionId, MoveEvent evt)`:
1. `actionId` set: the top-level log with that `ActionId`; else the first sub-log with `IsDecision` and that `ActionId` (`FirstOrDefault`, never `Single`: a move's gain and cost sub-logs carry the same id); else the last top-level log with an `ActionId` (an unlogged `PassTurn`); else dropped.
2. `actionId` null (upkeep): the last top-level log that is a system log and `Important` ("Income Phase", "Gaia Phase", "Final Scoring"); else dropped.

### The website's view of the log (Task 5 creates the type and `entriesOf`, Task 6 adds the diffing; Tasks 8 and 9 use them)

`Frontend/Web/src/lib/game-page/moves/log-entries.ts`:

```ts
export interface LogEntry {
	key: string; // `a${actionId}` or `s${groupIndex}` for an entry without an action id
	actionId: number | null;
	turn: number | null;
	isSystem: boolean;
	isDecision: boolean; // a top-level decision group or a decision sub-log
	player: string; // username; '' for a system entry
	race: Race | null;
	message: string;
	timestamp: string;
	events: MoveEventDto[];
}
```

Board elements are found by `data-anim` keys built by `animKey` (`Frontend/Web/src/lib/game-page/animation/anim-keys.ts`): `hex:<hexId>`, `space:<ActionSpaceKind>:<id>` (power and qic: the type; race, planetary institute, right academy: the player id), `research:<track>:<race>` (the player's marker), `track:<track>`, `tile:std:<type>`, `tile:adv:<type>` (a stack on the research board), `owned:std:<playerId>:<type>`, `owned:adv:<playerId>:<type>` (a player's tile, also its action space), `fedstack:<type>`, `booster:<type>` (the row), `booster:<playerId>:<type>` (a player's booster, also its action space: `RoundBooster` is drawn in `ScoringBoard`, `PlayerArea` and `AutomaPlayerBox`, and two players can own the same tile type), `box:<playerId>`. `ActionSpaceUsed` with `Space` `StandardTile`, `AdvancedTile` or `RoundBooster` targets the `owned:`/`booster:<playerId>:` key.

## Files

- Engine: `Model/MoveEvent.cs` (new), `Enums/MoveEventKind.cs` (new), `Logic/Utils/MoveEventDiff.cs` (new), `Logic/Entities/Effects/RecordEventEffect.cs` (new), `Model/GameLog.cs`, `Model/GaiaProjectGame.cs`, `Logic/ActionEffectsApplier.cs`, the effects of the table above, `Logic/GameManager.cs`, `Logic/Automa/AutomaStepApplier.cs`, `Logic/ActionHandlers/Rounds/AutomaTurnActionHandler.cs`, `DataAccess/Rows/GameLastSeenRow.cs` (new), `DataAccess/Abstractions/IProvideGameData.cs`, `DataAccess/SupabaseGameDataProvider.cs`.
- ViewModels: `Game/MoveEventViewModel.cs`, `Game/LastSeenViewModel.cs` (new), `Game/GameLogViewModel.cs`, `Game/GameSubLogViewModel.cs`.
- Server: `Games/Views/LogViews.cs`, `Games/GameQueriesEndpoints.cs`, `Games/GameCommandsEndpoints.cs`, `Games/GamesService.cs`.
- Tests: `Backend/Test/Engine.Test/Logic/MoveEvents/*` (new), `Engine.Test/Model/GameCloneTests.cs`, `Engine.Test/Logic/Automa/AutomaStepApplierTests.cs`, `Engine.Test/DataAccess/SupabaseGameDataProviderTests.cs`, `Server.Test/GameLogsTests.cs`, `Server.Test/LastSeenTests.cs` (new), `Server.Test/Fakes/InMemoryGameData.cs` (+ its tests), every other `IProvideGameData` implementation, `Server.Test/Recordings/*`, `Server.Test/Snapshots/**`.
- Supabase: `supabase/migrations/<timestamp>_game_last_seen.sql` (new).
- Website (`Frontend/Web/src/lib/`): `dto/interfaces.ts`, `dto/enums.ts`, `server/api.ts`, `remote/game.remote.ts`, `supabase/db.ts`; `game-page/moves/log-entries.ts`, `game-page/moves/event-parts.ts` (new); `game-page/logs/EntryText.svelte`, `MoveLine.svelte`, `LogList.svelte`, `LogDialog.svelte` (new) and the existing log components; `game-page/animation/anim-keys.ts`, `anim-target.svelte.ts`, `event-targets.ts`, `MovePlayer.svelte.ts`, `AnimationLayer.svelte`, `Sprite.svelte` (new); `game-page/game-board/players/TweenedNumber.svelte` (new); `game-page/recap/RecapDialog.svelte`, `game-page/seen/SeenTracker.svelte.ts` (new); `game-page/store/GamePage.store.svelte.ts`, `GamePage.svelte`, `status-bar/StatusBar.svelte`, `desktop/DesktopView.svelte`, `mobile/MobileView.svelte` and the board components that receive a marker.

---

### Task 1: Engine records move events for player actions

Follow the `api-contract` skill: both sides of the contract in this task's commit. (The stored format of `games.state` changes: `GameLog` gains `Events` and `IsDecision`; the website reads neither until Task 3, so its side is unchanged here.)

**Files:**
- Create: the Engine files of "Shared decisions" (`MoveEvent.cs`, `MoveEventKind.cs`, `MoveEventDiff.cs`, `RecordEventEffect.cs`)
- Modify: `Backend/Libraries/Engine/Model/GameLog.cs`, `Backend/Libraries/Engine/Model/GaiaProjectGame.cs:68-117`, `Backend/Libraries/Engine/Logic/ActionEffectsApplier.cs:14-22`, the effects in the table (except upkeep and Automa rows), `RescoreFederationTokenActionHandler.cs`
- Test: `Backend/Test/Engine.Test/Logic/MoveEvents/GameLogEventsTests.cs`, `MoveEventDiffTests.cs`, `PlayerActionEventsTests.cs` (new); `Backend/Test/Engine.Test/Model/GameCloneTests.cs`

**Interfaces:**
- Produces: `MoveEvent`, `MoveEventKind`, `MoveResource`, `ActionSpaceKind` (Shared decisions); `GameLog.Events: List<MoveEvent>` (`WhenWritingNull`), `GameLog.IsDecision: bool` (`WhenWritingDefault`, set by `LogAction` from `action.Type.HasAttributeOfType<DecisionAttribute>()`); `GaiaProjectGame.RecordEvent(int? actionId, MoveEvent evt)`; `GaiaProjectGame.LatestActionId: int?` (computed, no setter, so never stored: the highest `ActionId` over top-level logs and sub-logs); `MoveEventDiff.Between(...)`; `RecordEventEffect(MoveEvent evt)`.

- [ ] **Step 1: Write the failing model tests** (`GameLogEventsTests`; a two-player `GaiaProjectGame` built in the test with `PlayerInGame`s that have a `RaceId`, logs made with `LogAction` / `LogSystemMessage` / `LogEffect`)

```csharp
[Fact] public void AnEventOfAMoveGoesOnItsTopLevelLog()          // LogAction(move Id 1); RecordEvent(1, e) → GameLogs.Single(l => l.ActionId == 1).Events == [e]
[Fact] public void AnEventOfADecisionGoesOnItsSubLog()            // LogAction(move 1); LogAction(charge Id 2, SpawnedFromActionId 1); RecordEvent(2, e) → the sub-log with ActionId 2 holds [e], log 1 holds none
[Fact] public void AnEventWithoutAnActionGoesOnTheLastImportantSystemLog() // LogSystemMessage("Income Phase", true); LogSystemMessage("x"); RecordEvent(null, e) → "Income Phase" holds [e]
[Fact] public void AnEventOfAnUnloggedActionGoesOnTheLastMove()  // LogAction(move 1); RecordEvent(7, e) → log 1 holds [e]
[Fact] public void AnEventWithNoLogIsDropped()                    // no logs; RecordEvent(1, e) does not throw; GameLogs stays empty
[Fact] public void ADecisionsGainIsFiledUnderTheMoveThatSpawnedIt() // LogAction(move 1); LogAction(charge 2 spawned from 1); LogEffect(gain with ActionId 2, "gains 2 power") → Assert.Single(game.GameLogs); log 1's SubLogs end with the gain text
[Fact] public void ADecisionsLogIsMarkedAsADecision()             // LogAction(new ChargePowerAction{Id=2,…}) → IsDecision true; LogAction(new PassAction{Id=3,…}) → false
[Fact] public void LatestActionIdIncludesSubLogs()                // move 1 with decision sub-log 2 → 2; no logs → null
```

And in `GameCloneTests`: `TheCloneCopiesTheEvents` — a log with one event; `clone.GameLogs[0].Events` equals the original's by `GameDocumentSerializer.ToJson` and adding to the clone's list leaves the original with one.

- [ ] **Step 2: Write the failing diff tests** (`MoveEventDiffTests`, `PlayerState` from `Factory.InitialPlayerState(Race.Terrans, 1)` and its `Clone()`)

```csharp
[Fact] public void ResourceDeltasAreAfterMinusBefore()   // credits 29→30, ores 5→2 → [ResourceChanged(Credits,+1), ResourceChanged(Ores,-3)] in that order
[Fact] public void PointsCanBeLeftOut()                  // points 10→8, includePoints false → no Points event
[Fact] public void ALevelChangeIsAResearchStep()         // Economy steps 0→1 → ResearchStep(Track Economy, FromLevel 0, ToLevel 1)
[Fact] public void ARangeBoostIsTemporary()              // RangeBoost null→2 → NavigationRangeChanged(Amount 2, Temporary true)
[Fact] public void TheBrainstoneMoving()                 // Brainstone Bowl1→Bowl2 → BrainstoneMoved(From Bowl1, To Bowl2)
[Fact] public void AUsedTokenIsFederationTokenUsed()     // one token's UsedForTechOrAdvancedTile false→true → FederationTokenUsed(Token = its type)
```
Every event carries `PlayerId` = the given id and `Source` = the given source.

- [ ] **Step 3: Write the failing action tests** (`PlayerActionEventsTests : IClassFixture<TestGameDataProvider>`, game `ROUNDS_GAME`, handler + `new ActionEffectsApplier().ApplyActionEffects(action, game, effects)` as `BuildMineActionHandlerTests` does; `handler.ToggleActionValidation(false)` for a follow-up move; resources set in the arrange step so no cap interferes; helper `EventsOf(state, actionId) = state.GameLogs.Single(l => l.ActionId == actionId).Events`; `TestGameDataProvider.GetGame` returns one shared instance, so every test arranges on `(await _gameDataProvider.GetGame("ROUNDS_GAME")).Clone()`)

| Test | Arrange / act | Assert |
|---|---|---|
| `AMineRecordsItsCostsThenTheBuilding` | the Ambas desert mine of `BuildMineActionHandlerTests` (action Id 1) | sum of Ores `ResourceChanged` = -4, Credits = -2; single `BuildingPlaced(HexId = target, Building = Mine, PlayerId = Ambas)`; the last `ResourceChanged` comes before it |
| `AnUpgradeRecordsTheOldAndTheNewBuilding` | that state, then `UpgradeExistingStructureAction { Id = 2, TargetHexId, TargetBuildingType = TradingStation }` | single `BuildingUpgraded(FromBuilding Mine, Building TradingStation)`; no `BuildingPlaced` |
| `AResearchRecordsTheStepAndTheKnowledge` | knowledge 10; `ResearchTechnologyAction { TrackId = Economy }` | `ResearchStep(Economy, FromLevel = the level before, ToLevel = FromLevel + 1)`; Knowledge sum -4 |
| `APowerActionRecordsTheSpaceAndThePowerSpent` | bowl 3 = 7; `PowerAction { ActionId = Gain3Knowledge }` | `ActionSpaceUsed(Space Power, SpaceId (int)Gain3Knowledge)`; `PowerMoved(Amount 7, Bowl3 → Bowl1)`; Knowledge sum +3 |
| `AFederationRecordsTheFederationThenTheToken` | `FederationScene` of `FormFederationHandlerTests` (`BaseScene().Power(0, 0, 5)`, buildings 3-16, 3-12, satellite 3-14, token Credits), applied with the applier (Id 1) | `FederationFormed` (HexIds {3-12, 3-16, 3-18}, SatelliteHexIds {3-14}) before `FederationTokenTaken(Token Credits)`; no `BuildingPlaced` |
| `AChargeRecordsThePowerAndTheVpPaid` | LogAction(move 1), LogAction(charge 2 spawned from 1); `new PowerGain(3, 2) { PlayerId = Terrans, ActionId = 2 }.ApplyTo(game, chargeAction)` | sub-log 2 holds `PowerCharged(Amount 3, VpPaid 2)` and no `ResourceChanged(Points)` |
| `ABurnRecordsPowerMovedToBowl3` | bowl 2 = 4; `ConversionsAction { Conversions = [BurnPower] }` | `PowerMoved(Amount 1, Bowl2 → Bowl3, Source "burn")` |
| `PassingRecordsTheBoosterSwapThenThePass` | `PassAction { SelectedRoundBooster = an available booster }` | `RoundBoosterReturned(old)`, `RoundBoosterTaken(new)`, `Passed`, in that order |
| `AnAmbasSwapRecordsBothHexes` | Ambas PI and a mine placed in the arrange step; `AmbasSwapPlanetaryInstituteAndMineAction { HexId = mine }` | `BuildingsSwapped(HexId = PI hex, OtherHexId = mine hex)` |
| `AQicActionRecordsTheSpace` | qic 4; `QicAction { ActionId = GainPointsPerPlanetTypes }` | `ActionSpaceUsed(Space Qic, SpaceId (int)GainPointsPerPlanetTypes)`; Qic sum -2; a Points `ResourceChanged` |
| `AGaiaProjectRecordsTheGaiaformerAndThePower` | Terrans (their gaiaformer is unlocked in `ROUNDS_GAME`), a transdim hex in range, bowl 1 = 6; `StartGaiaProjectAction { HexId }` | `GaiaformerPlaced(HexId)`; `PowerMoved(To GaiaArea)` with the Terrans' cost |
| `ASpaceStationRecordsItAndThePlanetaryInstitute` | `FederationScene.For(Race.Ivits)` with its planetary institute; `IvitsPlaceSpaceStationAction { HexId = an empty space in range }` | `SpaceStationPlaced(HexId)`, `ActionSpaceUsed(Space PlanetaryInstitute)` |
| `AFiraksDowngradeIsAnUpgradeFromTheLab` | `FederationScene.For(Race.Firaks)` with a research lab and the planetary institute; `FiraksDowngradeResearchLabAction { HexId }` | `BuildingUpgraded(FromBuilding ResearchLab, Building TradingStation)` |
| `ATileChoiceRecordsTheTile` | `ChooseTechnologyTileAction { TileId = a standard tile on a track, Advanced = false }` with validation off | `TechnologyTileTaken(Tile, Advanced false)` |
| `UsingATileABoosterOrTheAcademyRecordsTheSpace` | one action each (`UseTechnologyTileAction`, `UseRoundBoosterAction`, `UseRightAcademyAction`), validation off, the tile / booster / academy given in the arrange step | `ActionSpaceUsed(Space StandardTile / RoundBooster / RightAcademy)` |
| `PlacingTheLostPlanetRecordsIt` | `PlaceLostPlanetAction { HexId = an empty space }`, validation off | `LostPlanetPlaced(HexId)` |
| `RescoringRecordsTheToken` | the player holds a Credits token; `RescoreFederationTokenAction { Token = Credits }` | `FederationTokenRescored(Token Credits)` after the token's `ResourceChanged` |
| `AnEffectForAnotherPlayerIsFiledOnTheMove` | applier with `[new PowerGain(1) { PlayerId = Terrans }]` for an Ambas move Id 1 | log 1 holds `PowerCharged(PlayerId Terrans)` |

- [ ] **Step 4: Run them to see them fail**

Run: `dotnet test ./Backend/Test/Engine.Test/ --filter "FullyQualifiedName~MoveEvents|FullyQualifiedName~GameCloneTests"`
Expected: build fails (`MoveEvent`, `RecordEvent` not defined).

- [ ] **Step 5: Implement**

The model, `RecordEvent` and `LatestActionId` as in Shared decisions; `GameLog.Clone` copies `Events` (`Select(e => e.Clone())`) and `IsDecision`; `AddGameLog` looks for a top-level log with the `ActionId`, then for a top-level log one of whose sub-logs has it, and files the log as a sub-log of that top-level log. `ActionEffectsApplier.ApplyActionEffects` first sets `ActionId = action.Id` on every effect whose `ActionId` is null (not only the acting player's: an effect built with a `PlayerId` was never linked), keeping `Description`. Each effect records through `game.RecordEvent(ActionId, …)` in its `ApplyTo`, whether or not it is `Loggable`, as the table says; `Gain.ApplyTo`/`Cost.ApplyTo` take the player's `State.Clone()` before and diff after. `RecordEventEffect.ApplyTo` records its event with its `ActionId` and `PlayerId`; the applier applies it right before the `LogEffect`s.

- [ ] **Step 6: Run the tests, the stored format and the replays**

Run: `dotnet test ./Backend/Test/Engine.Test/ --filter "FullyQualifiedName~MoveEvents|FullyQualifiedName~GameCloneTests|FullyQualifiedName~StoredFormat|FullyQualifiedName~BuildMine|FullyQualifiedName~FormFederation"`
Expected: PASS (`StoredFormatGraphTests` reaches `MoveEvent` through `GameLog` by itself).
Run: `dotnet test ./Backend/Test/Server.Test/ --filter "FullyQualifiedName~ReplayTests"`
Expected: FAIL, by design: the `AddGameLog` change and the `ActionId` now set on every effect move some log lines into sub-logs, so the recorded views differ. Leave it failing; Task 3 re-records. Confirm every difference is in `gameLogs` and nothing else.

- [ ] **Step 7: Commit**

```bash
git add Backend/Libraries/Engine Backend/Test/Engine.Test
git commit -m "feat(engine): record move events for player actions" -m "ReplayTests fails until Task 3 re-records: log lines move into sub-logs." -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```

---

### Task 2: Engine records upkeep and the Automa's turns

Follow the `api-contract` skill: both sides of the contract in this task's commit. (Stored format only, as Task 1.)

**Files:**
- Modify: `Backend/Libraries/Engine/Logic/GameManager.cs` (`HandleAction` line 388, `PerformUpkeep`, `PerformFinalScoring` 781-865), `Backend/Libraries/Engine/Logic/Automa/AutomaStepApplier.cs`, `Backend/Libraries/Engine/Logic/ActionHandlers/Rounds/AutomaTurnActionHandler.cs:33-37`, `Backend/Libraries/Engine/Logic/Automa/AutomaPlanner.cs:117` (applies steps to a planning copy: it passes no action id)
- Test: `Backend/Test/Engine.Test/Logic/MoveEvents/UpkeepEventsTests.cs` (new), `Backend/Test/Engine.Test/Logic/Automa/AutomaStepApplierTests.cs`

**Interfaces:**
- Consumes: `GaiaProjectGame.RecordEvent`, `MoveEventDiff.Between` (Task 1).
- Produces: `private void PerformUpkeep(GaiaProjectGame game, int actionId)` (the handled action's id, for `ActionSpacesReset`); `public static void Apply(GaiaProjectGame game, AutomaStep step, int? actionId = null)` — records nothing when `actionId` is null (the planner's copy); the turn handler calls `AutomaStepApplier.Apply(ctx.Game, step, ctx.Action.Id)`.

- [ ] **Step 1: Write the failing tests**

`UpkeepEventsTests` (`[Collection(SoloCreationCollection.Name)]`, a `SoloStore` game created as `SoloGameTests` does, the person played by `ScriptedPerson`, the stored game edited with `SoloStore.Mutate`):

| Test | Arrange / act | Assert |
|---|---|---|
| `IncomeIsRecordedOnTheIncomePhase` | `PlayUntil(g => g.Rounds.CurrentRound == 2)` | the last log with Message "Income Phase" holds `ResourceChanged` events with `PlayerId` = the person and none with the Automa's id |
| `TheGaiaPhaseTurnsPlanetsAndReturnsPower` | in round 1, a transdim hex with the person's gaiaformer (`WasGaiaformed` false) and the person's `GaiaArea` = 2; play to round 2 | "Gaia Phase" holds `PlanetTurnedGaia(HexId)` and `PowerMoved(Amount 2, GaiaArea → Bowl1, PlayerId person)` |
| `TheEndOfARoundIsRecordedOnTheMoveThatEndedIt` | play to round 2 | the last top-level log with an `ActionId` before "Income Phase" holds `ActionSpacesReset` |
| `FinalScoringIsRecordedOnTheFinalScoring` | `PlayToTheEnd()` | "Final Scoring" holds `ResourceChanged(Points)` events for both players, each with a non-empty `Source` |
| `EveryMoveOfAWholeSoloGameRecordsEvents` (`[Theory]` on two rows of `SoloGameTests.EachFactionPlaysAWholeGame`'s data) | `PlayToTheEnd()` | every top-level log with an `ActionId` and every sub-log with `IsDecision` has at least one event (gain and cost sub-logs carry the move's id but no events: they are not checked), except the logs of a `BidForRace` and of a declined charge (the catch-all for the decision handlers not tested one by one: Taklons' leech, Terrans' and Itars' decisions, sorting incomes, the last step) |

`AutomaStepApplierTests` (existing fixture; each new test first calls `_game.LogAction(new AutomaTurnAction { Id = 1, PlayerId = PlayerInGame.AutomaId, PlayerUsername = PlayerInGame.AutomaId })`; the existing tests pass `actionId: 1`):

```csharp
[Fact] public void AMineStepRecordsTheBuilding()        // BuildMineStep(10,7 desert) → log 1: BuildingPlaced(HexId, Mine, PlayerId Automa)
[Fact] public void AnUpgradeStepRecordsFromAndTo()      // UpgradeStep(ResearchLab → TradingStation) → BuildingUpgraded(FromBuilding ResearchLab, Building TradingStation)
[Fact] public void APowerStepRecordsTheSpace()          // PowerQicStep power → ActionSpaceUsed(Space Power, SpaceId (int)power)
[Fact] public void AResearchStepRecordsTheLevels()      // ResearchStep(track) → ResearchStep(Track, FromLevel n, ToLevel n+1)
[Fact] public void TakingTheAdvancedTileRecordsIt()     // TakesAdvancedTile → TechnologyTileTaken(Advanced true, Tile (int)track.AdvancedTileType)
```

- [ ] **Step 2: Run them to see them fail**

Run: `dotnet test ./Backend/Test/Engine.Test/ --filter "FullyQualifiedName~UpkeepEventsTests|FullyQualifiedName~AutomaStepApplierTests"`
Expected: build fails on `Apply(_game, step, 1)`; after a stub, the event assertions fail.

- [ ] **Step 3: Implement** as the table's Automa and upkeep rows say. Income, Gaia-phase and final-scoring events are recorded with `actionId` null (they land on the phase's system log); the end-of-round reset with the handled action's id. Final scoring takes a state clone per player before each step and diffs after it, `Source` = that step's system message ("Objective 1: …", "Technology Tracks", "Remaining resources", "Auction costs").

- [ ] **Step 4: Run the tests and the Automa and solo suites**

Run: `dotnet test ./Backend/Test/Engine.Test/ --filter "FullyQualifiedName~MoveEvents|FullyQualifiedName~Automa"`
Expected: PASS.

- [ ] **Step 5: Commit**

```bash
git add Backend/Libraries/Engine Backend/Test/Engine.Test
git commit -m "feat(engine): record upkeep and Automa move events" -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```

---

### Task 3: Server log views carry the events; GameLogs route; re-recordings

Follow the `api-contract` skill: both sides of the contract in this task's commit.

**Files:**
- Create: `Backend/Libraries/ViewModels/Game/MoveEventViewModel.cs`, `Backend/Test/Server.Test/GameLogsTests.cs`
- Modify: `Backend/Libraries/ViewModels/Game/GameLogViewModel.cs`, `GameSubLogViewModel.cs`, `Backend/Server/Games/Views/LogViews.cs`, `Backend/Server/Games/GameQueriesEndpoints.cs:11-19`, `Frontend/Web/src/lib/dto/interfaces.ts:383-402`, `Frontend/Web/src/lib/dto/enums.ts`, `Frontend/Web/src/lib/server/api.ts:12-24`, `Frontend/Web/src/lib/remote/game.remote.ts`
- Regenerate: `Backend/Test/Server.Test/Recordings/*.jsonl.gz` (all five), `Backend/Test/Server.Test/Snapshots/**`

**Interfaces:**
- Consumes: `GameLog.Events`, `GameLog.IsDecision` (Task 1).
- Produces (C#): `MoveEventViewModel` — the fields of `MoveEvent` with the same names and types, `Kind` always written, every other member `[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]` (deliberate: a flat event with ~25 nulls would multiply the view's size; the TypeScript side declares them optional); `GameLogViewModel.Events: List<MoveEventViewModel>` (empty list when none), `GameLogViewModel.IsDecision: bool`; `GameSubLogViewModel.ActionId: int?`, `GameSubLogViewModel.IsDecision: bool` (true only for a decision's own sub-log, from `GameLog.IsDecision`), `GameSubLogViewModel.Events: List<MoveEventViewModel>`; `GameViews.LogGroups(GaiaProjectGame game): List<GameLogViewModel>` (every group, oldest first; `Logs` becomes its `TakeLast(30)`); `public static List<GameLogViewModel> GameViews.LogsAfter(GaiaProjectGame game, int? afterActionId)`; route `games.MapGet("GameLogs/{id}", GameLogs)` returning `Results<Ok<List<GameLogViewModel>>, NotFound>`.
- Produces (website): `MoveEventDto` (`kind: MoveEventKind` plus every other field optional: `playerId?: string`, `hexId?: string`, `otherHexId?: string`, `hexIds?: string[]`, `satelliteHexIds?: string[]`, `building?: BuildingType`, `fromBuilding?: BuildingType`, `track?: ResearchTrackType`, `fromLevel?: number`, `toLevel?: number`, `tile?: number`, `advanced?: boolean`, `coveredTile?: StandardTechnologyTileType`, `token?: FederationTokenType`, `space?: ActionSpaceKind`, `spaceId?: number`, `booster?: RoundBoosterType`, `resource?: MoveResource`, `amount?: number`, `temporary?: boolean`, `from?: BrainstoneLocation`, `to?: BrainstoneLocation`, `vpPaid?: number`, `race?: Race`, `source?: string`); `GameLogDto.events: MoveEventDto[]`, `GameLogDto.isDecision: boolean`; `GameSubLogDto.actionId: number | null`, `GameSubLogDto.isDecision: boolean`, `GameSubLogDto.events: MoveEventDto[]`; enums `MoveEventKind`, `MoveResource`, `ActionSpaceKind` (the existing `BrainstoneLocation` mirrors `PowerPools.BrainstoneLocation`); `routes.gameLogs(gameId: string, afterActionId?: number)`; `getGameLogs = query(v.object({ gameId, afterActionId: v.optional(v.pipe(v.number(), v.integer(), v.minValue(0))) }), …): GameLogDto[]` (anonymous, like `getGameBySlug`).

`LogsAfter` rule: without an id, every group. With one, the groups after the last group whose own `ActionId` is ≤ the id (so the system groups after it are included), preceded by that group when one of its sub-logs has an `ActionId` above the id. None ≤ the id: every group.

- [ ] **Step 1: Write the failing server tests** (`GameLogsTests`, storage of `GamesTests`' kind: `LastStorage` of a recording through `SnapshotServer.Replay`, plain `server.Send`, no snapshot files; `GamesTests.LastStorage`, `CreatorAndOther` and `Users` are `private static`: make them `internal static` and use them)

```csharp
[Fact] public async Task AllGroupsOfAFullGame()            // full-2p-basic: GameLogs/{id} anonymous → 200, more groups than Game/{id}'s gameLogs (30), the last ones equal Game/{id}'s
[Fact] public async Task GroupsAfterAnAction()             // opening-2p, afterActionId = the id of the 3rd-from-last group with an id → every returned group with an actionId has one above it, the system groups between are included, the first returned group follows that action
[Fact] public async Task EventsAreInTheView()              // opening-2p: a group whose message starts "builds a mine" has an events entry with kind BuildingPlaced (as a number) and a hexId; members left null are absent
[Fact] public async Task SystemGroupsCarryTheirEvents()   // full-2p-basic: a group with message "Income Phase" has a non-empty events list
[Fact] public async Task AnUnknownGameIs404()              // GameLogs/000000000000000000000000 → 404
[Fact] public async Task AnEmptyLogIsAnEmptyList()         // a stored copy of opening-2p's created document with GameLogs = [] (GameDocumentSerializer), added with InMemoryGameData.Add → 200, []
```
(`AllGroupsOfAFullGame` and `EventsAreInTheView` need the re-recorded files: write them now, they pass after Step 6.)

- [ ] **Step 2: Run them to see them fail** — `dotnet test ./Backend/Test/Server.Test/ --filter "FullyQualifiedName~GameLogsTests"`; expected: 404s / missing members.

- [ ] **Step 3: Implement the C# side** (view models, `LogViews` mapping `first.Events` and `first.IsDecision` for a player group, `first.Events` in the system-group branch too (it builds its own view model: without it the Income, Gaia and Final Scoring events never reach the site), `sl.ActionId`, `sl.IsDecision` and `sl.Events` for a sub-log, `LogGroups`, `LogsAfter`, the route).

- [ ] **Step 4: Implement the website side** (dto, enums in the C# order, `routes.gameLogs` with `?afterActionId=` only when given, `getGameLogs`). Run `cd Frontend/Web && pnpm check`; expected: 0 errors.

- [ ] **Step 5: Re-record the five recordings.** Start the stack as the `local-dev` skill says (`pnpm supabase:status` first: the stack is shared; the API from this branch in Development records into `.recordings/`; the website from this branch). Then, from the repository root: `pnpm walk` → its last line names the game id; `rm Backend/Test/Server.Test/Recordings/opening-2p.jsonl.gz && node scripts/recording-add.mjs <id> opening-2p`. Four times `pnpm walk:full`, each followed by the same two commands for `full-2p-b`, `full-2p-basic`, `full-2p-json`, `full-2p-new` in turn. (`pnpm recording:add -- …` fails on pnpm 12: use `node scripts/recording-add.mjs`.)

- [ ] **Step 6: Update the snapshots and run the whole Server.Test project** (the unused-snapshot check only runs with the whole project)

Run: `UPDATE_SNAPSHOTS=1 dotnet test ./Backend/Test/Server.Test/ --configuration Release` — ends with "snapshots were written, nothing was checked" by design.
Run: `dotnet test ./Backend/Test/Server.Test/ --configuration Release`
Tests that hard-code facts of the old recordings may now fail: `FederationViewsTests` (`RequiredPower` 7, `MaxSatellites` 4, 2 groups on opening-2p), `GamesTests.CheckFederation` (full-2p-new has no federation move), `GameViewsTests` and `AutomaTests` (specific recordings). Rebuild such a test's setup from the new recordings (another line, another hex, another recording) so it checks the same fact; never loosen an assertion; list each one changed in the commit body and the report.
Expected: PASS. Read `git diff --stat Backend/Test/Server.Test/Snapshots`: every snapshot changes (new games), the shape adds `events`, `isDecision` and the sub-logs' `actionId`/`events`, nothing else.

- [ ] **Step 7: Read the pair side by side** (`MoveEventViewModel` vs `MoveEventDto`, the three enums vs their mirrors) and `curl -s "http://localhost:5080/api/GaiaProject/GameLogs/<id>?afterActionId=3"` once against the running API.

- [ ] **Step 8: Commit**

```bash
git add Backend/Libraries/ViewModels Backend/Server Backend/Test/Server.Test Frontend/Web/src/lib/dto Frontend/Web/src/lib/server/api.ts Frontend/Web/src/lib/remote/game.remote.ts
git commit -m "feat(server): move events in the log views and the GameLogs route" -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```

---

### Task 4: Last seen: table, storage, LastSeen and MarkSeen, rollback clamp

Follow the `api-contract` skill: both sides of the contract in this task's commit.

**Files:**
- Create: `supabase/migrations/<timestamp>_game_last_seen.sql` (`pnpm exec supabase migration new game_last_seen`), `Backend/Libraries/Engine/DataAccess/Rows/GameLastSeenRow.cs`, `Backend/Libraries/ViewModels/Game/LastSeenViewModel.cs`, `Backend/Test/Server.Test/LastSeenTests.cs`
- Modify: `IProvideGameData.cs`, `SupabaseGameDataProvider.cs`, every other implementation (`rg -l "IProvideGameData" Backend`: `Server.Test/Fakes/InMemoryGameData.cs`, `Rules.Test/Scenario/InMemoryGameData.cs`, `Engine.Test/Logic/ActionHandlers/TestGameDataProvider.cs`, `Engine.Test/Logic/Automa/SoloStore.cs` and any other the search lists), `GameManager.cs` (pass-throughs next to the notes ones), `Backend/Server/Games/GamesService.cs`, `GameQueriesEndpoints.cs`, `GameCommandsEndpoints.cs`, `Engine.Test/DataAccess/SupabaseGameDataProviderTests.cs`, `Server.Test/Fakes/InMemoryGameDataTests.cs`, `Frontend/Web/src/lib/dto/interfaces.ts`, `server/api.ts`, `remote/game.remote.ts`, `supabase/db.ts` (regenerated), `scripts/rls-smoke.mjs:47` (add `game_last_seen` to its fixed table list)

**Interfaces:**
- Consumes: `GaiaProjectGame.LatestActionId` (Task 1).
- Produces: `IProvideGameData.GetLastSeen(string gameId, string userId): Task<int?>`, `SaveLastSeen(string gameId, string userId, int actionId): Task` (upsert, `updated_at` = now), `ClampLastSeen(string gameId, int latestActionId): Task` (every row of the game above it is set to it: `least(action_id, latest)`); `GameManager` pass-throughs of the three; `GamesService.MarkSeen(GaiaProjectGame game, string userId, int actionId): Task` (stores `min(actionId, game.LatestActionId)` unless the stored id is higher or equal; nothing when the game has no id); `GamesService.Rollback` then calls `ClampLastSeen(gameId, rolledBack.LatestActionId ?? 0)`; `LastSeenViewModel { int? ActionId }`; routes `games.MapGet("LastSeen/{gameId}", LastSeen).RequireAuthorization()` in `GameQueriesEndpoints` and `games.MapPost("MarkSeen/{gameId}", MarkSeen)` in `GameCommandsEndpoints` with body `MarkSeenData { int? ActionId }`. Website: `LastSeenDto { actionId: number | null }`, `routes.lastSeen(gameId)`, `routes.markSeen(gameId)`, `getLastSeen = query(gameId, …)` and `markSeen = command(v.object({ gameId, actionId: v.pipe(v.number(), v.integer(), v.minValue(1)) }), …)`, both `requireUser`.

Route answers: `LastSeen` — 404 unknown game; 200 `{ "actionId": null }` for a viewer who is not a player or has no row. `MarkSeen` — missing body as `MissingBody`; `actionId` null or ≤ 0 → 400 `"Action Id must be greater than 0"` (JSON string, as rollback); unknown game → 404; signed-in viewer who is not a player → 401 `"Only the players of the game can mark its moves as seen."` (JSON string); otherwise 204, ended games included.

Migration: the table of Global Constraints, `alter table public.game_last_seen enable row level security;`, `grant select, insert, update, delete on public.game_last_seen to service_role;`. `GameLastSeenRow`: `[Table("game_last_seen")]`, `[PrimaryKey("game_id", true)] GameId`, `[PrimaryKey("user_id", true)] UserId`, `[Column("action_id")] int ActionId`, `[Column("updated_at")] DateTime UpdatedAt`. The in-memory fakes keep rows per (game, user): `DeleteGame` drops them, `SaveGame` of an ended game keeps them, `CopyFrom` copies them.

- [ ] **Step 1: Write the failing tests**

`LastSeenTests` (opening-2p storage after its last line; `server.Send`; the creator and the other player of `GamesTests.CreatorAndOther`, storage from `GamesTests.LastStorage`, users from `GamesTests.Users`, made `internal static` in Task 3; a stranger id):

```csharp
[Fact] public async Task NothingSeenYetIsNull()                  // LastSeen as a player → 200 {"actionId":null}
[Fact] public async Task MarkSeenIsReadBack()                    // MarkSeen {actionId: latest-1} → 204; LastSeen → latest-1
[Fact] public async Task ALowerIdIsIgnored()                     // mark latest, then latest-2 → LastSeen = latest
[Fact] public async Task AnIdAboveTheLatestIsClamped()           // mark latest+50 → LastSeen = latest
[Fact] public async Task ZeroIsRefused()                         // {actionId:0} → 400 "Action Id must be greater than 0"
[Fact] public async Task ASpectatorIsRefusedAndSeesNull()        // stranger: MarkSeen → 401 with the JSON string; LastSeen → {"actionId":null}
[Fact] public async Task AnUnknownGameIs404()                    // both routes → 404
[Fact] public async Task AnonymousIs401()                        // both routes, no user → 401
[Fact] public async Task RollbackClampsLastSeen()                // mark latest; creator RollbackGameAtAction?actionId=2; LastSeen = Game/{id}'s latest after the rollback (≤ 3)
[Fact] public async Task AnEndedGameIsAccepted()                 // full-2p-basic last storage: MarkSeen → 204
```
`SupabaseGameDataProviderTests` (`Category=LocalSupabase`): `LastSeenIsSavedAndRead`, `ClampLowersOnlyTheRowsAbove` (rows 5 and 9, clamp 7 → 5 and 7), `DeletingTheGameDeletesItsRows`, `EndingTheGameKeepsItsRows`. `InMemoryGameDataTests`: `LastSeenFollowsTheDatabase` (the same four facts on the fake).

- [ ] **Step 2: Run them to see them fail** — `dotnet test ./Backend/Test/Server.Test/ --filter "FullyQualifiedName~LastSeenTests|FullyQualifiedName~InMemoryGameDataTests"`.

- [ ] **Step 3: Write and apply the migration, regenerate the types**

`pnpm exec supabase migration new game_last_seen`, write it, `pnpm exec supabase migration up`, `pnpm supabase:types`; `git diff Frontend/Web/src/lib/supabase/db.ts` shows only `game_last_seen`.

- [ ] **Step 4: Implement** the row, provider methods, fakes, pass-throughs, service, routes and the website side.

- [ ] **Step 5: Run**

Run: `dotnet test ./Backend/Test/Server.Test/ --filter "FullyQualifiedName~LastSeenTests|FullyQualifiedName~InMemoryGameDataTests|FullyQualifiedName~GamesTests"` → PASS (`GamesTests.RollbackGameAtAction`'s snapshots are unchanged: the clamp answers nothing).
Run: `dotnet test ./Backend/Test/Engine.Test/ --filter "FullyQualifiedName~SupabaseGameDataProviderTests"` → PASS (needs the local stack with the migration).
Run: `dotnet build ./Backend/Server/` and `cd Frontend/Web && pnpm check` → 0 errors.
The routes are called in the running app by Task 9; say so in the report if Task 9 is not reached.

- [ ] **Step 6: Commit**

```bash
git add supabase/migrations scripts/rls-smoke.mjs Backend Frontend/Web/src/lib/dto Frontend/Web/src/lib/server/api.ts Frontend/Web/src/lib/remote/game.remote.ts Frontend/Web/src/lib/supabase/db.ts
git commit -m "feat: remember the last move each player has seen" -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```

---

### Task 5: The log reads with icons; "load more" opens the whole log

**Files:**
- Create: `Frontend/Web/src/lib/game-page/moves/log-entries.ts`, `Frontend/Web/src/lib/game-page/moves/event-parts.ts`, `Frontend/Web/src/lib/game-page/logs/EntryText.svelte`, `MoveLine.svelte`, `LogList.svelte`, `LogDialog.svelte`
- Modify: `logs/GameLog.svelte`, `PlayerLog.svelte`, `PlayerSubLog.svelte`, `SystemLog.svelte`, `desktop/DesktopView.svelte:119-124`, `mobile/MobileView.svelte:91-95`

**Interfaces:**
- Consumes: `MoveEventDto`, `getGameLogs` (Task 3).
- Produces: `type EntryPart = { text: string } | { icon: 'credits' | 'ores' | 'knowledge' | 'qic' | 'power' | 'vp' | 'brainstone' | 'navigation' | 'terraforming' | 'gaiaformer' | 'action' | 'lost-planet' | 'space-station' | 'gaia'; amount?: number } | { building: BuildingType; race: Race | null } | { standardTile: StandardTechnologyTileType } | { advancedTile: AdvancedTechnologyTileType } | { token: FederationTokenType } | { booster: RoundBoosterType }`; `describeEvents(events: MoveEventDto[], message: string, players: Map<string, { username: string; race: Race | null }>, moverId: string | null, options?: { short?: boolean }): EntryPart[]` (the message as one text part when there are no events or no event yields a part; resource parts grouped by `playerId`, so another player's gains never mix into the mover's: the mover's group first without a name, every other player's group after the player's name in race colour; a system entry lists every player's group with its name); `EntryText.svelte` `{ parts: EntryPart[] }`; `MoveLine.svelte` `{ entry: LogEntry; short?: boolean }` (name in race colour, then the parts; system entries: their message); `moves/log-entries.ts` with the `LogEntry` type (Shared decisions) and `entriesOf(logs: GameLogDto[]): LogEntry[]` (each group, then its sub-logs with `isDecision`, the first per `actionId`, in log order; a sub-log entry takes its group's `turn` and has `isDecision` true); `LogList.svelte` `{ game: GameStateDto; canRollback: boolean }`.

Icons: `ResourceToken` with `Markers/Credits|Ores|Knowledge|Qic|Power|VP|Brainstone|Navigation|Terraformation|Gaiaformation|ActionToken|LostPlanet|SpaceStation.webp` and `GaiaMarker.webp`; buildings with `Building.svelte`, tiles with `StandardTechnologyTile`/`AdvancedTechnologyTile`, tokens with `FederationToken`, boosters with `RoundBooster`, all at text height.

Copy per kind (short form = the first clause): `ResourceChanged` grouped by sign, "Gained 2 [ores] 1 [knowledge]" / "Spent 2 [credits]" (points: "+3 [vp]"); `BuildingPlaced` "Built [building]"; `BuildingUpgraded` "Upgraded [from] to [to]"; `BuildingsSwapped` "Swapped [PI] and [mine]"; `GaiaformerPlaced` "Placed [gaiaformer]"; `PlanetTurnedGaia` "[gaia] Transdim planet became Gaia"; `LostPlanetPlaced` "Placed [lost-planet]"; `SpaceStationPlaced` "Placed [space-station]"; `FederationFormed` "Founded federation"; `FederationExpanded` "Expanded federation"; `FederationTokenTaken` "[token]"; `FederationTokenUsed` "Used [token]"; `FederationTokenRescored` "Rescored [token]"; `ResearchStep` "<track name> <from> → <to>"; `TechnologyTileTaken` "[tile]"; `LostPlanetTaken` "Took [lost-planet]"; `ActionSpaceUsed` "[action] <the action's name>"; `RoundBoosterTaken` "Took [booster]"; `Passed` "Passed"; `PowerCharged` "Charged N [power]" (+ " for V [vp]"); `PowerMoved` burn "Burned N [power]", to Gaia area "N [power] to the Gaia area", from Gaia area "N [power] back from the Gaia area", from supply "+N [power] tokens", bowl 3 to 1 "Spent N [power]", to supply "Removed N [power]"; `BrainstoneMoved` "[brainstone] to <bowl>"; `NavigationRangeChanged`/`TerraformingCostChanged` "[navigation] +N" / "[terraforming] −N" (temporary: "+N this turn"); `GaiaformerUnlocked` "Unlocked [gaiaformer]"; `GaiaformersMoved` "N [gaiaformer] to/back from the Gaia area"; `RaceSelected` "Chose <race name>"; `SectorsAdjusted` "Adjusted the sectors"; `ActionSpacesReset`, `RoundBoosterReturned` no part. A move's parts: its non-resource parts in event order, then one "Gained …" and one "Spent …" part. A system entry with events: its message, then per player the player's name in race colour and their parts.

- [ ] **Step 1: Implement `event-parts.ts` and the components.** `PlayerLog`/`PlayerSubLog`/`SystemLog` render `EntryText` of `describeEvents`; a top-level entry with events hides its non-decision sub-logs (their text is in the events) and keeps the sub-logs with `isDecision` (with their own events). `LogList` renders the reversed `game.gameLogs` as today, then a "Load more" button that opens `LogDialog` (`Dialog` with `size="large"`, title "Game log"): on open it calls `getGameLogs({ gameId: game.id })` (a fresh call each open), shows `Spinner` while loading, on failure the line "Could not load the log." and a "Retry" button, on success every group newest first with the same `GameLog` component and the same rollback button for the creator. `DesktopView` and `MobileView` use `LogList`.

- [ ] **Step 2: Check** — `cd Frontend/Web && pnpm check` → 0 errors; `pnpm build` → succeeds.

- [ ] **Step 3: Check in the running app** (stack per `local-dev`; the website as the production build): `node scripts/web-play.mjs` passes. Then a scratch Playwright script (in the scratchpad, not committed) opens a game it plays a mine in and asserts: the log entry shows an `img` of a building and the text "Built"; "Load more" opens a dialog listing more entries than the side list; with the API stopped, the dialog shows "Could not load the log." and "Retry".

- [ ] **Step 4: Check an old game** — a game created before Task 1 (or a recording's created document): its entries show the server's text, no error in the console.

- [ ] **Step 5: Commit**

```bash
git add Frontend/Web/src/lib/game-page
git commit -m "feat(web): icon log entries and the whole log in a dialog" -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```

---

### Task 6: The board plays the new move

**Files:**
- Create: `Frontend/Web/src/lib/game-page/animation/anim-keys.ts`, `anim-target.svelte.ts`, `event-targets.ts`, `MovePlayer.svelte.ts`, `AnimationLayer.svelte`, `Sprite.svelte`
- Modify: `moves/log-entries.ts`, `store/GamePage.store.svelte.ts` (`gameUpdated`), `GamePage.svelte` (mount `AnimationLayer`), and the markers: `map/hex/Hex.svelte` (root div), `ActionSpace.svelte`, `research-track/ResearchTrack.svelte`, `research-track/PlayerAdvancement.svelte`, `TechnologyTileStack.svelte`, `ResearchTrack.svelte`'s advanced tile, `FederationTokenStack.svelte`, `RoundBooster.svelte` (`booster:<playerId>:<type>` when the booster has a player, else `booster:<type>`), `players/PlayerTechnologyTile.svelte` (`owned:std|adv:<playerId>:<type>`), `players/InitializedPlayerBox.svelte`, `AutomaPlayerBox.svelte`, `UninitializedPlayerBox.svelte`

**Interfaces:**
- Consumes: `LogEntry`, `entriesOf(logs: GameLogDto[]): LogEntry[]` (Task 5), `MoveEventDto` (Task 3).
- Produces:
  - `log-entries.ts` (next to Task 5's `LogEntry` and `entriesOf`): `latestActionId(logs: GameLogDto[]): number | null`; `diffLogs(shown: GameLogDto[], next: GameLogDto[]): { kind: 'rollback' } | { kind: 'new'; entries: LogEntry[] }`; `entriesToPlayLive(entries: LogEntry[], solo: boolean): LogEntry[]`; `countTurns(entries: LogEntry[]): number`.
  - `animKey` builders (Shared decisions) and `findOnScreen(key: string): HTMLElement | null` (the first `[data-anim="key"]` with a non-empty rect intersecting the viewport).
  - `animTarget(key: string): Attachment` — sets `data-anim` and, from `store.animation`, toggles `data-glow`, `data-outline`, `data-anim-hidden` (attributes, never classes: Svelte rewrites dynamic `class`).
  - `type SpriteSpec = { kind: 'building'; building: BuildingType; race: Race | null } | { kind: 'satellite'; race: Race | null } | { kind: 'action-token' } | { kind: 'standard-tile'; tile: StandardTechnologyTileType } | { kind: 'advanced-tile'; tile: AdvancedTechnologyTileType } | { kind: 'federation-token'; token: FederationTokenType } | { kind: 'booster'; booster: RoundBoosterType }`.
  - `targetsOf(event: MoveEventDto, game: GameStateDto): { changed: string[]; flights: { sprite: SpriteSpec; from: string; to: string }[]; drops: { sprite: SpriteSpec; at: string }[] }` (flights in the order they play: an upgrade gives two).
  - `class MovePlayer` (`store.animation`): `glowing`, `outlined`, `hidden` (`SvelteSet<string>`), `sprites` (`$state` list), `origins` (`SvelteMap<string, number>`, used by Task 7), `play(entries: LogEntry[], options?: { rebuilt?: boolean; onEntry?: (entry: LogEntry) => void }): Promise<void>`, `finishNow(): void`, `highlightOnly(keys: string[]): void`, `clear(): void`.

Rules:
- `diffLogs`: rollback when `latestActionId(next)` is below the shown one, or an entry the page shows with an id not below `next`'s smallest id is missing from `next` or differs in `timestamp` or `message` (the view's timestamp has minute precision: `LogViews` formats `dd/MM/yyyy hh:mm`). Otherwise the new entries are those with an `actionId` above the shown latest, and the entries without an id that come after the last entry whose id is not above it. An equal latest with no difference gives no entries (a `PassTurn`, a rename).
- `entriesToPlayLive`: solo → every entry with events; otherwise the last entry with an `actionId` and the system entries after it, kept only if they have events.
- `countTurns`: distinct `turn` of the entries that are not system, not decisions and have an `actionId`.
- Per event: placed pieces (building, gaiaformer, lost planet, space station, satellites) fly from `box:<player>` to `hex:<id>` and their target is hidden until they land; an upgrade flies the old building hex → box, then the new box → hex; an action space gets an action token dropped on `space:…`; a tech tile flies from `tile:std|adv:<type>` to the box, then the player's `research:<track>:<race>` marker steps (glow); a federation glows `hex:` of `HexIds`, drops satellites on `SatelliteHexIds`, then the token (on `FederationTokenTaken`) flies `fedstack:<type>` → box; a booster flies `booster:<old>` box → row and `booster:<new>` row → box; resources glow the box. Every changed key glows.
- Timing: flights run one after another; each lasts `min(450, 1500 / flights)` ms with ease-in-out, so a move takes ≤ 1500 ms. Glow: `data-glow` plays a 3000 ms fade (CSS animation in `AnimationLayer`'s `:global` styles) and is removed after it; `data-outline` (a faint 1px outline) stays on the last move's keys until the next `play`.
- A flight needs both ends on screen (`findOnScreen`); with only the target on screen it drops in place (scale 1.3 → 1, fade in, 200 ms); with the target off screen nothing flies. At the end of each entry every key it hid is shown, whatever happened.
- Reduced motion: no sprites; pieces appear with the glow.
- `gameUpdated(game)`: when the tab is visible (Task 9 adds a busy check here), `diffLogs(this.game.gameLogs, game.gameLogs)`; a rollback finishes any playback and plays nothing; otherwise `finishNow()`, set `this.game`, `await tick()`, `play(entriesToPlayLive(entries, isSolo))` (`isSolo` = a player has `automa`). The view is applied at once; nothing awaits the playback.
- `play` calls `options.onEntry` for every entry it is given, at the entry's start, also with reduced motion and when no target of the entry is on screen (the announcement plays either way).

- [ ] **Step 1: Implement** the functions, `MovePlayer`, `AnimationLayer` (`position: fixed; inset: 0; pointer-events: none; z-index: 30`, below dialogs' `z-40`), `Sprite` (renders `Building`/`ActionToken`/tile/token/booster at the source rect and runs one `element.animate()` to the target rect; removes itself on finish or cancel), the markers via `{@attach animTarget(animKey.…)}`, and the store wiring.

- [ ] **Step 2: Check** — `cd Frontend/Web && pnpm check` → 0 errors; `pnpm build` → succeeds.

- [ ] **Step 3: Check in the running app with two browsers** (stack per `local-dev`, production build): `node scripts/web-play.mjs` passes. A scratch Playwright script with two players plays a mine as player 1 and on player 2's page asserts within 1000 ms: a sprite element in the layer, the target hex's `[data-anim]` gains `data-glow`; after 1600 ms no sprite and no `data-anim-hidden`; after 3500 ms no `data-glow` and `data-outline` on that hex. Player 1's own page shows the same.

- [ ] **Step 4: Check reduced motion** — the same script with `reducedMotion: 'reduce'` in the browser context: no sprite ever, `data-glow` appears.

- [ ] **Step 5: Check a rollback** — the creator rolls back from the log: the other page shows the board with no sprite and no glow.

- [ ] **Step 6: Review Focus 1 and 2** — two moves sent within 300 ms (a conversion then a pass, or a solo move followed by the Automa's): after 3000 ms no sprite and no `data-anim-hidden` remain on either page. With a 390×844 viewport scrolled to the player boxes (map off screen), a mine by the other player leaves no sprite and no `data-anim-hidden`; on desktop with the Research Board tab open, the same.

- [ ] **Step 7: Commit**

```bash
git add Frontend/Web/src/lib/game-page
git commit -m "feat(web): animate the pieces a move changed" -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```

---

### Task 7: Player-box numbers count to their new value

**Files:**
- Create: `Frontend/Web/src/lib/game-page/game-board/players/TweenedNumber.svelte`
- Modify: `players/InitializedPlayerBox.svelte` (every number of the box: resources, incomes, power bowls and Gaia area, VP, terraforming cost, navigation range, planet types, Gaia planets, sectors, gaiaformers, special actions, federations, buildings), `players/AutomaPlayerBox.svelte` (VP, cards left)

**Interfaces:**
- Consumes: `store.animation.origins` (Task 6).
- Produces: `TweenedNumber.svelte` `{ value: number; originKey?: string }` — `Tween` from `svelte/motion` (600 ms, `cubicOut`); on a change it adds a green (`value` rose) or red flash for 800 ms; with reduced motion it sets the value at once and flashes only; when `origins.get(originKey)` appears it jumps to that value and counts to `value`, then deletes the origin. Origin keys: `<playerId>:credits|ores|knowledge|qic|points`.

- [ ] **Step 1: Implement**; the power summary becomes four `TweenedNumber`s with the "(B)" marks and the "Gaia:" label as plain text around them.
- [ ] **Step 2: Check** — `pnpm check` → 0 errors; `pnpm build` → succeeds.
- [ ] **Step 3: Check in the running app** — after the other player's mine, a scratch Playwright script reads the credits number on that player's box at 100 ms (between the old and the new value, or equal to the old) and at 1000 ms (the new value), and finds the flash attribute/class set at 100 ms; with `reducedMotion: 'reduce'` the 100 ms read is already the new value.
- [ ] **Step 4: Commit** — `git add Frontend/Web/src/lib/game-page && git commit -m "feat(web): player box numbers count to their new value" -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"`

---

### Task 8: The status bar announces the move

**Files:**
- Modify: `store/GamePage.store.svelte.ts`, `status-bar/StatusBar.svelte:47-56`, the call of `play` in `gameUpdated`

**Interfaces:**
- Consumes: `MoveLine` (Task 5), `MovePlayer.play(…, { onEntry })` (Task 6).
- Produces: `store.announcement: LogEntry | null` (`$state.raw`); `store.announce(entry: LogEntry): void` (replaces the current one, clears it 3000 ms after it was set). `gameUpdated` passes `onEntry: this.announce` (Task 6's `play` calls it for every entry, with reduced motion and off-screen targets too).

- [ ] **Step 1: Implement** — the message area shows `<MoveLine entry={store.announcement} short />` while `store.announcement` is set and the bar is idle, otherwise `statusBarMessage` as today; the commands and the Actions button render exactly as today (they never wait).
- [ ] **Step 2: Check** — `pnpm check` → 0 errors; `pnpm build` → succeeds.
- [ ] **Step 3: Check in the running app** — after player 1's mine, player 2's status bar shows player 1's name and the "Built" part within 500 ms, and after 3500 ms shows what it showed before (e.g. "You should take an action"); player 2's command buttons are present during the announcement when it is player 2's turn. In a solo game the Automa's turn reads "Automa".
- [ ] **Step 4: Commit** — `git add Frontend/Web/src/lib/game-page && git commit -m "feat(web): announce each move in the status bar" -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"`

---

### Task 9: Coming back: last seen, one turn replayed, the recap

**Files:**
- Create: `Frontend/Web/src/lib/game-page/seen/SeenTracker.svelte.ts`, `Frontend/Web/src/lib/game-page/recap/RecapDialog.svelte`
- Modify: `GamePage.svelte` (visibility handling next to the live channel's), `store/GamePage.store.svelte.ts`, `animation/MovePlayer.svelte.ts` (`rebuilt` origins)

**Interfaces:**
- Consumes: `getLastSeen`, `markSeen` (Task 4), `getGameLogs` (Task 3), `entriesOf`, `countTurns`, `latestActionId` (Task 6), `MovePlayer.play/highlightOnly/clear` (Task 6), `origins` (Task 7), `announce` (Task 8), `MoveLine` (Task 5).
- Produces: `class SeenTracker` (`store.seen`) — constructed with `(gameId: string, enabled: boolean)`, `enabled` = a signed-in viewer who is a player; `busy: boolean` (`$state`: a check runs or the recap is open; `gameUpdated` then applies views without playing or reporting); `recap: LogEntry[] | null` (`$state.raw`); `check(): Promise<{ play: LogEntry[] } | null>`; `report(actionId: number | null): void`; `closeRecap(latestActionId: number | null): void`.

Rules:
- `check()` (on mount when the tab is visible, and on every `visibilitychange` to visible; never for spectators or signed-out viewers): `getLastSeen` → `null` means nothing to replay (report the latest); otherwise `getGameLogs({ gameId, afterActionId })` → `entriesOf` → keep only the entries with an `actionId` above the last-seen id and the system entries after the first of them (`LogsAfter` may return the group before) → `countTurns`: 0 → report the latest; 1 → return `{ play: entries }`; ≥ 2 → set `recap` to the entries (oldest first) and report nothing.
- 1 turn: `store.animation.play(entries, { rebuilt: true, onEntry: announce })`; `rebuilt` sets `origins` for each `ResourceChanged` (value now − the sum of the entry's amounts for that player and resource; `PowerCharged.VpPaid` adds back to points), and placed pieces start hidden and fly in, as in live play. Then report the latest.
- `report(id)`: only when enabled, `document.visibilityState === 'visible'`, not busy, and `id` above the last id reported; calls `markSeen`; a failure `console.warn`s and is retried with the next report; nothing shown to the player. `gameUpdated` reports the new latest after starting the playback.
- `RecapDialog`: `Dialog` (`size="large"`, title "While you were away", `dismissible` true), one `MoveLine` per entry oldest first, system entries as their own lines; on open `highlightOnly` the keys every entry changed (`targetsOf`); clicking a line `highlightOnly` that entry's keys; closing `clear()`s the glow and `closeRecap(latestActionId(store.game.gameLogs))`, which reports it.
- A hidden tab: `gameUpdated` applies the view, plays nothing, reports nothing.

- [ ] **Step 1: Implement.**
- [ ] **Step 2: Check** — `pnpm check` → 0 errors; `pnpm build` → succeeds.
- [ ] **Step 3: Check the routes in the running app** — signed in as a player, `markSeen` answers 204 (network tab or the remote call) and `getLastSeen` returns it after a reload.
- [ ] **Step 4: Check the recap** — two browsers: player 2 closes the page; player 1 and player 2 (through the API in the script, or player 2 in a second page opened later) play so that two turns pass; player 2 opens the game: the recap lists the missed moves oldest first with names in race colours; `[data-glow]` elements exist behind it; clicking a line leaves only that move's keys glowing; closing it removes every `data-glow`, and a reload opens no recap. With exactly one missed turn: no recap, sprites play and the status bar announces it.
- [ ] **Step 5: Review Focus 3 and 4** — player 2's tab hidden (`page.evaluate` dispatching `visibilitychange` with `document.visibilityState` overridden, or a second tab brought to front) while player 1 plays two turns: no sprite while hidden; on visible the recap opens; `markSeen` was not called while hidden. A rollback by the creator while player 2 has the page open: no sprite, no recap; the next move after it animates on player 2's page. A spectator (signed-in non-player) gets live animation and never calls `getLastSeen`/`markSeen`. An old game (Review Focus 5): opening it shows no recap error and its log lines are text.
- [ ] **Step 6: Commit** — `git add Frontend/Web/src/lib/game-page && git commit -m "feat(web): replay one missed turn or recap several" -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"`

---

### Task 10: Run the `local-ci` skill on the sides the diff selects

Base: the start commit `f36f0a447f434453788dc7e38d5435074ecc4653`. The diff selects backend, frontend and `supabase/**` (so `rls-smoke` too). Fix what fails, commit the fixes with the co-author line, rerun from the failing step.
