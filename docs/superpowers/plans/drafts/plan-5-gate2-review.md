# Gate 2 review: Lost Fleet slice 5 (new tiles) plan

The plan can be carried out. Nothing blocks it outright, no rule contradicts the rulebook, and the spec is covered. The findings below are ambiguities and weak checks, most severe first.

## 1. Tasks that cannot be done as written

None. Every file, symbol, helper and command the tasks name exists in the committed code (4d Task 1) or is promised by the 4e/4f plans with the same signature: `StartLostFleet(Action<DictatedSetup>, …)`, `ExtraAdvancedTile`, `LostFleetExtensionTile`, `DeepSpaceSectorsColonizedBy(game, playerId)`, `ArtifactRules.PlanetOf/Mines`, `PlayerState.Artifacts`, and the 4f artifact handler calling `GetPointsForBuildingStructure(Mine, …)`. No step depends on a later task.

## 2. Verification that does not prove the step

- **Task 1, `TheBoardHoldsThePlanetsTheTileTestsUse`.** The header says "Task 1 states them in a test, so a change of the board fails there". The test only checks planet types, tile kinds and the 8 asteroids. It never checks the distances that Tasks 3, 4, 5 and 7 depend on. I computed them all from `MapData.json` and they are correct today:
  - 1-10↔1-7 = 1
  - 2-17: 3 from 1-7, 4 from 3-16
  - I2-0, 4-0 and 3-14 to 3-16 = 1
  - 12b-1 / 12b-0 to 3-16 = 3 / 2
  - I4-0↔5outlined-0 = 1
  - 4-0, 7outlined-12, 2-0, 6outlined-14 to 3-16 = 1 / 7 / 8 / 9

  *Fix:* assert these distances in the same test with `AutomaSelection.Distance`, which is public today. Task 5 moves it to `MapService.Distance`.
- **Task 2, `TheAutomaHoldsANewBoosterAndGainsNothing`.** The test checks only that round 3 is reached and that the Automa holds one of the five boosters. "Gains nothing" is never checked. *Fix:* assert that each Automa pass adds only `AutomaRules.PassVp` of that round's tile (with `WithDifficulty`), or rename the test.
- **Task 4, row LF-TILE-10** ("…a planet type **and an asteroid**…"). The row is marked `tested` in Task 4, but only its planet-type half is tested there; the asteroid half comes in Tasks 5 and 7. *Fix:* add the row in Task 4 and mark it `tested` in Task 5, or split it into two rows.

## 3. Spec and rulebook

- I checked every rule in "The rules of this part" against `.rulebook/lost-fleet.txt` (LF p.3, p.4 special note, Appendices III, IV and V, the Appendix VII artifact text) and found no contradiction.
- The numbers the plan reads from the pictures are right. I opened each picture:
  - Automa VP: RNDlab 4/8, RNDsec 3/6, RNDtyp 4/6.
  - Neutral counts: FINast 3, FINdsp 3, FINdst 8, FINtyp 5, FINtypLF 6.
  - Advanced tiles: ADVact is the green Q.I.C. octagon with 4 VP; ADVter 2; ADVpiaV 6; ADVdspV 4; ADVdspP and ADVastP are pass tiles worth 2.
  - Boosters: BOOgfm gives 3 VP and 1 ore; BOOgpr charges 2 power.
- Every spec requirement for slice 5 has a task: the four tables, the draws, the revised pictures, the neutral 6, the asteroid minimum with its all-sides test, the dictated setup, and the recordings.
- One spec target is moved to slice 9 openly in the header: each new booster *held* by the robot. The recordings J and K put all sixteen tiles in play but do not hold each booster. This is acceptable as written.

## 4. Repo rules

- The api-contract line is present in Tasks 2, 3, 4, 5 and 7, and those are the right tasks. Tasks 1, 6 and 8 change no contract. The last task runs `local-ci`. Every commit message ends with the co-author line.
- **Deviation from dev-flow Stage 2.** dev-flow says "Each task's own verification is the side's narrow command … not the whole run". Tasks 1–7 run the whole Rules, Engine and Server suites on purpose. The reason given is sound: random draws can now reach any earlier Lost Fleet test. The controller should accept this knowingly, or keep full runs only in Tasks 2, 4, 5, 6 and 7, the ones that widen a draw or change the draw order.
- **Task 5 Files** omits `Logic/Automa/AutomaChoices.cs`, which the task changes (it adds a comment). Add it.

## 5. What a subagent seeing only its task would misunderstand

