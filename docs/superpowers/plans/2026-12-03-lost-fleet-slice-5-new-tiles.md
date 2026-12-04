# The Lost Fleet, slice 5: the new round boosters, scoring tiles and advanced tech tiles — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A Lost Fleet game created from now on draws its round boosters, its round and final scoring tiles and its advanced tech tiles from the base game's and the expansion's sixteen new ones, shuffled together, and each new one does what LF p.14-15 and its picture say. The final scoring tile for planet types ranks its neutral player at 6, and with the tile for the most asteroids in play the board holds at least 6 asteroids. The website shows the new pictures and, in a Lost Fleet game, the three revised ones; the robot uses the new booster's action, and two games with the new tiles are recorded.

**Architecture:** The sixteen tiles are new members of four existing enums, in the catalog's set `LostFleet`: the draws of `BoardRandomizer` and the dictated setup's validator already ask the catalog, so they take the new members with no change and a base game never sees one. Each effect lives where the base tiles of its kind have theirs (`IncomeUtils.FromBooster`, `PointUtils`, `ChooseTechnologyTileActionHandler`, `ColonizePlanetActionHandler`, `UseRoundBoosterActionHandler`), plus one line in `ShipActionHandler`. The booster's Gaia project is the T F Mars' (slice 4b): the same mark, the same handler. Two counts are new (asteroids colonized, the distance from the institute to an academy), one is slice 4f's (deep space sectors). The final scoring's count and ranking, written twice today, become one in `PointUtils`. The scoring tiles are drawn before the map, so that the map can honour the asteroid minimum. No new action, decision, stored member, view member, route or migration.

**Tech Stack:** C# / .NET 11 (Engine, Server, xunit), SvelteKit 5 (`Frontend/Web`), Playwright scripts (`scripts/walk`).

**Spec:** `docs/superpowers/specs/2026-12-02-lost-fleet-expansion-design.md` — "Tiles and tokens" (the first four rows of its table, the paragraph on the three revised components, the paragraph on the draws), "The map" (the rule of the asteroid minimum), "New planets" ("Planet types" counts up to 11; the retired Gaiaformer "no longer counts ... (LF p.14, booster 1)"), "The switch" (Sets), "A dictated setup, in development only", "Constraints", "Tests and the robot", row 5 of "Slices", "The author's calls" ("The asteroid minimum (tile 16) holds at every player count", "The three revised components keep their enum member"). Rulebook text: `.rulebook/lost-fleet.txt` (git-ignored; `pdftotext -layout ~/Downloads/GaiaProject_LostFleet_Rulebook.pdf .rulebook/lost-fleet.txt` when missing; on this machine the text is already made): LF p.2 (Components), LF p.3 ("Before Your First Game with the Expansion": the shuffle, the revised components, the 11 planet types), LF p.4 (the special note on asteroids), LF p.14 (Appendix III "New Round Boosters", Appendix IV "Round Scoring Tiles"), LF p.15 ("Final Scoring Tiles", Appendix V "New Tech Tiles"). Pictures, under `Frontend/Web/static/assets/Resources/Boards`: `RoundBoosters/BOOgfm, BOOtyp, BOOdsp, BOOgpr`; `ScoringTiles/RNDlab, RNDsec, RNDtyp`; `FinalScoring/FINast, FINdsp, FINdst, FINtyp, FINtypLF`; `TechTiles/ADVastP, ADVpiaV, ADVdspV, ADVdspP, ADVact, ADVter, ADVtyp, ADVtypLF, TECtyp, TECtypLF` (all `.webp`).

**Branch:** `feat/lost-fleet-new-tiles`, cut from `epic/implement-lost-fleet` once slice 4f (`feat/lost-fleet-artifacts`) is merged into it (the epic then holds slices 1 to 4f and the small fixes). Start commit: `3e4eb571` (the controller made the branch; no task creates or switches a branch). When the slice is done the controller merges it into `epic/implement-lost-fleet` on this machine (owner, 2026-12-03); nothing is pushed, no pull request is opened by this plan, and nothing ever touches `main`. The `dev-flow` skill still names `develop/upgrade`: that branch is retired, ignore those lines.

**Owed to later slices, to be said in the report of the last task:** (a) slice 8: the conditions the new final scoring tiles add to the Automa's tiebreaks (the table of LF p.12 for "Build a Mine", and the upgrade tiebreaks of the distance tile); here the Automa holds, scores and is counted for the new tiles, and chooses as if they added no condition. (b) slice 9: the asteroid minimum with 3 and 4 seats (the code counts whatever board it is given; tiles 17 and 18 and the larger interspace sets are untested until such a game can be created), and the spec's robot target "each new booster held and each new round, final and advanced tile in play once" over whole games with dictated setups.

**What slices 4b to 4f leave, which this plan builds on** (read the code, it is the authority; this plan was drafted while 4c was being built and checked again on 2026-12-04 against the code of slice 4f with its Tasks 1 to 5 committed (engine, server and view models, up to `9a1753eb`) and its Tasks 6 to 8 then finished and merged into the epic as `3e4eb571` (the robot helpers `checkArtifacts` and `checkArtifactsOnPage` in `common.mjs`; the recordings `opening-2p-lost-fleet`, remade, and `2p-artifact-lost-fleet`, new; `ship-layouts.ts` holds one optional `artifacts: { places, width }`): where a name below differs from the code, follow the code and say so in the report): `GameCatalog.InPlay<T>(Expansion)`, `IsInPlay` and `[ComponentSet(ComponentSet.LostFleet)]` (the set only a Lost Fleet game draws from; `LostFleetShips` is in no general draw); `BoardRandomizer.Randomize` (today `RandomizeMap`, then `RandomizeRounds`, `RandomizeResearchBoard`, `RandomizeRoundBoosters`, `RandomizeFederations`, `RandomizeShips`, `LayExtensionAndEconomyTile`), whose private `Draw<T>(count)` shuffles `GameCatalog.InPlay<T>(_expansion)`, and whose `LayExtensionAndEconomyTile` (4e) draws the extension's tile from `InPlay<AdvancedTechnologyTileType>(_expansion)` less the six of the research board; `DictatedSetupValidator.Validate` (`ValidateList`, which refuses a member the game's catalog does not hold with "`<member>` is not one of the game's `<name>`.", then `ValidateFactions`, `ValidateMap`, `ValidateAutomaShip`, `ValidateShips`, `ValidateEconomyTile`, `ValidateExtraAdvancedTile`, `ValidateArtifacts`); `LostFleetMapBuilder.CreateHexes(shape, faces, dictated = null)`, `MapService(int nPlayers, MapShape mapShape, DictatedMap dictatedMap = null)`, `DictatedMap`, `MapService.FindTwinPlanets`; `AutomaSelection.Distance(Hex, Hex)` (public); `Gaiaformer.Retired` and `GaiaformingUtils.HasAvailableGaiaformer(PlayerState)` (slice 3); `HexColonizedEffect`, which adds only space sectors to `PlayerState.ColonizedSectors` (LF-MAP-17); `ShipActionHandler` with `TransdimPlanetsInReach(game, player)` (a list of `(Hex hex, int requiredQics)`), `ShipActionMarkEffect`, `PlayerState.PendingShipEffect` and the instant Gaia project of `StartGaiaProjectActionHandler` (4b); `PassTurnToPlayerEffect(string, ActionType?)` and `(string, List<ActionType>)`; from 4d the three ship standard tiles (values 9 to 11 of `StandardTechnologyTileType`, their pictures in `StandardTechnologyTile.svelte`) and the owed mine with its free terraforming steps; from 4e `RuleGame.StartLostFleet(Action<DictatedSetup> dictate, params Race[])` (it invokes `dictate`: never pass a bare null), `Boards.LostFleetExtensionTile` (`Immediate2PointsPerMine`), `DictatedSetup.ExtraAdvancedTile`, and `BoardsSetupTests` (its private `Create(DictatedSetup)` and `SoloGames()` create Lost Fleet games); from 4f `LostFleetRules.DeepSpaceSectorsColonizedBy(GaiaProjectGame game, string playerId)` (the deep space tiles, by `SectorId`, on whose hexes the player has a structure other than a Gaiaformer, a satellite or a space station: the Lantids' shared mine and the Lost Planet count, an artifact never), `ArtifactRules.PlanetOf(ArtifactType)` (asteroids, a protoplanet, or null), `ArtifactRules.Mines(PlayerState)` (0 without artifacts), `PlayerState.Artifacts` (null until the first), `ExamineArtifactAction` and `ExamineArtifactActionHandler`, whose `AddMineArtifact` scores a mine artifact through `PointUtils.GetPointsForBuildingStructure(BuildingType.Mine, Player.Id, planet, game)` (four arguments: no sector), `ArtifactTakenEffect` (it adds the artifact's planet to `KnownPlanetTypes` when it is new), `DictatedSetup.Artifacts`, and the two copies of the final scoring's count and ranking, each counting `ArtifactRules.Mines` for `BuildingsOnTheMap`: `PointUtils`' private `CountElements(FinalScoringTileType, PlayerInGame)`, `GetGhostPlayerCount(tile)` and `ProcessFinalScoring` behind the public `ProcessFinalScorings(game)` (4f's `ArtifactMineTests` calls it), and the local functions of `GameManager.UpdateFinalScorings`; `GetPointsForBooster` counts `ArtifactRules.Mines` for `PassPointsPerMineGainOre`; in the rule tests `Boards.LostFleetArtifacts` (`Immediate3Credits3Ores`, `AsteroidMine`, which `StartLostFleet` sends), `StartLostFleetSolo(Race person, Race automa, Spaceship automaShip = Spaceship.Eclipse, DictatedShip[]? ships = null)`, `TechSteps.ReadyForATileAfterAnUpgrade(g, race, hexId, points)` (4f), `PutOnBoard`, `Advanced`, `GiveAdvancedTile` and `Covered`, `ScoringSteps` (`WithRoundTile`, `WithFinalTiles`, `SkipToLastRound`, `EmptyResources`, `ExpectNoResearchScoring`, `PlayGameEnd`, `ExpectGameEndVp`, `TerransTakeTheLostPlanet`), `RuleSteps` (`PassUntilTurnOf`, `IncomeOfNextRound`, `UpgradeTo`, `SetPower`), the private `WithShuttle` each Lost Fleet test class keeps, `RuleGame.GameAtAction` (it also replays the `PassTurn` that follows the action asked for, as `ExamineArtifactTests` notes) and `g.Game.GameLogs` (read as `ExamineArtifactTests` reads the log of its examination); in `Server.Test` `ShipActionTests` and `ExamineArtifactTests` (the latter changes the fixture's setup with `JsonNode` before creating the game: `setup["roundScoringTiles"] = ...`); on the website `store.game.expansion` (read by `ResearchBoard.svelte`), the five picture tables (each a `Map` today: `roundBoosterNames`, `standardTileImages`, `advancedTileImages`, `roundScoringTileNames`, `finalScoringTileNames`), the text maps `roundBoosters` and `advancedTiles` of `localization.ts`, `ACTIVATABLE_ROUND_BOOSTERS` of `miscellanea.ts`, and 4f's `Artifact.svelte` (its Task 6); the robot's `WALK_SETUP`, `solo.mjs`'s `WALK_PREFER` (`new-planets`, `ships`, `ship-actions`, `ship-pieces`, `extension`) and `WALK_START_HEXES`, `common.mjs`'s `checkShipPieces`, `checkBoardPieces` and `checkBoardPiecesOnPage` (its tabs "Map", "Research Board" and "Scoring Board", clicked by a dispatched event), and 4f's `checkArtifacts` and `checkArtifactsOnPage` (its Task 7), which `03-create.mjs` and `solo.mjs` call after creating a game; the fixtures `base-2p.json`, `lost-fleet-2p.json` (keys `factions`, `map`, `ships`, `economyTile`, `extraAdvancedTile`, `artifacts`), `lost-fleet-solo-planets.json` and `lost-fleet-solo-power.json` (keys `factions`, `map`, `automaShip`, `ships`, `economyTile`, `extraAdvancedTile`): no Lost Fleet fixture names a round booster or a scoring tile; the recordings of `Backend/Test/Server.Test/Recordings` (4f's Task 7 records `opening-2p-lost-fleet` again and adds `2p-artifact-lost-fleet`). **What the earlier plans owe this slice:** 4e's, the six new advanced tiles in the draw of the extension's seventh tile, which they join with no change (Task 7 checks it); 4f's (its "Owed to later slices" (b)), every new booster and tile that counts mines, asteroids, planet types or deep space sectors counting the two mine artifacts through `ArtifactRules.Mines` / `ArtifactRules.PlanetOf`, with `DeepSpaceSectorsColonizedBy` for the deep space sectors: Tasks 2 (the planet-type and deep space boosters), 4 (the type and sector round tiles), 5 (the asteroid and deep space final tiles) and 7 (the asteroid and deep space advanced tiles) do so and test it. Where the code differs from a name written here, follow the code and say so in the report.

## Global Constraints

