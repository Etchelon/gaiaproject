# The Lost Fleet, slice 7a: the four new factions on the table — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The Darkanians, the Tinkeroids, the Moweyds and the Space Giants exist in the engine, the server and the website with the numbers of their faction boards and their two colours (pink, turquoise). They place their single starting structure on an asteroid or a protoplanet in the order of LF p.8, and the Moweyds also start with a shuttle on the T F Mars. They terraform with 1 step (Darkanians), 2 steps (Space Giants) or 3 and 1 steps from the terraforming board (Moweyds, Tinkeroids), and they pay 2 Q.I.C. for a Gaia planet (all but the Moweyds). The website draws their original faction boards. In this part they can be dictated in a Lost Fleet game created in development (the robot does), and no draw, picker or auction offers them. Their abilities and planetary institutes come in parts 7b to 7d, and each of those parts makes the factions it finishes pickable. A base game, and a Lost Fleet game of base factions, change in nothing.

**Architecture:**
- **Out of every draw.** A new component set, `ComponentSet.LostFleetUnfinished`, holds the four new members of `Race`. `GameCatalog.Factions` feeds every draw, picker and auction, and it leaves that set out. Only the dictated setup of a Lost Fleet game takes it in, through the new `GameCatalog.DictatableFactions`.
- **One place for what a new faction is.** That is `Logic/LostFleet/NewFactions.cs`: its starting planet type, its steps to a standard planet and the Q.I.C. of a Gaia planet. The numbers of their boards join the base factions' in `RaceUtils.HardcodedValuesForRaces`. `RaceUtils.GetInitialResearchStep` becomes plural, because the Darkanians start at level 1 in two areas.
- **The order of the first structures** becomes a list computed from the factions in turn order (`Logic/Utils/StartingPlacement.cs`). It replaces the hand-made `PlaceInitialStructureActionHandler.DetermineNextPlayer` and the three "first non-Ivits" spots (`Factory`, `SelectRaceActionHandler`, `BidForRaceActionHandler`).
- **The terraforming board** is a row of the seven standard types, stored on `LostFleetState` (drawn, or dictated). The three types that cost 3 steps are a stored member of the Moweyds' and the Tinkeroids' states. They are computed once every faction is known (`Logic/LostFleet/TerraformingBoard.cs`), and nobody chooses anything.
- **The server** offers the starting hexes by the starting type and shows the three-step types in one optional member.
- **The website** draws the four original boards with a table of positions of their own.

No route, no migration, no new action, decision or effect.

**Tech Stack:** C# / .NET 11 (Engine, Server, xunit), SvelteKit 5 (`Frontend/Web`), Playwright scripts (`scripts/walk`).

**Spec:** `docs/superpowers/specs/2026-12-02-lost-fleet-expansion-design.md`, these sections:
- "The four new factions" (the table, "Colours", "Placing the first structures", "Terraforming", "Numbers", "Website"; "Abilities and planetary institutes" is parts 7b to 7d);
- "The switch" (the catalog);
- "Constraints";
- "Where the remaining pieces show on the website";
- "Tests and the robot" ("a way to ask for a faction per seat (slice 7)", `FactionBoards`);
- "A dictated setup, in development only" ("the colour row of the terraforming board");
- row 7 of "Slices";
- "The author's calls" ("The Automa's colour counts as a base faction's on the terraforming board", "The terraforming board's colours are computed at setup, with no decision for the player", "The new factions always use their original boards on the website").

Rulebook text: `.rulebook/lost-fleet.txt`. It is git-ignored; run `pdftotext -layout ~/Downloads/GaiaProject_LostFleet_Rulebook.pdf .rulebook/lost-fleet.txt` when it is missing (on this machine the text is already made). The pages:
- LF p.7, "Choosing Your Faction": what the four have in common;
- LF p.8: the terraforming board, its example, and "Placing your Initial Structures" in 3 stages;
- LF p.13, "Appendix I: New Factions";
- LF p.16: the summary of the eighteen factions, a page of pictures whose text copy holds the names only.

Pictures, under `Frontend/Web/static/assets/Resources`:
- `Races/Boards_original/{Darkanians,Moweyds}.webp` (1114 x 635, cut: the top track is missing) and `{Tinkeroids,SpaceGiants}.webp` (2000 x 1267, whole);
- `Races/Exploration/{Darkanians,Tinkeroids,Moweyds,SpaceGiants}.webp` (159 x 443);
- `Boards/Overlays/TerraformingBoard.webp` (240 x 373);
- `Markers/Planets/*.webp`;
- `Races/Buildings/*_{pink,turquoise}.webp`, `Races/Buildings_map/*_{pink,turquoise}.webp`, `Markers/Shuttles/{pink,turquoise}.webp`;
- `Races/{Darkanians,Tinkeroids,Moweyds,SpaceGiants}.webp` (avatars) and `Races/Headers/*.webp`.

**Branch:** `feat/lost-fleet-new-factions-ground`, cut from `epic/implement-lost-fleet`, which holds slices 1 to 6 (its head was `3b7655d5` when this plan was written). Start commit: `3b7655d5`. The controller made the branch; no task creates or switches a branch. When the part is done, the controller merges it into `epic/implement-lost-fleet` on this machine. Nothing is pushed, this plan opens no pull request, and nothing ever touches `main`. The `dev-flow` skill still names `develop/upgrade`: that branch is retired, so ignore those lines.

**The owner's open question 1, and the controller's ruling:** the Darkanians' and the Moweyds' starting credits, ore and knowledge cannot be read: their two board pictures are cut above the faction name, so the resource track with its printed starting marks is missing. Task 2 goes ahead with the other implementation's values (Darkanians 15 / 7 / 3, Moweyds 15 / 6 / 5), flagged provisional in the CHECKLIST's source column, in the test comments and in the report; the owner will be asked. No task waits for the owner.

**Owed to later parts and slices, to be said in the report of the last task:**
- (a) **Part 7b:**
  - **The first part that makes a new faction pickable** (7b) must also make `Frontend/Web/src/lib/game-page/dialogs/RaceBoard.svelte` (the picker's and the auction dialog's board) draw `Races/Boards_original/<name>.webp` for a new faction: it hardcodes `Boards_rework`, which has no picture for the four. It must also prove the at-most-one-per-colour rule on the draw and picker side with the new pairs: `RaceUtils.RandomizeRaces` groups by colour, and `SelectRace`'s offer (`ActivePlayerResolver`) and `SelectRaceActionHandler` exclude a taken colour. 7c and 7d prove it again for the factions they add.
  - The Space Giants' special action (LF p.11). It sits on their Exploration board as the Gleens' does: in `RaceUtils.GetRaceActionInfo(player, game)`, the views' `RaceActionSpace`, and `Ships.svelte`'s `explorationActionTitles`, keyed by the faction's number.
  - The Space Giants' institute, which gives one tech tile at once, once.
  - The Darkanians' institute (2 credits and 1 knowledge the first time they colonize in each space or deep-space sector).
  - The Darkanians and the Space Giants move to `ComponentSet.LostFleet`.
- (b) **Part 7c:**
  - The Moweyds' power rings: the institute's action, the power value, and the ring on the map.
  - The terraforming board on the website, shown in the pickers and from the game page.
  - The tests of `TerraformingBoard.Assign` called from `RaceSelectedEffect` and `AuctionEndedEffect` with a new faction chosen or won. This plan already calls `Assign` from both, but no test of it can choose a new faction yet.
  - The Moweyds move to `ComponentSet.LostFleet`.
- (c) **Part 7d:**
  - The Tinkeroids' tinkering tiles (a decision at the start of each round), and the action their institute gives.
  - The Tinkeroids move to `ComponentSet.LostFleet`, and the set `LostFleetUnfinished` is deleted once it is empty.
  - The robot plays each new faction through a whole game using its ability.
- (d) **Slice 9:** the terraforming board with 3 and 4 seats, tested here only as a pure function (no game of 3 or 4 seats can be created yet).
- (e) The overlay positions of the Darkanians' and the Moweyds' boards are redone when the owner's scans replace the cut pictures (the spec expects it).

**What slices 1 to 6 leave, which this plan builds on.** Read the code, it is the authority. This plan was checked on 2026-12-04 against `epic/implement-lost-fleet` at `3b7655d5`. Where a name below differs from the code, follow the code and say so in the report.

