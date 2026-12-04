# The Lost Fleet, slice 7c: the Moweyds' power rings and the terraforming board on screen — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The Moweyds get the rest of their faction and become pickable. The terraforming board shows on the website.
- **The power rings.** Once the Moweyds' planetary institute stands, once a round, as their action, they put a power ring on a planet of theirs that has none. The power value of their structure on that planet rises by 2, for every rule that reads it: the power charged to neighbours, federations, and the views. There are 6 rings.
- **Pickable.** The Moweyds move to `ComponentSet.LostFleet`, so the draws, the pickers, the auction and the solo person's random faction offer them. The turquoise pair, the Moweyds and the Space Giants, never meet in one game: not in a draw, a pick or an auction. The engine now refuses a second pick of a faction, or of its pair, in an auction game too.
- **The terraforming board on screen.** The board view carries the row (`boardState.terraformingRow`). The website draws `Boards/Overlays/TerraformingBoard.webp` with the row in the picker and the auction dialog, and on the tab Ships.
- **The robot** picks the Moweyds, builds their institute and places rings. One dictated game is recorded. The four recorded games whose views now hold the row are recorded again. A base game, and a Lost Fleet game without a row, change in nothing.

**Architecture:**
- **The rings are a list of hex ids on the player's state** (`PlayerState.PowerRingHexIds`, null until the first ring, left out of the document when null). A ring lies on the planet, under the structure (LF p.13), so it stays when the structure is upgraded. So `Building.Factory` adds 2 to the power value of any structure it creates on a ringed hex, and the ring's own effect adds 2 to the structure already there.
- **Every rule reads the stored `Building.PowerValue`.** That covers the power charged to neighbours (`PowerManagementUtils.GetChargePowerEffects`), federations (`FederationFinder`, `Federation.TotalPowerValue`, `PowerValueInFederation`) and the views (`BoardViews.Building`). So raising the stored value once covers them all. The Automa reads no power value (checked: `Logic/Automa` has no `PowerValue`). The two existing relative changes, the Bescods' institute (+1) and the standard tile that makes big structures worth 4 (±1), add to the stored value and keep the ring.
- **The action is an institute action, the Firaks' and the Ambas' shape.** A new last member of `ActionType` carries `[PlanetaryInstituteAction(Race.Moweyds)]`. Its action carries a `HexId`. `RaceUtils.GetPlanetaryInstituteActionInfo`, the institute switch of `ActivePlayerResolver`, `PlayerViews.PlanetaryInstituteActionSpace`, `ActionReader` and the website's `PlanetaryInstituteActionWorkflow` each get the Moweyds' arm. One engine function, `NewFactions.PowerRingRefusal`, returns why a hex cannot take a ring, or null. It decides the handler's check, the offer's hexes and whether the institute's action space is available, so the page offers exactly what the engine accepts. The action owes no further move, so it cannot soft-lock; it is offered only when a planet can take a ring.
- **The auction's picks are taken factions.** `SelectRaceActionHandler` reads the factions taken from the players' `RaceId` and, in an auction game, from `AuctionState.AvailableRaces`. The proof that the turquoise pair never meets needs it.
- **The terraforming row joins the board view** (`BoardStateViewModel.TerraformingRow`, left out when null). One new website component draws the board picture with the seven planet markers.

New: one `ActionType` member with its action, view model and handler; one effect; one stored member; two view members (both left out when empty). No route, no migration, no new decision, no new `MoveEventKind`.

**Tech Stack:** C# / .NET 11 (Engine, Server, xunit), SvelteKit 5 (`Frontend/Web`), Playwright scripts (`scripts/walk`).

**Spec:** `docs/superpowers/specs/2026-12-02-lost-fleet-expansion-design.md`, these sections:
- "The four new factions": the table (the Moweyds' row) and "Abilities and planetary institutes";
- "The switch" (the catalog);
- "Constraints" (the lists kept by hand for a new `ActionType`; refusals are never exceptions);
- "Where the remaining pieces show on the website": the terraforming board, and the power ring under the structure;
- "Tests and the robot": "A later slice changes what an expansion game's views hold, so it records the earlier slices' expansion games again in the same commit";
- row 7 of "Slices".

The notes of slice 7: `docs/superpowers/plans/drafts/2026-12-04-lost-fleet-slice-7-notes.md`. Read "Later parts", 7c, open question 1, "Changes to the scopes of the later parts" (items 3 to 6) and "New open questions for the owner (7b)" item 5.

**Rulebook text.** `.rulebook/lost-fleet.txt` holds the Lost Fleet's. It is git-ignored; run `pdftotext -layout ~/Downloads/GaiaProject_LostFleet_Rulebook.pdf .rulebook/lost-fleet.txt` when it is missing. The base rulebook is not in `.rulebook/`: read it with `pdftotext -layout ~/Downloads/GaiaProject_Rulebook.pdf <scratch>/rb-base.txt`, into the scratch folder, never into the repository. The pages:
- LF p.2: components, "6 Power Rings (for the Moweyds faction)";
- LF p.7, p.8: "Choosing Your Faction", the terraforming board and its example;
- LF p.13, "Appendix I: New Factions": the Moweyds;
- LF p.16: the faction pairs ("MoWeyds / Space Giants");
- RB p.14: power value (mine 1, trading station and research lab 2, planetary institute and academies 3) and federations (at least 7);
- RB p.17: "Passive Action: Charge Power";
- RB p.2, p.6, p.19: one faction per faction board (SETUP-16);
- RB p.22: the Lost Planet;
- RB p.24: the standard tile that makes the institute and academies worth 4.

**Pictures**, under `Frontend/Web/static/assets/Resources`:
- `Races/Boards_original/Moweyds.webp` (1114 x 635, cut above the name, turquoise). The institute's box, left of the middle row, shows its cost (6 credits, 4 ore), its income (4 power, 1 power token) and an orange octagon with a ring: the action.
  - The author measured the octagon at x 250-395 and y 245-362 of the picture, so x 22.4-35.5% and y 38.6-57.0%.
  - Through 7a's `cutBoardBox` (top 0.1042, left 0.009, width 0.984, the cut picture's height 0.8855 of the board) that is board fractions x 0.229, y 0.446, w 0.128, h 0.163.
- `Markers/PowerRing.webp` (195 x 210): a turquoise hexagonal ring with two purple dots at its top, the "+2" of the power value.
- `Boards/Overlays/TerraformingBoard.webp` (240 x 373): two faction cards at the top (the Moweyds turquoise left, the Tinkeroids pink right), then the spaces 1 to 7, four in a row and three below.
  - The author's measure of the squares, in % of the picture: row 1 at top 61.7%, lefts 4.2, 30.0, 55.8 and 81.3%; row 2 at top 85.3%, lefts 17.1, 42.9 and 68.8%. Each square is about 14.6% wide and 9.9% high.
  - Calibrate them in Task 5.
- `Markers/Planets/<PlanetType>.webp`: the planet markers that 7a's three-step spaces already use.

**Branch:** `feat/lost-fleet-moweyds`, cut from `epic/implement-lost-fleet` once part 7b is merged there. Start commit: `036057bb` (the controller writes it here). The controller made the branch; no task creates or switches a branch. When the part is done, the controller squash-merges it into `epic/implement-lost-fleet` on this machine. Nothing is pushed, this plan opens no pull request, and nothing ever touches `main`. The `dev-flow` skill still names `develop/upgrade`: that branch is retired, so ignore those lines.

**Both Moweyd parts are done in this part.** The notes make a faction pickable only when every part of it is done. The Moweyds' ground came in 7a, and their rings come here, so they become pickable here (Task 4). The Tinkeroids stay in `LostFleetUnfinished`.

**Owed to later parts and slices, to be said in the report of the last task:**
- (a) **Part 7d:**
  - The Tinkeroids' tiles. The Tinkeroids move to `ComponentSet.LostFleet`, and the set `LostFleetUnfinished` is deleted.
  - The tests that say "the 17" become plain "every faction" tests.
  - The same colour proof for the pink pair (the Darkanians and the Tinkeroids). This part's engine fix (Task 3) and its tests are the model.
  - The robot plays each new faction through a whole game using its ability. This part's `WALK_PREFER=ring` builds an institute on the way, so it is the model of 7d's "a preference that builds the institute".
  - `WALK_PICK` gets 16 "Tinkeroids".
  - The Tinkeroids' institute action needs a `piAs...` geometry on the `original` layout, as the Moweyds' does here.
