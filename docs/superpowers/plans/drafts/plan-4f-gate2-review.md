# Gate 2 review: slice 4f plan (the Twilight's artifacts)

Plan: .superpowers/sdd/aside/2026-12-03-lost-fleet-slice-4f-artifacts.md. Judged against the code at feat/lost-fleet-automa-ships (4c, Tasks 1-5 committed) and the 4c, 4d and 4e plans. Nothing was built or run.

## Findings, most severe first

### 1. Task 4: the "round after" checks cannot pass as written (categories 1 and 2)
The plan says both games are "played through `RuleSteps.IncomeOfNextRound(g, Race.Terrans, RoundBoosterType.TerraformActionGainCredits)`", then asks for "the same difference again in the round after" (LF-SHIP-73) and "after the income phase of the round after, 4 more" (LF-SHIP-74). Two problems:
- **The second call is refused.** After round 1's pass the Terrans hold `TerraformActionGainCredits`, and `PassActionHandler` refuses a booster that is taken ("The round booster you selected is already taken"). No rule test calls the helper twice on one game.
- **"4 more" is wrong with the helper.** `IncomeOfNextRound` starts with `SetPower(state, 12, 0, 0)` in both games, which wipes the 2 tokens of the first income. After a second call the gap in area III is 2, not 4.

**Fix:** for the round after, say: call `IncomeOfNextRound` again in both games with the same booster, one that is free in both (from the dictated list, not `TerraformActionGainCredits`). Expect the same `IncomeGained` difference for 1k1o, and exactly 2 more tokens in area III again for pwt, because the helper resets the areas. The other way: measure the cumulative 4 with `SkipToRound(3)` and no reset, and say so.

### 2. Task 5: the 7 VP check fails about 1 run in 10 (category 2)
In `AnArtifactIsOfferedWithAShuttleAndSixTokensAndAcceptedWhenPosted`, posting 4 (`AsteroidMine`) on the fixture game expects "points 7 more". `lost-fleet-2p.json` does not set `roundScoringTiles`, even with 4d's and 4e's keys, so round 1's tile is random. Task 3 makes the artifact score `GetPointsForBuildingStructure(Mine, ...)`, and `PointUtils.GetPointsForBuildingMine` adds 2 VP when round 1's tile is `PointsPerMine2`.

**Fix:** set `roundScoringTiles` in this test's create command (for example the six `Tiles` of Task 2), or expect 7, plus 2 when the view's round-1 tile is `PointsPerMine2`.

### 3. Task 3: the booster game of test (a) is under-specified (category 5)
"A game with `s.RoundBoosters` dictated and the Terrans taking `PassPointsPerMineGainOre` in the setup (`RuleGame.SkipSetup` with the default hexes and that booster)". The list the subagent is most likely to copy is 4e's `Enum.GetValues<RoundBoosterType>().Take(5)`, and that list does not hold `PassPointsPerMineGainOre`: it is member 5. `SkipSetup` also throws unless both races have hexes and a booster.

**Fix:** name the list, for example `{ GainOreGainKnowledge, GainPowerTokensGainOre, GainCreditsGainQic, TerraformActionGainCredits, PassPointsPerMineGainOre }`. Give the Terrans `1-7, 3-16` and `PassPointsPerMineGainOre`, and the Xenos `1-8, 2-10, 3-18` and `GainOreGainKnowledge`. The pass then takes a booster that is still free.

### 4. Task 7: game I's pass criterion ignores the walk's known red (category 5)
Game B carries "(two of its live checks fail on main too)", so plain `pnpm walk` exits 1 at its live call. Game I is the same walk, but its text only covers "exits 1 only because no artifact was taken". Also, an ERROR from `WALK_EXPECT_ARTIFACT` makes the first `06-round.mjs` call exit 1. `walk.mjs`'s `step()` then calls `process.exit(1)` before it prints `walk: artifacts: ...`, so that line never appears on a failing run.

**Fix:** judge game I like game B: its 20 steps pass, and the same two live checks may fail. Read the artifacts count from `06-round.mjs`'s own `artifacts: p1 <n>, p2 <m>` line, or have `walk.mjs` print the line before it exits.

### 5. Task 2: the rollback test cites the wrong evidence (category 5, the assumption itself holds)
"I1-0 is in reach of 1-7 with their starting Q.I.C., as slice 4d's rollback test has it for the same space". 4d's `ARollbackReplaysTheTileItsStepAndItsMine` is a solo game with the Rebellion on I1-0.

**Fix:** cite the committed `Backend/Test/Rules.Test/LostFleet/ExploreSpaceshipTests.cs` instead. Its class summary says "the Twilight on I1-0, 2 spaces from the Terrans' 1-7". Its rollback test (around l.357-372) has the Terrans explore the Twilight from 1-7 with their starting Q.I.C. on `StartLostFleet(Terrans, Xenos).SkipSetupWithDefaults()`, with no arranged position.

