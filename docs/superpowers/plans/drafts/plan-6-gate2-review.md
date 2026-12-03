# Slice 6 (base factions) plan: Gate 2 review

Plan: .superpowers/sdd/aside/2026-12-03-lost-fleet-slice-6-base-factions.md. I changed no file and ran no build or test. Only this report file was written.

## Findings, most severe first

**1. Task 5: the Server.Test games have a random turn order, so the tests that need a given faction first will fail about half the time (category 5/2).**
The plan says to create each game "as ShipActionTests creates its game". That command sends `"turnOrderSelectionMode":0`, which is `TurnOrderSelectionMode.Random`. `GameManager.CreateGame` assigns the dictated factions by seat and then calls `RandomizePlayersOrder` (GameManager.cs ~292-299). So "the Gleens the first player of round 1" (TheGleensActionIsOfferedShownAndPlayed, and the two tests built on "the same game") and "the Xenos first" (TheXenosExchangeIsReadFromItsNumber) hold only half the time. The test's own "asserts the active player's faction" then fails at random. ShipActionTests avoids this because it works with whoever is active.
**Fix:** in Task 5 Step 1, require `"turnOrderSelectionMode":1` (Assigned) in the create command. Seat order is then the order of `factions`, as `RuleGame.StartLostFleet` already relies on. Keep the assertion of the active faction.

**2. Tasks 6 and 7: the side `SoloAndTwoPlayers` is 0, which JavaScript treats as false (category 5).**
Every game possible before slice 9 sends `lantidsInstituteTile: 0`. A subagent writing `{#if player.state.lantidsInstituteTile}` in PlayerBoard.svelte (Task 6: "with player.state.lantidsInstituteTile there") would never draw the tile. The same happens with a truthy check in common.mjs (Task 7). The robot's `[data-lantids-institute="0"]` check would catch it in Task 7, but only after Task 6 has been committed.
**Fix:** write "present means `!= null` (0 is a real side)" in Task 6's Produces and in Task 7's common.mjs bullet.

**3. Task 5: TheGleensActionIsOfferedShownAndPlayed has conditional expectations, so part of it cannot fail (category 2).**
The test says ExploreSpaceship is offered "when a ship is in reach" and StartGaiaProject "when one can start". A subagent can only decide those conditions from the engine, or leave them out, and then an offer missing from the owed moves passes.
**Fix:** arrange the position in storage. Put the Gleens' mines on 1-8 and 2-10: the Eclipse on I5-0 is 1 space from 1-8. Give them no Gaiaformer. Then assert exactly {ColonizePlanet, ExploreSpaceship, Conversions}.

**4. Task 5: the wording about `"expansion":1` points to the wrong place (category 5).**
"base-2p.json without `"expansion":1`" is misleading. base-2p.json has no such key: the key sits in the options of ShipActionTests' create command. Also, ShipActionTests' setup loop asserts the three ships after setup, and that fails in a base game.
**Fix:** "the create command of ShipActionTests with `"expansion":1` removed from its options and base-2p.json as `setup`; leave out its assertion on the ships for the base game."

