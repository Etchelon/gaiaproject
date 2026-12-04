# The Lost Fleet, slice 7b: the Space Giants and the Darkanians — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The Space Giants and the Darkanians get the rest of their faction, and both become pickable.
- **The Space Giants' special action.** Once a round, as their action, they build a mine with 2 free terraforming steps; a third step, when needed, is paid in ore. It sits on their Exploration board, as the Gleens' does.
- **The Space Giants' institute.** When they build it, they take one tech tile of their choice at once, by the rules of "Upgrade Existing Structures".
- **The Darkanians' institute.** Once it is built, the first time they colonize a planet in a space or deep-space sector they gain 2 credits and 1 knowledge. Interspace tiles are no sectors.
- **Pickable.** Both factions move to `ComponentSet.LostFleet`, so the draws, the pickers, the auction and the solo person's random faction offer them. The picker and the auction dialog draw their original boards.
- **The robot** picks them through the picker and plays the Space Giants' action. A base game, and a Lost Fleet game of base factions, change in nothing.

**Architecture:**
- **The special action is the Gleens' shape** (slice 6). A new last member of `ActionType` carries `[RaceAction(Race.SpaceGiants)]`. Its handler marks the race action used, sets 2 temporary terraforming steps (`TempTerraformationStepsGain`) and leaves `ColonizePlanet` owed, exactly as the power action of 2 steps does (`PowerActionHandler`). The colonize handler already pays the steps left in ore, refuses asteroids and a Gaia planet under temporary steps (4d's calls), and clears the steps.
- **Slice 6's debt is paid where it was left.** `RaceUtils.GetRaceActionInfo(player, game)` gets the faction's arm. With it, the views' `RaceActionSpace` appears for them, and `Ships.svelte` draws it on their Exploration board, with a title in `explorationActionTitles`. The server offers the action only when a mine could follow (`SomePlanetMightBePaid` with 2 extra steps), the lesson of slice 6.
- **The institute's tile reuses the tile that follows an upgrade.** `UpgradeExistingStructureActionHandler` already ends an upgrade to a research lab or an academy with `ChooseTechnologyTileDecision`. The Space Giants' institute joins that list through `NewFactions.InstituteGivesATechTile`. Its `AndPass` throw becomes a clean refusal in `Validate`.
- **The Darkanians' gain reads what slice 5 already computes.** `LostFleetRules.IsANewSectorFor(game, player, sectorId)` says whether a colonization is the player's first in a space or deep-space sector, and never for an interspace tile. It is read before the mine is on the board. The two colonizing handlers, `ColonizePlanetActionHandler` and `PlaceLostPlanetActionHandler`, add the gain beside the Geodens' institute block. **No new stored member:** deep-space sectors need no list of their own, against the notes' first reading.
- **Pickable is one attribute per member.** `Race.Darkanians` and `Race.SpaceGiants` move from `ComponentSet.LostFleetUnfinished` to `ComponentSet.LostFleet`. `GameCatalog.Factions` then feeds them to every draw and picker unchanged.
- **The website** draws `Boards_original/<name>.webp` in `RaceBoard.svelte` for a new faction, through one shared `isNewFaction` in `race-utils.ts`.

No route, no migration, no new stored member, no new decision or effect. One new action (`ActionType`, its action class and handler). No new view member.

**Tech Stack:** C# / .NET 11 (Engine, Server, xunit), SvelteKit 5 (`Frontend/Web`), Playwright scripts (`scripts/walk`).

