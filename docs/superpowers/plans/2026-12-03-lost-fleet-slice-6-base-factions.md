# The Lost Fleet, slice 6: the changes to the base game's factions — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** In a Lost Fleet game the fourteen factions of the base game play as their Exploration boards say: the Ivits, the Bescods and the Lantids start with the adjusted values of LF p.8, the Xenos turn ore into power as a free action, the Gleens have a special action that adds 2 to their range once a round, and with fewer than 4 players the Lantids' planetary institute works as its adjustment tile says. The server offers and shows these, the website draws them, the robot uses the two new moves, and three games are recorded. A base game changes in nothing.

**Architecture:** The rules of this part belong to a faction's Exploration board, which every Lost Fleet game has: they are read from the game's expansion in one new class, `BaseFactionChanges`, and nowhere else. The starting values are set where a player's state is made (`Factory.InitialPlayerState`, which now takes the expansion). The Xenos' action is one more member of `Conversion`, handled where conversions are. The Gleens' action is one new action type with a handler of three existing effects, shaped as the range booster's action is: it leaves the mine, the Gaia project or the exploration owed. The Lantids' tile is a pure function of the expansion and the player count, read by the one handler that builds a mine. No new decision, effect class, stored member, route or migration.

**Tech Stack:** C# / .NET 11 (Engine, Server, xunit), SvelteKit 5 (`Frontend/Web`), Playwright scripts (`scripts/walk`).

**Spec:** `docs/superpowers/specs/2026-12-02-lost-fleet-expansion-design.md` — "Changes to the 14 base factions" (the whole section), "The four ships" ("Action: explore a ship": the costs, built by slice 4a), "The switch", "Constraints", "Anti-goals" (the question "is this an expansion game?" asked in one place), "Tests and the robot", row 6 of "Slices". Rulebook text: `.rulebook/lost-fleet.txt` (git-ignored; `pdftotext -layout ~/Downloads/GaiaProject_LostFleet_Rulebook.pdf .rulebook/lost-fleet.txt` when missing; on this machine the text is already made): LF p.8 ("Choosing Your Faction": the Exploration boards, the adjustments of the Ivits, the Bescods and the Lantids, the Lantids' adjustment tile), LF p.9 (the cost of a shuttle), LF p.11 ("7) Special Actions": the Gleens; "10) Free Actions": the Xenos), LF p.16 (the summary of the eighteen factions: a page of pictures, of which the text copy holds the names only). Pictures, under `Frontend/Web/static/assets/Resources`: `Races/Exploration/<Faction>.webp` (fourteen of the eighteen, 159 x 443), `Boards/Overlays/LantidsInstitute2P.webp` and `LantidsInstitute3P.webp` (268 x 120), `Races/Boards_rework/Lantids.webp` (2000 x 1268).

**Branch:** `feat/lost-fleet-base-factions`, cut from `epic/implement-lost-fleet` once slice 5 (`feat/lost-fleet-new-tiles`) is merged into it (the epic then holds slices 1 to 5 and the small fixes). Start commit: `3de613f3` (the controller made the branch; no task creates or switches a branch). When the slice is done the controller merges it into `epic/implement-lost-fleet` on this machine; nothing is pushed, no pull request is opened by this plan, and nothing ever touches `main`. The `dev-flow` skill still names `develop/upgrade`: that branch is retired, ignore those lines.

**Owed to later slices, to be said in the report of the last task:** (a) slice 7: the Space Giants' special action sits on their Exploration board as the Gleens' does; `RaceUtils.GetRaceActionInfo(player, game)`, the views' `RaceActionSpace` and the action space `Ships.svelte` draws on an Exploration board are where it goes. (b) slice 9: the Lantids' 3-player side and their printed ability with 4 players in a played Lost Fleet game (no game of 3 or 4 seats can be created yet: here both are tested as functions of the player count), and the robot's whole games with these factions. (c) the server's estimates of what a player could pay after conversions (`PayableColonization`, the offers of power actions and ship spaces) do not count the power the Xenos could make from ore: a move that needs it is offered once the conversion is made. (d) LF p.16 could not be read from the text copy: the owner's copy is where a change this plan missed would show (the author's call 9).

**What slices 4a to 5 leave, which this plan builds on** (read the code, it is the authority; this plan was drafted while 4d was being built and checked again on 2026-12-04 against `feat/lost-fleet-new-tiles` at `e572da40`, slices 1 to 5 complete; slice 5 then took one more fix commit and was merged into the epic as `3de613f3` (its fix moved `TransdimPlanetsInReach` from `ShipActionHandler` into `GaiaformingUtils`, beside the new `GaiaformingUtils.CanStartInstantGaiaProject(game, player)`, and gave `TechSteps.ReadyForATileAfterAnUpgrade` and `TileSteps.TakeAdvancedTile` an optional `upgradeTo`): where a name below differs from the code, follow the code and say so in the report). **Engine:** `Factory.InitialPlayerState(Race race, int turnOrder, int startingVPs = 10, int? auctionPoints = null)` and its three engine callers (`GameManager.CreateGame`, `RaceSelectedEffect`, `AuctionEndedEffect`); `RuleGame.Start` makes its states with its own call (`Factory.InitialPlayerState(race, ++turnOrder)`, a base game), and `RuleGame.StartLostFleet` / `StartLostFleetSolo` go through `CreateGame`; `IncomeUtils.GetBaseIncomes` (internal) and `PowerTokenIncome { SourceType = IncomeSource.Base, PowerTokens }`; `IncomeSource` ends with 4f's `Artifact`; `AreaThreePowerTokensGain(int)` (4b's federation token `ShipPowerTokens`, 4f's artifact income), applied by the internal `ResourceUtils.ApplyGain(Gain, ActionContext)` and recorded as a `PowerMoved` event from `BrainstoneLocation.Removed` to `Bowl3`; `LostFleetRules.ExplorationCost(Race)` and `Describe` with the rows LF-SHIP-07 to 10 (4a); `ExploreSpaceshipActionHandler.ExplorableShips(game, player)`; `UseRoundBoosterActionHandler`'s range booster (`SpecialActionUsedEffect((int)booster, SpecialActionType.RoundBooster)`, `RangeBoostGain(3)`, `PassTurnToPlayerEffect(Player.Id, List<ActionType>)` with `ColonizePlanet`, `StartGaiaProject` and, when `game.BoardState.LostFleet != null`, `ExploreSpaceship`) and slice 5's `GaiaProjectActionGainPower`, refused before use when its Gaia project cannot start; `BescodsResearchProgressActionHandler` (`SpecialActionUsedEffect(null, SpecialActionType.RaceAction)`, which sets `ActionState.HasUsedRaceAction`, cleared each round); `GameManager.HandleAction`'s `[RaceAction]` refusal ("... is reserved for race <Race>") and `CheckTheTurnAllowsTheAction` ("You have already taken this turn's action: ..." and "Your action is not over: you must build the mine, start the Gaia project or explore the spaceship it calls for, with only free actions besides"); `ConversionsActionHandler` (its local helpers `SpendOre`, `SpendPower`, its running clone of the player's power, the `[RaceAction]` check of `Validate`: "... because they are reserved for another race"); `ConversionEffect`'s eleven-parameter constructor; `ColonizePlanetActionHandler`'s `_targetHex`, `_isLantidsParasiteMine` and its line `if (_isLantidsParasiteMine && hasPlanetaryInstitute)` adding `ResourcesGain(new Resources { Knowledge = 2 }, "Planetary Institute")`; `TerraformationUtils.GetRaceNativePlanetType(Race)` (the engine's; `RaceUtils.GetRacePlanetType` is the views' and is listed in `COVERAGE-EXCEPTIONS.md` as called only by them); `RaceUtils.GetRaceActionInfo(PlayerInGame)` (the Bescods only; called only by `ActivePlayerResolver`); `GameDocumentSerializer.ToJson<T>` (public); `MapService.Distance(Hex, Hex)` (public static; `AutomaSelection.Distance` delegates to it, and `TileStepsTests` uses the latter); `ActionType.ExamineArtifact`, the last member of `ActionType` (4f); `Conversion.TaklonsBrainstoneToCredits` (20), the last of `Conversion`. **Rule tests:** `RuleGame.StartLostFleet(params Race[])`, `StartLostFleet(Action<DictatedSetup> dictate, params Race[])` (it invokes `dictate`: never a bare null) and `StartLostFleet(DictatedShip[], params Race[])`, whose setup names the map `Boards.LostFleet(2)` (the Twilight on `I1-0`, the T F Mars on `I3-0`, the Eclipse on `I5-0`), `Boards.LostFleetShips(2)`, `LostFleetEconomyTile`, `LostFleetExtensionTile`, `LostFleetArtifacts`, and slice 5's `LostFleetRoundTiles`, `LostFleetFinalTiles` and `LostFleetBoosters` (`GainOreGainKnowledge`, `GainPowerTokensGainOre`, `GainCreditsGainQic`, `TerraformActionGainCredits`, `BoostRangeGainPower`), so that no new tile of slice 5 is drawn in a rule test; `StartLostFleetSolo(Race person, Race automa, Spaceship automaShip = Spaceship.Eclipse, DictatedShip[]? ships = null)` and `StartLostFleetSolo(Action<DictatedSetup> dictate, Race person, Race automa)` (the solo board: the Rebellion on `I1-0`); `StartWithoutRaces(players, options)`; `SkipSetup(startingHexIds, boosters)`; `SkipSetupWithDefaults()` (each placement the next default hex of `Boards.DefaultStartingHexes`, each booster pick the first free one: in a 2-player game the second seat picks first, so the first seat holds `GainPowerTokensGainOre` and the second `GainOreGainKnowledge`); `Edit`, `EditGame`, `PlaceBuilding` (it recomputes the incomes of buildings), `Play`, `PlayAs`, `Refuses(race, action, messageContains)` returning `Refusal(bool Clean, ...)`, `GameAtAction(actionId)` (it also replays the `PassTurn` that follows the action asked for); `RuleSteps` (`SetPower`, `ExpectPower`, `Pass`, `FreeBooster`, `ResearchTo`, `PassUntilTurnOf`) and the internal `RaceSteps` of `Races/` (`ExpectResources`, `ExpectStartingPower`, `MineOn`); `ExploreSpaceshipTests` with `DeployingAShuttleCostsFiveVictoryPoints` (today Terrans, Xenos, Ivits), `TheCostOfAnExplorationBoardInWords` (today Terrans, BalTaks, Taklons, Nevlas, Itars) and its private `NextToTheEclipse(race)` (the race against the Xenos when it is the Terrans, against the Terrans otherwise; a mine on `7outlined-18`); `AuctionTests` (`BidForRaceAction`). **Server:** `ActivePlayerResolver` (`hasAvailableMines`, `hasAvailableGaiaformers`, `canUseRaceAction = RaceUtils.GetRaceActionInfo(player) != null && !player.Actions.HasUsedRaceAction`, the race action added with `Description = $"{player.RaceId} - {actionInfo.Name}"`, the private `SomePlanetMightBePaid(player, mapService, extraSteps, extraRange, powerSpentFirst, creditsSpentFirst = 0, knowledgeSpentFirst = 0)` and `SomeShipMightBeExplored(player, game, extraRange)`, the owed `ColonizePlanet` ("should colonize a planet"), `StartGaiaProject` (left out when no Gaiaformer can start one) and `ExploreSpaceship` ("should explore a spaceship") with `Conversions` beside them); `PlayerViews.PlayerState(player, game)` and its private `RaceActionSpace(PlayerInGame)` (the Bescods only); `ActionReader`'s `case ActionType.BescodsResearchProgress`; `PlayerStateViewModel` (System.Text.Json attributes, 4f's optional `ShuttlesLeft` and `Artifacts`); in `Server.Test` `ShipActionTests` (its create command with `"turnOrderSelectionMode":0`, its setup loop through `GameManager`, its private helpers `Arrange`, `View`, `ActivePlayer`, `Play`, `Offered`, `Moves`, `PutAShuttle`) and slice 5's `GaiaBoosterTests` (the fixture parsed with `JsonNode`, a key set, written back with `ToJsonString()`: the model for changing a fixture's keys in a test). **Website:** `enums.ts` (`Expansion`, `Conversion`, `ActionType`, `ActionSpaceKind`), `PlayerStateDto` in `interfaces.ts`, `store.game.expansion` read through `getGamePageContext()` (the conversions dialog already holds `store`), `ConversionsDialog.svelte` (its module `reducer`, which throws for a conversion without a case, and its column "Other"), `moves/event-parts.ts` (`powerMoved` words every token from `Removed` as `+n [power] tokens`, whatever its area), `workflows/utils.ts` (`fromRoundsAction`), `generic-action.workflow.ts` (`getMessage`, which throws for a type without a case), `ActionSpace.svelte` (a `kind: 'race'` space is a `RaceAction` element, its animation target found by the faction's player), `countActivatableActions` of `miscellanea.ts` (it counts `raceActionSpace` with no change), `PlayerBoard.svelte` (`buildingGeometries`, `boardElementStyle`, `isBescods`; it draws `raceActionSpace` for any player who has one) and `ships/Ships.svelte` (every seated player's Exploration board, `Races/Exploration/<faction>.webp`, at its own size). **Robot:** `common.mjs`'s creation checks (`checkShipPieces`, `checkBoardPieces`, `checkBoardPiecesOnPage`, `checkArtifacts`, `checkArtifactsOnPage`, `checkTiles`, `checkTilePicturesOnPage`; tabs clicked by a dispatched event on `button.tab`), called by `03-create.mjs` and `solo.mjs` after creating a game; `solo.mjs`'s `PREFERENCES` (`new-planets`, `ships`, `ship-actions`, `ship-pieces`, `extension`, `booster-action`), `WALK_SETUP`, `WALK_START_HEXES`, `WALK_AUTOMA_FACTION`, `WALK_BOOSTER`, `WALK_EXPECT_SHUTTLE`, `STEPS`, `WALK_FULL` and its no-progress guard (five refused or unchanged steps in a row stop the walk); the fixtures `base-2p.json` (factions `[6,1]`, every tile named), `lost-fleet-2p.json` (factions `[6,1]`; keys `map`, `ships`, `economyTile`, `extraAdvancedTile`, `artifacts`; no booster or scoring tile named), `lost-fleet-solo-planets.json` (factions `[1]`, the Rebellion on `I1-0`, `automaShip` 3) and slice 5's `lost-fleet-2p-tiles.json` and `lost-fleet-solo-tiles.json`; the Lost Fleet recordings `2p-artifact-lost-fleet`, `opening-2p-lost-fleet`, `opening-2p-tiles-lost-fleet`, `opening-solo-lost-fleet` and the seven `solo-*-lost-fleet`, whose factions are the Terrans (1), the Xenos (6), the Firaks (10), the Geodens (11) and the Itars (14). **What the earlier plans owe this slice:** LF-SHIP-12 (4a: the Gleens' exploration with 2 more range, `not-implemented` today); nothing else.