**5. Task 2: the starting positions in the tests are arranged, but the plan does not say so (category 5).**
In `StartLostFleet(Xenos, Terrans).SkipSetupWithDefaults()` the Xenos pick their booster second and get GainPowerTokensGainOre (slice 5's LostFleetBoosters order). Round 1's income then leaves them with neither 4 ore nor power 2, 4, 0. The tests say "the Xenos with 4 ore and power 2, 4, 0", "2 ore, 0 credits, power 0, 0, 0", and so on. Only the contrast with "no arranged state" in ARollbackReplaysTheExchange hints that these are set with `g.Edit`.
**Fix:** add "(arranged with g.Edit)" to the test notes of Task 2.

**6. Task 1, LF-BASE-04: comparing with plain System.Text.Json is fragile (category 5, low).**
Plain System.Text.Json also writes the getter-only (computed) properties of PlayerState.
**Fix:** use `GameDocumentSerializer.ToJson(state)`, which is public and generic. It is the stored format, with `$type` on incomes, so the comparison sees exactly what a game stores.

**7. Repo rule deviation (category 4, low, stated on purpose).**
dev-flow asks for a narrow check per task. The plan runs the whole Rules, Engine and Server suites in Tasks 1 to 5 and gives a reason for it. The co-author line, the api-contract lines (Tasks 2, 3 and 5) and local-ci as the last task are all present. Nothing else is missing.

**8. Robot coverage (category 3, low).**
None of the four new fixtures seats the Ivits or the Bescods. Their branches of the factions check in common.mjs therefore never run in this plan. The rule tests prove the rule, so this is acceptable. Optionally, add a base and a Lost Fleet fixture with `[7,9]` to the unrecorded walk runs. In game M the Eclipse is 1 space from 1-8, so it is reachable without the special action. If the walk explores the first ship offered, it may never use the +2. Prefer the Rebellion (3 spaces from 2-10) when both are offered.

**9. Stale note for Task 8 (low).**
The COVERAGE-EXCEPTIONS row for `RaceUtils.GetRaceActionInfo` names `GameInfoViews` as a caller. Only ActivePlayerResolver calls it. Task 5 changes its signature. Task 8 Step 1's "a note ... is corrected" covers this, but it is worth naming in that step.

No task depends on a later one. Every file, symbol and command the tasks name exists, or is produced by 4e, 4f or 5 as their plans state. I found no rule that contradicts the rulebook.

## What I verified and found correct

- **Board table:** every row of "The board the tests play on" matches the real map: the planet types (Desert, Transdim, Ice, Desert, Terra, Titanium) and all 21 distances. I read hex row and column from the recording `solo-explore-lost-fleet`, made from `lost-fleet-solo-planets.json`. Its sectors and deep space are the same as `Boards.LostFleet`, and its ships stand on I1, I3 and I5. I measured with the engine's own `AutomaSelection.Distance` formula. The two are consistent with MapSpacesTests (I5-0 is next to 1-8 and 7outlined-18; I1-0 is 2 spaces from 1-7; I3-0 is next to 1-18).
- **Gleens' numbers:** range 1 at Navigation level 1, 0 Q.I.C. and 5 ore (RaceUtils, GleensTests). Their reach with and without the action matches each test in Task 3.
- **Starting state and incomes:** `Factory.InitialPlayerState` has exactly 3 engine callers (CreateGame, RaceSelectedEffect, AuctionEndedEffect); RuleGame.StartLostFleet goes through CreateGame. `UpdateIncomeFrom(Base)` throws, and every other source filters only its own incomes, so a Base token income survives. The base values of the Ivits (2/4), Bescods (1 knowledge) and Lantids (4/0/0, no token) are as the plan says.
- **Enums:** `Conversion` ends at TaklonsBrainstoneToCredits = 20, so the new member is 21. `ActionType` ends at ShipAction. 4f appends ExamineArtifact and no other plan appends to either enum. The Race numbers in the fixtures and the walks are right.
- **The booster pattern exists as described:** `SpecialActionUsedEffect(null, RaceAction)`, `RangeBoostGain`, `PassTurnToPlayerEffect(id, List)` and `HasUsedRaceAction`, which is reset each round.
- **Refusals and messages:** GameManager's `[RaceAction]` refusal ("reserved for race"); the turn check's messages ("explore the spaceship", "already taken"); the handlers' "out of range", "not in range" and "The spaceship is out of range."; the race check of ConversionsActionHandler. All are InvalidActionException, so they are clean refusals. Explore, Gaia project and mine all clear the range boost.
- **ColonizePlanetActionHandler:** its Lantids lines (`_isLantidsParasiteMine && hasPlanetaryInstitute`) are as described. Granted mines also go through `ColonizePlanetAction`, so author's call 4 holds.
- **Server side:** `SomePlanetMightBePaid` and `SomeShipMightBeExplored` have the signatures the plan uses. The owed-move branches and their descriptions ("should colonize a planet", "should explore a spaceship") are as described. The race-action description is `{RaceId} - {Name}`, so "Gleens - +2 Range" is right. The ActionReader Bescods case is the pattern for the new case. A player has 2 shuttles in a 2-player game.
- **Website:** fromRoundsAction, getMessage, the ConversionsDialog reducer that throws, powerMoved for tokens from Removed, `store.game.expansion`, the generic RaceAction handling in ActionSpace, and PlayerBoard drawing the Boards_rework pictures all exist as described.
- **Stored format:** StoredMembers baseline allows a new class (GleensBoostRangeAction) without an edit.
- **Recordings:** the Lost Fleet recordings hold only the Firaks, Xenos, Terrans, Geodens and Itars, and their replay starts from the stored documents. Step 0 of Task 5 will pass and no recording should change.
- **Rulebook:** the text of LF p.8 and p.11 matches the plan's quotes. LF p.16 holds only faction names in the text copy. The author's calls do not contradict the owner's settled rulings.
- **Branch chain:** the chain (4d, 4e, 4f, 5, 6), the LF-BASE ids and the placement after `### Tiles` agree with the 4e, 4f and 5 plans.