- (b) **Slice 9:** the terraforming board with 3 and 4 seats on the page (only 1 and 2 seats can be created today).
- (c) The overlay positions of the Moweyds' cut board (7a's call 10), the institute's action space measured here, and the picker's cut picture (7b's call 7) are all redone when the owner's scans arrive.

**What slices 1 to 6 and parts 7a and 7b leave, which this plan builds on.** Read the code, it is the authority. This plan was checked on 2026-12-04 against `feat/lost-fleet-giants-darkanians` at `59dc3527`, part 7b's last commit before its final fix wave; a few of the files below were still changing. Where a name or a line below differs from the code at `036057bb`, follow the code and say so in the report.

**Engine:**
- `Enums/Race.cs`: `Darkanians = 15` and `SpaceGiants = 18` are `[ComponentSet(ComponentSet.LostFleet)]`; `Tinkeroids = 16` and `Moweyds = 17` are `[ComponentSet(ComponentSet.LostFleetUnfinished)]`, under a comment naming "part 7b".
- `Enums/ActionType.cs`: the last member is `SpaceGiantsBuildMine` (`[AvailableInPhase(GamePhase.Rounds)] [RaceAction(Race.SpaceGiants)]`). There are three institute actions: `IvitsPlaceSpaceStation`, `FiraksDowngradeResearchLab` and `AmbasSwapPlanetaryInstituteAndMine`, each `[PlanetaryInstituteAction(Race.X)]`. `ActionState.ActionTaken` sets `HasUsedPlanetaryInstitute` from that attribute. **`GameManager` checks only `[RaceAction]`, never `[PlanetaryInstituteAction]`, against the player's race** (about line 407). The institute handlers check the institute and the target, not the race.
- `Logic/ActionHandlers/Rounds/FiraksDowngradeResearchLabActionHandler.cs` and `AmbasSwapPlanetaryInstituteAndMineActionHandler.cs` are the model. `InitializeImpl` finds `_targetHex` with `Single` (it throws on an unknown id). `HandleImpl` adds `SpecialActionUsedEffect(null, SpecialActionType.PlanetaryInstitute)`, and the Ambas then `new PendingDecisionEffect(new PerformConversionOrPassTurnDecision())`. `Model/Actions/FiraksDowngradeResearchLabAction.cs` holds `HexId`.
- `Model/Board/Building.cs`:
  - `Factory.Create(type, player, hexId, planetType)` sets `PowerValue = GetActualPowerValue(type, planetType, player)`: 1, 2, 2, 3, 3, 4 for the big structures with the tile `PassiveBigBuildingsWorth4Power`, +1 for the Bescods on Titanium with their institute, the Lost Planet 1, and Gaiaformers, satellites and space stations 0.
  - `PowerValueInFederation` (the Ivits' station +1).
  - `Clone`.
- `BuildingDeployedEffect` makes every structure through `Factory.Create`, the upgrades and the Lost Planet included (lines 37 and 53).
- `Logic/Utils/PowerManagementUtils.GetChargePowerEffects`: the highest `PowerValue` of each other player's structures within 2, then `ChargePowerDecision.FromBuildOrUpgrade(action, amount)` (`"must decide whether to charge {Amount} power for {Amount - 1}VP"`); 1 power is charged at once, with no decision.
- `UpgradeExistingStructureActionHandler`: the upgrade's federation gets `ChangePowerValueOfFederationEffect(fed.Id, +1 or +2)`. That effect is applied apart in `ActionEffectsApplier` (line 57).
- `Logic/Utils/RaceUtils.cs`: `GetPlanetaryInstituteActionInfo(player)` (about line 96: the Ambas "Swap", the Firaks "Downgrade", the Ivits "Space Station", else null); `GetColor`; `RandomizeRaces`.
- `Logic/LostFleet/NewFactions.cs`: `SpaceGiantsFreeSteps`, `IsNew`, `StartingStructure`, `StartsWithShuttleOn`, `StartingPlanetType`, `StepsToStandardPlanet`, `GaiaPlanetQic`, `InstituteGivesATechTile`, `DarkaniansInstituteGain`.
- `Logic/LostFleet/TerraformingBoard.cs`:
  - `StandardTypes`;
  - `ThreeStepTypes(row, players)`;
  - `Assign(game)`, which does nothing without a row or before every player has a faction and a state. Its callers are `RaceSelectedEffect` (not an auction), `AuctionEndedEffect` and `GameManager.CreateGame` (line 333).
  - `BoardRandomizer` lays the row (line 67) in every Lost Fleet game, or takes the dictated one.
- `Logic/LostFleet/LostFleetRules.Name(Spaceship)`: "T F Mars" for `TFMars`.
- `Logic/Entities/Effects/ShuttlePlacedEffect.cs` logs `$"Explores the {Ship}."`, so "Explores the TFMars." for the Moweyds' starting shuttle. `PlaceInitialStructureActionHandler` adds it (line 37, comment "A placed shuttle, not an exploration").
- `Logic/ActionHandlers/Setup/SelectRaceActionHandler.cs`:
  - `RaceHasBeenPickedAlready` and `OtherFactionOfTheBoardHasBeenPicked` read only `game.Players[].RaceId`;
  - in an auction, `RaceSelectedEffect` adds the pick to `game.Setup.AuctionState.AvailableRaces`, and `RaceId` stays null until `AuctionEndedEffect`;
  - `Rules.Test/LATER.md` line 39 records the gap.
- `Model/Players/PlayerState.cs`: `ThreeStepPlanetTypes` and `Artifacts` are the model of a member left out when null (`[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]`), copied in `Clone`. `Engine.Test/DataAccess/StoredMembersBaselineTests` fails on a new member written for base games; `StoredMembers.baseline.txt` is never edited.

**Rule tests:**
- `RuleGame`:
  - `StartLostFleet(params Race[])`, with an overload taking `Action<DictatedSetup>` (`s => s.TerraformingRow = R`), and `StartLostFleetSolo`;
  - `StartWithoutRaces(players, options)`: the introductory board, **with no terraforming row and no asteroids or protoplanets**;
  - `Create(players, options)` and `Create(CreateGameCommand, createdBy)` (`GameManager.CreateGame` itself);
  - `SkipSetupWithDefaults()`: the Moweyds' mine on `I4-0`, a protoplanet of the interspace, beside the Ice planet `5outlined-0`;
  - `PlaceBuilding(race, hexId, type)`, which makes the structure through `Building.Factory.Create`;
  - `Edit`, `EditGame`, `Play`, `PlayAs`, `Refuses`, `RefusesAs`, `Expect`, `Player`, `Hex`, `ActiveRace`, `GameAtAction`, `SeatId`.
- `RuleSteps`: `UpgradeTo(hexId, type)`, `PassUntilTurnOf`, `Pass`, `FreeBooster`. `RaceSteps.MineOn`. `NewFactionPlayTests.ColonizableFrom(g, race, type)`.
- `LostFleet/TerraformingBoardTests.cs`: the row `R` (Terra, Swamp, Desert, Oxide, Titanium, Volcanic, Ice), `ExpectTypes`, `ABaseOpponentsColourFirst` (the Moweyds against the Terrans with `R`: Terra, Swamp, Desert).
- `LostFleet/NewFactionSetupTests.cs`: `TheMoweydsStartWithAShuttleOnTheTFMars` (LF-SHIP-13) and the private `Auction(params Race[])` (on `StartWithoutRaces`, so with no row).
- `Setup/FactionSetupTests.cs`: SETUP-16's `AFactionAlreadyInTheGameCannotBeChosenAgain` and `TheOtherFactionOfAChosenFactionBoardCannotBeChosen` (the private `FreeChoice(n)`).
- `LostFleet/CatalogTests.OnlyTheFinishedNewFactionsAreInTheDraws` (16, sets compared), `LostFleet/NewFactionPickTests.ADrawnNewFactionTakesItsColour`.
- `CHECKLIST.md`, table `### New factions`, line 782:
  > `| LF-FACTION-20 | The Moweyds' planetary institute: once a round, as an action, a power ring on a planet of theirs without one; the structure's power value rises by 2 | LF p.13 | not-implemented |`

**Engine.Test:** `Logic/Utils/RaceUtilsTests.ALostFleetDrawIsOnePerColourAndReachesTheFinishedNewFactions` (300 draws of 2 and of 4, 16 reached); `DataAccess/LostFleetStateStoredFormatTests` (`APlayerWithoutThreeStepTypesIsWrittenWithoutThem`, `TheThreeStepTypesRoundTripAndCloneDeeply`); `SoloCreationTests` (person's faction at random, now through `StartingPlacement.StartingPlanetType`).

**Server:**
- `Games/Views/ActivePlayerResolver.cs`:
  - about lines 389-391: `canUsePlanetaryInstitute`;
  - about lines 415-440: the institute switch of clickable hexes per race, then the offer `$"PI - {actionInfo.Name}"` added only `if (clickableHexes.Any())`;
  - about line 580: the `SelectRace` offer, which reads taken races from `AuctionState.AvailableRaces` in an auction.
- `Games/Views/PlayerViews.cs:217` `PlanetaryInstituteActionSpace`: `{ Kind = "planetary-institute", Type = race, IsAvailable = !HasUsedPlanetaryInstitute }` for the Ambas, Firaks and Ivits with the institute.
- `Games/Views/BoardViews.cs:180` `Building(...)` builds `BuildingViewModel` (`PowerValue`, `PowerValueInFederation`, `FederationId`, `ShowFederationMarker`). `BoardStateViewModel` has `Ships` and `Extension` left out when null; it has no row.
- `Server/Json/ServerJson.cs`: `DefaultIgnoreCondition = Never`, so only a member's own `[JsonIgnore(Condition = ...)]` leaves it out.
- `Games/ActionReader.cs` (about line 259): the Firaks' case, reading `FiraksDowngradeResearchLabActionViewModel` (`ViewModels/Actions/`).
- `Server.Test/NewFactionsTests.cs`:
  - the helpers `Create`, `StartSolo(race)` (the Space Giants and the Darkanians only), `Arrange`, `NothingToConvert`, `PlayerOf`, `Offered`, `ClickableHexes`, `State`, `View(viewer)` (`server.Send` takes a null user for an anonymous visitor), `ThreeStepTypes`, `OfferedRaces`, `SelectRace`, `Play`, `Post`, `ChosenInTurnOrder`;
  - `TheThreeStepTypesAreShownForTheirFactionsOnly` reads **one viewer's view** (the Tinkeroids');
  - `TheFinishedNewFactionsAreOffered` (16), `APickedNewFactionTakesItsColourOutOfTheOffer` (a theory over 15 and 18 asserting 15 left), `AnAuctionCanOfferTheFinishedNewFactions`.
- `ReplayTests` compare every recorded view exactly (`JsonContract.FirstDifference`): a key added to a view breaks a recording that holds the member's value.
- **Which recordings hold a terraforming row**, by `gzip -dc ... | grep -c terraformingRow`. Only four, all of part 7a or 7b:
  - `solo-darkanians-lost-fleet` (7a's game R);
  - `solo-moweyds-lost-fleet` (game S);
  - `opening-2p-new-factions-lost-fleet` (game T);
  - `solo-space-giants-lost-fleet` (7b's game U).
- "Explores the TFMars" appears in `opening-2p-new-factions-lost-fleet` and `solo-moweyds-lost-fleet` (the Moweyds' starting shuttle), and in `solo-ship-action-lost-fleet` and `solo-ship-tile-lost-fleet` (explorations).

**Website:**
- `lib/dto/enums.ts`: `ActionType` ends with `SpaceGiantsBuildMine` (number 37).
- `lib/dto/interfaces.ts`: `BuildingDto` (`powerValue`, `showFederationMarker`, ...), `BoardStateDto`, and `PlayerStateDto.threeStepPlanetTypes?`.
- `lib/game-page/workflows/utils.ts` (about line 131): the three institute actions go to `PlanetaryInstituteActionWorkflow.forRace(...)`.
- `lib/game-page/workflows/rounds-phase/planetary-institute-action.workflow.ts`: `GenericPlanetaryActionType`, `piActionTypes`, `forRace` with one message pair per race; `default` throws.
- `lib/game-page/game-board/map/hex/Hex.svelte`: the building drawn in `.building-wrapper`, the Lost Planet apart.
- `lib/game-page/game-board/players/PlayerBoard.svelte`:
  - `piActionKey` is `'piAsAmbas' | 'piAsFiraks' | 'piAsIvits'`, and the space is drawn only where the layout has that key. The `original` layout has none, so a Moweyds' action space would not be drawn today.
- `lib/game-page/dialogs/select-race/SelectRaceDialog.svelte`, `dialogs/auction/AuctionDialog.svelte`, `dialogs/RaceBoard.svelte` (the `isNewFaction` branch draws `Boards_original`).
- `lib/game-page/game-board/ships/Ships.svelte`: the tab Ships of `desktop/DesktopView.svelte` and `mobile/MobileView.svelte`. Only a Lost Fleet game has the tab.
- `lib/utils/race-utils.ts`: `raceNames` (17 "Moweyds"), `isNewFaction`.

**Robot:**
- `scripts/walk/solo.mjs`:
  - `PICKABLE = { 15: "Darkanians", 18: "SpaceGiants" }` (line 81);
  - `PREFERENCES` (line 96);
  - `isRaceAction` (line 413);
  - the actions sheet's choice (about lines 864-905);
  - the upgrade's choice (about lines 988-998, "research lab", "trading station");
  - `checkRaceActionMove` is the model of a check after a move.
- `scripts/walk/common.mjs`: `checkFactions`, `checkStartingStructures`, `checkFactionsOnPage`, `MOWEYDS = 17`.
- The fixtures:
  - `scripts/fixtures/setups/lost-fleet-solo-moweyds.json` (`"factions":[17]`, the row `[0,1,2,3,4,5,6]`, the T F Mars on `I3-0`, the protoplanet `I4-0`);
  - `lost-fleet-2p-new-factions.json`;
  - `lost-fleet-solo-darkanians.json`;
  - `lost-fleet-solo-space-giants.json`.
- `.claude/skills/local-dev/SKILL.md`, "Recordings and the walk": the commands of 7a's games R, S, T and 7b's U, V, W, X, Y (about lines 395-435).

## Global Constraints

- **Enums are appended, never inserted.** Enums are stored and sent as numbers, and `Frontend/Web/src/lib/dto/enums.ts` mirrors them by order. This plan appends one member to `ActionType`: `MoweydsPlacePowerRing`, after `SpaceGiantsBuildMine` (number 38; Task 1, mirrored in the same task). No other enum gets a member. `Race` keeps its members; one of them changes its attribute (Task 4).
- **Nothing new is written for a base game, nor for a faction that does not need it.**
  - One stored member: `PlayerState.PowerRingHexIds`, null until the Moweyds' first ring and left out when null. `StoredMembers.baseline.txt` is never edited.
  - Two view members: `BuildingViewModel.PowerRing` (left out when false) and `BoardStateViewModel.TerraformingRow` (left out when null).
- **A base game changes in nothing, and neither does a Lost Fleet game of base factions without a row.**
  - These stay as they are: the costs, the power values, the offers and the views.
  - One error path changes on purpose (Task 3). In an auction game where factions are picked, a second pick of a faction already up for auction, or of the other faction of its board, was accepted. It is now refused with the existing messages. The website never sends it.
  - The rule tests of the earlier slices and parts pass unchanged through every task, and so do every base recording and every Lost Fleet recording except the four below.
  - A test that fails is a defect of this plan's code, to be fixed there. Its assertion is changed only when it measured the very value this plan changes on purpose, and the report names it. This plan changes these on purpose, all in Task 4: `CatalogTests.OnlyTheFinishedNewFactionsAreInTheDraws`, `RaceUtilsTests.ALostFleetDrawIsOnePerColourAndReachesTheFinishedNewFactions`, `NewFactionsTests.TheFinishedNewFactionsAreOffered`, `NewFactionsTests.APickedNewFactionTakesItsColourOutOfTheOffer` and `NewFactionsTests.AnAuctionCanOfferTheFinishedNewFactions` (its failure message).
- **The recordings.** Four recordings change, all in Task 5, and none in another task:
  - `solo-darkanians-lost-fleet`, `solo-moweyds-lost-fleet`, `opening-2p-new-factions-lost-fleet` and `solo-space-giants-lost-fleet`.
  - **Why:** their stored games hold a terraforming row, which the board view now shows (the spec: the board "stays reachable from the game page"). Two of them also show the Moweyds' starting shuttle in the log, whose line changes.
  - They are **made again by the robot with their documented commands**, never edited by hand. That is the spec's rule: "A later slice changes what an expansion game's views hold, so it records the earlier slices' expansion games again in the same commit."
  - The one new recording is of a dictated game (Task 6). A picked game is never recorded: its views hold the `SelectRace` offer, which 7d changes again.
- **The two sides of the contract go together.** A task that touches an API route, a view model, an enum the website reads or a stored model follows the `api-contract` skill: both sides in that task's commit. The lists kept by hand that this plan extends:
  - the mirror of `ActionType` in `enums.ts`;
  - the `ActionReader` case;
  - `fromRoundsAction` in `workflows/utils.ts`;
  - `piActionTypes` and `forRace` in `planetary-institute-action.workflow.ts`;
  - `BuildingDto` and `BoardStateDto` in `interfaces.ts`.
- **A move that is not allowed is refused the engine's usual way** (handled false, a message), never by an exception. `InitializeImpl` of a handler runs before `Validate`, and also when a rollback replays stored actions without validation: nothing added to one may throw. In particular, an unknown `HexId` must not throw in `InitializeImpl`.
- **The server offers an action that leaves a move owed only when that move can really follow** (slices 6 to 7b). Otherwise the player soft-locks. The ring action owes no move. It is offered only when a planet can take a ring, through the same function the engine checks, `NewFactions.PowerRingRefusal` (Task 2).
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
- **Solo rule tests stay deterministic.** In a solo Lost Fleet rule test the Automa explores and covers ships on its own turns. This plan's rule tests are 2-player games (`StartLostFleet`) unless a step says otherwise.
- **A task's own check is the commands its steps name.**
  - Tasks 1 to 5 change the engine or the server, so their check is the whole Rules, Engine and Server suites, each with `timeout 30m` in front and slice 6's filters:
    - `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "Status!=KnownBug"`;
    - `timeout 30m dotnet test ./Backend/Test/Engine.Test/ --filter "Category!=LocalSupabase"`;
    - `timeout 30m dotnet test ./Backend/Test/Server.Test/`.
  - That is on purpose. These tasks touch how every structure's power value is made, the picker every game with choices reads, and the views every recording replays. Only a full run shows a base rule test or a replay that they disturb. The controller accepted the full runs knowingly, as in slices 5 to 7b.
  - The website side's check is `cd Frontend/Web && pnpm check && pnpm build`.
  - Nobody runs the `local-ci` skill before the last task.
- **Every commit is made on `feat/lost-fleet-moweyds`.** Its message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below; today it is `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`). Never pass `--no-gpg-sign` or `--no-verify`.
- **Rule tests and the checklist.**
  - LF-FACTION-20 flips to `tested` in Task 1. As checked on 2026-12-04 it is `not-implemented`; if it is already `tested` when Task 1 starts, stop and report it. Its wording may be sharpened only to name the 6 rings (call 4), with `LF p.2` added to its source, and the report says so. No row is added.
  - Other rows this plan's tests carry: LF-FACTION-01 (the turquoise pair), LF-FACTION-16 (the terraforming board's assignment) and SETUP-16 (the auction's picks).
  - Expected values come from the rulebook (`LF p.N`, `RB p.N`) and the pictures (`LF art <path>`), never from the engine. The board and the row are inputs, which a test may dictate or read; the expected numbers are derived from the rules.
  - Tests go in `Backend/Test/Rules.Test/` with `[Trait("Rule", id)]`; a test that is not a rule carries `[Trait("Kind", "Other")]`.
  - Never call `BoardShape` on a Lost Fleet map. Never start a new faction on the introductory board of `StartWithoutRaces`: it has no asteroids or protoplanets, and no terraforming row.
- **Shell and code style.** Shell commands run from the repository root unless a step says otherwise. C# files use tabs. Comments say why, in plain English.
- **What the robot runs of slices 4e to 7b taught** (2026-12-04):
  - `walk.mjs` exits 1 at 06-round's live check 2 on every 2-player game, base and Lost Fleet alike, as on main: judge a 2-player game by its steps.
  - A whole 2-player game that ends then fails `13-refused.mjs` with "Local Supabase is not running", because `npx supabase status` cannot resolve its module on this machine. A game that printed `walk: ENDED` is what such a step proves.
  - A solo walk empties `.walk/` when it starts: copy its game id and any screenshot to the scratchpad before the next walk.
  - `UPDATE_SNAPSHOTS=1` churns the line endings of every other recording's snapshots. Restore those with `git checkout -- <those files>` only after `git diff --ignore-cr-at-eol --stat` shows they changed only in line endings. Never touch a file of a recording this task made.
  - `pnpm rules:coverage` on Windows compares backslash paths with the rows' forward slashes, so it lists every member as unlisted: compare member lists by hand, as 4e to 7b did.
  - **Two known bugs lie outside this part** (slice 5's whole-game runs, owner notified). Either can stall a whole solo game, and the walk's no-progress guard then stops it (five refused or unchanged steps in a row). Such a stop is environment-class, not this part's failure: the report quotes the log's last lines and names which of the two it was.
    - The conversions offered beside an owed move can spend the Q.I.C. its range needed, and the move then has no hex and cannot be given up.
    - The owed mine of the T F Mars' terraforming action (space 2-3) can be unpayable.

## The rules of this part (LF p.2, p.7, p.8, p.13, p.16; RB p.14, p.17, p.19, p.22, p.24; LF art)

**The Moweyds' institute (LF p.13).** "Planetary Institute: Once per round, you may place a Power Ring as an ACTION onto a planet that contains one of your buildings and does not already have a Power Ring (if you need to, lift up the structure on the planet, put the Power Ring on the planet and then put the structure on top). The power value of your structure on this planet increases by 2."

**The rings (LF p.2).** The components hold "6 Power Rings (for the Moweyds faction)".

**Power value (RB p.14).** "Mines have a power value of 1. Trading stations and research labs have a power value of 2. Planetary institutes and academies have a power value of 3." A federation needs "a total power value of at least seven". RB p.24: the standard tile makes the institute and the academies worth 4.

**Charging power (RB p.17).** "Each time a player builds a mine or upgrades a structure, each other player with at least one structure in the neighboring area (within a range of 2 spaces) may spend VP to charge power." The amount is the highest power value among their structures there, and it costs one VP fewer than the power charged.

**The Lost Planet (RB p.22).** It "counts as its own planet type, and as a planet with a mine".

**One faction per board (RB p.2, p.6, p.19; LF p.7, p.16; SETUP-16, LF-FACTION-01).** The Moweyds and the Space Giants share the turquoise board, so a game holds at most one of them.

**The terraforming board (LF p.8).** "Before anyone chooses factions, populate the Moweyds/Tinkeroids Terraforming board: Randomly fill the seven spaces 1-7 with 1 base-game Satellite cube of each color." After the factions are chosen, the Moweyds take the colour of each base faction in the game, then the first cubes remaining. Players choose their factions with the board in view.

**What the numbers give:**

| Structure on a ringed planet | Power value (RB p.14 + LF p.13) | With the tile of RB p.24 |
|---|---|---|
| Mine, the Lost Planet | 1 + 2 = 3 | 3 |
| Trading station, research lab | 2 + 2 = 4 | 4 |
| Planetary institute, academy | 3 + 2 = 5 | 4 + 2 = 6 |

- A neighbour who builds within 2 of the Moweyds' ringed institute offers them 5 power for 4 VP; without the ring, 3 power for 2 VP (RB p.17). The Moweyds start with 4 power in area I and 4 in area II (LF-FACTION-04), so their cycle can take a charge of 5 (up to 12 in all, RB p.17), and their 10 starting VP pay its 4.
- An institute (3) and a trading station (2) side by side make 5 and no federation. With a ring on the trading station they make 3 + 4 = 7, a federation (RB p.14).

## Author's calls (the rulebook is silent). For the owner to confirm:

1. **Where the rings are stored.** The rings are kept as hex ids on the Moweyds' state, not as a flag on a building. "Put the Power Ring on the planet ... then put the structure on top": the ring belongs to the planet. So it stays under the structure when it is upgraded, and the new structure is worth its own value plus 2.
2. **Any structure of theirs can take a ring.** That means a mine, a trading station, a research lab, the institute, an academy, or the Lost Planet ("a planet with a mine", RB p.22). A hex with only their Gaiaformer, a satellite, or another player's structure cannot. Where the Lantids' mine shares a Moweyds planet, only the Moweyds' structure gains.
3. **The ring is the turn's action** ("as an ACTION"). It charges no power to neighbours (RB p.17 names only building and upgrading). It scores no VP, and it owes no further move. After it come the free actions and the end of the turn, as after the Ambas' swap.
4. **6 rings in all** (LF p.2). Without one left, the action is refused and not offered. LF-FACTION-20 names the 6 rings, with `LF p.2` added to its source.
5. **A federation already formed.**
   - Its makeup stays (RB p.20, ACT-FED-24).
   - Its recorded total rises by 2 when a ring goes on one of its structures, as `UpgradeExistingStructureActionHandler` does for an upgrade. Only the Ivits' expansions read that total, and the Moweyds are never Ivits; it shows in the federation's view.
   - The same divergence from RB p.24 is already listed in `LATER.md` line 33 for the tile.
6. **Only the Moweyds.** The handler refuses another faction, because `GameManager` checks the race only for `[RaceAction]`.
7. **The offer is the acceptance.** One function, `NewFactions.PowerRingRefusal(player, hex)`, returns the refusal's message or null. The handler's `Validate` returns its message; the server offers the hexes where it is null; the Moweyds' institute action space is available only when the ring of this round is unused and some hex has it null.
8. **No new move event.** The page learns of the ring from the view: the building's `powerRing`, its power value, and the institute's action space used through `SpecialActionUsedEffect`'s `ActionSpaceUsed` event. The log line says it.
9. **The auction's picks are taken factions** (Task 3). In an auction game where factions are picked, the factions already up for auction count as picked. This holds for base factions too (SETUP-16) and closes 7b's open question 5. The messages stay: "Another player has already picked this race." and "Another player has already picked the other faction of this faction board."
10. **The terraforming row is in the board view of every Lost Fleet game that has one**, as the spec says ("stays reachable from the game page").
    - The page draws it in the "Select a race" dialog and in the auction dialog (players choose with it in view, LF p.8), and on the tab Ships, which only a Lost Fleet game has.
    - It shows the row as laid. The three-step types stay on the Moweyds' and the Tinkeroids' boards (7a).
    - The four recordings that hold a row are made again (Task 5).
11. **The starting shuttle's log line** is "Starts the game with an Exploration Shuttle on the T F Mars." (LF p.13, with `LostFleetRules.Name`). It is a placement, not an exploration. An exploration's own line ("Explores the TFMars.") is left as it is: changing it would change two more recordings (`solo-ship-action-lost-fleet`, `solo-ship-tile-lost-fleet`) for a word. See open question 5.
12. **The names on the page.**
    - The action's name is "Power Ring", so the offer reads "PI - Power Ring" (the existing format).
    - The workflow's messages: "Select one of your planets without a power ring" and "Place a power ring on the selected planet? The power value of its structure rises by 2".
    - The ring is drawn under the structure on its hex (spec).
13. **The picker shows the Moweyds' cut picture alone** (7b's call 7 applies).
14. **The robot builds the institute to place rings.** `WALK_PREFER=ring` upgrades the starting mine to a trading station, then to the institute, then places a ring once a round. It is the first robot path to an institute (the notes' 7b change 2).
15. **The single-viewer test.** The brief names "a single-viewer three-step test" from the 7a plan and notes; neither file holds those words. This plan reads it so: `TheThreeStepTypesAreShownForTheirFactionsOnly` reads only the Tinkeroids' view, and a new test proves that every viewer sees both factions' types and the row: each player and an anonymous visitor (Task 5). See open question 6.

**Deferred: the `tokenTop` CSS refactor.** The brief also owed "the `tokenTop` CSS refactor" (the four track tokens of `PlayerBoard.svelte` repeating ``style:top={`${layout.tokenTop}%`}``). Gate 2 moved it out of 7c: it gives the user nothing, it risks a visual change on every base board, the `gfgaY` position depends on the token's index, and no before-screenshot exists to compare with. It stays owed for a slice that already reworks the player board, or for a pass with before and after screenshots.

## Open questions for the owner (a fallback is in the plan)

1. **The Moweyds' provisional starting credits, ore and knowledge** (15, 6 and 5, from the other implementation: open question 1 of the notes). Their picture is cut. Until now only a dictated setup could bring the Moweyds in; from Task 4 those values reach real games. Fallback: keep them, flagged provisional as 7a left them.
2. **A ring on the Lost Planet.** Fallback: yes (call 2).
3. **A ring on a structure of a federation already formed.** Fallback: the recorded total rises by 2, as for an upgrade (call 5). The other reading leaves it.
4. **The row in every Lost Fleet game's view.** Fallback: yes (call 10), so four recordings are made again. The narrower reading would show the row only while factions are chosen and in a game with the Moweyds or the Tinkeroids. It would spare re-recording the Darkanians' and the Space Giants' games (R and U); S and T would still be made again. The fallback stands, backed by the spec's re-recording rule (spec line 475).
5. **"Explores the TFMars."** An exploration's log line names the ship by its enum name. Fallback: unchanged (call 11).
6. **The single-viewer test** (call 15): confirm what it meant, since the 7a plan and the notes do not name it. The `tokenTop` refactor is deferred (after call 15); confirm that too.

Not in this part: the Tinkeroids (7d); 3 and 4 seats (slice 9).

## Review Focus

1. **The power value is right everywhere.** A ringed structure is worth its type's value plus 2. That holds after an upgrade, with the Bescods' and the tile's changes, for the power charged to neighbours, in a federation, and in the view. The ring alone charges nothing and scores nothing. Tests in Task 1, views in Task 2.
2. **The ring action cannot be offered where it is refused,** nor be refused where it is offered: one function, `PowerRingRefusal`, and the action space is unavailable when no planet can take a ring (Task 2's offer tests). It is refused to another faction, without the institute, twice in a round, past 6 rings, on a planet that has one, and on a planet without the Moweyds' structure (Task 1).
3. **The turquoise pair never meets.** That holds in a draw of 2 or 4, in a pick in turn order, in a pick in an auction, and in a drawn auction (Tasks 3 and 4). The auction fix changes only an error path of base games.
4. **The terraforming board's types come with the last faction,** whether factions are chosen in turn order (`RaceSelectedEffect`) or won in an auction (`AuctionEndedEffect`). The row reaches every viewer (Tasks 4 and 5).
5. **Only four recordings change, each made again by its documented command and for the reason given.** Every other recording replays unchanged in every task, and no snapshot of another recording changes beyond line endings (Task 5).

---

### Task 1: The Moweyds' power rings in the engine

**Commit rule:** commit on `feat/lost-fleet-moweyds` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

Follow the `api-contract` skill: both sides of the contract in this task's commit. (`ActionType`, an enum the website reads, gets a member. The stored game gets a member.)

**Files:**
- Modify: `Backend/Libraries/Engine/Enums/ActionType.cs`, `Model/Actions/PlayerAction.cs`, `Model/Players/PlayerState.cs`, `Model/Board/Building.cs`, `Logic/LostFleet/NewFactions.cs`, `Logic/ActionEffectsApplier.cs`
- Create: `Backend/Libraries/Engine/Model/Actions/MoweydsPlacePowerRingAction.cs`, `Logic/ActionHandlers/Rounds/MoweydsPlacePowerRingActionHandler.cs`, `Logic/Entities/Effects/PowerRingPlacedEffect.cs`
- Modify: `Frontend/Web/src/lib/dto/enums.ts`
- Modify: `Backend/Test/Rules.Test/CHECKLIST.md`, `Backend/Test/Engine.Test/DataAccess/LostFleetStateStoredFormatTests.cs`; Create: `Backend/Test/Rules.Test/LostFleet/MoweydsPowerRingTests.cs`

**Interfaces:**
- Consumes: `SpecialActionUsedEffect(null, SpecialActionType.PlanetaryInstitute)`, `PerformConversionOrPassTurnDecision`, `ChangePowerValueOfFederationEffect(federationId, variation)`, `MapService`, `LostFleetRules`, unchanged.
- Produces:

```csharp
// Enums/ActionType.cs: appended after SpaceGiantsBuildMine
		[AvailableInPhase(GamePhase.Rounds)]
		[PlanetaryInstituteAction(Race.Moweyds)]
		[Description("place a Moweyds power ring")]
		MoweydsPlacePowerRing

// Model/Players/PlayerState.cs, beside ThreeStepPlanetTypes; copied in Clone (PowerRingHexIds?.ToList())
		/// <summary>The hexes of the Moweyds' power rings (LF p.13), in the order placed; null until the first ring.</summary>
		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public List<string> PowerRingHexIds { get; set; }

// Logic/LostFleet/NewFactions.cs
		/// <summary>The Moweyds' power rings: 6 in the box (LF p.2), each raising a structure's power value by 2 (LF p.13).</summary>
		public const int PowerRings = 6;
		public const int PowerRingValue = 2;
		public static bool HasPowerRing(PlayerInGame player, string hexId);
		public static int PowerRingsLeft(PlayerInGame player);
		/// <summary>
		/// Why the Moweyds may not put a ring on this hex now, or null when they may (LF p.2, p.13). The checks, in order:
		/// the Moweyds; their institute; the ring of this round unused; a ring left; one of their structures on the hex (not a
		/// Gaiaformer, a satellite or a space station; a null hex has none); no ring there yet. The handler's Validate returns
		/// the message, the server offers a hex only where it is null, and the institute's action space is available only
		/// where some hex has it null: one function, so the offer and the engine cannot drift apart.
		/// </summary>
		public static string PowerRingRefusal(PlayerInGame player, Hex hex);

// Model/Actions/MoweydsPlacePowerRingAction.cs
	public class MoweydsPlacePowerRingAction : PlayerAction
	{
		public override ActionType Type => ActionType.MoweydsPlacePowerRing;
		public string HexId { get; set; }
		public override string ToString() => $"places a power ring on hex {HexId}";
	}
```

  - `PlayerAction.cs`: `[JsonDerivedType(typeof(MoweydsPlacePowerRingAction), nameof(MoweydsPlacePowerRingAction))]`, after the Space Giants' line.
  - **`Building.Factory.GetActualPowerValue`** takes the hex id. It adds `PowerRingValue` when `player.State.PowerRingHexIds` holds it, after the tile and the Bescods. The default label and the 0-valued types (Gaiaformer, satellite, space station) stay 0. If the Model may not reference `Logic/LostFleet` (check `grep -rn "using GaiaProject.Engine.Logic" Backend/Libraries/Engine/Model/`), read the list directly, with a comment pointing to `NewFactions.PowerRingValue`.
    - **The Lost Planet.** The factory's early `return 1` for `BuildingType.LostPlanet` (`Building.cs` lines 51-52) skips the ring's addition. That cannot matter today: the Lost Planet is placed on empty space (RB p.22), never on a ringed hex, and a ring put on it later goes through `PowerRingPlacedEffect`, which adds to the stored value. Leave the early return, with a code comment saying exactly this, so a later change that creates a Lost Planet on a ringed hex is seen.
  - **`PowerRingPlacedEffect(string hexId)`**, applied to the player:
    - it appends the hex to `PowerRingHexIds`, created on the first ring;
    - it adds `PowerRingValue` to the player's own building on the hex (`b.PlayerId == PlayerId`, never the Lantids' mine);
    - it logs only the new power value ("the power value of the structure on <hexId> is now <n>"), or nothing. `ActionEffectsApplier` already logs the action's `ToString` ("places a power ring on hex <id>"), so the effect must not say it again.
  - **`ActionEffectsApplier`** applies effects only through its explicit `OfType<...>` list (lines 29-85); an effect left out of it is silently never applied. Add `effectsOnPlayer.OfType<PowerRingPlacedEffect>().SingleOrDefault()?.ApplyTo(newGameState);` beside the other power-value effects, right after `ChangePowerValueOfBigBuildingsEffect` (about line 43), and so always before `ChangePowerValueOfFederationEffect` (about line 57). A test that fails because the ring's value never changed points here first.
  - **The handler**, `MoweydsPlacePowerRingActionHandler : ActionHandlerBase<MoweydsPlacePowerRingAction>`, with a summary in the Firaks handler's style. Its summary says that `GameManager` checks no race for an institute action, so this handler does.
    - `InitializeImpl`: `_targetHex = game.BoardState.Map.Hexes.SingleOrDefault(h => h.Id == action.HexId)`. Never `Single`: an unknown id must be refused, not thrown.
    - `Validate` returns `NewFactions.PowerRingRefusal(Player, _targetHex)` when it is not null. Its messages, in its order:
      1. not the Moweyds → "Only the Moweyds place power rings";
      2. no institute → "You need your planetary institute to place a power ring";
      3. `HasUsedPlanetaryInstitute` → "You have already placed a power ring in this round";
      4. none left → "You have no power rings left";
      5. `hex == null` or none of their structures → "A power ring goes on a planet with one of your structures";
      6. a ring there → "This planet already has a power ring".
    - No check lives in the handler outside that function.
    - `HandleImpl`:
      - `new PowerRingPlacedEffect(_targetHex.Id)`;
      - when the hex is in one of the player's federations, `new ChangePowerValueOfFederationEffect(fed.Id, NewFactions.PowerRingValue)` (call 5);
      - `new SpecialActionUsedEffect(null, SpecialActionType.PlanetaryInstitute)`;
      - `new PendingDecisionEffect(new PerformConversionOrPassTurnDecision())`.
      - No charge-power effects (call 3).
  - **Website, `enums.ts`:** `MoweydsPlacePowerRing,` appended after `SpaceGiantsBuildMine` in `ActionType`. The workflow that sends it comes in Task 2.

- [ ] **Step 1: Write the failing tests** in `MoweydsPowerRingTests`.
  - **The game** is `RuleGame.StartLostFleet(Race.Moweyds, Race.Terrans).SkipSetupWithDefaults()`: round 1, the Moweyds first, their mine on `I4-0`.
  - **The institute** is put by `PlaceBuilding(Race.Moweyds, "I4-0", BuildingType.PlanetaryInstitute)`, as 7b's institute tests do. Say in a comment that it replaces their starting mine.
  - **The move:** `Ring(hexId)` is `new MoweydsPlacePowerRingAction { HexId = hexId }`.
  - **Ending a turn:** after a ring the Moweyds end their turn with `new PassTurnAction()`, and `RuleSteps.PassUntilTurnOf` brings the turn back.
  - **Expected values** come from the table of "The rules of this part".
  - **Resources.** Every test that pays for something (an upgrade, a federation's tokens) sets the credits, ore and power it needs with `Edit` before the move. No test but `ARollbackReplaysTheRing` leans on the Moweyds' provisional starting values (`RaceUtils.cs` lines 624-625, open question 1), so those tests keep passing when the owner gives the real numbers.
  - The tests:
    - `[Trait("Rule", "LF-FACTION-20")]` theory `ARingRaisesTheStructuresPowerValueBy2(BuildingType type, int expected)`:
      - the data are `(Mine, 3)`, `(TradingStation, 4)`, `(ResearchLab, 4)`, `(AcademyLeft, 5)`, `(AcademyRight, 5)`, each placed by `PlaceBuilding` on `5outlined-0` (Ice, beside `I4-0`);
      - after `Ring("5outlined-0")`, that building's `PowerValue` is `expected` and `PowerRingHexIds` is `["5outlined-0"]`.
      - A separate `[Fact]`: `Ring("I4-0")` on the institute gives 5.
    - `[Trait("Rule", "LF-FACTION-20")] TheRingStaysWithThePlanet` (call 1):
      - a mine on `5outlined-0` takes the ring (3);
      - in a later turn, `RuleSteps.UpgradeTo("5outlined-0", BuildingType.TradingStation)`, with the cost given by `Edit`, gives a trading station worth 4 (2 + 2).
      - A second game gives 6 (4 + 2, RB p.24). `Building.Factory` reads the tile `PassiveBigBuildingsWorth4Power` only when the building is created (`Building.cs` line 63), and `PlaceBuilding` uses the factory. So give the tile with `Edit` **before** `PlaceBuilding` of the institute, then `Ring("I4-0")`; or take the tile through `ChooseTechnologyTileAction` after the institute, which applies the tile's +1 through its own effect. Say in a comment which one, and why the order matters: a tile given by `Edit` after the institute exists would leave its value at 3 and the test would read 5.
    - `[Trait("Rule", "LF-FACTION-20")] ANeighbourChargesTheRingedValue` (RB p.17):
      - The Moweyds ring their institute on `I4-0` and end their turn.
      - The Terrans build a mine within 2 of `I4-0` and no nearer another Moweyds structure. Write a private helper that chooses the hexes only, in the style of 7b's `BesideInAnotherTile`: a free Terra planet within distance 2 of `I4-0`, and a free planet at distance 1 of it for a Terrans mine put by `PlaceBuilding`.
      - The Moweyds' pending decision is `ChargePowerDecision` with `Amount` 5 (4 VP).
      - In a second game without the ring, the same mine gives `Amount` 3.
    - `[Trait("Rule", "LF-FACTION-20")] ARingCountsInAFederation` (RB p.14):
      - The institute on `I4-0` and a trading station on `5outlined-0`, side by side, are 5: a `FormFederationAction` on those two hexes, written as the ACT-FED-02 tests write it, is refused for the power value.
      - In a second game, after `Ring("5outlined-0")` and a turn round, the same federation is accepted (3 + 4 = 7). Its `TotalPowerValue` is 7.
    - `[Trait("Kind", "Other")] ARingOnAFederatedStructureRaisesTheRecordedTotal` (call 5): a federation formed of the institute on `I4-0`, a trading station on `5outlined-0` and a research lab (3 + 2 + 2 = 7), then a ring on the trading station: `TotalPowerValue` 9.
      - The research lab's hex is chosen by a private helper in the style of 7b's `BesideInAnotherTile`: a free planet at distance 1 of `5outlined-0` or `I4-0`. The helper asserts that distance (`g.Expect`), so the three structures are one connected group and the federation needs no satellite. If the map has no such planet, the test names a fixed hex read from the fixture's map instead, with the same assertion.
    - `[Trait("Rule", "LF-FACTION-20")] OnceARound`:
      - after a ring and the end of the turn, the Moweyds' next turn in the same round refuses a second ring with "already placed";
      - after both pass and round 2 starts, it is accepted.
    - `[Trait("Rule", "LF-FACTION-20")] ItIsTheTurnsAction`:
      - after `Ring`, a research step is refused, as `GameManager` refuses a second action of the turn ("already taken");
      - in a fresh game, after `MineOn` of a mine, `Ring` is refused the same way.
    - `[Trait("Rule", "LF-FACTION-20")] OnlyOnAPlanetOfTheirsWithoutARing`. Each is refused cleanly, with its fragment:
      - a hex with a Terrans' mine ("one of your structures");
      - an empty hex;
      - an unknown id `"nowhere"`, with `Refusal.Clean` true;
      - the same planet in round 2 ("already has a power ring").
    - `[Trait("Rule", "LF-FACTION-20")] SixRings` (LF p.2). `Edit` gives `PowerRingHexIds` six ids of hexes the test reads; only the count matters. Then `Ring("I4-0")` is refused with "no power rings left".
    - `[Trait("Rule", "LF-FACTION-20")] NoPowerChargedAndNoPoints` (RB p.17, call 3). With a Terrans' mine within 2 of `5outlined-0`, `Ring("5outlined-0")`:
      - leaves the Terrans without a `ChargePowerDecision`;
      - leaves their power unchanged;
      - leaves the Moweyds' points unchanged.
    - `[Trait("Kind", "Other")] RefusedWithoutTheInstituteOrToAnotherFaction`:
      - the Moweyds without their institute: "planetary institute";
      - in `StartLostFleet(Race.Terrans, Race.Xenos).SkipSetupWithDefaults()`, the Terrans, with an institute put by `PlaceBuilding`, sending `Ring`: "Only the Moweyds".
    - `[Trait("Kind", "Other")] ARollbackReplaysTheRing`, as 7b's `ARollbackReplaysTheSpecialAction`. A rollback replays the stored moves from the game's start without validation, and nothing `Edit` arranged is in that start. So this test uses no `Edit` and no `PlaceBuilding`. The Moweyds' starting resources (15 credits and 6 ore, LF-FACTION-04, provisional) pay both upgrades on `I4-0`:
      - `UpgradeTo("I4-0", TradingStation)`: at most 6 credits and 2 ore, RB p.13;
      - then, their next turn, `UpgradeTo("I4-0", PlanetaryInstitute)`: 6 credits and 4 ore (LF art Boards_original);
      - then `Ring("I4-0")`.
      - `GameAtAction(<the ring's action id>)` shows `PowerRingHexIds` `["I4-0"]`, the institute's `PowerValue` 5 and `HasUsedPlanetaryInstitute` true.
      - If the provisional numbers do not pay both upgrades, stop and report it; do not change them.
      - This test alone cannot use `Edit` for its resources: `RuleGame.GameAtAction` replays the stored moves from the start, and "the shortcuts' arrangements are not in it" (`RuleGame.cs` lines 702-706), so a replay with edited resources would diverge. 7b's `ARollbackReplaysTheInstituteAndItsTile` (`SpaceGiantsInstituteTests.cs` line 105) does the same. Its comment names the dependency on the provisional values, so that when the owner answers open question 1 this test is the one to check.
  - **Engine.Test, `LostFleetStateStoredFormatTests`:** `APlayerWithoutRingsIsWrittenWithoutThem` (the key `PowerRingHexIds` is absent) and `TheRingsRoundTripAndCloneDeeply`, in the shape of the three-step types' two tests.
  - Run `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "FullyQualifiedName~MoweydsPowerRingTests"`: they fail to compile.
- [ ] **Step 2: Implement** the engine part, and mirror the enum.
- [ ] **Step 3:** The new tests pass. Flip LF-FACTION-20 to `tested`, its wording naming the 6 rings and its source `LF p.2; LF p.13` (call 4). `cd Frontend/Web && pnpm check && pnpm build`: 0 errors.
- [ ] **Step 4: Run the suites**, the three commands of the Global Constraints: every case the filters select passes, and every recording replays unchanged.
  - A guard test over `ActionType` may fail here, for example one that wants every action to have an `ActionReader` case. If it names the new member's missing case, add the case now (Task 2 lists it), and say so in the report.
  - `StoredMembersBaselineTests` must pass unchanged.
- [ ] **Step 5: Commit.**

```bash
git add Backend/Libraries/Engine Backend/Test Frontend/Web/src
git commit -m "feat: the Moweyds' institute places power rings that raise a structure's power value by 2" -m "<co-author line>"
```

---

### Task 2: The server and the page offer the ring and draw it

**Commit rule:** commit on `feat/lost-fleet-moweyds` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

Follow the `api-contract` skill: both sides of the contract in this task's commit.

**Files:**
- Modify: `Backend/Libraries/Engine/Logic/Utils/RaceUtils.cs` (`GetPlanetaryInstituteActionInfo`), `Backend/Libraries/ViewModels/Board/BuildingViewModel.cs`; Create: `Backend/Libraries/ViewModels/Actions/MoweydsPlacePowerRingActionViewModel.cs`
- Modify: `Backend/Server/Games/Views/ActivePlayerResolver.cs`, `Games/Views/PlayerViews.cs`, `Games/Views/BoardViews.cs`, `Games/ActionReader.cs`
- Modify: `Frontend/Web/src/lib/dto/interfaces.ts`, `src/lib/game-page/workflows/utils.ts`, `src/lib/game-page/workflows/rounds-phase/planetary-institute-action.workflow.ts`, `src/lib/game-page/game-board/map/hex/Hex.svelte`, `src/lib/game-page/game-board/players/PlayerBoard.svelte`
- Modify: `Backend/Test/Server.Test/NewFactionsTests.cs`

**Interfaces:**
- Consumes: Task 1's action and `NewFactions.PowerRingRefusal`, `HasPowerRing`, `PowerRingsLeft`; the picture `Markers/PowerRing.webp`; the header's measure of the Moweyds' octagon.
- Produces:
  - **`RaceUtils.GetPlanetaryInstituteActionInfo`:** `Race.Moweyds => new ActionInfo { Id = ActionType.MoweydsPlacePowerRing, Name = "Power Ring" }`.
  - **`ActivePlayerResolver`'s institute switch:** `Race.Moweyds => game.BoardState.Map.Hexes.Where(h => NewFactions.PowerRingRefusal(player, h) is null).Select(h => new ColonizableHexViewModel { Id = h.Id }).ToList()`. The comment says the offer and the engine's check are one function, and the action owes no move. The existing `if (clickableHexes.Any())` leaves it out when no planet can take a ring.
  - **`PlayerViews.PlanetaryInstituteActionSpace`:** a separate `Race.Moweyds` arm, so the Ambas', Firaks' and Ivits' arm and every base view are unchanged. It needs the game, so the method gains a `GaiaProjectGame game` parameter (its one caller at line 99 passes it). The Moweyds' `IsAvailable` is `!player.Actions.HasUsedPlanetaryInstitute && game.BoardState.Map.Hexes.Any(h => NewFactions.PowerRingRefusal(player, h) is null)`: the space never reads available while the action is not offered (e.g. six rings placed, or every planet of theirs ringed).
  - **`BuildingViewModel`:** `[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool PowerRing { get; set; }`, with a summary ("the Moweyds' power ring under this structure, LF p.13; left out when false"). `BoardViews.Building` sets it to `NewFactions.HasPowerRing(player, hex.Id)`.
  - **`ActionReader`:** `case ActionType.MoweydsPlacePowerRing:` reads `MoweydsPlacePowerRingActionViewModel` (`HexId`, the Firaks' shape) into `MoweydsPlacePowerRingAction`.
  - **Website, `interfaces.ts`:** `BuildingDto.powerRing?: boolean`.
  - **Website, `workflows/utils.ts`:** `case ActionType.MoweydsPlacePowerRing:` joins the three institute cases.
  - **Website, `planetary-institute-action.workflow.ts`:**
    - the type union and `piActionTypes` get `[Race.Moweyds, ActionType.MoweydsPlacePowerRing]`;
    - `forRace` gets `case Race.Moweyds:` with call 12's two messages.
  - **Website, `Hex.svelte`:** when `hex.building?.powerRing`, an `<img class="power-ring" src={assetUrl('Markers/PowerRing.webp')} alt="" title="Power ring: the power value of this structure is 2 higher (LF p.13)" data-power-ring={hex.id} />`.
    - It is drawn before the structure's wrapper, so the structure lies on top (the spec: "under the structure"). The Lost Planet's branch gets it too.
    - Its CSS centres it on the hex at about 80% of the hex's width. Calibrate it in Task 6's look.
  - **Website, `PlayerBoard.svelte`:**
    - `original.buildingGeometries` gains `piAsMoweyds`, centred on the measured octagon (board fractions x 0.229, y 0.446, w 0.128, h 0.163). Give it the proportions of the rework's `piAsAmbas` box to the octagon, as a starting point to calibrate in Task 6.
    - `piActionKey` maps `Race.Moweyds` to `'piAsMoweyds'`.
    - The action-space div carries `data-institute-action={race}` for the Moweyds only, so the base markup is unchanged.
    - The track tokens are not touched: the `tokenTop` refactor is deferred (after call 15).

- [ ] **Step 0: Check the recordings first.** `timeout 30m dotnet test ./Backend/Test/Server.Test/` passes before any change. No recording holds a Moweyds institute: grep the decompressed `Recordings/*.jsonl.gz` for a building of race 17 and type `PlanetaryInstitute` (read `BuildingType`'s number). So no recorded view gains the Moweyds' action space, and `powerRing` is left out everywhere.
- [ ] **Step 1: Write the failing tests** in `NewFactionsTests`.
  - **The game:** extend `StartSolo` with the Moweyds: `lost-fleet-solo-moweyds.json`, the mine on `I4-0`.
  - **The arrangement:** `Arrange` turns their mine on `I4-0` into the institute, with `Building.Factory.Create` and the state's building counts, as 7b's `TheSpaceGiantsInstituteTileThroughTheRoutes` arranged a trading station. It also puts a Moweyds mine on `5outlined-0`.
  - **Expected values:**
    - `TheMoweydsRingIsOfferedShownAndPlayed`:
      - the person's `planetaryInstituteActionSpace` is `{ kind: "planetary-institute", type: 17, isAvailable: true }`;
      - the actions offered hold `MoweydsPlacePowerRing` with the description "PI - Power Ring", whose clickable hexes are exactly `I4-0` and `5outlined-0`;
      - `{"Type": <its number>, "HexId": "5outlined-0"}` is handled;
      - then the view's building on `5outlined-0` has `powerRing: true` and `powerValue` 3 (RB p.14 + LF p.13), and the building on `I4-0` has no `powerRing` key;
      - the space's `isAvailable` is false, and the action is no longer offered this round.
    - `OfferedExactlyWhereTheEngineAccepts`: after the arrangement, each free or taken hex of the map is posted as a ring to a copy of the stored game, as 7b's `AcceptedOnACopy` does. The set accepted equals the clickable hexes.
    - `NotOfferedWhenNoPlanetCanTakeARing`. In each of the first two the action is not offered, and `planetaryInstituteActionSpace` is still drawn with `isAvailable: false` although the ring of this round is unused:
      - both planets ringed (arranged `PowerRingHexIds`);
      - six rings arranged;
      - no institute: the action is not offered and there is no space at all.
    - `[Trait("Kind", "Other")] TheOtherInstituteActionsAreUnchanged`: in `BaseFactionsTests`' or a fixture's Firaks or Ambas game with their institute, their space and offer are unchanged. If an existing test already proves this, reuse it and skip the test.
  - Run `timeout 30m dotnet test ./Backend/Test/Server.Test/ --filter "FullyQualifiedName~NewFactionsTests"`: they fail.
- [ ] **Step 2: Implement both sides.** `cd Frontend/Web && pnpm check && pnpm build`: 0 errors.
- [ ] **Step 3: Read the two sides of the contract next to each other** (the `api-contract` skill): the `ActionType` number on both sides, the `ActionReader` case, the workflow's `HexId`, `powerRing` on both sides, and the line in `Backend/Server/Games/Views` that assigns it.
- [ ] **Step 4: Run the suites**, the three commands of the Global Constraints: every case passes, and every recording replays unchanged.
- [ ] **Step 5: Commit.**

```bash
git add Backend Frontend/Web/src
git commit -m "feat: the server and the page offer the Moweyds' power ring and draw it under the structure" -m "<co-author line>"
```

---

### Task 3: An auction's picks are taken factions

**Commit rule:** commit on `feat/lost-fleet-moweyds` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

Follow the `api-contract` skill: both sides of the contract in this task's commit. The Action route's answer to such a pick changes from handled true to handled false. The website, whose offer already leaves those factions out, needs no change: say so in the report.

**Files:**
- Modify: `Backend/Libraries/Engine/Logic/ActionHandlers/Setup/SelectRaceActionHandler.cs`, `Backend/Test/Rules.Test/LATER.md` (line 39)
- Modify: `Backend/Test/Rules.Test/Setup/FactionSetupTests.cs`

**Interfaces:**
- Produces, in `SelectRaceActionHandler`:

```csharp
		/// <summary>
		/// The factions already in the game: the players' own, and in an auction game the ones picked for the auction, whose
		/// players have no RaceId until the auction ends (RB p.6, p.19: one faction per board).
		/// </summary>
		private static IEnumerable<Race> TakenFactions(GaiaProjectGame game);
```

  - `RaceHasBeenPickedAlready` and `OtherFactionOfTheBoardHasBeenPicked` read `TakenFactions(game)`. Their messages are unchanged. A `null` `AuctionState` reads as none.

- [ ] **Step 1: Write the failing tests** in `FactionSetupTests`. The game is `RuleGame.StartWithoutRaces(2, new GameOptions { GameName = "Auction", FactionSelectionMode = RaceSelectionMode.TurnOrder, Auction = true })` (base factions; no row is needed).
  - `[Trait("Rule", "SETUP-16")] AFactionPickedForTheAuctionCannotBePickedAgain`: P1 picks the Terrans; P2 picking the Terrans is refused with "already picked this race".
  - `[Trait("Rule", "SETUP-16")] TheOtherFactionOfAnAuctionedBoardCannotBePicked`: P1 picks the Terrans; P2 picking the Lantids (the blue board, RB p.20) is refused with "other faction of this faction board".
  - Both pass the refusal's `Clean` check.
  - Run `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "FullyQualifiedName~FactionSetupTests"`: the two new ones fail (accepted today).
- [ ] **Step 2: Implement.** Remove `LATER.md`'s line about `SelectRaceActionHandler` in an auction game (line 39 when this plan was written).
- [ ] **Step 3: Run the suites**, the three commands of the Global Constraints: every case passes, and every recording replays unchanged (no recorded auction picks a taken faction).
- [ ] **Step 4: Commit.**

```bash
git add Backend/Libraries/Engine Backend/Test
git commit -m "fix: a faction picked for an auction, or the other faction of its board, cannot be picked again" -m "<co-author line>"
```

---

### Task 4: The Moweyds join the game's factions; the turquoise pair never meets; the terraforming board's types after a pick or an auction

**Commit rule:** commit on `feat/lost-fleet-moweyds` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

Follow the `api-contract` skill: both sides of the contract in this task's commit. The `SelectRace` offer and the auction's races, both views, now hold 17. The website's `Race` mirrors it already, and `RaceBoard.svelte` draws `Boards_original/Moweyds.webp` through `isNewFaction`: confirm it, and change nothing if so.

**Files:**
- Modify: `Backend/Libraries/Engine/Enums/Race.cs` (one attribute and the comment)
- Modify: `Backend/Test/Rules.Test/LostFleet/CatalogTests.cs`, `LostFleet/NewFactionPickTests.cs`, `LostFleet/TerraformingBoardTests.cs`, `Backend/Test/Engine.Test/Logic/Utils/RaceUtilsTests.cs`, `Backend/Test/Server.Test/NewFactionsTests.cs`

**Interfaces:**
- Consumes: Task 3's refusal; `TerraformingBoard.Assign` through `RaceSelectedEffect` and `AuctionEndedEffect`, unchanged; `GameCatalog`, `RaceUtils.RandomizeRaces`, unchanged.
- Produces:
  - `Race.Moweyds` becomes `[ComponentSet(ComponentSet.LostFleet)]`. The comment names the Moweyds in part 7c. `GameCatalog.Factions(Expansion.LostFleet)` holds 17 factions; `Factions(Expansion.None)` still 14; `DictatableFactions(Expansion.LostFleet)` still 18. Nothing else in the engine changes.

- [ ] **Step 1: Write the failing tests.**
  - **"Never offered" becomes 17:**
    - `CatalogTests.OnlyTheFinishedNewFactionsAreInTheDraws`:
      - `Factions(Expansion.LostFleet)` equals, as a set, the 14 plus the Darkanians, the Moweyds and the Space Giants; its count is 17, and it lacks the Tinkeroids;
      - the dictatable Lost Fleet factions outside it are exactly `{ Tinkeroids }`;
      - the base lists are unchanged.
      - Its comment names part 7c.
    - `RaceUtilsTests.ALostFleetDrawIsOnePerColourAndReachesTheFinishedNewFactions`:
      - never the Tinkeroids;
      - no draw holds both the Moweyds and the Space Giants (LF p.16; one colour per draw already says it: keep that assertion and add this one by name);
      - the factions reached equal the 17.
    - `NewFactionsTests.TheFinishedNewFactionsAreOffered`: the offer is 1 to 15, 17, 18.
    - `NewFactionsTests.APickedNewFactionTakesItsColourOutOfTheOffer`:
      - the theory gains `Race.Moweyds`;
      - the count left depends on the colour: 16 after the Darkanians (pink: only they are offered), 15 after the Space Giants or the Moweyds (turquoise: both leave);
      - the second player's post of the pair's other faction is refused (handled false) beside the post of the same faction.
    - `NewFactionsTests.AnAuctionCanOfferTheFinishedNewFactions`: its failure message names "a new faction".
  - **The turquoise pair, the four proofs** (the notes' 7b change 3):
    - (1) **The offer**, in `NewFactionsTests`, `TheTurquoisePairLeavesTheOfferTogether`:
      - in a Lost Fleet game with factions picked in turn order, after the Moweyds are picked the offer holds neither 17 nor 18, and the same with the Space Giants picked first;
      - in an auction game with factions picked (`"auction":true,"factionSelectionMode":1`), after P1 picks the Moweyds, P2's offer holds neither, and P2's post of 18 answers handled false (Task 3).
    - (2) **The handler**, in `NewFactionPickTests`, `[Trait("Rule", "LF-FACTION-01")] TheMoweydsAndTheSpaceGiantsAreNeverBothPicked`:
      - on `StartWithoutRaces(2, new GameOptions { ..., Expansion = Expansion.LostFleet, FactionSelectionMode = RaceSelectionMode.TurnOrder })` (only the picks are played, so the introductory board is no obstacle), P1 picks the Space Giants and P2's Moweyds are refused with "other faction of this faction board";
      - then the reverse;
      - then the same in an auction game (`Auction = true`).
    - (3) **A draw:** `RaceUtilsTests` above, and `NewFactionPickTests.ADrawnNewFactionTakesItsColour`, whose 60 random games now may deal the Moweyds. Its failure messages name "a new faction".
    - (4) **A drawn auction:** `AnAuctionCanOfferTheFinishedNewFactions` already asserts two colours per auction. Add a named assertion that no auction holds both 17 and 18.
  - **`TerraformingBoard.Assign` through the effects** (7a's debt), in `TerraformingBoardTests`, `[Trait("Rule", "LF-FACTION-16")]`. The games come from `RuleGame.Create(new CreateGameCommand { PlayerIds = new[] { RuleGame.SeatId(2) }, Options = new GameOptions { GameName = "Chosen", Expansion = Expansion.LostFleet, FactionSelectionMode = RaceSelectionMode.TurnOrder, TurnOrderSelectionMode = TurnOrderSelectionMode.Assigned, Auction = <false or true> }, Setup = new DictatedSetup { TerraformingRow = R } }, RuleGame.SeatId(1))`.
    - If the validator refuses a setup that holds only the row, give it the other keys `StartLostFleet` dictates, and say so in a comment.
    - Expected types follow LF p.8 with the row `R`: the base opponent's home colour first, then the first two colours of `R` that are not it.
    - `TheTypesComeWithTheLastFactionChosen` (`RaceSelectedEffect`):
      - P1 picks the Moweyds: their `ThreeStepPlanetTypes` is still null, since the other faction is unknown ("After choosing factions", LF p.8);
      - P2 picks the Firaks (Titanium, the gray board): the Moweyds have Titanium, Terra, Swamp;
      - a second game in the other order, P1 the Nevlas (Ice), P2 the Moweyds: Ice, Terra, Swamp.
    - `TheTypesComeWhenTheAuctionEnds` (`AuctionEndedEffect`), with `Auction = true`:
      - P1 picks the Moweyds and P2 the Nevlas for the auction; no player has a state yet;
      - P1 bids 0 for the Nevlas and P2 bids 0 for the Moweyds (`BidForRaceAction`), which ends the auction;
      - P2, now the Moweyds, has Ice, Terra, Swamp; P1, the Nevlas, has none.
  - Run `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "FullyQualifiedName~CatalogTests|FullyQualifiedName~NewFactionPickTests|FullyQualifiedName~TerraformingBoardTests"`, `timeout 30m dotnet test ./Backend/Test/Engine.Test/ --filter "FullyQualifiedName~RaceUtilsTests"` and `timeout 30m dotnet test ./Backend/Test/Server.Test/ --filter "FullyQualifiedName~NewFactionsTests"`. The changed ones fail. The `Assign` tests may already pass (7a wired them): say so, since they are owed proofs, not red tests.
- [ ] **Step 2: Implement:** the attribute and the comment.
- [ ] **Step 3: Run the suites**, the three commands of the Global Constraints. Run `Engine.Test` twice: `SoloCreationTests` deals 40 random factions a run, and the Moweyds now come up.
  - Any failure that reads "KeyNotFoundException" or "The given key ... was not present" on a race is a helper or a production dictionary that assumed a home planet or no three-step types. Fix a test helper with `StartingPlacement`. A production one is this plan's defect: fix it beside `NewFactions`' arms and add a rule test.
  - Name each fix in the report.
- [ ] **Step 4: Commit.**

```bash
git add Backend/Libraries/Engine Backend/Test
git commit -m "feat: the Moweyds can be drawn, picked and auctioned; the turquoise pair never meets" -m "<co-author line>"
```

---

### Task 5: The terraforming board on screen; the starting shuttle's log line; four recordings made again

**Commit rule:** commit on `feat/lost-fleet-moweyds` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

Follow the `api-contract` skill: both sides of the contract in this task's commit.

**Shared machine:** the local database is shared with the owner's other checkout, whose apps may be running on ports 5080 and 3000: never reset the database, never stop the stack, never kill a process you did not start; this checkout's apps run on 5090 (API) and 3010 (website), and the robot takes `WALK_API_URL=http://localhost:5090 WALK_APP_URL=http://localhost:3010`.

**Why four recordings change in this task's commit.** The board view gains `terraformingRow`, and the four recordings whose games hold a row then fail their replay. Two of them also hold the starting shuttle's log line. The spec's rule is to record them again in the same commit, so that no commit leaves a replay failing. Every other recording must replay unchanged.

**Files:**
- Modify: `Backend/Libraries/ViewModels/Board/BoardStateViewModel.cs`, `Backend/Server/Games/Views/BoardViews.cs`
- Modify: `Backend/Libraries/Engine/Logic/Entities/Effects/ShuttlePlacedEffect.cs`, `Logic/ActionHandlers/Setup/PlaceInitialStructureActionHandler.cs`
- Modify: `Frontend/Web/src/lib/dto/interfaces.ts`, `src/lib/game-page/dialogs/select-race/SelectRaceDialog.svelte`, `src/lib/game-page/dialogs/auction/AuctionDialog.svelte`, `src/lib/game-page/game-board/ships/Ships.svelte`; Create: `src/lib/game-page/game-board/terraforming-board/TerraformingBoard.svelte`
- Modify: `Backend/Test/Server.Test/NewFactionsTests.cs`, `Backend/Test/Rules.Test/LostFleet/NewFactionSetupTests.cs`
- Replace, by the robot: `Backend/Test/Server.Test/Recordings/{solo-darkanians-lost-fleet,solo-moweyds-lost-fleet,opening-2p-new-factions-lost-fleet,solo-space-giants-lost-fleet}.jsonl.gz` and their snapshot files under `Backend/Test/Server.Test/Snapshots/`
- Modify: `.claude/skills/local-dev/SKILL.md` (the four recordings were made again in 7c)

**Interfaces:**
- Produces:
  - **`BoardStateViewModel`:** `[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public List<PlanetType> TerraformingRow { get; set; }` ("the terraforming board's row, spaces 1 to 7, LF p.8; null in a base game and in a Lost Fleet game stored before it was laid, and then left out"). `BoardViews` sets it from `board.LostFleet?.TerraformingRow?.ToList()`.
  - **`ShuttlePlacedEffect`:** a second constructor argument, `bool atStart = false`. With `atStart` it logs `$"Starts the game with an Exploration Shuttle on the {LostFleetRules.Name(Ship)}."` (LF p.13, call 11); without it, the line is unchanged. `PlaceInitialStructureActionHandler` passes `atStart: true`.
  - **Website, `interfaces.ts`:** `BoardStateDto.terraformingRow?: PlanetType[]`.
  - **Website, `TerraformingBoard.svelte`** (`{ row }: { row: PlanetType[] }`):
    - the picture `Boards/Overlays/TerraformingBoard.webp` at its own ratio (240 x 373), as wide as its parent;
    - over each of the seven squares, the marker `Markers/Planets/<PlanetType[row[n]]>.webp`, at the header's measured positions;
    - the root carries `data-terraforming-board`, each marker `data-terraforming-space={n + 1}` and `data-planet-type={row[n]}`;
    - the title "The terraforming board (LF p.8)".
  - **Where it is drawn:**
    - `SelectRaceDialog` and `AuctionDialog`: when `store.game.boardState.terraformingRow` is set, a narrow column beside the race list (on a phone, under it);
    - `Ships.svelte`: after the ships, under the heading "Terraforming board".

- [ ] **Step 1: Write the failing tests.**
  - `NewFactionsTests`, `TheTerraformingRowIsShownToEveryViewer`:
    - a Lost Fleet game made from `lost-fleet-2p-new-factions.json` (its row `[0..6]`, the Tinkeroids and the Moweyds). For the first player, the second player and an anonymous visitor, `boardState.terraformingRow` is `[0,1,2,3,4,5,6]`. `NewFactionsTests.View(string viewer)` takes a non-nullable string while `server.Send` takes `string? asUser`: either make the helper's parameter `string?` (the smaller change, no caller changes) or call `View(null!)`. Prefer the nullable parameter, and say which in the report;
    - the Tinkeroids' and the Moweyds' `threeStepPlanetTypes` are the two lists of `TheThreeStepTypesAreShownForTheirFactionsOnly`, in each of the three views (call 15, the single-viewer test);
    - the same row in a game whose factions are still to be picked (`ChosenInTurnOrder + LostFleet` with that row), during `SelectRace`;
    - the base game of `base-2p.json`: no `terraformingRow` key.
  - `NewFactionSetupTests`, `[Trait("Kind", "Other")] TheStartingShuttleIsLoggedAsAStart`: after the Moweyds' starting mine (the game of `TheMoweydsStartWithAShuttleOnTheTFMars` (a)), the game's logs and sub-logs hold "Starts the game with an Exploration Shuttle on the T F Mars." and no "Explores".
  - Run `timeout 30m dotnet test ./Backend/Test/Server.Test/ --filter "FullyQualifiedName~NewFactionsTests"` and `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "FullyQualifiedName~NewFactionSetupTests"`: the new ones fail.
- [ ] **Step 2: Implement both sides.** `cd Frontend/Web && pnpm check && pnpm build`: 0 errors. Read the two sides of the contract next to each other (`terraformingRow`).
- [ ] **Step 3: Confirm the replays fail only where expected.** Run `timeout 30m dotnet test ./Backend/Test/Server.Test/ --filter "FullyQualifiedName~ReplayTests"`. Only the four recordings fail, and each fails first on `boardState.terraformingRow` (or, in `solo-moweyds-lost-fleet` and `opening-2p-new-factions-lost-fleet`, on the shuttle's log line). Any other failure is this task's defect: fix it before recording anything.
- [ ] **Step 4: Make the four games again.** This checkout's apps on ports 5090 and 3010 (the `local-dev` skill). Run the walks one at a time, each as the Global Constraints say (a background task, its limit in the command, its notification awaited), with `WALK_API_URL=http://localhost:5090 WALK_APP_URL=http://localhost:3010` in front. The commands are the documented ones:

```bash
WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-darkanians.json WALK_AUTOMA_FACTION=11 WALK_START_HEXES=I2-0 STEPS=8 timeout 15m node scripts/walk/solo.mjs   # game R again: solo-darkanians-lost-fleet
WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-moweyds.json WALK_AUTOMA_FACTION=11 WALK_START_HEXES=I4-0 STEPS=8 timeout 15m node scripts/walk/solo.mjs   # game S again: solo-moweyds-lost-fleet
WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-2p-new-factions.json WALK_START_HEXES=I2-0,I4-0 timeout 15m node scripts/walk/walk.mjs   # game T again: opening-2p-new-factions-lost-fleet (its 12 steps pass; live check 2 fails as on main)
WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-space-giants.json WALK_AUTOMA_FACTION=11 WALK_START_HEXES=I4-0 WALK_PREFER=race-action WALK_EXPECT_RACE_ACTION=1 STEPS=10 timeout 15m node scripts/walk/solo.mjs   # game U again: solo-space-giants-lost-fleet
```

  - Each walk passes as it did in 7a and 7b, with the same lines: `factions: ... checked`, `starting structures: ... checked`, and for U `race action: the Space Giants' mine on ...`.
  - Copy each printed game id to the scratchpad before the next walk.
  - At most three runs each.
- [ ] **Step 5: Replace the four recordings.** For each name:
  - `git rm` its `Recordings/<name>.jsonl.gz` and every snapshot file of that name (`git ls-files Backend/Test/Server.Test/Snapshots | grep "<name> line "`). `recording:add` refuses an existing target, and an old snapshot left unclaimed fails its test.
  - Run `pnpm recording:add <its new id> <name>`.
  - Then run `UPDATE_SNAPSHOTS=1 timeout 30m dotnet test ./Backend/Test/Server.Test/ --filter "FullyQualifiedName~GameListsTests"`.
  - Run `git diff --ignore-cr-at-eol --stat -- Backend/Test/Server.Test`. Restore with `git checkout -- <those files>` only the files it shows changed in line endings alone. A file of another recording that the diff shows changed in content is this task's defect: stop and fix it.
  - In the end, `git status --short Backend/Test/Server.Test` lists only the four names' files and this task's test file.
  - Then run `timeout 30m dotnet test ./Backend/Test/Server.Test/`: every case passes.
  - The report says, for each new recording, that its views hold `boardState.terraformingRow`, and for S and T that the log holds the start's line.
- [ ] **Step 6: Look at the board on the real page.** Write a throwaway Playwright script in the scratch folder, in the shape of 7b's Task 6 script (it signs in p1 and p2 with `01-signin.mjs` and `02-profile.mjs`, and creates games through the API as `solo.mjs`' `createByApi` does). In one run it:
  - creates a Lost Fleet solo game with `"factionSelectionMode":1`, the Automa's faction 11 and the setup `lost-fleet-solo-moweyds.json` without its `factions` key. In the dialog "Select a race" it reads `[data-terraforming-board]`: seven `[data-terraforming-space]`, whose `data-planet-type` in order equal the API's `boardState.terraformingRow`. It clicks the avatar "Moweyds", reads `[data-race-board]` (`Boards_original/Moweyds.webp`, loaded) and saves `picker-moweyds.png`;
  - in the same game, opens the tab Ships and saves `ships-terraforming-board.png`;
  - creates a 2-player Lost Fleet game with `"auction":true,"factionSelectionMode":1` and no setup, where p1 picks the Moweyds and p2 the Terrans. It saves the auction dialog with the board, `auction-moweyds.png`.
  - The screenshots go straight to the scratchpad.
  - Start it as `WALK_API_URL=... WALK_APP_URL=... timeout 15m node <script>`, a background task. At most three runs.
  - Read the screenshots. Each planet marker sits in its square; adjust the component's positions until it does, then re-run once. The picker shows the Moweyds' cut picture alone.
- [ ] **Step 7: Update `local-dev`:** the four recordings were made again in 7c by the same commands, now with the row in the board view.
- [ ] **Step 8: Clean up.** Stop what you started; ports 5090 and 3010 free.
- [ ] **Step 9: Commit.**

```bash
git add Backend Frontend/Web/src .claude/skills/local-dev/SKILL.md
git commit -m "feat: the terraforming board on screen; the Moweyds' starting shuttle logged as a start; four Lost Fleet games recorded again" -m "<co-author line>"
```

If the apps cannot be started, do not commit Steps 1-2 alone: the replays would fail. Report the task blocked.

**If Task 5 is blocked, stop before Task 6.** Task 6's robot reads the terraforming board and the row this task adds; run on a tree without them, its checks fail for a reason that is not its own. Task 7 runs only after both.

---

### Task 6: The robot picks the Moweyds, builds their institute and places rings

**Commit rule:** commit on `feat/lost-fleet-moweyds` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

**Shared machine:** the local database is shared with the owner's other checkout, whose apps may be running on ports 5080 and 3000: never reset the database, never stop the stack, never kill a process you did not start; this checkout's apps run on 5090 (API) and 3010 (website), and the robot takes `WALK_API_URL=http://localhost:5090 WALK_APP_URL=http://localhost:3010`.

**Files:** `scripts/walk/solo.mjs`, `scripts/walk/common.mjs`; `.claude/skills/local-dev/SKILL.md`; under `Backend/Test/Server.Test`, the recording `solo-moweyds-ring-lost-fleet`, added with its snapshot files. A position fix the screenshots call for goes in `PlayerBoard.svelte` or `Hex.svelte`, in this commit.
- **No existing recording is replaced in this task.**
- **The new recording is of a dictated game, never of a picked one.**
- No new fixture: the walks use 7a's `lost-fleet-solo-moweyds.json`.

**Interfaces — produces:**
- **`solo.mjs`, `WALK_PICK`:**
  - `PICKABLE` gains `17: "Moweyds"`.
  - With `WALK_PICK`, in the dialog "Select a race", the walk also checks the terraforming board before Confirm. `[data-terraforming-board]` holds seven `[data-terraforming-space]` whose `data-planet-type` in order equal the API's `boardState.terraformingRow`, else an ERROR line. It logs `terraforming board: 7 spaces checked`.
- **`solo.mjs`, `WALK_PREFER=ring`** (added to `PREFERENCES`, documented in the header comment) and `WALK_EXPECT_RING=1`:
  - **Until the player's institute stands:**
    - when "Upgrade" is offered and the player can pay it, choose it;
    - aim at the player's mine, then at its trading station;
    - in the choice, take "planetary institute" when it is named, else "trading station".
  - **Once it stands:** "PI - Power Ring" (`isRingAction = (t) => /Power Ring$/.test(t ?? "")`) before every other preference. Aim at the first clickable hex. Before the click, read the API's building on that hex (`powerValue`).
  - **`checkRingMove`,** after the move, in the game read from the API:
    - the player's `planetaryInstituteActionSpace.isAvailable` is false;
    - the building on the clicked hex has `powerRing: true` and `powerValue` 2 more than before (LF p.13);
    - no other building gained `powerRing`;
    - on the page's map, exactly one `[data-power-ring="<hex>"]`, and the Moweyds' board shows `[data-institute-action="17"]`.
    - It logs `power ring: on <hex> (<building type>, power value <before> -> <after>), rings <n>`. A miss is an ERROR line.
    - It also logs `institute: built in round <r>` once.
  - `WALK_EXPECT_RING=1` fails the walk when no ring was placed. Without the feature no ring is ever offered, so the walk fails: this is the check that fails without the feature.
- **`solo.mjs` and `common.mjs`, the board on the tab Ships:** once in the rounds, beside the `inRounds && !boardChecked` block (solo) and in `checkFactionsOnPage` (`walk.mjs`), a Lost Fleet game whose API view has `boardState.terraformingRow` shows `[data-terraforming-board]` on the tab Ships with those seven types in order. A base game shows none. Log `terraforming board on Ships: checked`.
  - **It must not pass without the feature.** Every Lost Fleet game the robot creates has a row (`GameManager.CreateGame` calls `TerraformingBoard.Assign`, and every fixture lays one). So, in a Lost Fleet game the robot created, a missing `boardState.terraformingRow` in the API view is an ERROR line, and so is a missing `[data-terraforming-board]` on the tab Ships. Neither may be read as "a game without the row". Only a base game may show no board.
- **`local-dev` ("Recordings and the walk")** documents `WALK_PICK=17`, `WALK_PREFER=ring` and `WALK_EXPECT_RING`, and the commands of games AA to AC below, with the recording that came from AA.

- [ ] **Step 1:** Change the scripts and the skill text. `node --check scripts/walk/solo.mjs` and `node --check scripts/walk/common.mjs`.
- [ ] **Step 2:** `timeout 30m dotnet test ./Backend/Test/Server.Test/`: every case passes before anything is recorded.
- [ ] **Step 3: Run the walks.** This checkout's apps on ports 5090 and 3010. Run them one at a time, each as the Global Constraints say, with `WALK_API_URL=http://localhost:5090 WALK_APP_URL=http://localhost:3010` in front:

```bash
WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-moweyds.json WALK_AUTOMA_FACTION=11 WALK_START_HEXES=I4-0 WALK_PREFER=ring WALK_EXPECT_RING=1 STEPS=14 timeout 15m node scripts/walk/solo.mjs   # game AA: the Moweyds dictated, their institute and a ring; recorded
WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-moweyds.json WALK_PICK=17 WALK_AUTOMA_FACTION=11 WALK_START_HEXES=I4-0 WALK_PREFER=ring WALK_EXPECT_RING=1 STEPS=14 timeout 15m node scripts/walk/solo.mjs   # game AB: the Moweyds picked in the dialog, the board checked, then a ring; not recorded
WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-moweyds.json WALK_AUTOMA_FACTION=11 WALK_START_HEXES=I4-0 WALK_FULL=1 WALK_PREFER=ring,new-planets timeout 45m node scripts/walk/solo.mjs   # game AC: a whole solo game of the Moweyds placing rings; not recorded
```

  - **If 14 steps do not reach a ring.** The institute needs 12 credits and 6 ore through two upgrades (RB p.13; LF art), which the provisional starting values just pay. If the walk ends before a ring, raise `STEPS` to 20 once, and say so.
  - **Note the game ids** before the next walk (`solo.mjs` empties `.walk/`). Copy game AA's screenshots of the map and of the Moweyds' board to the scratchpad.
  - **How the games are judged.**
    - Games AA and AB are judged by their steps passing and by their lines: `picked: Moweyds, board Boards_original` (AB), `terraforming board: 7 spaces checked` (AB), `factions: ... checked`, `starting structures: ... checked`, `terraforming board on Ships: checked`, `institute: built in round ...` and `power ring: on ...`.
    - Each gets at most three runs; the whole game two.
    - The whole game must print `walk:solo: ENDED` with its scores. The report gives the round the institute was built, the rings placed (at most one a round and six in all) on which structures with their power values, and any ERROR line.
    - A stop of the no-progress guard on the two known bugs is an environment-class stop, reported with the log's last lines. A ring offered and refused, or a ring placed and not drawn, is this part's, and is fixed here.
- [ ] **Step 4: Look at the screenshots.**
  - The ring lies under the structure, centred on the hex, and does not hide the structure.
  - The institute's action space covers the orange octagon of the Moweyds' board, and its token shows after the ring.
  - The track tokens of a base faction's board and of the Moweyds' board sit where they sat before Task 2's refactor. Compare with the screenshots 7a or 7b saved, or with a base solo game's board.
  - Adjust `piAsMoweyds` or the ring's CSS where they are off. Then run game AA once more (counted in its three runs) only if a change touched a checked selector.
- [ ] **Step 5: Add the recording.**
  - Run `pnpm recording:add <game AA's id> solo-moweyds-ring-lost-fleet`, then `UPDATE_SNAPSHOTS=1 timeout 30m dotnet test ./Backend/Test/Server.Test/ --filter "FullyQualifiedName~GameListsTests"`.
  - Restore the line-ending churn as Task 5 did, never touching a file of the new recording.
  - In the end, `git status --short Backend/Test/Server.Test` lists only files of the new recording.
  - Then run `timeout 30m dotnet test ./Backend/Test/Server.Test/`: every case passes.
  - The report says that the recording's views hold the Moweyds' `planetaryInstituteActionSpace`, a building with `powerRing`, `boardState.terraformingRow`, and no `SelectRace` offer.
- [ ] **Step 6:** Stop what you started; ports 5090 and 3010 free. **Step 7: Commit.**

```bash
git add scripts .claude/skills/local-dev/SKILL.md Backend/Test/Server.Test Frontend/Web/src
git commit -m "test: the robot picks the Moweyds, builds their institute and places power rings; one game recorded" -m "<co-author line>"
```

If the apps cannot be started: commit Step 1 only, and report that the walks and the recording are owed.

---

### Task 7: The checks CI runs

**Commit rule:** commit on `feat/lost-fleet-moweyds` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

**Shared machine:** the local database is shared with the owner's other checkout, whose apps may be running on ports 5080 and 3000: never reset the database, never stop the stack, never kill a process you did not start; this checkout's apps run on 5090 (API) and 3010 (website), and the robot takes `WALK_API_URL=http://localhost:5090 WALK_APP_URL=http://localhost:3010`.

- [ ] **Step 1: Compare the coverage.**
  - Run `pnpm rules:coverage`: it exits 1 as before this plan. Compare its uncovered members with a run on an export of `036057bb` (`git archive` into a scratch folder). Compare the two lists by hand (Windows paths, as slices 4e to 7b did).
  - **No new member may be uncovered without a truthful row** in `COVERAGE-EXCEPTIONS.md`. That covers every member of:
    - `Logic/LostFleet/NewFactions.cs` (`PowerRings`, `PowerRingValue`, `HasPowerRing`, `PowerRingsLeft`, `PowerRingRefusal`);
    - `Logic/ActionHandlers/Rounds/MoweydsPlacePowerRingActionHandler.cs`;
    - `Logic/Entities/Effects/PowerRingPlacedEffect.cs`, `ShuttlePlacedEffect.cs`;
    - `Model/Actions/MoweydsPlacePowerRingAction.cs` (its `ToString`, read by the logs; follow the Space Giants' action's row if one exists);
    - `Model/Board/Building.cs` (`GetActualPowerValue`);
    - `Logic/ActionHandlers/Setup/SelectRaceActionHandler.cs`;
    - `Logic/Utils/RaceUtils.cs` (`GetPlanetaryInstituteActionInfo`'s new arm).

    Prefer a rule test; a row's reason names the arm and why no rule test reaches it.
  - **The stale rows owed since 7a and 7b** (checked on 2026-12-04):
    - `Logic/Utils/PowerManagementUtils.cs | GetChargePowerEffects`: the reason cites "lines 39-41 and 55-63"; the branches now lie at about 40-43 and 56-66. Correct the lines to the code at this commit. Check that `ChargeablePowerByPlayer` and `ChargeablePowerByPlayerAfterIncomes` still cite `LATER.md` line 36 truly; Task 3 removed line 39, so the lines above it did not move.
    - `Model/GameLog.cs | IsSystem`: "Read by the server's log views" is no longer the whole truth. The engine reads it too (`GaiaProjectGame.cs` line 89, the last important system log), and `Engine.Test` (`FinalScoringCardsTests`, `ScriptedPerson`). Correct the reason, or remove the row if a rule test now covers it.
    - `Model/Board/Building.cs | GetActualPowerValue` ("The `default` label ..."): still true after Task 1? Correct it.
    - `Logic/ActionHandlers/Setup/SelectRaceActionHandler.cs | Validate` ("Defensive: a player who chose a race is not asked again"): check that it still names the only uncovered arm.
    - `Logic/LostFleet/NewFactions.cs` rows: correct the line numbers this plan moved.
  - **Line numbers.** A note that cites a line number this plan moved is corrected.
  - **Covered members.** A listed member that this plan made fully covered is removed from the table (the script fails on it).
  - **Committing.** When this step changed a file, commit before the next step:

```bash
git add Backend/Test/Rules.Test
git commit -m "test: the Moweyds' rings and the auction's picks are covered or listed with a true reason" -m "<co-author line>"
```

  With nothing to commit, say so in the report.
- [ ] **Step 2: Run `local-ci`.** With a clean tree, run the `local-ci` skill on the sides the diff selects, with base `036057bb` (the commit the controller wrote in the header). It is the last thing run.
- [ ] **Step 3: Report.** The report gives:
  - the `local-ci` table;
  - the coverage comparison;
  - what the robot ran and saw: the four games made again in Task 5 and their new recordings; Task 5's screenshots; games AA, AB and AC; the recording `solo-moweyds-ring-lost-fleet`;
  - the tests of an earlier part this plan changed: the five named in the Global Constraints, and any other the Global Constraints made it report;
  - the one base error path that changed: an auction's second pick of a faction or of its pair, now refused (and `LATER.md`'s line removed);
  - the four recordings replaced, and why;
  - what is owed to part 7d and slice 9 (the header's list);
  - any robot stop counted as environment-class, with its log lines;
  - the fifteen author's calls and the six open questions, as still open for the owner;
  - the deferred `tokenTop` refactor, still owed;
  - this line, as written: "the epic must not reach `main` before the owner answers the Moweyds' numbers question (open question 1); recording AA (`solo-moweyds-ring-lost-fleet`) and `ARollbackReplaysTheRing` depend on them".

---

## Gate 2 review (2026-12-04)

Verdict REVISE (2 major, 9 minor); the design held. Folded in:

- **M1.** `Logic/ActionEffectsApplier.cs` joins Task 1's files. `PowerRingPlacedEffect` is added to its explicit `OfType<...>` list after `ChangePowerValueOfBigBuildingsEffect`, and so before `ChangePowerValueOfFederationEffect`. An effect left out of that list is silently never applied.
- **M2.** In `TheRingStaysWithThePlanet`'s tile case, the tile is given with `Edit` before `PlaceBuilding` of the institute, or taken through `ChooseTechnologyTileAction`. The reason, in a comment: `Building.cs` line 63 reads the tile only when the building is created.
- **Minor 1.** The `tokenTop` refactor left 7c. It is listed as deferred after call 15, with the reason.
- **Minor 2.** The single-viewer test stays. Task 5 notes that `View(string viewer)` is non-nullable; it prefers a `string?` parameter over `View(null!)`.
- **Minor 3.** The robot's Ships-tab check now writes an ERROR line in a Lost Fleet game it created when the API row or the board on the tab is missing (Task 6).
- **Minor 4.** Tests that pay for something set their resources with `Edit` (Task 1). Task 7's report carries the line about `main` and the Moweyds' numbers.
  - **Not applied to `ARollbackReplaysTheRing`.** `RuleGame.GameAtAction` replays the stored moves without the shortcuts' arrangements (`RuleGame.cs` lines 702-706), so `Edit` would make the replay diverge. 7b's `ARollbackReplaysTheInstituteAndItsTile` likewise uses no `Edit`.
  - Instead, that test names its dependency on the provisional values in a comment, and the report line names it.
- **Minor 5.** `CanTakeAPowerRing` became `NewFactions.PowerRingRefusal(player, hex)`, which returns the message or null. `Validate` returns the message, and the offer reads `is null`.
- **Minor 6.** The Moweyds' action space has its own arm. Its `isAvailable` is "the ring unused this round and some hex has `PowerRingRefusal` null". `NotOfferedWhenNoPlanetCanTakeARing` asserts `isAvailable: false`. The base views are unchanged.
- **Minor 7.** `PowerRingPlacedEffect` logs only the new power value, or nothing: the action's `ToString` is already logged.
- **Minor 8.** `ARingOnAFederatedStructureRaisesTheRecordedTotal` chooses the research lab's hex with a helper that asserts distance 1, or falls back to a named hex.
- **Minor 9.** Task 5 ends with "If Task 5 is blocked, stop before Task 6."
- **The Lost Planet comment.** Task 1 adds a code comment at the factory's early `return 1` (`Building.cs` lines 51-52): it would skip a ring, which cannot happen today because the Lost Planet goes on empty space.
- **Open question 4.** The fallback is kept and backed by spec line 475. The question notes that the narrower reading would spare R and U only.
