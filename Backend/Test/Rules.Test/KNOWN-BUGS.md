# Known bugs

## Broken

A rule test that shows the engine breaking a rule keeps its rulebook values and carries `[Trait("Status", "KnownBug")]`. One row per rule, in the order of the checklist.

| Id | What the rulebook says | What the engine does | Test |
|----|------------------------|----------------------|------|
| SETUP-16 | A faction cannot be chosen when the other faction of its double-sided board is already in the game (RB p.2, p.19) | `SelectRaceActionHandler` refuses only the very same faction: the Lantids can be chosen after the Terrans | `FactionSetupTests.TheOtherFactionOfAChosenFactionBoardCannotBeChosen` |
| SETUP-35 | The neutral player of the final scoring is added only with 1 or 2 players (RB p.7) | `PointUtils.ProcessFinalScoring` adds it whenever there are fewer than 4 players, so 3-player games have one too | `StartingStructuresTests.ThreePlayerGameHasNoNeutralPlayer` |
| VAR-06 | In the auction each race goes to the player with the highest bid | `BidForRaceActionHandler` accepts any bid, also one lower than the current bid, and gives the race to the latest bidder | `AuctionTests.ABidNotHigherThanTheCurrentOneCannotTakeTheRace` |
| VAR-10 | Every player starts with the chosen number of VP | `GameManager.CreateGame` makes the states of randomly dealt races with 10 VP, ignoring `StartingVPs` (free choice and the auction honour it) | `GameCreationTests.RandomRacesStartWithTheChosenVictoryPoints` |

## Not implemented

A rule the engine does not implement at all has no test; its checklist row is `not-implemented`.

| Id | What the rulebook says |
|----|------------------------|
| SETUP-03 | The first game's 2-player board has the fixed layout of RB p.4 (the app has no first-game mode: `CreateGame` ignores `GameOptions.MapShape` and always builds the variable board) |
| SETUP-04 | The first game's 3- and 4-player board has the fixed layout of RB p.4 (the app has no first-game mode: `CreateGame` ignores `GameOptions.MapShape` and always builds the variable board) |
| SETUP-30 | In the first game the starting mines go on the planets RB p.7 shows for the player count (the app has no first-game mode: `CreateGame` always builds the variable board and players place their mines freely, the RB p.19 rule) |
