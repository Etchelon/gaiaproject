# Gate 2 review: slice 4e plan (extension and Economy tile)

No blocker. Every file, symbol and command the tasks name exists in the code or is promised by the 4c or 4d plan. No task depends on a later one. Findings, most severe first.

## 1. Tasks that cannot be done as written

None found.

## 2. Verifications that do not prove their step

**2a (Task 2, LF-BOARD-07; medium): the gray-token refusal is an exception, which clashes with the Global Constraint.** In the base engine a federation token that is already gray is not refused by `Validate`. `ResourceUtils.ApplyCost(UseFederationTokenCost)` calls `First(...)`, which throws. TILE-ADV-03 asserts that text: `g.Refuses(..., "no matching element")`, and that refusal is not `Clean`. The Global Constraint says a refusal is "never by an exception", and LF-BOARD-07 says only "the texts TILE-ADV-03 and TILE-ADV-04 assert". So a subagent may do one of two wrong things: assert `Clean` (the test fails), or add a clean token check to `Validate` (TILE-ADV-03's text changes, and the plan forbids editing that test).
Fix: in Task 2 say exactly this: the gray-token case is asserted with `g.Refuses(Race.Terrans, ..., "no matching element")` and without `Clean`, as TILE-ADV-03 does. The no-standard-tile case uses `"do not have tile"` and is clean. `Validate` gets no token check in this slice. Add a sentence to the Global Constraint that excepts this inherited base behaviour.

**2b (Tasks 2 and 3; informational): some rule tests pass before the change.** `TheSixTilesOfTheResearchBoardStillNeedTheirLevel`, `TheOtherLevelsEarnWhatTheBoardPrints` and `ReachingLevelThreeStillChargesThreePower` are guards of unchanged behaviour, not proof of the change. That is right for rules that say "unchanged", but the "FAIL (compile error)" steps should not be read as proving them.
Fix: one line in each task's Step 3 saying that these are guards.

## 3. Spec coverage and rulebook

- **3a (Task 6; low): the power side may never reach the robot or the recordings.** Game B is created without a setup, so its side is random. Games D to G use the solo fixture, which is the VP side. Only Task 5's one look, (b), shows the power side.
  Fix: run game B with `WALK_SETUP=scripts/fixtures/setups/lost-fleet-2p.json` if its opening still passes that way. Otherwise list "the power side in a recorded game" with the items owed under (b).
- **3b (Task 6; low): the spec says each slice adds a recording.** "Tests and the robot" says each slice "records at least one expansion game with the robot and adds it". This plan replaces five recordings and adds none.
  Fix: state that reading (replacing them with games that carry the new pieces satisfies the rule), or add one recording.
- **3c (Task 1, LF-BOARD-02; nit): the solo source is weak.** The quote from LF p.11 ("variable setup for 2 players on page 4") is about the map layout. The text that rules out the shuttles side in a solo game is on LF p.10: "the latter condition only applies in 3- and 4-player games".
  Fix: add LF p.10 to that row's source.
- No stated rule contradicts the rulebook. Checked:
  - LF p.5: the 25 VP side with 2 players, the 3 shuttles side with 3 or 4, and a random seventh tile.
  - LF p.10: the first condition is replaced; the token and the covered tile remain.
  - LF p.6: the tile covers the income of levels 3 and 4, and its side is random.
  - The eight numbers in the table, against `EconomyPower.webp` and `EconomyVP.webp` (both viewed): the power side is 1/2/3 and 2/2/2, the VP side is 1/3/1VP and 2/4/1VP.
  - The board's levels 1 to 4 in `IncomeUtils.FromEconomyTrack`.
- Every spec item of 4e is implemented or owed with a reason: State, setup, taking the tile, the Economy tile, the website, the dictated setup (the extension's side is owed to slice 9), and the robot targets (owed). No task goes beyond the spec.

## 4. Repo rules

- **4a (Tasks 1 and 3; low): no `api-contract` line for the stored-format changes.** Both change the document stored in `games.state`: Task 1 adds `LostFleetState.Extension`/`EconomyTile`, and Task 3 adds `PointsIncome` to `Income`'s `[JsonDerivedType]` list. Section 3 of the `api-contract` skill names the incomes family. Only Task 4 has the line.
  Fix: add the line to Tasks 1 and 3, or add one sentence saying why the stored document is not "a model mapped to a table" here.
- **4b (Tasks 1 to 3; nit): the per-task check is the whole suite.** Step 5 of each runs the whole Rules, Engine and Server suites. dev-flow asks for the narrow command per task, and the Global Constraint says "the narrow command its steps name". The broader run is justified by the recordings, but the two statements disagree.
  Fix: reword the constraint, or keep the narrow class filter and one Server.Test run.
- Present and correct: the last task runs `local-ci` with base `START_COMMIT` on a clean tree; every commit message has the co-author line (Tasks 5 and 6 say so in words); commits are never `--no-gpg-sign`; the branch and target are right, and nothing is pushed.

## 5. What a subagent seeing only its task could misread

- **5a (Task 2): `ReadyForATile(g, race, points)` has no hex.** LF-BOARD-08 needs the Xenos' "first starting mine". In this game the Xenos place three mines (`ScenarioSelfTests`): `1-8`, `2-10`, `3-18`. `3-18` touches `3-16`, so the Terrans' upgrade gives the Xenos a power offer, and the Xenos' upgrade on `1-8` gives the Terrans one.
  Fix: make the signature `ReadyForATile(g, race, hex, points)` and name `3-16` and `1-8` in the task.
- **5b (Task 2): define "offers" in `ExtensionHolding`.** "No research area offers the same tile" should mean: no track has that `AdvancedTileType` with `IsAdvancedTileAvailable` true. `ATileOfferedByAResearchAreaIsNeverTheExtensions` depends on that reading.
  Fix: put that sentence in its summary.
- **5c (Task 3): `s.RoundScoringTiles = { ... }` is not valid C#.** Write `new[] { ... }`. Checked: `TerraformActionGainCredits` is the 4th of the first five boosters, so nobody holds it after the defaults take the first two, and the six round tiles are all base members.
- **5d (Task 1): a possible overload clash.** With 4d's `StartLostFleet(DictatedShip[] ships, params Race[])`, the new `StartLostFleet(Action<DictatedSetup>, params Race[])` makes a call with a `null` first argument ambiguous.
  Fix: one line telling the implementer to grep 4d's tests for such a call.

## Verified and found correct

- The files, symbols and helpers exist: `BoardRandomizer` (ResearchBoard before RandomizeShips), `DictatedSetupValidator`, `ChooseTechnologyTileActionHandler` (`IsAtLevelFourOrFive`'s `Tracks.Single` would throw for the extension's tile; HandleImpl's token cost, gains and free step follow from `Advanced`), `AcquireTechnologyTileEffect`, `IncomeUtils` (`IncomeVariationEffect` is the only caller of `UpdateIncomeFrom`), the income phase in `GameManager.PerformUpkeep`, `ApplyIncome`, `PointsGain(int, string)`, `ActivePlayerResolver` (ChooseTechnologyTile case), `PlayerViews.Income`, `TechSteps` (internal, same assembly), `RuleSteps.IncomeOfNextRound`/`IncomeGained`, `ShipActionTargetTests.AnswerOffers`, `ShipActionTests.WithShuttle`, `IllegalSetups` with its `players` column, Server `ExploreSpaceshipTests`/`DictatedSetupTests`, the fixtures (neither dictates `advancedTiles`, so tile 3 is legal), the overlay pictures and their sizes, `fromDecision(playerId, game, decision)`, `AdvancedTechnologyTile.svelte`, `animKey.advancedStack`, the walk scripts and their `PREFERENCES`.
- The enum values the tests rely on: ActionGain1Qic5Credits 0 (among the first six, so the "twice" row works), Immediate2PointsPerMine 3 (the fixtures' tile), Passive3PointsPerTradingStation 14 (outside the first six). `IsInPlay` answers false for an undefined value. The website has no `IncomeType` mirror.
- The stored format: `StoredMembersBaselineTests` exempts classes the baseline does not know (ScoringBoardExtension, PointsIncome). `UpdateIncomeFromEconomyTrack` filters by source, so a PointsIncome is replaced with the rest. Recordings store the created document, so a different random draw cannot change a replay. `PlayerState.Clone` clones its incomes.
- The arithmetic of the test expectations: LF-BOARD-05 (one mine after the lab, so +2), the `APlayedStep` difference (0, 1, 0, 0, -2) with +1 VP, the 9/3/0 charge, the PI's 4 power plus 1 token forcing the sort.
- The interfaces of 4c and 4d match what 4e consumes: the `StartLostFleet`/`StartLostFleetSolo` signatures, `Boards.LostFleetShips`, the first message "(the Ships view has more)", `ShipPiecesTests`, `WALK_PREFER=ship-pieces`, and the five recordings with their commands.
- The order of the tasks and their interfaces, and the website's view switch (the workflow opens the Research Board; author's call 9).

Nothing was changed except this file; nothing was built or run.