**Spec:** `docs/superpowers/specs/2026-12-02-lost-fleet-expansion-design.md`, these sections:
- "The four new factions": the table (the Space Giants' and the Darkanians' rows), "Colours", "Website", and "Abilities and planetary institutes";
- "The switch" (the catalog);
- "Constraints" (the lists kept by hand for a new `ActionType`: `[AvailableInPhase]`, the `ActionReader` case, the website's workflow; refusals are never exceptions);
- "Where the remaining pieces show on the website";
- "Tests and the robot";
- row 7 of "Slices".

The notes of slice 7: `docs/superpowers/plans/drafts/2026-12-04-lost-fleet-slice-7-notes.md`, "Later parts", 7b, and open question 9.

Rulebook text: `.rulebook/lost-fleet.txt`. It is git-ignored; run `pdftotext -layout ~/Downloads/GaiaProject_LostFleet_Rulebook.pdf .rulebook/lost-fleet.txt` when it is missing (on this machine the text is already made). The pages:
- LF p.11: the special actions of the Space Giants and the Gleens;
- LF p.13, "Appendix I: New Factions": the Darkanians' and the Space Giants' entries;
- RB p.13: the tech tiles and "Upgrade Existing Structures".

Pictures, under `Frontend/Web/static/assets/Resources`:
- `Races/Exploration/SpaceGiants.webp` (159 x 443): the red octagon with two terraforming steps, the special action. Measured by the author against `Exploration/Gleens.webp`: the Gleens' octagon spans x 27.7-71.1% and y 26.2-39.3% of the picture, the Space Giants' x 27.7-70.4% and y 26.0-39.3%. So `Ships.svelte`'s `.exploration-action` box (left 27%, top 25.5%, width 45%, height 14.5%) fits it as it is.
- `Races/Boards_original/SpaceGiants.webp` (2000 x 1267): the institute's box shows 6 power, 1 power token and a tech tile.
- `Races/Boards_original/Darkanians.webp` (1114 x 635, cut above the name): the institute's box shows 4 power, 1 power token, and two sector hexes leading to 1 knowledge and 2 credits.

**Branch:** `feat/lost-fleet-giants-darkanians`, cut from `epic/implement-lost-fleet`, which holds slices 1 to 6 and part 7a (its head was `dcd2ff24` when this plan was written). Start commit: `dcd2ff24`. The controller made the branch; no task creates or switches a branch. When the part is done, the controller merges it into `epic/implement-lost-fleet` on this machine. Nothing is pushed, this plan opens no pull request, and nothing ever touches `main`. The `dev-flow` skill still names `develop/upgrade`: that branch is retired, so ignore those lines.

**Both Darkanian parts are done in this part.** The notes make a faction pickable only when every part of it is done. The Darkanians' ground came in 7a and their institute comes here, so they become pickable here (Task 5), with the Space Giants. The Tinkeroids and the Moweyds stay in `LostFleetUnfinished`.

**Owed to later parts and slices, to be said in the report of the last task:**
- (a) **Part 7c:**
  - The Moweyds' power rings, and the terraforming board on the website.
  - The tests of `TerraformingBoard.Assign` through `RaceSelectedEffect` and `AuctionEndedEffect`, now with a picker that can offer the Moweyds.
  - The Moweyds move to `ComponentSet.LostFleet`.
  - **The one-per-colour rule between two new factions.** It is proven on the picker side when the Moweyds become pickable beside the Space Giants (turquoise): after one is picked, the other leaves the offer, and `SelectRaceActionHandler` refuses it. In this part only one faction of each new colour can be picked, so that proof cannot be made through the pickers yet (Author's call 6).
- (b) **Part 7d:**
  - The Tinkeroids' tiles; the Tinkeroids move to `ComponentSet.LostFleet`, and the set `LostFleetUnfinished` is deleted.
  - The same colour proof for the pink pair.
  - The robot plays each of the four new factions through a whole game using its ability. This part plays the Space Giants through a whole game with their action. The robot has no preference that builds either institute, so their proof on the page is owed to 7d (the rule tests and the server tests prove them here).
- (c) **Slice 9:** nothing new.
- (d) The overlay positions of the Darkanians' cut board (7a's call 10) are unchanged, and the picker draws the cut picture alone (Author's call 7). Both are redone when the owner's scans arrive.

**What slices 1 to 6 and part 7a leave, which this plan builds on.** Read the code, it is the authority. This plan was checked on 2026-12-04 against `epic/implement-lost-fleet` at `dcd2ff24`. Where a name below differs from the code, follow the code and say so in the report.

**Engine:**
- `Enums/Race.cs`: `Darkanians = 15`, `Tinkeroids = 16`, `Moweyds = 17`, `SpaceGiants = 18`, each `[ComponentSet(ComponentSet.LostFleetUnfinished)]`, under the comment "They stay in the set LostFleetUnfinished ... until ... the faction moves to the set LostFleet".
- `Enums/ActionType.cs`: the last member is `GleensBoostRange`, with `[AvailableInPhase(GamePhase.Rounds)] [RaceAction(Race.Gleens)] [Description("use the Gleens' special action")]`.
- `Logic/Catalog/GameCatalog.cs`: `Factions(expansion)` (every draw, picker, the auction, the solo person's random faction, `SelectRaceActionHandler.IsInTheGame`, the server's `SelectRace` offer); `DictatableFactions(expansion)` (the dictated setup only), which adds `Members<Race>` of the set `LostFleetUnfinished`.
- `Logic/LostFleet/NewFactions.cs`: `IsNew`, `StartingStructure`, `StartsWithShuttleOn`, `StartingPlanetType`, `StepsToStandardPlanet(PlayerInGame, PlanetType)` (the Space Giants 2 steps), `GaiaPlanetQic`.
- `Logic/Utils/StartingPlacement.cs`: `StartingPlanetType(race)` (a new faction's starting type, else `TerraformationUtils.GetRaceNativePlanetType`) and `StartingStructure(race)`. `TerraformationUtils.GetRaceNativePlanetType` **throws `KeyNotFoundException` for a new faction**: they have no home planet.
- `Logic/Utils/RaceUtils.cs`:
  - `RandomizeRaces(nPlayers, expansion)`: groups `GameCatalog.Factions(expansion)` by `GetColor`, shuffles, takes n groups, one faction of each;
  - `GetColor`: "pink" for 15 and 16, "turquoise" for 17 and 18;
  - `GetRaceActionInfo(player, game)` (about line 121): the Bescods' arm, `Race.Gleens when BaseFactionChanges.HoldIn(game) => new ActionInfo { Id = ActionType.GleensBoostRange, Name = "+2 Range" }`, else null.
- `Logic/ActionHandlers/Rounds/GleensBoostRangeActionHandler.cs` and `Model/Actions/GleensBoostRangeAction.cs`: the model. Handled by reflection; registered by `[JsonDerivedType(typeof(GleensBoostRangeAction), nameof(GleensBoostRangeAction))]` in `Model/Actions/PlayerAction.cs`. Its `Validate` answers "You have already used your special action in this round".
- `GameManager`: refuses another faction's race action ("You cannot take action ... as it is reserved for race ..."), a second action of the turn ("You have already taken this turn's action: ..."), and anything but the owed move ("Your action is not over: you must build the mine it calls for, with only free actions besides").
- `PowerActionHandler`: the 2-step pattern, `new TempTerraformationStepsGain(nSteps)` then `new PassTurnToPlayerEffect(Player.Id, ActionType.ColonizePlanet)`.
- `ColonizePlanetActionHandler`:
  - `HandleImpl`: the cost, `ClearTempStatsEffect`, the mine, the points, 6 VP on a protoplanet, `HexColonizedEffect(type, _targetHex.SectorId)`, then the Geodens' block `if (Player.RaceId == Race.Geodens && hasPlanetaryInstitute && isNewPlanetType) effects.Add(new ResourcesGain(new Resources { Knowledge = 3 }, "Planetary Institute"));`, then the Lantids' block;
  - `Validate`, with temporary steps set: "Asteroids take no terraforming: the mine of a terraforming action cannot go there." and "A Gaia planet takes no terraforming: ..."; then "You have no mines left to build" (`HasMinesAvailable`), "The target hex is out of range", and the cost check (`ColonizationUtils.CanPayColonizationCost`).
- `PlaceLostPlanetActionHandler`: the same Geodens block, and `HexColonizedEffect(PlanetType.LostPlanet, _targetHex.SectorId)`.
- `TerraformationUtils.GetActualTerraformationCost`: ore = the ore per step × max(base steps − `TempTerraformationSteps`, 0). For the Space Giants a standard planet is 2 steps and a protoplanet 3 (any faction).
- `UpgradeExistingStructureActionHandler.HandleImpl`: `shouldTakeTechnologyTile` is a research lab or either academy. With `AndPass` and a tile it **throws** `System.Exception("Cannot pass without choosing a technology tile")` (`Rules.Test/LATER.md` line 31 records it). The inner `if (action.AndPass)` repeats the outer one, so its `else` is dead (`COVERAGE-EXCEPTIONS.md`: "Lines 90-93 and the false branch of line 77"). Otherwise `PendingDecisionEffect(new ChooseTechnologyTileDecision())`. The Gleens' institute block (`Player.RaceId == Race.Gleens && action.TargetBuildingType == BuildingType.PlanetaryInstitute`) is the model of a faction's institute there.
- `ChooseTechnologyTileActionHandler` takes a standard tile (with its research step), an advanced tile, or a ship's tile. It needs no change.
- `LostFleetRules.IsANewSectorFor(game, player, sectorId)` (about line 147): a space sector not in `ColonizedSectors`, a deep-space tile not in `DeepSpaceSectorsOf`, never an interspace tile; "Read before the mine is on the board". `HexColonizedEffect` adds only a space sector to `ColonizedSectors`.
- `GameManager.CreateGame`: the solo person's random faction draws from `GameCatalog.Factions` minus the Automa's colour (about line 285).

**Rule tests:**
- `RuleGame.StartLostFleet(params Race[])`, `StartLostFleetSolo(...)`, `StartWithoutRaces(players, options)` (the introductory board: **it has no asteroids or protoplanets**, so a new faction can never start there), `Create(players, options)`, `SkipSetupWithDefaults()` (the new factions on `I2-0`/`I6-0` or `I4-0`), `PlaceBuilding(race, hexId, type)` (it applies `HexColonizedEffect` when the hex was free, so **it marks the sector colonized**), `GiveTechnologyTile`, `Edit`, `EditGame`, `Play`, `PlayAs`, `Refuses(race, action, messageContains)` → `Refusal(Clean, Message, ExceptionType)`, `Expect`, `Player`, `Hex`, `ActiveRace`.
- `RuleSteps`: `UpgradeTo(hexId, type)`, `ChooseTileBelow(g, race, track)`, `FreeBooster`, `Pass`, `ResearchLevel`. `RaceSteps`: `ExpectResources`, `MineOn`, `Mine`.
- `Technology/TechSteps.cs` (internal): `Standard(tile)`, `Advanced(tile, covered)`, `PutOnBoard(g, tile)`, `ReadyForATileAfterAnUpgrade` (the model of the loop that accepts the power offers, then expects `PendingDecisionType.ChooseTechnologyTile`), `Covered`.
- `LostFleet/NewFactionPlayTests.cs`: `internal static string ColonizableFrom(RuleGame g, Race race, PlanetType type)` (it puts the faction's mine, by `PlaceBuilding`, on a free planet beside a free planet of the type and returns the target); the private `InRound1(race)` = `StartLostFleet(race, Race.Terrans).SkipSetupWithDefaults()`.
- `LostFleet/GleensSpecialActionTests.cs`: the model of the action's tests (`OnceARound`, `NothingElseUntilItsMoveIsMade`, `NotAddedToAnotherAction`, `ARollbackReplaysTheSpecialAction`).
- `LostFleet/CatalogTests.cs`: `TheNewFactionsAreInNoDrawYet` (Lost Fleet 14 none new; base 14; dictatable 18; base dictatable 14) and `TheNewFactionsArePinkAndTurquoise`.
- `LostFleet/NewFactionSetupTests.cs`: `PlaceInOrder`, `AfterTheTerransMines`, the private `Auction(params Race[])`.
- `Boards.LostFleet(2)` (unrotated), the hexes `Technology/TileSteps.cs` documents: `I2-0` asteroids (interspace) beside `3-16`; `I4-0` protoplanet (interspace) beside the Ice planet `5outlined-0`; `11a-0` a protoplanet and `11a-1` asteroids on deep-space tile 11; `12b-0` empty space and `12b-1` asteroids on deep-space tile 12. `Boards.LostFleetRoundTiles` starts with `PointsPerTradingStation3`: a mine scores nothing in round 1.
- `CHECKLIST.md`: rows LF-FACTION-17, 18 and 19 are `not-implemented` (lines 779-781 when this plan was written).

**Engine.Test:**
- `Logic/Utils/RaceUtilsTests.cs`: `RandomFactionsAreOnePerColourAndReachEveryFaction` (base, 4 players, 300 draws) and `ALostFleetDrawHoldsNoNewFaction` (300 draws of 2 in Lost Fleet, none new).
- `Logic/Automa/SoloCreationTests.cs`: `TheAutomaPlacesNearestTheCentreSectorsMiddleOnBothMaps` and `TheAutomaPlaysTwoRoundsOnTheLostFleetMap` each create 20 Lost Fleet solo games **with the person's faction dealt at random**, and place the person's mines on `TerraformationUtils.GetRaceNativePlanetType(...)`: line 89, and `ScriptedPerson.SetupAction` line 94. That throws for a new faction.

**Server:**
- `Games/Views/ActivePlayerResolver.cs`:
  - about lines 391-404: `raceActionInfo`, `canUseRaceAction`, and the Gleens' guard `if (raceActionInfo?.Id == ActionType.GleensBoostRange) { ... SomePlanetMightBePaid(player, mapService, 0, range, 0) ... }`. The offer's description is `$"{player.RaceId} - {raceActionInfo.Name}"`;
  - about lines 476-520: the mandated `ColonizePlanet` ("should colonize a planet"), whose `PayablePlanetsToColonize` leaves out Gaia planets and asteroids when temporary steps are set;
  - `SomePlanetMightBePaid(player, mapService, extraSteps, extraRange, powerSpentFirst, ...)` (about line 729): a clone with `TempTerraformationSteps` raised by `extraSteps`;
  - `SelectRace` (about lines 576-598): `availableRaces` = `GameCatalog.Factions` minus every faction of a taken colour.
- `Games/Views/PlayerViews.cs`: `RaceActionSpace(player, game)` = `{ Kind = "race", Type = raceId, IsAvailable = !HasUsedRaceAction }` whenever `GetRaceActionInfo` is not null.
- `Games/ActionReader.cs` (about line 235): `case ActionType.GleensBoostRange: return new GleensBoostRangeAction();`.
- `Server.Test/NewFactionsTests.cs` (7a): the private `Create(fixture, keys, options, solo)` and the helpers `PlayerOf`, `FreeHexes`, `ClickableHexes`, `PlaceOn`, `Offered`, `State`, `View`, `ActivePlayer`, `Play`, `NameTheBaseTiles`. Its `ANewFactionIsNeverOffered` asserts 14 factions in the `SelectRace` offer. `BaseFactionsTests` (the Gleens' offer and guards; `Arrange`, to edit a stored game).
- No recording holds the Space Giants. `solo-darkanians-lost-fleet` holds the Darkanians (14 moves, no institute). No snapshot holds a non-empty `availableRaces`.

**Website:**
- `lib/dto/enums.ts` (`ActionType` ends with `GleensBoostRange`; `Race` with `SpaceGiants`).
- `lib/game-page/workflows/utils.ts` (about line 135): `case ActionType.UseRightAcademy: case ActionType.BescodsResearchProgress: case ActionType.GleensBoostRange: return new GenericActionWorkflow(action.type, player.raceId!);`.
- `lib/game-page/workflows/rounds-phase/generic-action.workflow.ts`, `getMessage`: one text per action; `default` throws.
- `lib/game-page/workflows/rounds-phase/upgrade-existing-structure.workflow.ts` (about line 174): drops the "Upgrade & Pass" command (`data === true`) when the target is a research lab or an academy; it holds `this._player`.
- `lib/game-page/game-board/ships/Ships.svelte`: `explorationActionTitles: Partial<Record<Race, string>>` (the Gleens' only), and the box `<div class="exploration-action" data-exploration-action={player.raceId} title=...>` drawn when `player.state.raceActionSpace && player.raceId !== Race.Bescods`.
- `lib/game-page/dialogs/RaceBoard.svelte`: `boardVersion = 'rework'`; `<img class="w-full" src={assetUrl(`Races/Boards_${boardVersion}/${getRaceBoard(race)}`)} ...>`. Used by `dialogs/select-race/SelectRaceDialog.svelte` and `dialogs/auction/AuctionDialog.svelte`. `SelectableRaceAvatar.svelte`: `aria-pressed={selected} aria-label={raceName}` (`getRaceName`: "Darkanians", "SpaceGiants").
- `lib/game-page/game-board/players/PlayerBoard.svelte` (module script): `boardLayouts`, `boardLayoutOf`, a local `const newFactions = new Set<Race>([...the four])`, `cutBoards`.
- `lib/utils/race-utils.ts`: `raceNames`, `raceColors`, `getRaceName`, `getRaceImage`, `getRaceBoard`.

**Robot:**
- `scripts/walk/solo.mjs`: `createByApi()` (about line 263: `factionSelectionMode: 0`, the setup sent whole); after creation it checks the dictated faction is the player's, then `checkFactions`; the dialog handler "Select a race" clicks the first `button[aria-pressed]` (about line 740); `WALK_PREFER=race-action`: `isRaceAction = (t) => /\+2 Range$/.test(t)` (about line 381), the choice (about line 791), `checkRaceActionMove(k)` (about line 666, the Gleens' own: `rangeBoost`, the exploration, a token on the tab Ships); `WALK_EXPECT_RACE_ACTION`.
- `scripts/walk/common.mjs`: `checkFactions` (the Gleens' `raceActionSpace` arm, about line 417; the new factions' numbers, about line 381), `checkStartingStructures`, `checkFactionsOnPage` (the Gleens' `[data-exploration-action="5"]` count on the tab Ships; a base game holds no `[data-exploration-action]`).
- The fixtures `scripts/fixtures/setups/lost-fleet-solo-space-giants.json` (`"factions":[18]`) and `lost-fleet-solo-darkanians.json` (`"factions":[15]`), both from `lost-fleet-solo-planets.json`.
- `.claude/skills/local-dev/SKILL.md`, "Recordings and the walk" (7a's fixtures and games R, S, T, about lines 375-405).

## Global Constraints

- **Enums are appended, never inserted.** Enums are stored and sent as numbers, and `Frontend/Web/src/lib/dto/enums.ts` mirrors them by order. This plan appends one member to `ActionType`: `SpaceGiantsBuildMine`, after `GleensBoostRange` (Task 1, mirrored in the same task). No other enum gets a member. `Race` keeps its members; two of them change their attribute (Task 5).
- **Nothing new is written for a base game, nor for a faction that does not need it.**
  - This plan adds no stored member and no view member. The Space Giants' action is stored as any action is (`[JsonDerivedType]`).
  - `Backend/Test/Engine.Test/DataAccess/StoredMembers.baseline.txt` is never edited.
- **A base game changes in nothing, and neither does a Lost Fleet game of base factions.**
  - These stay as they are: the costs, the offers and views, the upgrade to a research lab or an academy and its tile.
  - One error path changes on purpose (Task 2): an upgrade sent with `AndPass` when a tile follows was a thrown `System.Exception`. It becomes a clean refusal ("A technology tile comes with this upgrade: choose it before you end your turn."), so the Action route answers handled false where it failed before. The website never sends it. TURN-17's test (`Rules.Test/Turns/EndTurnWithTheActionTests.cs`, `AnUpgradeToAResearchLabCannotEndTheTurnBeforeItsTechTile`) keeps its fragment "technology tile", loses its stale comment ("a plain exception") and gains a `Clean` assertion. The report names it.
  - The rule tests of the earlier slices and parts, the base recordings and every Lost Fleet recording pass unchanged through every task. None is replaced or recorded again.
  - A test that fails is a defect of this plan's code, to be fixed there. Its assertion is changed only when it measured the very value this plan changes on purpose, and the report names it. This plan changes some of 7a's tests on purpose, all in Task 5: `CatalogTests.TheNewFactionsAreInNoDrawYet`, `RaceUtilsTests.ALostFleetDrawHoldsNoNewFaction` and `NewFactionsTests.ANewFactionIsNeverOffered`. It also changes the Engine.Test helpers that assume a home planet (Task 5) and TURN-17's test (Task 2).
- **Only the Darkanians and the Space Giants become pickable**, and only in Task 5. The Tinkeroids and the Moweyds stay in `LostFleetUnfinished`: in no draw, picker, auction or random faction. Before Task 5, no task adds a way in.
- **The two sides of the contract go together.** A task that touches an API route, a view model, an enum the website reads or a stored model follows the `api-contract` skill: both sides in that task's commit. The lists kept by hand that this plan extends:
  - the mirror of `ActionType` in `enums.ts`;
  - the `ActionReader` case;
  - `fromRoundsAction` in `workflows/utils.ts` and `getMessage` in `generic-action.workflow.ts`;
  - `explorationActionTitles` of `Ships.svelte`.
- **A move that is not allowed is refused the engine's usual way** (handled false, a message), never by an exception. `InitializeImpl` of a handler runs before `Validate`, and also when a rollback replays stored actions without validation: nothing added to one may throw.
- **The server offers an action that leaves a move owed only when that move can really follow** (slice 6). Otherwise the player soft-locks. The Space Giants' action is offered only when a mine could be paid with its 2 steps (Task 4). The engine refuses it without a mine left (Task 1).
- **The local database and the machine are shared.**
  - Never reset the database, never stop the Supabase stack, never kill a process this session did not start.
  - Ports 5080 and 3000 are left to the owner. Robot runs use this checkout's apps on ports 5090 and 3010 (the `local-dev` skill, "Recordings and the walk").
  - This plan adds no migration.
- **No robot run may hang the work** (owner, 2026-12-03).
  - **How a robot command starts.** Every robot command (`scripts/walk/walk.mjs`, `scripts/walk/solo.mjs`, `scripts/web-play.mjs`, `scripts/web-smoke.mjs`, and a throwaway Playwright script of this plan) is started as `<variables> timeout <limit> node <script>`. Start the script itself, not `pnpm walk`, `pnpm walk:full` or `pnpm walk:solo`, so that the kill reaches it. Start it as a background task (`run_in_background`) whose output goes to a file under the scratchpad, never as a foreground command.
  - **The limits.** `timeout 15m` for a walk of some steps; `timeout 45m` for a whole game (`WALK_FULL=1`). The walks stop themselves at 12 and 40 minutes: `WALK_TIMEOUT_MIN` is never raised.
  - **One walk at a time.**
  - **Retries.** A walk that fails or is stopped is run again at most twice (three runs in all; a whole game, two runs in all). Make at most one fix in between, and only in a script this plan changes. After that, report its proof as owed with the last 30 lines of `.walk/solo.log` or of its output, and go on to the task's next step.
  - **Waiting for the apps.** Waiting for the API or the website to answer is an until-loop with an end (3 minutes).
  - **Tests.** A `dotnet test` run is started with `timeout 30m` in front.
  - **Cleaning up.** When a task is over, stop what it started, and leave ports 5090 and 3010 free. A `chrome-headless-shell` process left behind is named in the report, not hunted.
  - **No foreground wait** (learned in slice 6, 2026-12-04). The agent that runs a walk never waits for it in the foreground: no `sleep`, no `wait`, no `tail -f`, no polling loop in a foreground command. Start each walk with `run_in_background` and wait for its completion notification before reading its output. In slice 6 an agent sat in a foreground wait mid-walk and stalled for 600 seconds.
- **Solo rule tests stay deterministic.** In a solo Lost Fleet rule test the Automa explores and covers ships on its own turns, and such tests were flaky in slices 4b and 4c. This plan's solo rule tests read the game after its setup, or after the first round's income. A test that plays turns beyond that uses the Hadsch Hallas as the Automa or an arranged deck. This plan's rule tests are 2-player games (`StartLostFleet`) unless a step says otherwise.
- **A task's own check is the commands its steps name.**
  - Tasks 1 to 5 change the engine or the server, so their check is the whole Rules, Engine and Server suites, each started with `timeout 30m` in front, with slice 6's filters: `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "Status!=KnownBug"`, `timeout 30m dotnet test ./Backend/Test/Engine.Test/ --filter "Category!=LocalSupabase"` (three classes of that trait use the shared Supabase stack) and `timeout 30m dotnet test ./Backend/Test/Server.Test/`. That is on purpose: these tasks touch the colonize and upgrade handlers every game plays, and the list of factions every draw reads. Only a full run shows a base rule test or a recording's replay that they disturb.
  - The `dev-flow` skill asks for the side's narrow command per task; the controller accepted the full runs knowingly, as in slices 5 to 7a.
  - Nobody runs the `local-ci` skill before the last task.
- **Every commit is made on `feat/lost-fleet-giants-darkanians`.** Its message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below; today it is `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`). Never pass `--no-gpg-sign` or `--no-verify`.
- **Rule tests and the checklist.**
  - The rows are 7a's, in the table `### New factions` of `Backend/Test/Rules.Test/CHECKLIST.md`: LF-FACTION-18 flips to `tested` in Task 1, 19 in Task 2, 17 in Task 3. No row is added. Their wording stays as 7a wrote it; a task may sharpen a row's wording only to match a call of this plan, and says so.
  - As checked on 2026-12-04, the three rows are `not-implemented`. If one is already `tested` when its task starts, stop and report it.
  - Expected values come from the rulebook (`LF p.N`, `RB p.N`) and the pictures (`LF art <path>`), never from the engine.
  - Tests go in `Backend/Test/Rules.Test/LostFleet/` with `[Trait("Rule", id)]`. A test that is not a rule carries `[Trait("Kind", "Other")]`.
  - Games come from `RuleGame.StartLostFleet` or `StartLostFleetSolo`, or `RuleGame.Create` with Lost Fleet options for a property over random games. Never call `BoardShape` on a Lost Fleet map. Never start a new faction on the introductory board of `StartWithoutRaces`: it has no asteroids or protoplanets.
- **Shell and code style.** Shell commands run from the repository root unless a step says otherwise. C# files use tabs. Comments say why, in plain English.
- **What the robot runs of slices 4e to 7a taught** (2026-12-04):
  - `walk.mjs` exits 1 at 06-round's live check 2 on every 2-player game, base and Lost Fleet alike, as on main: judge a 2-player game by its steps.
  - A whole 2-player game that ends then fails `13-refused.mjs` with "Local Supabase is not running", because `npx supabase status` cannot resolve its module on this machine: a game that printed `walk: ENDED` is what such a step proves.
  - A solo walk empties `.walk/` when it starts: take 2-player screenshots after the last solo walk.
  - `UPDATE_SNAPSHOTS=1` churns the line endings of every other recording's snapshots. Restore those with `git checkout -- <those files>` only after `git diff --ignore-cr-at-eol --stat` shows they changed only in line endings, and never touch a file of the new recordings.
  - `pnpm rules:coverage` on Windows compares backslash paths with the rows' forward slashes, so it lists every member as unlisted: compare member lists by hand, as 4e to 7a did.
  - **Two known bugs lie outside this part** (slice 5's whole-game runs, owner notified). An owed move can be soft-locked: the conversions offered beside an owed move can spend the Q.I.C. its range needed, and the move then has no hex and cannot be given up. And the owed mine of the T F Mars' terraforming action (space 2-3) can be unpayable.
  - A whole solo game may stall on either bug, and the walk's no-progress guard stops it (five refused or unchanged steps in a row). Such a stop is an environment-class stop, not this part's failure: the report quotes the log's last lines and names which of the two it was.
  - **The Space Giants' owed mine and the first known bug.** A stall where the conversions offered beside the owed mine spent the ore its third step on a protoplanet needed is known bug 1: an environment-class stop, reported with the conversion named. This part does not fix it. A stall on that mine for any other reason is this part's: a hex offered that the engine refuses, or the action offered with no payable hex before any conversion.

## The rules of this part (LF p.11, p.13; RB p.13; LF art Races/Exploration, Races/Boards_original)

**The special actions (LF p.11).** "The Space Giants and the Gleens each have a special action on their Exploration board that they can use once per round. You cannot combine this special action with another action. ... Space Giants: The Space Giants' special action allows you to perform a "Build a Mine" action with exactly 2 free terraforming steps, in order to make a planet habitable. You can, if you need to, pay extra ore to add the third terraforming step."

**The appendix (LF p.13).**
- "Space Giants. ... When terraforming a standard planet, you require 2 terraforming steps. You have (on the Exploration board) 1 "Build a Mine" action with 2 free terraforming steps. Making a Gaia planet habitable costs 2 Q.I.C.s." And: "Planetary Institute: Immediately take 1 Tech tile of your choice. The same rules apply as for the action "Upgrade Existing Structures". You may only perform this ability once."
- "Darkanians. ... Planetary Institute: The first time the Darkanians colonize a planet in a Space sector or Deep Space sector, they always gain 2 credits and 1 knowledge. Interspace tiles do not count as sectors."

**The tech tile of an upgrade (RB p.13).** Upgrading to a research lab or an academy takes a tech tile at once: a standard tile, with one step on its area's track, or an advanced tile when its three conditions hold. In The Lost Fleet a ship's tile may be taken in its place (LF p.10, slice 4f).

**What the numbers give** (the Space Giants' board: 2 steps for any standard planet; RB p.11: a step costs 3 ore at Terraformation level 0, 2 at level 2, 1 at level 3; a mine costs 1 ore and 2 credits; LF p.10: a protoplanet needs 3 steps, scores 6 VP, and asteroids need no steps but a Gaiaformer):

| Planet, with the special action | Steps needed | Paid in ore (level 0) | Mine | VP |
|---|---|---|---|---|
| Any standard planet | 2, both free | 0 | 1 ore, 2 credits | none from the action |
| A protoplanet | 3: 2 free, 1 paid | 3 | 1 ore, 2 credits | 6 (LF p.10) |
| Asteroids, a Gaia planet | none | refused (4d's call: no terraforming to make free) | | |

## Author's calls (the rulebook is silent). For the owner to confirm:

1. **The action's mine follows the rules of any mine.** That covers range, Q.I.C. for range, the mine's own cost, and the round's VP. Only the 2 steps are free. A third step is paid only on a protoplanet, since a standard planet needs 2 steps for the Space Giants.
2. **The owed mine cannot go on asteroids or a Gaia planet** (4d's call for every terraforming action, already enforced). They need no terraforming, so the free steps would be lost on them. The server leaves them out of the owed mine's hexes, as it does today.
3. **The action needs a mine left and a payable planet.** The engine refuses it without a mine left ("You have no mines left to build", the colonize handler's words). The server offers it only when a planet could be paid with 2 more steps. Once taken, the mine is owed: it cannot be given up, as the power action's.
4. **"Once" for the Space Giants' institute** is the institute itself: it is built once, and the tile comes with that upgrade. No flag is stored. The tile follows the rules of the tile after a research lab: a standard tile with its research step, an advanced tile when its conditions hold, or a ship's tile.
5. **An upgrade that ends the turn before its tile is refused cleanly** (Task 2), for the Space Giants' institute and for a research lab or an academy alike: "A technology tile comes with this upgrade: choose it before you end your turn." (TURN-17's test matches "technology tile".) The base game's behaviour is unchanged (the move was never allowed); only the error becomes a refusal. `Rules.Test/LATER.md`'s line about it is removed.
6. **The Darkanians' institute counts each sector once, from the moment it is built.** "The first time" is read per sector, as the board's two sector hexes show: the first colonization in each space sector or deep-space tile after the institute is built.
   - A sector they colonized before the institute pays nothing later (open question 9 of the notes; the author's reading).
   - The Lost Planet counts as colonizing a planet (LF p.15: "The Lost Planet counts as a colonized planet").
   - A Gaiaformer, a satellite or the Ivits' space station colonizes nothing.
7. **The picker shows the Darkanians' cut picture alone.** `RaceBoard.svelte` draws `Boards_original/Darkanians.webp` as it is. 7a's two-layer drawing puts the pair's track above it, and in a picker the pair's printed starting marks would mislead someone choosing a faction. The Space Giants' picture is whole.
8. **The one-per-colour rule in this part.** It holds on the draw side through `RandomizeRaces`' groups. Tested here: a Lost Fleet draw of 4 never holds two factions of a colour, and the pink and turquoise groups each give only their pickable member. On the picker side, after a player picks the Darkanians or the Space Giants, the offer holds no faction of that colour, and a second pick of the same faction is refused. The exclusion of a pair's other member is proven when that member becomes pickable (7c, 7d).
9. **The action's name** is "Mine with 2 free steps". The actions sheet shows "SpaceGiants - Mine with 2 free steps", the existing format (`$"{player.RaceId} - {Name}"`, as "Gleens - +2 Range"). The title on the Exploration board: "Special action, once a round: a mine with 2 free terraforming steps (a third paid in ore)".

## Open questions for the owner (a fallback is in the plan; see the notes file)
1. Open question 9 of the notes: do the Darkanians' sectors colonized before the institute pay later? Fallback: no (call 6).
2. Whether "the first time" is per sector (call 6) or once in the game. Fallback: per sector. The board's picture and the spec ("the first time they colonize in each space or deep-space sector") agree with it.
3. Whether the Space Giants' owed mine may go on asteroids or a Gaia planet, with the free steps lost. Fallback: no, as for every terraforming action (call 2).

Not in this part: the Moweyds and the Tinkeroids (7c, 7d); the robot building either institute (7d); 3 and 4 seats (slice 9).

## Review Focus

1. **Nothing changes for the base factions.** The same costs, offers, views and upgrade tile. The only base change is the `AndPass` refusal (Task 2). Every recording passes unchanged in every task.
2. **The Space Giants' action cannot soft-lock.** It is offered only when a mine could be paid. It is refused without a mine left. Its owed mine is offered on exactly the hexes the engine accepts: no asteroids, no Gaia planet, the third step paid on a protoplanet. Tests in Tasks 1 and 4.
3. **The numbers come from the rulebook:** 0 ore for the steps on a standard planet, 3 ore on a protoplanet at level 0, 6 VP, 2 credits and 1 knowledge. Tests in Tasks 1 and 3.
4. **The institutes.** The tile comes with the Space Giants' institute and with no other faction's. The Darkanians' gain comes once per sector, in space and deep-space sectors only, from the institute on, through both colonizing handlers. Tests in Tasks 2 and 3.
5. **Pickable, and only these two.** The draws, the picker offer, the auction and the solo random faction now reach the Darkanians and the Space Giants, never the Tinkeroids or the Moweyds. One faction per colour holds. Every random game that may now deal a new faction still creates and plays: the Engine.Test solo helpers are fixed. Tests in Task 5; the robot in Task 7.

---

### Task 1: The Space Giants' special action in the engine

**Commit rule:** commit on `feat/lost-fleet-giants-darkanians` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

Follow the `api-contract` skill: both sides of the contract in this task's commit.

**Files:**
- Modify: `Backend/Libraries/Engine/Enums/ActionType.cs`, `Model/Actions/PlayerAction.cs`, `Logic/LostFleet/NewFactions.cs`
- Create: `Backend/Libraries/Engine/Model/Actions/SpaceGiantsBuildMineAction.cs`, `Logic/ActionHandlers/Rounds/SpaceGiantsBuildMineActionHandler.cs`
- Modify: `Frontend/Web/src/lib/dto/enums.ts`
- Modify: `Backend/Test/Rules.Test/CHECKLIST.md`; Create: `Backend/Test/Rules.Test/LostFleet/SpaceGiantsSpecialActionTests.cs`

**Interfaces:**
- Consumes: `TempTerraformationStepsGain`, `PassTurnToPlayerEffect(playerId, ActionType)`, `SpecialActionUsedEffect(null, SpecialActionType.RaceAction)` (as `GleensBoostRangeActionHandler` and `PowerActionHandler` use them); `ColonizePlanetActionHandler` unchanged; `NewFactionPlayTests.ColonizableFrom`.
- Produces:

```csharp
// Enums/ActionType.cs: appended after GleensBoostRange
		[AvailableInPhase(GamePhase.Rounds)]
		[RaceAction(Race.SpaceGiants)]
		[Description("use the Space Giants' special action")]
		SpaceGiantsBuildMine

// Logic/LostFleet/NewFactions.cs
		/// <summary>The free terraforming steps of the Space Giants' special action (LF p.11; LF art Races/Exploration/SpaceGiants.webp).</summary>
		public const int SpaceGiantsFreeSteps = 2;

// Model/Actions/SpaceGiantsBuildMineAction.cs
	/// <summary>The special action of the Space Giants' Exploration board (LF p.11): a mine with 2 free terraforming steps.</summary>
	public class SpaceGiantsBuildMineAction : PlayerAction
	{
		public override ActionType Type => ActionType.SpaceGiantsBuildMine;
		public override string ToString() => "uses the special action of the Exploration board: a mine with 2 free terraforming steps";
	}
```

  - `PlayerAction.cs`: `[JsonDerivedType(typeof(SpaceGiantsBuildMineAction), nameof(SpaceGiantsBuildMineAction))]`, after the Gleens' line.
  - **The handler**, `SpaceGiantsBuildMineActionHandler : ActionHandlerBase<SpaceGiantsBuildMineAction>`, with a summary in the Gleens' handler's style:
    - `HandleImpl`: `new SpecialActionUsedEffect(null, SpecialActionType.RaceAction)`, `new TempTerraformationStepsGain(NewFactions.SpaceGiantsFreeSteps)`, `new PassTurnToPlayerEffect(Player.Id, ActionType.ColonizePlanet)`.
    - `Validate`: `Player.Actions.HasUsedRaceAction` → "You have already used your special action in this round". No mine left → "You have no mines left to build", by `BuildingUtils.HasSpareBuildingsOfType(BuildingType.Mine, Player)`, the test `ColonizePlanetActionHandler.HasMinesAvailable` and `ShipActionHandler` already use. Another faction is refused by `GameManager` through `[RaceAction]`, a second action of the turn by its turn check. Say both in the summary, as the Gleens' handler does.
    - No `BaseFactionChanges.HoldIn` check: the Space Giants exist only in a Lost Fleet game (the dictated setup and, from Task 5, the catalog).
    - `InitializeImpl`, if any, reads nothing that can be missing.
  - **Website, `enums.ts`:** `SpaceGiantsBuildMine,` appended after `GleensBoostRange` in `ActionType`. The workflow that sends it comes in Task 4.

- [ ] **Step 1: Write the failing tests** in `SpaceGiantsSpecialActionTests`. The game is `RuleGame.StartLostFleet(Race.SpaceGiants, Race.Terrans).SkipSetupWithDefaults()`: round 1, the Space Giants first, their mine on `I4-0`. Terraformation is at level 0 (3 ore a step). `Special` is `new SpaceGiantsBuildMineAction()`. Give the resources a test needs with `Edit`, and state them in a comment.
  - **Moves.** A mine is `RaceSteps.MineOn(hexId)` (a `ColonizePlanetAction`), never `RaceSteps.Mine(hexId)`, which is the setup's `PlaceInitialStructureAction`.
  - `[Trait("Rule", "LF-FACTION-18")] AStandardPlanetTakesNoOre`: with 10 ore and 10 credits, `Special` then `MineOn("5outlined-0")` (Ice, beside `I4-0`). The Space Giants pay 1 ore and 2 credits (LF p.11, p.13: 2 steps needed, 2 free). Their mine stands on `5outlined-0`, `TempTerraformationSteps` is null again, and their points are unchanged (round 1's tile scores trading stations). In the same test, a second game without `Special`: the same mine costs 7 ore (2 steps × 3, plus 1), the 7a cost, so the action saved exactly 6 ore.
  - `[Trait("Rule", "LF-FACTION-18")] AProtoplanetPaysTheThirdStepInOre`: target `ColonizableFrom(g, Race.SpaceGiants, PlanetType.Protoplanet)`.
    - With 4 ore and 10 credits: `Special` then the mine. It costs 4 ore (1 step × 3, plus 1) and 2 credits, and gains 6 VP (LF p.10).
    - In a second game with 3 ore: `Special` is accepted, the mine is refused cleanly, and `PossibleActions` is still `[ColonizePlanet]`. It is the cost check's refusal: match a fragment of the message `ColonizationUtils.CanPayColonizationCost` gives (read it).
  - `[Trait("Rule", "LF-FACTION-18")] NotOnAsteroidsNorAGaiaPlanet`:
    - after `Special`, a mine on asteroids (`ColonizableFrom(g, Race.SpaceGiants, PlanetType.Asteroids)`, with a Gaiaformer available) is refused with "Asteroids take no terraforming";
    - in a second game, a Gaia planet (`ColonizableFrom(..., PlanetType.Gaia)`, with 2 Q.I.C.) is refused with "A Gaia planet takes no terraforming".
  - `[Trait("Rule", "LF-FACTION-18")] OnceARound`: after `Special` and its mine, in the Space Giants' next turn of the same round (the Terrans pass or take a booster's action in between; use `RuleSteps.PassUntilTurnOf` or play a Terrans' pass), `Special` is refused with "already used". After both pass and round 2 starts, it is accepted again.
  - `[Trait("Rule", "LF-FACTION-18")] NothingElseUntilItsMineIsBuilt`: after `Special`, a research step and a pass are refused with "build the mine" (`GameManager`'s "Your action is not over: you must build the mine ...").
  - `[Trait("Rule", "LF-FACTION-18")] NotAddedToAnotherAction`, the shape of `GleensSpecialActionTests.NotAddedToAnotherAction`. The Space Giants hold the booster `RoundBoosterType.TerraformActionGainCredits` (its action is 1 terraforming step and owes a mine; give it with `SkipSetup(startingHexIds, boosters)` naming it for them, or the shortcut the Gleens' `WithTheRangeBooster` uses):
    - after the booster's action (`new UseRoundBoosterAction()`), `Special` is refused cleanly with "Your action is not over";
    - after `Special`, the booster's action is refused cleanly, and `TempTerraformationSteps` is still 2;
    - after a mine built by the usual action, `Special` is refused cleanly with "already taken".
  - `[Trait("Rule", "LF-FACTION-18")] TheFreeStepsScoreAsSteps` (author's call 1: the free steps are terraforming steps): the Space Giants hold `AdvancedTechnologyTileType.Passive2PointsPerTerraformingStep` (`TechSteps.GiveAdvancedTile`; "Terraforming step -> 2VP"). With `Special`, a mine on `5outlined-0` gains 4 VP (2 steps × 2). In a second game, a mine on the protoplanet of `AProtoplanetPaysTheThirdStepInOre` gains 12 VP (3 steps × 2, plus 6 for the protoplanet, LF p.10). `PointUtils.GetPointsForTerraformingSteps` counts the free steps ("Free steps included", in `ColonizePlanetActionHandler`). The round tile `PointsPerTerraformingStep2` scores them the same way; this test does not need it.
  - `[Trait("Kind", "Other")] RefusedWithoutAMineLeftAndToAnotherFaction`:
    - with all 8 mines built (`Edit` the count of deployed mines as `PlaceBuilding` keeps it, or place them), `Special` is refused with "no mines left";
    - in a separate game, `RuleGame.StartLostFleet(Race.Terrans, Race.Xenos).SkipSetupWithDefaults()` (the Terrans active first), the Terrans sending `Special` are refused with "reserved".
  - `[Trait("Kind", "Other")] ARollbackReplaysTheSpecialAction`, as `GleensSpecialActionTests.ARollbackReplaysTheSpecialAction`. A rollback replays the stored moves from the game's start without validation, and nothing `Edit` arranged is in that start. So this test uses no `Edit`: the Space Giants' starting resources pay `Special` and `MineOn("5outlined-0")` (1 ore, 2 credits). After the mine, `PassTurnAction`, and the Terrans' pass, `GameAtAction(<the mine's action id>)` shows: `TempTerraformationSteps` null, the race action used, the mine on `5outlined-0`, and the starting ore minus 1.
  - Run `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "FullyQualifiedName~SpaceGiantsSpecialActionTests"`: they fail to compile.
- [ ] **Step 2: Implement** the engine part, and mirror the enum.
- [ ] **Step 3:** The new tests pass. Flip LF-FACTION-18 to `tested`. `cd Frontend/Web && pnpm check && pnpm build`: 0 errors.
- [ ] **Step 4: Run the suites.** `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "Status!=KnownBug"`, `timeout 30m dotnet test ./Backend/Test/Engine.Test/ --filter "Category!=LocalSupabase"` and `timeout 30m dotnet test ./Backend/Test/Server.Test/`: every case the filters select passes. The filters leave out the known-bug rule tests, which CI skips too, and the three `Engine.Test` classes of trait `Category=LocalSupabase`, which use the shared local stack. A guard test over `ActionType` (for example, every member has `[AvailableInPhase]`, or every action has an `ActionReader` case) may fail here. If it names the new member's missing `ActionReader` case, add the case now (Task 4 lists it), and say so in the report.
- [ ] **Step 5: Commit.**

```bash
git add Backend/Libraries/Engine Backend/Test Frontend/Web/src
git commit -m "feat: the Space Giants' special action, a mine with 2 free terraforming steps" -m "<co-author line>"
```

---

### Task 2: The Space Giants' institute gives a tech tile at once

**Commit rule:** commit on `feat/lost-fleet-giants-darkanians` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

Follow the `api-contract` skill: both sides of the contract in this task's commit. The Action route's answer to an upgrade sent with `AndPass` before its tile changes from a failure (the thrown exception) to handled false with a message; the website's upgrade workflow, which must never send it, changes in the same commit.

**Files:**
- Modify: `Backend/Libraries/Engine/Logic/LostFleet/NewFactions.cs`, `Logic/ActionHandlers/Rounds/UpgradeExistingStructureActionHandler.cs`
- Modify: `Frontend/Web/src/lib/game-page/workflows/rounds-phase/upgrade-existing-structure.workflow.ts`
- Modify: `Backend/Test/Rules.Test/CHECKLIST.md`, `Backend/Test/Rules.Test/LATER.md` (line 31), `Backend/Test/Rules.Test/Turns/EndTurnWithTheActionTests.cs` (TURN-17's test, about lines 104-114); Create: `Backend/Test/Rules.Test/LostFleet/SpaceGiantsInstituteTests.cs`

**Interfaces:**
- Consumes: `ChooseTechnologyTileDecision` and its handler, unchanged; `TechSteps.Standard`, `Advanced`, `PutOnBoard`, `Covered`; `RuleSteps.UpgradeTo`, `ChooseTileBelow`, `ResearchLevel`.
- Produces:

```csharp
// Logic/LostFleet/NewFactions.cs
		/// <summary>
		/// Whether building this faction's planetary institute takes a tech tile at once, as an upgrade to a research lab does:
		/// the Space Giants' (LF p.13). It is built once, so the tile comes once.
		/// </summary>
		public static bool InstituteGivesATechTile(Race race) => race == Race.SpaceGiants;
```

  - **`UpgradeExistingStructureActionHandler`:**
    - `shouldTakeTechnologyTile` becomes a private method `TakesATechTile(action)`: a research lab, either academy, or `action.TargetBuildingType == BuildingType.PlanetaryInstitute && NewFactions.InstituteGivesATechTile(Player.RaceId.Value)`.
    - `HandleImpl` reads it. The `AndPass` branch loses its throw and its dead inner `if`/`else`: with `AndPass` it ends the turn as today, otherwise it adds `ChooseTechnologyTileDecision` or `PerformConversionOrPassTurnDecision` as today.
    - `Validate`, last: `if (action.AndPass && TakesATechTile(action)) return (false, "A technology tile comes with this upgrade: choose it before you end your turn.");`. The words "technology tile" are what TURN-17's test matches.
  - **Website, `upgrade-existing-structure.workflow.ts`:** the filter that drops "Upgrade & Pass" also drops it when the target is `BuildingType.PlanetaryInstitute` and `this._player.raceId === Race.SpaceGiants`. Write one local `takesATechTile` there with a comment pointing to `NewFactions.InstituteGivesATechTile`, the engine's one place.

- [ ] **Step 1: Write the failing tests** in `SpaceGiantsInstituteTests`. The game is `StartLostFleet(Race.SpaceGiants, Race.Terrans).SkipSetupWithDefaults()`. The institute's upgrade is arranged as in `TechSteps.ReadyForATileAfterAnUpgrade`: `PlaceBuilding(Race.SpaceGiants, "I4-0", BuildingType.TradingStation)` (their starting mine becomes a trading station), 6 credits and 4 ore given (the board's institute cost), then `UpgradeTo("I4-0", BuildingType.PlanetaryInstitute)`. Then loop: accept the power offers while the active player's decision is `ChargePowerDecision`.
  - `[Trait("Rule", "LF-FACTION-19")] TheInstituteTakesATileAtOnce`:
    - after the upgrade, the Space Giants' decision is `PendingDecisionType.ChooseTechnologyTile`;
    - they choose `Standard(ChooseTileBelow(g, Race.SpaceGiants, ResearchTrackType.Economy))`. They own that tile, their Economy level went from 0 to 1 (RB p.13), and the decision is gone.
  - `[Trait("Rule", "LF-FACTION-19")] AnAdvancedTileByTheSameRules`: the three conditions are set by shortcuts as `TechSteps.ReadyForAdvancedTile` sets them (the tile on the board by `PutOnBoard`, their level 4 in its area, a federation token green side up, the standard tile `Covered` given). After the institute they take `Advanced(tile)`; they own it, and `Covered` is covered.
  - `[Trait("Rule", "LF-FACTION-19")] NoOtherInstituteTakesATile`: a theory over `Race.Darkanians` (a new faction; its starting asteroid `I2-0`) and `Race.Terrans` (a base faction; their starting mine). The same upgrade leaves `PerformConversionOrPassTurnDecision`, not a tile.
  - `[Trait("Rule", "LF-FACTION-19")] TheInstituteCannotEndTheTurnBeforeItsTile`: the Space Giants' institute with `AndPass = true` is refused with "technology tile", and `refusal.Clean` is true.
  - **TURN-17's test**, `EndTurnWithTheActionTests.AnUpgradeToAResearchLabCannotEndTheTurnBeforeItsTechTile`: keep its play and its fragment "technology tile". Replace the comment's last sentence ("The engine refuses it with a plain exception (LATER.md)") with "The engine refuses it cleanly", and add `g.Expect("refused without an exception", true, refusal.Clean);` on the `Refusal` it returns. Before this task the refusal was not clean, so the new assertion fails first.
  - Run `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "FullyQualifiedName~SpaceGiantsInstituteTests|FullyQualifiedName~EndTurnWithTheActionTests"`: the new tests fail.
- [ ] **Step 2: Implement** the engine part and the website's filter. Remove `LATER.md`'s line about the thrown `Exception` (line 31 when this plan was written).
- [ ] **Step 3:** The new tests pass. Flip LF-FACTION-19 to `tested`. `cd Frontend/Web && pnpm check && pnpm build`: 0 errors.
- [ ] **Step 4: Run the suites**, the three commands of Task 1's Step 4: every case passes.
- [ ] **Step 5: Commit.**

```bash
git add Backend/Libraries/Engine Backend/Test Frontend/Web/src
git commit -m "feat: the Space Giants' institute takes a tech tile at once; an upgrade cannot end the turn before its tile" -m "<co-author line>"
```

---

### Task 3: The Darkanians' institute pays the first colonization in each sector

**Commit rule:** commit on `feat/lost-fleet-giants-darkanians` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

**Files:**
- Modify: `Backend/Libraries/Engine/Logic/LostFleet/NewFactions.cs`, `Logic/ActionHandlers/Rounds/ColonizePlanetActionHandler.cs`, `Logic/ActionHandlers/Rounds/PlaceLostPlanetActionHandler.cs`
- Modify: `Backend/Test/Rules.Test/CHECKLIST.md`; Create: `Backend/Test/Rules.Test/LostFleet/DarkaniansInstituteTests.cs`

**Interfaces:**
- Consumes: `LostFleetRules.IsANewSectorFor(game, player, sectorId)`, unchanged (read before the mine is on the board: `HandleImpl` returns effects that apply after it); the `ResourcesGain` effect of the Geodens' block.
- Produces:

```csharp
// Logic/LostFleet/NewFactions.cs
		/// <summary>
		/// The Darkanians' institute (LF p.13; LF art Races/Boards_original/Darkanians.webp): 2 credits and 1 knowledge for
		/// their first colonization in a space sector or a deep space tile, once the institute is built; an interspace tile is no
		/// sector. Null for anyone else, without the institute, or in a sector already colonized (before the institute too: the
		/// author's reading of "the first time"). Read before the planet is colonized.
		/// </summary>
		public static Effect DarkaniansInstituteGain(GaiaProjectGame game, PlayerInGame player, string sectorId);
```

  - It returns `new ResourcesGain(new Resources { Credits = 2, Knowledge = 1 }, "Planetary Institute")` when `player.RaceId == Race.Darkanians && player.State.Buildings.PlanetaryInstitute && LostFleetRules.IsANewSectorFor(game, player, sectorId)`, else null. Use the effect type the Geodens' block uses, and the return type that fits it.
  - **`ColonizePlanetActionHandler.HandleImpl`:** beside the Geodens' block, `var darkanians = NewFactions.DarkaniansInstituteGain(game, Player, _targetHex.SectorId); if (darkanians != null) effects.Add(darkanians);`. Leave the Lantids' mine beside another player's out (`!_isLantidsParasiteMine`). Only the Lantids make one, but the guard keeps the call's meaning plain.
  - **`PlaceLostPlanetActionHandler.HandleImpl`:** the same call, beside its Geodens' block.

- [ ] **Step 1: Write the failing tests** in `DarkaniansInstituteTests`. The game is `StartLostFleet(Race.Darkanians, Race.Terrans).SkipSetupWithDefaults()`: the Darkanians first, their starting mine on the asteroids `I2-0`, an interspace tile. The institute is put by `PlaceBuilding(Race.Darkanians, "I2-0", BuildingType.PlanetaryInstitute)`. It replaces their own mine on an interspace tile, so no sector is marked: say so in a comment. Give 20 ore and 20 credits, and read the ore, credits and knowledge before and after each mine. Each mine is reached from a structure the test puts:
  - **Expected values from the rulebook,** never from a second game's engine cost. A mine on a standard planet costs the Darkanians 1 terraforming step (LF p.13) at 3 ore (Terraformation level 0, RB p.11), plus the mine's 1 ore and 2 credits: 4 ore and 2 credits. A protoplanet costs 3 steps (LF p.10): 3 × 3 + 1 = 10 ore, 2 credits, and gains 6 VP. With the gain, the credits change by −2 + 2 = 0 and the knowledge by +1.
  - **Turns between mines.** After each mine the Darkanians end their turn (`new PassTurnAction()`). The Terrans' power offers are answered (`new ChargePowerAction { Accepted = true }`, while the active player's decision is `ChargePowerDecision`), and `RuleSteps.PassUntilTurnOf(g, Race.Darkanians)` brings the turn back (the Terrans pass the round with `Pass(FreeBooster(g))` when it is theirs).
  - **Choosing the hexes.** Write a private helper `(string From, string Target) BesideInAnotherTile(RuleGame g, TileKind kind)`: a free planet `Target` of a standard type on a tile of `kind`, and a free planet `From` at distance 1 (`MapService.Distance`) on another tile, preferring an interspace tile. The board only chooses the hexes, and no expected value is read from it, as `ColonizableFrom` does. The test puts the Darkanians' mine on `From` (`PlaceBuilding`). That marks `From`'s sector only, and only when it is a space sector. When the helper finds no pair, the board changed: fail with the reason.
  - `[Trait("Rule", "LF-FACTION-17")] TheFirstMineInASpaceSectorPays`: a mine on `Target` (a space sector) gains 2 credits and 1 knowledge (LF p.13) on top of paying its cost: ore −4, credits unchanged, knowledge +1.
  - `[Trait("Rule", "LF-FACTION-17")] TheSameSectorPaysOnce`: after that mine, a second mine in the same sector, on a free planet at distance 1 of `Target`, gains nothing. When the board has no such planet, choose another pair whose sector has two free planets side by side.
  - `[Trait("Rule", "LF-FACTION-17")] ASectorColonizedBeforeTheInstitutePaysNothing`: the author's reading (call 6). The Darkanians have a mine in the sector of `Target` before the institute (`PlaceBuilding` on another planet of that sector, before the institute is put). Then the mine on `Target` gains nothing.
  - `[Trait("Rule", "LF-FACTION-17")] ADeepSpaceTilePaysAndInterspaceDoesNot`:
    - a mine on a planet of a deep-space tile (`11a-0`, a protoplanet: 10 ore, 2 credits, 6 VP, as above; or the helper with `TileKind.DeepSpace`) gains 2 credits and 1 knowledge;
    - a mine on the interspace protoplanet `I4-0`, reached from `5outlined-0`, gains nothing (LF p.13: "Interspace tiles do not count as sectors").
  - `[Trait("Rule", "LF-FACTION-17")] TheLostPlanetPays`: with the institute, the Lost Planet placed on `12b-0` (empty space on deep-space tile 12) gains 2 credits and 1 knowledge, beside what the Lost Planet itself gives. `ResearchSteps.StepTo` plays the Terrans only, so write the Darkanians' steps out:
    - `RuleSteps.ResearchTo(g, Race.Darkanians, ResearchTrackType.Navigation, 1, 4)` (they start at level 1; each step is played, the Terrans passing);
    - an `Edit` giving them a federation token green side up (`FederationToken.FromBonus(FederationTokenType.Credits)`, as `ResearchSteps.StepTo` gives it) and 4 knowledge;
    - in their turn (`PassUntilTurnOf`), `new ResearchTechnologyAction { TrackId = ResearchTrackType.Navigation }`, which asks for the Lost Planet;
    - `new PlaceLostPlanetAction { HexId = "12b-0" }`.
    - Level 5 gives range 4. First assert `MapService.Distance(I2-0, 12b-0) <= 4` (the hexes of `g.Hex(...)`). If it fails, put a Darkanians' mine (`PlaceBuilding`) on an interspace planet nearer `12b-0` and say so in a comment.
    - The institute stays on `I2-0`. The research spends knowledge, so read the credits and knowledge to compare just before `PlaceLostPlanetAction`, not at the start.
  - `[Trait("Kind", "Other")] NothingWithoutTheInstituteOrForAnotherFaction`:
    - the Darkanians without the institute gain nothing on a new space sector;
    - the Terrans with their institute (`PlaceBuilding` on their starting mine) gain nothing there.
  - Run `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "FullyQualifiedName~DarkaniansInstituteTests"`: they fail.
- [ ] **Step 2: Implement.**
- [ ] **Step 3:** The new tests pass. Flip LF-FACTION-17 to `tested`.
- [ ] **Step 4: Run the suites**, the three commands of Task 1's Step 4: every case passes. The recording `solo-darkanians-lost-fleet` builds no institute and must replay unchanged.
- [ ] **Step 5: Commit.**

```bash
git add Backend/Libraries/Engine Backend/Test
git commit -m "feat: the Darkanians' institute pays 2 credits and 1 knowledge for the first colonization in each sector" -m "<co-author line>"
```

---

### Task 4: The server and the page offer the Space Giants' action

**Commit rule:** commit on `feat/lost-fleet-giants-darkanians` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

Follow the `api-contract` skill: both sides of the contract in this task's commit.

**Files:**
- Modify: `Backend/Libraries/Engine/Logic/Utils/RaceUtils.cs` (`GetRaceActionInfo`), `Backend/Server/Games/Views/ActivePlayerResolver.cs`, `Backend/Server/Games/ActionReader.cs`
- Modify: `Frontend/Web/src/lib/game-page/workflows/utils.ts`, `src/lib/game-page/workflows/rounds-phase/generic-action.workflow.ts`, `src/lib/game-page/game-board/ships/Ships.svelte`
- Modify: `Backend/Test/Server.Test/NewFactionsTests.cs`

**Interfaces:**
- Consumes: Task 1's action and `NewFactions.SpaceGiantsFreeSteps`; Task 2's tile; Task 3's gain; `SomePlanetMightBePaid`; 7a's `NewFactionsTests` helpers; `lost-fleet-solo-space-giants.json` and `lost-fleet-solo-darkanians.json`.
- Produces:
  - **`RaceUtils.GetRaceActionInfo`:** `Race.SpaceGiants => new ActionInfo { Id = ActionType.SpaceGiantsBuildMine, Name = "Mine with 2 free steps" },`. With it, `PlayerViews.RaceActionSpace` gives the Space Giants `{ kind: "race", type: 18, isAvailable }` with no change there.
  - **`ActivePlayerResolver`**, after the Gleens' guard, with a comment in its style:

```csharp
				// The Space Giants' action leaves a mine owed with 2 free steps (LF p.11): it is offered only when such a mine could
				// be paid, as the owed mine's own hexes count it (no asteroids, no Gaia planet), else the player would be soft-locked
				if (raceActionInfo?.Id == ActionType.SpaceGiantsBuildMine)
				{
					canUseRaceAction = canUseRaceAction && hasAvailableMines
						&& SomePlanetMightBePaid(player, mapService, NewFactions.SpaceGiantsFreeSteps, 0, 0);
				}
```

  - **`ActionReader`:** `case ActionType.SpaceGiantsBuildMine: { return new SpaceGiantsBuildMineAction(); }`, after the Gleens' case.
  - **Website, `utils.ts`:** `case ActionType.SpaceGiantsBuildMine:` joins the `GenericActionWorkflow` cases.
  - **Website, `generic-action.workflow.ts` `getMessage`:** `case ActionType.SpaceGiantsBuildMine: return 'Use the special action of your Exploration board: a mine with 2 free terraforming steps (a third paid in ore)?';`.
  - **Website, `Ships.svelte`:** `explorationActionTitles` gains `[Race.SpaceGiants]: 'Special action, once a round: a mine with 2 free terraforming steps (a third paid in ore)'`. The box is drawn already for any `raceActionSpace` but the Bescods'. The picture's octagon lies where the Gleens' does (the header's measure), so the box's CSS does not change.

- [ ] **Step 0: Check the recordings first.** `timeout 30m dotnet test ./Backend/Test/Server.Test/` passes before any change. Confirm that no recording holds the Space Giants: grep the decompressed `Recordings/*.jsonl.gz` for `raceId":18` and `RaceId\":18`, expecting none. The new `raceActionSpace` then appears in no recorded view.
- [ ] **Step 1: Write the failing tests** in `NewFactionsTests`. The games come from the fixtures with `Create(fixture, keys, options, solo: true)` and `"automa":{"faction":11,"difficulty":1}`, as 7a's `TheDarkaniansPlaceAfterTheAutomaInASoloGame` does. Play the setup through the routes: the person's mine on `I4-0` for the Space Giants and `I2-0` for the Darkanians, then a booster.
  - `TheSpaceGiantsActionIsOfferedShownAndPlayed`:
    - in round 1, the person's `raceActionSpace` is `{ kind: "race", type: 18, isAvailable: true }`;
    - the actions offered hold one of type `SpaceGiantsBuildMine` with the description "SpaceGiants - Mine with 2 free steps";
    - the action posted as `{"Type": <its number>}` is handled;
    - then the only action offered is "should colonize a planet". Its clickable hexes are exactly the free planets of the stored map that `ColonizePlanetAction` with those steps accepts: post each one in a fresh copy of the game (or check the set against the engine through `ColonizationUtils` as `PayableColonizationTests` does), and none is asteroids or a Gaia planet;
    - one is played. Then `raceActionSpace.isAvailable` is false and `tempTerraformingSteps` is absent or 0.
  - **Arranging what the player can pay.** `SomePlanetMightBePaid` counts what conversions could bring in (power, Q.I.C., knowledge). Arrange "nothing to pay with" exactly as `BaseFactionsTests.TheGleensActionIsNotOfferedWhenNoMineCouldBePaid` does, through `Arrange` (copy it into `NewFactionsTests` if it is private there): `(Qic, Ores, Credits, Knowledge) = (0, 0, 0, 0)` and every power token in area I (`(Bowl1, Bowl2, Bowl3) = (6, 0, 0)` or the player's token count), then give back only what a test names.
  - `TheActionIsNotOfferedWhenNoMineCouldFollow`: arranged as above. `availableActions` is not empty, the action is not among them, and `raceActionSpace.isAvailable` is still true, as the Gleens' is under the same guard. A second arrangement: the starting resources kept, all 8 mines counted as built; the action is not offered.
  - `NotOfferedWhenOnlyAsteroidsOrAGaiaPlanetAreInReach`: the stored map edited so that every free planet in the Space Giants' reach (distance up to their range, with no Q.I.C.) is taken (an Automa mine on it) except one asteroid hex and one Gaia planet (turn a free planet in reach into `PlanetType.Gaia` if none is). With 10 ore, 10 credits, no Q.I.C., no knowledge and every token in area I (so no Q.I.C. can widen the reach), the action is not offered (the owed mine would have no hex), and `raceActionSpace.isAvailable` is still true. A Gaiaformer is available, so the plain mine on asteroids is still offered.
  - `OfferedForAProtoplanetOnlyWhenItsThirdStepIsPaid`: the stored map edited so that the only free planet in reach is a protoplanet (taken planets as above; turn one free planet in reach into `PlanetType.Protoplanet` if none is). Nothing convertible (as above), 2 credits.
    - With 3 ore, the action is not offered: 1 step × 3 ore + the mine's 1 = 4 (LF p.11, RB p.11).
    - With 4 ore, it is offered. Posted, the owed move's clickable hexes are exactly that protoplanet.
  - `TheSpaceGiantsInstituteTileThroughTheRoutes`: the stored game edited to give the Space Giants a trading station on `I4-0` and the institute's cost.
    - First, the upgrade posted with `AndPass: true` answers handled false with "technology tile", and the stored game is unchanged. Use a `Play(on, action, handled)` variant that asserts `handled`, as `BaseFactionsTests` has (about line 477); add it to `NewFactionsTests` if its `Play` only expects success.
    - Then the upgrade posted without `AndPass` leaves a pending `ChooseTechnologyTile` decision with clickable standard tiles, and one tile posted is handled.
  - `TheDarkaniansInstituteGainThroughTheRoutes`: the stored game edited to give the Darkanians their institute on `I2-0`. A mine posted on a planet of a space sector they have not colonized (read from the stored map, as Task 3's helper chooses) raises their credits by 2 and knowledge by 1 beyond the mine's cost.
  - `TheGleensKeepTheirOwnSpace` (`[Trait("Kind", "Other")]`): in `BaseFactionsTests`' Gleens game, the Gleens' `raceActionSpace` and offer are unchanged. If `BaseFactionsTests` already proves exactly this, reuse it and skip the test.
  - Run `timeout 30m dotnet test ./Backend/Test/Server.Test/ --filter "FullyQualifiedName~NewFactionsTests"`: they fail.
- [ ] **Step 2: Implement both sides.** `cd Frontend/Web && pnpm check && pnpm build`: 0 errors.
- [ ] **Step 3: Read the two sides of the contract next to each other** (the `api-contract` skill): the `ActionType` member's number on both sides, the `ActionReader` case, and the `GenericActionWorkflow` case that sends it.
- [ ] **Step 4: Run the suites**, the three commands of Task 1's Step 4: every case passes, every recording unchanged.
- [ ] **Step 5: Commit.**

```bash
git add Backend Frontend/Web/src
git commit -m "feat: the server and the page offer the Space Giants' action on their Exploration board" -m "<co-author line>"
```

---

### Task 5: The Darkanians and the Space Giants join the game's factions, and the pickers draw their boards

**Commit rule:** commit on `feat/lost-fleet-giants-darkanians` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

Follow the `api-contract` skill: both sides of the contract in this task's commit. The `SelectRace` offer and the auction's races, both views, now hold two more faction numbers. The website's `Race` already mirrors them, and `RaceBoard.svelte` must draw their boards in the same commit: before it, the picker would show a missing `Boards_rework` picture for them.

**Files:**
- Modify: `Backend/Libraries/Engine/Enums/Race.cs` (two attributes and the comment)
- Modify: `Backend/Test/Rules.Test/LostFleet/CatalogTests.cs`, `Backend/Test/Engine.Test/Logic/Utils/RaceUtilsTests.cs`, `Backend/Test/Server.Test/NewFactionsTests.cs`
- Modify: `Backend/Test/Engine.Test/Logic/Automa/SoloCreationTests.cs` (line 89), `ScriptedPerson.cs` (line 94); and every other test helper the suites show placing a randomly dealt faction on `GetRaceNativePlanetType` (`AutomaTurnTests.PlaceMine`, `SoloSetupFlowTests.PlaceMine` read base games only today: leave them unless a run fails)
- Create (if the rule tests need a home): `Backend/Test/Rules.Test/LostFleet/NewFactionPickTests.cs`
- Modify: `Frontend/Web/src/lib/utils/race-utils.ts`, `src/lib/game-page/dialogs/RaceBoard.svelte`, `src/lib/game-page/game-board/players/PlayerBoard.svelte` (its local `newFactions` set)

**Interfaces:**
- Consumes: `GameCatalog.Factions`, `DictatableFactions`, `RaceUtils.RandomizeRaces`, `StartingPlacement.StartingPlanetType`, `StartingPlacement.Order`, all unchanged; `getRaceBoard`; the pictures `Races/Boards_original/{Darkanians,SpaceGiants}.webp`.
- Produces:

```csharp
// Enums/Race.cs: the comment and two attributes
		// The Lost Fleet's four factions (LF p.13). A faction stays in the set LostFleetUnfinished, which no draw, picker or
		// auction offers, until the part of slice 7 that finishes its abilities moves it to the set LostFleet: the Darkanians
		// and the Space Giants in part 7b.
		[ComponentSet(ComponentSet.LostFleet)]
		Darkanians = 15,
		[ComponentSet(ComponentSet.LostFleetUnfinished)]
		Tinkeroids = 16,
		[ComponentSet(ComponentSet.LostFleetUnfinished)]
		Moweyds = 17,
		[ComponentSet(ComponentSet.LostFleet)]
		SpaceGiants = 18,
```

  - Nothing else in the engine. `GameCatalog.Factions(Expansion.LostFleet)` now holds 16 factions; `Factions(Expansion.None)` still 14.
  - `DictatableFactions(Expansion.LostFleet)` still holds 18, but in a new order. It is `Factions(expansion).Concat(Members<Race>.Unfinished)`, so after this task it reads 1 to 14, 15, 18, 16, 17. Its only production caller, `DictatedSetupValidator.ValidateFactions`, uses `Contains`, so the order matters nowhere. Do not reorder it.
  - **Website, `race-utils.ts`:** `export function isNewFaction(raceId: Nullable<Race>): boolean`, true for 15 to 18 (LF p.13), with a comment pointing to `NewFactions.IsNew`.
  - **Website, `PlayerBoard.svelte`:** its module-level `newFactions` set goes, and it imports `isNewFaction`. Its instance script already has `const isNewFaction = $derived(newFactions.has(race));` (about line 209): rename that derived value to `newFaction` (`$derived(isNewFaction(race))`) and its one use (`data-faction-board={newFaction ? race : undefined}`). Nothing else there changes.
  - **Website, `RaceBoard.svelte`:** the folder is `Boards_original` when `isNewFaction(race)`, else `Boards_rework` as today. The `img` carries `data-race-board={race}`, and its `src` holds the folder's name. A base faction's markup is unchanged but for that attribute. The Darkanians' cut picture is drawn alone, at full width (Author's call 7).
  - **The test helpers that assumed a home planet:** `SoloCreationTests` line 89 and `ScriptedPerson.SetupAction` (`case ActionType.PlaceInitialStructure`) read `StartingPlacement.StartingPlanetType(...)` in place of `TerraformationUtils.GetRaceNativePlanetType(...)`: the same answer for a base faction. Both play Lost Fleet solo games whose person's faction is dealt at random, which can now be a new faction.

- [ ] **Step 1: Write the failing tests.**
  - `CatalogTests`: rename `TheNewFactionsAreInNoDrawYet` to `[Trait("Kind", "Other")] OnlyTheFinishedNewFactionsAreInTheDraws`:
    - `Factions(Expansion.LostFleet)` holds the 14 base factions plus `Darkanians` and `SpaceGiants`, and neither `Tinkeroids` nor `Moweyds`;
    - `Factions(Expansion.None)` the same 14 as before;
    - `DictatableFactions(Expansion.LostFleet)`: its first 16 equal `Factions(Expansion.LostFleet)` (`Take(16)`), and the rest is `[Tinkeroids, Moweyds]` (`Skip(16)`);
    - `DictatableFactions(Expansion.None)` the 14.
    - `ABaseGameIsSetUpFromTheBaseComponents(typeof(Race), 15)` still passes unchanged.
  - `RaceUtilsTests`: rename `ALostFleetDrawHoldsNoNewFaction` to `ALostFleetDrawIsOnePerColourAndReachesTheFinishedNewFactions`. 300 draws of 2, and 300 of 4 (`RandomizeRaces` serves any count):
    - no draw holds two factions of one colour (`GetColor`);
    - none holds the Tinkeroids or the Moweyds;
    - across the draws, all 16 factions of `Factions(Expansion.LostFleet)` appear.
  - `RandomFactionsAreOnePerColourAndReachEveryFaction` (base) is unchanged.
  - Rules.Test, `[Trait("Rule", "LF-FACTION-01")] ADrawnOrChosenNewFactionTakesItsColour` (in `NewFactionPickTests` or `CatalogTests`):
    - 60 games of `RuleGame.Create(2, new GameOptions { GameName = "Draws", Expansion = Expansion.LostFleet })` (dealt at random): every game's two factions have two colours.
    - In each of those games that holds the Darkanians or the Space Giants, play the placements in `StartingPlacement.Order` (each player, in that order, places on the first free hex of `StartingPlacement.StartingPlanetType` of its faction). The new faction's `PlaceInitialStructureAction` is accepted on a planet of its starting type. At least one game holds one (with 16 factions in 9 colour groups, nearly all 60 runs do; fail with the count if none does). That is a property over random games: the hexes are read from each game's own map, no expected value is.
    - 100 solo games `RuleGame.Create(1, new GameOptions { ..., Expansion = Expansion.LostFleet, Automa = new AutomaOptions() })`: the person's faction never has the Automa's colour, and across the games the person is dealt a new faction at least once. 100 games, not 60, keep the odds of a run without one negligible.
  - Server.Test `NewFactionsTests`:
    - rename `ANewFactionIsNeverOffered` to `TheFinishedNewFactionsAreOffered`. In a Lost Fleet game created with factions chosen in turn order (`"factionSelectionMode":1`, no setup), the `SelectRace` offer's `availableRaces` holds 16 factions: the 14, 15 and 18, never 16 or 17. In a base game created the same way it holds the 14 base factions.
    - `APickedNewFactionTakesItsColourOutOfTheOffer`: the first player picks the Darkanians (15), through the route. The second player's offer holds no pink faction (no 15, and 16 is not offered anyway); a post of `SelectRace` 15 by the second player answers handled false. The same game made again with the Space Giants (18): no turquoise faction in the second offer.
    - `APickedNewFactionPlacesInItsStage`: the first player picks the Space Giants, the second the Terrans. Then the Terrans' two mines come first, and the Space Giants are offered "must place a mine" on exactly the free protoplanet hexes (LF p.8, stage 2). Create with `lost-fleet-2p.json` minus its `factions` key and `"factionSelectionMode":1` (a setup without factions is valid in that mode). If the server refuses it, create without a setup and read the free hexes from the stored game.
    - `AnAuctionCanOfferTheFinishedNewFactions`: in a Lost Fleet game with `"auction":true` and random factions, created again until the drawn `auctionState` holds a new faction (at most 30 tries; the draw is random), every faction it holds is one of the 16 and no two share a colour. When no try holds one, the test fails with the count.
  - Run `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "FullyQualifiedName~CatalogTests|FullyQualifiedName~NewFactionPickTests"`, `timeout 30m dotnet test ./Backend/Test/Engine.Test/ --filter "FullyQualifiedName~RaceUtilsTests"` and `timeout 30m dotnet test ./Backend/Test/Server.Test/ --filter "FullyQualifiedName~NewFactionsTests"`: they fail.
- [ ] **Step 2: Implement:** the two attributes, the comment, the two helpers, and the website's three files. `cd Frontend/Web && pnpm check && pnpm build`: 0 errors.
- [ ] **Step 3: Run the suites**, the three commands of Task 1's Step 4. Run `Engine.Test` twice: `SoloCreationTests` deals 40 random factions a run, and a new faction now comes up in most runs.
  - Any other failure that reads "KeyNotFoundException" or "The given key ... was not present" on a race is a helper or a production dictionary that assumed a home planet. Fix the test helper as above. A production one is this plan's defect: fix it with `StartingPlacement`, or `NewFactions` beside the existing arms, and add a rule test for it.
  - Name each in the report.
- [ ] **Step 4: Commit.**

```bash
git add Backend/Libraries/Engine Backend/Test Frontend/Web/src
git commit -m "feat: the Darkanians and the Space Giants can be drawn, picked and auctioned, with their original boards in the pickers" -m "<co-author line>"
```

---

### Task 6: A look at the picker and the auction dialog on the real page

**Commit rule:** commit on `feat/lost-fleet-giants-darkanians` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

**Shared machine:** the local database is shared with the owner's other checkout, whose apps may be running on ports 5080 and 3000: never reset the database, never stop the stack, never kill a process you did not start; this checkout's apps run on 5090 (API) and 3010 (website), and the robot takes `WALK_API_URL=http://localhost:5090 WALK_APP_URL=http://localhost:3010`.

**Files:** none planned. Task 5 made the change; this task looks at it. A fix found here goes in the file it concerns (`RaceBoard.svelte`, `race-utils.ts`), in this task's commit. The throwaway script stays in the scratch folder.

**Interfaces:**
- Consumes: Task 5's `[data-race-board]` and `isNewFaction`; `scripts/walk/common.mjs` (`api`, `accessToken`, `userId`, `APP`, `API`); `scripts/walk/01-signin.mjs` and `02-profile.mjs`, run as `solo.mjs` runs them (`step("01-signin.mjs", ["p1", <email>, "x"])`, `step("02-profile.mjs", ["p1", <name>])`).
- Produces: screenshots under the scratchpad, and the report's lines. Nothing in the repository unless a fix is needed.

- [ ] **Step 1: Write the throwaway script** in the scratch folder. Inside one run it:
  - signs in p1 and p2 and gives each a profile, by running `01-signin.mjs` and `02-profile.mjs` for each, as `solo.mjs` does for p1;
  - **the picker:** creates through the API, as `solo.mjs`' `createByApi` does, a Lost Fleet solo game with `"factionSelectionMode":1`, the Automa's faction 11, and the setup `lost-fleet-solo-planets.json` without its `factions` key. On the game page, in the dialog "Select a race", it clicks the avatar whose `aria-label` is "SpaceGiants", then "Darkanians". After each click it saves a screenshot of the dialog and reads the `src` of `[data-race-board]`: `Boards_original/SpaceGiants.webp`, then `Boards_original/Darkanians.webp`, each loaded (`naturalWidth > 0`). Last it clicks the Terrans and reads `Boards_rework/Terrans.webp`. It confirms nothing.
  - **the auction dialog:** a solo game never has an auction (`GameManager.CreateGame` sets `Auction = false` for a solo game). So it creates a 2-player Lost Fleet game through the API as p1, with `playerIds: [userId("p2")]`, `"auction":true`, `"factionSelectionMode":1` and no setup. p1 picks the Space Giants (18) and p2 the Darkanians (15), through the dialog or the Action route. Then the auction dialog, opened on p1's page, holds both. Clicking each, it reads the same `src` as above and saves a screenshot. It bids nothing.
  - **The screenshots** go straight to the scratchpad, never only to `.walk/`, which the next `solo.mjs` run empties: `picker-space-giants.png`, `picker-darkanians.png`, `auction-space-giants.png`, `auction-darkanians.png`.
- [ ] **Step 2: Run it.** This checkout's apps on ports 5090 and 3010 (the `local-dev` skill). Start the script as the Global Constraints say: `WALK_API_URL=http://localhost:5090 WALK_APP_URL=http://localhost:3010 timeout 15m node <script>`, a background task, its notification awaited. At most three runs.
- [ ] **Step 3: Read the screenshots.** The board fits the dialog's width. The Darkanians' cut picture has no name bar: it starts at the power bowls, and it is shown whole from there down. The Space Giants' board is whole.
- [ ] **Step 4: Clean up.** Stop what you started; ports 5090 and 3010 free.
- [ ] **Step 5: Commit** only if a fix was made:

```bash
git add Frontend/Web/src
git commit -m "fix(web): <what the look showed>" -m "<co-author line>"
```

With nothing to commit, say so in the report. If the apps cannot be started, report that the look is owed.

---

### Task 7: The robot picks the two factions and plays the Space Giants' action

**Commit rule:** commit on `feat/lost-fleet-giants-darkanians` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

**Shared machine:** the local database is shared with the owner's other checkout, whose apps may be running on ports 5080 and 3000: never reset the database, never stop the stack, never kill a process you did not start; this checkout's apps run on 5090 (API) and 3010 (website), and the robot takes `WALK_API_URL=http://localhost:5090 WALK_APP_URL=http://localhost:3010`.

**Files:** `scripts/walk/common.mjs`, `scripts/walk/solo.mjs`; `.claude/skills/local-dev/SKILL.md`; under `Backend/Test/Server.Test`, the recording `solo-space-giants-lost-fleet`, added with its snapshot folder.
- **No existing recording is replaced:** this plan changes nothing that a recorded game shows. An existing recording that fails is a defect of this plan's code, to be fixed there, never recorded again.
- **The new recording is of a dictated game, never of a picked one.** A game created by picking holds `availableRaces` in its views, and that offer changes again in 7c and 7d, which would force a re-recording.
- No new fixture: the walks use 7a's.

**Interfaces — produces:**
- **`solo.mjs`, `WALK_PICK=<raceId>`** (a new variable, documented in the file's header comment beside `WALK_SETUP`):
  - With it, `createByApi` sends `factionSelectionMode: 1` and the setup without its `factions` key (the rest of the fixture as it is). Without `WALK_SETUP` it is refused at start with exit 2 and the reason.
  - The creation check skips the dictated faction's comparison. `checkFactions` then runs once, on the first read of the game after the pick, which is still in the setup, before round 1's income (a state appears only with a faction).
  - The dialog "Select a race": with `WALK_PICK` it clicks the avatar whose `aria-label` is `getRaceName(<raceId>)`. The robot keeps its own small table: 15 "Darkanians", 18 "SpaceGiants". Before Confirm, it reads `[data-race-board]`: its `src` must hold `Boards_original/<name>.webp` and the picture must be loaded, else an ERROR line. It logs `picked: <name>, board Boards_original`. Without `WALK_PICK` it clicks the first avatar, as today.
  - After the pick, the player's `raceId` read from the API is the one asked for, else the walk fails.
- **`solo.mjs`, `WALK_PREFER=race-action` for the Space Giants:**
  - `isRaceAction` matches both names: `/(\+2 Range|Mine with 2 free steps)$/`. Comments name both factions.
  - `checkRaceActionMove(k)` keeps the Gleens' checks for the Gleens. For the Space Giants (the player's `raceId` 18) it checks:
    - the next move was a click on a hex;
    - in the game read from the API, the player has a mine on that hex, `tempTerraformingSteps` is absent or 0, and `raceActionSpace.isAvailable` is false;
    - the hex is neither asteroids nor a Gaia planet;
    - the tab Ships shows the action token on `[data-exploration-action="18"]`.
  - It logs `race action: the Space Giants' mine on <hex> (planet <type>, ore <before> -> <after>)`. A miss is an ERROR line.
- **`common.mjs`, `checkFactions`:** inside the existing new-faction branch (`} else if (NEW_FACTIONS.includes(pl.raceId)) {`, about line 421), after the numbers: for the Space Giants in a Lost Fleet game, `raceActionSpace` is `{ kind: "race", type: 18 }`; for the other new factions it is absent or null. `checkFactions` runs before round 1's income, as today.
- **`common.mjs`, `checkFactionsOnPage`:** with the Space Giants in the game, the tab Ships holds exactly one drawn `[data-exploration-action="18"]`, in the Gleens' block's shape (one block over the factions that have the space, the Gleens and the Space Giants). The base game's "none anywhere" check is unchanged.
- **`local-dev` ("Recordings and the walk") documents:** `WALK_PICK`, the Space Giants under `race-action`, and the commands of games U to Y below, with the recording that came from U.

- [ ] **Step 1:** Change the scripts and the skill text. `node --check scripts/walk/solo.mjs` and `node --check scripts/walk/common.mjs`.
- [ ] **Step 2:** `timeout 30m dotnet test ./Backend/Test/Server.Test/`: every case passes, the existing recordings included, before anything is recorded.
- [ ] **Step 3: Run the walks.** This checkout's apps on ports 5090 and 3010. Run the walks one at a time, each as the Global Constraints say (a background task, its limit in the command, its notification awaited, never a foreground wait), with `WALK_API_URL=http://localhost:5090 WALK_APP_URL=http://localhost:3010` in front:

```bash
WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-space-giants.json WALK_AUTOMA_FACTION=11 WALK_START_HEXES=I4-0 WALK_PREFER=race-action WALK_EXPECT_RACE_ACTION=1 STEPS=10 timeout 15m node scripts/walk/solo.mjs   # game U: the Space Giants dictated, their action and its mine; recorded
WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-space-giants.json WALK_PICK=18 WALK_AUTOMA_FACTION=11 WALK_START_HEXES=I4-0 WALK_PREFER=race-action WALK_EXPECT_RACE_ACTION=1 STEPS=10 timeout 15m node scripts/walk/solo.mjs   # game V: the Space Giants picked in the dialog, then their action; not recorded
WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-darkanians.json WALK_PICK=15 WALK_AUTOMA_FACTION=11 WALK_START_HEXES=I2-0 STEPS=6 timeout 15m node scripts/walk/solo.mjs   # game X: the Darkanians picked in the dialog; not recorded
WALK_EXPANSION=lost-fleet STEPS=4 timeout 15m node scripts/walk/solo.mjs   # game Y: a solo game by the form, factions at random, which may now deal a new faction; not recorded
WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-space-giants.json WALK_AUTOMA_FACTION=11 WALK_START_HEXES=I4-0 WALK_FULL=1 WALK_PREFER=race-action,new-planets timeout 45m node scripts/walk/solo.mjs   # game W: a whole solo game of the Space Giants using their action; not recorded
```

  **Note the game ids.** `solo.mjs` empties `.walk/` when it starts, so before starting the next walk, copy each walk's printed game id (`walk:solo: game <id>`) from its output file under the scratchpad into the task's notes. Step 4 uses game U's.

  **How the games are judged.**
  - The Automa plays the Geodens (11), whose colour is neither pink nor turquoise.
  - Games U, V, X and Y are judged by their steps passing and by their lines: `picked: ...` (V, X), `factions: ... checked`, `starting structures: ... checked`, and for U and V `race action: the Space Giants' mine on ...`. `WALK_EXPECT_RACE_ACTION=1` fails U and V when the action was never used. Game Y's report names the factions it was dealt.
  - Each of games U, V, X and Y gets at most three runs; the whole game two (the Global Constraints).
  - The whole game must print `walk:solo: ENDED` with its scores. The report gives:
    - how many times the Space Giants used their action, and on which planet types;
    - whether they built their institute, and which tile they took (no preference forces it);
    - any ERROR line.
  - When the whole game does not end for a reason that is not this part's, the report quotes the log's last lines and says so. A stop of the no-progress guard on the owed mine of the T F Mars' space 2-3, or on an owed move left without a hex after conversions (the two known bugs), is an environment-class stop. When the conversions offered beside the Space Giants' owed mine spent the ore its third step needed, that is known bug 1: report it with the conversion named, and do not claim this part fixes it. Any other stall on that mine is this part's and is fixed here: the guard of Task 4, or the engine refusal of Task 1.

  | Game | Recording | |
  |---|---|---|
  | U | `solo-space-giants-lost-fleet` | new |

- [ ] **Step 4: Add the recording.**
  - Run `pnpm recording:add <game U's id> solo-space-giants-lost-fleet`, then `UPDATE_SNAPSHOTS=1 timeout 30m dotnet test ./Backend/Test/Server.Test/ --filter "FullyQualifiedName~GameListsTests"`.
  - `UPDATE_SNAPSHOTS=1` churns the line endings of every other recording's snapshots. Run `git diff --ignore-cr-at-eol --stat -- Backend/Test/Server.Test`. Restore with `git checkout -- <those files>` only the files it shows changed in line endings alone (they are listed by `git status` but absent from that diff), and never touch a file of `solo-space-giants-lost-fleet`. A file of another recording that the diff shows changed in content is a defect of this plan: stop and fix it, do not restore it. In the end `git status --short Backend/Test/Server.Test` lists only files of the new recording.
  - Then `timeout 30m dotnet test ./Backend/Test/Server.Test/`: every case passes.
  - The recording's views hold `raceActionSpace` of type 18 and no `SelectRace` offer: say so in the report.
- [ ] **Step 5:** Stop what you started; ports 5090 and 3010 free. **Step 6: Commit.**

```bash
git add scripts .claude/skills/local-dev/SKILL.md Backend/Test/Server.Test
git commit -m "test: the robot picks the Darkanians and the Space Giants and plays the Space Giants' action; one game recorded" -m "<co-author line>"
```

If the apps cannot be started: commit Step 1 only and report that the walks and the recording are owed.

---

### Task 8: The checks CI runs

**Commit rule:** commit on `feat/lost-fleet-giants-darkanians` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

**Shared machine:** the local database is shared with the owner's other checkout, whose apps may be running on ports 5080 and 3000: never reset the database, never stop the stack, never kill a process you did not start; this checkout's apps run on 5090 (API) and 3010 (website), and the robot takes `WALK_API_URL=http://localhost:5090 WALK_APP_URL=http://localhost:3010`.

- [ ] **Step 1: Compare the coverage.**
  - Run `pnpm rules:coverage`: it exits 1 as before this plan. Compare its uncovered members with a run on an export of the start commit `dcd2ff24` (`git archive` into a scratch folder). On Windows the script compares backslash paths with the rows' forward slashes and lists every member as unlisted, so compare the two lists of uncovered members by hand, as slices 4e to 7a did.
  - **No new member may be uncovered without a truthful row** in `COVERAGE-EXCEPTIONS.md`. That covers every member of:
    - `Logic/LostFleet/NewFactions.cs` (`SpaceGiantsFreeSteps`, `InstituteGivesATechTile`, `DarkaniansInstituteGain`);
    - `Logic/ActionHandlers/Rounds/SpaceGiantsBuildMineActionHandler.cs`, `Model/Actions/SpaceGiantsBuildMineAction.cs` (its `ToString`: the logs read it, as the Gleens' action's; follow that row if one exists);
    - `Logic/ActionHandlers/Rounds/UpgradeExistingStructureActionHandler.cs`, `ColonizePlanetActionHandler.cs`, `PlaceLostPlanetActionHandler.cs`;
    - `Logic/Utils/RaceUtils.cs` (`GetRaceActionInfo`'s new arm; `RandomizeRaces`).

    Prefer a rule test; a row's reason names the arm and why no rule test reaches it.
  - **The rows this plan made untrue,** as checked on 2026-12-04:
    - `UpgradeExistingStructureActionHandler.cs | HandleImpl` ("Lines 90-93 and the false branch of line 77"): Task 2 deleted that dead branch. Remove the row if the member is now covered, else correct its reason and lines.
    - `RaceUtils.cs | GetRaceActionInfo` ("Called only by the server's views"): still true. Check it, and keep it.
    - `RaceUtils.cs | GetColor`: its callers and arms are unchanged; check that its line numbers still hold.
    - `NewFactions.cs | StartingPlanetType`, `StartingStructure`, `StepsToStandardPlanet`: line numbers this plan moved by adding members are corrected.
  - **Line numbers.** A note that cites a line number this plan moved is corrected.
  - **Covered members.** A listed member that this plan made fully covered is removed from the table (the script fails on it).
  - **Committing.** When this step changed a file, commit before the next step:

```bash
git add Backend/Test/Rules.Test
git commit -m "test: the Space Giants' and the Darkanians' abilities are covered or listed with a true reason" -m "<co-author line>"
```

  With nothing to commit, say so in the report.
- [ ] **Step 2: Run `local-ci`.** With a clean tree, run the `local-ci` skill on the sides the diff selects, with base `dcd2ff24` (the commit the controller wrote in the header). It is the last thing run.
- [ ] **Step 3: Report.** The report gives:
  - the `local-ci` table;
  - the coverage comparison;
  - what the robot ran and what it saw on the pages (games U, V, X, Y and W; the screenshots of the picker and the auction dialog from Task 6);
  - the tests of an earlier part this plan changed: TURN-17's `EndTurnWithTheActionTests.AnUpgradeToAResearchLabCannotEndTheTurnBeforeItsTechTile`, `CatalogTests.TheNewFactionsAreInNoDrawYet`, `RaceUtilsTests.ALostFleetDrawHoldsNoNewFaction`, `NewFactionsTests.ANewFactionIsNeverOffered`, the Engine.Test helpers `SoloCreationTests` and `ScriptedPerson`, and any other the Global Constraints made it report;
  - the one base error path that changed: an upgrade with `AndPass` before its tile, now a clean refusal (and `LATER.md`'s line removed);
  - what is owed to parts 7c and 7d (the header's list);
  - any robot stop counted as environment-class, with its log lines;
  - the nine author's calls above and the three open questions, as still open for the owner.
