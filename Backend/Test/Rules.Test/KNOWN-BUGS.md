# Known bugs

## Broken

A rule test that shows the engine breaking a rule keeps its rulebook values and carries `[Trait("Status", "KnownBug")]`. One row per rule, in the order of the checklist.

| Id | What the rulebook says | What the engine does | Test |
|----|------------------------|----------------------|------|
| SETUP-16 | A faction cannot be chosen when the other faction of its double-sided board is already in the game (RB p.2, p.19) | `SelectRaceActionHandler` refuses only the very same faction: the Lantids can be chosen after the Terrans | `FactionSetupTests.TheOtherFactionOfAChosenFactionBoardCannotBeChosen` |
| SETUP-35 | The neutral player of the final scoring is added only with 1 or 2 players (RB p.7) | `PointUtils.ProcessFinalScoring` adds it whenever there are fewer than 4 players, so 3-player games have one too | `StartingStructuresTests.ThreePlayerGameHasNoNeutralPlayer` |
| TURN-04 | A turn is a single action, followed only by free actions (RB p.10, p.16) | `GameManager.HandleAction` checks only that the player is active: after a main action, while the player has the `PerformConversionOrPassTurn` decision, a second main action (a second research step) is accepted; only the website (`ActivePlayerResolver`) stops offering it | `RoundStructureTests.ASecondActionInTheSameTurnIsRefused` |
| POWER-15 | A player with too few VP for a whole offer spends what they have and charges accordingly: 1 VP charges 2 power, 0 VP charges 1 (RB p.17) | `PowerManagementUtils.ChargeablePowerByPlayer` returns `Points - 1` when the VP fall short (0 with 1 VP, so no offer at all) and offers nothing above 1 power with 0 VP | `ChargePowerTests.WithTooFewVictoryPointsThePlayerChargesWhatTheirPointsPayFor` |
| FREE-03 | Free actions only in one's own turn: not while answering a power offer, not in another phase (RB p.16) | `ConversionsActionHandler` checks neither the phase nor the decision pending: a player answering a `ChargePowerDecision` or a `SortIncomesDecision` (income phase) is the active player and converts freely | `FreeActionTests.FreeActionsCannotBeTakenWhileAnsweringAPowerOffer`, `FreeActionTests.FreeActionsCannotBeTakenInTheIncomePhase` |
| ACT-MINE-11 | Range is counted from the player's planets; a satellite, standing in empty space, is no starting point (RB p.11) | `MapService.GetHexesReachableBy` counts range from every hex holding one of the player's structures, satellites included (it only drops satellite hexes as targets), so a satellite next to a planet puts it in range 1 | `MineRangeTests.ASatelliteIsNoStartingPointForRange` |
| ACT-MINE-21 | Only the faction owning the Gaiaformer on a Gaia planet can build a mine there (RB p.11) | `ColonizePlanetActionHandler` treats any gaiaformed Transdim planet as free and in range for every player (`_isGaiaformedTransdim` ignores the Gaiaformer's owner), so an opponent builds a mine under the Terrans' Gaiaformer for the mine's cost alone | `GaiaPlanetMineTests.OnlyTheOwnerOfTheGaiaformerCanBuildAMineUnderIt` |
| RESEARCH-11 | The Lost Planet goes on a space with no planet, satellite or space station (RB p.22) | `PlaceLostPlanetActionHandler` checks only that the hex has no planet and no Ivits space station: a space holding a satellite takes the Lost Planet | `LostPlanetTests.TheLostPlanetCannotGoOnASatellite` |
| ACT-POWERQIC-13 | A terraforming power action is a Build a Mine action and cannot be combined with another action (RB p.23) | `PowerActionHandler` hands the turn back with `ColonizePlanet` as the only possible action, but `GameManager.HandleAction` does not check the possible actions (the cause of TURN-04): the Q.I.C. action is accepted instead of the mine | `PowerActionTests.ATerraformingActionCannotBeCombinedWithAnotherAction` |
| ACT-SPECIAL-03 | A special action cannot be combined with another special, power or Q.I.C. action (RB p.16) | After `UseTechnologyTileActionHandler` the player has the `PerformConversionOrPassTurn` decision, which `GameManager.HandleAction` does not check (the cause of TURN-04): a power action in the same turn is accepted | `SpecialActionTests.ASpecialActionCannotBeCombinedWithAPowerAction` |
| ACT-SPECIAL-04 | A special action is the turn's action: none follows another action in the same turn (RB p.10, p.16) | Same cause as TURN-04: after a mine, the special action of a tech tile is accepted in the same turn | `SpecialActionTests.ASpecialActionIsTheTurnsAction` |
| TILE-ADV-02 | An advanced tile needs the player's token at level 4 or 5 of the area under it (RB p.13) | `ChooseTechnologyTileActionHandler` checks that the tile is still on the board, the federation token (by its cost) and the standard tile to cover, not the level: a player at level 3 takes it | `AdvancedTileTests.AnAdvancedTileIsRefusedBelowLevelFourOfItsArea` |
| TILE-ADV-05 | A standard tile covered by an advanced tile has no effect (RB p.13) | `IncomeUtils` skips a covered income tile, but `UseTechnologyTileActionHandler` still lets the covered 4 power action be used, and `PointUtils.GetPointsForBuildingMine` still pays the covered tile's 3 VP per Gaia planet mine | `AdvancedTileTests.ACoveredSpecialActionTileCannotBeUsed`, `AdvancedTileTests.ACoveredGaiaPlanetTileGivesNoVp` |
| VAR-06 | In the auction each race goes to the player with the highest bid | `BidForRaceActionHandler` accepts any bid, also one lower than the current bid, and gives the race to the latest bidder | `AuctionTests.ABidNotHigherThanTheCurrentOneCannotTakeTheRace` |
| VAR-10 | Every player starts with the chosen number of VP | `GameManager.CreateGame` makes the states of randomly dealt races with 10 VP, ignoring `StartingVPs` (free choice and the auction honour it) | `GameCreationTests.RandomRacesStartWithTheChosenVictoryPoints` |

## Not implemented

A rule the engine does not implement at all has no test; its checklist row is `not-implemented`.

| Id | What the rulebook says |
|----|------------------------|
| SETUP-03 | The first game's 2-player board has the fixed layout of RB p.4 (the app has no first-game mode: `CreateGame` ignores `GameOptions.MapShape` and always builds the variable board) |
| SETUP-04 | The first game's 3- and 4-player board has the fixed layout of RB p.4 (the app has no first-game mode: `CreateGame` ignores `GameOptions.MapShape` and always builds the variable board) |
| SETUP-30 | In the first game the starting mines go on the planets RB p.7 shows for the player count (the app has no first-game mode: `CreateGame` always builds the variable board and players place their mines freely, the RB p.19 rule) |