- Enums are stored and sent as numbers and `Frontend/Web/src/lib/dto/enums.ts` mirrors them by order: new members are appended, never inserted. This plan appends 4 members to `RoundBoosterType` (values 10 to 13, Task 2), 3 to `RoundScoringTileType` (10 to 12, Task 4), 3 to `FinalScoringTileType` (6 to 8, Task 5) and 6 to `AdvancedTechnologyTileType` (15 to 20, Task 7), each mirrored in the same task. No enum is added.
- **Nothing new is written for a base game.** This plan adds no member to a stored class and no member to a view: the new tiles travel as new numbers in members that exist. `Backend/Test/Engine.Test/DataAccess/StoredMembers.baseline.txt` is never edited.
- A base game never sees a new tile: not in a draw, on a board, in an offer or among what the dictated setup accepts. The base rule tests, the base recordings and their snapshots stay green and are not edited. A test of the base game that lists one of the four enums asks the catalog from Task 1 on.
- **The board is the truth, not the expansion.** A Lost Fleet game stored before this part (every existing recording) holds base tiles only: nothing of this part is offered or scored in it, nothing throws, and its views do not change, so every existing recording passes through every task unchanged. The one thing read from the game's expansion is the neutral player's count on the planet-type tile (call 9).
- A task that appends an enum member follows the `api-contract` skill: the mirror in `enums.ts`, the member's picture and its text go in that task's commit. The lists kept by hand that this plan extends: the four mirrors in `enums.ts`; the picture tables of `RoundBooster.svelte`, `RoundScoringTile.svelte`, `FinalScoringTrack.svelte` and `AdvancedTechnologyTile.svelte`; the text maps `roundBoosters` and `advancedTiles` of `localization.ts` (a `Map`: `pnpm check` does not see a missing entry; a text is the member's `[Description]`, letter for letter); `ACTIVATABLE_ROUND_BOOSTERS` of `miscellanea.ts`; in the engine `RoundBooster.HasAction`, `IncomeUtils.FromBooster` (it throws for a booster without a case), `AutomaRules.PassVp` and `GameManager.ObjectiveNoun`.
- A move that is not allowed is refused the engine's usual way (handled false, a message), never by an exception. `InitializeImpl` of a handler runs before `Validate` and also when a rollback replays stored actions without validation: nothing added to one may throw.
- **The local database and the machine are shared.** Never reset the database, never stop the Supabase stack, never kill a process this session did not start. Ports 5080 and 3000 are left to the owner: robot runs use this checkout's apps on ports 5090 and 3010 (the `local-dev` skill, "Recordings and the walk"). This plan adds no migration.
- **No robot run may hang the work** (owner, 2026-12-03). Every robot command (`scripts/walk/walk.mjs`, `scripts/walk/solo.mjs`, `scripts/web-play.mjs`, `scripts/web-smoke.mjs`, and a throwaway Playwright script of this plan) is started as `<variables> timeout <limit> node <script>`: the script itself, not `pnpm walk`, `pnpm walk:full` or `pnpm walk:solo`, so that the kill reaches it; as a background task (`run_in_background`) whose output goes to a file under the scratchpad, never as a foreground command. The limits: `timeout 15m` for a walk of some steps, `timeout 45m` for a whole game (`WALK_FULL=1`). The walks stop themselves at 12 and 40 minutes: `WALK_TIMEOUT_MIN` is never raised. One walk at a time. A walk that fails or is stopped is run again at most twice (three runs in all; a whole game: two runs in all), with at most one fix in between and only in a script this plan changes; after that its proof is reported as owed, with the last 30 lines of `.walk/solo.log` or of its output, and the task goes on to its next step. Waiting for the API or the website to answer is an until-loop with an end (3 minutes). A `dotnet test` run is started with `timeout 30m` in front. When a task is over, what it started is stopped, ports 5090 and 3010 are free, and a `chrome-headless-shell` process left behind is named in the report, not hunted.
- In a solo Lost Fleet rule test the Automa explores and covers ships on its own turns: a test that plays turns there is made deterministic (the Hadsch Hallas as the Automa, or an arranged deck); such tests were flaky in slices 4b and 4c. Of this plan's solo rule tests only Task 2's plays turns: its Automa is the Hadsch Hallas.
- A task's own check is the commands its steps name. For the engine tasks (1 to 7) that is the whole Rules, Engine and Server suites, each started with `timeout 30m` in front, on purpose: from Task 2 on every Lost Fleet game created without named tiles can draw a new one, and only the full run shows a test of an earlier part that it disturbs. (The `dev-flow` skill asks for the side's narrow command per task; the controller accepted the full runs here knowingly.) Such a test gets its game's tiles named (the dictated setup, or the key of its create command, as slice 4f's server test names its round scoring tiles); its assertions are never loosened, and the report lists each. Nobody runs the `local-ci` skill before the last task.
- Every commit is made on `feat/lost-fleet-new-tiles`; its message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below). Never pass `--no-gpg-sign` or `--no-verify`.
- Rule tests: one row of `Backend/Test/Rules.Test/CHECKLIST.md` per rule, in a **new table `### Tiles`** placed after the table `### Boards` (slice 4e's), ids `LF-TILE-01` to `LF-TILE-22`; the existing row `LF-MAP-12` (`not-implemented` today) becomes `tested` in Task 6. As checked on 2026-12-04, the part "The Lost Fleet" ends with slice 4e's table `### Boards` (LF-BOARD-01 to 12), the last table of the file; slice 4f's rows end `### Ships` at LF-SHIP-74 and its remaining tasks add none; no table `### Tiles` and no id `LF-TILE-NN` exist. If one exists when Task 2 starts, continue after its last row, shift every id of this plan by the same amount and say so in the report. Expected values come from the rulebook (`LF p.N`, `RB p.N`) and the pictures (`LF art <path>`), never from the engine; tests in `Backend/Test/Rules.Test/LostFleet/` with `[Trait("Rule", id)]`; a test that is not a rule carries `[Trait("Kind", "Other")]`. Games come from `TileSteps` (Task 1), or from `RuleGame.StartLostFleet` / `StartLostFleetSolo` where a test names other factions. Never call `BoardShape` on a Lost Fleet map.
- Shell commands run from the repository root unless a step says otherwise. C# files use tabs. Comments say why, in plain English.
- **What the robot runs of slices 4e and 4f taught** (2026-12-04): `walk.mjs` exits 1 at 06-round's live check 2 on every 2-player game, base and Lost Fleet alike, as on main: judge a 2-player game by its steps. A whole 2-player game that ends then fails `13-refused.mjs` with "Local Supabase is not running" because `npx supabase status` cannot resolve its module on this machine: a game that printed `walk: ENDED` is what such a step proves. A solo walk empties `.walk/` when it starts: take 2-player screenshots after the last solo walk. `UPDATE_SNAPSHOTS=1` rewrites the line endings of every other recording's snapshots: restore those, commit only the recordings the task names. `pnpm rules:coverage` on Windows compares backslash paths with the rows' forward slashes, so it lists every member as unlisted: compare member lists by hand, as 4e and 4f did.

## The rules of this part (LF p.2, p.3, p.4, p.14, p.15; LF art Boards/RoundBoosters, ScoringTiles, FinalScoring, TechTiles)

**The shuffle (LF p.3).** "Shuffle the new Round Boosters, Final Scoring tiles, Round Scoring tiles, and Advanced Tech tiles in with the base-game components." So a Lost Fleet game draws its players + 3 boosters from 14, its 6 round tiles from 13, its 2 final tiles from 9 and its 7 advanced tiles (6 on the research board, 1 on the extension) from 21. Values are the enum members this plan appends; `Text` is the member's `[Description]`.

**The four round boosters (LF p.14, Appendix III; numbered as the rulebook numbers them).**

| Member (value) | Picture | Income | Besides | Text |
|---|---|---|---|---|
| `PassPointsPerGaiaformerGainOre` (10) | `BOOgfm` | 1 ore | when passing, "3 victory points for each of your Gaiaformers, regardless of whether the Gaiaformer is on your Faction board or is deployed. You do not receive any victory points for Gaiaformers that you have used for colonizing asteroids" | `Pass: 3VP x Gaiaformer; +1 Ore` |
| `PassPointsPerPlanetTypeGainOre` (11) | `BOOtyp` | 1 ore | when passing, "1 victory point for each planet type that you have colonized" | `Pass: 1VP x Planet type; +1 Ore` |
| `PassPointsPerDeepSpaceSectorGainCredits` (12) | `BOOdsp` | 3 credits | when passing, "2 victory points for each Deep Space sector in which you have colonized at least one planet" | `Pass: 2VP x Deep space sector; +3 Credits` |
| `GaiaProjectActionGainPower` (13) | `BOOgpr` | charge 2 power | "As a special action, you can perform a 'Start a Gaia Project' action once without needing to move any power tokens into the green Gaia Area, and immediately transform the transdim planet into a Gaia planet (this means you can build a mine on it as a later action in this round and then use the Gaiaformer again this round). The transdim planet must be within your range. You may still spend Q.I.C.s to increase your range." | `ACT: Gaia project at once; +2 Power` |

The incomes are the pictures' lower halves; LF p.14 names them: "income (1 ore, 3 credits, or 2 power)".

**The three round scoring tiles (LF p.14, Appendix IV).** The two numbers at the top of each picture are what the Automa scores when it passes, in rounds 1 to 3 and 4 to 6, as on the base tiles.

| Member (value) | Picture | Rule | Automa |
|---|---|---|---|
| `PointsPerResearchLab4` (10) | `RNDlab` | "Each time you build one of your Research Labs, gain an additional 4 victory points." | 4, 8 |
| `PointsPerNewSector3` (11) | `RNDsec` | "Each time you build a mine in a Space sector / Deep Space sector that you had not colonized on a previous turn, gain an additional 3 victory points. Interspace tiles do not count as sectors." | 3, 6 |
| `PointsPerNewPlanetType3` (12) | `RNDtyp` | "Each time you build a mine on a planet type that you had not colonized on a previous turn, gain an additional 3 victory points." | 4, 6 |

**The three final scoring tiles (LF p.15).** The number in the corner of each picture is the neutral player's count (RB p.7).

| Member (value) | Picture | Rule | Neutral | Text |
|---|---|---|---|---|
| `Asteroids` (6) | `FINast` | "Most asteroids colonized." | 3 | `Number of colonized asteroids` |
| `DeepSpaceSectors` (7) | `FINdsp` | "Most Deep Space sectors where you have colonized at least one planet. The Lost Planet counts as a colonized planet." | 3 | `Number of deep space sectors with at least 1 colonized planet` |
| `InstituteToAcademyDistance` (8) | `FINdst` | "Longest distance between your Planetary Institute and one of your Academies. This distance is the range from your Planetary Institute to that Academy. (You do not score any points if you have not built these structures.)" | 8 | `Longest distance between the planetary institute and an academy` |

**The six advanced tech tiles (LF p.15, Appendix V, and the pictures).** The rulebook's sentence "Immediately and only once receive victory points for each Planetary Institute and/or Academy, and for each Deep Space sector in which you have colonized at least 1 planet" stands beside two pictures: it is two tiles.

| Member (value) | Picture | Rule | Text | Source |
|---|---|---|---|---|
| `Pass2PointsPerAsteroid` (15) | `ADVastP` | "When you pass, you gain 2 victory points for each asteroid that you have colonized." | `Pass: 2VP x Asteroids` | LF p.15 |
| `Immediate6PointsPerBigBuilding` (16) | `ADVpiaV` | at once: 6 VP for each planetary institute and academy | `6VP x PI-AC` | LF p.15; LF art |
| `Immediate4PointsPerDeepSpaceSector` (17) | `ADVdspV` | at once: 4 VP for each deep space sector with a colonized planet | `4VP x Deep space sector` | LF p.15; LF art |
| `Pass2PointsPerDeepSpaceSector` (18) | `ADVdspP` | when passing: 2 VP for each deep space sector with a colonized planet | `Pass: 2VP x Deep space sector` | LF art |
| `Passive4PointsPerQicAction` (19) | `ADVact` | 4 VP each time the player uses a Q.I.C. action (the green action space of the picture) | `Q.I.C. action -> 4VP` | LF art |
| `Passive2PointsPerTerraformingStep` (20) | `ADVter` | 2 VP for each terraforming step (the picture of the round tile `RNDter`) | `Terraforming step -> 2VP` | LF art |

**The three revised components (LF p.3).** "Remove all the components showing the base-game symbol for 'Different Planet Types' ... Replace those components with the revised components": the standard tile "1 knowledge per planet type", the advanced tile "pass: 1 VP per planet type" and the final scoring tile "most planet types". Their rule is the same and they keep their enum member (the spec); slice 3 made the count reach 11. Two things are left: the picture (`TECtyp`, `ADVtyp`, `FINtyp` in a base game; `TECtypLF`, `ADVtypLF`, `FINtypLF` in a Lost Fleet game: owner), and the neutral player's count on the final tile, 5 on `FINtyp` and 6 on `FINtypLF`.

**The asteroid minimum (LF p.4).** "If you are using the Final Scoring tile 'Most asteroids colonized,' then you must have at least 6 asteroids in play. If this is not the case, flip Deep Space Sector tile 16." Asteroids per side (LF art `Sectors/DeepSpace`; the row LF-MAP-06 tests the faces): 11a 1, 11b 1, 12a 0, 12b 1, 13a 1, 13b 1, 14a 1, 14b 1, 15a 0, 15b 1, 16a 0, 16b 2; the interspace set of 2 players and of the solo game adds 2. So a board holds 5 asteroids exactly when 12a, 15a and 16a lie, and turning tile 16 then gives 7; with 16b a board holds 7 to 9.

The readings were compared with the ledger of the other implementation (`boardgamers/gaia-project`, `docs/lost-fleet/RULES_CLARIFICATIONS.md` G2 to G4c, read 2026-12-03): the same sixteen effects and numbers (it reads `ADVact` as "every time you take a Q.I.C. action, gain 4 VP" and `ADVter` as firing on free steps too). It does not record the neutral player's counts or the Automa's numbers: those are read from the pictures here.

**The board the tests play on** (`Boards.LostFleet(2)`, every sector unrotated; Terrans on 1-7 and 3-16, Xenos on 1-8, 2-10 and 3-18, as `NewPlanetsTests` has them). Read from `MapData.json` and the board's drawing in `Boards.cs`; Task 1 states them in a test, so a change of the board fails there:

| Space | Holds | Where |
|---|---|---|
| `1-10` | a Transdim planet | sector 1, next to 1-7 |
| `2-17` | a Transdim planet | sector 2, 3 spaces from 1-7 and 4 from 3-16 |
| `4-0` | a Titanium planet (2 steps for the Terrans, RB p.12) | sector 4, next to 3-16 |
| `4-4` | an Oxide planet | sector 4 |
| `3-10` | a Titanium planet | sector 3 |
| `3-14` | empty space | sector 3, next to 3-16 |
| `I2-0`, `I6-0` | asteroids | interspace; I2-0 is next to 3-16 |
| `I4-0` | a protoplanet | interspace, next to the Ice planet `5outlined-0` |
| `11a-0`, `11a-1` | a protoplanet, asteroids | deep space tile 11, next to each other |
| `12b-1`; `12b-0` | asteroids; empty space | deep space tile 12; 3 and 2 spaces from 3-16 |
| `13a-1`, `14b-2` | asteroids | deep space tiles 13 and 14 |
| `4-0`, `7outlined-12`, `2-0`, `6outlined-14` | planets | 1, 7, 8 and 9 spaces from 3-16 |

The board holds 8 asteroids (the six above, `16b-1` and `16b-2`).

**The Automa** holds a new booster as any other and gains nothing from it; when it passes it scores the two numbers of a new round tile; it is counted for the new final tiles as a person is, from the board. Its tiebreaks for the new final tiles are slice 8's.

**Author's calls** (the rulebook is silent). **For the owner to confirm:**
1. `PassPointsPerGaiaformerGainOre` (the rulebook's new booster 1) counts the Gaiaformers the player has gained and not used up on asteroids: on the faction board, on a planet, or, for the Bal T'aks, moved to the Gaia area for a Q.I.C. A Gaiaformer not yet gained by research is not "yours".
2. The action of `GaiaProjectActionGainPower` (the rulebook's new booster 4) is refused, before the booster is marked as used, to a player with no available Gaiaformer or no Transdim planet in reach (slice 4b's call for a ship's action space whose effect cannot be carried out). Its Gaia project is the T F Mars': the Gaiaformer stays on the planet until the mine is built.
3. An asteroid is colonized by a structure of the player on it, and by the asteroid artifact (LF p.15: "counts for all purposes as a mine on an asteroid"). The Lantids' mine beside another player's on asteroids does not count, as it is no new planet type for them (owner ruling 2026-12-03, and the base game's reading for Gaia planets).
4. A deep space sector is colonized as slice 4f's call 5 reads it: a structure on a planet of the tile, the Lantids' shared mine included, or the Lost Planet; a Gaiaformer alone, a satellite and an artifact's mine colonize none.
5. The sector tile (`RNDsec`): a sector is new when the player had colonized nothing on it before this mine. The Lost Planet is a mine built in the sector of its space; an artifact's mine belongs to no sector and scores nothing; the Lantids' shared mine counts as it does for the base game's sectors.
6. The planet-type tile (`RNDtyp`): a Transdim planet turned Gaia counts as Gaia, the Lost Planet is a type, an artifact's mine scores when its type is new (LF p.15: "as if you are currently building a mine"), the Lantids' shared mine never (it adds no type).
7. "A Q.I.C. action" (`ADVact`) is the use of an action space whose cost is Q.I.C.: in a Lost Fleet game the first space of each spaceship. Q.I.C. paid for range, for a Gaia planet or for an exploration are no Q.I.C. action.
8. "A terraforming step" (`ADVter`) is counted as the base round tile counts it (SCORE-ROUND-10): free steps included, 3 for a protoplanet, none for a Gaia planet, for asteroids or for the Lantids' shared mine.
9. The distance tile: a player without a planetary institute or without an academy scores 0 VP on it, whatever rank their count of 0 would give; the distance is the number of spaces from the institute to the farther academy, counted as range is. The neutral player's 6 on the planet-type tile holds in every Lost Fleet game, one stored before this part included.
10. The asteroid minimum: the tile turned keeps its place and its turn. A dictated map is never turned: named together with the asteroid tile it is refused when it holds fewer than 6 asteroids, and when the final tiles are drawn for such a map the asteroid tile is left out of the draw.
11. The Automa gets the pass VP printed on a new round tile and is counted for a new final tile from its structures on the board; nothing else of this part reaches it.

The spec's standing calls hold and are not re-asked: the asteroid minimum at every player count; the revised components keep their enum member. The owner's settled rulings stand (the Lantids' shared mine on the new planets; no mine of free terraforming steps on asteroids or on a Gaia planet).

Not in this part: the Automa's tiebreaks for the new final tiles (slice 8); the changes to the 14 base factions (slice 6); the new factions (slice 7); 3 and 4 seats (slice 9).

## Review Focus

1. A base game and a Lost Fleet game stored before this part play on unchanged: no new tile is ever drawn for a base game, a dictated one is refused with a message, the planet-type tile's neutral player stays at 5 in a base game, and every existing recording replays without a re-recording. Tests in Tasks 1, 2, 5, 7 and 9.
2. Each count stops where the rulebook stops: interspace tiles are no sectors; two planets of one deep space tile are one sector; a protoplanet is no asteroid; a Gaiaformer used for asteroids is not counted and one standing on a planet is; an artifact's mine is an asteroid or a planet type and no sector; the Lantids' shared mine is no asteroid and no new type. Tests in Tasks 2, 4, 5 and 7.
3. "Not colonized before" fires once: the second mine in a sector or on a type scores nothing, the tile scores in its own round only, and a mine that is new in both ways under the sector tile scores 3, not 6. Tests in Task 4.
4. The booster's Gaia project: no power token moves, the planet is a Gaia planet at once, the mine and the Gaiaformer's return follow in the same round, it is used once a round and alone, Q.I.C. extend its range, and what the server offers (the booster, then the planets) is what the engine accepts. Tests in Task 3.
5. The final tiles against the neutral player: above, below and tied with its 3, 3, 8 and 6; a player without the structures of the distance tile scores 0, also when the other player has none either. And the asteroid minimum never touches a dictated map nor a game without the asteroid tile. Tests in Tasks 5 and 6.

---

### Task 1: The ground for the new tiles: the tests name their tiles, the website's picture tables are checked

**Commit rule:** commit on `feat/lost-fleet-new-tiles` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

No rule changes in this task: it makes room, so that the members the next tasks append disturb no test of an earlier part and cannot be forgotten on the website.

**Files:**
- Modify: `Backend/Test/Rules.Test/Scenario/Boards.cs`, `RuleGame.cs`; every file under `Backend/Test` that Step 1's search finds
- Create: `Backend/Test/Rules.Test/LostFleet/TileSteps.cs`, `TileStepsTests.cs`
- Modify: `Frontend/Web/src/lib/game-page/game-board/RoundBooster.svelte`, `StandardTechnologyTile.svelte`, `AdvancedTechnologyTile.svelte`, `scoring-board/scoring-track/RoundScoringTile.svelte`, `FinalScoringTrack.svelte`

**Interfaces — produces:**

```csharp
// Rules.Test/Scenario/Boards.cs: the tiles every Lost Fleet game of the rule tests is created with unless the test names
// others: base tiles only, round 1 scoring no mine and no research step, no booster with VP for passing
public static readonly RoundScoringTileType[] LostFleetRoundTiles =
{
	RoundScoringTileType.PointsPerTradingStation3, RoundScoringTileType.PointsPerMine2, RoundScoringTileType.PointsPerTradingStation4,
	RoundScoringTileType.PointsPerGaiaPlanet3, RoundScoringTileType.PointsPerGaiaPlanet4, RoundScoringTileType.PointsPerBigBuilding5,
};
public static readonly FinalScoringTileType[] LostFleetFinalTiles = { FinalScoringTileType.BuildingsOnTheMap, FinalScoringTileType.Satellites };
public static readonly RoundBoosterType[] LostFleetBoosters =
{
	RoundBoosterType.GainOreGainKnowledge, RoundBoosterType.GainPowerTokensGainOre, RoundBoosterType.GainCreditsGainQic,
	RoundBoosterType.TerraformActionGainCredits, RoundBoosterType.BoostRangeGainPower,
};

// Rules.Test/LostFleet/TileSteps.cs
/// <summary>
/// The game of the tile tests: Terrans (first) and Xenos on the board of Boards.LostFleet(2) in round 1, the Terrans' mines
/// on 1-7 and 3-16, the Xenos' on 1-8, 2-10 and 3-18. Its summary repeats the table "The board the tests play on".
/// </summary>
internal static class TileSteps
{
	/// <summary>RuleGame.StartLostFleet(dictate ?? (_ => { }), Terrans, Xenos).SkipSetupWithDefaults() (never a bare null: slice 4e's overload invokes dictate): the Xenos hold GainOreGainKnowledge, the Terrans GainPowerTokensGainOre (no action, no VP for passing).</summary>
	public static RuleGame Start(Action<DictatedSetup> dictate = null);
	/// <summary>The same game with these five boosters on the board, each race taking its own in the setup (RuleGame.SkipSetup) and the three others free.</summary>
	public static RuleGame StartWithBoosters(RoundBoosterType terrans, RoundBoosterType xenos, params RoundBoosterType[] free);
	/// <summary>The VP the Terrans gain by passing with the first free booster, the Xenos having passed first when it is their turn (RuleSteps.PassUntilTurnOf).</summary>
	public static int PassingVp(RuleGame g);
	/// <summary>Puts a shuttle of the race on the ship's lowest free space (EditGame, as ShipActionTests' WithShuttle). No rule runs.</summary>
	public static RuleGame WithShuttle(RuleGame g, Race race, Spaceship ship);
}

// Rules.Test/Scenario/RuleGame.cs
/// <summary>StartLostFleetSolo with more of the setup named, as slice 4e's overload of StartLostFleet: dictate changes the setup the helper would send.</summary>
public static RuleGame StartLostFleetSolo(Action<DictatedSetup> dictate, Race person, Race automa);
// the existing StartLostFleetSolo(person, automa, automaShip = Spaceship.Eclipse, ships = null) sends its setup through this one
```

```ts
// each of the five components: the picture table is a Record, so that pnpm check refuses an enum member without a picture
const roundBoosterNames: Record<RoundBoosterType, string> = {
	[RoundBoosterType.GainOreGainKnowledge]: 'BOOknw',
	// ... the entries the Map has today, unchanged
};
// and the lookup: roundBoosterNames[booster.id] in place of roundBoosterNames.get(booster.id)
```

- `RuleGame`: the setup that `StartLostFleet` sends (the one slice 4e's overload lets a test change, before `dictate` runs) and the one of `StartLostFleetSolo` also name `RoundScoringTiles = Boards.LostFleetRoundTiles`, `FinalScoringTiles = Boards.LostFleetFinalTiles` and `RoundBoosters = Boards.LostFleetBoosters` (5 boosters in both: a game of 2, the Automa counted); slice 4f's `Artifacts = Boards.LostFleetArtifacts` of `StartLostFleet` stays. The advanced tiles stay drawn: a tile nobody takes changes nothing, and a test that takes one puts it on the board.
- The five picture tables keep every entry they have when this task starts (slice 4d's three ship tiles in `StandardTechnologyTile.svelte` included), in the same order. `RoundScoringTile.svelte` maps two members to `RNDpia`: both stay.

- [ ] **Step 0:** `.rulebook/lost-fleet.txt` is already made on this machine; make it with the header's command only if it is missing.
- [ ] **Step 1: The tests ask the catalog.** Run `rg -n "GetValues<(RoundBoosterType|RoundScoringTileType|FinalScoringTileType|AdvancedTechnologyTileType)>|GetValues\(typeof\((RoundBoosterType|RoundScoringTileType|FinalScoringTileType|AdvancedTechnologyTileType)\)" Backend/Test`. On 2026-12-04 it found: `Rules.Test/Scenario/Boards.cs` (four: the introductory board's boosters, final tiles, round tiles and advanced tiles), `Variants/DictatedSetupTests.cs` (the valid setup's `.Reverse().Take(6)` and `.Reverse().Take(5)`, which would pick the new members from Task 2 on, and the lists of `IllegalSetups`), `Setup/BoardTilesSetupTests.cs`, `Scoring/RoundBoosterIncomeTests.cs`, `Engine.Test/Logic/ActionHandlers/TestBoardProvider.cs` (four), and in the Lost Fleet tests of slices 4e and 4f `LostFleet/EconomyTileTests.cs`, `ArtifactIncomeTests.cs` and `ArtifactMineTests.cs` (`s.RoundBoosters = Enum.GetValues<RoundBoosterType>().Take(5)`), `ExtensionTileTests.cs` (the first advanced tile not on the board) and `BoardsSetupTests.cs` (`FirstSix`). Every hit reads `GameCatalog.InPlay<T>(Expansion.None)` in place of the enum's listing, the rest of its expression unchanged (`.Reverse().Take(6)`, `.Take(5)`, `.Cast<int>()` and the like): each means base members, and only the `.Reverse()` ones would change once members are appended. The rows of `Guard/CatalogGuardTests.cs` are strings the guard is tested with: they stay. A hit beyond this list is treated the same way and named in the report.
- [ ] **Step 2: Write the failing tests** (`TileStepsTests.cs`):

```csharp
[Fact][Trait("Kind", "Other")] public void TheBoardHoldsThePlanetsTheTileTestsUse()
// TileSteps.Start(): every row of the table "The board the tests play on", read from the map: the planet type (or none)
// and the TileKind of each space named there (SpaceSector for the sectors, DeepSpace for 11a, 12b, 13a and 14b,
// Interspace for I2, I4 and I6), and 8 spaces with asteroids on the whole map. And the distances the later tasks rely
// on, with AutomaSelection.Distance (public today; Task 5 moves its formula to MapService.Distance): 1-10 to 1-7 is 1;
// 2-17 is 3 from 1-7 and 4 from 3-16; I2-0, 4-0 and 3-14 are 1 from 3-16; 12b-1 and 12b-0 are 3 and 2 from 3-16; I4-0
// to 5outlined-0 is 1; 11a-0 to 11a-1 is 1; 4-0, 7outlined-12, 2-0 and 6outlined-14 are 1, 7, 8 and 9 from 3-16
[Fact][Trait("Kind", "Other")] public void ALostFleetGameOfTheRuleTestsHasItsTilesNamed()
// RuleGame.StartLostFleet(Terrans, Xenos): its six round tiles are Boards.LostFleetRoundTiles in order, its final tiles
// Boards.LostFleetFinalTiles, the boosters on its board Boards.LostFleetBoosters. StartLostFleetSolo(Terrans, Itars): the
// same three. StartLostFleet(s => s.RoundBoosters = <the same five reversed>, Terrans, Xenos) and
// StartLostFleetSolo(s => s.RoundBoosters = <the same>, Terrans, Itars): the reversed five
[Fact][Trait("Kind", "Other")] public void TheTileGameGivesEachRaceItsBooster()
// StartWithBoosters(TerraformActionGainCredits, GainOreGainKnowledge, GainCreditsGainQic, GainPowerTokensGainOre,
// BoostRangeGainPower): round 1, the Terrans active and holding TerraformActionGainCredits, the Xenos GainOreGainKnowledge,
// the three others free; the Terrans' mines on 1-7 and 3-16, the Xenos' on 1-8, 2-10 and 3-18. Start(): the Terrans hold
// GainPowerTokensGainOre; PassingVp of that game is 0; WithShuttle(g, Terrans, TFMars) leaves LostFleetRules.ShuttlesLeft one lower
```

- [ ] **Step 3:** Run `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "FullyQualifiedName~TileStepsTests"`: FAIL (compile error).
- [ ] **Step 4:** Implement (the test support and the five components).
- [ ] **Step 5:** Run `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "Status!=KnownBug"`, `timeout 30m dotnet test ./Backend/Test/Engine.Test/ --filter "Category!=LocalSupabase"`, `timeout 30m dotnet test ./Backend/Test/Server.Test/`, `cd Frontend/Web && pnpm check`: all PASS, 0 errors. A rule test of an earlier part that fails now relied on a drawn tile: name its tiles, do not loosen it, and report it.
- [ ] **Step 6: Commit**

```bash
git add Backend/Test Frontend/Web/src
git commit -m "test: the Lost Fleet rule tests name their tiles, and the picture tables are checked" -m "The games of the Lost Fleet rule tests are created with named round tiles, final tiles and boosters; the tests of the base game ask the catalog for its tiles; the website's five picture tables are records." -m "<co-author line>"
```

---

### Task 2: The four new round boosters: their income and their VP for passing

**Commit rule:** commit on `feat/lost-fleet-new-tiles` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

Follow the `api-contract` skill: both sides of the contract in this task's commit (`RoundBoosterType` gains four members the website reads).

**Files:**
- Modify: `Backend/Libraries/Engine/Enums/RoundBoosterType.cs`, `Logic/Utils/IncomeUtils.cs` (`FromBooster`), `Logic/Utils/PointUtils.cs` (`GetPointsForBooster`), `Logic/Utils/GaiaformingUtils.cs`
- Modify: `Frontend/Web/src/lib/dto/enums.ts`, `src/lib/game-page/game-board/RoundBooster.svelte`, `src/lib/utils/localization.ts`
- Modify: `Backend/Test/Rules.Test/CHECKLIST.md`, `LostFleet/CatalogTests.cs`, `Variants/DictatedSetupTests.cs`; Create: `Backend/Test/Rules.Test/LostFleet/NewRoundBoosterTests.cs`
- Modify: `docs/superpowers/specs/2026-12-02-lost-fleet-expansion-design.md` ("The author's calls": Step 1)

**Interfaces:**
- Consumes: Task 1 (`TileSteps`); `LostFleetRules.DeepSpaceSectorsColonizedBy(GaiaProjectGame game, string playerId)` (4f); `RuleSteps.IncomeOfNextRound`.
- Produces: the four members of the table "The four round boosters", appended in that order, each with `[ComponentSet(ComponentSet.LostFleet)]` and its `[Description]`; the same four names appended to `RoundBoosterType` in `enums.ts`, their pictures in `roundBoosterNames` and their texts in `roundBoosters` of `localization.ts`; and

```csharp
// GaiaformingUtils
/// <summary>
/// The Gaiaformers a player has gained and not used up on asteroids (LF p.14): on the faction board, on a planet, or in the
/// Gaia area (the Bal T'aks).
/// </summary>
public static int GaiaformersOf(PlayerState state);          // unlocked and not retired
```

  - `IncomeUtils.FromBooster`: `ResourceIncome { Ores = 1 }` for `PassPointsPerGaiaformerGainOre` and for `PassPointsPerPlanetTypeGainOre`, `ResourceIncome { Credits = 3 }` for `PassPointsPerDeepSpaceSectorGainCredits`, `PowerIncome { Power = 2 }` for `GaiaProjectActionGainPower`.
  - `PointUtils.GetPointsForBooster`, in the same order: 3 x `GaiaformersOf`; `KnownPlanetTypes.Count`; 2 x `DeepSpaceSectorsColonizedBy`; `GaiaProjectActionGainPower` scores nothing.
  - `GaiaProjectActionGainPower` has no action before Task 3 (`RoundBooster.HasAction` is not touched here): until then it is a booster with an income only.

- [ ] **Step 1: Checklist and spec.** Add after the table `### Boards` (if a table `### Tiles` exists, continue it and shift this plan's ids):

```markdown
### Tiles

| Id | Rule | Source | Status |
|----|------|--------|--------|
| LF-TILE-01 | New booster 1: income of 1 ore; when passing, 3 VP for each Gaiaformer of the player, on the faction board or on a planet, and none for a Gaiaformer used for asteroids | LF p.14; LF art Boards/RoundBoosters/BOOgfm.webp | tested |
| LF-TILE-02 | New booster 2: income of 1 ore; when passing, 1 VP for each planet type colonized | LF p.14; LF art Boards/RoundBoosters/BOOtyp.webp | tested |
| LF-TILE-03 | New booster 3: income of 3 credits; when passing, 2 VP for each deep space sector in which the player has colonized at least one planet | LF p.14; LF art Boards/RoundBoosters/BOOdsp.webp | tested |
| LF-TILE-04 | New booster 4: income of charging 2 power | LF p.14; LF art Boards/RoundBoosters/BOOgpr.webp | tested |
```

  In the spec, append to "The author's calls": `- The new tiles (slice 5): a Gaiaformer counts for its booster once gained and until used for asteroids; an asteroid is colonized by a structure or the asteroid artifact, not by the Lantids' shared mine; a player without the structures of the distance tile scores nothing on it; a dictated map is never turned for the asteroid minimum (slice 5's plan lists these calls in full).`
- [ ] **Step 2: Write the failing tests** (`NewRoundBoosterTests.cs`; the summary says: the income of a booster is measured as `RoundBoosterIncomeTests` measures it, two games that differ only in the booster the Terrans take when they pass round 1, the booster or `TerraformActionGainCredits` (2 credits: RB p.23), both free on the board: `StartWithBoosters(GainPowerTokensGainOre, GainOreGainKnowledge, <booster>, TerraformActionGainCredits, GainCreditsGainQic)` and `RuleSteps.IncomeOfNextRound` in each; the VP for passing in `StartWithBoosters(<booster>, GainOreGainKnowledge, GainCreditsGainQic, TerraformActionGainCredits, BoostRangeGainPower)`, the Terrans passing first in round 1):

```csharp
[Theory]
[Trait("Rule", "LF-TILE-01")][Trait("Rule", "LF-TILE-02")][Trait("Rule", "LF-TILE-03")][Trait("Rule", "LF-TILE-04")]
[InlineData(RoundBoosterType.PassPointsPerGaiaformerGainOre, 1, 0, 0)]
[InlineData(RoundBoosterType.PassPointsPerPlanetTypeGainOre, 1, 0, 0)]
[InlineData(RoundBoosterType.PassPointsPerDeepSpaceSectorGainCredits, 0, 3, 0)]
[InlineData(RoundBoosterType.GaiaProjectActionGainPower, 0, 0, 2)]
public void ANewBoosterGivesItsIncome(RoundBoosterType booster, int ore, int credits, int powerCharged)
// the income of the booster less the income of TerraformActionGainCredits is (ore, credits - 2, 0 knowledge, 0 Q.I.C., powerCharged)
[Fact][Trait("Rule", "LF-TILE-01")] public void TheGaiaformerBoosterScoresThreeVpForEachGaiaformerOnTheBoardOrOnAPlanet()
// the Terrans start with 1 Gaiaformer (their Gaia Project level 1): PassingVp is 3. A second game: their three
// Gaiaformers unlocked and available (Edit), power 4, 4, 0, a Gaia project started for real on 1-10 (StartGaiaProjectAction,
// then PassTurnAction): one Gaiaformer stands on the planet, two on the board: PassingVp is 9
[Fact][Trait("Rule", "LF-TILE-01")] public void AGaiaformerUsedForAsteroidsScoresNothing()
// the Terrans build a mine on the asteroids I2-0 for real (their only Gaiaformer is used up, LF p.10) and end the turn:
// PassingVp is 0. A second game with the three Gaiaformers unlocked and the same mine: PassingVp is 6
[Fact][Trait("Kind", "Other")] public void AGaiaformerNotGainedYetIsNotCounted()
// the author's call 1: StartWithBoosters(GainPowerTokensGainOre, PassPointsPerGaiaformerGainOre, ...): the Terrans pass,
// then the Xenos, who start with no Gaiaformer, pass: the Xenos gain 0 VP. GaiaformingUtils.GaiaformersOf is 0 for them
// and 1 for the Terrans
[Fact][Trait("Rule", "LF-TILE-02")] public void ThePlanetTypeBoosterScoresOneVpForEachPlanetType()
// after the setup the Terrans have colonized 1 type: PassingVp is 1. With mines put (PlaceBuilding) on 4-0 (Titanium),
// I2-0 (asteroids) and I4-0 (a protoplanet): 4 types, PassingVp is 4. A third game, slice 4f's owed count: the Terrans'
// shuttle on the Twilight (WithShuttle), power 4, 4, 0, the asteroid artifact examined for real (ExamineArtifactAction,
// then PassTurnAction) and no mine on asteroids: 2 types (LF p.15), PassingVp is 2
[Fact][Trait("Rule", "LF-TILE-03")] public void TheDeepSpaceBoosterScoresTwoVpForEachDeepSpaceSectorColonized()
// mines put on 11a-0, 11a-1 and 12b-1 (three planets, two deep space tiles) and on I2-0 (interspace, no sector):
// PassingVp is 4. With no mine in deep space: 0, also with the asteroid artifact examined as in the planet-type test (an
// artifact's mine belongs to no sector, LF p.15)
[Fact][Trait("Kind", "Other")] public void TheAutomaHoldsANewBoosterAndGainsNothing()
// RuleGame.StartLostFleetSolo(s => s.RoundBoosters = <the four new ones and GainOreGainKnowledge>, Terrans, HadschHallas)
// .SkipSetupWithDefaults().SkipToRound(3): the game is in round 3 (the Automa took and returned new boosters and nothing
// threw), the Automa holds one of the five, and it gained nothing from them: the VP its pass itself gave in round 1 and
// in round 2 (read from g.Game.GameLogs, as ExamineArtifactTests reads the log of its examination: the entries of the Automa's
// turn whose summary starts with "passes", where AutomaTurnActionHandler.Pass adds its PointsGain of source "round scoring tile") are
// exactly AutomaRules.WithDifficulty(AutomaRules.PassVp(<the round's tile>, round), AutomaDifficulty.Automa): 3 under
// PointsPerTradingStation3 and 4 under PointsPerMine2, the numbers printed on those tiles (Boards.LostFleetRoundTiles)
// The booster it returns adds no VP
```

  In `CatalogTests`: `[Theory][Trait("Kind", "Other")] public void ALostFleetGameAddsTheNewTiles(Type component, int inPlay)` with one row, `[InlineData(typeof(RoundBoosterType), 14)]` (the theory is built as `ABaseGameIsSetUpFromTheBaseComponents` beside it, for `Expansion.LostFleet`; that theory's rows stay 10, 10, 6 and 15 for the base game through this whole plan). In `DictatedSetupTests.IllegalSetups` one row: a base game (`Options()`, 2) whose five boosters hold `GaiaProjectActionGainPower`: "is not one of the game's round boosters".

- [ ] **Step 3:** Run `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "FullyQualifiedName~NewRoundBoosterTests"`: FAIL (compile error).
- [ ] **Step 4:** Implement.
- [ ] **Step 5:** Run `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "Status!=KnownBug"`, `timeout 30m dotnet test ./Backend/Test/Engine.Test/ --filter "Category!=LocalSupabase"`, `timeout 30m dotnet test ./Backend/Test/Server.Test/` (twice: the games its classes create from the fixtures now draw new boosters), `cd Frontend/Web && pnpm check`: all PASS, 0 errors. Read the four members of `enums.ts` back against the C# side, and `ls Frontend/Web/static/assets/Resources/Boards/RoundBoosters/` for the four picture names; say in the report that you did.
- [ ] **Step 6: Commit**

```bash
git add Backend Frontend/Web/src docs/superpowers/specs
git commit -m "feat: the four new round boosters, their income and their VP for passing" -m "A Lost Fleet game draws its boosters from fourteen. Three score when returned: Gaiaformers not used for asteroids, planet types, deep space sectors. The fourth has its income; its action follows." -m "<co-author line>"
```

---

### Task 3: The special action of `GaiaProjectActionGainPower`: a Gaia project that turns the planet at once

**Commit rule:** commit on `feat/lost-fleet-new-tiles` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

Follow the `api-contract` skill: both sides of the contract in this task's commit (what the views offer changes: "Use Round Booster" for the new booster, then the owed Gaia project; no member is added).

**Files:**
- Modify: `Backend/Libraries/Engine/Logic/ActionHandlers/Rounds/UseRoundBoosterActionHandler.cs`, `Model/Players/RoundBooster.cs` (`HasAction`); the comments that say only the T F Mars sets the mark, in `StartGaiaProjectActionHandler.cs` and at `PlayerState.PendingShipEffect`
- Modify: `Backend/Server/Games/Views/ActivePlayerResolver.cs` (the offer, and its two comments that name only the T F Mars: the `Debug.Assert` message of the owed `StartGaiaProject` case and the summary of `GetInstantGaiaProjectAction`)
- Modify: `Frontend/Web/src/lib/utils/miscellanea.ts` (`ACTIVATABLE_ROUND_BOOSTERS`)
- Modify: `Backend/Test/Rules.Test/CHECKLIST.md`; Create: `Backend/Test/Rules.Test/LostFleet/GaiaBoosterTests.cs`, `Backend/Test/Server.Test/GaiaBoosterTests.cs`

**Interfaces:**
- Consumes: Task 2 (`RoundBoosterType.GaiaProjectActionGainPower`); slice 4b's `ShipActionMarkEffect(ShipActionEffect.InstantGaiaProject)`, which `StartGaiaProjectActionHandler` reads (no token moves, the planet turns at once, `ClearTempStatsEffect` clears the mark) and `ActionEffectsApplier` already applies for any action; `ShipActionHandler.TransdimPlanetsInReach(game, player)`; `GaiaformingUtils.HasAvailableGaiaformer(state)`; the server's `GetInstantGaiaProjectAction`, which already answers an owed `StartGaiaProject` under that mark.
- Produces: no new name.
  - `RoundBooster.HasAction` is true for `GaiaProjectActionGainPower` too.
  - `UseRoundBoosterActionHandler.HandleImpl`, the new case: `SpecialActionUsedEffect` as for the other two, `ShipActionMarkEffect(ShipActionEffect.InstantGaiaProject)` in place of a gain, `PassTurnToPlayerEffect(Player.Id, ActionType.StartGaiaProject)`. The Gaia project itself, its range and its Q.I.C. are `StartGaiaProjectActionHandler`'s, unchanged.
  - `Validate`, after the check it has, for this booster only (the author's call 2): without `HasAvailableGaiaformer(Player.State)` or with no planet in `TransdimPlanetsInReach(game, Player)`: `You cannot start a Gaia project now.` (the words the T F Mars' space uses).
  - `ActivePlayerResolver`: beside the two lines that narrow `canUseOwnRoundBooster` for `TerraformActionGainCredits` and `BoostRangeGainPower`, a third for this booster with the same two conditions. Nothing else: the owed move is offered by the code slice 4b wrote.
  - `miscellanea.ts`: `RoundBoosterType.GaiaProjectActionGainPower` joins `ACTIVATABLE_ROUND_BOOSTERS` (the count of special actions in a player's box). The confirmation of "Use Round Booster" reads the booster's text, which Task 2 added.

- [ ] **Step 1: Add the checklist row:**

```markdown
| LF-TILE-05 | New booster 4: special action, start a Gaia project without moving power tokens to the Gaia area; the Transdim planet, in range (Q.I.C. may extend it), becomes a Gaia planet at once, so that the mine and the Gaiaformer's return can follow in the same round; once per round, not combinable with another action | LF p.14 | tested |
```

- [ ] **Step 2: Write the failing tests.** `Rules.Test/LostFleet/GaiaBoosterTests.cs` (the game: `TileSteps.StartWithBoosters(GaiaProjectActionGainPower, GainOreGainKnowledge, GainCreditsGainQic, TerraformActionGainCredits, BoostRangeGainPower)`, the Terrans' power set to 4, 4, 0 unless a test says otherwise; `Use` is `new UseRoundBoosterAction()`, `Project(hex)` is `new StartGaiaProjectAction { HexId = hex }`):

```csharp
[Fact][Trait("Rule", "LF-TILE-05")] public void TheBoosterStartsAGaiaProjectWithoutMovingPowerTokens()
// Use, then Project("1-10"): the three areas still hold 4, 4, 0 and the Gaia area 0; 1-10 is a Gaia planet now
// (WasGaiaformed) and holds the Terrans' Gaiaformer, which is not available; the booster is used; the end of the turn is pending
[Fact][Trait("Rule", "LF-TILE-05")] public void TheMineAndTheGaiaformerFollowInTheSameRound()
// after the two moves the Terrans end the turn and the Xenos pass; with 1 ore, 2 credits and 0 Q.I.C. the Terrans build
// a mine on 1-10 in round 1: accepted, the mine stands there and GaiaformingUtils.HasAvailableGaiaformer is true again
[Fact][Trait("Rule", "LF-TILE-05")] public void TheActionIsUsedOnceARoundAndAlone()
// after Use: a mine on 4-0 they could pay (ore and credits given) is refused cleanly and the only possible action is
// StartGaiaProject (the existing test BoosterFoursActionCannotBeCombinedWithAnotherAction of RoundBoosterActionTests, about TerraformActionGainCredits, shows the wording).
// After Project("1-10") and the end of the turn, on their next turn: Use is refused cleanly ("already used")
[Fact][Trait("Rule", "LF-TILE-05")] public void QicExtendTheRangeOfTheBoostersGaiaProject()
// 2-17 is 3 spaces from 1-7 and the Terrans' range is 1. With 0 Q.I.C.: after Use, Project("2-17") is refused cleanly
// ("not in range") and Project("1-10") accepted. A second game with 1 Q.I.C.: Project("2-17") is accepted and the Q.I.C. is spent
[Fact][Trait("Kind", "Other")] public void WithoutAGaiaProjectToStartTheBoosterIsRefusedAndStaysUnused()
// the author's call 2: the Terrans' Gaiaformers made unavailable (Edit): Use is refused cleanly ("cannot start a Gaia
// project"), the booster is not used and the turn's action is still theirs (a mine on 4-0, ore and credits given, is accepted)
[Fact][Trait("Kind", "Other")] public void ARollbackReplaysTheBoostersGaiaProject()
// legal moves only, no Edit (a rollback rebuilds the game from its stored start): Use, Project("1-10"), PassTurnAction.
// GameAtAction(<the id of the Gaia project>, read as the rollback test of ExploreSpaceshipTests reads its action's id; GameAtAction also replays the PassTurn that
// follows the action asked for, as ExamineArtifactTests notes):
// 1-10 is a Gaia planet with the Gaiaformer and the Gaia area holds no token; GameAtAction(<the id of Use>): the booster is
// used, 1-10 is still a Transdim planet and PendingShipEffect is InstantGaiaProject
```

  `Server.Test/GaiaBoosterTests.cs` (the game is made as `ShipActionTests` makes its game, its create command naming `"roundBoosters":[0,13,1,2,3]` beside the keys of `lost-fleet-2p.json`, as slice 4f's `ExamineArtifactTests` names its round scoring tiles (a `JsonNode` change of the fixture's setup): the setup loop of that class gives the first booster to the last player and `GaiaProjectActionGainPower` (13) to the first player of round 1, the active one; positions are arranged in storage as that class arranges them):

```csharp
[Fact] public async Task TheBoostersGaiaProjectIsOfferedAndEveryOfferedPlanetIsAccepted()
// the active player with one Gaiaformer unlocked and available and 2 Q.I.C. (storage), so that some Transdim planet is
// in reach wherever the setup loop put their mines (the test asserts that ShipActionHandler.TransdimPlanetsInReach is not
// empty): the view offers UseRoundBooster. Posted: 200, handled. The view then offers only StartGaiaProject, its clickable
// hexes being those of TransdimPlanetsInReach with their requiredQics; each, posted on a fresh copy of the stored game,
// is accepted, and the hex is a Gaia planet in the next view
[Fact] public async Task WithoutAnAvailableGaiaformerTheBoosterIsNotOfferedAndAPostIsRefused()
// every Gaiaformer of the active player unavailable (storage): no UseRoundBooster among the available actions; a posted
// one answers as a refused move does (handled false, "cannot start a Gaia project"), never a 500
```

- [ ] **Step 3:** Run `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "FullyQualifiedName~GaiaBoosterTests"` and `timeout 30m dotnet test ./Backend/Test/Server.Test/ --filter "FullyQualifiedName~GaiaBoosterTests"`: FAIL (the booster has no action: `Use` throws "Impossible.").
- [ ] **Step 4:** Implement.
- [ ] **Step 5:** Run `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "Status!=KnownBug"`, `timeout 30m dotnet test ./Backend/Test/Engine.Test/ --filter "Category!=LocalSupabase"`, `timeout 30m dotnet test ./Backend/Test/Server.Test/`, `cd Frontend/Web && pnpm check`: all PASS, 0 errors.
- [ ] **Step 6: Commit**

```bash
git add Backend Frontend/Web/src
git commit -m "feat: the new booster's Gaia project, which turns the planet at once" -m "Its special action owes a Gaia project that moves no power token and makes the Transdim planet a Gaia planet at once, as the T F Mars' action does. Refused, unused, when no Gaia project can start." -m "<co-author line>"
```

---

### Task 4: The three new round scoring tiles

**Commit rule:** commit on `feat/lost-fleet-new-tiles` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

Follow the `api-contract` skill: both sides of the contract in this task's commit (`RoundScoringTileType` gains three members the website reads).

**Files:**
- Modify: `Backend/Libraries/Engine/Enums/RoundScoringTileType.cs`; `Logic/Utils/PointUtils.cs`; `Logic/LostFleet/LostFleetRules.cs`; `Logic/ActionHandlers/Rounds/ColonizePlanetActionHandler.cs`, `PlaceLostPlanetActionHandler.cs`; `Logic/Automa/AutomaRules.cs` (`PassVp`)
- Modify: `Frontend/Web/src/lib/dto/enums.ts`, `src/lib/game-page/game-board/scoring-board/scoring-track/RoundScoringTile.svelte`
- Modify: `Backend/Test/Rules.Test/CHECKLIST.md`, `LostFleet/CatalogTests.cs`; `Backend/Test/Engine.Test/Logic/Automa/AutomaRuleDataTests.cs`; Create: `Backend/Test/Rules.Test/LostFleet/NewRoundTileTests.cs`

**Interfaces:**
- Consumes: Task 1; slice 4f's `DeepSpaceSectorsColonizedBy` and its handler of `ExamineArtifactAction`, which scores a mine artifact through `PointUtils.GetPointsForBuildingStructure(BuildingType.Mine, playerId, <the artifact's planet>, game)`; `ScoringSteps.WithRoundTile` and `TerransTakeTheLostPlanet`.
- Produces: the three members of the table "The three round scoring tiles", appended in that order with `[ComponentSet(ComponentSet.LostFleet)]` (the enum has no descriptions); the same three names in `enums.ts` and their pictures in `roundScoringTileNames`; and

```csharp
// PointUtils: one more optional parameter, last
/// <param name="sectorId">The sector of the space a mine is built on; null for a mine that belongs to no sector (an artifact's, LF p.15)</param>
public static List<PointsGain> GetPointsForBuildingStructure(BuildingType type, string playerId, PlanetType? planetType, GaiaProjectGame game, bool onSharedPlanet = false, string sectorId = null);

// LostFleetRules
/// <summary>
/// The deep space sector tiles (their sector ids) on which the player has colonized a planet, as slice 4f reads it; the
/// number DeepSpaceSectorsColonizedBy answers is their count.
/// </summary>
public static IReadOnlyCollection<string> DeepSpaceSectorsOf(GaiaProjectGame game, string playerId);
/// <summary>
/// Whether a mine in this sector is the player's first there (LF p.14): a space sector not among their colonized sectors,
/// or a deep space sector tile not among DeepSpaceSectorsOf; never an interspace tile, which is no sector.
/// </summary>
public static bool IsANewSectorFor(GaiaProjectGame game, PlayerInGame player, string sectorId);
```

  - `GetPointsForBuildingStructure`: for `BuildingType.ResearchLab` under `PointsPerResearchLab4`, 4 VP. For a mine under `PointsPerNewPlanetType3`, 3 VP when not `onSharedPlanet` and the planet type is not among the player's `KnownPlanetTypes`; under `PointsPerNewSector3`, 3 VP when `sectorId` is given and `IsANewSectorFor`. All three with the source `"Scoring tile"`. The method runs before the mine's effects are applied, so the player's state is still what it was before the mine.
  - `ColonizePlanetActionHandler` and `PlaceLostPlanetActionHandler` pass the target space's `SectorId`; the upgrade handler and the artifact's handler are not touched (the first has no mine, the second no sector).
  - `DeepSpaceSectorsColonizedBy` becomes the count of `DeepSpaceSectorsOf`: one reading of "colonized", and slice 4f's tests of it stay as they are.
  - `AutomaRules.PassVp`: `PointsPerResearchLab4 => (4, 8)`, `PointsPerNewSector3 => (3, 6)`, `PointsPerNewPlanetType3 => (4, 6)`.

- [ ] **Step 1: Add the checklist rows:**

```markdown
| LF-TILE-06 | Round tile: 4 VP for each upgrade to a research lab | LF p.14; LF art Boards/ScoringTiles/RNDlab.webp | tested |
| LF-TILE-07 | Round tile: 3 VP for each mine built in a space sector or a deep space sector the player had not colonized before; interspace tiles are no sectors | LF p.14; LF art Boards/ScoringTiles/RNDsec.webp | tested |
| LF-TILE-08 | Round tile: 3 VP for each mine built on a planet type the player had not colonized before | LF p.14; LF art Boards/ScoringTiles/RNDtyp.webp | tested |
| LF-TILE-09 | When the Automa passes it scores the VP printed at the top of a new round tile, for rounds 1 to 3 and 4 to 6: 4 and 8 (research lab), 3 and 6 (sector), 4 and 6 (planet type) | LF art Boards/ScoringTiles | tested |
| LF-TILE-10 | An asteroid or a protoplanet held through an artifact is a planet type for the round tile about new planet types, and belongs to no sector | LF p.15 | tested |
```

- [ ] **Step 2: Write the failing tests** (`NewRoundTileTests.cs`; the game is `TileSteps.Start()` with the tile put on round 1 by `ScoringSteps.WithRoundTile`; a mine built "for real" is a `ColonizePlanetAction` with 20 ore and 10 credits given; each test states the Terrans' VP before and after the one move):

```csharp
[Fact][Trait("Rule", "LF-TILE-06")] public void TheLabTileScoresFourVpForAnUpgradeToAResearchLab()
// a trading station put on 1-7, then UpgradeTo("1-7", ResearchLab): +4 VP. A second game: the mine on 3-16 upgraded to a
// trading station: +0 VP
[Fact][Trait("Rule", "LF-TILE-06")] public void TheLabOfASpaceshipsFreeUpgradeScoresToo()
// a trading station on 1-7, a shuttle on the Twilight, power 0, 0, 3 and 2 ore: ShipActionAction for the Twilight's space
// 2, then the upgrade it owes to a research lab: +4 VP on the upgrade
[Fact][Trait("Rule", "LF-TILE-07")] public void TheSectorTileScoresAMineInANewSpaceSector()
// the Terrans' mines are in sectors 1 and 3: a mine for real on 4-0 (sector 4): +3 VP. A second game with a mine put on
// 4-4 first (sector 4 colonized): +0 VP
[Fact][Trait("Rule", "LF-TILE-07")] public void TheSectorTileScoresAMineInANewDeepSpaceSector()
// a mine for real on the asteroids 12b-1 (3 spaces: their 1 Q.I.C.): +3 VP. A second game with a mine put on 11a-1, then a
// mine for real on the protoplanet 11a-0 of the same tile: +6 VP, the protoplanet's (LF p.10), and nothing from the tile
[Fact][Trait("Rule", "LF-TILE-07")] public void AnInterspaceTileIsNoSector()
// a mine for real on the asteroids I2-0: +0 VP
[Fact][Trait("Rule", "LF-TILE-07")] public void TheLostPlanetIsAMineInTheSectorOfItsSpace()
// ScoringSteps.TerransTakeTheLostPlanet(g, "12b-0") (deep space tile 12, not colonized): the Terrans gain 3 VP over the
// whole helper (its research steps score nothing in this round). A second game on 3-14 (sector 3, colonized): 0 VP
[Fact][Trait("Rule", "LF-TILE-07")] public void TheSectorTileScoresOnlyInItsRound()
// TileSteps.Start(s => s.RoundScoringTiles = <Boards.LostFleetRoundTiles with PointsPerNewSector3 in place of the second>):
// in round 1 the mine for real on 4-0 gives 0 VP
[Fact][Trait("Rule", "LF-TILE-08")] public void ThePlanetTypeTileScoresAMineOnANewType()
// a mine for real on 4-0 (Titanium, new to the Terrans): +3 VP; in a second game on the asteroids I2-0: +3 VP; in a third,
// with a mine put on 3-10 (Titanium) first, the mine on 4-0: +0 VP
[Fact][Trait("Rule", "LF-TILE-08")] public void TheLostPlanetIsAPlanetType()
// TerransTakeTheLostPlanet(g, "3-14"): the Terrans gain 3 VP over the whole helper
[Fact][Trait("Kind", "Other")] public void TheLantidsSharedMineIsNoNewType()
// the author's call 6: RuleGame.StartLostFleet(Race.Lantids, Race.Xenos).SkipSetupWithDefaults() (the Lantids on 1-7 and
// 3-16, the Xenos' mine on the Desert planet 3-18 next to 3-16), the type tile on round 1: the Lantids' mine beside the
// Xenos' on 3-18 gives 0 VP
[Fact][Trait("Kind", "Other")] public void AMineNewInBothWaysScoresTheTileOnce()
// the sector tile on round 1: the mine for real on 4-0 is in a new sector and on a new type: +3 VP, not 6
[Theory][Trait("Rule", "LF-TILE-09")]
[InlineData(RoundScoringTileType.PointsPerResearchLab4, 4, 8)]
[InlineData(RoundScoringTileType.PointsPerNewSector3, 3, 6)]
[InlineData(RoundScoringTileType.PointsPerNewPlanetType3, 4, 6)]
public void TheAutomaScoresThePrintedVpOfANewRoundTile(RoundScoringTileType tile, int early, int late)
// AutomaRules.PassVp(tile, round) is early for rounds 1, 2 and 3 and late for rounds 4, 5 and 6
[Fact][Trait("Rule", "LF-TILE-10")] public void AnArtifactsMineScoresTheTypeTileAndNoSector()
// TileSteps.Start(s => s.Artifacts = new[] { ArtifactType.AsteroidMine, ArtifactType.ProtoplanetMine }), the Terrans' shuttle
// on the Twilight, power 4, 4, 0. The type tile on round 1: ExamineArtifactAction for AsteroidMine gives 7 + 3 VP. A second
// game with the sector tile: 7 VP. A third with the type tile and a mine put on I2-0 first (asteroids colonized): 7 VP
```

  In `CatalogTests.ALostFleetGameAddsTheNewTiles` one more row, `[InlineData(typeof(RoundScoringTileType), 13)]`. In `Engine.Test`'s `AutomaRuleDataTests.RoundTileVpWhenPassing` the same three rows as the theory above.

- [ ] **Step 3:** Run `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "FullyQualifiedName~NewRoundTileTests"`: FAIL (compile error).
- [ ] **Step 4:** Implement.
- [ ] **Step 5:** Run `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "Status!=KnownBug"`, `timeout 30m dotnet test ./Backend/Test/Engine.Test/ --filter "Category!=LocalSupabase"`, `timeout 30m dotnet test ./Backend/Test/Server.Test/` (twice), `cd Frontend/Web && pnpm check`: all PASS, 0 errors. Read the three members of `enums.ts` back against the C# side and `ls` the three pictures in `Boards/ScoringTiles/`; say in the report that you did.
- [ ] **Step 6: Commit**

```bash
git add Backend Frontend/Web/src
git commit -m "feat: the three new round scoring tiles" -m "4 VP for a research lab, 3 VP for a mine in a sector not colonized before (space or deep space, never interspace), 3 VP for a mine on a new planet type; the Automa scores their printed VP when it passes." -m "<co-author line>"
```

---

### Task 5: The three new final scoring tiles, and the neutral player's 6 planet types

**Commit rule:** commit on `feat/lost-fleet-new-tiles` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

Follow the `api-contract` skill: both sides of the contract in this task's commit (`FinalScoringTileType` gains three members the website reads).

**Files:**
- Modify: `Backend/Libraries/Engine/Enums/FinalScoringTileType.cs`; `Logic/Utils/PointUtils.cs`; `Logic/GameManager.cs` (`UpdateFinalScorings`, `ObjectiveNoun`); `Logic/LostFleet/LostFleetRules.cs`; `Logic/Board/Map/MapService.cs` and `Logic/Automa/AutomaSelection.cs` (the distance); `Logic/Automa/AutomaChoices.cs` (a comment)
- Modify: `Frontend/Web/src/lib/dto/enums.ts`, `src/lib/game-page/game-board/scoring-board/scoring-track/FinalScoringTrack.svelte`
- Modify: `Backend/Test/Rules.Test/CHECKLIST.md`, `LostFleet/CatalogTests.cs`, `LostFleet/TileSteps.cs`; Create: `Backend/Test/Rules.Test/LostFleet/NewFinalTileTests.cs`

**Interfaces:**
- Consumes: Task 4 (`DeepSpaceSectorsOf`); slice 4f's `ArtifactRules.PlanetOf(ArtifactType)` and `PlayerState.Artifacts` (null until the first); `BuildingUtils.IsLantidsMineOnAnotherPlayersPlanet(player, hex)`; `ScoringSteps.SkipToLastRound`, `WithFinalTiles`, `EmptyResources`, `ExpectNoResearchScoring`, `PlayGameEnd`, `ExpectGameEndVp`.
- Produces: the three members of the table "The three final scoring tiles", appended in that order with `[ComponentSet(ComponentSet.LostFleet)]` and their `[Description]`; the same three names in `enums.ts` and their pictures in `finalScoringTileNames`; and

```csharp
// MapService: the formula AutomaSelection.Distance has today, which now calls this one
/// <summary>The number of spaces from one space to another, as range counts them: 1 for neighbours.</summary>
public static int Distance(Hex a, Hex b);

// LostFleetRules
/// <summary>
/// The asteroids a player has colonized (LF p.15): the asteroid spaces holding a structure of theirs, the Lantids' mine
/// beside another player's left out, and one more for the asteroid artifact.
/// </summary>
public static int AsteroidsColonizedBy(GaiaProjectGame game, PlayerInGame player);
/// <summary>
/// The spaces from the player's planetary institute to the farther of their academies (LF p.15); 0 without the institute
/// or without an academy.
/// </summary>
public static int InstituteToAcademyDistance(GaiaProjectGame game, string playerId);

// PointUtils: the one count and the one ranking of the final scoring; GameManager.UpdateFinalScorings keeps no copy
public static int CountElements(FinalScoringTileType type, PlayerInGame player, GaiaProjectGame game);
/// <summary>
/// 18, 12, 6 and 0 VP by count, tied entries sharing the VP of their ranks (RB p.18), in the order of the ranks. An entry
/// that scores nothing on the tile (the distance tile with a count of 0, LF p.15) gets 0 VP whatever its rank.
/// </summary>
public static List<FinalScoringState.PlayerState> Rank(FinalScoringTileType type, IReadOnlyList<(string PlayerId, int Count)> counts);

// Rules.Test/LostFleet/TileSteps.cs
/// <summary>
/// A game of Start() played to round 6 (ScoringSteps.SkipToLastRound) with the final tiles tile and Satellites (nobody
/// has a satellite: the neutral player's 8 win that tile and the two players share 12 + 6, 9 VP each), then arranged,
/// checked with ExpectNoResearchScoring, its resources emptied and ended (PlayGameEnd): the game and the VP each race
/// gained at the end.
/// </summary>
public static (RuleGame G, Dictionary<Race, int> Vp) EndWith(FinalScoringTileType tile, Action<RuleGame> arrange);
```

  - `PointUtils.CountElements` (public, with the game): the cases it has, slice 4f's additions included, and `Asteroids => LostFleetRules.AsteroidsColonizedBy`, `DeepSpaceSectors => LostFleetRules.DeepSpaceSectorsColonizedBy`, `InstituteToAcademyDistance => LostFleetRules.InstituteToAcademyDistance`. All three read the board, so the Automa is counted as a person is.
  - `GameManager.UpdateFinalScorings` (the running display) and `PointUtils.ProcessFinalScoring` (the end of the game, which adds the neutral player with fewer than 3 players) both call `CountElements` and `Rank`; the local copies of the count and of the ranking in `GameManager` go. Their results for the six base tiles are what they are today: the base rule tests of `Scoring/FinalScoringTests.cs`, 4f's `ArtifactMineTests` and the recordings are the proof. `ProcessFinalScorings(game)` keeps its name, signature and result (4f's `ArtifactMineTests` calls it); `GetGhostPlayerCount` takes the game, for its expansion.
  - The neutral player's count takes the game's expansion: 3 for `Asteroids`, 3 for `DeepSpaceSectors`, 8 for `InstituteToAcademyDistance`, and for `KnownPlanetTypes` 6 in a Lost Fleet game, 5 in a base game.
  - `GameManager.ObjectiveNoun`: "asteroid" / "asteroids", "deep space sector" / "deep space sectors", "space from the institute to an academy" / "spaces from the institute to an academy".
  - `AutomaChoices.PreferForFinalTile` gains a comment and nothing else: for a new tile it prefers nothing until slice 8.

- [ ] **Step 1: Add the checklist rows:**

```markdown
| LF-TILE-11 | Final tile: most asteroids colonized, the asteroid artifact counting as one; the neutral player ranks at 3 | LF p.15; LF art Boards/FinalScoring/FINast.webp | tested |
| LF-TILE-12 | Final tile: most deep space sectors with at least one colonized planet, the Lost Planet counting as one; the neutral player ranks at 3 | LF p.15; LF art Boards/FinalScoring/FINdsp.webp | tested |
| LF-TILE-13 | Final tile: the longest distance, counted as range, from the player's planetary institute to one of their academies; the neutral player ranks at 8 | LF p.15; LF art Boards/FinalScoring/FINdst.webp | tested |
| LF-TILE-14 | A player without a planetary institute or without an academy scores nothing on the distance tile | LF p.15 | tested |
| LF-TILE-15 | In a Lost Fleet game the neutral player ranks at 6 on the final tile for planet types | LF p.3; LF art Boards/FinalScoring/FINtypLF.webp | tested |
```

- [ ] **Step 2: Write the failing tests** (`NewFinalTileTests.cs`; every game is `TileSteps.EndWith(tile, arrange)`, structures put with `PlaceBuilding`; "Terrans a, Xenos b" below are the VP `ExpectGameEndVp` expects, the tile's VP plus the 9 of the satellites tile):

```csharp
[Fact][Trait("Rule", "LF-TILE-11")] public void TheAsteroidTileRanksAgainstTheNeutralPlayersThree()
// the Terrans' mines on I2-0, I6-0, 11a-1 and 12b-1 (4 asteroids): Terrans 18 + 9, Xenos (third) 6 + 9. On I2-0 and I6-0
// only (2): Terrans 12 + 9. On I2-0, I6-0 and 11a-1 (3, tied with the neutral player): Terrans 15 + 9. A mine on the
// protoplanet I4-0 added to the last game changes nothing
[Fact][Trait("Rule", "LF-TILE-11")] public void TheAsteroidArtifactIsAnAsteroidColonized()
// mines on I2-0 and I6-0 and the Terrans' Artifacts set to [AsteroidMine] (Edit; LF p.15): 3 asteroids, Terrans 15 + 9
[Fact][Trait("Kind", "Other")] public void TheLantidsSharedMineOnAsteroidsIsNotTheirs()
// the author's call 3: RuleGame.StartLostFleet(Race.Lantids, Race.Xenos).SkipSetupWithDefaults(), a mine of the Xenos
// put on I2-0 and the Lantids' mine built beside it for real (I2-0 is next to 3-16): LostFleetRules.AsteroidsColonizedBy
// is 1 for the Xenos and 0 for the Lantids
[Fact][Trait("Rule", "LF-TILE-12")] public void TheDeepSpaceTileRanksAgainstTheNeutralPlayersThree()
// mines on 11a-1, 12b-1, 13a-1 and 14b-2 (4 tiles): Terrans 18 + 9, Xenos 6 + 9. On 11a-0, 11a-1, 12b-1 and I2-0 (three
// deep space planets on 2 tiles, and an interspace tile): Terrans 12 + 9. On 11a-1, 12b-1 and 13a-1 (3): Terrans 15 + 9
[Fact][Trait("Rule", "LF-TILE-12")] public void TheLostPlanetColonizesItsDeepSpaceSector()
// TileSteps.Start() in round 1: a mine put on 11a-1, then ScoringSteps.TerransTakeTheLostPlanet(g, "12b-0"):
// PointUtils.CountElements(FinalScoringTileType.DeepSpaceSectors, <the Terrans>, g.Game) is 2
[Fact][Trait("Rule", "LF-TILE-13")] public void TheDistanceTileRanksAgainstTheNeutralPlayersEight()
// the Terrans' planetary institute on 3-16 and an academy on 4-0 (1 space) in each game. The other academy on
// 6outlined-14 (9 spaces): Terrans 18 + 9. On 7outlined-12 (7): Terrans 12 + 9. On 2-0 (8, tied): Terrans 15 + 9. The
// farther academy counts, not the nearer, nor the sum
[Fact][Trait("Rule", "LF-TILE-14")] public void WithoutTheStructuresTheDistanceTileScoresNothing()
// in the three games above the Xenos, without an institute, gain 0 + 9 (not the 6 of the third rank). The Terrans with
// the institute on 3-16 and no academy: 0 + 9, as with two academies and no institute. Nobody with any: both 0 + 9
[Fact][Trait("Rule", "LF-TILE-15")] public void TheNeutralPlayerHasSixPlanetTypesInALostFleetGame()
// KnownPlanetTypes: the Terrans' Terra and mines put, in order, on 6outlined-15 (Desert), 3-12 (Ice), 4-0 (Titanium),
// 1-17 (Volcanic), 3-6 (Gaia), I2-0 (asteroids). The first five (6 types, tied with the neutral player): Terrans 15 + 9;
// all six (7): Terrans 18 + 9; the first four (5): Terrans 12 + 9. The base game's 5 is SCORE-FINAL-03, which stays green
[Fact][Trait("Kind", "Other")] public void TheRunningDisplayRanksAsTheEndDoes()
// TileSteps.Start() with the final tiles Asteroids and InstituteToAcademyDistance (ScoringSteps.WithFinalTiles), the
// Terrans' mine built for real on I2-0 and the turn ended: the board's FinalScoring1 has the Terrans at count 1 with 18
// VP and the Xenos at 0 with 12; FinalScoring2 has both at count 0 with 0 VP (the running display, which GameManager
// refreshes after a move, has no neutral player)
```

  In `CatalogTests.ALostFleetGameAddsTheNewTiles` one more row, `[InlineData(typeof(FinalScoringTileType), 9)]`.

- [ ] **Step 3:** Run `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "FullyQualifiedName~NewFinalTileTests"`: FAIL (compile error).
- [ ] **Step 4:** Implement.
- [ ] **Step 5:** Run `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "Status!=KnownBug"`, `timeout 30m dotnet test ./Backend/Test/Engine.Test/ --filter "Category!=LocalSupabase"`, `timeout 30m dotnet test ./Backend/Test/Server.Test/` (twice; every recording replays unchanged: the running display of a stored game ranks as before), `cd Frontend/Web && pnpm check`: all PASS, 0 errors. Read the three members of `enums.ts` back against the C# side and `ls` the three pictures in `Boards/FinalScoring/`; say in the report that you did.
- [ ] **Step 6: Commit**

```bash
git add Backend Frontend/Web/src
git commit -m "feat: the three new final scoring tiles" -m "Most asteroids, most deep space sectors, the longest distance from the institute to an academy, each with its neutral player; the planet-type tile's neutral player has 6 types in a Lost Fleet game. The final scoring counts and ranks in one place." -m "<co-author line>"
```

---

### Task 6: The asteroid minimum

**Commit rule:** commit on `feat/lost-fleet-new-tiles` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

**Files:**
- Modify: `Backend/Libraries/Engine/Logic/Board/BoardRandomizer.cs`, `Logic/Board/Map/MapService.cs`, `LostFleetMapBuilder.cs`, `Commands/DictatedSetupValidator.cs`
- Modify: `Backend/Test/Rules.Test/CHECKLIST.md` (the row LF-MAP-12), `Variants/DictatedSetupTests.cs`; Create: `Backend/Test/Rules.Test/LostFleet/AsteroidMinimumTests.cs`

**Interfaces:**
- Consumes: Task 5 (`FinalScoringTileType.Asteroids`); `Boards.LostFleet(2)` and `(1)`.
- Produces:

```csharp
// LostFleetMapBuilder
internal const int MinimumAsteroids = 6;                 // LF p.4
internal const string TileTurnedForAsteroids = "16";     // LF p.4
/// <param name="atLeastSixAsteroids">The final scoring tile for the most asteroids is in play (LF p.4): a drawn board
/// with fewer than 6 asteroids has its tile 16 turned to its other side, in its place and its turn. A dictated map is
/// never turned.</param>
public static List<Hex> CreateHexes(MapService.MapShapeData shape, IReadOnlyCollection<MapService.SectorData> faces, DictatedMap dictated = null, bool atLeastSixAsteroids = false);

// MapService
public MapService(int nPlayers, MapShape mapShape, DictatedMap dictatedMap = null, bool atLeastSixAsteroids = false);
/// <summary>The asteroids a dictated map lays: those of its deep space faces and of its interspace tiles.</summary>
public static int AsteroidsOf(MapShape mapShape, DictatedMap dictatedMap);
```

  - `BoardRandomizer.Randomize` draws the rounds (the scoring tiles) before the map, and gives the map `atLeastSixAsteroids` when one of the two final tiles is `Asteroids`. Nothing else of the order changes, and nothing changes for a base game, whose final tiles never hold it.
  - The draw of the final tiles, when they are not dictated and the map is: with `MapService.AsteroidsOf` below 6 the two are drawn from the tiles in play without `Asteroids` (the author's call 10).
  - `DictatedSetupValidator.Validate`, right after `ValidateMap` (it needs a legal map): when the setup names a map and its `FinalScoringTiles` hold `Asteroids` and `AsteroidsOf` is below 6: `The dictated map holds {n} asteroids: the final scoring tile for the most asteroids needs at least 6.`

- [ ] **Step 1:** In `CHECKLIST.md` the row `LF-MAP-12` goes from `not-implemented` to `tested`, its wording unchanged.
- [ ] **Step 2: Write the failing tests** (`AsteroidMinimumTests.cs`; a game "created" is `RuleGame.Create(command, "P1")` with a Lost Fleet command of 2 players as the private `Create(DictatedSetup)` of slice 4e's `BoardsSetupTests` builds one, a solo game as its `SoloGames()` does; `Asteroids(g)` counts the spaces of the map whose planet is asteroids; `Side(g)` is the last letter of the sector id of the map's tile 16):

```csharp
[Fact][Trait("Rule", "LF-MAP-12")] public void WithTheAsteroidTileTheBoardHoldsAtLeastSixAsteroids()
// 200 games created with Setup = { FinalScoringTiles = { Asteroids, GaiaPlanets } } and no map: Asteroids(g) is 6 or more
// in every one; in every game whose map holds the faces 12a and 15a tile 16 lies on side b, and at least one such game is
// seen; in the other games both sides of tile 16 are seen. 60 solo games created the same way: 6 or more in every one
[Fact][Trait("Rule", "LF-MAP-12")] public void WithoutTheAsteroidTileTile16KeepsItsDrawnSide()
// 200 games created with FinalScoringTiles = { GaiaPlanets, Satellites }: at least one has exactly 5 asteroids (the faces
// 12a, 15a and 16a), and none has fewer
[Theory][Trait("Rule", "LF-MAP-12")]
[InlineData("16a")][InlineData("16b")]
public void TurningTile16AlwaysReachesSix(string tile16)
// every one of the 32 choices of sides for the tiles 11 to 15, as Boards.LostFleet(2) with its DeepSpace replaced (the
// turns kept): MapService.AsteroidsOf(MapShape.LostFleet2P, map) with 16b is 7, 8 or 9; with 16a it is 5 exactly for the 8
// choices that hold 12a and 15a, and 6 or 7 for the others (the asteroids per side are in "The rules of this part")
[Fact][Trait("Kind", "Other")] public void ADictatedMapIsNeverTurned()
// the author's call 10. The map of Boards.LostFleet(2) with the faces 11a, 12a, 13a, 14a, 15a, 16a (5 asteroids). With
// FinalScoringTiles = { GaiaPlanets, Satellites } dictated: created, tile 16 on side a, 5 asteroids. With the final tiles
// not dictated, 60 games: none has Asteroids among its final tiles, each has tile 16 on side a. Boards.LostFleet(2) itself
// (8 asteroids) with { Asteroids, GaiaPlanets }: created as dictated
```

  In `DictatedSetupTests.IllegalSetups` one row: the 5-asteroid map above with `FinalScoringTiles = { Asteroids, GaiaPlanets }` (`LostFleetOptions()`, 2): "needs at least 6".

- [ ] **Step 3:** Run `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "FullyQualifiedName~AsteroidMinimumTests"`: FAIL (compile error: `AsteroidsOf`).
- [ ] **Step 4:** Implement.
- [ ] **Step 5:** Run `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "Status!=KnownBug"` (the setup tests of the base game and LF-MAP-01 to 09 with it), `timeout 30m dotnet test ./Backend/Test/Engine.Test/ --filter "Category!=LocalSupabase"`, `timeout 30m dotnet test ./Backend/Test/Server.Test/`: all PASS.
- [ ] **Step 6: Commit**

```bash
git add Backend
git commit -m "feat(engine): at least six asteroids with the final tile for the most asteroids" -m "The scoring tiles are drawn before the map; a drawn board with fewer than 6 asteroids has its deep space tile 16 turned over. A dictated map is never turned: it is refused with that tile, and the tile is left out of a draw for it." -m "<co-author line>"
```

---

### Task 7: The six new advanced tech tiles, and the draws of a Lost Fleet game

**Commit rule:** commit on `feat/lost-fleet-new-tiles` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

Follow the `api-contract` skill: both sides of the contract in this task's commit (`AdvancedTechnologyTileType` gains six members the website reads).

**Files:**
- Modify: `Backend/Libraries/Engine/Enums/AdvancedTechnologyTileType.cs`; `Logic/ActionHandlers/Rounds/ChooseTechnologyTileActionHandler.cs`, `ColonizePlanetActionHandler.cs`, `ShipActionHandler.cs`; `Logic/Utils/PointUtils.cs`
- Modify: `Frontend/Web/src/lib/dto/enums.ts`, `src/lib/game-page/game-board/AdvancedTechnologyTile.svelte`, `src/lib/utils/localization.ts`
- Modify: `Backend/Test/Rules.Test/CHECKLIST.md`, `LostFleet/CatalogTests.cs`, `LostFleet/TileSteps.cs`, `Variants/DictatedSetupTests.cs`; Create: `Backend/Test/Rules.Test/LostFleet/NewAdvancedTileTests.cs`, `NewTilesDrawTests.cs`

**Interfaces:**
- Consumes: Tasks 2, 4 and 5 (`DeepSpaceSectorsColonizedBy`, `AsteroidsColonizedBy` and the members whose draws Step 2 checks); `ShipActions` (a space's `Cost.Qic`); `TechSteps.PutOnBoard`, `Advanced`, `GiveAdvancedTile`, `Covered`.
- Produces: the six members of the table "The six advanced tech tiles", appended in that order, each with `[ComponentSet(ComponentSet.LostFleet)]` and its `[Description]`; the same six names in `enums.ts`, their pictures in `advancedTileImages`, their texts in `advancedTiles` of `localization.ts`; and

```csharp
// PointUtils: the two lines ColonizePlanetActionHandler has for the round's tile, with the advanced tile beside them
/// <summary>What nSteps terraforming steps score for the player now: 2 VP each under the round's tile (RB p.24), then 2 VP each with the advanced tile (LF art ADVter). The round tile's gain keeps its source "Scoring tile"; the advanced tile's has "Advanced tile".</summary>
public static List<PointsGain> GetPointsForTerraformingSteps(string playerId, int nSteps, GaiaProjectGame game);

// Rules.Test/LostFleet/TileSteps.cs
/// <summary>
/// The Terrans take an advanced tile for real and the VP of that choice are returned: the tile put above an area
/// (TechSteps.PutOnBoard), their token at level 4 there (Edit), then slice 4f's shared step
/// TechSteps.ReadyForATileAfterAnUpgrade(g, Race.Terrans, "1-7", points) (the standard tile TechSteps.Covered and a
/// federation token green side up given, a trading station put on 1-7 and upgraded to a research lab for real, the power
/// offers accepted, the tile choice pending, the VP set to points), then TechSteps.Advanced(tile) chosen. The research
/// step the tile owes is left pending.
/// </summary>
public static int TakeAdvancedTile(RuleGame g, AdvancedTechnologyTileType tile);
```

  - `ChooseTechnologyTileActionHandler`, among the immediate gains of an advanced tile: `Immediate6PointsPerBigBuilding`: 6 x (the planetary institute and the academies the player has); `Immediate4PointsPerDeepSpaceSector`: 4 x `DeepSpaceSectorsColonizedBy`. They hold wherever the tile lay, a research area or the extension.
  - `PointUtils.GetPointsUponPassing`: `Pass2PointsPerAsteroid`: 2 x `AsteroidsColonizedBy`; `Pass2PointsPerDeepSpaceSector`: 2 x `DeepSpaceSectorsColonizedBy` (source `"Advanced tile"`, as the three it has).
  - `ColonizePlanetActionHandler` adds `GetPointsForTerraformingSteps(Player.Id, nSteps, game)` in place of its own lines: the number of steps is the one it has (free steps included; 0 for a Gaia planet, for asteroids and for the Lantids' shared mine). The call stands where the round tile's gain is added today, after the protoplanet's 6 VP and before `HexColonizedEffect`, and the round tile's gain keeps its source text `"Scoring tile"`, the advanced tile's following it: a recorded base game with the terraforming tile logs exactly what it logs today, and no recording is re-recorded.
  - `ShipActionHandler.HandleImpl`, right after the action token: when the space's cost holds Q.I.C. and the player has `Passive4PointsPerQicAction`, `PointsGain(4, "Advanced tile")`. (The research board of a Lost Fleet game has no Q.I.C. action since slice 4c, and a base game never holds the tile: `QicActionHandler` is not touched.)

- [ ] **Step 1: Add the checklist rows:**

```markdown
| LF-TILE-16 | Advanced tile: when passing, 2 VP for each asteroid colonized, the asteroid artifact counting as one | LF p.15; LF art Boards/TechTiles/ADVastP.webp | tested |
| LF-TILE-17 | Advanced tile: 6 VP at once for each planetary institute and academy | LF p.15; LF art Boards/TechTiles/ADVpiaV.webp | tested |
| LF-TILE-18 | Advanced tile: 4 VP at once for each deep space sector in which the player has colonized at least one planet | LF p.15; LF art Boards/TechTiles/ADVdspV.webp | tested |
| LF-TILE-19 | Advanced tile: when passing, 2 VP for each deep space sector in which the player has colonized at least one planet | LF art Boards/TechTiles/ADVdspP.webp | tested |
| LF-TILE-20 | Advanced tile: 4 VP each time the player uses a Q.I.C. action | LF art Boards/TechTiles/ADVact.webp | tested |
| LF-TILE-21 | Advanced tile: 2 VP for each terraforming step, however it is taken | LF art Boards/TechTiles/ADVter.webp | tested |
| LF-TILE-22 | The new round boosters, round scoring tiles, final scoring tiles and advanced tech tiles are shuffled in with those of the base game; a base game uses none of them | LF p.3 | tested |
```

- [ ] **Step 2: Write the failing tests.** `NewAdvancedTileTests.cs` (the game is `TileSteps.Start()`; a tile is taken with `TileSteps.TakeAdvancedTile` or, for the tiles that work afterwards, given with `TechSteps.GiveAdvancedTile(g, Race.Terrans, tile)`; structures are put with `PlaceBuilding`):

```csharp
[Fact][Trait("Rule", "LF-TILE-17")] public void SixVpForEachInstituteAndAcademy()
// the planetary institute on 3-16 and an academy on 4-15: TakeAdvancedTile(Immediate6PointsPerBigBuilding) is 12. With the
// other academy on 3-12 too: 18. With neither (the mine on 3-16 and the research lab the helper builds on 1-7): 0, and the tile is theirs all the same
[Fact][Trait("Rule", "LF-TILE-18")] public void FourVpForEachDeepSpaceSectorColonized()
// mines on 11a-0, 11a-1, 12b-1 and I2-0 (two deep space tiles): TakeAdvancedTile(Immediate4PointsPerDeepSpaceSector) is 8
[Fact][Trait("Rule", "LF-TILE-19")] public void PassingScoresTwoVpForEachDeepSpaceSectorColonized()
// the tile given, mines on 11a-1, 12b-1 and 13a-1: TileSteps.PassingVp is 6
[Fact][Trait("Rule", "LF-TILE-16")] public void PassingScoresTwoVpForEachAsteroidColonized()
// the tile given, mines on I2-0, 12b-1 and the protoplanet I4-0: PassingVp is 4
[Fact][Trait("Rule", "LF-TILE-16")] public void TheAsteroidArtifactCountsForTheAsteroidTile()
// as above with the Terrans' Artifacts set to [AsteroidMine] (Edit): PassingVp is 6
[Fact][Trait("Rule", "LF-TILE-20")] public void AQicActionScoresFourVp()
// the tile given (the Terrans own 1 standard tile, the covered one), a shuttle on the T F Mars, 2 Q.I.C.: ShipActionAction
// for the T F Mars' space 1 (2 VP and 1 VP per standard tile, LF p.13): +7 VP, 3 of the space and 4 of the tile
[Fact][Trait("Rule", "LF-TILE-20")] public void OnlyAQicActionScoresTheTile()
// the author's call 7, the tile given in both games. A shuttle on the Eclipse, power 0, 0, 3 and 2 knowledge: the
// Eclipse's space 2 (power and knowledge): +0 VP. A second game: a mine for real on 12b-1, its range paid with 1 Q.I.C.: +0 VP
[Fact][Trait("Rule", "LF-TILE-21")] public void EachTerraformingStepScoresTwoVp()
// the tile given, 20 ore and 10 credits: a mine for real on 4-0 (Titanium, 2 steps for the Terrans: RB p.12): +4 VP. A
// second game with a mine put on 5outlined-0, then a mine for real on the protoplanet I4-0 (3 steps, LF p.10): +12 VP, 6
// of the tile and 6 of the protoplanet. A third game: a mine for real on the asteroids I2-0 (no step): +0 VP
[Fact][Trait("Rule", "LF-TILE-21")] public void FreeStepsScoreToo()
// the tile given, TempTerraformationSteps set to 1 (Edit, as NewPlanetsTests.FreeStepsCountOnAProtoplanet gives free
// steps), 4 ore and 2 credits: the mine for real on 4-0 is paid (1 step of 3 ore, then the mine) and still scores +4 VP
```

  `NewTilesDrawTests.cs`:

```csharp
[Fact][Trait("Rule", "LF-TILE-22")] public void ALostFleetGameDrawsFromTheBaseAndTheNewTilesTogether()
// 100 Lost Fleet games of 2 players created without a setup (RuleGame.Create): each has 5 different boosters, 6 different
// round tiles, 2 different final tiles and 7 different advanced tiles (six areas and the extension), all in the Lost
// Fleet game's catalog; over the 100 games each of the 16 new members is seen at least once, and so is a base member of
// each of the four kinds; the extension holds a new advanced tile in at least one game (slice 4e's draw, owed to this slice)
[Fact][Trait("Rule", "LF-TILE-22")] public void ANewAdvancedTileCanLieOnTheExtension()
// RuleGame.StartLostFleet(s => s.ExtraAdvancedTile = Passive2PointsPerTerraformingStep, Terrans, Xenos): created; the
// extension holds that tile and none of the six areas does
[Fact][Trait("Rule", "LF-TILE-22")] public void ABaseGameDrawsNoNewTile()
// 60 base games of 2 players and 20 of 4 created without a setup: no booster of value 10 or more, no round tile of 10 or
// more, no final tile of 6 or more, no advanced tile of 15 or more; the stored document of one of them
// (GameDocumentSerializer.ToJson) is read back with the same tiles
```

  In `CatalogTests.ALostFleetGameAddsTheNewTiles` one more row, `[InlineData(typeof(AdvancedTechnologyTileType), 21)]`. In `DictatedSetupTests.IllegalSetups` one row: a base game whose six advanced tiles hold `Passive4PointsPerQicAction`: "is not one of the game's advanced tech tiles".

- [ ] **Step 3:** Run `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "FullyQualifiedName~NewAdvancedTileTests|FullyQualifiedName~NewTilesDrawTests"`: FAIL (compile error).
- [ ] **Step 4:** Implement.
- [ ] **Step 5:** Run `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "Status!=KnownBug"`, `timeout 30m dotnet test ./Backend/Test/Engine.Test/ --filter "Category!=LocalSupabase"`, `timeout 30m dotnet test ./Backend/Test/Server.Test/` (twice), `cd Frontend/Web && pnpm check`: all PASS, 0 errors. Read the six members of `enums.ts` back against the C# side and `ls` the six pictures in `Boards/TechTiles/`; say in the report that you did.
- [ ] **Step 6: Commit**

```bash
git add Backend Frontend/Web/src
git commit -m "feat: the six new advanced tech tiles" -m "VP at once for institutes and academies and for deep space sectors, VP on passing for asteroids and for deep space sectors, 4 VP for a Q.I.C. action, 2 VP for a terraforming step. A Lost Fleet game now draws all its tiles from the base and the new ones together." -m "<co-author line>"
```

---

### Task 8: The website shows the revised pictures in a Lost Fleet game

**Commit rule:** commit on `feat/lost-fleet-new-tiles` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

**Shared machine:** the local database is shared with the owner's other checkout, whose apps may be running on ports 5080 and 3000: never reset the database, never stop the stack, never kill a process you did not start; this checkout's apps run on 5090 (API) and 3010 (website), and the robot takes `WALK_API_URL=http://localhost:5090 WALK_APP_URL=http://localhost:3010`.

The pictures and the texts of the sixteen new tiles came with Tasks 2, 4, 5 and 7. What is left is the owner's decision on the three revised components: their old picture in a base game, their new one in a Lost Fleet game.

**Files:**
- Modify: `Frontend/Web/src/lib/utils/miscellanea.ts`; `src/lib/game-page/game-board/StandardTechnologyTile.svelte`, `AdvancedTechnologyTile.svelte`, `scoring-board/scoring-track/FinalScoringTrack.svelte`

**Interfaces:**
- Consumes: `getGamePageContext().store.game.expansion` (optional: missing in a base game), as `ResearchBoard.svelte` reads it; the three picture tables (Task 1).
- Produces:

```ts
// miscellanea.ts
/**
 * The picture of a tile in this game: the three components the Lost Fleet revises (LF p.3) have their revised picture,
 * the name followed by LF, in a Lost Fleet game; every other name, and every name in a base game, is returned as it is.
 */
export const tilePicture = (name: string, expansion: Expansion | undefined): string;   // 'TECtyp' | 'ADVtyp' | 'FINtyp' -> + 'LF'
```

  - The three components pass the name of their table through `tilePicture` with the game's expansion, read from the game page's state inside the component (`FinalScoringTrack.svelte` takes the context as the two others do): no caller passes anything new, so the log's icons and the flying sprites of the move animations follow the game they are drawn in (the spec).
  - No other component names a tile picture: `rg -n "Boards/(TechTiles|FinalScoring)" Frontend/Web/src` finds only these three.

- [ ] **Step 1:** Implement.
- [ ] **Step 2:** `cd Frontend/Web && pnpm check`: 0 errors. `cd Frontend/Web && pnpm build`: succeeds.
- [ ] **Step 3: Look at the real page once.** This checkout's apps on ports 5090 and 3010 (the `local-dev` skill), the two port variables in front of each command; every robot command is run one at a time as the Global Constraints say (a background task, `timeout 15m node <script>`). (a) `WALK_SETUP=scripts/fixtures/setups/base-2p.json timeout 15m node scripts/walk/walk.mjs` (a base game whose setup names the standard tile 2): on its Research tab the tile "1 Knw x planet type" shows `TECtyp.webp`. (b) A Lost Fleet game with the planet-type tiles named: copy `scripts/fixtures/setups/lost-fleet-2p.json` to the scratchpad, add `"finalScoringTiles":[2,7],"standardTiles":[2,0,1,3,4,5,6,7,8]` and set `"extraAdvancedTile":11`, and run `WALK_EXPANSION=lost-fleet WALK_SETUP=<that file> timeout 15m node scripts/walk/walk.mjs`: its Research tab shows `TECtypLF.webp`, its Scoring tab `FINtypLF.webp` on the first final track, `FINdsp.webp` on the second and `ADVtypLF.webp` on the extension; no picture of the page is broken. Read the pictures' addresses from the page (the walk's screenshots in `.walk/`, or the page's `img` elements), and say in the report what was seen. Two of the walk's live checks fail on `main` too: they are not this task's. Stop what you started; ports 5090 and 3010 free. If the apps cannot be started, say so: Task 9 looks at the same pages.
- [ ] **Step 4: Commit**

```bash
git add Frontend/Web/src
git commit -m "feat(web): the revised planet-type tiles in a Lost Fleet game" -m "The standard tile, the advanced tile and the final scoring tile about planet types show their revised picture in a Lost Fleet game and their old one in a base game, wherever they are drawn." -m "<co-author line>"
```

---

### Task 9: The robot uses the new booster and checks the tiles' pictures, and the recordings

**Commit rule:** commit on `feat/lost-fleet-new-tiles` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

**Shared machine:** the local database is shared with the owner's other checkout, whose apps may be running on ports 5080 and 3000: never reset the database, never stop the stack, never kill a process you did not start; this checkout's apps run on 5090 (API) and 3010 (website), and the robot takes `WALK_API_URL=http://localhost:5090 WALK_APP_URL=http://localhost:3010`.

**Files:** `scripts/walk/common.mjs`, `03-create.mjs`, `solo.mjs`; `scripts/fixtures/setups/lost-fleet-2p-tiles.json`, `lost-fleet-solo-tiles.json` (new); `.claude/skills/local-dev/SKILL.md`; under `Backend/Test/Server.Test`: the recordings `opening-2p-tiles-lost-fleet` and `solo-tiles-lost-fleet` added, each with its snapshot folders. **No existing recording is replaced** (after slice 4f they include `opening-2p-lost-fleet` as 4f's Task 7 recorded it again and `2p-artifact-lost-fleet`, unless 4f left them owed): this plan changes nothing a stored game shows, so each one must replay as it is. An existing recording that fails is a defect of this plan's code, to be fixed there, never re-recorded.

**Interfaces — produces:**
- The two fixtures, each the content of its base fixture as it is when this task starts (its faction, map, ship pieces, Economy tile and artifacts unchanged) with these keys added or replaced. Together they put all sixteen new tiles and the three revised pictures on a page:
  - `lost-fleet-2p-tiles.json` (from `lost-fleet-2p.json`): `"roundScoringTiles":[12,11,10,3,4,5],"finalScoringTiles":[7,8],"roundBoosters":[10,11,12,13,0],"advancedTiles":[15,16,17,18,19,20]`.
  - `lost-fleet-solo-tiles.json` (from `lost-fleet-solo-planets.json`): `"roundScoringTiles":[10,11,12,0,1,2],"finalScoringTiles":[6,2],"roundBoosters":[0,1,2,3,13],"standardTiles":[2,0,1,3,4,5,6,7,8],"advancedTiles":[15,16,17,18,19,20]`, and `"extraAdvancedTile":11` in place of its value. (Its map holds 8 asteroids: the asteroid tile is legal on it.)
- `common.mjs`, beside 4e's `checkBoardPieces` / `checkBoardPiecesOnPage` and 4f's `checkArtifacts` / `checkArtifactsOnPage` (follow the names and the shape 4f committed): `checkTiles(game, lostFleet, setup)`, the API part below (it throws on a miss and answers a line for the log), and `checkTilePicturesOnPage(p, game, lostFleet)`, the page part (an ERROR line on a miss), on the tabs "Map", "Research Board" and "Scoring Board" clicked by a dispatched event as `checkBoardPiecesOnPage` clicks them (only what is drawn counts). `03-create.mjs` and `solo.mjs` call them where they call 4f's two:
  - every `img` whose address holds `/Boards/` has loaded (`complete` and `naturalWidth > 0`) and no address holds `undefined`; a miss is an ERROR line naming the address;
  - in a Lost Fleet game no address ends with `TECtyp.webp`, `ADVtyp.webp` or `FINtyp.webp`, and when the game read back from the API holds the standard tile 2, the advanced tile 11 or the final tile 2, the page shows `TECtypLF.webp`, `ADVtypLF.webp` or `FINtypLF.webp`; in a base game no address holds `typLF`;
  - from the API: a base game holds no round booster above 9, no round tile above 9, no final tile above 5 and no advanced tile above 14; with a setup that names one of the four lists, the game holds that list in that order. Otherwise the script throws, as its other creation checks do.
  - It prints `tile pictures: <n> checked`.
- `solo.mjs`:
  - `WALK_BOOSTER=<n>` (a `RoundBoosterType` number): the player takes that booster whenever it is among those offered, in the setup and when passing; otherwise the first offered, as today. When the rounds begin the walk prints `walk:solo: booster <n>`, the booster the player holds.
  - `booster-action` joins the values of `WALK_PREFER`: "Use Round Booster" is chosen whenever it is offered, before the other preferences, and confirmed; the move it owes follows at once (among the hexes offered, the first whose `requiredQics` is 0 in the game read from the API, else the first offered; then Confirm), as the walk follows a ship action with its owed move. After the two moves the walk reads the game from the API: with `GaiaProjectActionGainPower` (13) the hex is a Gaia planet holding the player's Gaiaformer and the player's power tokens in the Gaia area are what they were before (an ERROR line otherwise). At the end it prints `walk:solo: booster actions: <n>`; `WALK_EXPECT_BOOSTER_ACTION=1`: the walk fails when that number is 0.
- `local-dev` ("Recordings and the walk") documents: the picture check; `WALK_BOOSTER`, `WALK_PREFER=booster-action` and `WALK_EXPECT_BOOSTER_ACTION=1` with the two printed lines; the two fixtures and what they name; the commands of games J and K below with the recordings that came from them.

- [ ] **Step 1:** Change the three scripts, add the two fixtures and the skill text.
- [ ] **Step 2:** `timeout 30m dotnet test ./Backend/Test/Server.Test/`: every case passes, the existing recordings included, before anything is recorded.
- [ ] **Step 3:** This checkout's apps on ports 5090 and 3010. Run, one at a time, each as the Global Constraints say (a background task, its limit in the command) and with `WALK_API_URL=http://localhost:5090 WALK_APP_URL=http://localhost:3010` in front:

```bash
WALK_SETUP=scripts/fixtures/setups/base-2p.json timeout 15m node scripts/walk/walk.mjs   # a base game: its picture check passes with the old pictures; not recorded
WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-2p-tiles.json timeout 15m node scripts/walk/walk.mjs   # game J: its 12 steps of the opening must pass (two of its live checks fail on main too)
WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-tiles.json WALK_AUTOMA_FACTION=11 WALK_START_HEXES=1-7,3-16 WALK_BOOSTER=13 WALK_PREFER=booster-action WALK_EXPECT_BOOSTER_ACTION=1 STEPS=8 timeout 15m node scripts/walk/solo.mjs   # game K: the booster's Gaia project on 1-10
WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-tiles.json WALK_AUTOMA_FACTION=11 WALK_START_HEXES=1-7,3-16 WALK_BOOSTER=13 WALK_FULL=1 WALK_PREFER=booster-action,ships,ship-actions timeout 45m node scripts/walk/solo.mjs   # a whole solo game with the new tiles; not recorded
```

  Game K: the person plays the Terrans (the fixture), whose first Gaiaformer and the Transdim planet 1-10 next to 1-7 make the booster's action possible on the first turn: 1-10 is the only Transdim planet they reach without a Q.I.C. (2-17 is offered too, for their starting Q.I.C.), so the walk's preference for `requiredQics` 0 clicks it. The Automa takes its booster by the place its setup card names, any of the five: when the walk prints another booster than 13 (about one game in five), run game K again: a new game draws the card anew. Such a run counts among the three runs the Global Constraints allow; after the third, game K's proof is reported as owed with the last 30 lines of `.walk/solo.log`. Say in the report how many runs it took. Game K is judged by its steps passing, its picture check and `booster actions` above 0. The whole game (two runs at the most) must print `walk:solo: ENDED` with its scores: its final scoring ranks the asteroid tile and the revised planet-type tile; when it does not end for a reason that is not this part's (the report quotes the log's last lines), say so; a failure in a booster's action, a pass or the final scoring is this part's and is fixed here. The same two live checks that fail on `main` may fail in the two-player walks, which then exit 1 for that reason alone; say in the report which checks were red.

  | Game | Recording | |
  |---|---|---|
  | J | `opening-2p-tiles-lost-fleet` | new |
  | K | `solo-tiles-lost-fleet` | new |

- [ ] **Step 4:** Add the two recordings: for each, `pnpm recording:add <game id> <name>`, then `UPDATE_SNAPSHOTS=1 timeout 30m dotnet test ./Backend/Test/Server.Test/ --filter "FullyQualifiedName~GameListsTests"`. `git status --short Backend/Test/Server.Test` lists only files of these two names; `timeout 30m dotnet test ./Backend/Test/Server.Test/`: every case passes.
- [ ] **Step 5:** Stop what you started; ports 5090 and 3010 free. **Step 6: Commit** (`git add scripts .claude/skills/local-dev/SKILL.md Backend/Test/Server.Test`; message `"test: the robot uses the new booster and checks the tiles' pictures; two games with the new tiles are recorded"` with the co-author line). If the apps cannot be started: commit Step 1 only and report that the recordings are owed.

---

### Task 10: The checks CI runs

**Commit rule:** commit on `feat/lost-fleet-new-tiles` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

**Shared machine:** the local database is shared with the owner's other checkout, whose apps may be running on ports 5080 and 3000: never reset the database, never stop the stack, never kill a process you did not start; this checkout's apps run on 5090 (API) and 3010 (website), and the robot takes `WALK_API_URL=http://localhost:5090 WALK_APP_URL=http://localhost:3010`.

- [ ] **Step 1:** `pnpm rules:coverage`: it exits 1 as before this plan; compare its uncovered members with a run on an export of the start commit `3e4eb571` (`git archive` into a scratch folder). No member of `Enums/RoundBoosterType.cs`, `RoundScoringTileType.cs`, `FinalScoringTileType.cs`, `AdvancedTechnologyTileType.cs`, `Logic/Utils/PointUtils.cs`, `IncomeUtils.cs`, `GaiaformingUtils.cs`, `Logic/LostFleet/LostFleetRules.cs`, `Logic/Automa/AutomaRules.cs`, `AutomaSelection.cs`, `Logic/Board/BoardRandomizer.cs`, `Logic/Board/Map/MapService.cs`, `LostFleetMapBuilder.cs`, `Commands/DictatedSetupValidator.cs`, `Logic/ActionHandlers/Rounds/UseRoundBoosterActionHandler.cs`, `ChooseTechnologyTileActionHandler.cs`, `ColonizePlanetActionHandler.cs`, `PlaceLostPlanetActionHandler.cs`, `ShipActionHandler.cs`, `Model/Players/RoundBooster.cs`, or of the final scoring in `Logic/GameManager.cs` may be new in the list without a truthful row in `COVERAGE-EXCEPTIONS.md` (prefer a rule test; a row's reason names the arm and why no rule test reaches it). The rows this plan makes untrue are brought up to date: `Logic/GameManager.cs | UpdateFinalScorings` (its `default` throw is gone with its copy of the count) is removed when the member is fully covered, the rows of `PointUtils.cs` for `CountElements`, `GetGhostPlayerCount` and `ProcessFinalScoring` follow the members' present names, and a note that cites a line number is corrected. When this step changed a file, commit before the next step:

```bash
git add Backend/Test/Rules.Test
git commit -m "test: the new tiles are covered or listed with a true reason" -m "<co-author line>"
```

  With nothing to commit, say so in the report.
- [ ] **Step 2:** With a clean tree, run the `local-ci` skill on the sides the diff selects, with base `3e4eb571` (the commit the controller wrote in the header). It is the last thing run.
- [ ] **Step 3:** Report the `local-ci` table, the coverage comparison, what the robot ran and what it saw on the pages, every test of an earlier part whose tiles this plan had to name, what is owed to slices 8 and 9 (the header's list), and the eleven author's calls above as still open for the owner.