### 6. Task 1: wrong wording about `_nPlayers` (category 5, low)
"`_nPlayers` counts the seats". In `BoardRandomizer`, `_nPlayers = _playerIds.Length` counts the Automa in a solo game (the shape comment says so). It does no harm, because the solo game has no Twilight.

**Fix:** reword to "2 in a 2-player game; the solo board has no Twilight".

### 7. Repo rules (category 4, informational)
- dev-flow wants each task's own check to be a narrow command. Tasks 1-4 deliberately run the whole Rules, Engine and Server suites, and the plan gives the reason. That is acceptable, and it is not local-ci.
- The api-contract line is present on Tasks 1, 2, 4 and 5. Tasks 3, 6 and 7 change no contract.
- The last task runs `local-ci`, after the coverage step.
- Every commit message ends with the co-author placeholder.

### 8. Rulebook (category 3, no contradiction)
- **Call 1.** It takes away the choice LF p.9 gives ("any combination of Areas I, II, and III"). The plan says so and leaves it to the owner. Removing from I first is never worse for the player, so it is acceptable as a call.
- **Call 7.** The pwt picture (III +2 above the income hand) supports reading it as new tokens placed in area III.
- The thirteen effects match LF p.15 and the pictures I opened (1k1o, 3k1q, deep, planet, gaia, fed, pwt).

No spec requirement is missing, and no task does work the spec does not ask for.

## Verified and found correct
- **The I1-0 assumption.** I1-0 is 2 spaces from 1-7 on this board. The Terrans' range is 1, and each Q.I.C. adds 2. `RaceUtils` gives the Terrans 1 Q.I.C. and power 4/4/0. Exploring costs them 5 of their 10 VP (`ExplorationCost`, `StartingVPs = 10`). They keep 8 tokens, so they can pay 6. The fixture `lost-fleet-2p.json` lays the same map as `Boards.LostFleet(2)` and seats the Xenos (6) first, then the Terrans (1). The Xenos reach the Twilight from 2-10 with their starting Q.I.C. (the same test proves it). So game I's start hexes work.
- **LF-SHIP-63 hexes.** Read from `MapData.json` and `LostFleetMapBuilder` (turn mapping `(index - turn) mod 3`): 11a-0 is a protoplanet, 11a-1 asteroids, 12b-1 asteroids, 13a-2 Transdim, I2-0 asteroids.
- **Interfaces the plan relies on**:
  - `PowerTokensCost.Remove` takes area I, then II, then III, and the Taklons' brainstone only for the last token. `CanPayCost` refuses a brainstone in the Gaia area or one that left the game. A token in the Gaia area is never taken.
  - `CheckTheTurnAllowsTheAction` gives both messages, and 4d's change applies only when the owed moves hold `PassTurn`. Twilight space 3 is the range boost for 1 knowledge, which owes ColonizePlanet, StartGaiaProject or ExploreSpaceship.
  - `ActionEffectsApplier`'s order, the reflection lookup of handlers, `RecordEvent(ActionId, ...)`.
  - The four `HasLostPlanet` mine counts the plan names (booster, `PointUtils.CountElements`, `GameManager`'s `CountElements`, `Immediate2PointsPerMine`). The 6 VP of a protoplanet is in `ColonizePlanetActionHandler`, not in `PointUtils`. The Geodens' 3 knowledge has the source "Planetary Institute".
  - `RescoreOwnToken` with `fromQicAction`: no round-tile bonus.
  - `IncomeSource` and `IncomeType` append points. 4d and 4e add no member to `ActionType`, `MoveEventKind` or `IncomeSource`.
  - `DictatedSetupValidator`'s structure, and the shape's `Interspace.Ships` holds "Twilight" only for 2 players.
  - The stored-members guard skips classes the baseline does not know, such as `ShipState`.
  - The catalog guard scans only Engine and Server.
- **Every file, test helper and script the tasks name exists**: `SetPower` with its Gaia argument, `PassUntilTurnOf`, `FreeBooster`, `SkipSetup`, `SkipToGameEnd`, `GameAtAction`, `TechSteps.GiveAdvancedTile`, `PutAShuttle`, `InDevelopment_AnIllegalSetupIsA400WithItsReason`, the website files, the walk scripts, `pnpm walk:full`, `recording:add`, `rules:coverage`. The pictures exist at their sizes: 13 artifacts at 344x265, the Twilight at 1165x377 with four ovals and six crossed tokens. The plan's starting percentages fit them.
- **Task order.** No task depends on a later one. Each "not available yet" row is removed by the task that implements it. The checklist ids LF-SHIP-55 to 74 follow 4d's LF-SHIP-54.