1. **"Booster N" uses two numberings.**
   - RB p.23 numbering: Task 2 Step 2 says "booster 4 (`TerraformActionGainCredits`)", the `TileSteps.Start` summary says "booster 1 / booster 2", and the existing test is `BoosterFoursAction…`.
   - LF p.14 numbering: the Task 3 title "Booster 4's special action", author's calls 1 and 2, and LF-TILE-05 all mean `GaiaProjectActionGainPower`.

   *Fix:* write the member name, or "new booster N", everywhere.
2. **Task 3, `WithoutAGaiaProjectToStartTheBoosterIsRefusedAndStaysUnused`.** "A mine on 4-0 is accepted" gives no resources. A Titanium mine costs the Terrans 7 ore (2 steps × 3 + 1), which round-1 income may or may not cover. The sibling test says "(ore and credits given)". *Fix:* say the same here.
3. **Task 7, `SixVpForEachInstituteAndAcademy`.** "With neither (two mines and the lab of the helper)" is wrong: `TakeAdvancedTile` turns the mine on 1-7 into a trading station and then a research lab, so the Terrans have one mine (3-16) and the lab. *Fix:* the wording; the assertion of 0 stands.
4. **Task 7, `GetPointsForTerraformingSteps`.** Say that it keeps the source text `"Scoring tile"` and the position of today's round-tile gain in `ColonizePlanetActionHandler`. Otherwise every base recording that has a terraforming tile changes its log, against the rule that no recording is re-recorded.
5. **Task 9, game K.** The comment says "the booster's Gaia project on 1-10", but the walk clicks "the first hex offered". With their starting Q.I.C., 2-17 (3 from 1-7, one Q.I.C.) is offered too, and the order of `TransdimPlanetsInReach` is not defined. *Fix:* have `booster-action` prefer an offered hex whose `requiredQics` is 0, or drop "on 1-10".
6. **Task 1, `TileSteps.Start(Action<DictatedSetup> dictate = null)`.** Pass `dictate ?? (_ => { })` to 4e's overload. 4e invokes `dictate`, and its plan warns about bare `null` arguments.
7. **Task 3** names the comments that say only the T F Mars sets the mark in two places. `ActivePlayerResolver` holds two more: the `Debug.Assert` message in the `StartGaiaProject` case and the summary of `GetInstantGaiaProjectAction`. List them too.

## Verified and found correct

- **The test board.** I rebuilt `Boards.LostFleet(2)` from `MapData.json` with `LostFleetMapBuilder`'s turn rule. Every space in the plan's table holds what it says:
  - Transdim on 1-10 and 2-17.
  - Titanium 4-0 / 3-10 / 2-0, Oxide 4-4, Ice 3-12, Volcanic 1-17, Gaia 3-6, Desert 6outlined-15, Terra 4-15.
  - 3-14 and 12b-0 empty.
  - Asteroids on I2-0, I6-0, 11a-1, 12b-1, 13a-1, 14b-2, 16b-1 and 16b-2: 8 in all. Protoplanets on I4-0 and 11a-0.
- **The asteroid arithmetic.** It matches the faces: a minimum of 5 exactly with 12a, 15a and 16a, then 7 after turning 16; 7–9 with 16b. Over 200 draws, the two random-draw tests fail with probability below 1e-6 when the change is missing.
- **The fixture games.**
  - The default boosters give the Xenos `GainOreGainKnowledge` and the Terrans `GainPowerTokensGainOre`: picks go in reverse turn order, taking the first free booster.
  - `ShipActionTests`' setup loop gives booster 13 to the first player when `roundBoosters` is `[0,13,1,2,3]`.
  - 1-7 is 3 spaces from the Xenos' 1-8, so `TakeAdvancedTile` raises no power offer.
- **Expected VP in the tests.**
  - Terrans' steps: Titanium 2. `nSteps` counts free steps.
  - Ship space costs: T F Mars space 1 is 2 Q.I.C. for 2 + standard tiles; Eclipse space 2 is 3 power and 2 knowledge; Twilight space 2 is 3 power and 2 ore.
  - Final scoring: ranks 18/12/6 with ties averaged; the satellites tile gives 9 + 9 against the neutral player's 8.
- **Code facts the plan relies on.**
  - `UpdateFinalScorings` keeps a private copy of the count and the ranking, which Task 5 can remove.
  - The `GetValues` hits are exactly the files Task 1 names.
  - `CatalogGuardTests` scans only Engine and Server.
  - Replays load the recorded game document, so the new draws cannot change an existing recording.
  - `ActionEffectsApplier` applies `ShipActionMarkEffect` for any action.
  - `IncomeUtils.FromBooster` throws on an unknown booster; `PassVp` and `ObjectiveNoun` fall back without throwing.
- **Pictures and website.** All 25 picture files exist. The five picture tables are the only places that name a tile picture, and every user of the three revised components lives under `game-page`.
