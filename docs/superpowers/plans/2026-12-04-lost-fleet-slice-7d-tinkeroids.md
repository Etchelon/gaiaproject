# The Lost Fleet, slice 7d: the Tinkeroids' tinkering tiles, and every new faction pickable — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The Tinkeroids get the rest of their faction and become pickable. After this part all four new factions are in every draw, picker and auction, and the set `LostFleetUnfinished` is gone.
- **The round's choice.** At the start of each round the Tinkeroids choose one of their tinkering tiles of that round's group: three tiles for rounds 1-3 and three for rounds 4-6, each used once. The tile lies on their board for the round and leaves at its end (LF p.13). The choice is a new pending decision. The website shows it as a dialog of the tiles left, and the status bar tells the other players that the Tinkeroids are choosing.
- **The tile's action.** Once a round, with their planetary institute, the Tinkeroids use the action of their current tile as their turn's action (LF p.13). The six actions are: a mine with 1 free terraforming step, charge 4 power, 1 Q.I.C., a mine with 3 free terraforming steps, 3 knowledge, and 2 Q.I.C. (LF art `Races/Tinkering`).
- **Pickable.** The Tinkeroids move to `ComponentSet.LostFleet`. The pink pair, the Darkanians and the Tinkeroids, never meet in one game: not in the offer, not in the engine, not in a draw, not in an auction. Every colour now holds two factions, so the draw weighs every faction evenly again (7b's open question 6).
- **The robot** handles the new dialog in both walks, picks the Tinkeroids, and plays their tile actions. It records one dictated game. It plays whole games of the Tinkeroids and of the Darkanians, each using its institute, so that each of the four new factions has been played to the end using its ability (the spec). The Space Giants did so in 7b's game W, and the Moweyds in 7c's game AC.

**Architecture:**
- **The tiles are two stored members on the player's state.** `PlayerState.TinkeringTiles` holds the tiles still unused. `PlayerState.CurrentTinkeringTile` holds the tile of this round. Both are null for everyone but the Tinkeroids and are left out of the document when null. `Factory.InitialPlayerState` gives the Tinkeroids all six. A Tinkeroids state stored before this part has none, so none of 7d's rules apply to it: the gate (call 3). The one recorded Tinkeroids game, `opening-2p-new-factions-lost-fleet` (game T), replays unchanged for that reason.
- **The choice is a round step after the Gaia phase.** `GameManager.PerformUpkeep` runs Income, then its decisions, then Gaia, then its decisions, then the Actions. One helper, `GotoTinkeringOrActions()`, replaces the three calls that now start the Actions:
  - round 1 skipping the Gaia phase;
  - the Gaia phase without decisions;
  - the end of `GaiaDecisions`.
  - When a player must choose, it gives them the new `ChooseTinkeringTileDecision` and sets the appended `RoundSubPhase.TinkeringTileChoice`. Once nobody waits, that case goes to the Actions.
  - The end of a round clears every current tile.
- **The tile's action is an institute action,** the Moweyds' shape from 7c. A new `ActionType` member carries `[PlanetaryInstituteAction(Race.Tinkeroids)]`, so `ActionState` marks the institute used for the round.
  - One engine function, `TinkeringTiles.ActionRefusal(player)`, returns why the action is refused, or null. It drives the handler's `Validate`, the server's offer and the institute action space's `isAvailable`.
  - The two mine tiles leave a mine owed, as 7b's Space Giants' action does: temporary free steps, then `PassTurnToPlayerEffect(ColonizePlanet)`. So the server offers them only when such a mine can follow: `SomePlanetMightBePaid(player, mapService, freeSteps, 0, 0)`, 7b's guard.
- **`LostFleetUnfinished` is deleted** with `GameCatalog.Members<T>.Unfinished` and `GameCatalog.DictatableFactions`; the dictated setup's validator reads `GameCatalog.Factions`.

New:
- 2 `ActionType` members, each with its action and handler; only the choice has an action view model (`ChooseTinkeringTileActionViewModel`), and the tile's action has none, like `SpaceGiantsBuildMine`;
- 1 `PendingDecisionType` member and its decision with a view model;
- 1 `RoundSubPhase` member;
- 1 new enum, `TinkeringTileType`;
- 1 effect;
- 2 stored members, left out when null;
- 2 view members, left out when null.

No route, no migration, no new `MoveEventKind`.

**Tech Stack:** C# / .NET 11 (Engine, Server, xunit), SvelteKit 5 (`Frontend/Web`), Playwright scripts (`scripts/walk`).

**Spec:** `docs/superpowers/specs/2026-12-02-lost-fleet-expansion-design.md`, these sections:
- "The four new factions": the table (the Tinkeroids' row: pink, asteroids, the planetary institute) and "Abilities and planetary institutes" ("Tinkeroids: at the start of each round they choose one of their tinkering tiles (three for rounds 1-3, three for rounds 4-6, each used once), a new decision; with the institute they may use its action once a round");
- "Where the remaining pieces show on the website": "The Tinkeroids' choice at the start of a round is a dialog with their remaining tinkering tiles (`Races/Tinkering`); the status bar says they are choosing, as for any pending decision";
- "Constraints" (the lists kept by hand for a new `ActionType`; refusals are never exceptions);
- "Tests and the robot": "each of the four new factions played to the end at least once, using its ability";
- row 7 of "Slices".

The notes of slice 7: `docs/superpowers/plans/drafts/2026-12-04-lost-fleet-slice-7-notes.md`. Read:
- the 7d paragraph (lines 70-88);
- open question 10 (the tiles without the institute; `3terra`);
- "Changes to the scopes of the later parts" (line 282 and on), items 2, 3, 5, 6 and 7;
- "New open questions for the owner (7b)" item 6 (the draw weights).

The model plans: `docs/superpowers/plans/2026-12-04-lost-fleet-slice-7c-moweyds.md` (the institute action, the pair proof, the robot's institute path) and `2026-12-04-lost-fleet-slice-7b-giants-darkanians.md` (the Space Giants' owed mine, Tasks 1 and 4).

**Rulebook text.** `.rulebook/lost-fleet.txt` holds the Lost Fleet's. It is git-ignored; run `pdftotext -layout ~/Downloads/GaiaProject_LostFleet_Rulebook.pdf .rulebook/lost-fleet.txt` when it is missing. The base rulebook is not in `.rulebook/`: read it with `pdftotext -layout ~/Downloads/GaiaProject_Rulebook.pdf <scratch>/rb-base.txt`, into the scratch folder, never into the repository. The pages:
- LF p.2: components, "6 Tinkering tiles (for the Tinkeroids faction)";
- LF p.7: the Tinkeroids start with their planetary institute, placed in the second stage;
- LF p.10: a protoplanet needs 3 terraforming steps and gives 6 VP for its mine;
- LF p.13, "Appendix I: New Factions": the Tinkeroids;
- LF p.16: the faction pairs ("Darkanians / Tinkeroids");
- RB p.9: the power cycle, charging power (area I to II first, then II to III);
- RB p.10: "THE 6 ROUNDS OF PLAY", the phases I Income ("At the beginning of each round (including the first)"), II Gaia, III Actions; "you cannot have more than 15 ore, 15 knowledge, and 30 credits";
- RB p.11: terraforming costs ore by the Terraformation level (3 ore a step at level 0); a mine costs 2 credits and 1 ore;
- RB p.16: "7) Special Actions": octagonal orange spaces, "Each special action can be used only once per round", "A special action cannot be combined with another special, power, or Q.I.C. action";
- RB p.17: Phase IV Clean-Up;
- RB p.23: the power actions of terraforming steps: "immediately take a 'Build a Mine' action ... If you take the two-step action, but need only one step, the second step is lost. You can pay ore for additional terraforming steps".

**Pictures**, under `Frontend/Web/static/assets/Resources`:
- `Races/Tinkering/*.webp` (322 x 285 each): a pink card with an orange octagon (an action, RB p.16) and six round dots above it. Three dots are numbered: the rounds the tile belongs to.
  - Rounds 1-3 (dots "1 2 3" lit):
    - `1terra.webp`: one terraforming icon;
    - `4pw.webp`: charge 4 power (the purple token "4" under the curved arrow, the charge icon of RB p.9);
    - `q.webp`: one Q.I.C. (green cube).
  - Rounds 4-6 (dots "4 5 6" lit):
    - `3terra.webp`: three terraforming icons;
    - `3k.webp`: 3 knowledge;
    - `2q.webp`: two Q.I.C.
  - The orange part spans x 54-290 and y 45-257 of each picture.
- `Races/Boards_original/Tinkeroids.webp` (2000 x 1267, a whole board, not cut).
  - The institute's box holds an orange octagon, the space where the tile lies. The author measured it at board fractions x 0.2585-0.3575 and y 0.4515-0.600.
  - So, the tile picture drawn with its orange part over that octagon is at about x 0.236, y 0.422, w 0.135, h 0.189. The institute action's box, centred on the octagon and sized as 7c's `piAsMoweyds` is to its octagon (about 1.14 times as wide, 1.03 times as high), is at about x 0.252, y 0.449, w 0.113, h 0.153.
  - Calibrate both in Task 5.
  - The octagons at the top right are the Gaiaformer spaces, not tile spaces (the notes said otherwise; the picture settles it).

**Branch:** `feat/lost-fleet-tinkeroids`, cut from `epic/implement-lost-fleet` once part 7c is merged there. Start commit: `a0d99bc9` (the controller writes it here). The controller made the branch; no task creates or switches a branch. When the part is done, the controller squash-merges it into `epic/implement-lost-fleet` on this machine. Nothing is pushed, this plan opens no pull request, and nothing ever touches `main`. The `dev-flow` skill still names `develop/upgrade`: that branch is retired, so ignore those lines.

**The last part of slice 7.** After it, every faction of the Lost Fleet is pickable, and the robot has played each new faction through a whole game using its ability.

**Owed to later slices, to be said in the report of the last task:**
- (a) **Slice 8:** the Automa's tiebreaks and difficulty. The Automa never plays a new faction (spec: its faction list stays the base factions), so nothing of 7d reaches it except waiting for the Tinkeroids' choice (Task 1).
- (b) **Slice 9:** the Tinkeroids with 3 and 4 seats on the page (only 1 and 2 seats can be created today).
- (c) **The owner's scans:** the overlay positions of the tile and of the institute action on the Tinkeroids' board (Task 5) are redone when the scans arrive, as for the Darkanians' and the Moweyds' boards (7a's call 10).
- (d) **The provisional numbers:** the Darkanians' and the Moweyds' starting values (7a, 7c's open question 1) now reach every random game, which was true for those two since 7b and 7c. Nothing in 7d changes them.

**What slices 1 to 6 and parts 7a to 7c leave, which this plan builds on.** Read the code, it is the authority. This plan was checked on 2026-12-04 against `feat/lost-fleet-moweyds` at `a16fc84e`, part 7c's last fix wave; a few of the files below were still changing. Where a name or a line below differs from the code at `a0d99bc9`, follow the code and say so in the report.

**Engine:**
- `Enums/Race.cs`: `Darkanians = 15`, `Moweyds = 17` and `SpaceGiants = 18` are `[ComponentSet(ComponentSet.LostFleet)]`. `Tinkeroids = 16` is `[ComponentSet(ComponentSet.LostFleetUnfinished)]`, under a comment (line 24) naming the parts.
- `Logic/Catalog/ComponentSet.cs`: `LostFleetUnfinished` is the last member (line 20), with a summary naming `GameCatalog.DictatableFactions`. It is an attribute argument only: not stored, not sent, not in `enums.ts`.
- `Logic/Catalog/GameCatalog.cs`:
  - `Factions(expansion)` (line 36);
  - `DictatableFactions(expansion)` (line 45): the factions plus `Members<Race>.Unfinished` in a Lost Fleet game;
  - `Members<T>.Unfinished` (line 85).
  - The only production caller of `DictatableFactions` is `Commands/DictatedSetupValidator.cs:359`.
- `Logic/Utils/RaceUtils.cs`:
  - `RandomizeRaces` (line 22) groups the factions by colour, shuffles the colours and takes one faction of each, so a colour with one faction deals it twice as often;
  - `GetColor` (Darkanians and Tinkeroids "pink");
  - `GetPlanetaryInstituteActionInfo(player)` (line 96): the Ambas, Firaks, Ivits and Moweyds ("Power Ring"), else null.
- `Enums/ActionType.cs`:
  - The last member is `MoweydsPlacePowerRing` (38, `[PlanetaryInstituteAction(Race.Moweyds)]`).
  - The decisions carry `[Decision]` (`SortIncomes`, `TerransDecideIncome`, ...).
  - **`GameManager` checks only `[RaceAction]` against the player's race** (`HandleAction`, about line 407).
- `Enums/PendingDecisionType.cs`: the last member is `AcceptOrDeclineLastStep` (10). `Enums/RoundSubPhase.cs`: `Income, IncomeDecisions, Gaia, GaiaDecisions, Actions`. `GaiaDecisions` is set by no engine code today, only by `Server.Test/ShipPiecesTests`.
- `Logic/GameManager.cs`:
  - **`PerformUpkeep`** (about lines 562-855):
    - `GotoActions()` (line 574) logs "Action Phase", sets `Actions` and gives the first player in turn order the main action.
    - `Income` (line 587) runs `ResetForNewRound` and the incomes. It gives a `SortIncomesDecision` to a player with both power and power-token incomes: the Tinkeroids, whose institute gives 4 power and 1 power token, get one every round. Then it goes to `IncomeDecisions`.
    - `IncomeDecisions` (line 662) waits for no decision, then runs `Gaia`.
    - `Gaia` (line 672): round 1 calls `GotoActions()` at once (line 676). Otherwise it turns Transdim planets and gives the Itars' and the Terrans' decisions; when there are some, back to `IncomeDecisions`, which runs `Gaia` again. Else `GotoActions()` (line 787).
    - `GaiaDecisions` (line 795): `GotoActions()` (line 801).
    - `Actions` (line 804): when all have passed, round 6 runs `PerformFinalScoring`. Otherwise it untaps the tech tiles, sets the turn order, resets the action spaces and the ships, `++CurrentRound` (line 851), and runs `Income`.
  - **`HandleAction`** (line 398):
    - It refuses a player who is not `ActivePlayerId`.
    - It checks `[RaceAction]`, then `CheckTheTurnAllowsTheAction` (line 454), which returns early on any pending decision other than `PerformConversionOrPassTurn`: "Decisions other than ending the turn are judged by their own handlers".
    - It drops `PerformConversionOrPassTurn` decisions outside the `Actions` subphase.
    - Then come `ApplyActionEffects`, `GrantedMines.BecomeDue` and `PerformUpkeep`.
  - `PlayAutoma` (line 498) plays while `ActivePlayer.IsAutoma`. `GaiaProjectGame.ActivePlayerId` is the first pending decision's player, else the current player.
  - `CreateGame` (line 330) calls `Factory.InitialPlayerState` for dictated or drawn factions. `RaceSelectedEffect` and `AuctionEndedEffect` call it for picked ones.
- `Model/Players/ActionState.cs`:
  - `ActionPerformed` (line 55): a `[Decision]` taken by a player who is not the current player only clears the decision and makes them inactive. A `[PlanetaryInstituteAction]` sets `HasUsedPlanetaryInstitute`.
  - `MustTakeDecision` (line 118).
  - `ResetForNewRound`.
- `Logic/ActionEffectsApplier.cs` applies effects **only through its explicit `OfType<...>` list** (lines 28-85). An effect left out is silently never applied (7c's Gate 2, M1).
- `Logic/ActionHandlers/Rounds/SpaceGiantsBuildMineActionHandler.cs` (the owed mine: `SpecialActionUsedEffect`, `TempTerraformationStepsGain`, `PassTurnToPlayerEffect(Player.Id, ActionType.ColonizePlanet)`). `MoweydsPlacePowerRingActionHandler.cs` (the institute action). `SortIncomesActionHandler.cs` (a decision's handler: reads `Player.Actions.PendingDecision as SortIncomesDecision`). `UseTechnologyTileActionHandler` (`new PowerGain(4)`).
- `ColonizePlanetActionHandler` (lines 156-164): with `TempTerraformationSteps` set, "Asteroids take no terraforming ..." and "A Gaia planet takes no terraforming ...".
- `Logic/LostFleet/NewFactions.cs`: `PowerRingRefusal` (the model of a refusal function), `StepsToStandardPlanet`, `DarkaniansInstituteGain` (line 155: 2 credits and 1 knowledge for the first colonization in a space sector or a deep space tile, with the institute; an interspace tile is no sector).
- `Model/Players/PlayerState.cs`: `ThreeStepPlanetTypes` and `PowerRingHexIds` are the model of members left out when null and copied in `Clone`. `Engine.Test/DataAccess/StoredMembersBaselineTests` fails on a member written for base games; `StoredMembers.baseline.txt` is never edited.
- `Model/PendingDecision.cs`: the `[JsonDerivedType]` list (line 9). `Model/Decisions/SortIncomesDecision.cs` is the model (`Description` "must decide how to sort power incomes").
- `Logic/Utils/Factory.cs`: `InitialPlayerState(race, turnOrder, startingVPs, auctionPoints, expansion)` (line 85), ending in `BaseFactionChanges.AtStart`.

**Rule tests:**
- `RuleGame`:
  - `StartLostFleet(params Race[])` and the overload with `Action<DictatedSetup>` (line 110);
  - `StartLostFleetSolo(person, automa, ...)` (line 156);
  - `SkipSetupWithDefaults()` (line 320) → `PlaySetup` (line 401), which ends with `SkipToRound(1)`: the Tinkeroids' institute on `I2-0`;
  - `SkipToRound(round)` (line 344) answers every decision with `DefaultAnswer` (line 437), whose `_` arm fails the test;
  - `SkipToGameEnd`, `Edit`, `EditGame`, `Play`, `PlayAs`, `Refuses`, `RefusesAs`, `Expect`, `Player`, `Hex`, `GameAtAction`.
  - **`GameAtAction` replays the stored moves without the shortcuts' arrangements**, so a rollback test uses no `Edit` (7c's Gate 2, minor 4).
- `RuleSteps`: `PassUntilTurnOf`, `Pass`, `FreeBooster`. `RaceSteps.MineOn`. `NewFactionPlayTests.ColonizableFrom(g, race, type)` (line 186; internal): a free planet of the type with a mine of the faction put beside it, so the target is in range 1.
- 7b's Space Giants tests (`SpaceGiantsActionTests` or the file the 7b plan names): `AStandardPlanetTakesNoOre`, `AProtoplanetPaysTheThirdStepInOre`, `NotOnAsteroidsNorAGaiaPlanet`, `OnceARound`, `NothingElseUntilItsMineIsBuilt`, `TheFreeStepsScoreAsSteps`, `ARollbackReplaysTheSpecialAction`. They are the model for the mine tiles.
- `LostFleet/TerraformingBoardTests.cs`: the row `R` (Terra, Swamp, Desert, Oxide, Titanium, Volcanic, Ice). Against the Terrans, with `R`, the Tinkeroids' three-step types are Terra, Swamp and Desert (LF p.8: the base faction's colour first, then the row).
- `LostFleet/CatalogTests.OnlyTheFinishedNewFactionsAreInTheDraws` (line 71), `LostFleet/NewFactionPickTests.TheMoweydsAndTheSpaceGiantsAreNeverBothPicked` (line 57).
- `CHECKLIST.md`, table `### New factions`:
  > `| LF-FACTION-21 | The Tinkeroids choose one of their tinkering tiles at the start of each round, three for rounds 1-3 and three for rounds 4-6, each used once and removed at the end of its round | LF p.13; LF art Races/Tinkering | not-implemented |`
  > `| LF-FACTION-22 | The Tinkeroids' planetary institute: once a round, the action of their current tinkering tile as an action | LF p.13 | not-implemented |`

**Engine.Test:**
- `Logic/Utils/RaceUtilsTests.ALostFleetDrawIsOnePerColourAndReachesTheFinishedNewFactions` (line 92: 300 draws of 2 and of 4, 17 reached, never the Tinkeroids).
- `DataAccess/LostFleetStateStoredFormatTests` (`APlayerWithoutRingsIsWrittenWithoutThem`, `TheRingsRoundTripAndCloneDeeply`).
- `Logic/Automa/ScriptedPerson.Answer` (line 105): `ChargePower`, `TaklonsLeech`, `SortIncomes`, else `Assert.Fail`. `SoloCreationTests` deal the person a random faction.

**Server:**
- `Games/Views/ActivePlayerResolver.cs`:
  - about lines 389-391: `canUsePlanetaryInstitute` (`GetPlanetaryInstituteActionInfo(player) != null`, the institute, unused);
  - about lines 405-411: the Space Giants' guard, `hasAvailableMines && SomePlanetMightBePaid(player, mapService, NewFactions.SpaceGiantsFreeSteps, 0, 0)`;
  - about lines 413-445: the institute switch of clickable hexes per race, then the offer `$"PI - {actionInfo.Name}"` only `if (clickableHexes.Any())`;
  - line 669, `PayablePlanetsToColonize`, and line 742, `SomePlanetMightBePaid(player, mapService, extraSteps, extraRange, powerSpentFirst, ...)`: both `private static`;
  - about line 777: `GetPendingDecision`'s switch (`SortIncomesDecision` → `SortIncomesDecisionViewModel`, line 813);
  - line 831: `isActionPhase`;
  - lines 40-120: the active player and its `Reason`, "username (Race) {decision.Description}".
- `Games/Views/PlayerViews.cs`:
  - line 217: `PlanetaryInstituteActionSpace(player, game)`, the Moweyds' own arm mirroring the offer (7c's Gate 2, minor 6), `_ => null` for the Tinkeroids;
  - line 112: `ThreeStepPlanetTypes`.
- `Games/ActionReader.cs`: `SortIncomes` (line 194), `SpaceGiantsBuildMine` (line 239, no view model), `MoweydsPlacePowerRing` (line 267).
- `Libraries/ViewModels/Decisions/PendingDecisionViewModel.cs` (the `[JsonDerivedType]` list, no discriminator) and `SortIncomesDecisionViewModel.cs`. `Libraries/ViewModels/Actions/SortIncomesActionViewModel.cs`.
- `Server.Test/NewFactionsTests.cs`:
  - the helpers: `Create`, `StartSolo(race)` (the Space Giants and the Darkanians), `NothingToConvert`, `AcceptedOnACopy`, `Offered`, `View(string? viewer)`, `OfferedRaces`, `SelectRace`, `Play`, `ChosenInTurnOrder`, `PickedForTheAuction`, `DrawnAuction`;
  - `TheFinishedNewFactionsAreOffered` (line 170);
  - `APickedNewFactionTakesItsColourOutOfTheOffer` (line 189, a theory, rows Darkanians/Tinkeroids 16, Space Giants/Moweyds 15, Moweyds/Space Giants 15);
  - `TheTurquoisePairLeavesTheOfferTogether` (line 206);
  - `AnAuctionCanOfferTheFinishedNewFactions` (line 258);
  - 7c's `TheMoweydsRingIsOfferedShownAndPlayed`, `OfferedExactlyWhereTheEngineAccepts`, `NotOfferedWhenNoPlanetCanTakeARing` (lines 476-538) are the model.
- `ReplayTests` (line 45) load each recording's stored `gameDocument` and `initialStateDocument`, replay its moves and compare every view exactly.
- **Which recordings hold the Tinkeroids.** Only `opening-2p-new-factions-lost-fleet` (game T, alice is race 16, the game reaches round 1). Its stored states have no tinkering member. **No recording holds a non-empty `availableRaces`**, so making the Tinkeroids pickable changes no recorded offer.

**Website:**
- `lib/dto/enums.ts`: `ActionType` ends with `MoweydsPlacePowerRing` (38); `PendingDecisionType` ends with `AcceptOrDeclineLastStep` (10). No `RoundSubPhase` mirror (`grep -rn RoundSubPhase Frontend/Web/src` finds nothing).
- `lib/dto/interfaces.ts`: `PlayerStateDto` (line 387), with `planetaryInstituteActionSpace` and `threeStepPlanetTypes?`.
- `lib/game-page/workflows/utils.ts`:
  - `fromDecision` (lines 40-78; `default` throws);
  - `fromRoundsAction`: the institute actions go to `PlanetaryInstituteActionWorkflow.forRace` (line 135); `UseRightAcademy`, `BescodsResearchProgress`, `GleensBoostRange` and `SpaceGiantsBuildMine` go to `GenericActionWorkflow` (line 140).
- `workflows/rounds-phase/sort-incomes.workflow.ts`: the decision's DTO is declared in its workflow file; `ActiveView.SortIncomesDialog`.
- `workflows/rounds-phase/generic-action.workflow.ts`: `getMessage(type, race)`, and a `_message` argument that overrides it.
- `lib/utils/types.ts`: `ActiveView` and `DIALOG_VIEWS`. `lib/utils/localization.ts`: `activeViews`. `game-page/GamePage.svelte`: the dialog switch (lines 170-182).
- `dialogs/select-race/SelectRaceDialog.svelte`: avatars as `button[aria-pressed]` and a Confirm. The robot already handles that shape.
- `game-board/players/PlayerBoard.svelte`:
  - the `original` layout's `buildingGeometries` (line 105 and on), `piAsMoweyds` (line 120), `threeStep`;
  - `piActionKey` (line 214);
  - the institute action drawn where the layout has the key (line 280), with `data-institute-action` for the Moweyds only (line 285);
  - `cutBoards` and `cutBoardBox` (line 143), for the Darkanians' and the Moweyds' cut pictures only. The Tinkeroids' picture is whole.

**Robot:**
- `scripts/walk/solo.mjs`:
  - `PICKABLE = { 15: "Darkanians", 17: "Moweyds", 18: "SpaceGiants" }` (line 90 and on);
  - `PREFERENCES`;
  - `DIALOGS` (line 277: "Sort power incomes", "Convert power from Bowl 2", "Conversions", "Select a race"). **A dialog not in that list is not seen as one**, and the walk then finds nothing to do on that turn;
  - the dialog handling (line 885 and on; "Select a race" clicks `button[aria-pressed]` and Confirm);
  - `WALK_PREFER=ring`'s upgrade-to-institute path, `isRingAction`, `checkRingMove` (7c).
- `scripts/walk/06-round.mjs`: the same `DIALOGS` (line 45) and its handling (line 165 and on).
- `scripts/walk/common.mjs`: `checkFactions`, `checkStartingStructures`, `checkFactionsOnPage`.
- Fixtures: `scripts/fixtures/setups/lost-fleet-solo-darkanians.json` (`{"factions":[15], "map":..., "automaShip":3, "ships":[...], "economyTile":1, "extraAdvancedTile":3}`), `lost-fleet-solo-moweyds.json` (the same with `"factions":[17]` and `"terraformingRow":[0,1,2,3,4,5,6]`), `lost-fleet-2p-new-factions.json` (`[16,17]`). There is no Tinkeroids solo fixture.
- `.claude/skills/local-dev/SKILL.md`, "Recordings and the walk": lines 381-383 ("only a dictated setup brings the Tinkeroids into a Lost Fleet game"), the commands of games R to AC (about lines 395-470).
- Whole games so far: the Space Giants (7b's W, ENDED), the Moweyds (7c's AC, ENDED, 4 rings). The Darkanians played a whole game in 7a without their institute; their institute was proven only by tests.

## Global Constraints

- **Enums are appended, never inserted.** Enums are stored and sent as numbers, and `Frontend/Web/src/lib/dto/enums.ts` mirrors them by order.
  - `ActionType`: `ChooseTinkeringTile` (39, Task 1) and `TinkeroidsUseTinkeringTile` (40, Task 2), each mirrored in its task.
  - `PendingDecisionType`: `ChooseTinkeringTile` (11, Task 1), mirrored.
  - `RoundSubPhase`: `TinkeringTileChoice` (5, Task 1). The website has no mirror; it stays engine-only.
  - New: `TinkeringTileType` (Task 1), mirrored in `enums.ts` in the same task.
  - `ComponentSet` loses its last member, `LostFleetUnfinished` (Task 4). It is never stored or sent (check with `grep -rn "LostFleetUnfinished\|ComponentSet" Frontend/Web/src Backend/Test/Server.Test/Recordings` before deleting: nothing).
  - `Race` keeps its members; the Tinkeroids' attribute changes (Task 4).
- **Nothing new is written for a base game, nor for a faction that does not need it.**
  - Two stored members: `PlayerState.TinkeringTiles` and `PlayerState.CurrentTinkeringTile`, both null for every player but the Tinkeroids and left out when null. `StoredMembers.baseline.txt` is never edited.
  - Two view members: `PlayerStateViewModel.TinkeringTiles` and `CurrentTinkeringTile`, left out when null.
  - The Tinkeroids' `planetaryInstituteActionSpace` appears only for a state with tiles.
- **A base game changes in nothing, and neither does any Lost Fleet game without tiles.**
  - These stay as they are: the costs, the offers, the views, the round's steps.
  - The rule tests of the earlier slices and parts pass unchanged through every task, and so does every recording.
  - A test that fails is a defect of this plan's code, to be fixed there. Its assertion is changed only when it measured the very value this plan changes on purpose, and the report names it. This plan changes these on purpose, all in Task 4:
    - `CatalogTests.OnlyTheFinishedNewFactionsAreInTheDraws`;
    - `RaceUtilsTests.ALostFleetDrawIsOnePerColourAndReachesTheFinishedNewFactions`;
    - `NewFactionsTests.TheFinishedNewFactionsAreOffered`;
    - `NewFactionsTests.APickedNewFactionTakesItsColourOutOfTheOffer`;
    - `NewFactionsTests.AnAuctionCanOfferTheFinishedNewFactions`.
  - **One more kind of change is allowed, in Task 1 only.** A rule test or helper that walks a game with the Tinkeroids across a round's start by its own steps, not by `SkipToRound`, now meets the choice. It may answer it with `DefaultAnswer`'s choice (the first tile). Its assertions stay. The report names each such test.
- **The recordings.**
  - **No existing recording changes.**
    - The one with the Tinkeroids, `opening-2p-new-factions-lost-fleet` (T), replays from its stored states, which have no tiles. So none of 7d's rules apply to it (call 3), and its views gain no key.
    - The new view members are left out when null.
    - The new decision and actions appear in no old game.
    - No recording holds an offer of factions.
    - If a replay fails, it is a defect of this plan, never a reason to record again.
  - **One new recording**, of a dictated game (Task 5): `solo-tinkeroids-lost-fleet`. A picked game is never recorded: its views hold the `SelectRace` offer.
- **The two sides of the contract go together.** A task that touches an API route, a view model, an enum the website reads or a stored model follows the `api-contract` skill: both sides in that task's commit. The lists kept by hand that this plan extends:
  - the mirrors of `ActionType`, `PendingDecisionType` and `TinkeringTileType` in `enums.ts`;
  - the `[JsonDerivedType]` lists of `PlayerAction`, `PendingDecision` and `PendingDecisionViewModel`;
  - the `ActionReader` cases;
  - `fromDecision` and `fromRoundsAction` in `workflows/utils.ts`;
  - `getMessage` of `generic-action.workflow.ts`;
  - `PlayerStateDto` in `interfaces.ts`;
  - `ActiveView`, `DIALOG_VIEWS`, `activeViews` and `GamePage.svelte`'s dialog switch.
- **A move that is not allowed is refused the engine's usual way** (handled false with a message, or `InvalidActionException` from `GameManager`'s generic checks), never by another exception. `InitializeImpl` of a handler runs before `Validate`, and also when a rollback replays stored actions without validation: nothing added to one may throw.
- **The server offers an action that leaves a move owed only when that move can really follow** (slices 6 to 7c). Otherwise the player soft-locks.
  - The two mine tiles owe a mine. They are offered only when a mine with their free steps could be paid: `SomePlanetMightBePaid(player, mapService, freeSteps, 0, 0)`, as 7b's Space Giants' action.
  - The other four owe nothing.
  - The offer, the action space's `isAvailable` and the engine's `Validate` read one function, `TinkeringTiles.ActionRefusal` (Task 2).
- **The local database and the machine are shared.**
  - Never reset the database, never stop the Supabase stack, never kill a process this session did not start.
  - Ports 5080 and 3000 belong to the owner's other checkout: never touch them.
  - Robot runs use this checkout's apps on ports 5090 and 3010 (the `local-dev` skill, "Recordings and the walk"), with `WALK_API_URL=http://localhost:5090 WALK_APP_URL=http://localhost:3010`.
  - This plan adds no migration.
- **No robot run may hang the work** (owner, 2026-12-03).
  - **How a robot command starts.** Every robot command is started as `<variables> timeout <limit> node <script>`. That covers `scripts/walk/walk.mjs`, `scripts/walk/solo.mjs`, `scripts/web-play.mjs`, `scripts/web-smoke.mjs` and a throwaway Playwright script of this plan. Start the script itself, not `pnpm walk`, `pnpm walk:full` or `pnpm walk:solo`, so that the kill reaches it. Start it as a background task (`run_in_background`) whose output goes to a file under the scratchpad, never as a foreground command.
  - **The limits.** `timeout 15m` for a walk of some steps; `timeout 45m` for a whole game (`WALK_FULL=1`). The walks stop themselves at 12 and 40 minutes: `WALK_TIMEOUT_MIN` is never raised.
  - **One walk at a time.**
  - **Retries.** A walk that fails or is stopped is run again at most twice (three runs in all; a whole game, two runs in all). Make at most one fix in between, and only in a script this plan changes. After that, report its proof as owed with the last 30 lines of `.walk/solo.log` or of its output, and go on to the task's next step.
  - **Waiting for the apps.** Waiting for the API or the website to answer is an until-loop that gives up after 3 minutes.
  - **Tests.** Every `dotnet test` run is started with `timeout 30m` in front.
  - **Cleaning up.** Whatever a task starts, it stops. Leave ports 5090 and 3010 free. A `chrome-headless-shell` process left behind is named in the report, not hunted.
  - **No foreground wait** (learned in slice 6). The agent that runs a walk never waits for it in the foreground: no `sleep`, no `wait`, no `tail -f`, no polling loop in a foreground command. Start each walk with `run_in_background` and wait for its completion notification before reading its output.
- **Solo rule tests stay deterministic.** In a solo Lost Fleet rule test the Automa explores and covers ships on its own turns. This plan's rule tests are 2-player games (`StartLostFleet`) except `TheAutomaWaitsForTheChoice` (Task 1), which asserts only who acts and when.
- **A task's own check is the commands its steps name.**
  - Tasks 1 to 4 change the engine or the server, so their check is the whole Rules, Engine and Server suites, each with `timeout 30m` in front and slice 6's filters:
    - `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "Status!=KnownBug"`;
    - `timeout 30m dotnet test ./Backend/Test/Engine.Test/ --filter "Category!=LocalSupabase"`;
    - `timeout 30m dotnet test ./Backend/Test/Server.Test/`.
  - That is on purpose. These tasks touch the step every round runs through, the picker every game with choices reads, and the views every recording replays. Only a full run shows a base rule test or a replay that they disturb. The controller accepted the full runs knowingly, as in slices 5 to 7c.
  - The website side's check is `cd Frontend/Web && pnpm check && pnpm build`.
  - Nobody runs the `local-ci` skill before the last task.
- **Every commit is made on `feat/lost-fleet-tinkeroids`.** Its message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below; today it is `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`). Never pass `--no-gpg-sign` or `--no-verify`.
- **Rule tests and the checklist.**
  - LF-FACTION-21 flips to `tested` in Task 1 and LF-FACTION-22 in Task 2. As checked on 2026-12-04 both are `not-implemented`; if either is already `tested` when its task starts, stop and report it. LF-FACTION-21 may add `LF p.2` to its source (the six tiles); its wording stays. No row is added.
  - Other rows this plan's tests carry: LF-FACTION-01 (the pink pair), LF-FACTION-09 (the Tinkeroids start with their institute) and SETUP-16 (a pick in an auction).
  - Expected values come from the rulebook (`LF p.N`, `RB p.N`) and the pictures (`LF art <path>`), never from the engine. The board, the row and the tiles' order are inputs, which a test may dictate or read; the expected numbers are derived from the rules.
  - Tests go in `Backend/Test/Rules.Test/` with `[Trait("Rule", id)]`; a test that is not a rule carries `[Trait("Kind", "Other")]`.
  - Never call `BoardShape` on a Lost Fleet map. Never start a new faction on the introductory board of `StartWithoutRaces`: it has no asteroids or protoplanets, and no terraforming row. (Only the pick tests use it, and they play only the picks.)
- **Shell and code style.** Shell commands run from the repository root unless a step says otherwise. C# files use tabs. Comments say why, in plain English.
- **What the robot runs of slices 4e to 7c taught** (2026-12-04):
  - `walk.mjs` exits 1 at 06-round's live check 2 on every 2-player game, base and Lost Fleet alike, as on main: judge a 2-player game by its steps.
  - A whole 2-player game that ends then fails `13-refused.mjs` with "Local Supabase is not running", because `npx supabase status` cannot resolve its module on this machine. A game that printed `walk: ENDED` is what such a step proves.
  - A solo walk empties `.walk/` when it starts: copy its game id and any screenshot to the scratchpad before the next walk.
  - `UPDATE_SNAPSHOTS=1` churns the line endings of every other recording's snapshots. Restore those with `git checkout -- <those files>` only after `git diff --ignore-cr-at-eol --stat` shows they changed only in line endings. Never touch a file of a recording this task made.
  - `pnpm rules:coverage` on Windows compares backslash paths with the rows' forward slashes, so it lists every member as unlisted: compare member lists by hand, as 4e to 7c did.
  - **Two known bugs lie outside this part** (slice 5's whole-game runs, owner notified). Either can stall a whole solo game, and the walk's no-progress guard then stops it (five refused or unchanged steps in a row). Such a stop is environment-class, not this part's failure: the report quotes the log's last lines and names which of the two it was.
    - The conversions offered beside an owed move can spend the Q.I.C. its range needed, and the move then has no hex and cannot be given up. **The mine tiles' owed mine can meet it**, as the Space Giants' action can.
    - The owed mine of the T F Mars' terraforming action (space 2-3) can be unpayable.
  - 7c's concern: the 2-player `walk.mjs` was not run after `03-create` changed. Task 5's game AH runs it.

## The rules of this part (LF p.2, p.7, p.10, p.13, p.16; RB p.9, p.10, p.11, p.16, p.17, p.23; LF art)

**The Tinkeroids (LF p.13).** "Ability: You start the game with your Planetary Institute instead of 2 mines, which you place during the second stage of placement. ... The Tinkeroids have 6 different Tinkering tiles to use: 3 of the tiles are to be used in rounds 1-3, and the rest in rounds 4-6. At the start of each round choose 1 Tinkering tile that corresponds to that round. Place it on your Faction board. At the end of the round, remove that tile from play (each tile is only used once)."

The appendix's example tile: "This tile is to be used by the Tinkeroids during one of the first 3 rounds. It lets them perform 1 'Build a Mine' action with 1 free terraforming step."

"Planetary Institute: Once per round, you may use the action on your current Tinkering tile as an ACTION."

**The tiles (LF p.2; LF art `Races/Tinkering`).** "6 Tinkering tiles (for the Tinkeroids faction)". Each tile is an orange octagon, a special action (RB p.16), with the rounds lit above it:

| Tile (picture) | Rounds | Action | `TinkeringTileType` |
|---|---|---|---|
| `1terra` | 1-3 | "Build a Mine" with 1 free terraforming step (LF p.13) | `MineWithOneFreeStep` (0) |
| `4pw` | 1-3 | charge 4 power (RB p.9) | `ChargeFourPower` (1) |
| `q` | 1-3 | gain 1 Q.I.C. | `OneQic` (2) |
| `3terra` | 4-6 | "Build a Mine" with 3 free terraforming steps (call 7) | `MineWithThreeFreeSteps` (3) |
| `3k` | 4-6 | gain 3 knowledge | `ThreeKnowledge` (4) |
| `2q` | 4-6 | gain 2 Q.I.C. | `TwoQic` (5) |

**The round (RB p.10, p.17).** "THE 6 ROUNDS OF PLAY": I Income, "At the beginning of each round (including the first)"; II Gaia; III Actions; IV Clean-Up.

**Special actions (RB p.16).** "Each special action can be used only once per round." "A special action cannot be combined with another special, power, or Q.I.C. action." A special action is the turn's action, with free actions before or after.

**Terraforming (RB p.11, p.23; LF p.10).**
- A step costs 3 ore at Terraformation level 0, the Tinkeroids' level (LF art; LF-FACTION-04).
- A mine costs 2 credits and 1 ore.
- RB p.23, on the power actions of steps: "immediately take a 'Build a Mine' action. You get the shown number of free terraforming steps ... If you take the two-step action, but need only one step, the second step is lost. You can pay ore for additional terraforming steps."
- For the Tinkeroids, three standard types take 3 steps and the other four take 1 (LF p.7-8; with the row `R` against the Terrans: Terra, Swamp and Desert take 3).
- A protoplanet takes 3 steps and its mine scores 6 VP (LF p.10).
- No mine of a terraforming action goes on asteroids or a Gaia planet (7b's reading, call 8).

**Charging power (RB p.9).** Each power charged moves a token from area I to area II; when area I is empty, from area II to area III.

**The limits (RB p.10).** "You cannot have more than 15 ore, 15 knowledge, and 30 credits."

**One faction per board (RB p.2, p.6, p.19; LF p.7, p.16; SETUP-16, LF-FACTION-01).** The Darkanians and the Tinkeroids share the pink board, so a game holds at most one of them.

**What the numbers give** (the Tinkeroids at Terraformation level 0; credits 2 for every mine):

| Planet | Steps needed | Ore with `1terra` | Ore with `3terra` | VP of the mine |
|---|---|---|---|---|
| one of their 1-step types (Oxide with `R`) | 1 | 0 steps paid: 1 | 1 (2 steps lost) | - |
| one of their 3-step types (Swamp with `R`) | 3 | 2 paid: 6 + 1 = 7 | 0 paid: 1 | - |
| a protoplanet | 3 (LF p.10) | 7 | 1 | +6 (LF p.10) |
| for comparison, a 1-step type without a tile | 1 | 3 + 1 = 4 | | |

- `4pw` from power 4 / 2 / 0 gives 0 / 6 / 0; from 1 / 5 / 0 it gives 0 / 3 / 3 (RB p.9).
- `q` gives +1 Q.I.C., `2q` +2 Q.I.C.
- `3k` gives +3 knowledge, but from 14 it reaches only 15 (RB p.10).
- With the round tile that scores 2 VP a terraforming step (7b's `TheFreeStepsScoreAsSteps`, same source), a free step scores as a step: `1terra` on a 1-step planet scores 2 VP; `3terra` on a 3-step planet 6 VP, on a 1-step planet 2 VP (the lost steps are not taken, RB p.23).

## Author's calls (the rulebook is silent). For the owner to confirm:

1. **The choice comes after Income and the Gaia phase, just before the Actions.**
   - "At the start of each round" and "At the beginning of each round" (Income, RB p.10) name the same moment without an order.
   - A tile gives only an action, so neither the income nor the Gaia phase is changed by the choice. Choosing last lets the player choose with the round's resources known.
   - The choice waits for every decision of Income and Gaia: the Tinkeroids' own `SortIncomes`, which their institute gives every round, and the Terrans' and Itars' Gaia decisions.
   - It is held by a new `RoundSubPhase.TinkeringTileChoice`, so it never shares a subphase with a decision whose handler checks the subphase.
   - In a solo game the Automa waits, as for any decision: the person is the active player until they choose.
2. **The last tile of a group is placed for them** in rounds 3 and 6: there is nothing to choose. It is logged ("places the tinkering tile <name>, the last of rounds 1-3"). The page shows no dialog for it.
3. **The gate.** The rules of this part apply to a player whose `TinkeringTiles` is not null. `Factory.InitialPlayerState` sets it for the Tinkeroids. A Tinkeroids game stored before this part (game T and any local game made from a dictated setup) has no tiles: no choice, no action, no view keys. So T replays unchanged and is not recorded again. The other reading, giving tiles to an old state at its next round, would change T's replay and give an old game a choice in the middle of round 1.
4. **Stored members.**
   - `PlayerState.TinkeringTiles` (`List<TinkeringTileType>`) holds the tiles not yet placed, in `TinkeringTileType` order. A tile leaves it when chosen or placed, and it is empty after round 6.
   - `PlayerState.CurrentTinkeringTile` (`TinkeringTileType?`) holds the tile of this round. It is cleared at the end of every round, round 6 included, before the final scoring.
   - Both are left out when null and copied in `Clone`.
5. **The decision.** `ChooseTinkeringTileDecision { Round, Tiles }`, with the `Description` "must choose the tinkering tile of round <n>", so the status bar of the others reads "<username> (Tinkeroids) must choose the tinkering tile of round <n>" (the server's existing `Reason`). Its action is `ChooseTinkeringTile` (`[AvailableInPhase(Rounds)] [Decision]`, no `[RaceAction]`; the handler accepts it only from the player whose decision it is). While it waits, the chooser can take no other move (Task 1's guard in `CheckTheTurnAllowsTheAction`).
6. **The action is an institute action, once a round, the turn's action.**
   - Its offer reads "PI - Tinkering: <tile name>", the existing format with `GetPlanetaryInstituteActionInfo`'s name "Tinkering: <tile name>". The names: "Mine with 1 free step", "Charge 4 power", "1 Q.I.C.", "Mine with 3 free steps", "3 knowledge", "2 Q.I.C.".
   - A tile unused when the Tinkeroids pass is lost with the round (LF p.13, "each tile is only used once").
7. **`3terra` is a "Build a Mine" action with 3 free terraforming steps.** The picture shows three of the terraforming icons that `1terra` shows one of, and LF p.13 reads `1terra` as "1 'Build a Mine' action with 1 free terraforming step". Steps not needed are lost (RB p.23).
8. **The owed mine follows 7b's Space Giants' rules.**
   - No asteroids, no Gaia planet ("Asteroids take no terraforming", "A Gaia planet takes no terraforming").
   - A protoplanet is allowed, its steps counted as 3.
   - Ore pays for the steps beyond the free ones.
   - The free steps score as steps.
   - Nothing but free actions until the mine is built ("Your action is not over").
9. **The notes' question 10 ("the tiles without the institute") is moot.** The Tinkeroids start with their institute (LF p.7, p.13; LF-FACTION-09) and cannot lose it, so the tile's action is always theirs once a round. The check stays first in `ActionRefusal`, so that the one function stays complete.
10. **Only the Tinkeroids.** `ActionRefusal` refuses another faction, because `GameManager` checks the race only for `[RaceAction]`.
11. **The offer is the acceptance.** `TinkeringTiles.ActionRefusal(player)` returns the refusal's message or null. On the server, one function, `ActivePlayerResolver.TinkeringTileActionOffered(player, game, mapService)` (internal), adds the owed mine's guard. It is read by the offer and by `PlayerViews.PlanetaryInstituteActionSpace`'s Tinkeroids arm. So the action space is available exactly when the action is offered on the player's turn, as for the Moweyds.
12. **No new move event.** The page learns of the choice and the action from the view: `tinkeringTiles`, `currentTinkeringTile`, and the institute's action space used (through `SpecialActionUsedEffect`'s event). The log says it.
13. **The page.**
    - The dialog "Choose a tinkering tile" shows the decision's tiles as pictures (`Races/Tinkering/<file>.webp`), each a `button[aria-pressed]` carrying `data-tinkering-tile="<n>"`, and a Confirm button, the shape of "Select a race".
    - The current tile is drawn on the Tinkeroids' board over the institute's octagon (LF p.13, "Place it on your Faction board"), with the institute's action space over it (`piAsTinkeroids`, `data-institute-action="16"`).
    - The tiles not yet placed are shown small under the board, in the player's area, for every viewer: they are open information on the table.
    - The action's confirmation goes through `GenericActionWorkflow` with a message per tile.
14. **The pink pair is proved as the turquoise pair was** (7c Tasks 3 and 4): the offer, the engine (turn order and auction), the draw of 2 and 4, and the drawn auction.
15. **`LostFleetUnfinished` is deleted, not left empty.** An empty set would keep a dead branch (`DictatableFactions`) and its tests alive. With it go `Members<T>.Unfinished` and `DictatableFactions`; the validator reads `GameCatalog.Factions(options.Expansion)`. The comment on `Race` (line 24) says that all four are in play since part 7d.
16. **The robot's whole games.** The Tinkeroids play a whole game choosing their mine tiles first and using every tile's action (AF). The Darkanians play a whole game that builds their institute and then seeks new sectors (AG), so their institute's gain is used in a whole game for the first time.

## Open questions for the owner (a fallback is in the plan)

1. **Where the choice sits in the round's start.** Fallback: after Income and the Gaia phase (call 1). The other reading puts it before Income. Nothing in the game's state differs between the two, only what the player knows when choosing.
2. **The last tile of a group, placed for them** in rounds 3 and 6 (call 2). Fallback: placed and logged, no dialog. The other reading asks with a one-tile dialog.
3. **Old Tinkeroids games keep playing without tiles** (call 3). Fallback: yes. Only dictated setups could bring the Tinkeroids in before this part, so only local test games are concerned.
4. **`3terra`'s reading** (call 7). Fallback: a mine with 3 free steps, steps not needed lost.
5. **The tiles left shown to everyone** (call 13). Fallback: shown.
6. **The notes' question 10 is closed as moot** (call 9): confirm.
7. **Still open from earlier parts:** the Darkanians' and the Moweyds' provisional starting values (7a; 7c's open question 1), and 7b's other open questions. 7d adds none to them, but from 7d every random Lost Fleet game can deal any of the four.

Not in this part: the Automa's tiebreaks and difficulty (slice 8); 3 and 4 seats (slice 9).

## Review Focus

1. **The round's steps.** The choice comes after every Income and Gaia decision, once per round, never in a game without tiles. The round's end clears the tile. Base games and old Lost Fleet games run through exactly the same steps as before (Task 1; every recording replays).
2. **The tile's action cannot be offered where it is refused,** nor be refused where it is offered: one engine function, `ActionRefusal`, and one server function, `TinkeringTileActionOffered`, read by the offer and the action space. A mine tile is never offered when no mine can follow (Tasks 2 and 3).
3. **The owed mine.** Its cost, its 6 VP on a protoplanet, its refusals, and the score of its free steps match 7b's Space Giants' action. Nothing else is accepted until the mine is built (Task 2).
4. **The pink pair never meets:** the offer, the engine in turn order and in an auction, the draw, the drawn auction (Task 4). `LostFleetUnfinished` leaves no trace.
5. **No existing recording changes,** and the one new recording is of a dictated game. The robot's checks fail without the feature (Tasks 5 and 6).

---

### Task 1: The tinkering tiles and the round's choice in the engine

**Commit rule:** commit on `feat/lost-fleet-tinkeroids` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

Follow the `api-contract` skill: both sides of the contract in this task's commit. (`ActionType` and `PendingDecisionType`, enums the website reads, each get a member; `TinkeringTileType` is new and sent; the stored game gets two members.)

**Files:**
- Create in `Backend/Libraries/Engine/`:
  - `Enums/TinkeringTileType.cs`;
  - `Logic/LostFleet/TinkeringTiles.cs`;
  - `Model/Decisions/ChooseTinkeringTileDecision.cs`;
  - `Model/Actions/ChooseTinkeringTileAction.cs`;
  - `Logic/ActionHandlers/Rounds/ChooseTinkeringTileActionHandler.cs`;
  - `Logic/Entities/Effects/TinkeringTileChosenEffect.cs`.
- Modify in `Backend/Libraries/Engine/`:
  - `Enums/ActionType.cs`, `Enums/PendingDecisionType.cs`, `Enums/RoundSubPhase.cs`;
  - `Model/PendingDecision.cs`, `Model/Actions/PlayerAction.cs`, `Model/Players/PlayerState.cs`;
  - `Logic/Utils/Factory.cs`, `Logic/GameManager.cs`, `Logic/ActionEffectsApplier.cs`.
- Modify: `Frontend/Web/src/lib/dto/enums.ts`.
- Tests:
  - Modify `Backend/Test/Rules.Test/Scenario/RuleGame.cs`, `Backend/Test/Rules.Test/CHECKLIST.md`, `Backend/Test/Engine.Test/Logic/Automa/ScriptedPerson.cs` and `Backend/Test/Engine.Test/DataAccess/LostFleetStateStoredFormatTests.cs`.
  - Create `Backend/Test/Rules.Test/LostFleet/TinkeroidsTileChoiceTests.cs`.

**Interfaces:**
- Consumes: `SortIncomesDecision` and its handler as the model; `ActionState.MustTakeDecision`; `GaiaProjectGame.PendingDecisions`; `LogSystemMessage`, `LogPlayerMessage`, unchanged.
- Produces:

```csharp
// Enums/TinkeringTileType.cs: the six tiles of LF p.2 and LF art Races/Tinkering, the rounds 1-3 group first
	public enum TinkeringTileType
	{
		MineWithOneFreeStep,    // 1terra, rounds 1-3
		ChargeFourPower,        // 4pw, rounds 1-3
		OneQic,                 // q, rounds 1-3
		MineWithThreeFreeSteps, // 3terra, rounds 4-6
		ThreeKnowledge,         // 3k, rounds 4-6
		TwoQic,                 // 2q, rounds 4-6
	}

// Enums/ActionType.cs: appended after MoweydsPlacePowerRing
		[AvailableInPhase(GamePhase.Rounds)]
		[Decision]
		[Description("choose a tinkering tile")]
		ChooseTinkeringTile

// Enums/PendingDecisionType.cs: appended after AcceptOrDeclineLastStep
		ChooseTinkeringTile

// Enums/RoundSubPhase.cs: appended after Actions; engine-only, the website has no mirror
		TinkeringTileChoice

// Model/Players/PlayerState.cs, beside PowerRingHexIds; copied in Clone (TinkeringTiles?.ToList())
		/// <summary>The Tinkeroids' tinkering tiles not yet placed (LF p.13); null for every other player, and for a
		/// Tinkeroids state stored before part 7d, which then plays without them.</summary>
		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public List<TinkeringTileType> TinkeringTiles { get; set; }
		/// <summary>The tinkering tile of this round, on the faction board (LF p.13); null between rounds.</summary>
		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public TinkeringTileType? CurrentTinkeringTile { get; set; }

// Logic/LostFleet/TinkeringTiles.cs
	public static class TinkeringTiles
	{
		/// <summary>The six tiles, in TinkeringTileType order (LF p.2).</summary>
		public static IReadOnlyList<TinkeringTileType> All { get; }
		/// <summary>Whether the tile belongs to the round (LF art: the lit dots, rounds 1-3 or 4-6).</summary>
		public static bool IsForRound(TinkeringTileType tile, int round);
		/// <summary>The tiles the player may choose at the start of the round: those left of the round's group, in order;
		/// empty without tiles (the gate), or when a tile is already current.</summary>
		public static List<TinkeringTileType> Choosable(PlayerInGame player, int round);
		/// <summary>The tile's name on the page and in the logs ("Mine with 1 free step", ...; call 6).</summary>
		public static string Name(TinkeringTileType tile);
		/// <summary>The free terraforming steps of a mine tile (1 or 3), else null.</summary>
		public static int? FreeSteps(TinkeringTileType tile);
	}

// Model/Decisions/ChooseTinkeringTileDecision.cs
	public class ChooseTinkeringTileDecision : PendingDecision
	{
		public override PendingDecisionType Type => PendingDecisionType.ChooseTinkeringTile;
		public int Round { get; set; }
		public List<TinkeringTileType> Tiles { get; set; }
		public override string Description => $"must choose the tinkering tile of round {Round}";
	}

// Model/Actions/ChooseTinkeringTileAction.cs
	public class ChooseTinkeringTileAction : PlayerAction
	{
		public override ActionType Type => ActionType.ChooseTinkeringTile;
		public TinkeringTileType Tile { get; set; }
		public override string ToString() => $"chooses the tinkering tile {TinkeringTiles.Name(Tile)}";
	}

// Logic/Entities/Effects/TinkeringTileChosenEffect.cs: removes the tile from TinkeringTiles and makes it current;
// logs nothing (the action's ToString is logged by ActionEffectsApplier)
	public class TinkeringTileChosenEffect : Effect
	{
		public TinkeringTileType Tile { get; }
		public void ApplyTo(GaiaProjectGame game);
	}
```

  - `PlayerAction.cs`: `[JsonDerivedType(typeof(ChooseTinkeringTileAction), nameof(ChooseTinkeringTileAction))]`, after the Moweyds' line.
  - `PendingDecision.cs`: `[JsonDerivedType(typeof(ChooseTinkeringTileDecision), nameof(ChooseTinkeringTileDecision))]`, last.
  - **`Factory.InitialPlayerState`**: for `Race.Tinkeroids`, `TinkeringTiles = TinkeringTiles.All.ToList()` (a comment: LF p.2, p.13; the gate, call 3). Every other faction keeps null.
  - **`ActionEffectsApplier`**: add `effectsOnPlayer.OfType<TinkeringTileChosenEffect>().SingleOrDefault()?.ApplyTo(newGameState);` beside `PowerRingPlacedEffect` (7c's Gate 2, M1: an effect left out of the list is silently never applied).
  - **The handler**, `ChooseTinkeringTileActionHandler : ActionHandlerBase<ChooseTinkeringTileAction>`, in the style of `SortIncomesActionHandler`.
    - `InitializeImpl` reads nothing that can throw.
    - `Validate`:
      1. `Player.Actions.PendingDecision` is not a `ChooseTinkeringTileDecision` → "You are not choosing a tinkering tile";
      2. the decision's `Tiles` does not hold `action.Tile` → "This tinkering tile is not one you can choose in this round".
    - `HandleImpl` returns `new TinkeringTileChosenEffect(action.Tile)` only: no `PerformConversionOrPassTurnDecision` (the choice is not the turn's action).
  - **`GameManager.PerformUpkeep`:**
    - A local `GotoTinkeringOrActions()` beside `GotoActions()`:
      - For every player, in turn order, whose `TinkeringTiles` is not null and whose `CurrentTinkeringTile` is null, take `TinkeringTiles.Choosable(p, currentRound)`.
      - With one tile there (rounds 3 and 6), place it at once (remove it from the list, set it current) and `game.LogPlayerMessage(p, $"places the tinkering tile {name}, the last of rounds {1-3 or 4-6}")` (call 2).
      - With two or three tiles, `p.Actions.MustTakeDecision(new ChooseTinkeringTileDecision { Round, Tiles }.ForPlayer(p.Id))`.
      - With none, nothing.
      - When a decision was given, set `SubPhase = RoundSubPhase.TinkeringTileChoice` and return; otherwise call `GotoActions()`.
    - It replaces the three calls of `GotoActions()`: in `Gaia` for round 1 (line 676), in `Gaia` without decisions (line 787), and in `GaiaDecisions` (line 801).
    - A new `case RoundSubPhase.TinkeringTileChoice`: `if (game.PendingDecisions.Any()) return; GotoActions(); return;`.
    - In `case RoundSubPhase.Actions`, once all have passed and **before** the `currentRound == 6` check, set every player's `CurrentTinkeringTile = null` (LF p.13: "At the end of the round, remove that tile from play"). No log line.
    - **The guard.** In `CheckTheTurnAllowsTheAction`, when the pending decision is a `ChooseTinkeringTileDecision` and the action is not `ChooseTinkeringTile`, throw `InvalidActionException("You must first choose your tinkering tile")`. This must come before the existing early `return` for decisions. It changes no base game: no base game has this decision.
  - **Website, `enums.ts`:** `ChooseTinkeringTile,` appended to `ActionType` after `MoweydsPlacePowerRing`; `ChooseTinkeringTile,` appended to `PendingDecisionType`; a new `export enum TinkeringTileType { MineWithOneFreeStep, ChargeFourPower, OneQic, MineWithThreeFreeSteps, ThreeKnowledge, TwoQic }`. The page that reads them comes in Task 3.
  - **Test helpers:**
    - `RuleGame.DefaultAnswer` gains `ChooseTinkeringTileDecision choose => new ChooseTinkeringTileAction { Tile = choose.Tiles.First() }`. Its summary adds "the first tinkering tile offered".
    - `ScriptedPerson.Answer` gains the same arm (`SoloCreationTests` deal the Tinkeroids from Task 4).
    - `RuleGame.SkipToDecision(PendingDecisionType type, int round)`: plays as `SkipToRound` does, and stops when the active player's pending decision has the type in that round. It fails the test when it reaches that round's `Actions` without it.
    - `RuleGame.SkipSetupWithDefaultsUntil(PendingDecisionType type)`: `SkipSetupWithDefaults`'s setup, ending with `SkipToDecision(type, 1)` in place of `SkipToRound(1)`. Factor `PlaySetup`'s last call so that both share it.

- [ ] **Step 1: Write the failing tests** in `TinkeroidsTileChoiceTests`.
  - **The game** is `RuleGame.StartLostFleet(s => s.TerraformingRow = R, Race.Tinkeroids, Race.Terrans)`, the Tinkeroids first, their institute on `I2-0` by `SkipSetupWithDefaultsUntil(PendingDecisionType.ChooseTinkeringTile)`. `R` is `TerraformingBoardTests`' row.
  - **The move:** `Choose(tile)` is `new ChooseTinkeringTileAction { Tile = tile }`.
  - **Expected values** come from LF p.13 and the table of "The rules of this part". The tiles of a group are read from the pictures' dots, never from `TinkeringTiles.IsForRound`.
  - The tests, each `[Trait("Rule", "LF-FACTION-21")]` unless marked:
    - `TheTinkeroidsStartWithTheirSixTiles` (LF p.2, p.13): right after `StartLostFleet`, `TinkeringTiles` is the six, `CurrentTinkeringTile` null. The Terrans' `TinkeringTiles` is null.
    - `TheFirstRoundAsksForATileOfRoundsOneToThree`:
      - at the decision, the round is 1, the active race is the Tinkeroids, and `SubPhase` is `TinkeringTileChoice`;
      - the decision's `Tiles` are `[MineWithOneFreeStep, ChargeFourPower, OneQic]` (LF art: dots 1-3);
      - after `Choose(ChargeFourPower)`, `CurrentTinkeringTile` is `ChargeFourPower`, `TinkeringTiles` holds the other five, and `SubPhase` is `Actions` with the Tinkeroids, first in turn order, to act.
    - `TheChoiceComesAfterIncomeAndTheGaiaPhase` (call 1):
      - Round 2. Skip with `SkipToDecision(PendingDecisionType.SortIncomes, 2)`. The Tinkeroids first answer `SortIncomes` (their institute: 4 power and 1 power token, LF art), and only then is the choice pending, with `Round` 2.
      - The credits at the choice already hold round 2's income (compare with the credits before the round's start plus the income `NewFactionPlayTests.ANewFactionsIncomeIsItsBoards` reads: 2 credits, LF art).
      - **A second game with the Terrans:** before the round's end, `Edit` gives the Terrans their institute and 2 power in their Gaia area. At round 2's start the Terrans' `TerransDecideIncome` decision (RB p.20, the Terrans' institute: in the Gaia phase they may spend the power moved to area II on free actions) comes before the Tinkeroids' choice, and the choice comes once the Terrans answer.
    - `TheTilesLeftOfTheGroupAreOffered`: Choose `OneQic` in round 1; in round 2 the decision's `Tiles` are `[MineWithOneFreeStep, ChargeFourPower]`.
    - `TheLastTileOfAGroupIsPlacedForThem` (call 2): after choices in rounds 1 and 2, round 3 starts with no decision, `CurrentTinkeringTile` the third tile, `TinkeringTiles` the rounds 4-6 three, and the log holds "places the tinkering tile". The same in round 6 (with `SkipToRound(6)`).
    - `RoundsFourToSixOfferTheOtherThree`: `SkipToDecision(ChooseTinkeringTile, 4)`: `[MineWithThreeFreeSteps, ThreeKnowledge, TwoQic]` (LF art: dots 4-6).
    - `TheTileLeavesAtTheEndOfItsRound`: a tile chosen in round 1 and not used; when both have passed, round 2's decision is pending and `CurrentTinkeringTile` is null. After `SkipToGameEnd`, `CurrentTinkeringTile` is null and `TinkeringTiles` is empty.
    - `OnlyATileOfTheRoundCanBeChosen`, each refused cleanly with its fragment:
      - in round 1, `MineWithThreeFreeSteps` ("not one you can choose in this round");
      - in round 2, the tile chosen in round 1 ("not one you can choose");
      - the Terrans sending a choice ("not the active player");
      - the Tinkeroids sending a choice in the Actions ("You are not choosing a tinkering tile").
    - `NothingElseWhileChoosing`: with the decision pending, `MineOn` a hex and a `ConversionsAction` are refused ("first choose your tinkering tile").
    - `[Trait("Kind", "Other")] AStateWithoutTilesGetsNoChoice` (call 3): before round 2, `Edit` sets the Tinkeroids' `TinkeringTiles` and `CurrentTinkeringTile` to null. Round 2 reaches the Actions after the incomes with no `ChooseTinkeringTileDecision`. The Tinkeroids still sort their incomes (`SortIncomes`, their institute's power and power token), so the test answers that decision and asserts only that no tinkering choice follows.
    - `TheAutomaWaitsForTheChoice`:
      - The game: `RuleGame.StartLostFleetSolo(Race.Tinkeroids, Race.Geodens)`, as `NewFactionSetupTests` part (e) starts the Moweyds' solo game (`LostFleet/NewFactionSetupTests.cs`, about line 113): the Automa places its two mines when the game is created, and the person is then asked to place.
      - The setup is played by a private helper of `TinkeroidsTileChoiceTests`, `SoloGameAtTheFirstChoice()`:
        - the institute on the first free asteroid of the game's own map, as `NewFactionPickTests.PlaceTheStartingStructures` places a structure (`StartingPlacement.StartingPlanetType(race)`, first free hex, `PlayAs`);
        - then the person's starting booster, the first free one, as `SkipSetupWithDefaults` gives it;
        - then `SkipToDecision(PendingDecisionType.ChooseTinkeringTile, 1)` once the game is in its rounds. `SkipToDecision` returns at once when the decision is already pending.
        - `SkipSetupWithDefaultsUntil` is not used here: `Boards.DefaultStartingHexes` describes the 2-player board's hexes, not the solo map's.
      - The active player is the person. No action of the Automa is stored after the last setup move.
      - After the choice, the game is in the Actions, and the first player in turn order acts; when that is the Automa, it has played and the person is active.
      - The test asserts only who acts and when.
    - `[Trait("Kind", "Other")] ARollbackReplaysTheChoice` (no `Edit`, 7c's Gate 2; not a rule row: it compares the replay with the live engine):
      - Choose `OneQic` in round 1, then `RuleSteps.Pass` for both.
      - In round 2, choose `ChargeFourPower`.
      - `GameAtAction(<the round 2 choice's id>)`: its Tinkeroids' `CurrentTinkeringTile` is `ChargeFourPower`, and `TinkeringTiles` holds the other four. They equal the live game's.
      - `GameAtAction(<the round 1 choice's id>)`: `OneQic` is current, five left.
  - **Stored format** (`Engine.Test`, `LostFleetStateStoredFormatTests`, `[Trait("Kind", "Other")]`):
    - `APlayerWithoutTinkeringTilesIsWrittenWithoutThem`: a base faction's written state has neither key.
    - `TheTinkeringTilesRoundTripAndCloneDeeply`: the list and the current tile survive the stored format and a `Clone`, and the clone's list is a new list.
- [ ] **Step 2:** Run `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "FullyQualifiedName~TinkeroidsTileChoiceTests"`. They fail for the missing types or members.
- [ ] **Step 3:** Implement as the Interfaces say.
- [ ] **Step 4:** Run `TinkeroidsTileChoiceTests` again: all pass. Flip LF-FACTION-21 to `tested` (its source gains `LF p.2`).
- [ ] **Step 5:** Run the three full suites of the Global Constraints.
  - Every replay passes: game T's stored states have no tiles.
  - `StoredMembersBaselineTests` passes: no base state writes the new keys.
  - A rule test that walks the Tinkeroids across a round by its own steps and now stops at the choice may answer it with the first tile (the Global Constraints' one allowed change); name each in the report.
  - `cd Frontend/Web && pnpm check`.
- [ ] **Step 6: Commit.**

```bash
git add Backend Frontend/Web/src/lib/dto/enums.ts
git commit -m "feat: the Tinkeroids choose a tinkering tile at the start of each round" -m "<co-author line>"
```

---

### Task 2: The tile's action in the engine

**Commit rule:** commit on `feat/lost-fleet-tinkeroids` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

Follow the `api-contract` skill: both sides of the contract in this task's commit. (`ActionType`, an enum the website reads, gets a member.)

**Files:**
- Modify: `Backend/Libraries/Engine/Enums/ActionType.cs`, `Model/Actions/PlayerAction.cs`, `Logic/LostFleet/TinkeringTiles.cs`, `Logic/Utils/RaceUtils.cs`
- Create: `Backend/Libraries/Engine/Model/Actions/TinkeroidsUseTinkeringTileAction.cs`, `Logic/ActionHandlers/Rounds/TinkeroidsUseTinkeringTileActionHandler.cs`
- Modify: `Frontend/Web/src/lib/dto/enums.ts`
- Modify: `Backend/Test/Rules.Test/CHECKLIST.md`; Create: `Backend/Test/Rules.Test/LostFleet/TinkeroidsTileActionTests.cs`

**Interfaces:**
- Consumes: `SpecialActionUsedEffect(null, SpecialActionType.PlanetaryInstitute)`, `TempTerraformationStepsGain`, `PassTurnToPlayerEffect(playerId, ActionType.ColonizePlanet)`, `PowerGain`, `ResourcesGain`, `PendingDecisionEffect(new PerformConversionOrPassTurnDecision())`, `BuildingUtils.HasSpareBuildingsOfType`, unchanged.
- Produces:

```csharp
// Enums/ActionType.cs: appended after ChooseTinkeringTile
		[AvailableInPhase(GamePhase.Rounds)]
		[PlanetaryInstituteAction(Race.Tinkeroids)]
		[Description("use the Tinkeroids tinkering tile")]
		TinkeroidsUseTinkeringTile

// Model/Actions/TinkeroidsUseTinkeringTileAction.cs: no field; the tile is the player's current one
	public class TinkeroidsUseTinkeringTileAction : PlayerAction
	{
		public override ActionType Type => ActionType.TinkeroidsUseTinkeringTile;
		public override string ToString() => "uses the tinkering tile";
	}

// Logic/LostFleet/TinkeringTiles.cs
		/// <summary>
		/// Why the Tinkeroids may not use their tinkering tile now, or null when they may (LF p.13; RB p.16). The checks, in order:
		/// the Tinkeroids; their institute; the institute's action unused this round; a tile in play (null before the round's
		/// choice and in a state without tiles); for a mine tile, a mine left to build. The handler's Validate returns the
		/// message, and the server's offer and the institute's action space read it: one function, so they cannot drift apart.
		/// Whether the owed mine can be paid is the server's guard (SomePlanetMightBePaid), as for the Space Giants.
		/// </summary>
		public static string ActionRefusal(PlayerInGame player);

// Logic/Utils/RaceUtils.cs, GetPlanetaryInstituteActionInfo: the Tinkeroids' arm, only with a tile in play
		Race.Tinkeroids when player.State.CurrentTinkeringTile is { } tile
			=> new ActionInfo { Id = ActionType.TinkeroidsUseTinkeringTile, Name = $"Tinkering: {TinkeringTiles.Name(tile)}" },
```

  - `PlayerAction.cs`: `[JsonDerivedType(typeof(TinkeroidsUseTinkeringTileAction), nameof(TinkeroidsUseTinkeringTileAction))]`.
  - **`ActionRefusal`'s messages**, in its order:
    1. not the Tinkeroids → "Only the Tinkeroids use a tinkering tile";
    2. no institute → "You need your planetary institute to use your tinkering tile";
    3. `HasUsedPlanetaryInstitute` → "You have already used your tinkering tile in this round";
    4. `CurrentTinkeringTile` null → "You have no tinkering tile in play";
    5. a mine tile and no mine left (`BuildingUtils.HasSpareBuildingsOfType(BuildingType.Mine, player)` false) → "You have no mines left to build".
  - **The handler**, `TinkeroidsUseTinkeringTileActionHandler`, with a summary in the Moweyds handler's style. It says that `GameManager` checks no race for an institute action, so `ActionRefusal` does.
    - `Validate` returns `TinkeringTiles.ActionRefusal(Player)` when it is not null. No check lives outside that function.
    - `HandleImpl`, by the current tile:
      - **a mine tile:** `new SpecialActionUsedEffect(null, SpecialActionType.PlanetaryInstitute)`, `new TempTerraformationStepsGain(TinkeringTiles.FreeSteps(tile))`, `new PassTurnToPlayerEffect(Player.Id, ActionType.ColonizePlanet)`, exactly as `SpaceGiantsBuildMineActionHandler` (read it and mirror its order and any log);
      - **`ChargeFourPower`:** `SpecialActionUsedEffect`, `new PowerGain(4)` (as `UseTechnologyTileActionHandler`), then `PendingDecisionEffect(new PerformConversionOrPassTurnDecision())`;
      - **`OneQic`, `ThreeKnowledge`, `TwoQic`:** `SpecialActionUsedEffect`, `new ResourcesGain(new Resources { Qic = 1 | Knowledge = 3 | Qic = 2 }, "Tinkering tile")`, then the same decision.
    - `ResourcesGain` applies the 15-knowledge limit as it does everywhere (check in a test, never by editing `ResourcesGain`).
  - **Website, `enums.ts`:** `TinkeroidsUseTinkeringTile,` appended after `ChooseTinkeringTile` in `ActionType`.

- [ ] **Step 1: Write the failing tests** in `TinkeroidsTileActionTests`, each `[Trait("Rule", "LF-FACTION-22")]` unless marked.
  - **The game:** Task 1's game, `SkipSetupWithDefaultsUntil(ChooseTinkeringTile)`, then `Choose(tile)`. For rounds 4-6, `SkipToDecision(PendingDecisionType.ChooseTinkeringTile, 4)` then `Choose(tile)`.
  - **The move:** `UseTile()` is `new TinkeroidsUseTinkeringTileAction()`.
  - **Resources.** Every test that pays for a mine sets ore, credits and Q.I.C. with `Edit` (ore 20, credits 20, Q.I.C. 4) before the move, and measures what was paid. Targets come from `NewFactionPlayTests.ColonizableFrom(g, Race.Tinkeroids, type)`, so they are in range 1.
  - The tests:
    - theory `AMineTileBuildsAMineWithItsFreeSteps(TinkeringTileType tile, PlanetType planet, int ore, int vp)`, with the data of the table "What the numbers give":
      - `(MineWithOneFreeStep, Oxide, 1, 0)`, `(MineWithOneFreeStep, Swamp, 7, 0)`, `(MineWithOneFreeStep, Protoplanet, 7, 6)`;
      - `(MineWithThreeFreeSteps, Oxide, 1, 0)`, `(MineWithThreeFreeSteps, Swamp, 1, 0)`, `(MineWithThreeFreeSteps, Protoplanet, 1, 6)`.
      - Each time: `UseTile()`, then `MineOn(target)`. The mine stands, 2 credits and `ore` ore are paid, the VP rose by `vp` (no round tile scoring mines in this game: dictate it or read it and say so in a comment), and `TempTerraformationSteps` is null afterwards.
    - `WithoutATileTheSamePlanetCostsItsSteps` (`[Trait("Kind", "Other")]`, the table's comparison line): `MineOn(Oxide)` without the action pays 4 ore.
    - `NotOnAsteroidsNorAGaiaPlanet` (call 8): after `UseTile()` with `MineWithOneFreeStep`, a mine on asteroids is refused ("Asteroids take no terraforming"), and so is a mine on a Gaia planet ("A Gaia planet takes no terraforming"). Find the Gaia planet as 7b's test does.
    - `NothingElseUntilItsMineIsBuilt` (call 8): after `UseTile()` with a mine tile, a research step is refused ("Your action is not over").
    - `TheFreeStepsScoreAsSteps` (call 8): with the round tile that scores 2 VP a terraforming step, set as 7b's `TheFreeStepsScoreAsSteps` sets it, `MineWithOneFreeStep` on Oxide scores 2 VP. `MineWithThreeFreeSteps` on Swamp scores 6 VP and on Oxide 2 VP (RB p.23: the steps not needed are lost).
    - theory `ChargeFourPower` with the data `(4, 2, 0, 0, 6, 0)` and `(1, 5, 0, 0, 3, 3)` (RB p.9): power set by `Edit`, then `UseTile()`; the bowls after.
    - `TheResourceTilesGiveTheirResources`:
      - `OneQic` gives +1 Q.I.C. (round 1);
      - `TwoQic` gives +2 (round 4);
      - `ThreeKnowledge` gives +3 from 5, and from 14 reaches 15 (RB p.10).
    - `OnceARound`:
      - `ChargeFourPower` used, then `PassTurnAction`;
      - in the Tinkeroids' next turn of the round, `UseTile()` is refused ("already used your tinkering tile");
      - in round 2, with a new tile chosen, it is accepted.
    - `ItIsTheTurnsAction` (RB p.16):
      - after `UseTile()` with `OneQic`, a research step is refused, as `GameManager` refuses a second action of the turn ("already taken this turn's action");
      - in a fresh game, after a mine, `UseTile()` is refused the same way.
    - `RefusedWhenItCannotBeUsed`, each refused cleanly with its fragment:
      - the Terrans sending it ("Only the Tinkeroids");
      - the Tinkeroids after `Edit` clears `CurrentTinkeringTile` ("no tinkering tile in play");
      - after `Edit` removes their institute ("planetary institute");
      - with a mine tile after `Edit` sets their mines to 8 ("no mines left").
    - `AnUnusedTileIsLost` (LF p.13): `ChargeFourPower` chosen, the Tinkeroids pass without using it; in round 2 the tile is neither current nor among the tiles, and only the round 2 choice gives a usable tile.
    - `[Trait("Kind", "Other")] TheOfferNamesTheTile`: `RaceUtils.GetPlanetaryInstituteActionInfo` gives "Tinkering: Charge 4 power" with `ChargeFourPower` current, and null before the round's choice.
    - `[Trait("Kind", "Other")] ARollbackReplaysTheTileAction` (no `Edit` and no other shortcut, 7c's Gate 2; not a rule row: it compares the replay with the live engine). The model is 7b's `SpaceGiantsSpecialActionTests.ARollbackReplaysTheSpecialAction` (`LostFleet/SpaceGiantsSpecialActionTests.cs`, about lines 219-238).
      - **Why no `ColonizableFrom` here.** It puts a mine beside the target by `PlaceBuilding` (`NewFactionPlayTests.cs`, about line 205), a shortcut. `GameAtAction` replays only the stored moves (`GameManager.cs`, about lines 90-114), so the replay would lack that mine and diverge.
      - Round 1: `Choose(OneQic)`, `UseTile()`, `PassTurnAction`, and the Terrans pass.
      - `GameAtAction(<UseTile's id>)` shows the Q.I.C. one higher than at `GameAtAction(<the choice's id>)`, and `HasUsedPlanetaryInstitute` true; both equal the live game's values at those moves.
      - Round 2: `Choose(MineWithOneFreeStep)`, `UseTile()`.
      - **The target, chosen without a shortcut.** In the live game, right after `UseTile()`, read `new MapService(g.Game.BoardState.Map).GetHexesColonizableBy(<the Tinkeroids' player>)`. Keep the hexes that are:
        - a free planet of one of the Tinkeroids' four 1-step standard types (Oxide, Titanium, Volcanic or Ice with `R` against the Terrans);
        - neither asteroids nor a Gaia planet;
        - with `requiredQics` 0, or no more than the Q.I.C. the Tinkeroids hold.
      - Assert (`g.Expect`) that such a hex exists. Then name it as a constant of the test class, the way 7b names `IceNextToTheStart` (`"5outlined-0"`), with a comment saying how it was found. Assert also that the constant is among those hexes, so that a map change fails the test plainly.
      - The mine goes there with `MineOn(<the constant>)`, paid with what the Tinkeroids hold after two incomes (its cost is not asserted).
      - `GameAtAction(<the mine's id>)` equals the live game's state of the Tinkeroids: resources, mines, the structure on the hex, `TempTerraformationSteps` null, `HasUsedPlanetaryInstitute` true.
- [ ] **Step 2:** Run `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "FullyQualifiedName~TinkeroidsTileActionTests"`. They fail.
- [ ] **Step 3:** Implement as the Interfaces say.
- [ ] **Step 4:** Run `TinkeroidsTileActionTests` again: all pass. Flip LF-FACTION-22 to `tested`.
- [ ] **Step 5:** Run the three full suites of the Global Constraints. `cd Frontend/Web && pnpm check`.
- [ ] **Step 6: Commit.**

```bash
git add Backend Frontend/Web/src/lib/dto/enums.ts
git commit -m "feat: the Tinkeroids' institute uses the action of their tinkering tile once a round" -m "<co-author line>"
```

---

### Task 3: The choice and the tile on the page

**Commit rule:** commit on `feat/lost-fleet-tinkeroids` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

Follow the `api-contract` skill: both sides of the contract in this task's commit. (A new decision view model, two player view members, two actions the website sends, and the offer.)

**Files:**
- Server:
  - Modify `Backend/Server/Games/Views/ActivePlayerResolver.cs`, `Backend/Server/Games/Views/PlayerViews.cs`, `Backend/Server/Games/ActionReader.cs`.
  - Modify `Backend/Libraries/ViewModels/Decisions/PendingDecisionViewModel.cs` and the player state view model (the file that holds `ThreeStepPlanetTypes`).
  - Create `Backend/Libraries/ViewModels/Decisions/ChooseTinkeringTileDecisionViewModel.cs` and `Backend/Libraries/ViewModels/Actions/ChooseTinkeringTileActionViewModel.cs`.
- Website (`Frontend/Web/src/lib/`):
  - Modify `dto/interfaces.ts`, `utils/types.ts`, `utils/localization.ts`, `game-page/GamePage.svelte`, `game-page/workflows/utils.ts`, `game-page/workflows/rounds-phase/generic-action.workflow.ts`, `game-page/game-board/players/PlayerBoard.svelte`, and the player area that holds the board (`game-board/players/PlayerArea.svelte`).
  - Create `game-page/workflows/rounds-phase/choose-tinkering-tile.workflow.ts` and `game-page/dialogs/tinkering-tiles/ChooseTinkeringTileDialog.svelte`.
  - Add a `tinkeringTileFile(type)` helper (`1terra`, `4pw`, `q`, `3terra`, `3k`, `2q`) beside `raceNames` in `utils/race-utils.ts`.
- Tests: `Backend/Test/Server.Test/NewFactionsTests.cs`; Create `scripts/fixtures/setups/lost-fleet-solo-tinkeroids.json`.

**Interfaces:**
- Consumes: Task 1's decision and members, Task 2's `ActionRefusal`, `GetPlanetaryInstituteActionInfo` and `FreeSteps`.
- Produces:

```csharp
// ViewModels/Decisions/ChooseTinkeringTileDecisionViewModel.cs, added to PendingDecisionViewModel's [JsonDerivedType] list
	public class ChooseTinkeringTileDecisionViewModel : PendingDecisionViewModel
	{
		public override PendingDecisionType Type => PendingDecisionType.ChooseTinkeringTile;
		public override string Description => $"You must choose your tinkering tile for round {Round}";
		public int Round { get; set; }
		public List<TinkeringTileType> Tiles { get; set; }
	}

// ViewModels/Actions/ChooseTinkeringTileActionViewModel.cs
	public class ChooseTinkeringTileActionViewModel : ActionViewModel { public TinkeringTileType Tile { get; set; } }

// The player state view model, beside ThreeStepPlanetTypes
	[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public List<TinkeringTileType>? TinkeringTiles { get; set; }
	[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public TinkeringTileType? CurrentTinkeringTile { get; set; }

// ActivePlayerResolver.cs
	/// <summary>Whether the Tinkeroids' tile action is offered: the engine's ActionRefusal is null and, for a mine tile, a mine
	/// with its free steps could be paid, as the Space Giants' action (else the owed mine soft-locks the player). Read by the
	/// offer and by PlayerViews' institute action space, so both say the same.</summary>
	internal static bool TinkeringTileActionOffered(PlayerInGame player, GaiaProjectGame game, MapService mapService);
```

  - **`ActivePlayerResolver`:**
    - The institute branch: when `canUsePlanetaryInstitute` and the race is the Tinkeroids, add the offer `$"PI - {actionInfo.Name}"` with `InteractionState { CanUsePlanetaryInstitute = true }` and no hexes, **only when `TinkeringTileActionOffered`**. Write it as its own branch before the hex switch: the switch's `if (clickableHexes.Any())` would hide a hex-less offer.
    - `GetPendingDecision`'s switch: `ChooseTinkeringTileDecision d → new ChooseTinkeringTileDecisionViewModel { Round = d.Round, Tiles = d.Tiles.ToList() }`.
    - `TinkeringTileActionOffered` = `TinkeringTiles.ActionRefusal(player) is null && (TinkeringTiles.FreeSteps(tile) is not { } steps || SomePlanetMightBePaid(player, mapService, steps, 0, 0))`. `SomePlanetMightBePaid` stays private; the new function lives beside it.
  - **`PlayerViews`:**
    - `TinkeringTiles = state.TinkeringTiles?.ToList()` and `CurrentTinkeringTile = state.CurrentTinkeringTile`.
    - `PlanetaryInstituteActionSpace` gains a Tinkeroids arm **only when `state.TinkeringTiles != null`** (call 3: T's views stay as they are): `Kind = "planetary-institute"`, `Type = Race.Tinkeroids`, `IsAvailable = ActivePlayerResolver.TinkeringTileActionOffered(player, game, <the MapService built as ActivePlayerResolver builds it>)`.
  - **`ActionReader`:** `ChooseTinkeringTile` reads `ChooseTinkeringTileActionViewModel` into `ChooseTinkeringTileAction { Tile }`; `TinkeroidsUseTinkeringTile` returns `new TinkeroidsUseTinkeringTileAction()`, as the Space Giants' case does.
  - **Website:**
    - `interfaces.ts`: `PlayerStateDto.tinkeringTiles?: TinkeringTileType[]` and `currentTinkeringTile?: TinkeringTileType`.
    - `choose-tinkering-tile.workflow.ts` declares `ChooseTinkeringTileDecisionDto` (`round`, `tiles`) and `ChooseTinkeringTileActionDto` (`Type`, `Tile`), as `sort-incomes.workflow.ts` does. The workflow has one state, message "Choose your tinkering tile for round <n>", view `ActiveView.TinkeringTileDialog`, data the tiles. `PERFORM_ACTION` sends `{ Type: ActionType.ChooseTinkeringTile, Tile }`.
    - `types.ts`: `ActiveView.TinkeringTileDialog` appended, and added to `DIALOG_VIEWS`. `localization.ts`: `[ActiveView.TinkeringTileDialog, 'Tinkering tile']`. `GamePage.svelte`: the dialog's branch.
    - `ChooseTinkeringTileDialog.svelte`:
      - a dialog whose accessible name is exactly "Choose a tinkering tile";
      - one `button[aria-pressed]` per tile with `data-tinkering-tile="<n>"`, `aria-label` the tile's name, showing `Races/Tinkering/<file>.webp`;
      - a Confirm button, disabled until a tile is pressed;
      - the same markup pattern as `SelectRaceDialog`.
    - `utils.ts`: `fromDecision` gains the decision's case; `fromRoundsAction` gains `ActionType.TinkeroidsUseTinkeringTile` → `new GenericActionWorkflow(action.type, player.raceId!, tinkeringMessage(player.state.currentTinkeringTile))`.
    - `generic-action.workflow.ts`: a `tinkeringMessage(tile)` export. Its texts are:
      - "Use your tinkering tile: a mine with 1 free terraforming step?" (and "3 free terraforming steps" for the other mine tile);
      - "Use your tinkering tile: charge 4 power?";
      - "Use your tinkering tile: gain 1 Q.I.C.?", "... gain 3 knowledge?", "... gain 2 Q.I.C.?".
      - `getMessage` keeps its `default` throw; the tile's message is passed in.
    - **`PlayerBoard.svelte`:**
      - The `original` layout gets `tinkeringTile: { w: 0.135, h: 0.189, x: 0.236, y: 0.422 }` and `piAsTinkeroids: { w: 0.113, h: 0.153, x: 0.252, y: 0.449 }`, with the comments of "Pictures" (calibrated in Task 5).
      - When `player.state.currentTinkeringTile != null` (tile 0, `MineWithOneFreeStep`, is falsy: never test it by truthiness; `PlayerBoard.svelte` tests `lantidsInstituteTile` the same way), draw its picture in a box at `tinkeringTile` with `data-tinkering-tile="<n>"`, under the institute's action space.
      - `piActionKey` gains `Race.Tinkeroids` → `'piAsTinkeroids'`; `data-institute-action` is set for the Moweyds and the Tinkeroids (16), still not for base boards.
    - **The player area:** under the board, when `tinkeringTiles != null` and not empty, a small row of the tiles not yet placed, each `img[data-tinkering-left="<n>"]` with its name as `alt` (call 13).
    - **The status bar** needs no change: the server's `Reason` reads the decision's description for every viewer but the chooser.
  - **The fixture** `lost-fleet-solo-tinkeroids.json`: `lost-fleet-solo-darkanians.json` with `"factions":[16]` and `"terraformingRow":[0,1,2,3,4,5,6]` added, nothing else changed. With the Automa's Geodens (Volcanic, RB p.21), the Tinkeroids' three-step types are Volcanic, Terra and Swamp (LF p.8).

- [ ] **Step 1: Write the failing server tests** in `NewFactionsTests`. `StartSolo(race)` gains the Tinkeroids, through the new fixture, their institute on `I2-0`.
  - `TheTinkeringChoiceIsShownAndPlayed`:
    - In the solo game, at round 1's choice, the person's view has `pendingDecision.type` 11, `round` 1, `tiles` `[0, 1, 2]`.
    - An anonymous viewer's `activePlayer.reason` ends with "(Tinkeroids) must choose the tinkering tile of round 1".
    - The person's state shows `tinkeringTiles` `[0,1,2,3,4,5]` and no `currentTinkeringTile`.
    - After posting `{"Type":39,"Tile":1}` (PascalCase keys: `ActionReader` reads `"Type"` exactly, `ActionReader.cs` about lines 47-56), the view shows `currentTinkeringTile` 1, `tinkeringTiles` `[0,2,3,4,5]`, and no pending decision.
  - `TheTileActionIsOfferedShownAndPlayed`:
    - With `ChargeFourPower` current, the person's offers hold "PI - Tinkering: Charge 4 power" with type 40, and `planetaryInstituteActionSpace` is `{ kind: "planetary-institute", type: 16, isAvailable: true }`.
    - After posting it, `isAvailable` is false and the offer is gone.
  - `AMineTileIsOfferedOnlyWhenAMineCanFollow`:
    - With `MineWithOneFreeStep` current and `NothingToConvert` leaving no ore and no credits, the offer is absent and `isAvailable` is false.
    - With the resources arranged explicitly (ore 10, credits 10, Q.I.C. 3, through the class's arrangement helper, as 7b's `OfferedForAProtoplanetOnlyWhenItsThirdStepIsPaid` arranges them), both are there.
    - `AcceptedOnACopy` confirms the engine accepts it then.
  - `TheTileOfferMatchesWhatTheEngineAccepts`, as 7c's `OfferedExactlyWhereTheEngineAccepts`, for each tile of rounds 1-3 (one game each):
    - **The four tiles that owe nothing:** the offer is present exactly when `AcceptedOnACopy` accepts the action.
    - **The mine tiles:** the engine accepts the action whenever `ActionRefusal` is null, whether or not a mine can follow, while the server adds the owed mine's guard. So the claim is: offered implies accepted, and the two are equal whenever a mine can follow (`SomePlanetMightBePaid` true).
    - **The refused states**, each compared the same way: the action already used this round, no tile in play (before the round's choice is not reachable on the player's turn; clear it in the stored game as `AStateWithoutTilesShowsNothingNew` does), and, for a mine tile, no mine left (eight mines). In each, neither offered nor accepted, and `isAvailable` false.
  - `AStateWithoutTilesShowsNothingNew` (`[Trait("Kind", "Other")]`): game T's case without a recording. A dictated game with the Tinkeroids whose stored state's tiles are set to null before round 1. Change the stored document as `ShipPiecesTests` changes a stored game, or report why that is not possible and rely on T's replay. Its views have no `tinkeringTiles`, no `currentTinkeringTile`, no `planetaryInstituteActionSpace` for the Tinkeroids, and no choice.
- [ ] **Step 2:** Run `timeout 30m dotnet test ./Backend/Test/Server.Test/ --filter "FullyQualifiedName~NewFactionsTests"`: the new tests fail.
- [ ] **Step 3:** Implement the server side; run the class again: all pass.
- [ ] **Step 4:** Implement the website side. `cd Frontend/Web && pnpm check && pnpm build`.
- [ ] **Step 5:** Run the three full suites of the Global Constraints. Every replay passes unchanged.
- [ ] **Step 6: Commit.**

```bash
git add Backend Frontend/Web/src scripts/fixtures/setups/lost-fleet-solo-tinkeroids.json
git commit -m "feat: the tinkering tile's dialog, the tile on the Tinkeroids' board and its action on the page" -m "<co-author line>"
```

---

### Task 4: Every new faction pickable, and the pink pair

**Commit rule:** commit on `feat/lost-fleet-tinkeroids` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

Follow the `api-contract` skill: both sides of the contract in this task's commit. (The factions the server offers change; the website reads them through the existing offer and needs no change. Check `raceNames` and the avatar for 16 exist.)

**Files:**
- Modify: `Backend/Libraries/Engine/Enums/Race.cs`, `Logic/Catalog/ComponentSet.cs`, `Logic/Catalog/GameCatalog.cs`, `Commands/DictatedSetupValidator.cs`
- Modify tests: `Backend/Test/Rules.Test/LostFleet/CatalogTests.cs`, `LostFleet/NewFactionPickTests.cs`, `Backend/Test/Engine.Test/Logic/Utils/RaceUtilsTests.cs`, `Backend/Test/Server.Test/NewFactionsTests.cs`
- Modify: `.claude/skills/local-dev/SKILL.md` (lines 381-383: who brings the Tinkeroids in)

**Interfaces:**
- `Race.Tinkeroids` becomes `[ComponentSet(ComponentSet.LostFleet)]`; the comment on line 24 says that all four new factions are in play since part 7d (LF p.13).
- `ComponentSet.LostFleetUnfinished`, `GameCatalog.Members<T>.Unfinished` and `GameCatalog.DictatableFactions` are deleted (call 15). `DictatedSetupValidator` line 359 reads `GameCatalog.Factions(options.Expansion)`; its message stays.
- `grep -rn "Unfinished\|DictatableFactions" Backend Frontend/Web/src scripts .claude` finds nothing afterwards, except prose in old plans under `docs/`.

- [ ] **Step 1: Change the tests.** The tests renamed and their new assertions:
  - `CatalogTests.OnlyTheFinishedNewFactionsAreInTheDraws` → `TheLostFleetDrawsHoldEveryFaction` (`[Trait("Rule", "LF-FACTION-01")]`):
    - `GameCatalog.Factions(Expansion.LostFleet)` is the 14 base factions and the four new ones, 18 in all.
    - The base game's list is the 14 alone.
    - **Every colour holds two factions** (9 colours; LF p.16), so `RandomizeRaces`' draw by colour weighs every faction evenly again (7b's open question 6).
  - `RaceUtilsTests.ALostFleetDrawIsOnePerColourAndReachesTheFinishedNewFactions` → `ALostFleetDrawIsOnePerColourAndReachesEveryFaction`: the same 300 draws of 2 and of 4. No draw holds both turquoise factions, nor both pink ones (the draw part of the pink proof), each with a named message. The drawn set is the 18.
  - `NewFactionsTests.TheFinishedNewFactionsAreOffered` → `EveryFactionIsOffered`: the offer of a Lost Fleet game holds the 18.
  - `NewFactionsTests.APickedNewFactionTakesItsColourOutOfTheOffer`: the rows become `(Darkanians, Tinkeroids, 16)`, `(Tinkeroids, Darkanians, 16)`, `(SpaceGiants, Moweyds, 16)` and `(Moweyds, SpaceGiants, 16)`: 18 offered, less the picked faction and its pair (LF p.16).
  - `NewFactionsTests.AnAuctionCanOfferTheFinishedNewFactions` → `AnAuctionCanOfferTheNewFactions`: every auctioned faction is among the 18. No auction holds both turquoise or both pink factions (the drawn-auction part), each with a named message.
- [ ] **Step 2: Write the new pink tests** (the offer and the engine parts):
  - `NewFactionPickTests.TheDarkaniansAndTheTinkeroidsAreNeverBothPicked` (`[Trait("Rule", "LF-FACTION-01")]`, `[Trait("Rule", "SETUP-16")]` if the turquoise test carries it): `TheMoweydsAndTheSpaceGiantsAreNeverBothPicked`'s body, with the pink pair, in turn order and in an auction, both orders. Each second pick is refused cleanly with "other faction of this faction board".
  - `NewFactionsTests.ThePinkPairLeavesTheOfferTogether`: `TheTurquoisePairLeavesTheOfferTogether`'s body, with the Darkanians and the Tinkeroids. Chosen in turn order with each first, and picked for the auction. The second player is offered neither, and the engine refuses the other.
- [ ] **Step 3:** Run `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "FullyQualifiedName~CatalogTests|FullyQualifiedName~NewFactionPickTests"`. The renamed tests fail before the change, for the Tinkeroids' absence.
- [ ] **Step 4:** Make the change. Run the step's filter again: all pass. Update the `local-dev` skill's sentence: the draws, the pickers, the auction and the solo person's random faction offer all four new factions since part 7d. `WALK_PICK`'s accepted values gain 16 in Task 5.
- [ ] **Step 5:** Run the three full suites of the Global Constraints.
  - `SoloCreationTests` may now deal the person the Tinkeroids: `ScriptedPerson` answers the choice (Task 1). A failure there is this plan's defect; report the seed or the game.
  - `DictatedSetupTests` (line 259, the Tinkeroids dictated) passes unchanged.
- [ ] **Step 6: Commit.**

```bash
git add Backend .claude/skills/local-dev/SKILL.md
git commit -m "feat: the Tinkeroids are pickable, so every faction is in the Lost Fleet's draws; the pink pair never meets" -m "<co-author line>"
```

If Task 4 is blocked, stop before Task 5.

---

### Task 5: The robot plays the Tinkeroids' tiles; one game recorded

**Commit rule:** commit on `feat/lost-fleet-tinkeroids` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

**Shared machine:** the local database is shared with the owner's other checkout, whose apps may be running on ports 5080 and 3000: never reset the database, never stop the stack, never kill a process you did not start; this checkout's apps run on 5090 (API) and 3010 (website), and the robot takes `WALK_API_URL=http://localhost:5090 WALK_APP_URL=http://localhost:3010`.

**Files:**
- Modify: `scripts/walk/solo.mjs`, `scripts/walk/06-round.mjs`, `scripts/walk/common.mjs`, `.claude/skills/local-dev/SKILL.md`
- Possibly modify: `Frontend/Web/src/lib/game-page/game-board/players/PlayerBoard.svelte` (calibration, Step 4)
- Create: `Backend/Test/Server.Test/Recordings/solo-tinkeroids-lost-fleet.*` and its snapshots (by the tools)

**The scripts:**
- **Both walks see the new dialog.** `"Choose a tinkering tile"` joins `DIALOGS` in `solo.mjs` (line 277) and `06-round.mjs` (line 45). Its default handling is that of "Select a race": the first `button[aria-pressed]`, then Confirm. Without this the walk would see no move on the chooser's turn.
- **`solo.mjs`, `PICKABLE`** gains `16: "Tinkeroids"`; the `WALK_PICK` check's accepted values become 15 to 18.
- **`common.mjs`, `checkFactions`**:
  - the Tinkeroids have `tinkeringTiles` `[0,1,2,3,4,5]` and no `currentTinkeringTile` (LF p.2, p.13);
  - no other player has either key;
  - its line stays `factions: <n> checked`.
- **`solo.mjs`, every tinkering dialog** (any preference):
  - the dialog's `[data-tinkering-tile]` values, in order, must be the API's `pendingDecision.tiles`; an ERROR line otherwise;
  - after Confirm, in the API, the tile is current (`currentTinkeringTile !== undefined` and equal to it: tile 0 is falsy) and gone from `tinkeringTiles`, and the Tinkeroids' board shows `[data-faction-board="16"] [data-tinkering-tile="<n>"]`, scoped to the board's container because the dialog's buttons carry `data-tinkering-tile` too;
  - it logs `tinkering tile: round <r> chose <name>`.
  - At each round's start after round 1, before the choice, the API's player must not hold `currentTinkeringTile` (`!("currentTinkeringTile" in state)`; never a truthiness test, tile 0 is falsy): the tile left with its round.
  - **Every new wait is bounded:** each read of the dialog, of the API after Confirm and of the board uses `until(..., 10000)`, as the "Select a race" checks do; a wait that runs out is an ERROR line, never a hang.
  - In rounds 3 and 6 the walk sees no dialog and logs `tinkering tile: round <r> placed <name>` from the API.
- **`solo.mjs`, `WALK_PREFER=tinkering`** (added to `PREFERENCES` and documented in the header comment) and `WALK_EXPECT_TINKERING=1`:
  - In the dialog, `WALK_TINKERING_FIRST` says which tile to take when it is offered:
    - `power` (the default): `ChargeFourPower` (1) in rounds 1-3 and `ThreeKnowledge` (4) in rounds 4-6. Both are always offered once chosen (`ActionRefusal` asks nothing more of them), so the short games reach the action for sure.
    - `mine`: the mine tile (0 or 3), for the whole game AF.
    - Else the first tile offered.
  - In the actions, "PI - Tinkering: ..." (`isTinkeringAction = (t) => /^PI - Tinkering/.test(t ?? "")`) comes before every other preference.
  - Read the API's player before the click.
  - A mine tile's owed mine is built by the walk's usual click path (the first clickable hex).
  - **`checkTinkeringMove`**, after the move and its mine, in the game read from the API:
    - the player's `planetaryInstituteActionSpace.isAvailable` is false;
    - by the tile:
      - a mine tile: one mine more;
      - `ChargeFourPower`: 4 power moved, area I emptied first (RB p.9);
      - `OneQic` / `TwoQic`: Q.I.C. +1 / +2;
      - `ThreeKnowledge`: knowledge +3, or up to 15 (RB p.10);
    - on the page, the Tinkeroids' `[data-institute-action="16"]` shows the action token.
    - It logs `tinkering: <name> used in round <r>`. A miss is an ERROR line.
  - `WALK_EXPECT_TINKERING=1` fails the walk when no tile action was used. Without the feature no "PI - Tinkering" is ever offered, so the walk fails: this is the check that fails without the feature.
- **`walk.mjs` and `06-round.mjs`, `WALK_EXPECT_TINKERING_DIALOG=1`:** once the API's game shows round 1's Actions (no pending decision, round 1), the walk's log must already hold a step `dialog "Choose a tinkering tile"`; otherwise an ERROR line, and the walk exits 1 at its end. Without the feature the dialog never opens, so AH fails: the check that fails without the feature. The wait for the API read is `until(..., 10000)`.
- **`local-dev`** documents the dialog, `WALK_PICK=16`, `WALK_PREFER=tinkering`, `WALK_TINKERING_FIRST`, `WALK_EXPECT_TINKERING`, `WALK_EXPECT_TINKERING_DIALOG`, the fixture, and the commands of games AD, AE and AH below, with the recording that came from AD.

- [ ] **Step 1:** Change the scripts and the skill text. `node --check scripts/walk/solo.mjs`, `node --check scripts/walk/06-round.mjs`, `node --check scripts/walk/common.mjs`, `node --check scripts/walk/walk.mjs`.
- [ ] **Step 2:** `timeout 30m dotnet test ./Backend/Test/Server.Test/`: every case passes before anything is recorded.
- [ ] **Step 3: Run the walks.** This checkout's apps on ports 5090 and 3010. Run them one at a time, each as the Global Constraints say, with `WALK_API_URL=http://localhost:5090 WALK_APP_URL=http://localhost:3010` in front:

```bash
WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-tinkeroids.json WALK_AUTOMA_FACTION=11 WALK_START_HEXES=I2-0 WALK_PREFER=tinkering WALK_TINKERING_FIRST=power WALK_EXPECT_TINKERING=1 STEPS=10 timeout 15m node scripts/walk/solo.mjs   # game AD: the Tinkeroids dictated, the choice and the tile's action; recorded
WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-tinkeroids.json WALK_PICK=16 WALK_AUTOMA_FACTION=11 WALK_START_HEXES=I2-0 WALK_PREFER=tinkering WALK_TINKERING_FIRST=power WALK_EXPECT_TINKERING=1 STEPS=10 timeout 15m node scripts/walk/solo.mjs   # game AE: the Tinkeroids picked in the dialog, then the tile; not recorded
WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-2p-new-factions.json WALK_START_HEXES=I2-0,I4-0 WALK_EXPECT_TINKERING_DIALOG=1 timeout 15m node scripts/walk/walk.mjs   # game AH: game T's command, the two-player walk meets the dialog; not recorded
```

  - **If 10 steps do not reach the tile's action.** Round 1 opens with the incomes' order and the choice; the action is the Tinkeroids' first move. If the walk ends before it, raise `STEPS` to 14 once, and say so.
  - **Note the game ids** before the next walk (`solo.mjs` empties `.walk/`). Copy game AD's screenshots of the dialog and of the Tinkeroids' board to the scratchpad. Add a screenshot of the dialog (`.walk/solo-tinkering-dialog.png`) and of the board after the choice (`solo-tinkering-board.png`) to the walk if it keeps none.
  - **How the games are judged.**
    - AD and AE are judged by their steps passing and by their lines:
      - `picked: Tinkeroids, board Boards_original` and `terraforming board: 7 spaces checked` (AE only);
      - `factions: ... checked`, `starting structures: ... checked`, `terraforming board on Ships: checked`;
      - `tinkering tile: round 1 chose ...` and `tinkering: ... used in round 1`.
    - AH is judged by its steps, as T was, **and** by the step `dialog "Choose a tinkering tile"` for the Tinkeroids' player that `WALK_EXPECT_TINKERING_DIALOG=1` requires. If the 12 steps end before round 1's Actions, raise `STEPS` to 16 once and say so: AH does not pass without the line. Its live check 2 fails as on main.
    - Each gets at most three runs.
    - A tile offered and refused, a choice not shown, or a tile not drawn is this part's, and is fixed here.
- [ ] **Step 4: Look at the screenshots.**
  - The dialog shows the three tiles of rounds 1-3 as their pictures, one pressed after the click, and its Confirm.
  - On the Tinkeroids' board, the tile's orange octagon lies on the institute's orange octagon, and the action space's token sits inside it, centred, the orange rim showing round it, as 7c's look judged `piAsMoweyds`.
  - The tiles left are shown under the board.
  - The status bar's text for the other viewers is proved by Task 3's `TheTinkeringChoiceIsShownAndPlayed` (the server's `reason`), which the page shows as it shows every reason. No look is taken at it here: game AD has moved past the choice by the time its screenshots are read.
  - Adjust `tinkeringTile` and `piAsTinkeroids` where they are off, and note the values in their comments. Then run game AD once more (counted in its three runs) only if a change touched a checked selector.
- [ ] **Step 5: Add the recording.**
  - Run `pnpm recording:add <game AD's id> solo-tinkeroids-lost-fleet`, then `UPDATE_SNAPSHOTS=1 timeout 30m dotnet test ./Backend/Test/Server.Test/ --filter "FullyQualifiedName~GameListsTests"`.
  - Restore the line-ending churn as the Global Constraints say, never touching a file of the new recording.
  - In the end, `git status --short Backend/Test/Server.Test` lists only files of the new recording.
  - Then run `timeout 30m dotnet test ./Backend/Test/Server.Test/`: every case passes.
  - The report says that the recording's views hold:
    - the `ChooseTinkeringTile` decision;
    - `tinkeringTiles` and `currentTinkeringTile`;
    - the Tinkeroids' `planetaryInstituteActionSpace`;
    - `boardState.terraformingRow`;
    - and no `SelectRace` offer.
- [ ] **Step 6:** Stop what you started; ports 5090 and 3010 free. **Step 7: Commit.**

```bash
git add scripts .claude/skills/local-dev/SKILL.md Backend/Test/Server.Test Frontend/Web/src
git commit -m "test: the robot chooses the Tinkeroids' tiles and uses them; one game recorded" -m "<co-author line>"
```

If the apps cannot be started: commit Step 1 only, and report that the walks and the recording are owed. If Task 5 is blocked, stop before Task 6.

---

### Task 6: Whole games of the Tinkeroids and of the Darkanians with their institutes

**Commit rule:** commit on `feat/lost-fleet-tinkeroids` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

**Shared machine:** the local database is shared with the owner's other checkout, whose apps may be running on ports 5080 and 3000: never reset the database, never stop the stack, never kill a process you did not start; this checkout's apps run on 5090 (API) and 3010 (website), and the robot takes `WALK_API_URL=http://localhost:5090 WALK_APP_URL=http://localhost:3010`.

**Files:**
- Modify: `scripts/walk/solo.mjs`, `.claude/skills/local-dev/SKILL.md`

**The scripts:**
- **`WALK_PREFER=institute`** (added to `PREFERENCES`), beside 7c's `ring`:
  - Until the player's planetary institute stands: when "Upgrade" is offered and the player can pay it, choose it, aimed at the player's trading station, else its mine. Among the buildings then offered, take "Planetary Institute", else "Trading Station".
  - It logs `institute: built in round <r>` once.
  - **7c's `ring` path is left untouched:** `institute` is a new branch beside it, which may copy the ring's upgrade lines but changes none of them. The diff shows no changed line in the ring's code, so game AA's command need not be run again. (Had the ring's path been refactored, AA's short command would have to be run once.)
- **The Darkanians' institute check** (`WALK_EXPECT_DARKANIANS_GAIN=1`, any preference):
  - Once the Darkanians' institute stands, the walk prefers a mine on a hex of a space or deep-space sector where they have no structure. On this map that is a hex whose id does not start with "I": an interspace tile is no sector (`NewFactions.DarkaniansInstituteGain`'s summary).
  - After such a mine it checks, within `until(..., 10000)`, that the game's log holds the institute's gain for that move (the `ResourcesGain` reason "Planetary Institute" of `DarkaniansInstituteGain`; read its exact log text from a rule test or the effect), or else that the API's credits are 2 higher than the mine's 2 credits of cost leave them. Knowledge is not the measure: it stops at 15 (RB p.10).
  - It logs `darkanians institute: +2 credits +1 knowledge on <hex>`; a miss is an ERROR line.
  - The flag makes the walk exit 1 when the gain was never seen. Without the feature no gain comes, so the walk fails.
- **`local-dev`** documents `WALK_PREFER=institute`, `WALK_EXPECT_DARKANIANS_GAIN`, and the commands of games AF and AG.

- [ ] **Step 1:** Change the script and the skill text. `node --check scripts/walk/solo.mjs`.
- [ ] **Step 2: Run the whole games**, one at a time, each as the Global Constraints say (`timeout 45m`, two runs each at most), with `WALK_API_URL=http://localhost:5090 WALK_APP_URL=http://localhost:3010` in front:

```bash
WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-tinkeroids.json WALK_AUTOMA_FACTION=11 WALK_START_HEXES=I2-0 WALK_FULL=1 WALK_PREFER=tinkering,new-planets WALK_TINKERING_FIRST=mine WALK_EXPECT_TINKERING=1 timeout 45m node scripts/walk/solo.mjs   # game AF: a whole game of the Tinkeroids using their tiles; not recorded
WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-darkanians.json WALK_AUTOMA_FACTION=11 WALK_START_HEXES=I2-0 WALK_FULL=1 WALK_PREFER=institute,new-planets WALK_EXPECT_DARKANIANS_GAIN=1 timeout 45m node scripts/walk/solo.mjs   # game AG: a whole game of the Darkanians with their institute's gain; not recorded
```

  - **How the games are judged.** Each must print `walk:solo: ENDED` with its scores.
  - The report gives, for AF:
    - the tile chosen or placed in each round;
    - the tile actions used (at most one a round, six in all), with the lines of `checkTinkeringMove`;
    - any round where the tile was not used, and why (not offered: say whether a mine could follow; or the walk preferred another move).
  - For AG:
    - the round the institute was built;
    - each `darkanians institute` line;
    - any ERROR line.
  - A stop of the no-progress guard on the two known bugs is an environment-class stop, reported with the log's last lines. The first bug can meet a mine tile's owed mine. A tile offered and refused is this part's, and is fixed here.
- [ ] **Step 3:** Stop what you started; ports 5090 and 3010 free.
- [ ] **Step 4: Commit.**

```bash
git add scripts .claude/skills/local-dev/SKILL.md
git commit -m "test: whole solo games of the Tinkeroids using their tiles and of the Darkanians with their institute" -m "<co-author line>"
```

If the apps cannot be started: commit Step 1 only, and report that the whole games are owed.

---

### Task 7: The checks CI runs

**Commit rule:** commit on `feat/lost-fleet-tinkeroids` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

**Shared machine:** the local database is shared with the owner's other checkout, whose apps may be running on ports 5080 and 3000: never reset the database, never stop the stack, never kill a process you did not start; this checkout's apps run on 5090 (API) and 3010 (website), and the robot takes `WALK_API_URL=http://localhost:5090 WALK_APP_URL=http://localhost:3010`.

- [ ] **Step 1: Compare the coverage.**
  - Run `pnpm rules:coverage`: it exits 1 as before this plan. Compare its uncovered members with a run on an export of `a0d99bc9` (`git archive` into a scratch folder). Compare the two lists by hand (Windows paths, as slices 4e to 7c did).
  - **No new member may be uncovered without a truthful row** in `COVERAGE-EXCEPTIONS.md`. That covers every member of:
    - `Logic/LostFleet/TinkeringTiles.cs` (`All`, `IsForRound`, `Choosable`, `Name`, `FreeSteps`, `ActionRefusal`);
    - `Logic/ActionHandlers/Rounds/ChooseTinkeringTileActionHandler.cs` and `TinkeroidsUseTinkeringTileActionHandler.cs`;
    - `Logic/Entities/Effects/TinkeringTileChosenEffect.cs`;
    - `Model/Decisions/ChooseTinkeringTileDecision.cs` (its `Description`, read by the server's reason);
    - `Model/Actions/ChooseTinkeringTileAction.cs` and `TinkeroidsUseTinkeringTileAction.cs` (their `ToString`, read by the logs; follow the Moweyds' action's row if one exists);
    - `Logic/GameManager.cs` (`PerformUpkeep`'s new case and helper, `CheckTheTurnAllowsTheAction`'s guard);
    - `Logic/Utils/Factory.cs` (`InitialPlayerState`'s arm);
    - `Logic/Utils/RaceUtils.cs` (`GetPlanetaryInstituteActionInfo`'s new arm: its row, line 238, names the Moweyds' arm; add the Tinkeroids' and correct the line).

    Prefer a rule test; a row's reason names the arm and why no rule test reaches it.
  - **Deleted members.** Rows of `GameCatalog.DictatableFactions` or `Members<T>.Unfinished`, if any, are removed.
  - **Line numbers.** A note that cites a line number this plan moved is corrected: the `Logic/LostFleet/NewFactions.cs` rows (lines 209-211) and the `RaceUtils.cs` rows (lines 236-242).
  - **Covered members.** A listed member that this plan made fully covered is removed from the table (the script fails on it).
  - **Committing.** When this step changed a file, commit before the next step:

```bash
git add Backend/Test/Rules.Test
git commit -m "test: the tinkering tiles are covered or listed with a true reason" -m "<co-author line>"
```

  With nothing to commit, say so in the report.
- [ ] **Step 2: Run `local-ci`.** With a clean tree, run the `local-ci` skill on the sides the diff selects, with base `a0d99bc9` (the commit the controller wrote in the header). It is the last thing run.
- [ ] **Step 3: Report.** The report gives:
  - the `local-ci` table;
  - the coverage comparison;
  - what the robot ran and saw: games AD, AE and AH (Task 5), with the screenshots and the calibrated geometry; games AF and AG (Task 6); the recording `solo-tinkeroids-lost-fleet`;
  - the tests of an earlier part this plan changed: the five named in the Global Constraints, and every test of Task 1's one allowed kind;
  - that no existing recording changed, and why (the gate, call 3);
  - that the four new factions have each been played to the end using their abilities: the Space Giants (7b's W), the Moweyds (7c's AC), the Tinkeroids (AF) and the Darkanians (AG), or which of AF and AG is owed and why;
  - that the Space Giants' institute (one tech tile at once, LF p.13) rests on rule and server tests alone: no robot game has built it. Game W used their special action, not their institute;
  - what is owed to slices 8 and 9 and to the owner's scans (the header's list);
  - any robot stop counted as environment-class, with its log lines;
  - the sixteen author's calls and the seven open questions, as still open for the owner;
  - this line, as written: "the epic must not reach `main` before the owner answers the new factions' provisional numbers (7c's open question 1) and 7d's open questions 1 to 4; recording AD (`solo-tinkeroids-lost-fleet`) depends on calls 1 to 3".

---

## 7c's Gate 2 lessons, applied from the start

- **M1.** `TinkeringTileChosenEffect` is added to `ActionEffectsApplier`'s explicit list (Task 1). The tile action uses only effects already in it.
- **Minor 4.** Rollback tests (`ARollbackReplaysTheChoice`, `ARollbackReplaysTheTileAction`) use no `Edit`. Every other test that pays sets its resources with `Edit`.
- **Minor 5.** The refusal function returns the message or null (`TinkeringTiles.ActionRefusal`).
- **Minor 6.** The Tinkeroids' action space has its own arm, and its `isAvailable` is the offer's own function (`TinkeringTileActionOffered`).
- **Minor 7.** `TinkeringTileChosenEffect` logs nothing: the action's `ToString` is already logged.
- **Minor 3.** The robot's checks write an ERROR line when a view member the game must have is missing (the dialog's tiles, the current tile, the action space).
- **Minor 9.** Tasks 4 and 5 end with "If Task N is blocked, stop before Task N+1."

## Risks

1. **Every round's start now passes through a new step.** A mistake there would change every game. The gate keeps it to states with tiles. Task 1's full suites and every replay prove the rest unchanged.
2. **Random games and helpers now meet the choice.**
   - `SoloCreationTests` and `ScriptedPerson`: answered in Task 1.
   - `RuleGame.SkipToRound` and `SkipToGameEnd`: through `DefaultAnswer`.
   - Rule tests that cross a round by their own steps with the Tinkeroids: the one allowed change.
   - The walks: the dialog in both `DIALOGS`.
   - `scripts/web-play.mjs` plays base games only. If it can deal a new faction, it may stall on the dialog: check in Task 5 with `grep -n "DIALOGS\|dialog" scripts/web-play.mjs`, and add the title there if it reads dialogs by title.
3. **The 2-player walk was not run after 7c changed `03-create`.** Game AH runs it. A failure before the rounds is 7c's, to be reported, not fixed here unless it is one line.
4. **Known bug 1 (conversions spending the owed mine's Q.I.C.)** can stall AF on a mine tile. It is reported as environment-class.
5. **Robot time.** AD, AE and AH take up to 15 minutes each, and AF and AG up to 45 each: about 2 hours and 15 minutes at most, plus retries (three runs of a walk, two of a whole game).
6. **Part 7c's fix wave was still moving lines** when this plan was written (`a16fc84e`). Every line number here is "about"; follow the code at `a0d99bc9`.
7. **T replays unchanged only through the gate.** If a later change gives tiles to a state without them (open question 3's other reading), T must be recorded again by its documented command, in that change's commit.
8. **The tile's geometry is measured on a picture** that the owner's scans may replace. It is calibrated on screen in Task 5 and redone with the scans.

## Gate 2 review (2026-12-04)

Verdict REVISE (light): 1 major, 12 minor; the design held (the subphase switches, the gate, the pink pair, the rules' reading). Folded in:

- **M1.** `ARollbackReplaysTheTileAction` (Task 2) no longer uses `ColonizableFrom`, whose mine is a shortcut that `GameAtAction`'s replay lacks. Its round 2 target is read from `MapService.GetHexesColonizableBy` in the live game, asserted to exist, and named as a constant, after 7b's `ARollbackReplaysTheSpecialAction` and `IceNextToTheStart`. Its cost is still not asserted.
- **Minor 1.** Both rollback tests carry `[Trait("Kind", "Other")]`: they compare the replay with the live engine, not a rule.
- **Minor 2.** The server test posts `{"Type":39,"Tile":1}`: `ActionReader` reads `"Type"` exactly.
- **Minor 3.** For the mine tiles the claim is "offered implies accepted, equal whenever a mine can follow". The comparison also runs where `ActionRefusal` is not null: used, no tile in play, no mine left (`TheTileOfferMatchesWhatTheEngineAccepts`, renamed).
- **Minor 4.** Tile 0 is falsy: the board tests `currentTinkeringTile != null`, the robot tests presence with `in` or `!== undefined`, and the board check is scoped to `[data-faction-board="16"]`, since the dialog's buttons carry `data-tinkering-tile` too.
- **Minor 5.** Game AD (recorded, `STEPS=10`) and AE choose `ChargeFourPower`, always offered, through `WALK_TINKERING_FIRST=power`. AF keeps the mine tiles first (`WALK_TINKERING_FIRST=mine`). Task 3's mine-tile offer test arranges its ore, credits and Q.I.C. explicitly.
- **Minor 6.** The status-bar look of game AD at the choice is dropped; `TheTinkeringChoiceIsShownAndPlayed` proves the reason.
- **Minor 7.** Game AH cannot pass without the feature: `WALK_EXPECT_TINKERING_DIALOG=1` requires the step `dialog "Choose a tinkering tile"` once round 1's Actions are reached.
- **Minor 8.** Every new robot wait, the checks after Confirm included, is `until(..., 10000)`.
- **Minor 9.** Game AG checks the log's "Planetary Institute" gain or credits +2, not knowledge, which caps at 15.
- **Minor 10.** 7c's `ring` path is left untouched; `institute` is added beside it, so game AA need not run again.
- **Minor 11.** The header's "New" list: only the choice has an action view model; the tile's action has none, like `SpaceGiantsBuildMine`.
- **Minor 12.** `AStateWithoutTilesGetsNoChoice` asserts no `ChooseTinkeringTileDecision`; the Tinkeroids still sort their incomes.
- **What was missing.**
  - Task 7's report says that the Space Giants' institute (a tech tile at once) rests on rule and server tests alone, with no robot game.
  - `TheAutomaWaitsForTheChoice` names its setup: `StartLostFleetSolo` as `NewFactionSetupTests` part (e), and the test class's helper `SoloGameAtTheFirstChoice()` (placement as `NewFactionPickTests.PlaceTheStartingStructures`, then `SkipToDecision`).