**Engine:**
- `Enums/Race.cs` (None = 0 to Itars = 14, no attribute: every member is Base). `Logic/Catalog/ComponentSet.cs` (`Base`, `BaseOnly`, `LostFleet`, `LostFleetShips`, and `ComponentSetAttribute`). `Logic/Catalog/GameCatalog.cs` (`InPlay<T>`, `OnShips<T>`, `IsInPlay<T>`, `Factions(expansion)` = `InPlay<Race>` without `None`; the private `SetsInPlay`).
- The callers of `GameCatalog.Factions`: `RaceUtils.RandomizeRaces`, `GameManager.CreateGame` (the solo person's random faction), `SelectRaceActionHandler.IsInTheGame`, `DictatedSetupValidator.ValidateFactions` and the server's `ActivePlayerResolver` (`SelectRace`).
- `RaceUtils`:
  - `GetColor` (a switch: blue, brown, orange, red, yellow, white, gray; `_ => "transparent"`);
  - `GetRacePlanetType` (a switch that throws for any other faction; called by `ActivePlayerResolver` and by nine `Server.Test` helpers);
  - `GetRaceInitialLevel(race, Feature)` over the private `HardcodedValuesForRaces` (one `Dictionary<Feature, byte>` of 21 features per faction);
  - `GetInitialResearchStep(race)`, which returns the first area at level 1 or null. Its callers are `Factory.InitialResources`, `GetInitialResearchAdvancements`, `InitialGaiaformerState`, `IncomeUtils.GetBaseIncomes` and `Engine.Test` `RaceUtilsTests.InitialResearchStep`.
- `Factory.InitialSetupPhase`. Its random branch hands `PlaceInitialStructure` to the first player in turn order, or to the second by initial order when the first is the Ivits; line 68 is an unused local, which `COVERAGE-EXCEPTIONS.md` lists.
- `Factory.InitialPlayerState(race, turnOrder, startingVPs, auctionPoints, expansion)`, ending in `BaseFactionChanges.AtStart`. `Factory.InitialAutomaState` (the Automa's `CurrentRoundTurnOrder` is 2).
- `IncomeUtils`:
  - `GetBaseIncomes(race)`: base income, then Economy level 1 = 2 credits and 1 power, Science level 1 = 1 knowledge;
  - the private `FromBuildings(race, buildings)`: the institute's `PowerIncome { Power = 4 }`, and `powerTokensFromPlanetaryInstitutes`, a `Dictionary<Race, int>` of the fourteen read with `[race]`.
- `TerraformationUtils`:
  - the private `TerraformingCostsByRace` (the fourteen);
  - `GetRaceNativePlanetType(race)`: the first type at `ZeroSteps`, which throws for a faction not listed;
  - `GetBaseTerraformingCost(race, type)`: Gaia `OneQic`, Protoplanet `ThreeSteps`, Asteroids `ZeroSteps`, otherwise the table. Its callers are `GetActualTerraformationCost` and `AutomaChoices.TerraformingSteps`, for the Automa's own faction;
  - `GetActualTerraformationCost(player, type, out nSteps)`: `OneQic` gives `ResourcesCost.TerraformationOfGaiaPlanetCost()` (1 Q.I.C.), or 1 ore for the Gleens without their right academy.
- `ColonizationUtils.GetTerraformationCost` / `GetColonizationCost`, read by `ColonizePlanetActionHandler` and by the server's `PayableColonization` (generic in `cost.Qic`).
- `PlaceInitialStructureActionHandler`:
  - `HandleImpl`: `HexColonizedEffect`, `BuildingDeployedEffect(isIvits ? PlanetaryInstitute : Mine)`, `IncomeVariationEffect(IncomeSource.Buildings)`, then `PassTurnToPlayerEffect(next, PlaceInitialStructure)`, or, after the last structure, `PassTurnToPlayerEffect(last in turn order, SelectStartingRoundBooster)` with `GotoSubphaseEffect(SetupSubPhase.SelectRoundBoosters)`;
  - `public static string DetermineNextPlayer(game, placingPlayer)`;
  - `Validate`: "Player cannot place a starting mine on an empty space hex.", "... because it is not of its native planet type.", "Player cannot place another starting mine on this hex.".
- `AutomaSetupActionHandler.PlaceStartingMine`, which also calls `DetermineNextPlayer`. `SelectRaceActionHandler` (`firstToPlace`, the current player's race taken from the action) and `BidForRaceActionHandler` (`firstRaceToPlace`, the first non-Ivits race of `AvailableRaces`). `RaceSelectedEffect` and `AuctionEndedEffect` (raceOrder = the race's index + 1).
- `ShuttlePlacedEffect(Spaceship)`: the lowest free space, a `ShuttlePlaced` event and the log line "Explores the ...". `LostFleetRules.Ship(game, ship)`, which is null when the ship is not in play. `LostFleetRules.Shuttles` (2 for a person in a game of 2 players, the Automa counted; otherwise 3) and `ShuttlesLeft`. `LostFleetRules.ExplorationCost(race)`: 5 VP for any faction not listed.
- `HexColonizedEffect` (only a space sector is added to `ColonizedSectors`). `Model/Board/LostFleetState.cs` (`Ships`, `Extension`, `EconomyTile`, `Clone()`; this class is not in the stored-members baseline). `Model/Players/PlayerState.cs`: nullable annotations, the `[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]` pattern of `PendingShipEffect` and `OwedMine`, and `Clone()`.
- `Logic/Board/BoardRandomizer.cs`: `Randomize()` → `RandomizeShips()` → `LayExtensionAndEconomyTile()`; `_setup`; the private `Shuffled(...)`.
- `Commands/DictatedSetup.cs` (12 members, the last `Artifacts`) and `Commands/DictatedSetupValidator.cs` (`Validate(command)` chains `Validate...` with `??`; `ValidateFactions(factions, seats, options)`; `ValidateEconomyTile` is the model of a Lost-Fleet-only member).
- `GameManager.CreateGame`: dictated factions by seat, `BoardRandomizer`, `Factory.InitialSetupPhase`, then the states of the persons, `_gameDataProvider.CreateGame`, `PlayAutoma`.
- `Logic/LostFleet/BaseFactionChanges.cs` (`HoldIn(game)`): the model for this plan's two new classes.

**Rule tests:**
- `RuleGame.StartLostFleet(params Race[])` and `StartLostFleet(Action<DictatedSetup> dictate, params Race[])`, through `GameManager.CreateGame` with a dictated setup, `FactionSelectionMode.Random` and `TurnOrderSelectionMode.Assigned`. `StartLostFleetSolo(person, automa, automaShip = Eclipse, ships = null)` and `StartLostFleetSolo(Action<DictatedSetup>, person, automa)`.
- `SkipSetup(startingHexIds, boosters)`; `SkipSetupWithDefaults()`, which uses `TerraformationUtils.GetRaceNativePlanetType(race)` and `Boards.DefaultStartingHexes(players, home)`, the latter throwing for a type that is no home.
- `PlaceBuilding(race, hexId, type)` (it recomputes the incomes of buildings), `Edit`, `EditGame`, `Play`, `Refuses(race, action, messageContains)` → `Refusal(Clean, ...)`, `Expect`, `Player(race)`, `Hex(id)`, `ActiveRace`, `Game`.
- `RuleSteps.IncomeOfNextRound(g, race, booster)` → `IncomeGained(Ore, Credits, Knowledge, Qic, PowerCharged)`, with all tokens put in area I first. `RaceSteps.ExpectResources(g, race, ore, credits, knowledge, qic)`, `ExpectStartingPower`, `Tokens`, `MineOn`, `Mine`.
- `Scenario/Boards.cs`: `LostFleet(players)`, whose interspace has the Twilight (the Rebellion when solo) on `I1-0`, asteroids on `I2-0` and `I6-0`, the T F Mars on `I3-0`, a protoplanet on `I4-0` and the Eclipse on `I5-0`; the deep-space faces `11a 12b 13a 14b 15a 16b` hold more asteroids and protoplanets. Also `LostFleetShips(2)`, `LostFleetBoosters`, the private `StartingHexes2P`, and `DefaultStartingHexes`.
- `Scenario/FactionBoards.cs` (`HomePlanet(race)` over the fourteen).
- `Variants/DictatedSetupTests.cs` (`IllegalSetups()` → `AnIllegalSetupIsRefusedWithItsReason`; `Options()`, `LostFleetOptions()`, `SoloLostFleetOptions()`).
- `LostFleet/CatalogTests.cs` (`ABaseGameIsSetUpFromTheBaseComponents` with `typeof(Race), 15`, row LF-OPT-02).
- `LostFleet/ExploreSpaceshipTests.cs` (`DeployingAShuttleCostsFiveVictoryPoints`, row LF-SHIP-07, a theory over races; its private `NextToTheEclipse(race)`, built on `SkipSetupWithDefaults`).
- `Setup/StartingStructuresTests.cs` (SETUP-26 to 29).

**Engine.Test:** `Logic/Utils/RaceUtilsTests.cs` (`InitialResearchStep`, which throws for a race it does not list, and `RandomFactionsAreOnePerColourAndReachEveryFaction` over `Expansion.None`); `DataAccess/LostFleetStateStoredFormatTests.cs`; `DataAccess/StoredMembersBaselineTests.cs`.

**Server:**
- `ActivePlayerResolver`, its `case ActionType.PlaceInitialStructure` (about line 563): `RaceUtils.GetRacePlanetType`, "must place the Planetary Institute" for the Ivits and "must place a mine" otherwise, and `mapService.GetColonizableHexesOfType(type)`.
- `PlayerViews.PlayerState(player, game)` (it sets `LantidsInstituteTile` last). `Backend/Libraries/ViewModels/Players/PlayerStateViewModel.cs` (System.Text.Json attributes; the last member is `LantidsInstituteTile`). `BoardViews` (`boardState.ships[].shuttles[] { playerId, space }`).
- In `Server.Test`, `BaseFactionsTests`: the model for creating a game from a fixture with its keys changed (`Start(factions, lostFleet)`), and for the helpers `Manager`, `View`, `ActivePlayer`, `Offered`, `State`.

**Website:**
- `lib/dto/enums.ts` (`Race` ends with `Itars`). `lib/dto/interfaces.ts` (`PlayerStateDto` ends with `lantidsInstituteTile?: LantidsInstituteSide`).
- `lib/utils/race-utils.ts` (`raceNames` and `raceColors`, maps by number; `getRaceBoard` gives `<name>.webp`). `lib/utils/localization.ts` (`races`).
- `game-board/map/hex/Building.svelte` (`getBuildingColor`, a switch, `''` by default).
- `game-board/players/PlayerBoard.svelte`:
  - `boardVersion = 'rework'`, `WIDTH_TO_HEIGHT_RATIO = 1.577`;
  - `resourceGeometry`, `resourcesH`, `buildingGeometries`, `gfgaX`, `gfgaSpacing`;
  - `boardElementStyle`, `remainingBuildingStyle`;
  - the board picture `Races/Boards_${boardVersion}/${getRaceBoard(raceId)}`; `Boards_rework` has no picture for the new four.
- `game-board/ships/Ships.svelte` draws `Races/Exploration/<name>.webp` for every seated player, with the count of `shuttlesLeft` as a number.

**Robot:**
- `scripts/walk/common.mjs`: `checkFactions(game, lostFleet)` and `checkFactionsOnPage(p, game, lostFleet)` (slice 6), called by `03-create.mjs` and `solo.mjs` after creating a game.
- `solo.mjs` (`WALK_SETUP`, `WALK_START_HEXES`, `WALK_AUTOMA_FACTION`, `WALK_PREFER`, `STEPS`, `WALK_FULL`).
- The fixtures:
  - `lost-fleet-2p.json`: factions `[6,1]`; keys `map`, `ships`, `economyTile`, `extraAdvancedTile`, `artifacts`;
  - `lost-fleet-solo-planets.json`: factions `[1]`, the Rebellion on `I1-0`, `automaShip` 3.
- The robot already dictates a faction per seat (the key `factions`, slice 1), which is "the way to ask for a faction per seat" the spec gives slice 7. This plan adds fixtures and checks, not a new way.

## Global Constraints

- **Enums are appended, never inserted.** Enums are stored and sent as numbers, and `Frontend/Web/src/lib/dto/enums.ts` mirrors them by order. This plan appends to `Race`: `Darkanians = 15`, `Tinkeroids = 16`, `Moweyds = 17`, `SpaceGiants = 18` (Task 1, mirrored in the same task). It appends `ComponentSet.LostFleetUnfinished`, which the website never reads. No other enum gets a member.
- **Nothing new is written for a base game, nor for a faction that does not need it.**
  - The stored members this plan adds:
    - `PlayerState.ThreeStepPlanetTypes`: nullable, `[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]`, null for every faction but the Moweyds and the Tinkeroids, copied in `Clone()`.
    - `LostFleetState.TerraformingRow`: only a Lost Fleet game has the class; copied in `Clone()`.
    - `DictatedSetup.TerraformingRow` belongs to a command and is never stored.
  - The one new view member, `PlayerStateViewModel.ThreeStepPlanetTypes`, is nullable and carries `[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]`. On the website it is optional (`?:`).
  - `Backend/Test/Engine.Test/DataAccess/StoredMembers.baseline.txt` is never edited: its test checks the new member's attribute.
- **A base game changes in nothing, and neither does a Lost Fleet game of base factions.**
  - These stay as they are: the same starting values, the same order of the first structures (SETUP-26 and 27, the Xenos' third mine, the Ivits last), the same costs, the same offers and views.
  - The rule tests of the earlier slices, the base recordings and every Lost Fleet recording pass unchanged through every task. None is replaced or recorded again.
  - A test that fails is a defect of this plan's code, to be fixed there. Its assertion is changed only when it measured the very value this plan changes on purpose, and the report names it.
- **The new factions can be picked nowhere in this part.**
  - `GameCatalog.Factions`, which every draw, the pickers, the auction, the solo person's random faction and the server's `SelectRace` offer use, never holds them.
  - Only `GameCatalog.DictatableFactions` holds them, and only `DictatedSetupValidator.ValidateFactions` reads it. The server accepts a dictated setup in its development environment only (slice 1).
  - No task adds another way in.
- **The two sides of the contract go together.** A task that touches a view model, or an enum the website reads, follows the `api-contract` skill: both sides in that task's commit. The lists kept by hand that this plan extends:
  - the mirror of `Race` in `enums.ts`;
  - `raceNames` and `raceColors` of `race-utils.ts`;
  - `races` of `localization.ts`;
  - `getBuildingColor` of `Building.svelte`;
  - `PlayerStateDto` in `interfaces.ts`.
- **A move that is not allowed is refused the engine's usual way** (handled false, a message), never by an exception. `InitializeImpl` of a handler runs before `Validate`, and also when a rollback replays stored actions without validation: nothing added to one may throw.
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
- **Solo rule tests stay deterministic.** In a solo Lost Fleet rule test the Automa explores and covers ships on its own turns, and such tests were flaky in slices 4b and 4c. This plan's solo rule tests read the game after its setup, or after the first round's income. A test that plays turns beyond that uses the Hadsch Hallas as the Automa or an arranged deck.
- **A task's own check is the commands its steps name.**
  - Tasks 1 to 6 change the engine or the server, so their check is the whole Rules, Engine and Server suites, each started with `timeout 30m` in front, with slice 6's filters: `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "Status!=KnownBug"`, `timeout 30m dotnet test ./Backend/Test/Engine.Test/ --filter "Category!=LocalSupabase"` (three classes of that trait use the shared Supabase stack) and `timeout 30m dotnet test ./Backend/Test/Server.Test/`. That is on purpose: these tasks touch the making of every player's state, the order of the setup and the cost of every mine, and only a full run shows a base rule test or a recording's replay that they disturb.
  - The `dev-flow` skill asks for the side's narrow command per task; the controller accepted the full runs knowingly, as in slices 5 and 6.
  - Nobody runs the `local-ci` skill before the last task.
- **Every commit is made on `feat/lost-fleet-new-factions-ground`.** Its message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below). Never pass `--no-gpg-sign` or `--no-verify`.
- **Rule tests and the checklist.**
  - One row of `Backend/Test/Rules.Test/CHECKLIST.md` per rule, in a new table `### New factions` placed after the table `### Base factions` (slice 6's), with ids `LF-FACTION-01` to `LF-FACTION-22`. Task 1 writes the whole table, every row `not-implemented`, and each task flips its rows to `tested`.
  - The existing rows `LF-PLANET-10`, `LF-PLANET-11` and `LF-SHIP-13` (all `not-implemented` today) become `tested` in Task 3.
  - As checked on 2026-12-04, the part "The Lost Fleet" ends with slice 6's table `### Base factions` (LF-BASE-01 to 10), the last table of the file, and no id `LF-FACTION-NN` exists. If one exists when Task 1 starts, continue after its last row, shift every id of this plan by the same amount and say so in the report.
  - Expected values come from the rulebook (`LF p.N`, `RB p.N`) and the pictures (`LF art <path>`), never from the engine.
  - Tests go in `Backend/Test/Rules.Test/LostFleet/` with `[Trait("Rule", id)]`. A test that is not a rule carries `[Trait("Kind", "Other")]`.
  - Games come from `RuleGame.StartLostFleet` or `StartLostFleetSolo`. Never call `BoardShape` on a Lost Fleet map.
- **Shell and code style.** Shell commands run from the repository root unless a step says otherwise. C# files use tabs. Comments say why, in plain English.
- **What the robot runs of slices 4e to 6 taught** (2026-12-04):
  - `walk.mjs` exits 1 at 06-round's live check 2 on every 2-player game, base and Lost Fleet alike, as on main: judge a 2-player game by its steps.
  - A whole 2-player game that ends then fails `13-refused.mjs` with "Local Supabase is not running", because `npx supabase status` cannot resolve its module on this machine: a game that printed `walk: ENDED` is what such a step proves.
  - A solo walk empties `.walk/` when it starts: take 2-player screenshots after the last solo walk.
  - `UPDATE_SNAPSHOTS=1` rewrites the line endings of every other recording's snapshots: restore those, and commit only the recordings the task names.
  - `pnpm rules:coverage` on Windows compares backslash paths with the rows' forward slashes, so it lists every member as unlisted: compare member lists by hand, as 4e to 6 did.
  - **Two known bugs lie outside this part** (slice 5's whole-game runs, owner notified). An owed move can be soft-locked: the conversions offered beside an owed move can spend the Q.I.C. its range needed, and the move then has no hex and cannot be given up. And the owed mine of the T F Mars' terraforming action (space 2-3) can be unpayable.
  - A whole solo game may stall on either bug, and the walk's no-progress guard stops it (five refused or unchanged steps in a row). Such a stop is an environment-class stop, not this part's failure: the report quotes the log's last lines and names which of the two it was.
  - A stall at a new faction's starting structure, or at a cost a new faction pays, is this part's.

## The rules of this part (LF p.7, p.8, p.13; LF art Races/Boards_original, Races/Exploration, Boards/Overlays)

**What the four have in common (LF p.7).** "These 4 factions have the following things in common: They all begin the game with only 1 structure (Planetary Institute for the Tinkeroids; 1 mine for each of the other factions). They begin the game on an asteroid or protoplanet (see the "Build a Mine" action on page 10 for details on the new types of planet). They have no home planet; thus, just like the other factions, they must terraform any other asteroids and protoplanets in order to colonize them. There are two new sets of colored components for the new factions." And beside it: "Tinkeroids and Moweyds have nonstandard terraforming costs for base-game planets during play, and those get established after all factions are chosen in Setup. Essentially, 3 base-game planet types (which always includes their opponents' base-game types) will require 3 steps, and the others will require just 1."

**The terraforming board (LF p.8).** "Before anyone chooses factions, populate the Moweyds/Tinkeroids Terraforming board: Randomly fill the seven spaces 1-7 with 1 base-game Satellite cube of each color. This order determines the other planets for which the Moweyds and Tinkeroids must perform 3 terraforming steps, if they are not playing against 3 factions from the base game. After choosing factions, if both Tinkeroids and Moweyds were chosen, then for each base-game faction chosen, add a duplicate Satellite cube to its same space of the Terraforming board (see example below). After choosing factions, if anyone chose the Tinkeroids or Moweyds, then do the following: For each base-game faction someone is playing, take a Satellite cube of that faction's color from the Terraforming board and place it on any 1 of the 3 spaces of the Terraforming Steps area of your player board. In turn order, the Tinkeroids/Moweyds player(s) do the following: Until filled, for each remaining Terraforming Steps space you need to fill, take the first Satellite cube remaining on the Terraforming board." Example: "At the beginning of a 3-player game, they draw the color order. Player 1 chooses the Tinkeroids, player 2 chooses the Bescods and player 3 chooses the Moweyds. Gray (the Bescods) is a type of planet that costs 3 terraforming steps for both new factions. The players who chose those factions both take a gray satellite, which they place on their Faction board. The Tinkeroids player then takes the blue and yellow satellites from the row of colors and places them on their Faction board. The Moweyds player takes the red and white satellites."

The colours name the planet types, as the base game's colour wheel does (RB p.2, p.20-21): blue Terra, brown Swamp, yellow Desert, red Oxide, gray Titanium, orange Volcanic, white Ice. The picture `Boards/Overlays/TerraformingBoard.webp` shows the Moweyds' card (turquoise) and the Tinkeroids' card (pink), each with "3 steps", the opponents' face and "+", over the spaces 1 to 7.

**Placing your initial structures (LF p.8).** "This has 3 stages: 1) All players who have chosen a faction from the base game, with the exception of the Ivits: Place your 2 or 3 mines as usual. 2) All players who have chosen one of the factions in the expansion: Place your structure in turn order, going around clockwise from the first player. 3) The Ivits: Once all the other factions have placed their structures, place your Planetary Institute."

**The appendix (LF p.13).**
- "Tinkeroids. Starting Planet: Asteroid. Ability: You start the game with your Planetary Institute instead of 2 mines, which you place during the second stage of placement. When you terraform a standard planet, you will require 3 terraforming steps for 3 of the base-game planet types, and 1 terraforming step for the other base-game planet types (see "Choosing Your Faction" on page 7). Making a Gaia planet habitable costs you 2 Q.I.C.s." (The tinkering tiles and the institute: part 7d.)
- "Darkanians. Starting Planet: Asteroid. Ability: You start the game with 1 mine instead of 2, which you place during the second stage of placement. Making a standard planet habitable costs you 1 terraforming step, and making a Gaia planet habitable costs 2 Q.I.C.s." (The institute: part 7b.)
- "Moweyds. Starting Planet: Protoplanet. Ability: You start the game with 1 mine instead of 2, which you place during the second stage of placement. You start the game with an Exploration Shuttle on T F Mars. When terraforming a standard planet, you will require 3 terraforming steps for 3 of the base-game planet types, and 1 terraforming step for the other base-game planet types." (The power rings: part 7c.)
- "Space Giants. Starting Planet: Protoplanet. Ability: You start the game with 1 instead of 2 mines, which you place during the second stage of placement. When terraforming a standard planet, you require 2 terraforming steps. You have (on the Exploration board) 1 "Build a Mine" action with 2 free terraforming steps. Making a Gaia planet habitable costs 2 Q.I.C.s." (The special action and the institute: part 7b.)

**The numbers of the four faction boards** (`LF art Races/Boards_original/<faction>.webp`, read by the author with the Read tool). The boards print values before the bonus of a starting level 1: the base boards agree (`Geodens.webp` prints 4 ore and the table holds 4; Terraformation level 1 adds 2 at setup; SETUP-20, SETUP-22, SETUP-23). The Darkanians' and the Moweyds' pictures (1114 x 635) are cut just above the faction name: their resource track is missing.

| | Darkanians | Tinkeroids | Moweyds | Space Giants |
|---|---|---|---|---|
| Picture | 1114 x 635, cut | 2000 x 1267, whole | 1114 x 635, cut | 2000 x 1267, whole |
| Colour of the board | pink | pink | turquoise | turquoise |
| Credits / ore / knowledge (the track) | **unreadable** | 15 / 4 / 2 | **unreadable** | 15 / 6 / 3 |
| Q.I.C. printed under the name | 1 | 1 | 2 | 1 |
| Research at level 1 | Navigation and Economy | Science | Gaia Project (its Gaiaformer) | Navigation |
| Q.I.C. at the start (with the bonus of a level 1) | 2 | 1 | 2 | 2 |
| Power: area I / II / III | 4 / 2 / 0 | 4 / 2 / 0 | 4 / 4 / 0 | 4 / 4 / 0 |
| A Gaia planet costs | 2 Q.I.C. | 2 Q.I.C. | 1 Q.I.C. | 2 Q.I.C. |
| Terraforming column | 1 step on the whole wheel | "3" with "+" and three square spaces, then 1 step | as the Tinkeroids' | 2 steps on the whole wheel |
| Planetary institute's income | 4 power, 1 power token | 4 power, 1 power token | 4 power, 1 power token | **6** power, 1 power token |

**The rest of all four boards** is the base boards' (compared with `Boards_original/Terrans.webp`):
- **Mines:** a mine costs 2 credits and 1 ore. The mine track gives 1 ore printed (the base income) and then, per mine placed, 1, 1, nothing, 1, 1, 1, 1, 1.
- **Trading stations:** cost 3 credits (6 beside another's) and 2 ore; income 3, 4, 4, 5 credits.
- **Research labs:** cost 5 credits and 3 ore; 1 knowledge printed (the base income), then 1, 1, 1 knowledge.
- **The academies:** cost 6 credits and 6 ore; the left one gives 2 knowledge, the right one the Q.I.C. action.
- **The planetary institute:** costs 6 credits and 4 ore.
- **The free actions:** the same column as the base boards.

**The Exploration boards** (`LF art Races/Exploration/<faction>.webp`, 159 x 443):
- All four ask 5 VP for a shuttle.
- The Space Giants' board shows a red octagon with two terraforming steps: their special action, part 7b.
- The Moweyds' board shows two shuttle spaces (one marked "3-4") and, below, a box with the T F Mars' emblem: the shuttle they start with.
- The Darkanians' and the Tinkeroids' boards show nothing else.

**The board the tests play on** (`Boards.LostFleet(2)`, every sector unrotated; Task 3 states these hexes in a test, so a change of the board fails there):
- **Starting hexes for new factions:** the asteroids on `I2-0` and `I6-0` and the protoplanet on `I4-0` are the defaults Task 3 gives them.
- **The ships:** the Twilight is on `I1-0`, the T F Mars on `I3-0`, the Eclipse on `I5-0`. The solo board of `Boards.LostFleet(1)` and of `lost-fleet-solo-planets.json` has the Rebellion on `I1-0`, and the same `I2-0`, `I4-0` and `I6-0`.
- **The base factions' defaults:** the Terrans on `1-7` and `3-16`, the Xenos on `1-8`, `2-10` and `3-18`.

**Author's calls** (the rulebook is silent). **For the owner to confirm:**
1. **The new factions get the bonus of their starting levels.** It is the same as a base faction's (RB p.6, SETUP-20 and 21): Navigation 1 adds 1 Q.I.C. at setup (the Darkanians, the Space Giants), Gaia Project 1 unlocks one Gaiaformer (the Moweyds), Economy 1 is an income of 2 credits and 1 power (the Darkanians), and Science 1 an income of 1 knowledge (the Tinkeroids).
2. **The Moweyds' starting shuttle** is one of their shuttles (2 in a game of 2 players, the solo game included; 3 with 3 or 4). It stands on the T F Mars' lowest free space (space 2 when the Automa explored the T F Mars at setup) from the moment their mine is placed. It costs no VP, charges no power and records an event as any shuttle does. Without a T F Mars in play (no game can be created so today) they start without it.
3. **The terraforming row is drawn in every Lost Fleet game,** with or without the Moweyds and the Tinkeroids, as LF p.8 draws it "before anyone chooses factions". It is stored on the board and is not shown before part 7c.
4. **How the three-step types are filled.** The Automa's faction counts as a base faction (the spec's call). "Turn order" is the turn order of the setup. With both factions in the game, each takes the colour of every base faction (the duplicate cubes). The rule "take the first cube remaining" skips the colours of the base factions, whose cubes have left the row.
5. **The order of the first structures.**
   - The Xenos' third mine closes stage 1, as it does today: "your 2 or 3 mines as usual".
   - Stage 2 runs in turn order from the first player. In a solo game the Automa, a base faction, places in stage 1, so the person with a new faction places after the Automa's two mines.
   - Then the last player in turn order chooses the first round booster, as today.
6. **The Tinkeroids' starting institute** is built in stage 2 like a mine: no cost, no power to others. It gives its income (4 power and 1 power token) from round 1, as the Ivits' starting institute does.
7. **A new faction's starting structure gives nothing on its planet.** The starting structure on a protoplanet gives no VP and on asteroids uses up no Gaiaformer (LF-PLANET-10, 11: they are no "Build a Mine" action). It adds the planet's type to the faction's planet types, as any starting mine does.
8. **Unpickable until finished.** The new factions stay out of every draw and picker until the part that finishes them (a component set). Until then only a dictated setup in development brings them into a game.
9. **The colours on the website.** Pink is `#C8478F` and turquoise `#1FA3A8`: saturated as the base colours are, and close to the pieces of `Races/Buildings/MI_pink.webp` (about `#A26280`) and `MI_turquoise.webp` (about `#66ADAE`). The server's colour names are `pink` and `turquoise`, as the pictures' files are named.
10. **The Darkanians' and the Moweyds' boards on the website** (the pictures are cut).
    - **What is drawn.** Each is drawn over the whole board of its pair (the Tinkeroids' under the Darkanians', the Space Giants' under the Moweyds'). The pair's resource track shows above the cut picture, and the tokens are drawn on it.
    - **Why it fits.** The author measured the fit: the cut picture, scaled to 2000 across, matches its pair's board from row 120 of 1267 down (correlation 0.91 and 0.87).
    - **What is wrong.** The track's printed starting marks are the pair's.
    - **When it changes.** The overlay is redone when the owner's scans arrive.
11. **Nothing of the new factions' play is shown before its part.** No special action, institute action, ring, tile, or terraforming board in the pickers appears until its part, and none of them can be offered, since the factions cannot be picked.
12. **A new faction's mine on asteroids or a protoplanet during the game** follows the rules every faction follows (LF p.7: "just like the other factions"): a Gaiaformer for asteroids, 3 steps and 6 VP for a protoplanet. Their own terraforming numbers apply to the seven standard types only.

**Open questions for the owner** (a fallback is in the plan; see the notes file):
1. The Darkanians' and the Moweyds' starting credits, ore and knowledge (Task 2).
2. Whether the Darkanians' second starting level (Economy beside Navigation), read from the picture, is right: the other implementation's ledger agrees.
3. The colours of call 9.

Not in this part: the abilities and institutes of the four, their pickers, the terraforming board on the website (parts 7b to 7d); 3 and 4 seats (slice 9).

## Review Focus

1. **Nothing changes for the base factions.** A base game, and a Lost Fleet game of base factions, start, place and pay exactly as before: the order of the first structures (SETUP-26 and 27, the Xenos third, the Ivits last, a solo person with the Ivits after the Automa) and the first placer, whichever way the factions came (drawn, dictated, chosen, won in an auction). Tests in Tasks 1, 2, 3 and 4; the recordings in every task.
2. **The new factions cannot be picked.** They are in no draw, no picker offer, no auction and no random faction; a dictated setup brings them only into a Lost Fleet game; two of a colour are refused. Tests in Tasks 1 and 6.
3. **The numbers come from the pictures,** not the engine. Every value of the table above is in a test: resources, power, levels and their bonuses, the Moweyds' Gaiaformer, the incomes, the institute's 6 power of the Space Giants. Tests in Tasks 2 and 4.
4. **The placing order of LF p.8 and the starting structures.** The base factions first, the new ones in turn order, the Ivits last. Each structure goes on its own planet type, the Tinkeroids' institute included. Nothing is gained on a protoplanet and no Gaiaformer is used on asteroids. The Moweyds' shuttle is on the T F Mars with nothing charged. The page offers exactly the hexes the engine takes. Tests in Tasks 3 and 6.
5. **The terraforming board.** The LF p.8 example, every base faction's colour first (the Automa's included), the fill in turn order, both new factions together. Then the steps and Gaia costs a new faction pays on each kind of planet, with the cost the page shows equal to what the engine takes. Tests in Tasks 4, 5 and 6.

---

### Task 1: The four factions in the enum, the catalog and the colours

**Commit rule:** commit on `feat/lost-fleet-new-factions-ground` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

Follow the `api-contract` skill: both sides of the contract in this task's commit.

**Files:**
- Modify: `Backend/Libraries/Engine/Enums/Race.cs`, `Logic/Catalog/ComponentSet.cs`, `Logic/Catalog/GameCatalog.cs`, `Logic/Utils/RaceUtils.cs` (`GetColor`), `Commands/DictatedSetupValidator.cs` (`ValidateFactions`)
- Modify: `Frontend/Web/src/lib/dto/enums.ts`, `src/lib/utils/race-utils.ts`, `src/lib/utils/localization.ts`, `src/lib/game-page/game-board/map/hex/Building.svelte`
- Modify: `Backend/Test/Rules.Test/CHECKLIST.md`, `Backend/Test/Rules.Test/LostFleet/CatalogTests.cs`, `Backend/Test/Rules.Test/Variants/DictatedSetupTests.cs`, `Backend/Test/Engine.Test/Logic/Utils/RaceUtilsTests.cs` (Step 5)

**Interfaces:**
- Consumes: `GameCatalog.Factions` and its five callers (none changes); `RaceUtils.GetColor`.
- Produces:

```csharp
// Enums/Race.cs (add `using GaiaProject.Engine.Logic.Catalog;`): appended after Itars
		// The Lost Fleet's four factions (LF p.13). They stay in the set LostFleetUnfinished, which no draw, picker or
		// auction offers, until the part of slice 7 that finishes a faction's abilities moves it to the set LostFleet.
		[ComponentSet(ComponentSet.LostFleetUnfinished)]
		Darkanians = 15,
		[ComponentSet(ComponentSet.LostFleetUnfinished)]
		Tinkeroids = 16,
		[ComponentSet(ComponentSet.LostFleetUnfinished)]
		Moweyds = 17,
		[ComponentSet(ComponentSet.LostFleetUnfinished)]
		SpaceGiants = 18,

// Logic/Catalog/ComponentSet.cs: appended
		/// <summary>
		/// A component of the Lost Fleet that is not finished yet (slice 7's new factions, until their abilities exist): in no
		/// general draw and no picker; only a dictated setup of a Lost Fleet game may name it (GameCatalog.DictatableFactions).
		/// </summary>
		LostFleetUnfinished,

// Logic/Catalog/GameCatalog.cs
		/// <summary>
		/// The factions a dictated setup may name: the game's factions and, in a Lost Fleet game, those of LostFleetUnfinished,
		/// which only the development server's dictated setups bring into a game (the robot, the rule tests).
		/// </summary>
		public static IReadOnlyList<Race> DictatableFactions(Expansion expansion);
```

  - `DictatableFactions`: `Factions(expansion)`, plus, when `expansion == Expansion.LostFleet`, the members of `Race` whose set is `LostFleetUnfinished`, in the order of the enum. Add it through `Members<T>`: a private `Of(new[] { ComponentSet.LostFleetUnfinished })` list kept beside `ByExpansion`, never a second reflection per call. `SetsInPlay` and `SetsOnShips` do not change, so `InPlay`, `IsInPlay` and `Factions` stay as they are.
  - `RaceUtils.GetColor`: `Race.Darkanians => "pink"`, `Race.Tinkeroids => "pink"`, `Race.Moweyds => "turquoise"`, `Race.SpaceGiants => "turquoise"`. `RandomizeRaces` groups by colour and reads `Factions`, so nothing else changes there.
  - `DictatedSetupValidator.ValidateFactions`: `var inPlay = GameCatalog.DictatableFactions(options.Expansion);` and nothing else. Its colour check now also refuses two pink or two turquoise factions.
  - Website, `enums.ts`: `Darkanians, Tinkeroids, Moweyds, SpaceGiants,` appended after `Itars`.
  - Website, `race-utils.ts`: `raceNames` gains `[15, "Darkanians"]`, `[16, "Tinkeroids"]`, `[17, "Moweyds"]`, `[18, "SpaceGiants"]`; these are the names of the pictures' files. `raceColors` gains `[15, "#C8478F"]`, `[16, "#C8478F"]`, `[17, "#1FA3A8"]`, `[18, "#1FA3A8"]`.
  - Website, `localization.ts` `races`: `[Race.Darkanians, 'Darkanians']`, `[Race.Tinkeroids, 'Tinkeroids']`, `[Race.Moweyds, 'Moweyds']`, `[Race.SpaceGiants, 'Space Giants']`.
  - Website, `Building.svelte` `getBuildingColor`: `case Race.Darkanians: case Race.Tinkeroids: return 'pink';` and `case Race.Moweyds: case Race.SpaceGiants: return 'turquoise';`. The pictures `Races/Buildings{,_map}/<piece>_pink.webp`, `_turquoise.webp` and `Markers/Shuttles/pink.webp`, `turquoise.webp` exist.

- [ ] **Step 0:** `.rulebook/lost-fleet.txt` is already made on this machine; make it with the header's command only if it is missing.
- [ ] **Step 1: Add the checklist table**, after the table `### Base factions`. Every row starts `not-implemented`; the task named in the last column flips it to `tested` (that column is this plan's, not the file's: leave it out of the file).

```markdown
### New factions

| Id | Rule | Source | Status |
|----|------|--------|--------|
| LF-FACTION-01 | The new factions come in two colours: the Darkanians and the Tinkeroids are pink, the Moweyds and the Space Giants turquoise; the two of a colour share a faction board, so a game holds at most one of them | LF p.7; LF p.16; LF art Races/Boards_original | not-implemented |
| LF-FACTION-02 | The Darkanians start with 15 credits, 7 ore, 3 knowledge and 2 Q.I.C., at level 1 of Navigation and of Economy, with 4 power tokens in area I and 2 in area II | LF art Races/Boards_original/Darkanians.webp (cut: credits, ore and knowledge from the other implementation, for the owner to confirm); RB p.6 | not-implemented |
| LF-FACTION-03 | The Tinkeroids start with 15 credits, 4 ore, 2 knowledge and 1 Q.I.C., at level 1 of Science, with 4 power tokens in area I and 2 in area II | LF art Races/Boards_original/Tinkeroids.webp; RB p.6 | not-implemented |
| LF-FACTION-04 | The Moweyds start with 15 credits, 6 ore, 5 knowledge and 2 Q.I.C., at level 1 of Gaia Project with its Gaiaformer, with 4 power tokens in area I and 4 in area II | LF art Races/Boards_original/Moweyds.webp (cut: credits, ore and knowledge from the other implementation, for the owner to confirm); RB p.6 | not-implemented |
| LF-FACTION-05 | The Space Giants start with 15 credits, 6 ore, 3 knowledge and 2 Q.I.C., at level 1 of Navigation, with 4 power tokens in area I and 4 in area II | LF art Races/Boards_original/SpaceGiants.webp; RB p.6 | not-implemented |
| LF-FACTION-06 | A new faction's income is its board's: 1 ore and 1 knowledge, the ore of its mines, and the income of its starting levels | LF art Races/Boards_original; RB p.10 | not-implemented |
| LF-FACTION-07 | A new faction's planetary institute gives 4 power and 1 power token, the Space Giants' 6 power and 1 power token | LF art Races/Boards_original | not-implemented |
| LF-FACTION-08 | The Darkanians and the Tinkeroids start on an asteroid, the Moweyds and the Space Giants on a protoplanet; another planet is refused | LF p.7; LF p.13 | not-implemented |
| LF-FACTION-09 | The Tinkeroids start with their planetary institute, the other three with 1 mine | LF p.7; LF p.13 | not-implemented |
| LF-FACTION-10 | The first structures are placed in 3 stages: the base factions except the Ivits place their 2 or 3 mines as usual, then the new factions place their structure in turn order from the first player, then the Ivits their planetary institute | LF p.8 | not-implemented |
| LF-FACTION-11 | Making a standard planet habitable costs the Darkanians 1 terraforming step | LF p.13; LF art Races/Boards_original/Darkanians.webp | not-implemented |
| LF-FACTION-12 | Making a standard planet habitable costs the Space Giants 2 terraforming steps | LF p.13; LF art Races/Boards_original/SpaceGiants.webp | not-implemented |
| LF-FACTION-13 | Making a Gaia planet habitable costs the Darkanians, the Tinkeroids and the Space Giants 2 Q.I.C., the Moweyds 1 | LF p.13; LF art Races/Boards_original | not-implemented |
| LF-FACTION-14 | The Moweyds and the Tinkeroids need 3 terraforming steps for the three standard planet types of their board and 1 step for the other four | LF p.7; LF p.13 | not-implemented |
| LF-FACTION-15 | The terraforming board's row of seven colours is laid at random before the factions are chosen | LF p.8 | not-implemented |
| LF-FACTION-16 | The Moweyds and the Tinkeroids take the colour of every base faction in the game, then, in turn order, fill their three spaces with the first colours left on the row; with both in the game each takes every base faction's colour | LF p.8 | not-implemented |
| LF-FACTION-17 | The Darkanians' planetary institute: the first time they colonize a planet in a space or deep-space sector they gain 2 credits and 1 knowledge; interspace tiles are no sectors | LF p.13 | not-implemented |
| LF-FACTION-18 | The Space Giants' special action, once a round: one "Build a Mine" with 2 free terraforming steps, a third paid in ore if needed | LF p.11; LF p.13; LF art Races/Exploration/SpaceGiants.webp | not-implemented |
| LF-FACTION-19 | The Space Giants' planetary institute gives one tech tile of their choice at once, by the rules of "Upgrade Existing Structures", once | LF p.13 | not-implemented |
| LF-FACTION-20 | The Moweyds' planetary institute: once a round, as an action, a power ring on a planet of theirs without one; the structure's power value rises by 2 | LF p.13 | not-implemented |
| LF-FACTION-21 | The Tinkeroids choose one of their tinkering tiles at the start of each round, three for rounds 1-3 and three for rounds 4-6, each used once and removed at the end of its round | LF p.13; LF art Races/Tinkering | not-implemented |
| LF-FACTION-22 | The Tinkeroids' planetary institute: once a round, the action of their current tinkering tile as an action | LF p.13 | not-implemented |
```

  Which task flips which row: LF-FACTION-01 in Task 1; 02 to 05 in Task 2; 08, 09 and 10 in Task 3; 06, 07, 11, 12 and 13 in Task 4; 14, 15 and 16 in Task 5. Rows 17 to 22 stay `not-implemented` (parts 7b to 7d).

- [ ] **Step 2: Write the failing tests.**
  - `CatalogTests`, `[Trait("Kind", "Other")] TheNewFactionsAreInNoDrawYet`:
    - `GameCatalog.Factions(Expansion.LostFleet)` holds 14 factions, none of the four;
    - `GameCatalog.Factions(Expansion.None)` the same 14;
    - `GameCatalog.DictatableFactions(Expansion.LostFleet)` holds the 18, the four last in this order: Darkanians, Tinkeroids, Moweyds, Space Giants;
    - `DictatableFactions(Expansion.None)` holds the 14;
    - `ABaseGameIsSetUpFromTheBaseComponents(typeof(Race), 15)` still passes unchanged.
  - `CatalogTests`, `[Trait("Rule", "LF-FACTION-01")] TheNewFactionsArePinkAndTurquoise`: the colour of the Darkanians equals the Tinkeroids', the Moweyds' equals the Space Giants', and the two colours differ from each other and from every base faction's.
  - `DictatedSetupTests.IllegalSetups()`, three rows (LF-FACTION-01 is tested by the third):
    - `"a new faction in a base game"`, `new DictatedSetup { Factions = new[] { Race.Darkanians, Race.Terrans } }`, `Options()`, 2, `"Darkanians is not one of the game's factions."`;
    - `"two pink factions"`, `{ Race.Darkanians, Race.Tinkeroids }`, `LostFleetOptions()`, 2, `"share a faction board"`;
    - `"two turquoise factions"`, `{ Race.Moweyds, Race.SpaceGiants }`, `LostFleetOptions()`, 2, `"share a faction board"`.
  - Mark LF-FACTION-01's test: put `[Trait("Rule", "LF-FACTION-01")]` on a new `[Fact] TwoFactionsOfANewColourAreRefused` in `DictatedSetupTests`. It runs the two colour rows through the same assertion as `AnIllegalSetupIsRefusedWithItsReason` (the theory itself is `Kind=Other`).
  - Run `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "FullyQualifiedName~CatalogTests|FullyQualifiedName~DictatedSetupTests"`: the new tests fail to compile or fail.
- [ ] **Step 3: Implement** the engine part as above.
- [ ] **Step 4: Mirror on the website**, then `cd Frontend/Web && pnpm check && pnpm build`: 0 errors.
- [ ] **Step 5: Run the suites.** `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "Status!=KnownBug"`, `timeout 30m dotnet test ./Backend/Test/Engine.Test/ --filter "Category!=LocalSupabase"` and `timeout 30m dotnet test ./Backend/Test/Server.Test/`: every case the filters select passes (the filters leave out the known-bug rule tests, which CI skips too, and the three `Engine.Test` classes of trait `Category=LocalSupabase`, which use the shared local stack). `Engine.Test`'s `RaceUtilsTests.InitialResearchStep` walks every member of `Race`, and `GetInitialResearchStep` throws `KeyNotFoundException` for the four, which have no board numbers before Task 2. Make its loop skip them (`if (race is Race.None or Race.Darkanians or Race.Tinkeroids or Race.Moweyds or Race.SpaceGiants) continue;`), with the comment `// their board numbers come in slice 7a's Task 2, which rewrites this test`.
- [ ] **Step 6: Commit.**

```bash
git add Backend/Libraries/Engine Backend/Test Frontend/Web/src
git commit -m "feat: the four new factions exist in pink and turquoise, in no draw yet" -m "<co-author line>"
```

---

### Task 2: The numbers of the four faction boards

**Commit rule:** commit on `feat/lost-fleet-new-factions-ground` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

**The cut boards (the controller's ruling, 2026-12-04):** this task goes ahead with the fallback values below; the owner will be asked, and a later answer that differs changes the two table entries and the two tests. The values of the other implementation's ledger (boardgamers/gaia-project, `docs/lost-fleet/RULES_CLARIFICATIONS.md`): **Darkanians 15 credits, 7 ore, 3 knowledge; Moweyds 15 credits, 6 ore, 5 knowledge**. They are provisional, flagged in three places:
- the rows LF-FACTION-02 and 04 name as their source "LF art Races/Boards_original/<faction>.webp (cut: credits, ore and knowledge from the other implementation, for the owner to confirm)";
- each of their two tests carries the comment `// the owner to confirm: the picture is cut above the resource track`;
- the report lists both rows as provisional.

**Files:**
- Modify: `Backend/Libraries/Engine/Logic/Utils/RaceUtils.cs` (`HardcodedValuesForRaces`, `GetInitialResearchStep` → `GetInitialResearchSteps`), `Logic/Utils/Factory.cs` (`InitialResources`, `GetInitialResearchAdvancements`, `InitialGaiaformerState`), `Logic/Utils/IncomeUtils.cs` (`GetBaseIncomes`, `FromBuildings`)
- Modify: `Backend/Test/Engine.Test/Logic/Utils/RaceUtilsTests.cs`; `Backend/Test/Rules.Test/CHECKLIST.md`; Create: `Backend/Test/Rules.Test/LostFleet/NewFactionStartTests.cs`

**Interfaces:**
- Consumes: `RuleGame.StartLostFleet(params Race[])`; `RaceSteps.ExpectResources`, `ExpectStartingPower`; Task 1's `DictatableFactions`.
- Produces:

```csharp
// Logic/Utils/RaceUtils.cs: replaces GetInitialResearchStep (and its `default` throw)
		/// <summary>
		/// The research areas the faction board shows at level 1, in the order of the board: none, one, or for the Darkanians
		/// two, Navigation and Economy (LF art Races/Boards_original/Darkanians.webp).
		/// </summary>
		public static IReadOnlyList<ResearchTrackType> GetInitialResearchSteps(Race race)
		{
			var raceValues = HardcodedValuesForRaces[race];
			return StartingLevelFeatures.Where(f => raceValues[f.Feature] == 1).Select(f => f.Track).ToList();
		}

		private static readonly (Feature Feature, ResearchTrackType Track)[] StartingLevelFeatures =
		{
			(Feature.InitialTerraformationSteps, ResearchTrackType.Terraformation),
			(Feature.InitialNavigationSteps, ResearchTrackType.Navigation),
			(Feature.InitialArtificialIntelligenceSteps, ResearchTrackType.ArtificialIntelligence),
			(Feature.InitialGaiaformationSteps, ResearchTrackType.Gaiaformation),
			(Feature.InitialEconomySteps, ResearchTrackType.Economy),
			(Feature.InitialScienceSteps, ResearchTrackType.Science),
		};
```

  - **The four entries of `HardcodedValuesForRaces`.** They go after `Race.Itars`'s, in the same shape and order of features. The features every entry shares: `InitialTerraformingCost` 3, `InitialNavigationRange` 1, `BaseCreditsIncome` 0, `BaseOresIncome` 1, `BaseKnowledgeIncome` 1, `BaseQicIncome` 0, `BasePowerIncome` 0, `BasePowerTokensIncome` 0, every `Initial...Steps` not named below 0, and `InitialPowerBowl3` 0. The rest:

| | Darkanians | Tinkeroids | Moweyds | Space Giants |
|---|---|---|---|---|
| `InitialNavigationSteps` | 1 | 0 | 0 | 1 |
| `InitialEconomySteps` | 1 | 0 | 0 | 0 |
| `InitialScienceSteps` | 0 | 1 | 0 | 0 |
| `InitialGaiaformationSteps` | 0 | 0 | 1 | 0 |
| `InitialCredits` / `InitialOres` / `InitialKnowledge` | 15 / 7 / 3 (provisional) | 15 / 4 / 2 | 15 / 6 / 5 (provisional) | 15 / 6 / 3 |
| `InitialQic` (printed; the code adds the Navigation bonus) | 1 | 1 | 2 | 1 |
| `InitialPowerBowl1` / `InitialPowerBowl2` | 4 / 2 | 4 / 2 | 4 / 4 | 4 / 4 |

  - **`Factory`** reads the list. `InitialResources`: the bonus ore is `(steps.Contains(Terraformation) ? 2 : 0) + (isGleen ? 1 : 0)`, and the bonus Q.I.C. is `(steps.Contains(ArtificialIntelligence) ? 1 : 0) + (steps.Contains(Navigation) && !isGleen ? 1 : 0)`. That is the same arithmetic as today for one area, summed over the list. `GetInitialResearchAdvancements`: `Steps = steps.Contains(val) ? 1 : 0`. `InitialGaiaformerState`: `steps.Contains(Gaiaformation) && index == 0`.
  - **`IncomeUtils`.** `GetBaseIncomes` uses `steps.Contains(Economy)` and `steps.Contains(Science)`. In `FromBuildings`, the institute's `PowerIncome` is `Power = race == Race.SpaceGiants ? 6 : 4`, with the comment `// LF art Races/Boards_original/SpaceGiants.webp: their institute charges 6 power`. `powerTokensFromPlanetaryInstitutes` gains `{ Race.Darkanians, 1 }`, `{ Race.Moweyds, 1 }`, `{ Race.SpaceGiants, 1 }` and `{ Race.Tinkeroids, 1 }`.

- [ ] **Step 1: Write the failing tests.**
  - **`Engine.Test` `RaceUtilsTests`.** `InitialResearchStep` becomes `InitialResearchSteps` over every member but `None`. It asserts the lists:
    - Geodens `[Terraformation]`; Ambas and Gleens `[Navigation]`; Xenos `[ArtificialIntelligence]`; Bal T'aks and Terrans `[Gaiaformation]`; Hadsch Hallas `[Economy]`; Nevlas `[Science]`;
    - Bescods, Firaks, Itars, Ivits, Lantids and Taklons `[]`;
    - Darkanians `[Navigation, Economy]`; Tinkeroids `[Science]`; Moweyds `[Gaiaformation]`; Space Giants `[Navigation]`;
    - the test's own `switch` keeps its `default: throw` for a member it does not list, so a fifth new faction fails it until listed.
  - **`NewFactionStartTests`** (`Rules.Test/LostFleet`). A game made by `RuleGame.StartLostFleet(faction, Race.Terrans)`, read before any setup move:
    - `[Trait("Rule", "LF-FACTION-02")] TheDarkaniansStartWithTheirBoard`:
      - `ExpectResources(g, Race.Darkanians, ore: 7, credits: 15, knowledge: 3, qic: 2)` (provisional: the comment `// the owner to confirm: the picture is cut above the resource track`); the Q.I.C. is 1 printed and 1 from Navigation's level 1 (RB p.6);
      - `ExpectStartingPower(g, Race.Darkanians, 4, 2, 0)`;
      - level 1 in Navigation and in Economy and 0 elsewhere, checked track by track (`RaceSteps.ExpectResearchLevels` takes one area only);
      - no Gaiaformer unlocked (`Gaiaformers.Count(gf => gf.Unlocked) == 0`).
    - `[Trait("Rule", "LF-FACTION-03")] TheTinkeroidsStartWithTheirBoard`: ore 4, credits 15, knowledge 2, Q.I.C. 1; power 4 / 2 / 0; `ExpectResearchLevels(g, Race.Tinkeroids, ResearchTrackType.Science)`; no Gaiaformer.
    - `[Trait("Rule", "LF-FACTION-04")] TheMoweydsStartWithTheirBoard`: ore 6, credits 15, knowledge 5 (provisional, with the same comment); Q.I.C. 2; power 4 / 4 / 0; `ExpectResearchLevels(..., ResearchTrackType.Gaiaformation)`; exactly one Gaiaformer unlocked and available (RB p.6: the bonus of Gaia Project's level 1).
    - `[Trait("Rule", "LF-FACTION-05")] TheSpaceGiantsStartWithTheirBoard`: ore 6, credits 15, knowledge 3, Q.I.C. 2; power 4 / 4 / 0; `ExpectResearchLevels(..., ResearchTrackType.Navigation)`; no Gaiaformer.
    - Each test's first lines are a comment naming the picture and the numbers read from it, as the table of this plan gives them.
  - Run `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "FullyQualifiedName~NewFactionStartTests"`: they fail, because creation throws a `KeyNotFoundException` for the new races.
- [ ] **Step 2: Implement.** Flip LF-FACTION-02 to 05 to `tested`; rows 02 and 04 keep their provisional source note.
- [ ] **Step 3: Run the suites.** `timeout 30m dotnet test ./Backend/Test/Engine.Test/ --filter "Category!=LocalSupabase"`, `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "Status!=KnownBug"` and `timeout 30m dotnet test ./Backend/Test/Server.Test/`: every case passes, the base factions' SETUP-19 to 25 and every RACE- row unchanged.
- [ ] **Step 4: Commit.**

```bash
git add Backend/Libraries/Engine Backend/Test
git commit -m "feat: the new factions start with the numbers of their faction boards" -m "<co-author line>"
```

---

### Task 3: The first structures: the starting planet, the structure and the order of LF p.8

**Commit rule:** commit on `feat/lost-fleet-new-factions-ground` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

**Files:**
- Create: `Backend/Libraries/Engine/Logic/LostFleet/NewFactions.cs`, `Backend/Libraries/Engine/Logic/Utils/SeatedFaction.cs`, `Backend/Libraries/Engine/Logic/Utils/StartingPlacement.cs`
- Modify: `Logic/ActionHandlers/Setup/PlaceInitialStructureActionHandler.cs` (remove `DetermineNextPlayer`), `AutomaSetupActionHandler.cs`, `SelectRaceActionHandler.cs`, `BidForRaceActionHandler.cs`, `Logic/Utils/Factory.cs` (`InitialSetupPhase`)
- Modify: `Backend/Test/Rules.Test/Scenario/RuleGame.cs` (`SkipSetupWithDefaults`), `Scenario/Boards.cs` (`StartingHexes2P`, `DefaultStartingHexes`), `Scenario/FactionBoards.cs`; `CHECKLIST.md`; Create: `Backend/Test/Rules.Test/LostFleet/NewFactionSetupTests.cs`

**Interfaces:**
- Consumes: `BuildingDeployedEffect`, `HexColonizedEffect`, `IncomeVariationEffect`, `ShuttlePlacedEffect(Spaceship)`, `LostFleetRules.Ship(game, ship)`; `PlayerInGame.TurnOrder` (the state's `CurrentRoundTurnOrder`, else `InitialOrder`).
- Produces:

```csharp
// Logic/Utils/SeatedFaction.cs
	/// <summary>A player of the setup with the faction they play and their place in turn order.</summary>
	public readonly record struct SeatedFaction(string PlayerId, Race Race, int TurnOrder);

// Logic/LostFleet/NewFactions.cs
	/// <summary>
	/// What sets The Lost Fleet's four factions apart from the base game's (LF p.7, p.13; LF art Races/Boards_original): the
	/// one place that knows which factions are new and what they start on. Task 4 adds their terraforming.
	/// </summary>
	public static class NewFactions
	{
		public static bool IsNew(Race race);   // Darkanians, Tinkeroids, Moweyds, SpaceGiants
		/// <summary>LF p.13: asteroids for the Darkanians and the Tinkeroids, a protoplanet for the Moweyds and the Space Giants. They have no home planet (LF p.7).</summary>
		public static PlanetType StartingPlanetType(Race race);   // ArgumentOutOfRangeException for a base faction
	}

// Logic/Utils/StartingPlacement.cs
	/// <summary>The structures of the setup and the order they are placed in (RB p.19; LF p.8).</summary>
	public static class StartingPlacement
	{
		/// <summary>The planet type a faction places its starting structures on: its home type, or a new faction's starting type.</summary>
		public static PlanetType StartingPlanetType(Race race);
		/// <summary>The planetary institute for the Ivits (RB p.19) and the Tinkeroids (LF p.13), a mine for every other faction.</summary>
		public static BuildingType StartingStructure(Race race);
		/// <summary>
		/// One player id per structure, in the order they are placed (LF p.8). Stage 1: the base factions but the Ivits, a mine
		/// each in turn order, a second in reverse turn order, then the Xenos' third. Stage 2: the new factions, one structure
		/// each in turn order from the first player. Stage 3: the Ivits' planetary institute.
		/// </summary>
		public static IReadOnlyList<string> Order(IEnumerable<SeatedFaction> players);
		public static string First(IEnumerable<SeatedFaction> players);           // Order(players)[0]
		/// <summary>The player who places after the structure being placed now, whose effect is not applied yet; null after the last.</summary>
		public static string Next(GaiaProjectGame game);
	}
```

  - **`Order`** orders the players by `TurnOrder`; `b` is the base factions but the Ivits, `n` the new factions, `i` the Ivits. The list is `b` forward, `b` backward, the Xenos once more if among `b`, `n` forward, `i`.
  - **`Next`** builds the list from `game.Players` (`p.RaceId!.Value`, `p.TurnOrder`). `placed` is the sum over the players of `Buildings.Mines + (Buildings.PlanetaryInstitute ? 1 : 0)`, plus 1 for the structure being placed. It answers `placed < order.Count ? order[placed] : null`. The Automa's state counts its mines like a person's.
  - **`StartingPlanetType`** answers `NewFactions.IsNew(race) ? NewFactions.StartingPlanetType(race) : TerraformationUtils.GetRaceNativePlanetType(race)`.
  - **`PlaceInitialStructureActionHandler`.**
    - `HandleImpl` places `StartingPlacement.StartingStructure(race)`.
    - For the Moweyds it adds, after `IncomeVariationEffect` and only when `LostFleetRules.Ship(game, Spaceship.TFMars) != null`, `new ShuttlePlacedEffect(Spaceship.TFMars)`, with the comment `// LF p.13: the Moweyds start with a shuttle on the T F Mars; no exploration: no VP, no power (the author's call 2)`.
    - The next player is `StartingPlacement.Next(game)`; the branch after the last structure stays as it is.
    - `Validate` compares the hex with `StartingPlacement.StartingPlanetType(race)`. For a base faction its message stays word for word ("... because it is not of its native planet type."). For a new faction it is `$"The {race} start on a planet of type {type} (LF p.13), not {_targetHex.PlanetType}."`, where `type` is the starting type.
    - `DetermineNextPlayer` is deleted.
  - **`AutomaSetupActionHandler.PlaceStartingMine`:** `StartingPlacement.Next(game)`.
  - **`Factory.InitialSetupPhase`'s random branch:** `var first = StartingPlacement.First(players.Select(p => new SeatedFaction(p.Id, p.RaceId!.Value, p.TurnOrder)));`, then that player gets `ActionState.FromAction(ActionType.PlaceInitialStructure)`. The unused `orderedPlayers` locals of both branches go.
  - **`SelectRaceActionHandler`:** the first placer is `StartingPlacement.First(sortedPlayers.Select(p => new SeatedFaction(p.Id, p.Id == Player.Id ? action.Race : p.RaceId!.Value, p.TurnOrder)))`.
  - **`BidForRaceActionHandler`:** `StartingPlacement.First(auction.AvailableRaces.Select((race, k) => new SeatedFaction(race == action.Race ? action.PlayerId : auction.Auctions.Single(o => o.Race == race).PlayerId, race, k + 1)))`. The turn order of an auction is the race's place in `AvailableRaces` (`AuctionEndedEffect`).
  - **Tests:**
    - `FactionBoards.StartingPlanet(Race race)`: `HomePlanet` for a base faction, `PlanetType.Asteroids` for the Darkanians and the Tinkeroids, `PlanetType.Protoplanet` for the Moweyds and the Space Giants (LF p.13: the tests' own table, not the engine's).
    - `Boards.StartingHexes2P` gains `[PlanetType.Asteroids] = { "I2-0", "I6-0" }` and `[PlanetType.Protoplanet] = { "I4-0" }`, with a comment: these hexes exist only on `Boards.LostFleet(1 or 2)`, and only a Lost Fleet game has the new factions.
    - `RuleGame.SkipSetupWithDefaults` reads `FactionBoards.StartingPlanet(race)` in place of `TerraformationUtils.GetRaceNativePlanetType(race)`, and its summary says "starting planet type".

- [ ] **Step 1: Write the failing tests** in `NewFactionSetupTests`. The hexes are those of "The board the tests play on". The Terrans' defaults are `1-7` and `3-16`.
  - `[Trait("Kind", "Other")] TheBoardHoldsTheStartingHexes`: on `RuleGame.StartLostFleet(Race.Darkanians, Race.Terrans)`, `I2-0` and `I6-0` are asteroids, `I4-0` a protoplanet, and `I3-0` holds the T F Mars.
  - `[Trait("Rule", "LF-FACTION-08")] EachNewFactionStartsOnItsPlanet`, a theory over (faction, its hex, a refused hex): (Darkanians, `I2-0`, `I4-0`), (Tinkeroids, `I2-0`, `I4-0`), (Moweyds, `I4-0`, `I2-0`), (Space Giants, `I4-0`, `I2-0`).
    - The game is `StartLostFleet(faction, Race.Terrans)`: the Terrans place `1-7` and `3-16` (stage 1).
    - Then the faction is refused on the refused hex, with "(LF p.13)" in the message and `Clean`, and refused on `1-8` (a Desert planet).
    - It is accepted on its hex, and the structure there belongs to it.
  - `[Trait("Rule", "LF-FACTION-09")] TheTinkeroidsStartWithTheirInstituteTheOthersWithAMine`: after `SkipSetupWithDefaults()` in a game of each new faction against the Terrans:
    - the Tinkeroids hold a `PlanetaryInstitute` on `I2-0`, with `Buildings.PlanetaryInstitute` true and `Mines` 0;
    - the other three hold exactly one structure, a mine (`Mines` 1, no institute).
  - `[Trait("Rule", "LF-FACTION-10")] TheFirstStructuresComeInThreeStages`:
    - (a) A played game `StartLostFleet(Race.Darkanians, Race.Terrans)`: the active race before each placement is Terrans, Terrans, Darkanians. Then the Terrans (the last in turn order) are asked for a round booster.
    - (b) `StartLostFleet(Race.Terrans, Race.Darkanians)`: Terrans, Terrans, Darkanians.
    - (c) `StartLostFleet(Race.Tinkeroids, Race.Moweyds)`: Tinkeroids, Moweyds.
    - (d) `StartLostFleet(Race.Darkanians, Race.Ivits)`: Darkanians, then the Ivits with their institute.
    - (e) Solo, `StartLostFleetSolo(Race.Moweyds, Race.Geodens)`: after creation the Automa has placed its 2 mines and the Moweyds are asked to place.
    - (f) `StartingPlacement.Order` on four seats of the rulebook's stages (a pure function: no game of 4 seats can be created before slice 9). Terrans 1, Darkanians 2, Ivits 3, Xenos 4 give `[T, X, X, T, X, D, I]` by player id. Moweyds 1, Bescods 2, Tinkeroids 3 give `[B, B, M, Tk]`.
  - `[Trait("Kind", "Other")] TheFirstPlacerIsTheSameHoweverTheFactionsCame`: in a base game where the Ivits sit first, the first placer is the second seat, whether the factions are dictated, chosen in turn order (`RaceSteps.ChosenFirst`-style, through `SelectRaceAction`) or won in an auction (as `AuctionTests` plays `BidForRaceAction`). This is the same as before this task.
  - `[Trait("Rule", "LF-PLANET-10")] AStartingStructureOnAProtoplanetGivesNoVictoryPoints`: the Moweyds and the Space Giants (each against the Terrans) have 10 VP after their structure on `I4-0`; LF p.10's 6 VP are for "Build a Mine".
  - `[Trait("Rule", "LF-PLANET-11")] AFactionThatStartsOnAsteroidsUsesUpNoGaiaformer`: the Darkanians, with no Gaiaformer unlocked, place on `I2-0`; no Gaiaformer is retired. The Tinkeroids likewise.
  - `[Trait("Rule", "LF-SHIP-13")] TheMoweydsStartWithAShuttleOnTheTFMars`:
    - (a) `StartLostFleet(Race.Moweyds, Race.Terrans)`, after the Moweyds' mine on `I4-0`: the T F Mars holds one shuttle, the Moweyds' on space 1.
    - Their points are still 10, their power still 4 / 4 / 0, and `LostFleetRules.ShuttlesLeft` gives 1 (2 shuttles with 2 players, LF p.8).
    - Before their mine the ship holds none.
    - (b) `StartLostFleetSolo(Race.Moweyds, Race.HadschHallas, automaShip: Spaceship.TFMars)`, after the Moweyds' mine on `I4-0`: the Automa's shuttle is on space 1 and the Moweyds' on space 2. No power is charged (power still 4 / 4 / 0) and their points are still 10.
    - (c) The Darkanians, the Tinkeroids and the Space Giants start with no shuttle anywhere.
  - Run `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "FullyQualifiedName~NewFactionSetupTests"`: they fail.
- [ ] **Step 2: Implement.** Flip LF-FACTION-08, 09 and 10 and LF-PLANET-10, LF-PLANET-11 and LF-SHIP-13 to `tested`.
- [ ] **Step 3: Run the suites.** `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "Status!=KnownBug"`, `timeout 30m dotnet test ./Backend/Test/Engine.Test/ --filter "Category!=LocalSupabase"` and `timeout 30m dotnet test ./Backend/Test/Server.Test/`. Every case passes, in particular these, unchanged:
  - `Setup/StartingStructuresTests` (SETUP-26 to 29);
  - the RACE- rows of the Xenos' third mine and the Ivits' institute;
  - `AuctionTests`;
  - `Engine.Test`'s `SoloSetupFlowTests`, `SoloCreationTests` and `AutomaTurnTests`;
  - every recording of `Server.Test`.

  A difference in any of them is a defect of `StartingPlacement`, never of the test.
- [ ] **Step 4: Commit.**

```bash
git add Backend/Libraries/Engine Backend/Test
git commit -m "feat: the new factions place their one structure in the second stage of LF p.8, the Moweyds with a shuttle on the T F Mars" -m "<co-author line>"
```

---

### Task 4: Playing the four: terraforming, Gaia planets and incomes

**Commit rule:** commit on `feat/lost-fleet-new-factions-ground` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

**Files:**
- Modify: `Backend/Libraries/Engine/Logic/LostFleet/NewFactions.cs`, `Logic/Utils/TerraformationUtils.cs`, `Logic/Entities/Effects/Costs/ResourcesCost.cs`
- Modify: `Backend/Test/Rules.Test/CHECKLIST.md`, `Backend/Test/Rules.Test/LostFleet/ExploreSpaceshipTests.cs`; Create: `Backend/Test/Rules.Test/LostFleet/NewFactionPlayTests.cs`

**Interfaces:**
- Consumes: Task 3's `NewFactions`; `ColonizationUtils.GetColonizationCost` (it reads `GetActualTerraformationCost`); `RuleSteps.IncomeOfNextRound`, `RaceSteps.Tokens`, `MineOn`; `RuleGame.PlaceBuilding`; `MapService.Distance(Hex, Hex)`.
- Produces:

```csharp
// Logic/LostFleet/NewFactions.cs: added
		/// <summary>
		/// The steps from any other standard planet type (LF p.13): the Darkanians 1, the Space Giants 2; the Moweyds and the
		/// Tinkeroids 3 for the types of their terraforming board and 1 for the other four (Task 5 fills
		/// PlayerState.ThreeStepPlanetTypes; until then none is listed).
		/// </summary>
		public static TerraformationCost StepsToStandardPlanet(PlayerInGame player, PlanetType type);
		/// <summary>The Q.I.C. a Gaia planet costs (LF p.13; LF art Races/Boards_original): 2 for the Darkanians, the Tinkeroids and the Space Giants, 1 for every other faction.</summary>
		public static int GaiaPlanetQic(Race race);

// Logic/Utils/TerraformationUtils.cs: added; GetActualTerraformationCost calls it in place of the race's
		/// <summary>The steps (or Q.I.C.) a player's faction needs for a planet type: a new faction's own for a standard type.</summary>
		public static TerraformationCost GetBaseTerraformingCost(PlayerInGame player, PlanetType targetPlanetType);

// Logic/Entities/Effects/Costs/ResourcesCost.cs
		public static ResourcesCost TerraformationOfGaiaPlanetCost(int qic = 1);
```

  - **`GetBaseTerraformingCost(player, type)`:** for a new faction and a standard type (`TerraformingBoard`'s seven, which Task 5 names; here `type is not (Gaia or Transdim or LostPlanet or Asteroids or Protoplanet)`) it answers `NewFactions.StepsToStandardPlanet`. Otherwise it answers `GetBaseTerraformingCost(race, type)`, so asteroids, protoplanets and the Gaia planet go as for every faction (the author's call 12).
  - **`GetActualTerraformationCost`:** its `OneQic` arm returns `ResourcesCost.TerraformationOfGaiaPlanetCost(NewFactions.GaiaPlanetQic(race))`; the Gleens' arm stays.
  - **`GetRaceNativePlanetType`** keeps its meaning, the home type of a base faction. Its summary says so: "A new faction has no home planet (LF p.7): ask StartingPlacement.StartingPlanetType".
  - **The Automa** is never a new faction (spec, "The Automa"): `AutomaChoices.TerraformingSteps` keeps the race's overload.

- [ ] **Step 1: Write the failing tests** in `NewFactionPlayTests`. Each game is `StartLostFleet(faction, Race.Terrans).SkipSetupWithDefaults()`.
  - **The helper `ColonizableFrom(g, race, type)`.** It is a private helper of the test: it finds on the board a free planet of `type` and, beside it at distance 1, a free planet where the test puts the faction's mine with `PlaceBuilding`, so the target is in range 1 with no Q.I.C. It reads the board with `MapService.Distance`, which only chooses the hexes; no expected value comes from the engine. It throws when the board has no such pair.
  - **Each payment test** sets the ore, credits and Q.I.C. with `Edit` (20, 20, 4), builds the mine with `MineOn(target)`, and compares what was spent. Terraformation is at level 0: 3 ore per step (RB p.11), and a mine costs 2 credits and 1 ore (LF art: the boards print the base costs).
  - `[Trait("Rule", "LF-FACTION-11")] TheDarkaniansTerraformAnyStandardPlanetInOneStep`, a theory over the seven standard types. The Darkanians spend 4 ore (3 for the step, 1 for the mine) and 2 credits. They are refused with 3 ore, and the refusal is clean.
  - `[Trait("Rule", "LF-FACTION-12")] TheSpaceGiantsTerraformAnyStandardPlanetInTwoSteps`, the same theory: 7 ore and 2 credits; refused with 6 ore.
  - `[Trait("Rule", "LF-FACTION-13")] AGaiaPlanetCostsTwoQicButToTheMoweyds`, a theory over the four. On a Gaia planet the Darkanians, the Tinkeroids and the Space Giants spend 2 Q.I.C. (and the mine's 1 ore and 2 credits); with 1 Q.I.C. they are refused cleanly. The Moweyds spend 1 Q.I.C.
  - `[Trait("Kind", "Other")] AsteroidsAndProtoplanetsCostANewFactionWhatTheyCostAnyFaction`: the Darkanians on a protoplanet spend 9 ore for 3 steps plus the mine's and gain 6 VP. The Space Giants on asteroids need a Gaiaformer and are refused without one. Both are LF p.10, as for every faction.
  - `[Trait("Rule", "LF-FACTION-06")] ANewFactionsIncomeIsItsBoards`, from `IncomeOfNextRound(g, faction, RoundBoosterType.TerraformActionGainCredits)`. The booster's income is 2 credits (RB p.5). It is free after `SkipSetupWithDefaults`, where the two seats hold `GainPowerTokensGainOre` and `GainOreGainKnowledge`. Each faction has 1 structure on the map:
    - the Darkanians: ore 2 (1 base, 1 for the first mine), credits 4 (2 Economy 1, 2 booster), knowledge 1 (base), Q.I.C. 0, power charged 1 (Economy 1);
    - the Tinkeroids, whose starting institute is their structure: ore 1 (base; no mine), credits 2 (booster), knowledge 2 (1 base, 1 Science 1), power charged 4 (the institute), and `RaceSteps.Tokens` 13 after the income: the helper sets their power to 12 tokens in area I before the round ends (`SetPower(state, 12, 0, 0)`), and the institute adds 1;
    - the Moweyds: ore 2, credits 2, knowledge 1, power charged 0;
    - the Space Giants: ore 2, credits 2, knowledge 1, power charged 0.
  - `[Trait("Rule", "LF-FACTION-07")] TheInstitutesIncome`: the Darkanians, the Moweyds and the Space Giants get an institute with `PlaceBuilding(race, <a free planet>, BuildingType.PlanetaryInstitute)`. Through the same income, compared with the same game without it (`IncomeGained.Minus`), the institute adds 4 power charged and 1 token for the first two, and 6 power charged and 1 token for the Space Giants.
  - `ExploreSpaceshipTests.DeployingAShuttleCostsFiveVictoryPoints` (LF-SHIP-07) gains `[InlineData(Race.Darkanians)]`, `[InlineData(Race.Tinkeroids)]`, `[InlineData(Race.Moweyds)]` and `[InlineData(Race.SpaceGiants)]`, with the comment `// LF art Races/Exploration: the four new boards ask 5 VP`. `NextToTheEclipse` plays them against the Terrans. The Moweyds' starting shuttle leaves them 1 to explore the Eclipse with.
  - Run `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "FullyQualifiedName~NewFactionPlayTests|FullyQualifiedName~ExploreSpaceshipTests"`: the new ones fail.
- [ ] **Step 2: Implement.** Flip LF-FACTION-06, 07, 11, 12 and 13 to `tested`.
- [ ] **Step 3: Run the suites.** `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "Status!=KnownBug"`, `timeout 30m dotnet test ./Backend/Test/Engine.Test/ --filter "Category!=LocalSupabase"` and `timeout 30m dotnet test ./Backend/Test/Server.Test/`: every case passes, the colonization costs of every base faction unchanged.
- [ ] **Step 4: Commit.**

```bash
git add Backend/Libraries/Engine Backend/Test
git commit -m "feat: the new factions terraform with their own steps and pay 2 Q.I.C. for a Gaia planet" -m "<co-author line>"
```

---

### Task 5: The terraforming board: the row of colours and the Moweyds' and Tinkeroids' three types

**Commit rule:** commit on `feat/lost-fleet-new-factions-ground` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

Follow the `api-contract` skill: both sides of the contract in this task's commit. (It changes two stored models, `PlayerState` and `LostFleetState`; no view shows them before Task 6.)

**Files:**
- Create: `Backend/Libraries/Engine/Logic/LostFleet/TerraformingBoard.cs`
- Modify: `Model/Board/LostFleetState.cs`, `Model/Players/PlayerState.cs`, `Commands/DictatedSetup.cs`, `Commands/DictatedSetupValidator.cs`, `Logic/Board/BoardRandomizer.cs`, `Logic/GameManager.cs` (`CreateGame`), `Logic/Entities/Effects/RaceSelectedEffect.cs`, `Logic/Entities/Effects/Auction/AuctionEndedEffect.cs`, `Logic/LostFleet/NewFactions.cs` (the standard types from `TerraformingBoard`)
- Modify: `Backend/Test/Engine.Test/DataAccess/LostFleetStateStoredFormatTests.cs`; `Backend/Test/Rules.Test/Variants/DictatedSetupTests.cs`, `CHECKLIST.md`; Create: `Backend/Test/Rules.Test/LostFleet/TerraformingBoardTests.cs`

**Interfaces:**
- Consumes: Task 3's `SeatedFaction` and `NewFactions.IsNew`; Task 4's `NewFactions.StepsToStandardPlanet`; `TerraformationUtils.GetRaceNativePlanetType` (base factions only); `BoardRandomizer`'s private `Shuffled`.
- Produces:

```csharp
// Logic/LostFleet/TerraformingBoard.cs
	/// <summary>The Moweyds/Tinkeroids terraforming board (LF p.8).</summary>
	public static class TerraformingBoard
	{
		/// <summary>The seven standard planet types: the colours of its satellite cubes (RB p.2).</summary>
		public static readonly IReadOnlyList<PlanetType> StandardTypes = new[]
		{
			PlanetType.Terra, PlanetType.Swamp, PlanetType.Desert, PlanetType.Oxide, PlanetType.Titanium, PlanetType.Volcanic, PlanetType.Ice,
		};

		/// <summary>
		/// The three types each of the Moweyds and the Tinkeroids needs 3 steps for, by player id (LF p.8): first the home type
		/// of every base faction in the game, the Automa's included (the spec's call), a cube of its own for each of the two when
		/// both are in the game; then, in turn order, the first types left on the row, until three. Empty without either faction.
		/// </summary>
		public static IReadOnlyDictionary<string, List<PlanetType>> ThreeStepTypes(IReadOnlyList<PlanetType> row, IEnumerable<SeatedFaction> players);

		/// <summary>
		/// Writes the types on the states of the Moweyds and the Tinkeroids, once every player has a faction and a state; nothing
		/// in a game without a row (a base game, or a Lost Fleet game stored before it was laid). Safe to call again.
		/// </summary>
		public static void Assign(GaiaProjectGame game);
	}

// Model/Board/LostFleetState.cs: added, and copied in Clone() (TerraformingRow?.ToList())
		/// <summary>The terraforming board's row of colours, spaces 1 to 7 as planet types (LF p.8); null in a game stored before it was laid.</summary>
		public List<PlanetType> TerraformingRow { get; set; }

// Model/Players/PlayerState.cs: added, and copied in Clone() (ThreeStepPlanetTypes?.ToList())
		/// <summary>
		/// The three standard planet types the Moweyds or the Tinkeroids need 3 terraforming steps for, from the terraforming
		/// board (LF p.8): 1 step for the other four. Null for every other faction.
		/// </summary>
		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public List<PlanetType>? ThreeStepPlanetTypes { get; set; }

// Commands/DictatedSetup.cs: appended
		/// <summary>The terraforming board's row of colours (LF p.8): the seven standard planet types, each once, spaces 1 to 7. A Lost Fleet game only.</summary>
		public PlanetType[] TerraformingRow { get; set; }
```

  - **`ThreeStepTypes`.** The players are ordered by `TurnOrder`.
    - `baseTypes` are the distinct `GetRaceNativePlanetType` of the players that are not `NewFactions.IsNew`, in turn order.
    - `left` is `row` without `baseTypes`.
    - For each Moweyds or Tinkeroids player in turn order, its list is `baseTypes` (at most 3 beside it: 4 seats at most), then types removed from the front of `left` until it holds three, so the next faction in turn order continues where the previous one stopped.
  - **`Assign`.** It returns when `game.BoardState.LostFleet?.TerraformingRow` is null, or when some player has no `RaceId` or no `State`. Otherwise it sets `State.ThreeStepPlanetTypes` of each player the dictionary names.
  - **Where `Assign` is called:**
    - `GameManager.CreateGame`, after the loop that makes the persons' states and before `_gameDataProvider.CreateGame`;
    - `RaceSelectedEffect.ApplyTo`, after the state is set, in a game that is not an auction;
    - `AuctionEndedEffect.ApplyTo`, after the loop.

    The last two run in every game that chooses or auctions its factions and do nothing until a new faction can be chosen (part 7c tests them with one).
  - **`BoardRandomizer`.** A private `LayTerraformingRow()` is called right after `LayExtensionAndEconomyTile()`. It returns when `Board.LostFleet == null`; otherwise it sets `Board.LostFleet.TerraformingRow = (_setup?.TerraformingRow ?? Shuffled(TerraformingBoard.StandardTypes)).ToList()`.
  - **`DictatedSetupValidator`.** `?? ValidateTerraformingRow(setup.TerraformingRow, options)` is appended to the chain. It returns null when the row is null; "A dictated terraforming row needs a Lost Fleet game." when the expansion is not `LostFleet`; and "The dictated terraforming row names the seven standard planet types, each once." unless the row is exactly a permutation of `TerraformingBoard.StandardTypes`.
  - **`NewFactions`:** Task 4's test for "a standard type" becomes `TerraformingBoard.StandardTypes.Contains(type)`.

- [ ] **Step 1: Write the failing tests** in `TerraformingBoardTests`. The rows are named by type. `R` is `[Terra, Swamp, Desert, Oxide, Titanium, Volcanic, Ice]`, dictated with `StartLostFleet(s => s.TerraformingRow = R, ...)`.
  - `[Trait("Rule", "LF-FACTION-16")] TheRulebooksExample` (a pure function: a 3-player game cannot be created before slice 9):
    - the row is `[Terra, Titanium, Desert, Oxide, Ice, Swamp, Volcanic]`, an order in which LF p.8's outcome follows: blue, gray, yellow, red, white, brown, orange;
    - the players are the Tinkeroids 1, the Bescods 2 and the Moweyds 3;
    - the Tinkeroids get {Titanium, Terra, Desert} ("gray ... blue and yellow");
    - the Moweyds get {Titanium, Oxide, Ice} ("gray ... red and white");
    - the Bescods get no entry.
  - `[Trait("Rule", "LF-FACTION-16")] ABaseOpponentsColourFirst`: `StartLostFleet(s => s.TerraformingRow = R, Race.Terrans, Race.Moweyds)`; the Moweyds' types after creation are {Terra, Swamp, Desert} (Terra is the Terrans', then the first two left).
  - `[Trait("Rule", "LF-FACTION-16")] TheAutomaCountsAsABaseFaction`: `StartLostFleetSolo(s => s.TerraformingRow = R, Race.Moweyds, Race.Geodens)` gives {Volcanic, Terra, Swamp}.
  - `[Trait("Rule", "LF-FACTION-16")] BothNewFactionsFillInTurnOrder`:
    - (a) `StartLostFleet(s => s.TerraformingRow = R, Race.Tinkeroids, Race.Moweyds)`: the Tinkeroids get {Terra, Swamp, Desert}, the Moweyds {Oxide, Titanium, Volcanic}.
    - (b) With the seats swapped, the Moweyds take the first three.
    - (c) The pure function on four seats (Moweyds 1, Terrans 2, Tinkeroids 3, Firaks 4) with `R`: both get Terra and Titanium (each its own cube); the Moweyds Swamp, the Tinkeroids Desert.
  - `[Trait("Rule", "LF-FACTION-15")] TheRowIsLaidAtRandomInEveryLostFleetGame`:
    - in 20 games of `StartLostFleet(Race.Terrans, Race.Xenos)` with no row dictated, the row holds the seven standard types once each;
    - at least two of the rows differ (the chance that 20 draws are equal is 1 in 5040^19);
    - a dictated row is kept as dictated;
    - a base game has no `LostFleet` state at all.
  - `[Trait("Kind", "Other")] OnlyTheMoweydsAndTheTinkeroidsHaveThreeStepTypes`: in `StartLostFleet(Race.Darkanians, Race.Terrans)` and `StartLostFleet(Race.SpaceGiants, Race.Xenos)` every state's `ThreeStepPlanetTypes` is null, and a base game's too.
  - `[Trait("Rule", "LF-FACTION-14")] TheMoweydsAndTheTinkeroidsTerraformInThreeOrOneSteps`, for each of the two against the Terrans with `R` (types {Terra, Swamp, Desert}), with Task 4's helper and payments:
    - on a Swamp planet they spend 10 ore (9 for 3 steps, 1 for the mine) and are refused with 9;
    - on an Ice planet they spend 4 ore.
  - `DictatedSetupTests.IllegalSetups()`, three rows:
    - `"a terraforming row in a base game"`, `{ TerraformingRow = TerraformingBoard.StandardTypes.ToArray() }`, `Options()`, 2, `"A dictated terraforming row needs a Lost Fleet game."`;
    - `"a terraforming row of six"`, the first six, `LostFleetOptions()`, 2, `"names the seven standard planet types, each once"`;
    - `"Gaia in the terraforming row"`, the first six and `PlanetType.Gaia`, the same reason.
  - **`Engine.Test` `LostFleetStateStoredFormatTests.ShipsAndShuttlesRoundTripAndCloneDeeply`:** the board it builds gets `TerraformingRow = [Ice, Terra, Swamp, Desert, Oxide, Titanium, Volcanic]`. Its read copy and its clone hold the same row, and the clone's list is not the same object. `AStateStoredBeforeTheBoardsReadsWithoutThem` also asserts that the row reads back null.
  - Run `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "FullyQualifiedName~TerraformingBoardTests|FullyQualifiedName~DictatedSetupTests"` and `timeout 30m dotnet test ./Backend/Test/Engine.Test/ --filter "FullyQualifiedName~LostFleetStateStoredFormatTests"`: the new ones fail.
- [ ] **Step 2: Implement.** Flip LF-FACTION-14, 15 and 16 to `tested`.
- [ ] **Step 3: Run the suites.** `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "Status!=KnownBug"`, `timeout 30m dotnet test ./Backend/Test/Engine.Test/ --filter "Category!=LocalSupabase"` (with `StoredMembersBaselineTests`: the new member passes its attribute check, and the baseline file is not edited) and `timeout 30m dotnet test ./Backend/Test/Server.Test/`: every case passes, every recording unchanged.
- [ ] **Step 4: Commit.**

```bash
git add Backend/Libraries/Engine Backend/Test
git commit -m "feat: the terraforming board's row settles the Moweyds' and the Tinkeroids' three-step planet types" -m "<co-author line>"
```

---

### Task 6: The server offers the starting planets and shows the three-step types

**Commit rule:** commit on `feat/lost-fleet-new-factions-ground` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

Follow the `api-contract` skill: both sides of the contract in this task's commit.

**Files:**
- Modify: `Backend/Server/Games/Views/ActivePlayerResolver.cs` (`case ActionType.PlaceInitialStructure`), `Backend/Server/Games/Views/PlayerViews.cs`, `Backend/Libraries/ViewModels/Players/PlayerStateViewModel.cs`
- Modify: `Backend/Libraries/Engine/Logic/Utils/RaceUtils.cs` (delete `GetRacePlanetType`)
- Modify: `Frontend/Web/src/lib/dto/interfaces.ts` (`PlayerStateDto`)
- Modify: the `Server.Test` helpers that call `RaceUtils.GetRacePlanetType`: `BaseFactionsTests.cs`, `ExamineArtifactTests.cs`, `ExploreSpaceshipTests.cs`, `ExtensionAndEconomyTileTests.cs`, `GaiaBoosterTests.cs`, `LostFleetResearchBoardTests.cs`, `PayableColonizationTests.cs`, `ShipActionTests.cs`, `ShipPiecesTests.cs`; Create: `Backend/Test/Server.Test/NewFactionsTests.cs`

**Interfaces:**
- Consumes: Task 3's `StartingPlacement.StartingPlanetType` and `StartingStructure`; Task 5's `PlayerState.ThreeStepPlanetTypes`; `BaseFactionsTests`' way of making a game from a fixture with its keys changed. `BaseFactionsTests.Start` is private and plays the whole setup, so `NewFactionsTests` builds its own `Create(fixture, keys, options)`: it posts `CreateGame` and stops there, leaving the setup to each test.
- Produces:

```csharp
// Backend/Libraries/ViewModels/Players/PlayerStateViewModel.cs: appended after LantidsInstituteTile
		/// <summary>The three standard planet types the Moweyds or the Tinkeroids need 3 terraforming steps for (LF p.8): only for those two factions.</summary>
		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public List<PlanetType>? ThreeStepPlanetTypes { get; set; }
```

```ts
// interfaces.ts, PlayerStateDto, after lantidsInstituteTile
	threeStepPlanetTypes?: PlanetType[];
```

  - **`ActivePlayerResolver`, `PlaceInitialStructure`.**
    - `var race = player.RaceId.Value;`. The description is `StartingPlacement.StartingStructure(race) == BuildingType.PlanetaryInstitute ? "must place the Planetary Institute" : "must place a mine"`: unchanged words for every base faction, the institute's for the Tinkeroids.
    - The clickable hexes are `mapService.GetColonizableHexesOfType(StartingPlacement.StartingPlanetType(race))`.
  - **`PlayerViews.PlayerState`:** `ThreeStepPlanetTypes = state.ThreeStepPlanetTypes?.ToList(),`, after `LantidsInstituteTile`.
  - **`RaceUtils.GetRacePlanetType`** is deleted. Its one production caller is gone, and the nine test helpers call `StartingPlacement.StartingPlanetType` in its place: the same answer for a base faction. `LostFleetResearchBoardTests` writes the namespace out: `GaiaProject.Engine.Logic.Utils.StartingPlacement.StartingPlanetType`. Its row in `COVERAGE-EXCEPTIONS.md` goes in Task 9.

- [ ] **Step 1: Check the recordings first.** `timeout 30m dotnet test ./Backend/Test/Server.Test/` passes before any change. Confirm that no recording holds a new faction: grep the decompressed `Recordings/*.jsonl.gz` for `"raceId":15` to `18`, expecting none. A recording replays from its stored states, so the new member appears in none of their views.
- [ ] **Step 2: Write the failing tests** in `NewFactionsTests`. The game comes from `lost-fleet-2p.json` with `factions` `[16,17]` (the Tinkeroids, then the Moweyds), `terraformingRow` `[0,1,2,3,4,5,6]`, and the round boosters `[0,1,2,3,4]` and round scoring tiles `[0,1,2,3,4,5]` named, as `BaseFactionsTests.Start` names them. Turn order is assigned (`"turnOrderSelectionMode":1`).
  - `TheStartingStructuresAreOfferedOnTheirPlanetsAndPlaced`:
    - the active player (the Tinkeroids) is offered `PlaceInitialStructure` with the description "must place the Planetary Institute";
    - its clickable hexes are exactly the free asteroid hexes of the stored map (read from the stored game: every hex with `PlanetType.Asteroids` and no building);
    - the action on `I2-0` is handled;
    - then the Moweyds are offered "must place a mine" on exactly the free protoplanet hexes, and `I4-0` is handled;
    - then the last in turn order is offered `SelectStartingRoundBooster`;
    - the game's view shows the institute of the Tinkeroids on `I2-0`, and `boardState.ships` shows on the T F Mars exactly one shuttle `{ playerId: <the Moweyds>, space: 1 }`.
  - `TheThreeStepTypesAreShownForTheirFactionsOnly`:
    - in the same game's view, the Tinkeroids' `state.threeStepPlanetTypes` is `[0,1,2]` (Terra, Swamp, Desert) and the Moweyds' `[3,4,5]` (Oxide, Titanium, Volcanic);
    - in a game made the same way with `factions` `[15,1]` (the Darkanians, the Terrans) neither player's state has the key;
    - in a base game (`base-2p.json`, factions `[6,1]`) no state has it.
  - `TheDarkaniansPlaceAfterTheAutomaInASoloGame`: a solo game from `lost-fleet-solo-planets.json` with `factions` `[15]`; the Automa's faction 11 goes in the command's options, `"automa":{"faction":11,"difficulty":1}`, as `solo.mjs` sends it (its line 269). After creation the Automa has placed 2 mines, and the person is offered "must place a mine" on exactly the free asteroid hexes.
  - `ANewFactionIsNeverOffered`: in a Lost Fleet game created with factions chosen in turn order (`"factionSelectionMode":1`, no setup), the `SelectRace` offer's `availableRaces` holds 14 factions, none of 15 to 18.
  - Run `timeout 30m dotnet test ./Backend/Test/Server.Test/ --filter "FullyQualifiedName~NewFactionsTests"`: they fail. Before the change, the resolver throws on `GetRacePlanetType` for a new faction.
- [ ] **Step 3: Implement both sides.** `cd Frontend/Web && pnpm check && pnpm build`: 0 errors.
- [ ] **Step 4: Run the suites.** `timeout 30m dotnet test ./Backend/Test/Server.Test/`, `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "Status!=KnownBug"` and `timeout 30m dotnet test ./Backend/Test/Engine.Test/ --filter "Category!=LocalSupabase"`: every case passes, every recording unchanged.
- [ ] **Step 5: Commit.**

```bash
git add Backend Frontend/Web/src
git commit -m "feat: the server offers the new factions' starting planets and shows the three-step types" -m "<co-author line>"
```

---

### Task 7: The website draws the four original boards

**Commit rule:** commit on `feat/lost-fleet-new-factions-ground` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

**Shared machine:** the local database is shared with the owner's other checkout, whose apps may be running on ports 5080 and 3000: never reset the database, never stop the stack, never kill a process you did not start; this checkout's apps run on 5090 (API) and 3010 (website), and the robot takes `WALK_API_URL=http://localhost:5090 WALK_APP_URL=http://localhost:3010`.

**Files:**
- Modify: `Frontend/Web/src/lib/game-page/game-board/players/PlayerBoard.svelte`
- Create (only if `PlayerBoard.svelte` would pass about 400 lines): `Frontend/Web/src/lib/game-page/game-board/players/board-layouts.ts`, holding the two layouts below

**Interfaces:**
- Consumes: `PlayerStateDto.threeStepPlanetTypes` (Task 6); `Race` 15 to 18 (Task 1); `getRaceBoard`; the pictures named in the header.
- Produces (the robot of Task 8 relies on the `data-` attributes named here):
  - **Two layouts.** The positions of today become the layout `rework`: `resourceGeometry`, `resourcesH`, `buildingGeometries`, `gfgaX`, `gfgaSpacing` and the ratio 1.577. A second layout, `original`, holds the same keys for the original boards, measured on `Boards_original/Tinkeroids.webp` (2000 x 1267, ratio 1.5785).
  - **Which layout a board uses.** A base faction keeps `Races/Boards_rework/<name>.webp` and the layout `rework`: **its markup and positions stay exactly as today** (the base factions' special cases `piBescods`, `piAsAmbas`, `lantidsInstitute`, ... stay in `rework` only). The four new factions use the layout `original` with `Races/Boards_original/<name>.webp`.
  - **The two cut boards.** For the Darkanians and the Moweyds the board is drawn in two layers (the author's call 10). The whole board of the pair (`Boards_original/Tinkeroids.webp` under the Darkanians, `SpaceGiants.webp` under the Moweyds) fills the box. Over it lies the faction's cut picture, 100% wide, its top at 9.47% (120 of 1267, the author's measure; correct it in Step 3). The pair's track shows above, and the tokens are drawn on it.
  - **The board's attributes.** The faction's own picture carries `data-faction-board="{raceId}"`, on all four.
  - **One table per board.** The layout is looked up by faction (`boardLayoutOf(race)`). Today the four new factions point to the one `original` table, because their printed spaces lie in the same places. A board whose spaces differ (an owner's scan) gets a table of its own, as the spec asks.
  - **The three-step types.** With `player.state.threeStepPlanetTypes` there, three `img` of `Markers/Planets/<PlanetType name>.webp`, one per type, in the order sent, sit on the three square spaces of the terraforming column. Each carries `data-three-step-type="{the type's number}"` and the title `"3 terraforming steps (the terraforming board, LF p.8)"`.
  - **Starting positions, to be corrected in Step 3.** In fractions of the board's width and height, read by the author on a 1000 x 634 copy of `Tinkeroids.webp`:
    - **The track**, in the shape of `rework`'s `resourceGeometry: Map<qty, { base, multiplier }>` read by `resourceX(qty, offset) = base + offset * multiplier` (in %), with `resourcesH` the height of the strip the tokens sit in. The spaces' centres, read by the author, are at 6.0, 14.3, 20.5, 26.8, 33.0, 39.3, 45.5, 51.8, 58.0, 64.3, 70.5, 76.2, 81.2, 86.2, 91.4 and 96.5% of the width for 0 to 15. With a token 3% wide, `base` is the centre minus 1.5: 4.5, 12.8, 19.0, 25.3, 31.5, 37.8, 44.0, 50.3, 56.5, 62.8, 69.0, 74.7, 79.7, 84.7, 89.9, 95.0; `multiplier` 0.5 as in `rework` (1 for 0, as there). A token's centre is at 0.074 of the height: `resourcesH` about 0.148, a strip from the top whose middle is at 0.074.
    - **mine:** x 0.100, y 0.865, w 0.030, h 0.075, spacing 0.0505.
    - **ts:** x 0.135, y 0.685, w 0.030, h 0.080, spacing 0.050.
    - **rl:** x 0.470, y 0.685, w 0.055, h 0.085, spacing 0.075.
    - **pi:** x 0.255, y 0.455, w 0.090, h 0.130.
    - **acl:** x 0.485, y 0.445, w 0.070, h 0.140.
    - **acr:** x 0.590, y 0.445, w 0.070, h 0.140.
    - **acrAs:** inside `acr`.
    - **gf:** x 0.785, y 0.305, w 0.050, h 0.080, spacing 0.080.
    - **threeStep:** x 0.762, y 0.580, w 0.022, h 0.035, spacing 0.028.
    - **The Gaia area** for the Gaiaformers (`gfgaX`): about x 0.79 and y 0.92 on the column's purple circle.
  - Nothing is judged on the page: the board shows what the server sent.

- [ ] **Step 1: Implement.** **Step 2:** `cd Frontend/Web && pnpm check && pnpm build`: 0 errors.
- [ ] **Step 3: Set the positions on a test page** in the scratch folder.
  - **The pages.** `Boards_original/Tinkeroids.webp`, and the Darkanians' two layers, each with every element of the layout `original` drawn as a ring with its key written beside it: the 16 track spaces, 8 mines, 4 trading stations, 3 labs, the institute, the two academies, the 3 Gaiaformers, the three square spaces and the Gaia area. Take the screenshots with a throwaway Playwright script, started as the Global Constraints say: `timeout 15m node <script>`, a background task.
  - **The loop.** Screenshot, read, correct, until each ring surrounds its printed space and nothing else.
  - **The cut boards.** On the Darkanians' page, check that the cut picture covers the pair's board from its name bar down, with no visible step or doubled edge. Correct the 9.47% until it does.
  - **A base board.** Do the same once on a rework board (`Terrans.webp`) with the `rework` layout, which must be untouched.
- [ ] **Step 4: Look at the real page once.**
  - **The apps.** This checkout's apps on ports 5090 and 3010 (the `local-dev` skill), with the two port variables in front of each command.
  - **The setups.** Make two setups in the scratch folder (Task 8 adds them to the repository): the text of `lost-fleet-2p.json` with `"factions":[16,17]` and `"terraformingRow":[0,1,2,3,4,5,6]`, and the text of `lost-fleet-solo-planets.json` with `"factions":[15]`.
  - **The 2-player walk.** Start the walks one at a time, as the Global Constraints say (each a background task; wait for its notification): `WALK_EXPANSION=lost-fleet WALK_SETUP=<the first> STEPS=4 timeout 15m node scripts/walk/walk.mjs`. On a page of that game, the Tinkeroids' player area (a click on their box) shows their board with the three planets Terra, Swamp and Desert on the square spaces, and their institute absent from the board, since it stands on the map. The Moweyds' area shows the Space Giants' track above the Moweyds' picture with the tokens on it, and Oxide, Titanium and Volcanic on the square spaces.
  - **The solo walk.** `WALK_EXPANSION=lost-fleet WALK_SETUP=<the second> WALK_AUTOMA_FACTION=11 WALK_START_HEXES=I2-0 STEPS=4 timeout 15m node scripts/walk/solo.mjs`. The Darkanians' area shows their board with 7 mines left and the tokens at their values.
  - **The screenshots.** Save `.walk/new-factions-tinkeroids.png`, `new-factions-moweyds.png` and `new-factions-darkanians.png` (a throwaway Playwright script on the games the walks left), and read them. Take the 2-player shots after the solo walk, which empties `.walk/`. A base faction's board on the same pages (the Automa has none) must look as before: compare a base game's player area, opened once, with a screenshot of the start commit if in doubt.
  - **Expected noise.** 06-round's live check 2 fails on every 2-player game, as on main: the walk then exits 1 for that reason alone.
  - **Clean up.** Stop what you started.
- [ ] **Step 5: Commit.**

```bash
git add Frontend/Web/src
git commit -m "feat(web): the new factions' original boards with their own positions and the three-step planet types" -m "<co-author line>"
```

If the apps cannot be started: commit Steps 1 to 3 and report that the look is owed.

---

### Task 8: The robot dictates the new factions, checks them, and the recordings

**Commit rule:** commit on `feat/lost-fleet-new-factions-ground` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

**Shared machine:** the local database is shared with the owner's other checkout, whose apps may be running on ports 5080 and 3000: never reset the database, never stop the stack, never kill a process you did not start; this checkout's apps run on 5090 (API) and 3010 (website), and the robot takes `WALK_API_URL=http://localhost:5090 WALK_APP_URL=http://localhost:3010`.

**Files:** `scripts/walk/common.mjs`, `03-create.mjs`, `06-round.mjs` (or wherever the 2-player walk first sees the game in its rounds), `solo.mjs`; the new fixtures `scripts/fixtures/setups/lost-fleet-solo-darkanians.json`, `lost-fleet-solo-moweyds.json`, `lost-fleet-solo-space-giants.json` and `lost-fleet-2p-new-factions.json`; `.claude/skills/local-dev/SKILL.md`; under `Backend/Test/Server.Test`, the recordings `solo-darkanians-lost-fleet`, `solo-moweyds-lost-fleet` and `opening-2p-new-factions-lost-fleet`, added with their snapshot folders. **No existing recording is replaced:** this plan changes nothing that a recorded game shows. An existing recording that fails is a defect of this plan's code, to be fixed there, never recorded again.

**Interfaces — produces:**
- **The four fixtures.** Each is the content of its base fixture as it is when this task starts, with these keys replaced or added and nothing else changed:
  - `lost-fleet-solo-darkanians.json` (from `lost-fleet-solo-planets.json`): `"factions":[15]`;
  - `lost-fleet-solo-moweyds.json` (from the same): `"factions":[17]`, `"terraformingRow":[0,1,2,3,4,5,6]`;
  - `lost-fleet-solo-space-giants.json` (from the same): `"factions":[18]`;
  - `lost-fleet-2p-new-factions.json` (from `lost-fleet-2p.json`): `"factions":[16,17]`, `"terraformingRow":[0,1,2,3,4,5,6]`.
- **`common.mjs`, `checkFactions(game, lostFleet)`.** It is extended in its own shape: the creation check both walks already run, on the game read back from the API before any income. A miss throws.
  - The Darkanians (15): `resources` `credits` 15, `ores` 7 and `knowledge` 3 (provisional, as in Task 2), and `qic` 2. `power.bowl1` 4, `bowl2` 2. Research levels 1 in Navigation and Economy.
  - The Tinkeroids (16): 15, 4, 2, Q.I.C. 1. Power 4 / 2. Science 1.
  - The Moweyds (17): 15, 6, 5 (provisional), Q.I.C. 2. Power 4 / 4. Gaia Project 1.
  - The Space Giants (18): 15, 6, 3, Q.I.C. 2. Power 4 / 4. Navigation 1.
  - `threeStepPlanetTypes`: present with 3 distinct types for the Tinkeroids and the Moweyds, containing the home type of every base faction in the game (the Automa's included; the robot's own small table of the fourteen home types). Absent (the key is not there) for every other player.
  - It prints `factions: <n> checked` as before.
- **`common.mjs`, `checkStartingStructures(game)`.** A new check, run once per walk, at these exact places. `walk.mjs` runs `06-round.mjs` as separate processes (its lines 94, 106 and 107), so in `06-round.mjs` it runs only when `prefix === 'replay'` (the first call, line 94), on the first read of the game whose `currentPhase` is Rounds. In `solo.mjs` it goes beside the existing `if (inRounds && !boardChecked && k !== "dialog")` block (about line 695), guarded by a flag of its own so it runs once. It checks:
  - each new faction has exactly one structure on the map, on the planet type of LF p.13: asteroids for 15 and 16, a protoplanet for 17 and 18;
  - it is a planetary institute for 16 and a mine for the others;
  - the Moweyds have a shuttle on the T F Mars (`boardState.ships`, ship 2);
  - no other new faction has a shuttle anywhere;
  - their points are still 10 before any move of round 1.
  - It prints `starting structures: <n> checked` (n new factions) and throws on a miss.
- **`checkFactionsOnPage`.** Extended: for each new faction, its player area (opened by a click on its box, as for the Lantids) shows exactly one `[data-faction-board="<raceId>"]`, plus, for 16 and 17, exactly three `[data-three-step-type]`. A miss is an ERROR line.
- **`local-dev` ("Recordings and the walk") documents:** the four fixtures and the factions they name; the two checks and their printed lines; the commands of games R, S and T below, with the recordings that came from them.

- [ ] **Step 1:** Change the scripts, and add the four fixtures and the skill text.
- [ ] **Step 2:** `timeout 30m dotnet test ./Backend/Test/Server.Test/`: every case passes, the existing recordings included, before anything is recorded.
- [ ] **Step 3: Run the walks.** This checkout's apps on ports 5090 and 3010. Run the walks one at a time, each as the Global Constraints say (a background task, its limit in the command, its notification awaited, never a foreground wait), with `WALK_API_URL=http://localhost:5090 WALK_APP_URL=http://localhost:3010` in front:

```bash
WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-darkanians.json WALK_AUTOMA_FACTION=11 WALK_START_HEXES=I2-0 STEPS=8 timeout 15m node scripts/walk/solo.mjs   # game R: the Darkanians after the Automa's two mines
WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-moweyds.json WALK_AUTOMA_FACTION=11 WALK_START_HEXES=I4-0 STEPS=8 timeout 15m node scripts/walk/solo.mjs   # game S: the Moweyds' mine, their shuttle on the T F Mars, three-step types Volcanic, Terra, Swamp
WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-2p-new-factions.json WALK_START_HEXES=I2-0,I4-0 timeout 15m node scripts/walk/walk.mjs   # game T: the Tinkeroids' institute, then the Moweyds' mine; its 12 steps of the opening must pass
WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-space-giants.json WALK_AUTOMA_FACTION=11 WALK_START_HEXES=I4-0 STEPS=6 timeout 15m node scripts/walk/solo.mjs   # the Space Giants' start and first turns; not recorded (their action comes in 7b)
WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-darkanians.json WALK_AUTOMA_FACTION=11 WALK_START_HEXES=I2-0 WALK_FULL=1 WALK_PREFER=new-planets,ships timeout 45m node scripts/walk/solo.mjs   # a whole solo game with the Darkanians; not recorded
```

  **Note the game ids.** `solo.mjs` empties `.walk/` when it starts (its line 183), so before starting the next walk, copy each walk's printed game id (`walk: game <id>` from `walk.mjs`, `walk:solo: game <id>` from `solo.mjs`) from its output file under the scratchpad into the task's notes. Step 4 uses them.

  **How the games are judged.**
  - The Automa plays the Geodens (11), whose colour is neither pink nor turquoise.
  - Games R, S and T are judged by their steps passing and by their two checks' lines (`factions: ... checked`, `starting structures: ... checked`).
  - Each of games R, S and T gets at most three runs; the whole game two (the Global Constraints).
  - The whole game must print `walk:solo: ENDED` with its scores. The report says how many mines the Darkanians built and on which planet types. Their 1-step terraforming and 2-Q.I.C. Gaia planets are paid by the engine as the rule tests prove; the walk proves the page plays them.
  - When the whole game does not end for a reason that is not this part's, the report quotes the log's last lines and says so. A stop of the no-progress guard on the owed mine of the T F Mars' space 2-3, or on an owed move left without a hex after conversions (the two known bugs), is an environment-class stop. A failure at a starting structure, at a cost a new faction pays or at its board on the page is this part's, and is fixed here.
  - 06-round's live check 2 fails in every two-player walk, which then exits 1 for that reason alone. Say in the report which checks were red.

  | Game | Recording | |
  |---|---|---|
  | R | `solo-darkanians-lost-fleet` | new |
  | S | `solo-moweyds-lost-fleet` | new |
  | T | `opening-2p-new-factions-lost-fleet` | new |

- [ ] **Step 4: Add the three recordings.**
  - For each, run `pnpm recording:add <game id> <name>`, then `UPDATE_SNAPSHOTS=1 timeout 30m dotnet test ./Backend/Test/Server.Test/ --filter "FullyQualifiedName~GameListsTests"`.
  - `UPDATE_SNAPSHOTS=1` rewrites the line endings of every other recording's snapshots: restore those (`git checkout -- <path>` of each file not of these three names, or `git diff --ignore-cr-at-eol --stat` to find them), so that `git status --short Backend/Test/Server.Test` lists only files of these three names.
  - Then `timeout 30m dotnet test ./Backend/Test/Server.Test/`: every case passes.
- [ ] **Step 5:** Stop what you started; ports 5090 and 3010 free. **Step 6: Commit.**

```bash
git add scripts .claude/skills/local-dev/SKILL.md Backend/Test/Server.Test
git commit -m "test: the robot dictates and checks the new factions; three games with them are recorded" -m "<co-author line>"
```

If the apps cannot be started: commit Step 1 only and report that the recordings are owed.

---

### Task 9: The checks CI runs

**Commit rule:** commit on `feat/lost-fleet-new-factions-ground` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

**Shared machine:** the local database is shared with the owner's other checkout, whose apps may be running on ports 5080 and 3000: never reset the database, never stop the stack, never kill a process you did not start; this checkout's apps run on 5090 (API) and 3010 (website), and the robot takes `WALK_API_URL=http://localhost:5090 WALK_APP_URL=http://localhost:3010`.

- [ ] **Step 1: Compare the coverage.**
  - Run `pnpm rules:coverage`: it exits 1 as before this plan. Compare its uncovered members with a run on an export of the start commit `3b7655d5` (`git archive` into a scratch folder). On Windows the script compares backslash paths with the rows' forward slashes and lists every member as unlisted, so compare the two lists of uncovered members by hand, as slices 4e to 6 did.
  - **No new member may be uncovered without a truthful row** in `COVERAGE-EXCEPTIONS.md`. That covers every member of:
    - `Logic/LostFleet/NewFactions.cs`, `TerraformingBoard.cs`;
    - `Logic/Utils/StartingPlacement.cs`, `SeatedFaction.cs`, `Factory.cs`, `RaceUtils.cs`, `IncomeUtils.cs`, `TerraformationUtils.cs`;
    - `Logic/Catalog/GameCatalog.cs`, `ComponentSet.cs`;
    - `Logic/ActionHandlers/Setup/PlaceInitialStructureActionHandler.cs`, `AutomaSetupActionHandler.cs`, `SelectRaceActionHandler.cs`, `BidForRaceActionHandler.cs`;
    - `Logic/Board/BoardRandomizer.cs`;
    - `Commands/DictatedSetupValidator.cs`;
    - `Logic/Entities/Effects/RaceSelectedEffect.cs`, `Auction/AuctionEndedEffect.cs`, `Costs/ResourcesCost.cs`.

    Prefer a rule test; a row's reason names the arm and why no rule test reaches it.
  - **The rows this plan made untrue,** as checked on 2026-12-04:
    - `PlaceInitialStructureActionHandler.cs | DetermineNextPlayer` (the member is gone: remove the row);
    - `Factory.cs | InitialSetupPhase` ("Line 68 is an unused local": the local is gone; remove the row if the member is now covered, else correct its reason);
    - `RaceUtils.cs | GetInitialResearchStep` (now `GetInitialResearchSteps`: rename it, or remove it if the plural is covered);
    - `RaceUtils.cs | GetRacePlanetType` (the member is gone: remove the row);
    - `RaceUtils.cs | GetColor` ("Called only by the server's views" is untrue: `RaceUtils.RandomizeRaces` and `DictatedSetupValidator` use it, and Task 1's new arms may now be covered: correct the reason, or remove the row if the member is covered);
    - `BidForRaceActionHandler.cs | HandleImpl` (it cites "the short-circuit of line 65", which Task 3 moves: correct the line number, or the row if the arm changed).
  - **Line numbers.** A note that cites a line number this plan moved is corrected.
  - **Covered members.** A listed member that this plan made fully covered is removed from the table (the script fails on it).
  - **Committing.** When this step changed a file, commit before the next step:

```bash
git add Backend/Test/Rules.Test
git commit -m "test: the new factions' ground is covered or listed with a true reason" -m "<co-author line>"
```

  With nothing to commit, say so in the report.
- [ ] **Step 2: Run `local-ci`.** With a clean tree, run the `local-ci` skill on the sides the diff selects, with base `3b7655d5` (the commit the controller wrote in the header). It is the last thing run.
- [ ] **Step 3: Report.** The report gives:
  - the `local-ci` table;
  - the coverage comparison;
  - what the robot ran and what it saw on the pages;
  - the tests of an earlier part this plan changed: `RaceUtilsTests.InitialResearchStep`; the theory of `ExploreSpaceshipTests`; the nine `Server.Test` helpers; `SkipSetupWithDefaults`; `Boards.StartingHexes2P`; and any other the Global Constraints made it report;
  - rows LF-FACTION-02 and 04 with their provisional values (Darkanians 15 / 7 / 3, Moweyds 15 / 6 / 5), for the owner to confirm;
  - what is owed to parts 7b to 7d and slice 9 (the header's list);
  - any robot stop counted as environment-class, with its log lines;
  - the twelve author's calls above, as still open for the owner.