## Global Constraints

- Enums are stored and sent as numbers and `Frontend/Web/src/lib/dto/enums.ts` mirrors them by order: new members are appended, never inserted. This plan appends `Conversion.XenosOreToPowerTokenInAreaThree` (after `TaklonsBrainstoneToCredits`: value 21, Task 2) and `ActionType.GleensBoostRange` (after the last member, slice 4f's `ExamineArtifact`, Task 3), each mirrored in its task, and adds one enum, `LantidsInstituteSide` (2 members, Task 4, mirrored in Task 5 when a view first carries it).
- **Nothing new is written for a base game.** This plan adds no member to a stored class. The new stored class `GleensBoostRangeAction` is appended to the `[JsonDerivedType]` list of `PlayerAction`; only a Lost Fleet game with the Gleens ever holds one. The one new view member (`PlayerStateViewModel.LantidsInstituteTile`) is nullable and carries `[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]`; on the website it is optional (`?:`). `Backend/Test/Engine.Test/DataAccess/StoredMembers.baseline.txt` is never edited.
- A base game changes in nothing: the Ivits start with 2 and 4 power tokens, the Bescods with 1 knowledge, the Lantids have no token income and the ability their board prints, the Gleens' action and the Xenos' conversion are neither offered nor accepted. The base rule tests, the base recordings and their snapshots stay green and are not edited.
- **Here the expansion is the truth, not the board.** Slices 4b to 5 read what lies on the board (slice 5's neutral count on the planet-type tile aside); the rules of this part lie on no board. They hold when `game.Options.Expansion` is `LostFleet`, asked in one place: `BaseFactionChanges.HoldIn(game)` (and the `Expansion` handed to `Factory.InitialPlayerState`). No other line of this plan compares the expansion. The Lost Fleet recordings hold the Terrans, the Xenos, the Firaks, the Geodens and the Itars (Task 5 checks it before it changes a view): nothing this plan shows or offers changes for them, and a replay starts from the stored states, so **every existing recording passes through every task unchanged and none is replaced**. One that fails is a defect of this plan's code.
- A task that touches a view model, an enum the website reads or what the views offer follows the `api-contract` skill: both sides in that task's commit. The lists kept by hand that this plan extends: the `[JsonDerivedType]` list of `PlayerAction`; the `switch` of `Backend/Server/Games/ActionReader.cs`; on the website the mirrors of `Conversion` and `ActionType` in `enums.ts`, the reducer's `switch` of `ConversionsDialog.svelte` (it throws for a conversion without a case), the `switch` of `fromRoundsAction` (`workflows/utils.ts`: it throws for an action type without a case, so the server must not offer the Gleens' action before the page knows it) and `getMessage` of `generic-action.workflow.ts`.
- A move that is not allowed is refused the engine's usual way (handled false, a message), never by an exception. `InitializeImpl` of a handler runs before `Validate` and also when a rollback replays stored actions without validation: nothing added to one may throw.
- **The local database and the machine are shared.** Never reset the database, never stop the Supabase stack, never kill a process this session did not start. Ports 5080 and 3000 are left to the owner: robot runs use this checkout's apps on ports 5090 and 3010 (the `local-dev` skill, "Recordings and the walk"). This plan adds no migration.
- **No robot run may hang the work** (owner, 2026-12-03). Every robot command (`scripts/walk/walk.mjs`, `scripts/walk/solo.mjs`, `scripts/web-play.mjs`, `scripts/web-smoke.mjs`, and a throwaway Playwright script of this plan) is started as `<variables> timeout <limit> node <script>`: the script itself, not `pnpm walk`, `pnpm walk:full` or `pnpm walk:solo`, so that the kill reaches it; as a background task (`run_in_background`) whose output goes to a file under the scratchpad, never as a foreground command. The limits: `timeout 15m` for a walk of some steps, `timeout 45m` for a whole game (`WALK_FULL=1`). The walks stop themselves at 12 and 40 minutes: `WALK_TIMEOUT_MIN` is never raised. One walk at a time. A walk that fails or is stopped is run again at most twice (three runs in all; a whole game: two runs in all), with at most one fix in between and only in a script this plan changes; after that its proof is reported as owed, with the last 30 lines of `.walk/solo.log` or of its output, and the task goes on to its next step. Waiting for the API or the website to answer is an until-loop with an end (3 minutes). A `dotnet test` run is started with `timeout 30m` in front. When a task is over, what it started is stopped, ports 5090 and 3010 are free, and a `chrome-headless-shell` process left behind is named in the report, not hunted.
- In a solo Lost Fleet rule test the Automa explores and covers ships on its own turns: a test that plays turns there is made deterministic (the Hadsch Hallas as the Automa, or an arranged deck); such tests were flaky in slices 4b and 4c. This plan's one solo rule test (Task 4's `TheSoloGameUsesTheSoloSide`) plays no turn: it reads the game as creation leaves it.
- A task's own check is the commands its steps name. For the tasks that change the engine or the server (1 to 5) that is the whole Rules, Engine and Server suites, each started with `timeout 30m` in front, on purpose: these tasks touch the making of every player's state, the conversions and the mine, and only the full run shows a base rule test or the replay of a recording that they disturb. (The `dev-flow` skill asks for the side's narrow command per task; the controller accepted the full runs here knowingly, as in slice 5.) A rule test of an earlier part that fails because a Lost Fleet game's Ivits, Bescods or Lantids now start differently is reported with the line that failed; its assertion is changed only when it measured the very value LF p.8 changes, never loosened otherwise. Nobody runs the `local-ci` skill before the last task.
- Every commit is made on `feat/lost-fleet-base-factions`; its message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below). Never pass `--no-gpg-sign` or `--no-verify`.
- Rule tests: one row of `Backend/Test/Rules.Test/CHECKLIST.md` per rule, in a **new table `### Base factions`** placed after the table `### Tiles` (slice 5's), ids `LF-BASE-01` to `LF-BASE-10`; the existing row `LF-SHIP-12` (`not-implemented` today) becomes `tested` in Task 3. As checked on 2026-12-04, the part "The Lost Fleet" ends with slice 5's table `### Tiles` (LF-TILE-01 to 22), the last table of the file; `### Ships` ends at LF-SHIP-74 and `### Boards` holds LF-BOARD-01 to 12; no table `### Base factions` and no id `LF-BASE-NN` exist. If one exists when Task 1 starts, continue after its last row, shift every id of this plan by the same amount and say so in the report. Expected values come from the rulebook (`LF p.N`, `RB p.N`) and the pictures (`LF art <path>`), never from the engine; tests in `Backend/Test/Rules.Test/LostFleet/` with `[Trait("Rule", id)]`; a test that is not a rule carries `[Trait("Kind", "Other")]`. Games come from `RuleGame.StartLostFleet` (which names slice 5's `Boards.LostFleetRoundTiles`, `LostFleetFinalTiles` and `LostFleetBoosters`, so no new tile is drawn) or `StartLostFleetSolo`; a `Server.Test` game created from a fixture that names no tiles names its round boosters and round scoring tiles in the test (slice 5's rule). Never call `BoardShape` on a Lost Fleet map.
- Shell commands run from the repository root unless a step says otherwise. C# files use tabs. Comments say why, in plain English.
- **What the robot runs of slices 4e, 4f and 5 taught** (2026-12-04): `walk.mjs` exits 1 at 06-round's live check 2 on every 2-player game, base and Lost Fleet alike, as on main: judge a 2-player game by its steps. A whole 2-player game that ends then fails `13-refused.mjs` with "Local Supabase is not running" because `npx supabase status` cannot resolve its module on this machine: a game that printed `walk: ENDED` is what such a step proves. A solo walk empties `.walk/` when it starts: take 2-player screenshots after the last solo walk. `UPDATE_SNAPSHOTS=1` rewrites the line endings of every other recording's snapshots: restore those, commit only the recordings the task names. `pnpm rules:coverage` on Windows compares backslash paths with the rows' forward slashes, so it lists every member as unlisted: compare member lists by hand, as 4e, 4f and 5 did. **Two known bugs lie outside this slice** (slice 5's whole-game runs, owner notified): an owed move can be soft-locked (the conversions offered beside an owed move can spend the Q.I.C. its range needed, and the move then has no hex and cannot be given up), and the owed mine of the T F Mars' terraforming action (space 2-3) can be unpayable. A whole solo game may stall on either: the walk's no-progress guard stops it (five refused or unchanged steps in a row). Such a stop is an environment-class stop, not this slice's failure: the report quotes the log's last lines and names which of the two it was. A stall right after the Gleens' special action is this slice's when the action was offered with no move that could follow it (the offer test of Task 5 is wrong), and the known soft-lock when the move became impossible only through conversions made after it.

## The rules of this part (LF p.8, p.9, p.11; LF art Races/Exploration, Boards/Overlays)

**The Exploration boards (LF p.8).** "Once you have chosen your factions, you each take the Exploration board that corresponds to your faction. ... The cost of deploying one of your Exploration Shuttles is shown on the left, and any additional, faction-specific adjustments are at the top." The fourteen boards of the base factions, read from the pictures (the top of each board, then the cost above its shuttle):

| Faction | At the top of its board | Cost of a shuttle | Built by |
|---|---|---|---|
| Terrans, Ambas, Firaks, Geodens, Hadsch Hallas | nothing | 5 VP | slice 4a |
| Bal T'aks | nothing | 7 VP | slice 4a |
| Taklons | nothing | 5 VP and the brainstone to the Gaia area | slice 4a |
| Nevlas, Itars | nothing | 5 VP and 1 power token discarded | slice 4a |
| Ivits | two power areas, each with a 2 | 5 VP | Task 1 |
| Bescods | the knowledge track with its 3 lit | 5 VP | Task 1 |
| Lantids | a hand holding a power token marked +1 | 5 VP | Tasks 1 and 4 |
| Xenos | 1 ore, an arrow, a power token of area III marked +1 | 5 VP | Task 2 |
| Gleens | the red octagon of a special action with "+2" and the range arrow | 5 VP | Task 3 |

**The adjustments of the setup (LF p.8).** "There are some adjustments that affect game setup: The Ivits only receive 2 power in Area I and 2 power in Area II, and the Bescods start with 3 knowledge. For the Lantids, there is an adjustment that relates to their income during the game: They gain 1 power in Area I." In the base game the Ivits start with 2 and 4 tokens, the Bescods with 1 knowledge, and the Lantids have no token income (RACE-IVITS-01, RACE-BESCODS-01, RACE-LANTIDS-01 and 11).

**The Lantids' adjustment tile (LF p.8; LF art Boards/Overlays).** "If the Lantids faction has been chosen and there are fewer than 4 players, take the corresponding adjustment tile and use it to cover their Planetary Institute ability. (The solo/2-player side of the tile gives the Lantids 2 knowledge both when adding a mine to a colonized planet and when they build a mine on their home planet type, even if they do not use their faction ability. The 3-player side of the tile allows them to charge 1 additional power when adding a mine to a colonized planet.)" Both pictures keep the institute's income of 4 power. `LantidsInstitute2P.webp`: a mine on a blue planet, a mine beside another's, an arrow, 2 knowledge. `LantidsInstitute3P.webp`: a mine beside another's, an arrow, 2 knowledge and 1 power.

| Players (the Automa counted) | With the planetary institute, a mine beside another player's gives | A mine on a Terra planet gives |
|---|---|---|
| 2 (and the solo game) | 2 knowledge | 2 knowledge |
| 3 | 2 knowledge, and 1 power is charged | nothing |
| 4, and every base game | 2 knowledge (the board's own ability, RACE-LANTIDS-10) | nothing |

**The Gleens' special action (LF p.11).** "The Space Giants and the Gleens each have a special action on their Exploration board that they can use once per round. You cannot combine this special action with another action. ... The Gleens' special action allows you to perform one of the following actions once: 'Build a Mine', 'Start a Gaia Project', or 'Explore a Lost Fleet Spaceship,' with your basic range increased by 2 spaces. All the usual rules for performing the respective action still apply."

**The Xenos' free action (LF p.11).** "As a free action, the Xenos can spend 1 ore to gain 1 power (in area III)."

**The board the tests play on** (`Boards.LostFleet(2)`, every sector unrotated, worked out from `MapData.json`; Task 1 states it in a test, so a change of the board fails there). Starting mines by `SkipSetupWithDefaults`: the Gleens on `1-8` and `2-10`, the Xenos on `1-8`, `2-10` and `3-18`, the Terrans and the Lantids on `1-7` and `3-16`; its boosters: the first seat holds `GainPowerTokensGainOre`, the second `GainOreGainKnowledge` (the second seat picks first, each the first free of `Boards.LostFleetBoosters`). The ships of `Boards.LostFleet(2)`: the Twilight on `I1-0`, the T F Mars on `I3-0`, the Eclipse on `I5-0`; on the solo board of `Boards.LostFleet(1)` and of the fixture `lost-fleet-solo-planets.json` the Rebellion stands on `I1-0` in the Twilight's place.

| Space | Holds | Distances |
|---|---|---|
| `6outlined-15` | a Desert planet (the Gleens' home type: no terraforming) | 3 from `1-8`, 10 from `2-10`, 5 from `1-7` |
| `2-17` | a Transdim planet | 2 from `2-10`, 5 from `1-8` |
| `3-12` | an Ice planet | 5 from `2-10`, 8 from `1-8` |
| `I5-0` | the Eclipse | 1 from `1-8` |
| `I1-0` | the Twilight | 3 from `2-10`, 4 from `1-8` |
| `I3-0` | the T F Mars | 4 from `1-8`, 8 from `2-10` |
| `3-18` | a Desert planet | 1 from `3-16` |
| `4-15` | a Terra planet (the Lantids' home type) | 5 from `3-16`, 7 from `1-7`, 4 from `3-18` |
| `4-0` | a Titanium planet | 1 from `3-16` and from `3-18` |

On the base game's board (`RuleGame.Start`, the 2-player introductory map) the Terra planet `4-15` is 3 spaces from `3-16`.

The Gleens of these games have a range of 1 (level 1 of Navigation, RB p.22) and no Q.I.C. (RACE-GLEENS-01): without their special action they reach neither `6outlined-15`, nor `2-17`, nor the Twilight.

**Author's calls** (the rulebook is silent). **For the owner to confirm:**
1. The Gleens' special action is a move of its own that leaves the mine, the Gaia project or the exploration owed, as the range booster of the base game does. The engine accepts it whenever it is unused that round and the turn's action is still to take; the page offers it only when one of the three could follow (the booster's test, with 2 in the place of 3).
2. "Basic range increased by 2" adds to what Q.I.C. add (2 more each) and to the range tile of a ship. It does not add to the range booster or to the Twilight's knowledge action: each of those is an action that owes its own move, and the special action "cannot be combined with another action".
3. The Xenos may make the exchange any number of times, whenever free actions are allowed. The token is a new one from the supply and is power in area III at once: it can be spent by a later exchange of the same batch of conversions.
4. On the solo/2-player side a mine the Lantids build beside another player's on a Terra planet gives 2 knowledge, not 4. The knowledge for the home type is given for every mine built by "Build a Mine" on a Terra planet, a mine given by a ship's piece included; the starting mines stand before the institute does.
5. The Lantids' tile goes by the number of players in the game with the Automa counted: the solo game uses the solo/2-player side, as the tile's name says.
6. The power of the 3-player side is charged at once and without a choice, as the power of a shuttle's space is.
7. The Lantids' token is an income of every round from the first, beside the 1 ore and 1 knowledge of their board; when they also have power to charge it takes its place in the order they choose, as the Itars' token does.
8. A Lost Fleet game stored before this part keeps the starting values and incomes its factions were created with; the Gleens' action, the Xenos' exchange and the Lantids' tile hold in it from its next move on (the app has no users: nothing is migrated).
9. Nothing else of a base faction changes: the eleven other Exploration boards show only the cost of a shuttle, and LF p.16, a page of pictures, could not be read from the text copy.
10. The website shows the Gleens' action on their Exploration board in the Ships view and in the list of actions, and the Lantids' tile over the institute's ability on their faction board; the sentence that board prints about the institute stays readable under the picture.
11. What the server offers does not count the power the Xenos could make from ore (the header's (c)).

The owner's settled rulings stand and are not re-asked: the Lantids' mine beside another player's on asteroids or a protoplanet is an ordinary shared mine (so it gives the institute's 2 knowledge like any other); exploring is refused to a player with fewer VP than it costs; the Nevlas and the Itars discard their token from area I first.

Not in this part: the four new factions and the Space Giants' special action (slice 7); the Automa's tiebreaks and difficulty (slice 8); 3 and 4 seats (slice 9).

## Review Focus

1. A base game plays as before in every one of these rules: the three starting values, no token income, no home-type knowledge, the Gleens' action and the Xenos' exchange refused cleanly and never offered. And a faction's start is the same however it comes to its player: dictated, drawn, chosen in turn order or won in an auction. Tests in Tasks 1, 2, 3, 4 and 5.
2. The Gleens' action stands alone: once a round; refused after the turn's action and while another action's move is owed; after it nothing but the three moves and free actions is accepted; the 2 are used up by the move and gone with it; an out-of-range target is still refused and leaves the move owed. Tests in Task 3.
3. What the page offers is what the engine accepts: the Gleens' action is offered only when a mine, a Gaia project or an exploration could follow it, the three owed moves are then offered with the hexes the engine takes, and a rollback replays the action. Tests in Tasks 3 and 5.
4. The Xenos' token inside a batch: ore, then the token spent in the same post; with no ore the whole batch is refused and nothing changes; another faction's post of it is refused. Tests in Task 2.
5. The Lantids' tile by the count of players and by the planet: 2 knowledge once for a shared mine on a Terra planet; nothing without the institute; nothing for a Terra mine with 3 or 4 players; the token income still there after their buildings change. Tests in Tasks 1 and 4.

---

### Task 1: The ground and the starting values of the Ivits, the Bescods and the Lantids

**Commit rule:** commit on `feat/lost-fleet-base-factions` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

**Files:**
- Create: `Backend/Libraries/Engine/Logic/LostFleet/BaseFactionChanges.cs`
- Modify: `Backend/Libraries/Engine/Logic/Utils/Factory.cs`, `Logic/GameManager.cs` (`CreateGame`), `Logic/Entities/Effects/RaceSelectedEffect.cs`, `Logic/Entities/Effects/Auction/AuctionEndedEffect.cs`
- Modify: `Backend/Test/Rules.Test/CHECKLIST.md`, `Backend/Test/Rules.Test/LostFleet/ExploreSpaceshipTests.cs`; Create: `Backend/Test/Rules.Test/LostFleet/BaseFactionStartTests.cs`
- Modify: `docs/superpowers/specs/2026-12-02-lost-fleet-expansion-design.md` ("The author's calls": Step 1)

**Interfaces:**
- Consumes: `Factory.InitialPlayerState` and its three engine callers (`RuleGame.Start` keeps its own call: a base game); `PowerTokenIncome`, `IncomeSource.Base`; `GameDocumentSerializer.ToJson<T>`; `RuleGame.StartLostFleet`, `StartWithoutRaces`, `SkipSetup`, `SkipSetupWithDefaults`, `Edit`, `PlaceBuilding`, `SkipToRound`; `RuleSteps.ExpectPower`, `Pass`; the internal `RaceSteps` of `Rules.Test.Races` (`ExpectResources`, `ExpectStartingPower`); `AuctionTests`' way of playing `SelectRaceAction` and `BidForRaceAction` with `PlayAs`.
- Produces:

```csharp
// Logic/LostFleet/BaseFactionChanges.cs
/// <summary>
/// What The Lost Fleet changes for the fourteen factions of the base game (LF p.8, p.11; LF art Races/Exploration). The
/// changes are printed on a faction's Exploration board, which every game with the expansion has and no other: this class
/// is the one place that asks which game it is.
/// </summary>
public static class BaseFactionChanges
{
	/// <summary>True in a game played with The Lost Fleet, whatever lies on its board.</summary>
	public static bool HoldIn(GaiaProjectGame game);          // game.Options?.Expansion == Expansion.LostFleet
	/// <summary>
	/// The state a faction starts with (LF p.8): the Ivits with 2 power tokens in area I and 2 in area II, the Bescods with 3
	/// knowledge, the Lantids with 1 power token of income beside their board's. The state itself, changed, is returned;
	/// without the expansion, and for every other faction, it is returned as it came.
	/// </summary>
	public static PlayerState AtStart(Race race, PlayerState state, Expansion expansion);
}

// Logic/Utils/Factory.cs: one more optional parameter, last; the state it built goes through AtStart
public static PlayerState InitialPlayerState(Race race, int turnOrder, int startingVPs = 10, int? auctionPoints = null, Expansion expansion = Expansion.None);
```

  - The Lantids' token is `new PowerTokenIncome { SourceType = IncomeSource.Base, PowerTokens = 1 }`, added to the state's `Incomes`: a base income is never recomputed, so it stays when the incomes of buildings, areas and boosters are.
  - The three callers hand the game's expansion on, by name (`expansion:`): `GameManager.CreateGame` (`command.Options.Expansion`), `RaceSelectedEffect` and `AuctionEndedEffect` (`game.Options.Expansion`). `RuleGame.Start` and every other caller of the tests keep their calls: the default is the base game.
  - `RaceUtils.HardcodedValuesForRaces` is not touched: it is the faction board.

- [ ] **Step 0:** `.rulebook/lost-fleet.txt` is already made on this machine; make it with the header's command only if it is missing.
- [ ] **Step 1: Add the checklist table**, after the table `### Tiles`, and the spec's line:

```markdown
### Base factions

| Id | Rule | Source | Status |
|----|------|--------|--------|
| LF-BASE-01 | With the expansion the Ivits start with 2 power tokens in area I and 2 in area II | LF p.8; LF art Races/Exploration/Ivits.webp | tested |
| LF-BASE-02 | With the expansion the Bescods start with 3 knowledge | LF p.8; LF art Races/Exploration/Bescods.webp | tested |
| LF-BASE-03 | With the expansion the Lantids gain 1 power token as income, placed in area I | LF p.8; LF art Races/Exploration/Lantids.webp | tested |
| LF-BASE-04 | Every other starting value and income of a base faction is the one its faction board prints | LF p.8; LF art Races/Exploration | tested |
```

  In the spec, append to "The author's calls": `- The base factions (slice 6): the Gleens' special action is a move of its own that leaves the mine, the Gaia project or the exploration owed, as the range booster does, and does not add to another action's range; the Xenos' new token is power at once; with the solo/2-player tile a Lantids mine beside another player's on a Terra planet gives 2 knowledge once; the tile goes by the number of players with the Automa counted; nothing else of a base faction changes (slice 6's plan lists these calls in full).`
- [ ] **Step 2: Write the failing tests** (`BaseFactionStartTests.cs`; the class summary quotes LF p.8 and repeats the table "The board the tests play on"):

```csharp
[Fact][Trait("Rule", "LF-BASE-01")] public void TheIvitsStartWithTwoTokensInEachOfTheFirstTwoAreas()
// RuleGame.StartLostFleet(Race.Ivits, Race.Bescods), before any move: ExpectStartingPower(g, Ivits, 2, 2, 0) and
// ExpectResources(g, Ivits, ore: 4, credits: 15, knowledge: 3, qic: 1) (the rest of RACE-IVITS-01)
[Fact][Trait("Rule", "LF-BASE-02")] public void TheBescodsStartWithThreeKnowledge()
// the same game: ExpectResources(g, Bescods, ore: 4, credits: 15, knowledge: 3, qic: 1), ExpectStartingPower(g, Bescods, 2, 4, 0)
[Fact][Trait("Rule", "LF-BASE-03")] public void TheLantidsGainAPowerTokenInAreaOneEachRound()
// RuleGame.StartLostFleet(Race.Lantids, Race.Xenos).SkipSetup(the Lantids on 1-7 and 3-16 with GainOreGainKnowledge, the
// Xenos on 1-8, 2-10 and 3-18 with GainCreditsGainQic): round 1's income is paid and nothing of it charges power:
// ExpectPower(g, Lantids, 5, 0, 0) (4 on the board, RACE-LANTIDS-01, and the token). Then PlaceBuilding(Lantids, "4-0",
// Mine) (their incomes of buildings are worked out anew), the Lantids pass with TerraformActionGainCredits,
// g.SkipToRound(2): ExpectPower(g, Lantids, 6, 0, 0)
[Theory][Trait("Rule", "LF-BASE-04")] /* one [InlineData] for each of the fourteen factions */
public void NothingElseOfAFactionsStartChanges(Race race)
// LF p.8 names three adjustments and the eleven other Exploration boards show none: the state
// Factory.InitialPlayerState(race, 1, expansion: Expansion.LostFleet), written with GameDocumentSerializer.ToJson(state)
// (the stored format, with $type on the incomes and no computed member: plain System.Text.Json would also write the
// getter-only properties), is the text of
// Factory.InitialPlayerState(race, 1) once the adjustment is taken back (the Ivits' area II set to 4, the Bescods'
// knowledge to 1, the Lantids' last income removed, after checking it is a PowerTokenIncome of 1 with the source Base);
// for the eleven nothing is taken back
[Fact][Trait("Kind", "Other")] public void ABaseGameStartsAsTheFactionBoardsPrint()
// Review Focus 1: RuleGame.Start(Race.Ivits, Race.Bescods): the Ivits' power 2, 4, 0, the Bescods' knowledge 1.
// RuleGame.Start(Race.Lantids, Race.Xenos) with the SkipSetup of the test above: ExpectPower(g, Lantids, 4, 0, 0)
[Fact][Trait("Kind", "Other")] public void AFactionChosenOrWonInAnAuctionStartsTheSameWay()
// Review Focus 1: RuleGame.StartWithoutRaces(2, new GameOptions { GameName = "Factions", Expansion = Expansion.LostFleet,
// FactionSelectionMode = RaceSelectionMode.TurnOrder }): P1 plays SelectRaceAction { Race = Ivits }: power 2, 2, 0. The
// same options with Auction = true: P1 puts up the Ivits, P2 the Bescods, P1 bids 0 for the Ivits, P2 0 for the Bescods
// (BidForRaceAction, as AuctionTests plays it): the Ivits' power is 2, 2, 0 and the Bescods' knowledge 3. The same two
// games without Expansion: 2, 4, 0 and 1
[Fact][Trait("Kind", "Other")] public void TheBoardHoldsWhatTheFactionTestsUse()
// RuleGame.StartLostFleet(Race.Gleens, Race.Terrans).SkipSetupWithDefaults(): the Gleens' mines stand on 1-8 and 2-10,
// their NavigationRange is 1 and their Q.I.C. 0; every row of the table "The board the tests play on": the planet type or
// the spaceship of the space, and each distance (`MapService.Distance(g.Hex(a), g.Hex(b))`; `TileStepsTests` measures with `AutomaSelection.Distance`, which delegates to it). And on
// RuleGame.Start(Race.Lantids, Race.Xenos).SkipSetupWithDefaults(): 4-15 is a Terra planet 3 spaces from 3-16
```

  In `ExploreSpaceshipTests.cs`: the theory of LF-SHIP-07 (`DeployingAShuttleCostsFiveVictoryPoints`) gains the seven other factions whose board shows 5 VP and nothing else at its left: `Lantids`, `Ambas`, `Gleens`, `HadschHallas`, `Bescods`, `Firaks`, `Geodens`; `TheCostOfAnExplorationBoardInWords` gains the same seven and `Xenos` and `Ivits` with `"5 VP"`. Its helper `NextToTheEclipse(race)`, which today seats the race against the Xenos only when it is the Terrans, seats it against the Xenos when the race is the Terrans or the Lantids (two factions of one colour cannot share a game) and against the Terrans otherwise. They need no code of this task and must pass as soon as the project compiles: they pin the fourteen boards.
- [ ] **Step 3:** Run `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "FullyQualifiedName~BaseFactionStartTests|FullyQualifiedName~ExploreSpaceshipTests"`: FAIL (compile error: `expansion` is no parameter of `InitialPlayerState`).
- [ ] **Step 4:** Implement `BaseFactionChanges` (`HoldIn`, `AtStart`) and the parameter with its three callers.
- [ ] **Step 5:** Run `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "Status!=KnownBug"`, `timeout 30m dotnet test ./Backend/Test/Engine.Test/ --filter "Category!=LocalSupabase"`, `timeout 30m dotnet test ./Backend/Test/Server.Test/`: all PASS, the base recordings and the Lost Fleet recordings included. The earlier Lost Fleet rule tests that seat the Ivits or the Lantids (`MapSpacesTests`, `NewPlanetsTests`, `NewFinalTileTests`, `NewRoundTileTests`, `ShipActionTargetTests`) measure no value LF p.8 changes, as read on 2026-12-04: one that fails now is reported, as the Global Constraints say.
- [ ] **Step 6: Commit**

```bash
git add Backend/Libraries/Engine Backend/Test/Rules.Test docs/superpowers/specs/2026-12-02-lost-fleet-expansion-design.md
git commit -m "feat(engine): the base factions' starting values in a Lost Fleet game" -m "The Ivits start with 2 and 2 power tokens, the Bescods with 3 knowledge, and the Lantids gain a power token each round (LF p.8). The expansion is asked in one class, BaseFactionChanges." -m "<co-author line>"
```

---

### Task 2: The Xenos' free action: 1 ore for a power token in area III

**Commit rule:** commit on `feat/lost-fleet-base-factions` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

Follow the `api-contract` skill: both sides of the contract in this task's commit (`Conversion` gains a member the website posts).

**Files:**
- Modify: `Backend/Libraries/Engine/Enums/Conversion.cs`, `Logic/ActionHandlers/Rounds/ConversionsActionHandler.cs`, `Logic/Entities/Effects/ConversionEffect.cs`
- Modify: `Frontend/Web/src/lib/dto/enums.ts`, `Frontend/Web/src/lib/game-page/dialogs/conversions/ConversionsDialog.svelte`, `Frontend/Web/src/lib/game-page/moves/event-parts.ts`
- Modify: `Backend/Test/Rules.Test/CHECKLIST.md`; Create: `Backend/Test/Rules.Test/LostFleet/XenosOreToPowerTests.cs`

**Interfaces:**
- Consumes: `BaseFactionChanges.HoldIn` (Task 1); the local helpers of `ConversionsActionHandler.HandleImpl` (`SpendOre`, which refuses with "Illegal conversion cannot decrease ores below 0.", and `SpendPower`) and its running clone of the player's power; `RaceActionAttribute`, which `Validate` already reads to refuse another faction's conversion ("... because they are reserved for another race"); `AreaThreePowerTokensGain` and the internal `ResourceUtils.ApplyGain(Gain, ActionContext)`, the one place that puts new tokens in area III (4b's federation token `ShipPowerTokens`, 4f's artifact income).
- Produces:

```csharp
// Conversion, appended after TaklonsBrainstoneToCredits (value 21)
[RaceAction(Race.Xenos)]
XenosOreToPowerTokenInAreaThree

// ConversionEffect: a property set by object initializer; the constructor keeps its eleven parameters
/// <summary>New power tokens placed in area III (the Xenos' free action of the Lost Fleet, LF p.11).</summary>
public int NewPowerTokensInAreaThree { get; set; }
```

  - `ConversionsActionHandler.HandleImpl`, the new case: `SpendOre()`; the running copy's `power.Bowl3` is raised by 1, so that a later conversion of the same action can spend the token; a counter that ends in `NewPowerTokensInAreaThree`.
  - `ConversionsActionHandler.Validate`, after the check of another faction's conversions: an action that holds this conversion in a game where `!BaseFactionChanges.HoldIn(game)` is refused with `"The Xenos' exchange of ore for power belongs to The Lost Fleet."`.
  - `ConversionEffect.ApplyTo`, before the burned power and before any cost is applied (the tokens must lie in area III when the power of the same batch is spent): with `NewPowerTokensInAreaThree > 0`, the tokens are placed by `ResourceUtils.ApplyGain(new AreaThreePowerTokensGain(n), new ActionContext(new NullAction { PlayerId = PlayerId }, game))`, as the effect applies its other gain, the `MoveEvent` that gain's own effect records is recorded here (kind `PowerMoved`, that amount, from `BrainstoneLocation.Removed` to `Bowl3`), and the log gains `" Places {n} new power in area III."`. The ore is in the net variation the effect already spends.
  - Website: `Conversion` in `enums.ts` gains the member at the same place. `ConversionsDialog.svelte`: the reducer's case (`resources.ores -= 1; power.bowl3 += 1;`); in the column "Other", for a player who is the Xenos in a game whose `store.game.expansion` is `Expansion.LostFleet`, a button `'Ore -> Power in area III'`, disabled without ore, carrying `data-conversion="xenos-power"` (the robot of Task 7 clicks it). No button in a base game or for another faction. `powerMoved` of `moves/event-parts.ts` words every token that comes from the supply as `+n [power] tokens`, whatever its area: for one that comes to bowl 3 it reads `+n [power] tokens in bowl 3`. 4b's federation token `ShipPowerTokens` and 4f's artifact income already record tokens coming to bowl 3: they read so too from this task on, which is truer; nothing tests the wording.

- [ ] **Step 1: Add the checklist row:**

```markdown
| LF-BASE-05 | With the expansion the Xenos may, as a free action, spend 1 ore to gain 1 power token placed in area III | LF p.11; LF art Races/Exploration/Xenos.webp | tested |
```

- [ ] **Step 2: Write the failing tests** (`XenosOreToPowerTests.cs`; games are `RuleGame.StartLostFleet(Race.Xenos, Race.Terrans).SkipSetupWithDefaults()`, the Xenos first; the ore, credits and power each test names are arranged with `g.Edit` before its first move (round 1's income and the booster have changed what the Xenos started with), except in the rollback test, which arranges nothing; `Exchange(n)` is a `ConversionsAction` holding the conversion n times):

```csharp
[Fact][Trait("Rule", "LF-BASE-05")] public void OneOreBuysAPowerTokenInAreaThree()
// the Xenos with 4 ore and power 2, 4, 0 (arranged with g.Edit): Exchange(1): 3 ore, power 2, 4, 1 (one token more in all). Exchange(2) after it:
// 1 ore, power 2, 4, 3. It is a free action (LF p.11, RB p.16): the Xenos are still the active player and their
// Pass(FreeBooster(g)) is accepted
[Fact][Trait("Rule", "LF-BASE-05")] public void TheNewTokenIsPowerAtOnce()
// Review Focus 4, the author's call 3: 2 ore, 0 credits, power 0, 0, 0 (arranged with g.Edit): one action [the exchange, PowerToCredit]: 1 ore,
// 1 credit, power 1, 0, 0 (the token came to area III and, spent, went to area I: RB p.16). A second game, 4 ore and power
// 0, 0, 0: [the exchange four times, PowerToQic]: 0 ore, 1 Q.I.C. more, power 4, 0, 0
[Fact][Trait("Kind", "Other")] public void WithoutOreTheWholeBatchIsRefused()
// Review Focus 4: 1 ore (arranged with g.Edit): Exchange(2) is refused cleanly (Refusal.Clean), the message names the ore; Refuses has made sure
// nothing changed
[Fact][Trait("Kind", "Other")] public void OnlyTheXenosOfALostFleetGameHaveIt()
// Review Focus 1: RuleGame.StartLostFleet(Race.Terrans, Race.Xenos).SkipSetupWithDefaults(): the Terrans' Exchange(1) is
// refused cleanly ("reserved for another race"). RuleGame.Start(Race.Xenos, Race.Terrans).SkipSetupWithDefaults(), a base
// game: the Xenos' Exchange(1) is refused cleanly ("Lost Fleet")
[Fact][Trait("Kind", "Other")] public void ARollbackReplaysTheExchange()
// no arranged state: the Xenos play Exchange(1), then Pass; g.GameAtAction(the exchange's id) has the Xenos' ore and
// power as they were right after the exchange
```

- [ ] **Step 3:** Run `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "FullyQualifiedName~XenosOreToPowerTests"`: FAIL (compile error).
- [ ] **Step 4:** Implement both sides.
- [ ] **Step 5:** Run `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "Status!=KnownBug"`, `timeout 30m dotnet test ./Backend/Test/Engine.Test/ --filter "Category!=LocalSupabase"`, `timeout 30m dotnet test ./Backend/Test/Server.Test/`, `cd Frontend/Web && pnpm check`: all PASS, 0 errors.
- [ ] **Step 6: Commit**

```bash
git add Backend/Libraries/Engine Backend/Test/Rules.Test Frontend/Web/src
git commit -m "feat: the Xenos' free action of the Lost Fleet" -m "1 ore for a power token placed in area III (LF p.11), as one more conversion: refused in a base game and to every other faction; the conversions dialog offers it to the Xenos of a Lost Fleet game." -m "<co-author line>"
```

---

### Task 3: The Gleens' special action: 2 more range, once a round

**Commit rule:** commit on `feat/lost-fleet-base-factions` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

Follow the `api-contract` skill: `ActionType` gains a member; its mirror in `enums.ts` goes in this task's commit. The server neither offers nor reads the action before Task 5.

**Files:**
- Create: `Backend/Libraries/Engine/Model/Actions/GleensBoostRangeAction.cs`, `Backend/Libraries/Engine/Logic/ActionHandlers/Rounds/GleensBoostRangeActionHandler.cs`
- Modify: `Backend/Libraries/Engine/Enums/ActionType.cs`, `Model/Actions/PlayerAction.cs`, `Logic/LostFleet/BaseFactionChanges.cs`
- Modify: `Frontend/Web/src/lib/dto/enums.ts`
- Modify: `Backend/Test/Rules.Test/CHECKLIST.md`; Create: `Backend/Test/Rules.Test/LostFleet/GleensSpecialActionTests.cs`

**Interfaces:**
- Consumes: `BaseFactionChanges.HoldIn`; `SpecialActionUsedEffect(null, SpecialActionType.RaceAction)` (it sets `ActionState.HasUsedRaceAction`, cleared with the round), `RangeBoostGain`, `PassTurnToPlayerEffect(playerId, List<ActionType>)`, as `UseRoundBoosterActionHandler` uses them for the range booster; the handlers of the mine, the Gaia project and the exploration, which already measure with `NavigationRange` and clear the bonus (`ClearTempStatsEffect`): none of them changes. Handlers are found by reflection: nothing registers the new one.
- Produces:

```csharp
// ActionType, appended after its last member (slice 4f's ExamineArtifact)
[AvailableInPhase(GamePhase.Rounds)]
[RaceAction(Race.Gleens)]
[Description("use the Gleens' special action")]
GleensBoostRange

// Model/Actions/GleensBoostRangeAction.cs — [JsonDerivedType(typeof(GleensBoostRangeAction), nameof(GleensBoostRangeAction))] appended to PlayerAction's list
/// <summary>The special action of the Gleens' Exploration board (LF p.11): one mine, Gaia project or exploration with 2 more range.</summary>
public class GleensBoostRangeAction : PlayerAction   // Type => ActionType.GleensBoostRange; ToString() => "uses the special action of the Exploration board: 2 more range"

// BaseFactionChanges
/// <summary>LF p.11; LF art Races/Exploration/Gleens.webp.</summary>
public const int GleensRangeBonus = 2;

// Logic/ActionHandlers/Rounds/GleensBoostRangeActionHandler.cs
public class GleensBoostRangeActionHandler : ActionHandlerBase<GleensBoostRangeAction>
```

  - `HandleImpl`, the three effects in the booster's order: the special action used, `RangeBoostGain(BaseFactionChanges.GleensRangeBonus)`, and the turn kept with the moves `ColonizePlanet`, `StartGaiaProject` and, when `game.BoardState.LostFleet != null`, `ExploreSpaceship`.
  - `Validate`: without `BaseFactionChanges.HoldIn(game)`: `"The Gleens' special action is on their Exploration board: this game is played without The Lost Fleet."`; with `Player.Actions.HasUsedRaceAction`: `"You have already used your special action in this round"`. Nothing else: another faction is refused by `GameManager` through `[RaceAction]` ("reserved for race Gleens"), a second action of the turn and an action while a move is owed by `CheckTheTurnAllowsTheAction`.
  - `enums.ts`: `GleensBoostRange` appended to `ActionType`.

- [ ] **Step 1: Add the checklist rows** to the table `### Base factions`, and set the row `LF-SHIP-12` of the table `### Ships` to `tested`:

```markdown
| LF-BASE-06 | With the expansion the Gleens have a special action, once a round: one "Build a Mine", "Start a Gaia Project" or "Explore a Lost Fleet Spaceship" with their basic range 2 higher | LF p.11; LF art Races/Exploration/Gleens.webp | tested |
| LF-BASE-07 | The Gleens' special action cannot be combined with another action, and the usual rules of the action it gives still apply | LF p.11 | tested |
```

- [ ] **Step 2: Write the failing tests** (`GleensSpecialActionTests.cs`; the class summary quotes LF p.11 and names the board: `Start()` is `RuleGame.StartLostFleet(Race.Gleens, Race.Terrans).SkipSetupWithDefaults()`, the Gleens first with mines on `1-8` and `2-10`, a range of 1 and no Q.I.C.; `Special` is `new GleensBoostRangeAction()`; the moves are `MineOn` of `RaceSteps`, `new StartGaiaProjectAction { HexId = ... }` and `new ExploreSpaceshipAction { Ship = ... }`):

```csharp
[Fact][Trait("Rule", "LF-BASE-06")] public void AMineThreeSpacesAway()
// MineOn("6outlined-15") is refused cleanly ("out of range"). Special: the Gleens' RangeBoost is 2 and their
// NavigationRange 3. MineOn("6outlined-15"): a mine of theirs stands there for 1 ore and 2 credits (RB p.11: their home
// type) and no Q.I.C.; afterwards NavigationRange is 1 again
[Fact][Trait("Rule", "LF-BASE-06")] public void AGaiaProjectTwoSpacesAway()
// ResearchTo(g, Gleens, ResearchTrackType.Gaiaformation, 0, 1) gives them a Gaiaformer (RB p.22) and the turn again;
// power set to 6, 0, 0. StartGaiaProject on 2-17 is refused cleanly ("not in range"). Special, then the same move: their
// Gaiaformer stands on 2-17 and 6 tokens lie in their Gaia area (RB p.12)
[Fact][Trait("Rule", "LF-BASE-06")][Trait("Rule", "LF-SHIP-12")] public void ASpaceshipThreeSpacesAway()
// 10 VP. The exploration of the Twilight is refused cleanly ("out of range"). Special, then the exploration: the Twilight
// holds one shuttle, theirs, on space 1; 5 VP left (LF p.9); no Q.I.C. spent. A second game, the Gleens given 1 Q.I.C.:
// the T F Mars, 4 spaces away, is refused before Special (1 + 2 from the Q.I.C. = 3) and explored after it, for that
// Q.I.C. (3 + 2 = 5): Q.I.C. still add their range (LF p.9)
[Fact][Trait("Rule", "LF-BASE-06")] public void OnceARound()
// Special, MineOn("6outlined-15"), PassTurnAction, PassUntilTurnOf(g, Gleens) (the Terrans pass the round): a second
// Special is refused cleanly ("already used"). g.SkipToRound(2), PassUntilTurnOf(g, Gleens): Special is accepted again
[Fact][Trait("Rule", "LF-BASE-07")] public void NothingElseUntilItsMoveIsMade()
// Review Focus 2: after Special, with 4 knowledge given: ResearchTechnologyAction { TrackId = Economy } and
// Pass(FreeBooster(g)) are refused cleanly (the message holds "explore the spaceship"); a free action is accepted
// (ConversionsAction { OreToCredit }) and leaves the move owed; MineOn("3-12"), 5 spaces away, is refused cleanly ("out of
// range") and the moves the Gleens may make are still ColonizePlanet, StartGaiaProject, ExploreSpaceship with RangeBoost
// 2; then MineOn("6outlined-15") is accepted
[Fact][Trait("Rule", "LF-BASE-07")] public void NotAddedToAnotherAction()
// the author's call 2. StartLostFleet(Gleens, Terrans).SkipSetup(the Gleens on 1-8 and 2-10 with BoostRangeGainPower,
// the Terrans on 1-7 and 3-16 with GainOreGainKnowledge): after UseRoundBoosterAction (RB p.23: 3 more range) Special is
// refused cleanly ("Your action is not over") and RangeBoost stays 3. A second such game: after Special,
// UseRoundBoosterAction is refused cleanly and RangeBoost stays 2. A third game, Start() with 10 VP: after the
// exploration of the Eclipse (next to 1-8), the turn's action, Special is refused cleanly ("already taken")
[Fact][Trait("Kind", "Other")] public void RefusedWithoutTheExpansionAndToAnotherFaction()
// Review Focus 1: RuleGame.Start(Race.Gleens, Race.Terrans).SkipSetupWithDefaults(), a base game: Special is refused
// cleanly ("Lost Fleet"). RuleGame.StartLostFleet(Race.Terrans, Race.Xenos).SkipSetupWithDefaults(): the Terrans' Special
// is refused cleanly ("reserved")
[Fact][Trait("Kind", "Other")] public void ARollbackReplaysTheSpecialAction()
// Review Focus 3, no arranged state: Special, the exploration of the Twilight (5 of their 10 VP), PassTurnAction; the
// Terrans pass. g.GameAtAction(the exploration's id): the Twilight holds the Gleens' shuttle, their points are 5, their
// RangeBoost is null and HasUsedRaceAction true, as right after the exploration
```

- [ ] **Step 3:** Run `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "FullyQualifiedName~GleensSpecialActionTests"`: FAIL (compile error).
- [ ] **Step 4:** Implement.
- [ ] **Step 5:** Run `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "Status!=KnownBug"`, `timeout 30m dotnet test ./Backend/Test/Engine.Test/ --filter "Category!=LocalSupabase"`, `timeout 30m dotnet test ./Backend/Test/Server.Test/`, `cd Frontend/Web && pnpm check`: all PASS, 0 errors (the guard `ChecklistAndTestsAgree` now finds a test for `LF-SHIP-12`).
- [ ] **Step 6: Commit**

```bash
git add Backend/Libraries/Engine Backend/Test/Rules.Test Frontend/Web/src/lib/dto/enums.ts
git commit -m "feat(engine): the Gleens' special action of the Lost Fleet" -m "Once a round, 2 more range for one mine, Gaia project or exploration (LF p.11): a move of its own that leaves one of the three owed, as the range booster does." -m "<co-author line>"
```

---

### Task 4: The Lantids' adjusted planetary institute

**Commit rule:** commit on `feat/lost-fleet-base-factions` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

**Files:**
- Create: `Backend/Libraries/Engine/Enums/LantidsInstituteSide.cs`
- Modify: `Backend/Libraries/Engine/Logic/LostFleet/BaseFactionChanges.cs`, `Backend/Libraries/Engine/Logic/ActionHandlers/Rounds/ColonizePlanetActionHandler.cs`
- Modify: `Backend/Test/Rules.Test/CHECKLIST.md`; Create: `Backend/Test/Rules.Test/LostFleet/LantidsInstituteTileTests.cs`

**Interfaces:**
- Consumes: `BaseFactionChanges` (Task 1); in `ColonizePlanetActionHandler.HandleImpl` the lines that give the Lantids 2 knowledge for a mine beside another player's once they have their institute (`_isLantidsParasiteMine && hasPlanetaryInstitute`: a `ResourcesGain` with the source `"Planetary Institute"`); `PowerGain(int)`, as `ExploreSpaceshipActionHandler` makes it for a shuttle's space; `TerraformationUtils.GetRaceNativePlanetType(Race.Lantids)` (the engine's own, as `PlaceInitialStructureActionHandler` uses it: `RaceUtils.GetRacePlanetType` is the views' and its row in `COVERAGE-EXCEPTIONS.md` says only the views call it).
- Produces:

```csharp
// Enums/LantidsInstituteSide.cs
/// <summary>The side of the Lantids' adjustment tile that covers their planetary institute's ability with fewer than 4 players (LF p.8).</summary>
public enum LantidsInstituteSide
{
	SoloAndTwoPlayers,
	ThreePlayers,
}

// BaseFactionChanges
/// <summary>The side in play: null without the expansion and with 4 players, when the board's own ability stands (LF p.8).</summary>
public static LantidsInstituteSide? LantidsInstituteTile(Expansion expansion, int players);
/// <summary>The side for this game: its expansion, and its players with the Automa counted.</summary>
public static LantidsInstituteSide? LantidsInstituteTile(GaiaProjectGame game);
/// <summary>
/// What the Lantids' planetary institute gives for a mine they build (RB p.20; LF p.8; LF art Boards/Overlays): 2 knowledge
/// for a mine beside another player's; on the solo/2-player side also for a mine on a planet of their home type, 2 in all
/// when it is both; on the 3-player side 1 power besides for a mine beside another player's. Empty when nothing is gained.
/// </summary>
public static List<Effect> LantidsInstituteGains(LantidsInstituteSide? tile, bool besideAnotherPlayer, bool onHomePlanetType);
```

  - `LantidsInstituteTile(expansion, players)`: `SoloAndTwoPlayers` for the Lost Fleet with 2 players or fewer, `ThreePlayers` with 3, null otherwise.
  - `LantidsInstituteGains`: the knowledge is the `ResourcesGain` the handler makes today (2 knowledge, the source `"Planetary Institute"`), the power a `PowerGain(1)` after it.
  - `ColonizePlanetActionHandler.HandleImpl`: in the place of its lines for the Lantids' institute, for a player who is the Lantids and has the institute, the effects of `LantidsInstituteGains(BaseFactionChanges.LantidsInstituteTile(game), _isLantidsParasiteMine, _targetHex.PlanetType == TerraformationUtils.GetRaceNativePlanetType(Race.Lantids))`. In a base game this is the effect of today at the place of today: the logs of the base recordings do not move.

- [ ] **Step 1: Add the checklist rows:**

```markdown
| LF-BASE-08 | With the expansion and fewer than 4 players the Lantids' adjustment tile covers the ability of their planetary institute: its solo/2-player side with 2 players and in the solo game, its 3-player side with 3; with 4 players the board's own ability stands | LF p.8 | tested |
| LF-BASE-09 | Solo/2-player side: with the institute the Lantids gain 2 knowledge when they build a mine on a planet another player colonized and when they build a mine on a planet of their home type | LF p.8; LF art Boards/Overlays/LantidsInstitute2P.webp | tested |
| LF-BASE-10 | 3-player side: with the institute a mine on a planet another player colonized gives the Lantids 2 knowledge and charges 1 power | LF p.8; LF art Boards/Overlays/LantidsInstitute3P.webp | tested |
```

- [ ] **Step 2: Write the failing tests** (`LantidsInstituteTileTests.cs`; the class summary quotes LF p.8 and says why the sides for 3 and 4 players are tested as functions: no Lost Fleet game of 3 or 4 seats can be created before slice 9. `Start()` is `RuleGame.StartLostFleet(Race.Lantids, Race.Xenos).SkipSetupWithDefaults()`: the Lantids first on `1-7` and `3-16`, the Xenos on `1-8`, `2-10` and `3-18`. `WithInstitute(g)` puts the Lantids' planetary institute on `1-7` (`PlaceBuilding`) and gives them 15 ore, 30 credits, 2 Q.I.C. and 0 knowledge):

```csharp
[Theory][Trait("Rule", "LF-BASE-08")]
[InlineData(Expansion.LostFleet, 2, LantidsInstituteSide.SoloAndTwoPlayers)] [InlineData(Expansion.LostFleet, 3, LantidsInstituteSide.ThreePlayers)]
[InlineData(Expansion.LostFleet, 4, null)] [InlineData(Expansion.None, 2, null)] [InlineData(Expansion.None, 3, null)] [InlineData(Expansion.None, 4, null)]
public void TheSideByTheNumberOfPlayers(Expansion expansion, int players, LantidsInstituteSide? side)
// BaseFactionChanges.LantidsInstituteTile(expansion, players)
[Fact][Trait("Rule", "LF-BASE-08")] public void TheSoloGameUsesTheSoloSide()
// the author's call 5: LantidsInstituteTile of RuleGame.StartLostFleetSolo(Race.Lantids, Race.Itars).Game (two players,
// the Automa one of them) and of Start().Game is SoloAndTwoPlayers; of RuleGame.Start(Race.Lantids, Race.Xenos).Game null
[Fact][Trait("Rule", "LF-BASE-09")] public void AMineOnATerraPlanetGivesTwoKnowledge()
// WithInstitute(Start()): MineOn("4-15") (Terra, 5 spaces from 3-16: 2 Q.I.C.): 2 knowledge, 0 Q.I.C. left
[Fact][Trait("Rule", "LF-BASE-09")] public void AMineBesideAnotherPlayersGivesTwoKnowledge()
// WithInstitute(Start()): MineOn("3-18"), beside the Xenos' mine: 2 knowledge
[Fact][Trait("Rule", "LF-BASE-09")] public void NoOtherMineAndNoMineWithoutTheInstituteGivesAny()
// Review Focus 5: WithInstitute(Start()): MineOn("4-0") (Titanium, nobody's): 0 knowledge (the Xenos' power offer is left
// unanswered). Start() with the same resources and no institute: MineOn("4-15"): 0 knowledge
[Fact][Trait("Kind", "Other")] public void AMineThatIsBothGivesTwoOnce()
// the author's call 4: WithInstitute(Start()) with a mine of the Xenos put on 4-15 (PlaceBuilding): the Lantids'
// MineOn("4-15"): 2 knowledge, not 4
[Fact][Trait("Rule", "LF-BASE-10")] public void TheThreePlayerSideAlsoChargesOnePower()
// BaseFactionChanges.LantidsInstituteGains(ThreePlayers, besideAnotherPlayer: true, onHomePlanetType: false) holds exactly
// a ResourcesGain of 2 knowledge and a PowerGain of 1; (ThreePlayers, false, true) is empty (Review Focus 5)
[Theory][Trait("Kind", "Other")]
[InlineData(LantidsInstituteSide.SoloAndTwoPlayers, true, false, 2, 0)] [InlineData(LantidsInstituteSide.SoloAndTwoPlayers, false, true, 2, 0)]
[InlineData(LantidsInstituteSide.SoloAndTwoPlayers, true, true, 2, 0)] [InlineData(LantidsInstituteSide.SoloAndTwoPlayers, false, false, 0, 0)]
[InlineData(LantidsInstituteSide.ThreePlayers, true, true, 2, 1)] [InlineData(LantidsInstituteSide.ThreePlayers, false, false, 0, 0)]
[InlineData(null, true, false, 2, 0)] [InlineData(null, true, true, 2, 0)] [InlineData(null, false, true, 0, 0)] [InlineData(null, false, false, 0, 0)]
public void TheGainsOfEverySide(LantidsInstituteSide? tile, bool beside, bool home, int knowledge, int power)
// the effects of LantidsInstituteGains(tile, beside, home): the knowledge of its ResourcesGain (0: it holds none) and the
// power of its PowerGain (0: it holds none); never more than one of each
[Fact][Trait("Kind", "Other")] public void ABaseGameKeepsTheBoardsOwnAbility()
// Review Focus 1: RuleGame.Start(Race.Lantids, Race.Xenos).SkipSetupWithDefaults() with the institute on 1-7, 15 ore, 30
// credits and 0 knowledge (the Lantids' own Q.I.C. is enough): MineOn("4-15") (Terra, 3 spaces from 3-16 on that board):
// 0 knowledge. RACE-LANTIDS-10 keeps proving the 2 knowledge of a mine beside another player's
```

- [ ] **Step 3:** Run `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "FullyQualifiedName~LantidsInstituteTileTests"`: FAIL (compile error).
- [ ] **Step 4:** Implement.
- [ ] **Step 5:** Run `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "Status!=KnownBug"`, `timeout 30m dotnet test ./Backend/Test/Engine.Test/ --filter "Category!=LocalSupabase"`, `timeout 30m dotnet test ./Backend/Test/Server.Test/`: all PASS (the tests of `Races/LantidsTests.cs` unchanged).
- [ ] **Step 6: Commit**

```bash
git add Backend/Libraries/Engine Backend/Test/Rules.Test
git commit -m "feat(engine): the Lantids' adjusted planetary institute" -m "With fewer than 4 players in a Lost Fleet game the adjustment tile covers the institute's ability (LF p.8): 2 knowledge also for a mine on a Terra planet with 2 players and solo, 1 power besides the knowledge with 3." -m "<co-author line>"
```

---

### Task 5: The server offers the Gleens' action and shows the Lantids' tile, and the page plays the action

**Commit rule:** commit on `feat/lost-fleet-base-factions` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

Follow the `api-contract` skill: both sides of the contract in this task's commit (a new view member, a new enum the website reads, an action the page posts).

**Files:**
- Modify: `Backend/Libraries/Engine/Logic/Utils/RaceUtils.cs`, `Backend/Server/Games/Views/ActivePlayerResolver.cs`, `Backend/Server/Games/Views/PlayerViews.cs`, `Backend/Server/Games/ActionReader.cs`, `Backend/Libraries/ViewModels/Players/PlayerStateViewModel.cs`
- Modify: `Frontend/Web/src/lib/dto/enums.ts`, `src/lib/dto/interfaces.ts`, `src/lib/game-page/workflows/utils.ts`, `src/lib/game-page/workflows/rounds-phase/generic-action.workflow.ts`
- Create: `Backend/Test/Server.Test/BaseFactionsTests.cs`

**Interfaces:**
- Consumes: Tasks 1 to 4; `ActivePlayerResolver`'s `canUseRaceAction`, `hasAvailableMines`, `hasAvailableGaiaformers`, `SomePlanetMightBePaid(player, mapService, extraSteps, extraRange, powerSpentFirst)` and `SomeShipMightBeExplored(player, game, extraRange)`, as the range booster's offer uses them; its branches for the owed `ColonizePlanet`, `StartGaiaProject` and `ExploreSpaceship`, which need no change (they ask for a `RangeBoost`, and there is one); `GenericActionWorkflow`; in `Server.Test` the way `ShipActionTests` makes and arranges its game (`SnapshotServer`, `GamesTests.CreatorAndOther`, the create command built from a fixture of `scripts/fixtures/setups` found through `DictatedSetupTests.RepositoryRoot()`, the setup played through `GameManager`, and its private helpers `Arrange`, `ActivePlayer`, `View`, `Play`, `Offered`, `Moves`, `PutAShuttle`, which the new class copies) and the way slice 5's `GaiaBoosterTests` changes a fixture's keys (`JsonNode.Parse`, a key set, `ToJsonString()`).
- Produces:

```csharp
// RaceUtils: the game is needed to know the Exploration board's action; the one-parameter form goes
public static ActionInfo GetRaceActionInfo(PlayerInGame player, GaiaProjectGame game);
// the Bescods as today; the Gleens when BaseFactionChanges.HoldIn(game): { Id = ActionType.GleensBoostRange, Name = "+2 Range" }

// PlayerStateViewModel
/// <summary>The side of the Lantids' adjustment tile over their planetary institute's ability (LF p.8): only for the Lantids of a Lost Fleet game with fewer than 4 players.</summary>
[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
public LantidsInstituteSide? LantidsInstituteTile { get; set; }
```

```ts
// enums.ts
export enum LantidsInstituteSide {
	SoloAndTwoPlayers,
	ThreePlayers,
}
// interfaces.ts, PlayerStateDto
/** The side of the Lantids' adjustment tile; only for the Lantids of a Lost Fleet game with fewer than 4 players. */
lantidsInstituteTile?: LantidsInstituteSide;
```

  - `ActivePlayerResolver`, among the actions of a player who owes the turn's action: `canUseRaceAction` reads `GetRaceActionInfo(player, game)`; for the Gleens' action it is true only when, besides, `(hasAvailableMines && SomePlanetMightBePaid(player, mapService, 0, BaseFactionChanges.GleensRangeBonus, 0)) || hasAvailableGaiaformers || SomeShipMightBeExplored(player, game, BaseFactionChanges.GleensRangeBonus)` (the range booster's test). The action is added as the Bescods' is: type `GleensBoostRange`, description `"Gleens - +2 Range"`, `CanUseRaceAction = true`.
  - `PlayerViews`: `RaceActionSpace(player, game)` answers for the Bescods as today and, for the Gleens of a game where `BaseFactionChanges.HoldIn(game)`, `{ Kind = "race", Type = Race.Gleens, IsAvailable = !player.Actions.HasUsedRaceAction }`; null otherwise, as today. `LantidsInstituteTile` is `BaseFactionChanges.LantidsInstituteTile(game)` for a player whose faction is the Lantids, null for every other.
  - `ActionReader`: `case ActionType.GleensBoostRange` answers `new GleensBoostRangeAction()`, as the case of `BescodsResearchProgress` does.
  - Website: `fromRoundsAction` sends `ActionType.GleensBoostRange` to `new GenericActionWorkflow(action.type, player.raceId!)` (the case of `BescodsResearchProgress`); `getMessage` gains `'Use the special action of your Exploration board: 2 more range for one mine, Gaia project or exploration of a spaceship?'`. After the confirmation the server leaves the three moves owed, which the page already offers.

- [ ] **Step 0: The factions of the recordings.** For each recording of `Backend/Test/Server.Test/Recordings` whose name holds `lost-fleet`, read the factions of its players in its first line (`gunzip -c <file> | head -1`, the views' `raceId`). If one of them is the Gleens (5) or the Lantids (2), stop and report: this task would change that recording's views, and the plan's rule that none is replaced no longer holds for it. (On 2026-12-04 the eleven Lost Fleet recordings, slice 5's `opening-2p-tiles-lost-fleet` and `solo-tiles-lost-fleet` included, held only the Terrans, the Xenos, the Firaks, the Geodens and the Itars; the base recordings `opening-2p`, `full-2p-json` and `full-2p-new` hold the Lantids, which a base game shows as today.)
- [ ] **Step 1: Write the failing tests** (`BaseFactionsTests.cs`; each game is created with the create command of `ShipActionTests`, changed in two places: `"turnOrderSelectionMode":1` (Assigned: with that test's 0, Random, `GameManager.CreateGame` shuffles the seats and the faction named first plays first only half the time), and the text of `lost-fleet-2p.json` as `setup` with its key `factions` replaced in the test (parsed with `JsonNode`, set, written back, as `GaiaBoosterTests` sets `roundBoosters`); that fixture names no booster and no scoring tile, so the test also sets `roundBoosters` to `[0,1,2,3,4]` and `roundScoringTiles` to `[0,1,2,3,4,5]`, the base tiles `base-2p.json` names (the Global Constraints: no new tile of slice 5 is drawn in a test). A base game is the same command with `"expansion":1` removed from its options and the text of `base-2p.json` as `setup`, its `factions` replaced the same way; the assertion on the three ships that `ShipActionTests` makes after the setup is left out for it. The setup is played as `ShipActionTests` plays it, except that the Gleens place their two starting mines on `1-8` and `2-10` (the fixture's map is the board of the rule tests: the Eclipse on `I5-0` is 1 space from `1-8`). Seat order is then the order of `factions`; a test still asserts the active player's faction before it goes on):

```csharp
[Fact] public async Task TheGleensActionIsOfferedShownAndPlayed()
// factions [5, 2] (the Gleens, the Lantids), the Gleens the first player of round 1 with their mines on 1-8 and 2-10,
// arranged in storage with 15 ore, 30 credits, 10 VP and no Gaiaformer (they start with none; the test asserts it): the
// available actions hold one of type GleensBoostRange with the description "Gleens - +2 Range" and
// interactionState.canUseRaceAction true; the Gleens' state shows raceActionSpace { kind: "race", type: 5, isAvailable:
// true }. Posted { "Type": <the number of GleensBoostRange> }: handled. Then the actions offered are exactly of the types
// ColonizePlanet ("should colonize a planet"), ExploreSpaceship ("should explore a spaceship": the Eclipse is next to
// 1-8) and Conversions: no StartGaiaProject (no Gaiaformer), no GleensBoostRange, no Pass; the hexes of the owed
// exploration hold I5-0; the Gleens' state shows rangeBoost 2 and raceActionSpace.isAvailable false. Every hex the owed ColonizePlanet offers is
// accepted when posted (each on a copy of the game, as ShipActionTests' EachFollowUpMoveIsOfferedAndEveryOfferedHexIsAccepted does)
[Fact] public async Task TheGleensActionIsNotOfferedWhenNothingCouldFollow()
// Review Focus 3: the same game, the Gleens arranged with 8 mines counted on their board (Buildings.Mines = 8), no
// Gaiaformer and a shuttle on two ships (none left): no action of type GleensBoostRange is offered, and
// raceActionSpace.isAvailable is still true (the space is unused)
[Fact] public async Task TheLantidsTileIsShownToEveryViewer()
// the same game: the Lantids' state holds lantidsInstituteTile 0 in the view of each player and of an anonymous
// visitor (SnapshotServer.Viewers(players, anonymous: true); Send with a null user is anonymous); the Gleens' state has
// no such key
[Fact] public async Task ABaseGameShowsAndOffersNothingOfThis()
// Review Focus 1: a base game with the factions [5, 2]: the text of the view holds no "lantidsInstituteTile"; the Gleens'
// raceActionSpace is null; no action of type GleensBoostRange is offered; posted, it is answered as a refused move is
// (handled false), the message holding "Lost Fleet"
[Fact] public async Task TheXenosExchangeIsReadFromItsNumber()
// lost-fleet-2p.json with its own factions (the Xenos named first, so first with the Assigned order), the Xenos arranged
// in storage with 2 ore and power 0, 0, 0: posted
// { "Type": <Conversions>, "Conversions": [n, n] }, n the number of XenosOreToPowerTokenInAreaThree (read from the enum,
// 21 unless an earlier slice appended to Conversion), is handled; their state then shows 0 ore and 2 tokens in bowl3
```

- [ ] **Step 2:** Run `timeout 30m dotnet test ./Backend/Test/Server.Test/ --filter "FullyQualifiedName~BaseFactionsTests"`: FAIL. **Step 3:** implement both sides. **Step 4:** run `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "Status!=KnownBug"`, `timeout 30m dotnet test ./Backend/Test/Engine.Test/ --filter "Category!=LocalSupabase"`, `timeout 30m dotnet test ./Backend/Test/Server.Test/`, `cd Frontend/Web && pnpm check`: all PASS, 0 errors; every recording replays unchanged.
- [ ] **Step 5: Read the two sides next to each other** (the `api-contract` skill's proof): `LantidsInstituteSide` in C# and in `enums.ts`, member for member; `ActionType` and `Conversion` in both, to their last member; `PlayerStateViewModel.LantidsInstituteTile` and `PlayerStateDto.lantidsInstituteTile`.
- [ ] **Step 6: Commit**

```bash
git add Backend/Libraries Backend/Server Backend/Test/Server.Test Frontend/Web/src
git commit -m "feat: the server offers the Gleens' special action and shows the Lantids' tile" -m "The Gleens' action is offered when a mine, a Gaia project or an exploration could follow it, and the page confirms and posts it; the Lantids' state names the side of their adjustment tile." -m "<co-author line>"
```

---

### Task 6: The website draws the Gleens' action space and the Lantids' tile

**Commit rule:** commit on `feat/lost-fleet-base-factions` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

**Shared machine:** the local database is shared with the owner's other checkout, whose apps may be running on ports 5080 and 3000: never reset the database, never stop the stack, never kill a process you did not start; this checkout's apps run on 5090 (API) and 3010 (website), and the robot takes `WALK_API_URL=http://localhost:5090 WALK_APP_URL=http://localhost:3010`.

**Files:**
- Modify: `Frontend/Web/src/lib/game-page/game-board/ships/Ships.svelte`, `Frontend/Web/src/lib/game-page/game-board/players/PlayerBoard.svelte`

**Interfaces:**
- Consumes: `PlayerStateDto.raceActionSpace` (for the Gleens of a Lost Fleet game since Task 5) and `lantidsInstituteTile`; `ActionSpace.svelte` (it draws the action token of a used space and is the animation target of the space: one instance per player may be on the page); the Exploration boards `Ships.svelte` draws at their own size (159 x 443); `boardElementStyle` and `buildingGeometries` of `PlayerBoard.svelte`; `countActivatableActions` of `lib/utils/miscellanea.ts`, which already counts any `raceActionSpace`: the Gleens' unused action now counts in their player box and in the warning before a pass, with no change there.
- Produces (the robot of Task 7 relies on the `data-` attributes named here):
  - `PlayerBoard.svelte`: the race action's space is drawn there for the Bescods only (`player.state.raceActionSpace && isBescods`): the Gleens' space lies on their Exploration board, and drawn here too it would have no place and a second animation target.
  - `Ships.svelte`: the Exploration board's picture stands in a box of its own size (`relative`); for a player whose `state.raceActionSpace` is there and whose faction is not the Bescods, an element with `data-exploration-action="{the faction's number}"` lies over the red octagon of the board and holds `<ActionSpace space={player.state.raceActionSpace} />`. Starting box, in percentages of the picture, to be corrected in Step 3: left 31, top 20, width 37, height 13.5. Its title: `"Special action, once a round: 2 more range for one mine, Gaia project or exploration"`. (Slice 7's Space Giants will use the same element.)
  - `PlayerBoard.svelte`, with `player.state.lantidsInstituteTile` there (**there means `!= null`: the side `SoloAndTwoPlayers` is the number 0, which a plain `{#if ...}` takes for absent, and every game before slice 9 sends 0**): an `img` with `data-lantids-institute="{the side's number}"`, the picture `Boards/Overlays/LantidsInstitute2P.webp` (side 0) or `LantidsInstitute3P.webp` (side 1), over the box of the institute's ability on the faction board, placed in the markup before the institute's building, so that the building, while unbuilt, covers the income of 4 power as it covers the board's. A new entry of `buildingGeometries`, to be corrected in Step 3: `lantidsInstitute: { w: 0.197, h: 0.16, x: 0.136, y: 0.446 }` (on `Races/Boards_rework/Lantids.webp` the ability's box spans 272 to 665 of 2000 across and 565 to 768 of 1268 down). Its title: `"Planetary institute with 2 players: 2 knowledge for a mine beside another player's and for a mine on a Terra planet"` or `"Planetary institute with 3 players: 2 knowledge and 1 power for a mine beside another player's"`. It takes no pointer events. Without the member: exactly the markup of today.
  - Nothing is judged on the page: both elements show what the server sent.

- [ ] **Step 1:** Implement. **Step 2:** `cd Frontend/Web && pnpm check && pnpm build`: 0 errors.
- [ ] **Step 3: Set the percentages on a test page** in the scratch folder (its screenshots taken by a throwaway Playwright script, started as the Global Constraints say: `timeout 15m node <script>`, a background task): `Races/Exploration/Gleens.webp` with a ring of the action space's box over it, and `Races/Boards_rework/Lantids.webp` with each of the two overlay pictures in the box; screenshot, read, correct until the ring surrounds the octagon and nothing else, and the overlay covers the board's ability box (the "4 power" at its left under the overlay's own) without touching the frame around it.
- [ ] **Step 4: Look at the real page once.** This checkout's apps on ports 5090 and 3010 (the `local-dev` skill), the two port variables in front of each command. Make two setups in the scratch folder (Task 7 adds them to the repository): the text of `lost-fleet-2p.json` with `"factions":[2,5]` (the Lantids, the Gleens), and the text of `base-2p.json` with the same factions. Each walk is started one at a time as the Global Constraints say (a background task, `timeout 15m node scripts/walk/walk.mjs`). (a) `WALK_EXPANSION=lost-fleet WALK_SETUP=<the first> timeout 15m node scripts/walk/walk.mjs`: on a page of that game, the Ships view shows the octagon of the Gleens' Exploration board with a clickable-looking space and no token, and no such element on the Lantids' board; the Lantids' player area (a click on their box) shows the 2-player tile over the institute's ability, the institute's building standing on its left part. (b) `WALK_SETUP=<the second> timeout 15m node scripts/walk/walk.mjs`: neither element anywhere. Save `.walk/factions-ships.png`, `factions-lantids-board.png` and `factions-base.png` (a throwaway Playwright script on the game the walk left, or the walk's own screenshots) and read them. 06-round's live check 2 fails on every 2-player game, as on main: the walk then exits 1 for that reason alone. The token on the Gleens' space after its use is Task 7's to see. Stop what you started.
- [ ] **Step 5: Commit** (`git add Frontend/Web/src`; message `"feat(web): the Gleens' action on their Exploration board and the Lantids' adjustment tile"` with the co-author line). If the apps cannot be started: commit Steps 1 to 3 and report that the look is owed.

---

### Task 7: The robot uses the two new moves and checks the factions, and the recordings

**Commit rule:** commit on `feat/lost-fleet-base-factions` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

**Shared machine:** the local database is shared with the owner's other checkout, whose apps may be running on ports 5080 and 3000: never reset the database, never stop the stack, never kill a process you did not start; this checkout's apps run on 5090 (API) and 3010 (website), and the robot takes `WALK_API_URL=http://localhost:5090 WALK_APP_URL=http://localhost:3010`.

**Files:** `scripts/walk/common.mjs`, `03-create.mjs`, `solo.mjs`; `scripts/fixtures/setups/lost-fleet-2p-factions.json`, `base-2p-factions.json`, `lost-fleet-2p-ivits-bescods.json`, `base-2p-ivits-bescods.json`, `lost-fleet-solo-gleens.json`, `lost-fleet-solo-xenos.json` (new); `.claude/skills/local-dev/SKILL.md`; under `Backend/Test/Server.Test`: the recordings `opening-2p-factions-lost-fleet`, `solo-gleens-lost-fleet` and `solo-xenos-lost-fleet` added, each with its snapshot folders. **No existing recording is replaced:** this plan changes nothing that a recorded game shows, so each one must replay as it is. An existing recording that fails is a defect of this plan's code, to be fixed there, never re-recorded.

**Interfaces — produces:**
- The six fixtures, each the content of its base fixture as it is when this task starts with the key `factions` replaced and nothing else changed: `lost-fleet-2p-factions.json` (from `lost-fleet-2p.json`) and `base-2p-factions.json` (from `base-2p.json`): `"factions":[2,5]`, the Lantids and the Gleens; `lost-fleet-2p-ivits-bescods.json` and `base-2p-ivits-bescods.json` (from the same two): `"factions":[7,9]`, the Ivits and the Bescods, so that those two branches of the factions check run; `lost-fleet-solo-gleens.json` (from `lost-fleet-solo-planets.json`): `"factions":[5]`; `lost-fleet-solo-xenos.json` (from the same): `"factions":[6]`.
- `common.mjs`, beside slice 5's `checkTiles` / `checkTilePicturesOnPage` (follow the names and shape the creation checks have): `checkFactions(game, lostFleet)`, one check both walks run right after their game is created, where `03-create.mjs` and `solo.mjs` call `checkTiles`, on the game read back from the API (before any income is paid), for each player with a state (the Automa's included: it matches none of the four factions below); a miss throws, as the other creation checks do:
  - the Ivits (7): `resources.power.bowl1` 2 and `bowl2` 2 in a Lost Fleet game, 4 in a base game; the Bescods (9): `resources.knowledge` 3, or 1;
  - the Lantids (2): `income.powerTokens` 1, or 0; `lantidsInstituteTile` 0 (the games of the walks have 2 players, the Automa counted), or no such key. The side is the number 0: compare with `=== 0` and test the key with `in`, never by truthiness;
  - the Gleens (5): `raceActionSpace` with `kind` "race" and `type` 5, or null;
  - no player of a base game has the key `lantidsInstituteTile`.
  It prints `factions: <n> checked`.
- `03-create.mjs`, on the page, after its page checks: with the Gleens in a Lost Fleet game, the tab "Ships" holds exactly one `[data-exploration-action="5"]`; with the Lantids, their player area (opened by a click on their box, as a person opens it) holds exactly one `[data-lantids-institute="0"]`; in a base game neither exists anywhere. A miss is an ERROR line. Then back to "Map".
- `solo.mjs`, two values added to `PREFERENCES` (today `new-planets`, `ships`, `ship-actions`, `ship-pieces`, `extension`, `booster-action`), and the header comment of the script extended as for the others:
  - `race-action`: the entry of the Actions sheet that ends with `+2 Range` is chosen whenever it is offered, before the other preferences, and confirmed; the move it owes follows at once: with `ships` among the preferences the owed entry that holds "explore", else the first owed entry ("should ..."), then a hex and Confirm, as the walk follows a ship's action with its owed move. The hex: before it chooses the special action the walk notes the ship hexes the plain "Explore" action offers (none when it is not offered); for the owed exploration it clicks first an offered ship hex that was not among them, one only the action's 2 bring in reach, else the first offered; for another owed move the first hex offered. It logs `race action: explored <the hex> (<beyond|within> the usual range)`. After the two moves the walk reads the game from the API: the player's `rangeBoost` is gone and `raceActionSpace.isAvailable` is false; and on the tab "Ships" the element `[data-exploration-action]` holds an action token (an ERROR line otherwise), then back to "Map". At the end it prints `walk:solo: race actions: <n>`; `WALK_EXPECT_RACE_ACTION=1`: the walk fails when that number is 0.
  - `xenos-power`: once a round, on the player's first turn with ore, "Conversions" is chosen from the Actions sheet, the button `[data-conversion="xenos-power"]` of the dialog is clicked once and Confirm pressed; the walk reads from the API that the player's ore fell by 1 and `resources.power.bowl3` rose by 1 (an ERROR line otherwise). The exchange is no turn: it is not counted among the `STEPS`, and the walk then plays its turn as usual. At the end it prints `walk:solo: xenos exchanges: <n>`; `WALK_EXPECT_XENOS_EXCHANGE=1`: the walk fails when that number is 0.
- `local-dev` ("Recordings and the walk") documents: the factions check and its printed line; the two page checks; `WALK_PREFER=race-action` with `WALK_EXPECT_RACE_ACTION=1`, `WALK_PREFER=xenos-power` with `WALK_EXPECT_XENOS_EXCHANGE=1`, and their two printed lines; the six fixtures and the factions they name; the commands of games L, M and N below with the recordings that came from them.

- [ ] **Step 1:** Change the three scripts, add the six fixtures and the skill text.
- [ ] **Step 2:** `timeout 30m dotnet test ./Backend/Test/Server.Test/`: every case passes, the existing recordings included, before anything is recorded.
- [ ] **Step 3:** This checkout's apps on ports 5090 and 3010. Run, one at a time, each as the Global Constraints say (a background task, its limit in the command) and with `WALK_API_URL=http://localhost:5090 WALK_APP_URL=http://localhost:3010` in front:

```bash
WALK_SETUP=scripts/fixtures/setups/base-2p-factions.json timeout 15m node scripts/walk/walk.mjs   # a base game with the Lantids and the Gleens: its factions check and its page checks pass with nothing of this part; not recorded
WALK_SETUP=scripts/fixtures/setups/base-2p-ivits-bescods.json timeout 15m node scripts/walk/walk.mjs   # a base game with the Ivits and the Bescods: the factions check reads 2 and 4 tokens and 1 knowledge; not recorded
WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-2p-ivits-bescods.json timeout 15m node scripts/walk/walk.mjs   # the same two in a Lost Fleet game: 2 and 2 tokens and 3 knowledge; not recorded
WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-2p-factions.json timeout 15m node scripts/walk/walk.mjs   # game L: its 12 steps of the opening must pass (06-round's live check 2 fails on main too)
WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-gleens.json WALK_AUTOMA_FACTION=11 WALK_START_HEXES=1-8,2-10 WALK_PREFER=race-action,ships WALK_EXPECT_RACE_ACTION=1 WALK_EXPECT_SHUTTLE=1 STEPS=8 timeout 15m node scripts/walk/solo.mjs   # game M: the Gleens' special action, then the exploration it owes
WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-xenos.json WALK_AUTOMA_FACTION=11 WALK_START_HEXES=1-8,2-10,3-18 WALK_PREFER=xenos-power WALK_EXPECT_XENOS_EXCHANGE=1 STEPS=8 timeout 15m node scripts/walk/solo.mjs   # game N: the Xenos' exchange
WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-gleens.json WALK_AUTOMA_FACTION=11 WALK_START_HEXES=1-8,2-10 WALK_FULL=1 WALK_PREFER=race-action,ships,ship-actions timeout 45m node scripts/walk/solo.mjs   # a whole solo game with the Gleens; not recorded
```

  Game M: the Eclipse is next to `1-8`, in reach without the special action, and the Rebellion is 3 spaces from `2-10`, in reach only with its 2: the walk must explore the Rebellion (its log line reads `beyond the usual range`; a run that reads `within` did not prove the 2 and is not the one recorded). The two walks with the Ivits and the Bescods are judged by their `factions: 2 checked` line and their opening passing. The Automa plays the Geodens (11), whose colour is neither the Gleens' nor the Xenos'. Games M and N are judged by their steps passing, their checks and their count above 0. Each of games L, M and N gets at most three runs, the whole game two (the Global Constraints). The whole game must print `walk:solo: ENDED` with its scores and a `race actions` count above 0 (the report says the count: the action comes back each round); when it does not end for a reason that is not this part's (the report quotes the log's last lines), say so: a stop of the no-progress guard on the owed mine of the T F Mars' space 2-3, or on an owed move left without a hex after conversions (the two known bugs of the Global Constraints), is an environment-class stop, not this slice's failure. A failure in the special action, in the move it owes (when nothing could have followed the action as it was offered) or in a pass after it is this part's and is fixed here. 06-round's live check 2 fails in every two-player walk, which then exits 1 for that reason alone; say in the report which checks were red.

  | Game | Recording | |
  |---|---|---|
  | L | `opening-2p-factions-lost-fleet` | new |
  | M | `solo-gleens-lost-fleet` | new |
  | N | `solo-xenos-lost-fleet` | new |

- [ ] **Step 4:** Add the three recordings: for each, `pnpm recording:add <game id> <name>`, then `UPDATE_SNAPSHOTS=1 timeout 30m dotnet test ./Backend/Test/Server.Test/ --filter "FullyQualifiedName~GameListsTests"`. `UPDATE_SNAPSHOTS=1` rewrites the line endings of every other recording's snapshots: restore those (`git checkout -- <path>` of each file not of these three names, or `git diff --ignore-cr-at-eol --stat` to find them), so that `git status --short Backend/Test/Server.Test` lists only files of these three names; `timeout 30m dotnet test ./Backend/Test/Server.Test/`: every case passes.
- [ ] **Step 5:** Stop what you started; ports 5090 and 3010 free. **Step 6: Commit** (`git add scripts .claude/skills/local-dev/SKILL.md Backend/Test/Server.Test`; message `"test: the robot uses the Gleens' action and the Xenos' exchange; three games with the base factions' changes are recorded"` with the co-author line). If the apps cannot be started: commit Step 1 only and report that the recordings are owed.

---

### Task 8: The checks CI runs

**Commit rule:** commit on `feat/lost-fleet-base-factions` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

**Shared machine:** the local database is shared with the owner's other checkout, whose apps may be running on ports 5080 and 3000: never reset the database, never stop the stack, never kill a process you did not start; this checkout's apps run on 5090 (API) and 3010 (website), and the robot takes `WALK_API_URL=http://localhost:5090 WALK_APP_URL=http://localhost:3010`.

- [ ] **Step 1:** `pnpm rules:coverage`: it exits 1 as before this plan; compare its uncovered members with a run on an export of the start commit `3de613f3` (`git archive` into a scratch folder). On Windows the script compares backslash paths with the rows' forward slashes and lists every member as unlisted: compare the two lists of uncovered members by hand, as slices 4e, 4f and 5 did. No member of `Logic/LostFleet/BaseFactionChanges.cs`, `Logic/Utils/Factory.cs`, `RaceUtils.cs`, `Enums/Conversion.cs`, `ActionType.cs`, `LantidsInstituteSide.cs`, `Logic/ActionHandlers/Rounds/ConversionsActionHandler.cs`, `GleensBoostRangeActionHandler.cs`, `ColonizePlanetActionHandler.cs`, `Logic/Entities/Effects/ConversionEffect.cs`, `RaceSelectedEffect.cs`, `Auction/AuctionEndedEffect.cs` or `Model/Actions/GleensBoostRangeAction.cs` may be new in the list without a truthful row in `COVERAGE-EXCEPTIONS.md` (prefer a rule test; a row's reason names the arm and why no rule test reaches it). A note of that file that cites a line number this plan moved is corrected (on 2026-12-04: the row `ConversionEffect.cs | ApplyTo` cites lines 152 and 153, which Task 2 moves), and so is its row for `RaceUtils.GetRaceActionInfo`: it names `GameInfoViews` as a caller, but only `ActivePlayerResolver` calls it, and Task 5 changed its signature to `(player, game)`. A listed member that this plan made fully covered is removed from the table (the script fails on it). When this step changed a file, commit before the next step:

```bash
git add Backend/Test/Rules.Test
git commit -m "test: the base factions' changes are covered or listed with a true reason" -m "<co-author line>"
```

  With nothing to commit, say so in the report.
- [ ] **Step 2:** With a clean tree, run the `local-ci` skill on the sides the diff selects, with base `3de613f3` (the commit the controller wrote in the header). It is the last thing run.
- [ ] **Step 3:** Report the `local-ci` table, the coverage comparison, what the robot ran and what it saw on the pages, the tests of an earlier part this plan changed (the two theories and the helper of `ExploreSpaceshipTests`, and any other the Global Constraints made it report), what is owed to slices 7 and 9 and the two limits (c) and (d) of the header's list, any robot stop counted as environment-class with its log lines, and the eleven author's calls above as still open for the owner.
