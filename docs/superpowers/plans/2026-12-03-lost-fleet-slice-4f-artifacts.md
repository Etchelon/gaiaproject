# The Lost Fleet, slice 4f: the Twilight's artifacts — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A 2-player Lost Fleet game created from now on has two of the thirteen Artifact tokens on the Twilight. A player with an Exploration Shuttle there may, as the action of a turn, discard 6 power tokens, take one artifact and get what it gives: resources, victory points, an income, a federation token scored again, or a mine that is counted without being built. The server shows and offers the artifacts, the Ships view of the website draws and takes them, the robot examines one in a 2-player game, and the 2-player Lost Fleet game is recorded again.

**Architecture:** The thirteen artifacts are a new enum in the catalog's set `LostFleetShips`, so no general draw ever sees them. The Twilight's four places are state of its `ShipState`, the artifacts a player took are state of the player. One new action, `ExamineArtifact`, with its own handler: its effects are the engine's existing costs and gains, one small effect that moves the artifact from the ship to the player, and the path the Twilight's Q.I.C. action already uses to score a federation token again. The two artifacts that count as a mine are never put on the map: one helper counts them, and the four places of the engine that count a player's mines without their hexes add it. The two artifacts with an income add one income source; the power tokens of area III are one new kind of stored income, paid in the income phase. No new decision, route or migration.

**Tech Stack:** C# / .NET 11 (Engine, Server, xunit), SvelteKit 5 (`Frontend/Web`), Playwright scripts (`scripts/walk`).

**Spec:** `docs/superpowers/specs/2026-12-02-lost-fleet-expansion-design.md` — "The four ships" (State; Setup; "Action: examine an artifact (LF p.9)"; Website), "Tiles and tokens" (the row *Artifacts*), "The Automa" (first bullet: the Twilight and the artifacts are out), "A dictated setup, in development only", "Constraints", "Tests and the robot", "The author's calls" ("A player may take several artifacts"), the paragraph "Slice 4 is built in parts". Rulebook text: `.rulebook/lost-fleet.txt` (git-ignored; `pdftotext -layout ~/Downloads/GaiaProject_LostFleet_Rulebook.pdf .rulebook/lost-fleet.txt` when missing; on this machine the text is already made): LF p.2 (Components: "13 Artifact tokens"), LF p.6 ("Take as many Artifact tokens at random as there are players ..."), LF p.9 ("12) Action: Examine an Artifact"), LF p.11 (solo setup: no Twilight, no artifacts), LF p.15 ("Appendix VII: Artifacts"). Pictures: `Frontend/Web/static/assets/Resources/Boards/Artifacts/*.webp` (thirteen, 344 x 265), `Boards/Ships/Twilight.webp` (1165 x 377: four oval places on its right, with six crossed power tokens between them).

**Branch:** `feat/lost-fleet-artifacts`, cut from `epic/implement-lost-fleet` once slice 4e (`feat/lost-fleet-extension-economy`) is merged into it (the epic then holds slices 1 to 4e and the small fixes). Start commit: `0df6dff5` (the controller made the branch; no task creates or switches a branch). When the slice is done the controller merges it into `epic/implement-lost-fleet` on this machine (owner, 2026-12-03); nothing is pushed, no pull request is opened by this plan, and nothing ever touches `main`. The `dev-flow` skill still names `develop/upgrade`: that branch is retired, ignore those lines.

**Owed to later slices, to be said in the report of the last task:** (a) slice 9: games of 3 and 4 seats (their Twilight gets 3 or 4 artifacts by the same line of code, untested until such a game can be created); the spec's robot target "each of the 13 artifacts taken once" over runs with dictated setups; whole 2-player games as a required check. (b) slice 5: every new booster, round tile, advanced tile and final scoring tile that counts mines, asteroids, planet types or deep space sectors must count the two mine artifacts through `ArtifactRules.Mines` / `ArtifactRules.PlanetOf` and may use `LostFleetRules.DeepSpaceSectorsColonizedBy` (the other implementation's owner confirmed that the planet-type final scoring counts an asteroid or a protoplanet held only through an artifact).

**What slices 4b to 4e leave, which this plan builds on** (read the code, it is the authority; this plan was drafted while 4c was being built and checked again on 2026-12-04 against the code of slice 4e as built, all its tasks committed and merged into the epic as 0df6dff5; game B of 4e was recorded from the fixture `lost-fleet-2p.json`, and its robot helpers are `checkBoardPieces` and `checkBoardPiecesOnPage` in `scripts/walk/common.mjs`): `LostFleetState { Ships, Extension, EconomyTile }` (4e's two, with the class `ScoringBoardExtension`), `ShipState { Id, Shuttles, UsedActions, TechTiles, FederationToken }` (the last two 4d's), `LostFleetRules` (`Ship(game, Spaceship)`, `Name`, `LowestFreeSpace`, 4d's `HasShuttleOn(ShipState, string)`, 4e's `ExtensionHolding` and `ShipsExploredBy`); `BoardRandomizer.Randomize` (`RandomizeShips`, which makes `Board.LostFleet` for a map with ships and deals 4d's pieces there with `Shuffled(GameCatalog.OnShips<T>(_expansion))`, then 4e's `LayExtensionAndEconomyTile`); `GameCatalog.OnShips<T>(Expansion)` and `InPlay<T>(Expansion)` (the set `ComponentSet.LostFleetShips` is in no general draw); `DictatedSetup` with `AutomaShip` (4c), `Ships` (4d), `EconomyTile` and `ExtraAdvancedTile` (4e), judged in that order by `DictatedSetupValidator.Validate` (its private `LostFleetShape(options)` gives the board of a Lost Fleet game, the solo one included; `seats` is `1 + PlayerIds.Length`); `PowerTokensCost.Remove(int, PlayerInGame)` (tokens from area I, then II, then III, the Taklons' brainstone last); the Twilight's Q.I.C. action (space 1, `ShipActionEffect.RescoreFederationToken`) in `ShipActionHandler`, whose `Validate` refuses it without a token ("You have no federation token to score again.") and whose `UsableSpaces(game, player)` is the model of an offer that is what `Validate` accepts; `FederationTokenUtils.RescoreOwnToken(player, game)` (`internal`, the Engine's own), which answers `(List<Effect> effects, PendingDecision decision)` and repeats a ship token's tech tile or mine; 4d's `OwedMineEffect` and `GrantedMines.BecomeDue`, called by `GameManager.HandleAction` after every move, which makes an owed mine due when the action is otherwise over; `GameManager.CheckTheTurnAllowsTheAction` (it throws an `InvalidActionException`, which `HandleAction` answers as a clean refusal); 4d's `AreaThreePowerTokensGain(int tokens)`; 4e's `PointsIncome`, `IncomeType.Points` (value 3), the lines of the income phase (`GameManager.PerformUpkeep`, `RoundSubPhase.Income`) that pay it with `ApplyIncome(game, new PointsGain(points, "Income") { PlayerId = p.Id })` right after the resources, `IncomeUtils.UpdateIncomeFrom(IncomeSource source, PlayerInGame player, EconomyTileSide? economyTile)` (called by `IncomeVariationEffect` with `game.BoardState.LostFleet?.EconomyTile`) and `IncomeViewModel.Points`; in the rule tests `Boards.LostFleetShips(players)`, `Boards.LostFleetEconomyTile`, `Boards.LostFleetExtensionTile` (`Immediate2PointsPerMine`), the three overloads of `RuleGame.StartLostFleet` (`params Race[]`; `DictatedShip[] ships, params Race[]`; `Action<DictatedSetup> dictate, params Race[]`, the last one building the setup the others send) and `StartLostFleetSolo(person, automa, automaShip = Eclipse, ships = null)`, which also sends a setup; `RuleSteps` (`SetPower(state, i, ii, iii, gaiaArea = 0)`, `Pass`, `FreeBooster`, `PassUntilTurnOf`, `IncomeOfNextRound`, `IncomeGained`); 4e's `EconomyTileTests` (its `Game` dictates `s.RoundBoosters = Enum.GetValues<RoundBoosterType>().Take(5)`, which leaves out `PassPointsPerMineGainOre`, and round tiles that start with `PointsPerMine2`) and `ExtensionTileTests` (its private `ReadyForATile`); on the website `Ship.svelte` and `ship-layouts.ts` with the shuttles, the action spaces and 4d's tile and token, `ShipActionWorkflow` (its first state shows the Ships view), and 4e's `data-income-points` in `InitializedPlayerBox.svelte`; in the robot `common.mjs`'s `checkShipPieces(game, lostFleet, setup)` (4d), which `03-create.mjs` and `solo.mjs` call after creating a game, and 4e's `checkBoardPieces` and `checkBoardPiecesOnPage(p, game, lostFleet)` beside it (uncommitted when this plan was checked: use the names 4e committed); the fixtures `lost-fleet-2p.json` (keys `factions`, `map`, `ships`, `economyTile`, `extraAdvancedTile`), `lost-fleet-solo-planets.json` and 4e's `lost-fleet-solo-power.json`; the recordings `opening-2p-lost-fleet`, `opening-solo-lost-fleet`, `solo-asteroid-lost-fleet`, `solo-explore-lost-fleet`, `solo-ship-action-lost-fleet`, `solo-automa-ships-lost-fleet` and `solo-ship-tile-lost-fleet` (committed; 4e's Task 6 replaces five of them and adds `solo-economy-power-lost-fleet`, which did not exist yet when this plan was checked). Only `opening-2p-lost-fleet` has a Twilight, and none has artifacts. Where the code differs from a name written here, follow the code and say so in the report.

## Global Constraints

- Enums are stored and sent as numbers and `Frontend/Web/src/lib/dto/enums.ts` mirrors them by order: new members are appended, never inserted. This plan adds one enum (`ArtifactType`, 13 members, mirrored on the website in Task 5) and appends: `ActionType.ExamineArtifact` (after `ShipAction`) and `MoveEventKind.ArtifactTaken` (after its last member), both mirrored in Task 2; `IncomeSource.Artifact` and `IncomeType.AreaThreePowerToken` (after 4e's `Points`: value 4), which the website does not mirror. On the website only: `InteractiveElementType.Artifact`, appended.
- **Nothing new is written for a base game.** The two new members of stored classes the baseline knows, `PlayerState.Artifacts` and `MoveEvent.Artifact`, are nullable and carry `[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]`; `PlayerState.Artifacts` is copied in `Clone()` and stays null until the player takes an artifact. `ShipState` is written for Lost Fleet games only: its new member needs no attribute and is copied in its `Clone()`. The new stored classes `ExamineArtifactAction` and `AreaThreePowerTokenIncome` are appended to the `[JsonDerivedType]` lists of `PlayerAction` and `Income`; only a game with a Twilight ever holds one. Every new view member is nullable with the same attribute; on the website it is optional (`?:`). `Backend/Test/Engine.Test/DataAccess/StoredMembers.baseline.txt` is never edited. The stored model holds no dictionary.
- A base game, the solo game (no Twilight: LF p.11) and every game without a Twilight have no artifact: nothing is dealt, offered or accepted, their views and stored documents are what they are today. The base rule tests, the base recordings, the solo recordings and their snapshots stay green and are not edited.
- **The board is the truth, not the expansion.** A Lost Fleet game stored before this part (the recording `opening-2p-lost-fleet` as it is when Task 1 starts) has a Twilight without artifacts: nothing of this part is offered or accepted in it, nothing throws, and its views do not change. So every existing recording passes through every task; Task 7 then replaces the 2-player one with a game the present rules set up.
- A task that touches a view model, an enum the website reads or what the views offer follows the `api-contract` skill: both sides in that task's commit. The lists kept by hand that this plan extends: the `[JsonDerivedType]` lists of `PlayerAction` and `Income`, the order of `ActionEffectsApplier`, the `switch` of `Backend/Server/Games/ActionReader.cs`, the pattern `ComponentEnums` of `Rules.Test/Guard/CatalogGuardTests.cs`; on the website the mirrors of `ActionType` and `MoveEventKind`, the `switch` of `fromRoundsAction`, the list of clickable kinds in `action-workflow.base.svelte.ts` and the text map of `localization.ts` (a `Map`: `pnpm check` does not see a missing entry).
- A move that is not allowed is refused the engine's usual way (handled false, a message), never by an exception. `InitializeImpl` of a handler runs before `Validate` and also when a rollback replays stored actions without validation: it must never throw for a game without ships, a game without the Twilight, an artifact that lies nowhere, an undefined number, or outside the rounds.
- **The local database and the machine are shared.** Never reset the database, never stop the Supabase stack, never kill a process this session did not start. Ports 5080 and 3000 are left to the owner: robot runs use this checkout's apps on ports 5090 and 3010 (the `local-dev` skill, "Recordings and the walk"). This plan adds no migration.
- **No robot run may hang the work** (owner, 2026-12-03). Every robot command (`scripts/walk/walk.mjs`, `scripts/walk/solo.mjs`, `scripts/web-play.mjs`, `scripts/web-smoke.mjs`, and a throwaway Playwright script of this plan) is started as `<variables> timeout <limit> node <script>`: the script itself, not `pnpm walk`, `pnpm walk:full` or `pnpm walk:solo`, so that the kill reaches it; as a background task (`run_in_background`) whose output goes to a file under the scratchpad, never as a foreground command. The limits: `timeout 15m` for a walk of some steps, `timeout 45m` for a whole game (`WALK_FULL=1`). The walks stop themselves at 12 and 40 minutes: `WALK_TIMEOUT_MIN` is never raised. One walk at a time. A walk that fails or is stopped is run again at most twice (three runs in all; a whole game: two runs in all), with at most one fix in between and only in a script this plan changes; after that its proof is reported as owed, with the last 30 lines of `.walk/solo.log` or of its output, and the task goes on to its next step. Waiting for the API or the website to answer is an until-loop with an end (3 minutes). A `dotnet test` run is started with `timeout 30m` in front. When a task is over, what it started is stopped, ports 5090 and 3010 are free, and a `chrome-headless-shell` process left behind is named in the report, not hunted.
- In a solo Lost Fleet rule test the Automa explores and covers ships on its own turns: a test that plays turns there is made deterministic (the Hadsch Hallas as the Automa, or an arranged deck); such tests were flaky in slices 4b and 4c. The solo games of this plan only show that nothing is dealt, offered or accepted.
- A task's own check is the commands its steps name. For the engine tasks (1 to 4) that is the whole Rules, Engine and Server suites, on purpose: an engine change can break a base rule test or the replay of a recording, and only the full run shows it. Nobody runs the `local-ci` skill before the last task.
- Every commit is made on `feat/lost-fleet-artifacts`; its message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below). Never pass `--no-gpg-sign` or `--no-verify`.
- Rule tests: one row of `Backend/Test/Rules.Test/CHECKLIST.md` per rule, in the table `### Ships`, whose rows end at LF-SHIP-54 (slice 4d's last). That table is followed by slice 4e's table `### Boards` (LF-BOARD-01 to 12): this plan's rows, LF-SHIP-55 to LF-SHIP-74, go at the end of `### Ships`, before `### Boards`, never at the end of the file. If `### Ships` ends elsewhere when Task 1 starts, shift every id of this plan by the same amount and say so in the report. Expected values come from the rulebook (`LF p.N`) and the pictures (`LF art <path>`), never from the engine; tests in `Backend/Test/Rules.Test/LostFleet/` with `[Trait("Rule", id)]`; a test that is not a rule carries `[Trait("Kind", "Other")]`. Games come from `RuleGame.StartLostFleet(...)` (2 players: the Twilight on `I1-0`, the T F Mars on `I3-0`, the Eclipse on `I5-0`) and `RuleGame.StartLostFleetSolo(person, automa)`, arranged with the scenario shortcuts; a game must be in its rounds (`SkipSetupWithDefaults()`, also for a solo game) for a refusal to say anything but "during the rounds"; a shuttle is put on a ship with `EditGame` (each test class has its own small `WithShuttle`, as `ShipActionTests` has). The round boosters and the round scoring tiles of such a game are drawn at random unless the test dictates them: a test whose numbers they could change dictates them. Never call `BoardShape` on a Lost Fleet map.
- Shell commands run from the repository root unless a step says otherwise. C# files use tabs. Comments say why, in plain English.

## The rules of this part (LF p.2, p.6, p.9, p.11, p.15; LF art Boards/Artifacts, Boards/Ships/Twilight.webp)

**Setup (LF p.6, p.11).** "Take as many Artifact tokens at random as there are players. Place the tokens face up on the corresponding spaces on the Twilight spaceship. Return any remaining Artifact tokens to the box." The Twilight has four places (the four ovals on its right). The solo game: "Return the Twilight spaceship (the one with places for artifacts) to the box. Artifacts are not used in the solo game."

**Examining (LF p.9, "12) Action: Examine an Artifact").** "If you explored the Twilight, you can examine the artifacts you found there. Discard 6 power from any combination of Areas I, II, and III. Return these tokens to the supply to gain 1 artifact from the spaceship." It is numbered with the actions of a turn, as "11) Action: Explore a Lost Fleet Spaceship" is: one action of a turn. The Twilight's picture shows the cost between the places: six crossed power tokens. Tokens, not power: nothing is spent from area III as for a power action, tokens leave the game.

**The thirteen artifacts.** Values are the enum members this plan adds, in the order of the picture names; `Text` is the member's `[Description]`, which the website's text map repeats:

| Member (value) | Picture | Effect | Text | Source |
|---|---|---|---|---|
| `Income1Knowledge1Ore` (0) | `1k1o` | 1 knowledge and 1 ore in each income phase | `+1 Knw +1 Ore` | LF art (the hand under the resources: an income) |
| `Immediate3Credits3Ores` (1) | `3c3o` | at once: 3 credits and 3 ore | `3 Credits 3 Ores` | LF art |
| `Immediate3Knowledge1Qic` (2) | `3k1q` | at once: 3 knowledge and 1 Q.I.C. | `3 Knw 1 Qic` | LF art |
| `Immediate5Credits2Ores` (3) | `5c2o` | at once: 5 credits and 2 ore | `5 Credits 2 Ores` | LF art |
| `AsteroidMine` (4) | `asteroid` | at once 7 VP, and it counts as a mine on asteroids (below) | `7VP, a mine on asteroids` | LF p.15 |
| `Immediate3PointsPerDeepSpaceSector` (5) | `deep` | at once: 3 VP for each deep space sector tile on which the player has colonized a planet | `3VP x Deep space sector` | LF art |
| `RescoreFederationToken` (6) | `fed` | score one of your federation tokens again (the picture of the Twilight's Q.I.C. action) | `Rescore Federation Token` | LF art; LF p.13 |
| `Immediate3PointsPerGaiaformationLevel` (7) | `gaia` | at once: 3 VP for each level in the Gaia Project area | `3VP x Gaiaformation level` | LF p.15 ("the corresponding Research Area") |
| `Immediate3PointsPlus1PerPlanetType` (8) | `planet` | at once: 3 VP and 1 VP for each planet type colonized | `3VP + 1VP x Planet type` | LF art |
| `ProtoplanetMine` (9) | `proto` | at once 7 VP, and it counts as a mine on a protoplanet (below) | `7VP, a mine on a protoplanet` | LF p.15 |
| `IncomePowerTokensInAreaThree` (10) | `pwt` | "Gain 2 power as income. Place them in Area III": 2 new power tokens in each income phase, placed in area III | `+2 Tokens in area III` | LF p.15 |
| `Immediate3PointsPerScienceLevel` (11) | `sci` | at once: 3 VP for each level in the Science area ("if you have reached Science Level 5, you gain 15 victory points") | `3VP x Science level` | LF p.15 |
| `Immediate3PointsPerAreaAtLevel3` (12) | `track` | at once: "3 victory points for each Research Area in which you have reached at least Level 3" | `3VP x Area at level 3+` | LF p.15 |

**The two artifacts that count as a mine (LF p.15).** "Immediately and only once receive 7 victory points. This tile also counts (in a similar way to the Lost Planet) as if you are currently building a mine and are colonizing an asteroid or protoplanet for that mine. This colonization is not allocated to a particular sector, so does not count as colonizing a (new) sector; neither do you receive 6 victory points for colonizing a protoplanet. During the game, the artifact counts for all purposes as a mine on an asteroid or protoplanet that is not allocated to a sector. However, you do not actually place a mine on it." No mine leaves the faction board, no Gaiaformer is needed or retired (the rule of LF p.10 is for a mine built on asteroids).

The thirteen readings were compared with the ledger of the other implementation (`boardgamers/gaia-project`, `docs/lost-fleet/RULES_CLARIFICATIONS.md` C1, D4 and G6, read 2026-12-03): the same thirteen effects and the same cost. One ruling differs, see call 3.

**The Automa** never meets an artifact: the solo game has no Twilight (LF p.11).

**Author's calls** (the rulebook is silent). **For the owner to confirm:**
1. The 6 power tokens are taken from area I first, then area II, then area III, with no choice for the player: a token in a lower area is never worth more than one in a higher area, and it is how the engine discards a satellite's token and the Nevlas' and Itars' exploration token. The Taklons' brainstone counts as a power token and is discarded last, leaving the game, as for a satellite.
2. Tokens, not power: the Nevlas' tokens in area III count 1 each, and tokens in the Gaia area cannot be discarded ("Areas I, II, and III").
3. The federation artifact is refused, before anything is paid, to a player who has no federation token: the same call as slice 4b's for a ship's action space whose effect cannot be carried out at all. (The other implementation's owner ruled the opposite: there it may be taken and gives nothing.) An artifact that counts something (levels, sectors) gives 0 VP when the count is 0 and can be taken.
4. The two mine artifacts count wherever the engine counts a player's mines without their place on the map: the booster "1 VP per mine" on passing, the advanced tile "2 VP per mine" taken later, the final scoring of the most structures, and, at the moment the artifact is taken, what building a mine gives (the round's tile "2 VP per mine", the advanced tile "3 VP per mine built"). Their planet is a planet type of the player from then on (final scoring, "1 VP per planet type", the Geodens' 3 knowledge with their institute when the type is new). They do not count for the income of mines, toward the 8 mines of the faction board, for a sector, in a federation or its power, for the structures in federations, for the neighbours' power; they cannot be upgraded, and terraforming plays no part.
5. "A deep space sector" of the artifact `deep` is a deep space sector tile (11 to 16) on which the player has at least one structure on a planet, or their Lost Planet; a Gaiaformer alone or a satellite does not colonize it, the Lantids' mine beside another player's does. Interspace tiles are not deep space sectors.
6. The readings of the pictures the rulebook has no text for: `1k1o` is an income, the other three resource artifacts are gained once; `planet` is 3 VP plus 1 VP per planet type; `gaia` is the rulebook's "corresponding Research Area" for the Gaia Project area; `fed` scores a federation token again exactly as the Twilight's Q.I.C. action does, with a ship token's tech tile or mine (slice 4d).
7. The tokens of the artifact `pwt` are new tokens placed in area III in each income phase (as slice 4d reads the federation token `FEDlfPwt`), gained with the player's resources and before any ordering of power incomes, which they cannot change; for the Taklons a brainstone that left the game comes back as the first of them, as that gain has it.
8. An artifact keeps its place on the Twilight until it is taken, and the place then stays empty; with 2 players the first two places (the upper ovals) are used. The dictated setup names the artifacts as one list, as many as players, apart from the ships' other pieces.
9. A Lost Fleet game **created before this part** keeps a Twilight without artifacts: stored games are not changed (the app has no users; the recordings are such games).
10. On the website an artifact is taken on the Ships view; the artifacts a player took are shown in that player's area, and the two mine artifacts as "+A" beside the mines of the player's box.

The spec's standing call holds and is not re-asked: a player may take several artifacts, in separate actions. The owner's settled rulings stand (none is about artifacts).

Not in this part: the new boosters and tiles that count mines, asteroids or deep space sectors (slice 5); the Twilight with 3 or 4 seats (slice 9); the robot taking each of the 13 artifacts once (slice 9's full games).

## Review Focus

1. A base game, the solo game and a Lost Fleet game stored before this part (a Twilight without artifacts: the existing 2-player recording) play on unchanged: nothing is offered, an examination posted is a clean refusal (no Twilight, an artifact that lies nowhere, the number 99, during the setup), the views hold no new key, a base document writes no new member. Tests in Tasks 1, 2 and 5.
2. The cost is 6 power tokens and nothing else: tokens and not power (the Nevlas), areas I to III only (5 tokens there and 3 in the Gaia area are refused), area I first, the brainstone last; a refusal leaves the tokens and the artifact where they were. Tests in Task 2.
3. The mine artifacts count as a mine exactly where a mine is counted and nowhere a built mine is needed: one more for the booster, the tiles and the final scoring, one more planet type once and only when it is new, no sector, no 6 VP, no income, no mine off the faction board, no Gaiaformer; a player with 8 mines on the map can still take one. Tests in Task 3.
4. One artifact, once: a taken artifact is gone for everyone and the other keeps its place; a player may take both in separate turns; examining is the turn's action (a second action is refused, and it is refused while a move is owed). Tests in Task 2.
5. What the server offers is what the engine accepts: every offered artifact is accepted when posted; none is offered without the shuttle, without 6 tokens, or (the federation artifact) without a federation token; the federation artifact ends the way the Twilight's Q.I.C. action does, whatever the token calls for (a choice of token, a tech tile, an owed mine). Tests in Tasks 2 and 5; the robot in Task 7.

---

### Task 1: The artifacts on the Twilight at setup

**Commit rule:** commit on `feat/lost-fleet-artifacts` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

Follow the `api-contract` skill: both sides of the contract in this task's commit. (The document stored in `games.state` gains `ShipState.Artifacts`; the website does not read it before Task 5.)

**Files:**
- Create: `Backend/Libraries/Engine/Enums/ArtifactType.cs`, `Backend/Libraries/Engine/Logic/LostFleet/ArtifactRules.cs`
- Modify: `Backend/Libraries/Engine/Model/Board/LostFleetState.cs` (`ShipState`), `Backend/Libraries/Engine/Logic/Board/BoardRandomizer.cs` (`RandomizeShips`), `Backend/Libraries/Engine/Commands/DictatedSetup.cs`, `DictatedSetupValidator.cs`
- Modify: `scripts/fixtures/setups/lost-fleet-2p.json`
- Modify (test support): `Backend/Test/Rules.Test/Scenario/Boards.cs`, `RuleGame.cs`; `Backend/Test/Rules.Test/Guard/CatalogGuardTests.cs`; `Backend/Test/Rules.Test/Variants/DictatedSetupTests.cs`; `Backend/Test/Engine.Test/DataAccess/LostFleetStateStoredFormatTests.cs`
- Modify: `Backend/Test/Rules.Test/CHECKLIST.md`; Create: `Backend/Test/Rules.Test/LostFleet/ArtifactsSetupTests.cs`
- Modify: `docs/superpowers/specs/2026-12-02-lost-fleet-expansion-design.md` ("The author's calls": Step 1)

**Interfaces — produces:**

```csharp
// Enums/ArtifactType.cs — every member [ComponentSet(ComponentSet.LostFleetShips)] and [Description("<Text>")], the texts of the
// table of "The rules of this part"; the file's EnumFormatters.ToDescription(this ArtifactType) as the other enums have it
/// <summary>The 13 Artifact tokens of the Twilight (LF p.2, p.15; LF art Boards/Artifacts). Stored by number: append only.</summary>
public enum ArtifactType
{
	Income1Knowledge1Ore,                    // 0   1k1o
	Immediate3Credits3Ores,                  // 1   3c3o
	Immediate3Knowledge1Qic,                 // 2   3k1q
	Immediate5Credits2Ores,                  // 3   5c2o
	AsteroidMine,                            // 4   asteroid
	Immediate3PointsPerDeepSpaceSector,      // 5   deep
	RescoreFederationToken,                  // 6   fed
	Immediate3PointsPerGaiaformationLevel,   // 7   gaia
	Immediate3PointsPlus1PerPlanetType,      // 8   planet
	ProtoplanetMine,                         // 9   proto
	IncomePowerTokensInAreaThree,            // 10  pwt
	Immediate3PointsPerScienceLevel,         // 11  sci
	Immediate3PointsPerAreaAtLevel3,         // 12  track
}

// ShipState (written for Lost Fleet games only: no attribute; copied in Clone() as a new list)
/// <summary>
/// The Twilight's artifact places in their order (LF p.6): the artifact lying on each, null once a player took it. The
/// list itself is null on the other ships and on a Twilight stored before the artifacts were dealt.
/// </summary>
public List<ArtifactType?> Artifacts { get; set; }

// Logic/LostFleet/ArtifactRules.cs (named so that it never meets a member called Artifacts)
/// <summary>What the Twilight's artifacts ask of the state (LF p.6, p.9, p.15).</summary>
public static class ArtifactRules
{
	public const int PlacesOnTheTwilight = 4;                  // LF art Boards/Ships/Twilight.webp
	/// <summary>
	/// The artifacts still lying on the Twilight, in the order of their places. Empty without a Twilight (a base game, the
	/// solo game), on a Twilight stored before the artifacts, and once all are taken.
	/// </summary>
	public static IReadOnlyList<ArtifactType> OnTheTwilight(GaiaProjectGame game);
}

// Commands/DictatedSetup.cs — never stored, so no attribute
/// <summary>The artifacts on the Twilight, in the order of its places: as many as players, all different. A Lost Fleet game with the Twilight only.</summary>
public ArtifactType[] Artifacts { get; set; }

// Rules.Test/Scenario/Boards.cs: the artifacts every 2-player Lost Fleet game of the rule tests is created with
public static readonly ArtifactType[] LostFleetArtifacts = { ArtifactType.Immediate3Credits3Ores, ArtifactType.AsteroidMine };
```

- `BoardRandomizer.RandomizeShips`, after the pieces slice 4d deals: when the Twilight is one of the board's ships, its `Artifacts` are `_setup?.Artifacts` when dictated, else the first `_nPlayers` members of a shuffle of `GameCatalog.OnShips<ArtifactType>(_expansion)` (with the private `Shuffled`, as 4d's tiles and tokens are dealt there). No other ship gets a list. (`_nPlayers` is 2 in a 2-player game; it counts the Automa too, which does no harm: the solo board has no Twilight.)
- `DictatedSetupValidator.Validate`, after the checks it has (the last are 4e's), when `Artifacts` is not null, in this order:

| Check | Message |
|---|---|
| not a Lost Fleet game | `Dictated artifacts need a Lost Fleet game.` |
| the game's ships do not hold the Twilight (`MapService.ShapeDataOf(LostFleetShape(options)).Interspace.Ships`, as `ValidateShips` reads them: the solo game) | `This game has no Twilight: its artifacts cannot be dictated.` |
| not as many as seats (`1 + PlayerIds.Length`) | `A dictated setup names exactly {seats} artifacts.` |
| a value that `GameCatalog.OnShips<ArtifactType>` does not hold (an undefined value included) | `{value} is not one of the artifacts.` |
| an artifact named twice | `The dictated artifacts name {artifact} twice.` |

- `RuleGame`: the `DictatedSetup` that `StartLostFleet(Action<DictatedSetup> dictate, params Race[])` builds before `dictate` runs (the other two overloads go through it) also names `Artifacts = Boards.LostFleetArtifacts`, and its summary and the first overload's say so. `StartLostFleetSolo` names none (it sends a setup too: leave its `Artifacts` null).
- The fixture `lost-fleet-2p.json` gains `"artifacts":[1,4]` (the same two). `lost-fleet-solo-planets.json` and `lost-fleet-solo-power.json` are not touched. `Rules.Test/Variants/DictatedSetupTests.TheRobotsTwoPlayerSetupLaysTheBoardOfTheRuleTests` also asserts that the fixture's `Artifacts` equal `Boards.LostFleetArtifacts`, so that the two stay one board.
- `CatalogGuardTests`: the pattern `ComponentEnums` gains `ArtifactType`, and `TheGuardFindsEveryWayOfListingAComponentEnum` one row, `"Enum.GetValues<ArtifactType>()"`: the engine and the server ask the catalog for the artifacts, as for every component.

- [ ] **Step 0:** Make the rulebook text when `.rulebook/lost-fleet.txt` is missing (the command in the header).
- [ ] **Step 1: Checklist and spec.** Add at the end of "### Ships", before "### Boards" (the ids continue the table: if its last row is not LF-SHIP-54, shift every id of this plan by the same amount and say so in the report):

```markdown
| LF-SHIP-55 | As many of the 13 Artifact tokens as there are players are drawn at random and lie face up on the Twilight; the others are out of the game | LF p.2; LF p.6 | tested |
| LF-SHIP-56 | The solo game uses neither the Twilight nor the artifacts | LF p.11 | tested |
```

  In the spec, append to "The author's calls": `- The 6 power tokens of an artifact are discarded from area I first, then II, then III, the Taklons' brainstone last; the federation artifact is refused to a player without a federation token; the two mine artifacts count wherever a player's mines are counted without their place on the map (slice 4f's plan lists these calls in full).`
- [ ] **Step 2: Write the failing tests** (`ArtifactsSetupTests.cs`):

```csharp
[Fact][Trait("Rule", "LF-SHIP-55")] public void TheTwilightHoldsAsManyArtifactsAsPlayers()
// 30 Lost Fleet games of 2 players created without a setup (RuleGame.Create): the Twilight's Artifacts holds 2 entries,
// neither null, different, each one of GameCatalog.OnShips<ArtifactType>(Expansion.LostFleet), which has 13 members; the
// other two ships have no list; ArtifactRules.OnTheTwilight answers the same two in order; over the 30 games at least 8
// different artifacts are seen
[Fact][Trait("Rule", "LF-SHIP-56")] public void TheSoloGameHasNoArtifacts()
// 20 solo Lost Fleet games created without a setup: no ship is the Twilight, no ship has a list, OnTheTwilight is empty
[Fact][Trait("Kind", "Other")] public void ABaseGameHasNoArtifacts()
// a base game (RuleGame.Create): OnTheTwilight is empty; GameCatalog.OnShips<ArtifactType>(Expansion.None) is empty and
// GameCatalog.InPlay<ArtifactType> is empty for both expansions (no general draw ever sees an artifact); its stored
// document (GameDocumentSerializer.ToJson) holds no "Artifacts"
[Fact][Trait("Kind", "Other")] public void TheRuleTestsBoardHoldsItsArtifacts()
// StartLostFleet(Terrans, Xenos): the Twilight holds [Immediate3Credits3Ores, AsteroidMine], the T F Mars and the Eclipse no
// list. StartLostFleet(s => s.Artifacts = new[] { Immediate3PointsPerScienceLevel, RescoreFederationToken }, Terrans, Xenos):
// those two, in that order. StartLostFleetSolo(Terrans, Itars): no list on any ship
[Fact][Trait("Kind", "Other")] public void ATwilightStoredBeforeTheArtifactsHasNone()
// StartLostFleet(Terrans, Xenos) with the Twilight's Artifacts set to null by EditGame: OnTheTwilight is empty, nothing throws
```

  In `DictatedSetupTests.IllegalSetups` (rows `{ name, setup, options, players, reason }`), five new rows: artifacts in a base game (`Options()`, 2; "need a Lost Fleet game"); artifacts in a solo Lost Fleet game (`SoloLostFleetOptions()`, 1; "has no Twilight"); one artifact for 2 players (`LostFleetOptions()`, 2; "exactly 2 artifacts"); `(ArtifactType)99` beside a real one (`LostFleetOptions()`, 2; "is not one of the artifacts"); `AsteroidMine` twice (`LostFleetOptions()`, 2; "twice"). In `LostFleetStateStoredFormatTests`: the ship of `ShipsAndShuttlesRoundTripAndCloneDeeply` also holds `Artifacts = { ArtifactType.AsteroidMine, null }`: both entries are read back, the null included, and the clone's list is another object with the same entries; a new fact `AShipStoredBeforeTheArtifactsReadsWithoutThem`: `{"LostFleet":{"Ships":[{"Id":0}]}}` read as a `BoardState` has a Twilight whose `Artifacts` is null.

- [ ] **Step 3:** Run `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "FullyQualifiedName~ArtifactsSetupTests"`: FAIL (compile error).
- [ ] **Step 4:** Implement.
- [ ] **Step 5:** Run `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "Status!=KnownBug"`, `timeout 30m dotnet test ./Backend/Test/Engine.Test/ --filter "Category!=LocalSupabase"`, `timeout 30m dotnet test ./Backend/Test/Server.Test/`: all PASS, every recording included (their stored ships hold no list; the tests that create a game from the 2-player fixture now get two artifacts, and nothing reads them yet).
- [ ] **Step 6: Commit**

```bash
git add Backend scripts/fixtures/setups docs/superpowers/specs
git commit -m "feat(engine): the artifacts on the Twilight at setup" -m "Thirteen artifacts in the catalog's ships-only set; a game with the Twilight gets as many as players, drawn at random or dictated. Nothing takes them yet." -m "<co-author line>"
```

---

### Task 2: Examining an artifact, and the nine artifacts that are complete in themselves

**Commit rule:** commit on `feat/lost-fleet-artifacts` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

Follow the `api-contract` skill: both sides of the contract in this task's commit. (Two enums the website mirrors gain a member: `enums.ts` gains `ExamineArtifact` after `ShipAction` in `ActionType` and `ArtifactTaken` after the last member of `MoveEventKind`. The stored `PlayerState` and `MoveEvent` gain a member the website does not read before Task 5.)

**Files:**
- Create: `Backend/Libraries/Engine/Model/Actions/ExamineArtifactAction.cs`, `Backend/Libraries/Engine/Logic/ActionHandlers/Rounds/ExamineArtifactActionHandler.cs`, `Backend/Libraries/Engine/Logic/Entities/Effects/ArtifactTakenEffect.cs`
- Modify: `Backend/Libraries/Engine/Enums/ActionType.cs`, `MoveEventKind.cs`; `Backend/Libraries/Engine/Model/MoveEvent.cs`, `Model/Actions/PlayerAction.cs`, `Model/Players/PlayerState.cs`; `Backend/Libraries/Engine/Logic/ActionEffectsApplier.cs`, `Logic/LostFleet/ArtifactRules.cs`, `Logic/LostFleet/LostFleetRules.cs`
- Modify: `Frontend/Web/src/lib/dto/enums.ts`
- Modify: `Backend/Test/Rules.Test/CHECKLIST.md`; Create: `Backend/Test/Rules.Test/LostFleet/ExamineArtifactTests.cs`, `ArtifactEffectTests.cs`

**Interfaces:**
- Consumes: Task 1; slice 4d's `LostFleetRules.HasShuttleOn` and `FederationTokenUtils.RescoreOwnToken(player, game)` answering `(List<Effect> effects, PendingDecision decision)`.
- Produces:

```csharp
// ActionType, appended after ShipAction: an action of a turn like ExploreSpaceship (no Decision, no FreeAction attribute)
[AvailableInPhase(GamePhase.Rounds)]
[Description("examine an artifact")]
ExamineArtifact

// MoveEventKind, appended after its last member
ArtifactTaken,
// MoveEvent: [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
public ArtifactType? Artifact { get; set; }

// Model/Actions/ExamineArtifactAction.cs — [JsonDerivedType(typeof(ExamineArtifactAction), nameof(ExamineArtifactAction))] appended to PlayerAction's list
/// <summary>Takes one artifact from the Twilight for 6 power tokens (LF p.9).</summary>
public class ExamineArtifactAction : PlayerAction
{
	public override ActionType Type => ActionType.ExamineArtifact;
	public ArtifactType Artifact { get; set; }
	public override string ToString();          // $"examines the artifact {Artifact.ToDescription()}"
}

// PlayerState: [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)], copied in Clone() as a new list; NOT touched by PlayerInGame.ClearTempEffects
/// <summary>The artifacts the player took from the Twilight, in the order taken (LF p.9); null until the first.</summary>
public List<ArtifactType> Artifacts { get; set; }

// ArtifactRules
public const int PowerTokensToExamine = 6;                 // LF p.9; LF art Boards/Ships/Twilight.webp

// LostFleetRules
/// <summary>
/// The deep space sector tiles on which the player has colonized a planet: a structure of theirs on a planet, or their
/// Lost Planet; a Gaiaformer, a satellite or a space station colonizes nothing. 0 on a map without deep space tiles.
/// </summary>
public static int DeepSpaceSectorsColonizedBy(GaiaProjectGame game, string playerId);

// Effects/ArtifactTakenEffect.cs
/// <summary>The artifact leaves its place on the Twilight, which stays empty, and is the player's from now on (LF p.9).</summary>
public ArtifactTakenEffect(ArtifactType artifact)

// ExamineArtifactActionHandler : ActionHandlerBase<ExamineArtifactAction>
/// <summary>
/// The artifacts the player can take now: those Validate accepts, so that what the views offer is what a posted action
/// is allowed to do. It changes nothing in the game and never throws; none without the Twilight or outside the rounds.
/// </summary>
public static IReadOnlyList<ArtifactType> ExaminableArtifacts(GaiaProjectGame game, PlayerInGame player);
```

  - `ArtifactTakenEffect.ApplyTo`: the first place of the Twilight that holds the artifact becomes null; the artifact is added to the player's `Artifacts` (the list is made when null); the event `new MoveEvent { Kind = MoveEventKind.ArtifactTaken, PlayerId = PlayerId, Artifact = Artifact }` is recorded with `game.RecordEvent(ActionId, ...)`. `ActionEffectsApplier` applies it next to `ShuttlePlacedEffect` (among the player's own effects, before `IncomeVariationEffect`).
  - `ExamineArtifactActionHandler.InitializeImpl` (it runs before `Validate` and in a replay: nothing in it may throw): outside the rounds it reads nothing; otherwise the Twilight (`LostFleetRules.Ship`, null without it) and `PowerTokensCost.Remove(ArtifactRules.PowerTokensToExamine, Player)` with whether it can be paid (`ResourceUtils.CanPayCost(cost, new ActionContext(action, game), out _)`), as `ExploreSpaceshipActionHandler` works its token cost out. `ExaminableArtifacts` is built as `ExploreSpaceshipActionHandler.ExplorableShips` is: for each artifact on the Twilight, a fresh handler (`new ExamineArtifactActionHandler { Game = game, Player = player }`) runs `InitializeImpl` and `Validate` on an action naming it.
  - `Validate`, in this order:

| Check | Message |
|---|---|
| not in the rounds | `An artifact can only be examined during the rounds.` |
| the game has no Twilight (a base game, the solo game) | `The Twilight is not part of this game.` |
| the player has no shuttle on it | `You need an Exploration Shuttle on the Twilight to examine an artifact.` |
| the artifact is not on the Twilight (taken, never dealt, an undefined number, a Twilight stored before the artifacts) | `This artifact is not on the Twilight.` |
| the 6 tokens cannot be discarded | `You need 6 power tokens in your power areas to discard for an artifact.` |
| `RescoreFederationToken` and the player has no federation token (the author's call 3) | `You have no federation token to score again.` |
| one of the four artifacts of Tasks 3 and 4 (`AsteroidMine`, `ProtoplanetMine`, `Income1Knowledge1Ore`, `IncomePowerTokensInAreaThree`) | `This artifact is not available yet.` (Tasks 3 and 4 take their two out of this line; a test here pins it) |

  - `HandleImpl`: the token cost; `ArtifactTakenEffect`; the artifact's own effects, below; then `PendingDecisionEffect` of the decision the federation artifact returned, or of `PerformConversionOrPassTurnDecision`. Nothing else: no range, no Q.I.C., no VP is paid. The gains carry the source `"Artifact"`; a gain of 0 VP is not added.

| Artifact | Effects |
|---|---|
| `Immediate3Credits3Ores` | `ResourcesGain` of 3 credits and 3 ore |
| `Immediate3Knowledge1Qic` | `ResourcesGain` of 3 knowledge and 1 Q.I.C. |
| `Immediate5Credits2Ores` | `ResourcesGain` of 5 credits and 2 ore |
| `Immediate3PointsPerDeepSpaceSector` | `PointsGain` of 3 x `LostFleetRules.DeepSpaceSectorsColonizedBy` |
| `RescoreFederationToken` | the effects and the decision of `FederationTokenUtils.RescoreOwnToken(Player, game)`, as the Twilight's case of `ShipActionHandler` uses them |
| `Immediate3PointsPerGaiaformationLevel` | `PointsGain` of 3 x the player's steps in `ResearchTrackType.Gaiaformation` |
| `Immediate3PointsPlus1PerPlanetType` | `PointsGain` of 3 + `KnownPlanetTypes.Count` |
| `Immediate3PointsPerScienceLevel` | `PointsGain` of 3 x the player's steps in `ResearchTrackType.Science` |
| `Immediate3PointsPerAreaAtLevel3` | `PointsGain` of 3 x the research areas in which the player has 3 steps or more |

  - Nothing changes in `GameManager`: `ExamineArtifact` is an action of the turn, so `CheckTheTurnAllowsTheAction` refuses it after the turn's action and while a move is owed, and slice 4d's rule makes a mine owed by a rescored ship token due after it.

- [ ] **Step 1: Add the checklist rows:**

```markdown
| LF-SHIP-57 | A player with an Exploration Shuttle on the Twilight can examine an artifact there, as the action of a turn; without a shuttle on the Twilight they cannot | LF p.9 | tested |
| LF-SHIP-58 | Examining an artifact costs 6 power tokens, discarded to the supply from any of the areas I, II and III | LF p.9; LF art Boards/Ships/Twilight.webp | tested |
| LF-SHIP-59 | The player gains 1 artifact from the Twilight: it is gone for everyone, and a player may take several, each with its own action | LF p.9 | tested |
| LF-SHIP-60 | Artifact: gain 3 credits and 3 ore at once | LF art Boards/Artifacts/3c3o.webp | tested |
| LF-SHIP-61 | Artifact: gain 3 knowledge and 1 Q.I.C. at once | LF art Boards/Artifacts/3k1q.webp | tested |
| LF-SHIP-62 | Artifact: gain 5 credits and 2 ore at once | LF art Boards/Artifacts/5c2o.webp | tested |
| LF-SHIP-63 | Artifact: gain at once 3 VP for each deep space sector in which you have colonized a planet | LF art Boards/Artifacts/deep.webp | tested |
| LF-SHIP-64 | Artifact: score one of your federation tokens again, with all its immediate effects | LF art Boards/Artifacts/fed.webp; LF p.13 | tested |
| LF-SHIP-65 | Artifact: gain at once 3 VP for each level you have reached in the Gaia Project research area | LF p.15; LF art Boards/Artifacts/gaia.webp | tested |
| LF-SHIP-66 | Artifact: gain at once 3 VP for each level you have reached in the Science research area | LF p.15; LF art Boards/Artifacts/sci.webp | tested |
| LF-SHIP-67 | Artifact: gain at once 3 VP and 1 VP for each planet type you have colonized | LF art Boards/Artifacts/planet.webp | tested |
| LF-SHIP-68 | Artifact: gain at once 3 VP for each research area in which you have reached at least level 3 | LF p.15; LF art Boards/Artifacts/track.webp | tested |
```

- [ ] **Step 2: Write the failing tests.** Both classes share what their summary says: `Game(a, b)` is `RuleGame.StartLostFleet(s => { s.Artifacts = new[] { a, b }; s.RoundScoringTiles = Tiles; }, Race.Terrans, Race.Xenos).SkipSetupWithDefaults()` with the Terrans' shuttle put on the Twilight (`WithShuttle`), the Terrans playing first, their mines on `1-7` and `3-16`, their power set to 4, 4, 0 (`RuleSteps.SetPower`); `Tiles` is `PointsPerTradingStation3, PointsPerMine2, PointsPerTradingStation4, PointsPerGaiaPlanet3, PointsPerGaiaPlanet4, PointsPerBigBuilding5` (round 1 scores no mine and no research step). `Examine(a)` is `new ExamineArtifactAction { Artifact = a }`. The filler artifact of a test that needs only one is `Immediate3PointsPerScienceLevel` with the Terrans at Science level 0: it gives nothing.

  `ExamineArtifactTests.cs`:

```csharp
[Fact][Trait("Rule", "LF-SHIP-57")] public void AShuttleOnTheTwilightLetsThePlayerExamine()
// with the shuttle: Examine is accepted. A second game with the Terrans' shuttle on the Eclipse only: refused cleanly
// ("Exploration Shuttle on the Twilight"), their tokens and the Twilight's artifacts as before
[Fact][Trait("Rule", "LF-SHIP-57")] public void ExaminingIsTheActionOfTheTurn()
// after Examine the pending decision is the end of the turn; a second Examine (12 tokens given first) and a power action
// they could pay are refused cleanly ("already taken this turn's action"); PassTurnAction gives the turn to the Xenos. A second game: after the Twilight's
// knowledge action (ShipActionAction for its space 3, 1 knowledge given: a mine, a Gaia project or an exploration is
// owed) Examine is refused ("Your action is not over"), and the owed move is still the one asked for
[Theory][Trait("Rule", "LF-SHIP-58")]
[InlineData(4, 4, 0, 0, 2, 0)][InlineData(2, 2, 2, 0, 0, 0)][InlineData(0, 3, 5, 0, 0, 2)][InlineData(7, 0, 0, 1, 0, 0)]
public void SixPowerTokensAreDiscarded(int i, int ii, int iii, int leftI, int leftII, int leftIII)
// RuleSteps.SetPower(state, i, ii, iii), then the filler artifact: the three areas hold leftI, leftII, leftIII (area I
// first, then II, then III: the author's call 1), the Gaia area what it held; ore, credits, knowledge, Q.I.C. and VP are
// what they were: nothing else is paid
[Fact][Trait("Rule", "LF-SHIP-58")] public void FewerThanSixTokensInTheThreeAreasAreNotEnough()
// power 1, 1, 3: refused cleanly ("6 power tokens"). Power 0, 0, 5 with 3 tokens in the Gaia area (SetPower's fourth
// argument): refused the same way. Both times the tokens and the artifact are where they were
[Fact][Trait("Rule", "LF-SHIP-58")] public void TheCostIsTokensNotPower()
// the author's call 2: StartLostFleet(..., Race.Nevlas, Race.Terrans), the Nevlas with their planetary institute
// (PlaceBuilding), a shuttle on the Twilight and power 0, 0, 3 (worth 6 power for them): refused cleanly; with 0, 0, 6:
// accepted, and area III is empty
[Fact][Trait("Kind", "Other")] public void TheTaklonsBrainstoneGoesLast()
// the author's call 1: StartLostFleet(..., Race.Taklons, Race.Terrans), a shuttle on the Twilight. Power 3, 2, 0 with the
// brainstone in area I (5 tokens and the brainstone): accepted, the three areas are empty and the brainstone is
// BrainstoneLocation.Removed. A second game with 4, 2, 0 and the brainstone in area I: accepted, the areas are empty of
// ordinary tokens and the brainstone is still in area I
[Fact][Trait("Rule", "LF-SHIP-59")] public void AnArtifactTakenIsGoneAndTheOtherKeepsItsPlace()
// Game(Immediate3PointsPerScienceLevel, Immediate3PointsPerAreaAtLevel3), both players with a shuttle on the Twilight and
// 6 tokens: the Terrans take the second: the Twilight's Artifacts is [Immediate3PointsPerScienceLevel, null], the Terrans'
// Artifacts is [Immediate3PointsPerAreaAtLevel3], the Xenos' is null. After the Terrans' PassTurnAction the Xenos are
// refused the taken one cleanly ("not on the Twilight") and take the first: [null, null], and ExaminableArtifacts is
// empty for both
[Fact][Trait("Rule", "LF-SHIP-59")] public void APlayerMayTakeSeveralEachWithItsOwnAction()
// the Terrans with power 6, 6, 0 take one artifact, end the turn, and when the turn is theirs again
// (RuleSteps.PassUntilTurnOf) take the other: both are theirs, in the order taken
[Fact][Trait("Kind", "Other")] public void AnArtifactThatLiesNowhereIsRefused()
// each a clean refusal, the game unchanged: (ArtifactType)99 and an artifact that was not dealt ("not on the Twilight");
// a game whose Twilight has Artifacts null (EditGame, as a game stored before this part; "not on the Twilight"); a base
// game (RuleGame.Start(Terrans, Xenos).SkipSetupWithDefaults()) and a solo game in its rounds
// (StartLostFleetSolo(Terrans, Itars).SkipSetupWithDefaults(), as ShipActionTests' Solo(); without the skip the solo
// game is still in its setup and the refusal would say "during the rounds"), both "not part of this game"; the 2-player
// game still in its setup ("during the rounds")
[Fact][Trait("Kind", "Other")] public void WhatIsOfferedIsWhatIsAccepted()
// Game(Immediate3Credits3Ores, RescoreFederationToken). ExaminableArtifacts for the Terrans: [Immediate3Credits3Ores]
// (no federation token); with a token (FederationToken.FromBonus(FederationTokenType.Credits)) both, in the order of
// their places; with power 1, 1, 3 none; for the Xenos (no shuttle) none; in the setup, in a base game and in a solo
// game in its rounds none. Each offered artifact, played on a fresh game arranged the same way, is accepted
[Fact][Trait("Kind", "Other")] public void TakingAnArtifactIsRecordedAndABaseGameWritesNothingNew()
// the log of the Terrans' Examine holds exactly one event of kind ArtifactTaken, with their id and the artifact. A base
// game after a mine and a turn's end: its stored document (GameDocumentSerializer.ToJson) holds no "Artifact"
[Fact][Trait("Kind", "Other")] public void ARollbackReplaysTheExamination()
// A rollback rebuilds the game from its stored start and replays the stored moves: nothing EditGame arranged is in that
// start, so this test plays legal moves only, on StartLostFleet(s => { s.Artifacts = new[] { Immediate3Credits3Ores,
// Immediate3PointsPerScienceLevel }; s.RoundScoringTiles = Tiles; }, Terrans, Xenos).SkipSetupWithDefaults() without
// WithShuttle. The Terrans explore the Twilight (I1-0 is 2 spaces from 1-7, in reach with their starting Q.I.C.: the committed
// Rules.Test/LostFleet/ExploreSpaceshipTests.cs says so in its class summary, and its own rollback test explores the
// Twilight this way on StartLostFleet(Terrans, Xenos).SkipSetupWithDefaults(); 5 of their 10 VP) and end the turn; the Xenos pass the round
// (RuleSteps.Pass(RuleSteps.FreeBooster(g))); the Terrans examine Immediate3Credits3Ores and end the turn. Only then the
// expected summary is taken (GameManager.GetGameAtAction also replays a PassTurn that follows the action asked for: say
// so in a comment): the Terrans' resources, power areas, VP and Artifacts, the Twilight's shuttles and Artifacts.
// Summary(g.GameAtAction(<the id of the examination>)) equals it, and GameAtAction(<the id of the exploration>) has
// both artifacts on the Twilight, none for the Terrans, and their power tokens as the setup left them
```

  `ArtifactEffectTests.cs` (each test states the Terrans' resources and VP before and after: exactly the artifact's gain besides the 6 tokens):

```csharp
[Fact][Trait("Rule", "LF-SHIP-60")] public void ThreeCreditsAndThreeOre()                 // +3 credits, +3 ore, nothing else
[Fact][Trait("Rule", "LF-SHIP-61")] public void ThreeKnowledgeAndAQic()                   // +3 knowledge, +1 Q.I.C., nothing else
[Fact][Trait("Rule", "LF-SHIP-62")] public void FiveCreditsAndTwoOre()                    // +5 credits, +2 ore, nothing else
[Fact][Trait("Rule", "LF-SHIP-63")] public void ThreePointsForEachDeepSpaceSectorColonized()
// On the board of Boards.LostFleet(2) the deep space tile 11a (turn 0) holds a protoplanet on 11a-0 and asteroids on
// 11a-1, the tile 12b (turn 1) asteroids on 12b-1, the tile 13a (turn 2) a Transdim planet on 13a-2; I2-0 is the
// interspace asteroids. The test first states those five (TileKind and PlanetType read from the map), so that a
// change of the board fails here. With the Terrans' mines put (PlaceBuilding) on 11a-0, 11a-1 and 12b-1: +6 VP (two
// tiles, not three planets) and LostFleetRules.DeepSpaceSectorsColonizedBy is 2. A second game with a mine on I2-0 and
// a Gaiaformer of theirs on 13a-2 (arranged as Rules.Test/Gaia arranges one) and nothing else in deep space: +0 VP,
// and the artifact is theirs all the same. A base game: DeepSpaceSectorsColonizedBy is 0
[Fact][Trait("Rule", "LF-SHIP-64")] public void AFederationTokenIsScoredAgain()
// the Terrans owning the token Credits (FederationToken.FromBonus): +7 VP and +6 credits (FEDTOKEN-08, RB p.2), the token still
// green side up, the end of the turn pending. Owning Credits and Ores: the pending decision is the choice of the token
// (SelectFederationTokenToScoreDecision), and RescoreFederationTokenAction for Ores gives 7 VP and 2 ore (FEDTOKEN-07). Without a
// token: refused cleanly ("no federation token"), their tokens and the artifact where they were (the author's call 3)
[Fact][Trait("Kind", "Other")] public void TheFederationArtifactRepeatsAShipTokensMineOrTile()
// slice 4d's tokens: the Terrans owning only ShipMineWith3Steps: after Examine they are left with ColonizePlanet and
// PassTurn, the mine due with 3 temporary steps; owning only ShipTechnologyTile: the choice of a tech tile is pending
[Fact][Trait("Rule", "LF-SHIP-65")] public void ThreePointsForEachLevelOfTheGaiaProjectArea()
// the Terrans' Gaiaformation steps set to 3 (Edit; they start at 1): +9 VP; in a second game set to 0: +0 VP
[Fact][Trait("Rule", "LF-SHIP-66")] public void ThreePointsForEachLevelOfScience()
// Science set to 5: +15 VP (the rulebook's example); Science 2 and every other area at 5: +6 VP
[Fact][Trait("Rule", "LF-SHIP-67")] public void ThreePointsAndOneForEachPlanetType()
// after the default setup the Terrans have colonized 1 planet type: +4 VP; with KnownPlanetTypes set to Terra, Ice,
// Gaia and Asteroids: +7 VP
[Fact][Trait("Rule", "LF-SHIP-68")] public void ThreePointsForEachAreaAtLevelThreeOrMore()
// Terraformation 3, Navigation 4, Science 5, Economy 2, the others 0: +9 VP; every area at 2: +0 VP
[Theory][Trait("Kind", "Other")]
[InlineData(ArtifactType.AsteroidMine)][InlineData(ArtifactType.ProtoplanetMine)]
[InlineData(ArtifactType.Income1Knowledge1Ore)][InlineData(ArtifactType.IncomePowerTokensInAreaThree)]
public void TheOtherFourWaitForTheirTasks(ArtifactType artifact)
// refused cleanly ("not available yet"), nothing paid; left out of ExaminableArtifacts (Tasks 3 and 4 remove their rows)
```

- [ ] **Step 3:** Run `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "FullyQualifiedName~ExamineArtifactTests|FullyQualifiedName~ArtifactEffectTests"`: FAIL (compile error).
- [ ] **Step 4:** Implement.
- [ ] **Step 5:** Run `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "Status!=KnownBug"`, `timeout 30m dotnet test ./Backend/Test/Engine.Test/ --filter "Category!=LocalSupabase"` (the stored-members guard checks the new members of `PlayerState` and `MoveEvent`), `timeout 30m dotnet test ./Backend/Test/Server.Test/`, `cd Frontend/Web && pnpm check`: all PASS, 0 errors. Read the two members of `enums.ts` back against the C# side and say in the report that you did.
- [ ] **Step 6: Commit**

```bash
git add Backend Frontend/Web/src/lib/dto
git commit -m "feat(engine): examining an artifact of the Twilight" -m "A player with a shuttle on the Twilight discards 6 power tokens and takes one artifact, as the action of a turn. Nine of the thirteen: resources, victory points by levels, sectors and planet types, a federation token scored again." -m "<co-author line>"
```

---

### Task 3: The two artifacts that count as a mine

**Commit rule:** commit on `feat/lost-fleet-artifacts` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

**Files:**
- Modify: `Backend/Libraries/Engine/Logic/LostFleet/ArtifactRules.cs`, `Backend/Libraries/Engine/Logic/ActionHandlers/Rounds/ExamineArtifactActionHandler.cs`, `Backend/Libraries/Engine/Logic/Entities/Effects/ArtifactTakenEffect.cs`
- Modify: `Backend/Libraries/Engine/Logic/Utils/PointUtils.cs` (`GetPointsForBooster`, `CountElements`), `Backend/Libraries/Engine/Logic/GameManager.cs` (the `CountElements` of `UpdateFinalScorings`), `Backend/Libraries/Engine/Logic/ActionHandlers/Rounds/ChooseTechnologyTileActionHandler.cs` (the gain of `Immediate2PointsPerMine`)
- Modify: `Backend/Test/Rules.Test/CHECKLIST.md`, `Backend/Test/Rules.Test/LostFleet/ArtifactEffectTests.cs` (two rows of `TheOtherFourWaitForTheirTasks` go); Create: `Backend/Test/Rules.Test/LostFleet/ArtifactMineTests.cs`

**Interfaces:**
- Consumes: Tasks 1 and 2; `PointUtils.GetPointsForBuildingStructure(BuildingType.Mine, playerId, planetType, game)` (what building a mine scores: the round's tile, the advanced tile).
- Produces:

```csharp
// ArtifactRules
public const int PointsOfAMineArtifact = 7;                 // LF p.15
/// <summary>The planet an artifact colonizes without a mine being built (LF p.15): asteroids, a protoplanet; null for the other eleven.</summary>
public static PlanetType? PlanetOf(ArtifactType artifact);
/// <summary>
/// The mines a player's artifacts stand for ("counts for all purposes as a mine", LF p.15): the artifacts of theirs that
/// colonize a planet. 0 for a player without artifacts.
/// </summary>
public static int Mines(PlayerState state);
```

  - `ExamineArtifactActionHandler`, for `AsteroidMine` and `ProtoplanetMine` (their line "not available yet" goes): `PointsGain(7)`; the gains of `PointUtils.GetPointsForBuildingStructure(BuildingType.Mine, Player.Id, <the planet>, game)` ("as if you are currently building a mine"); for the Geodens with their planetary institute, when the planet type is new to them, `ResourcesGain` of 3 knowledge with the source `"Planetary Institute"`, as `ColonizePlanetActionHandler` gives it. Nothing else of a mine: no `BuildingDeployedEffect`, no `HexColonizedEffect` (it would file a sector), no `IncomeVariationEffect`, no 6 VP of a protoplanet, no Gaiaformer, no power for neighbours, no terraforming.
  - `ArtifactTakenEffect`: when `ArtifactRules.PlanetOf` answers, that planet type is added to the player's `KnownPlanetTypes` unless it is there. Everything that reads the player's planet types (the final scoring, the tiles and the actions "per planet type", the view) then counts it with no further change.
  - The four places that count a player's mines without their hexes add `ArtifactRules.Mines(state)`, each beside the `HasLostPlanet` it already adds: the booster `PassPointsPerMineGainOre` in `PointUtils.GetPointsForBooster`; `BuildingsOnTheMap` in `PointUtils.CountElements` and in the `CountElements` of `GameManager.UpdateFinalScorings`; the gain of the advanced tile `Immediate2PointsPerMine` in `ChooseTechnologyTileActionHandler`. Run `rg -n "HasLostPlanet" Backend/Libraries Backend/Server` and read every other hit: one that counts mines for a rule gets the same addition, and the report names it (on 2026-12-04 the only other hits were `DeployedBuildings`, the member and its copy, and `BuildingDeployedEffect`, which sets it: neither counts); `Buildings.Mines` itself, the income of the mines, `BuildingUtils.HasSpareBuildingsOfType` and the views' `Mines` are not touched.

- [ ] **Step 1: Add the checklist rows:**

```markdown
| LF-SHIP-69 | Artifact: gain 7 VP at once; it counts as if a mine were being built on asteroids | LF p.15; LF art Boards/Artifacts/asteroid.webp | tested |
| LF-SHIP-70 | Artifact: gain 7 VP at once; it counts as if a mine were being built on a protoplanet | LF p.15; LF art Boards/Artifacts/proto.webp | tested |
| LF-SHIP-71 | The mine of such an artifact is not placed and belongs to no sector: no new sector is colonized, and a protoplanet's 6 VP are not gained | LF p.15 | tested |
| LF-SHIP-72 | For the rest of the game such an artifact counts for all purposes as a mine on asteroids or on a protoplanet | LF p.15 | tested |
```

- [ ] **Step 2: Write the failing tests** (`ArtifactMineTests.cs`; `Game(a, b)`, `Tiles` and `Examine` as in Task 2, the class summary says so; after the default setup the Terrans have 2 mines and 1 planet type):

```csharp
[Fact][Trait("Rule", "LF-SHIP-69")] public void TheAsteroidArtifactGivesSevenPointsAndAsteroidsAsAPlanetType()
// +7 VP exactly; KnownPlanetTypes gains Asteroids (2 types); ArtifactRules.Mines is 1. Taken with every Gaiaformer of the
// Terrans unavailable (Edit): accepted all the same, and none is retired
[Fact][Trait("Rule", "LF-SHIP-70")] public void TheProtoplanetArtifactGivesSevenPointsAndAProtoplanetAsAPlanetType()
// +7 VP exactly (not 13); KnownPlanetTypes gains Protoplanet; ArtifactRules.Mines is 1. Game(AsteroidMine,
// ProtoplanetMine) with both taken in two turns: 3 planet types, Mines is 2
[Fact][Trait("Rule", "LF-SHIP-71")] public void NoSectorNoMineOnTheMapAndNoMineOffTheFactionBoard()
// after ProtoplanetMine: ColonizedSectors is what it was; no hex of the map gained a building; Buildings.Mines is still 2;
// the income of the next round (RuleSteps.IncomeOfNextRound(g, Race.Terrans, RoundBoosterType.TerraformActionGainCredits))
// equals that of the same game in which the Terrans took the filler artifact (both games with s.RoundScoringTiles = Tiles
// and s.RoundBoosters = Enum.GetValues<RoundBoosterType>().Take(5).ToArray(), as slice 4e's EconomyTileTests dictates
// them: that list holds TerraformActionGainCredits); a player whose Buildings.Mines is 8 (Edit) takes it all the same
[Fact][Trait("Rule", "LF-SHIP-72")] public void WhenTakenItScoresWhatBuildingAMineScores()
// Game with PointsPerMine2 as the tile of round 1 (the first of s.RoundScoringTiles): 7 + 2 VP. A game with the advanced
// tile Passive3PointsPerMine (TechSteps.GiveAdvancedTile) and Tiles: 7 + 3 VP. StartLostFleet(..., Race.Geodens,
// Race.Terrans) with the Geodens' planetary institute (PlaceBuilding) and a shuttle on the Twilight: +3 knowledge with
// the 7 VP; in a second such game with Asteroids already among their KnownPlanetTypes (Edit): no knowledge, and the
// number of their planet types does not change
[Fact][Trait("Rule", "LF-SHIP-72")] public void ItIsCountedWhereverMinesAreCounted()
// (a) the booster: a game with s.RoundBoosters = { GainOreGainKnowledge, GainPowerTokensGainOre, GainCreditsGainQic,
// TerraformActionGainCredits, PassPointsPerMineGainOre } (not slice 4e's first five members, which leave that booster
// out: it is member 5) and s.RoundScoringTiles = Tiles, set up with RuleGame.SkipSetup: the Terrans on 1-7 and 3-16 with PassPointsPerMineGainOre, the Xenos on 1-8, 2-10
// and 3-18 with GainOreGainKnowledge (SkipSetup throws unless both races have their hexes and a booster), so that the
// pass below takes a booster that is still free: after AsteroidMine and the turn's end, their pass in a
// later turn gives 2 + 1 VP (2 mines and the artifact: the booster gives 1 VP per mine). (b) the advanced tile "2 VP per mine": after AsteroidMine
// the Terrans take the extension's tile Boards.LostFleetExtensionTile (Immediate2PointsPerMine) as slice 4e's
// ExtensionTileTests takes it, in a later turn of theirs, with the steps of that class's private ReadyForATile copied
// into this class (a standard tile to cover, a green federation token, a trading station on 3-16 upgraded to a research
// lab, 25 VP set while the tile choice is pending): it gives 2 x (1 mine + 1) = 4 VP. (c) the final scoring: a game with s.FinalScoringTiles = { BuildingsOnTheMap,
// KnownPlanetTypes }: after AsteroidMine and g.SkipToGameEnd() the Terrans' count on the first tile is 3 (2 mines and the
// artifact) and on the second 2 (Terra and asteroids)
[Fact][Trait("Kind", "Other")] public void APlayerWithoutArtifactsCountsNoArtifactMine()
// ArtifactRules.Mines is 0 for the Xenos (Artifacts null) and for the Terrans after Immediate3Credits3Ores;
// ArtifactRules.PlanetOf is null for the eleven other artifacts (a theory over them, or a loop)
```

  In `ArtifactEffectTests.TheOtherFourWaitForTheirTasks` the rows `AsteroidMine` and `ProtoplanetMine` go.

- [ ] **Step 3:** Run `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "FullyQualifiedName~ArtifactMineTests"`: FAIL (compile error).
- [ ] **Step 4:** Implement.
- [ ] **Step 5:** Run `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "Status!=KnownBug"`, `timeout 30m dotnet test ./Backend/Test/Engine.Test/ --filter "Category!=LocalSupabase"`, `timeout 30m dotnet test ./Backend/Test/Server.Test/`: all PASS. The base tests of the booster, of the two advanced tiles and of the final scoring are not edited: a player without artifacts counts what they counted.
- [ ] **Step 6: Commit**

```bash
git add Backend
git commit -m "feat(engine): the two artifacts that count as a mine" -m "7 VP, what building a mine scores, and asteroids or a protoplanet as a planet type; no mine is placed and no sector colonized. The booster, the tiles and the final scoring that count mines count them." -m "<co-author line>"
```

---

### Task 4: The two artifacts with an income

**Commit rule:** commit on `feat/lost-fleet-artifacts` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

Follow the `api-contract` skill: both sides of the contract in this task's commit. (The stored incomes gain a kind, `AreaThreePowerTokenIncome`, in `Income`'s `[JsonDerivedType]` list; the website does not read the stored incomes, and the view's income is Task 5's.)

**Files:**
- Modify: `Backend/Libraries/Engine/Enums/IncomeSource.cs`, `IncomeType.cs`; `Backend/Libraries/Engine/Model/Players/Income.cs`; `Backend/Libraries/Engine/Logic/Utils/IncomeUtils.cs`; `Backend/Libraries/Engine/Logic/GameManager.cs` (the income phase of `PerformUpkeep`); `Backend/Libraries/Engine/Logic/ActionHandlers/Rounds/ExamineArtifactActionHandler.cs`
- Modify: `Backend/Test/Rules.Test/CHECKLIST.md`, `Backend/Test/Rules.Test/LostFleet/ArtifactEffectTests.cs` (`TheOtherFourWaitForTheirTasks` goes); Create: `Backend/Test/Rules.Test/LostFleet/ArtifactIncomeTests.cs`

**Interfaces:**
- Consumes: Tasks 1 and 2; slice 4d's `AreaThreePowerTokensGain(int tokens)`; slice 4e's `IncomeUtils.UpdateIncomeFrom(source, player, economyTile)` and its lines in the income phase; `RuleSteps.IncomeOfNextRound`.
- Produces:

```csharp
// IncomeSource, appended after StandardTechnologyTile
Artifact,
// IncomeType, appended after slice 4e's Points (value 4)
AreaThreePowerToken

// Model/Players/Income.cs — [JsonDerivedType(typeof(AreaThreePowerTokenIncome), nameof(AreaThreePowerTokenIncome))] appended to Income's list
/// <summary>New power tokens placed in area III in each income phase: the artifact of LF p.15. No game without a Twilight holds one.</summary>
public class AreaThreePowerTokenIncome : Income
{
	public override IncomeType Type => IncomeType.AreaThreePowerToken;
	public int PowerTokens { get; set; }
	public override Income Clone();
}
```

  - `IncomeUtils.UpdateIncomeFrom` gains the case `IncomeSource.Artifact`: the player's incomes without those of that source, then, for each artifact of `player.State.Artifacts`: `Income1Knowledge1Ore` a `ResourceIncome` of 1 knowledge and 1 ore, `IncomePowerTokensInAreaThree` an `AreaThreePowerTokenIncome` of 2; each with `SourceType = IncomeSource.Artifact` and `SourceId` the member's name. The other artifacts add nothing.
  - `ExamineArtifactActionHandler`, for these two (their line "not available yet" goes, and with it the line itself): `IncomeVariationEffect(IncomeSource.Artifact)`, which `ActionEffectsApplier` applies after `ArtifactTakenEffect`. Nothing is gained at once.
  - The income phase: after the player's resources (and slice 4e's VP), the sum of their `AreaThreePowerTokenIncome`, when above 0, is gained with `ApplyIncome(game, new AreaThreePowerTokensGain(tokens) { PlayerId = p.Id })`: whether or not the order of their power incomes must be decided, and never part of that decision (`SortIncomesDecision` is not touched: these tokens are not charged and change no charge). The resource income of the other artifact is in the sum the phase already pays.

- [ ] **Step 1: Add the checklist rows:**

```markdown
| LF-SHIP-73 | Artifact: 1 knowledge and 1 ore in each income phase | LF art Boards/Artifacts/1k1o.webp | tested |
| LF-SHIP-74 | Artifact: 2 power tokens in each income phase, placed in area III | LF p.15; LF art Boards/Artifacts/pwt.webp | tested |
```

- [ ] **Step 2: Write the failing tests** (`ArtifactIncomeTests.cs`; the class summary explains the measure. `Pair(artifact)` makes two games alike, both with `s.RoundBoosters` and `s.RoundScoringTiles` dictated as slice 4e's `EconomyTileTests.Game` dictates them (`Enum.GetValues<RoundBoosterType>().Take(5)`, which holds `TerraformActionGainCredits`, and its six tiles), and in both the Terrans' shuttle on the Twilight and their power 6, 4, 0; in the first the Terrans take the artifact and end the turn, in the second they take the filler artifact and end the turn, so that both paid 6 tokens. Each is then played through `RuleSteps.IncomeOfNextRound(g, Race.Terrans, RoundBoosterType.TerraformActionGainCredits)`. That helper sets the player's power to 12, 0, 0 before it measures, in both games, so one call measures one income phase and nothing adds up across calls. "The round after" is a second call on both games; the Terrans then hold `TerraformActionGainCredits`, and a pass with a booster that is taken is refused, so the second call names a booster that is free in both games at that moment (`RuleSteps.FreeBooster` read on the first game, and stated free in the second: the two were played alike)):

```csharp
[Fact][Trait("Rule", "LF-SHIP-73")] public void OneKnowledgeAndOneOreInEachIncomePhase()
// Pair(Income1Knowledge1Ore): right after the examination the two games' resources are equal (nothing at once); the
// difference of the two IncomeGained is IncomeGained(1, 0, 1, 0, 0); the second call (the round after) gives the same
// difference again
[Fact][Trait("Rule", "LF-SHIP-74")] public void TwoPowerTokensInAreaThreeInEachIncomePhase()
// Pair(IncomePowerTokensInAreaThree): right after the examination the two games' power areas are equal; after the next
// income phase the first game's area III holds exactly 2 tokens more and its areas I and II what the second game's
// hold; the second call (the round after) shows exactly 2 more in area III again (not 4: the helper sets the areas
// anew before each income phase)
[Fact][Trait("Kind", "Other")] public void TheTokensArriveOnceAlsoWhenThePowerIncomesAreSorted()
// Pair(IncomePowerTokensInAreaThree) with the Terrans' planetary institute in both (PlaceBuilding on 3-16: 4 power and 1
// power token of income, whose order they must decide): the next round's income phase asks for the order (SkipToRound
// answers it) and the difference is still exactly 2 tokens in area III
[Fact][Trait("Kind", "Other")] public void TheIncomesAreStoredCopiedAndLeftOutOfABaseGame()
// after IncomePowerTokensInAreaThree the game read back from GameDocumentSerializer.ToJson holds the Terrans'
// AreaThreePowerTokenIncome of 2 with the source Artifact, and PlayerState.Clone() copies it as another object; after
// Income1Knowledge1Ore their incomes hold a ResourceIncome of 1 knowledge and 1 ore with that source. A base game
// (RuleGame.Start(Terrans, Taklons).SkipSetupWithDefaults() and a round played): its document holds no
// "AreaThreePowerTokenIncome"
[Fact][Trait("Kind", "Other")] public void EveryArtifactIsNowAvailable()
// for each of the 13 members: on a Game holding it, with the Terrans owning the federation token Credits,
// ExaminableArtifacts holds it and Examine is accepted
```

  `ArtifactEffectTests.TheOtherFourWaitForTheirTasks` goes.

- [ ] **Step 3:** Run `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "FullyQualifiedName~ArtifactIncomeTests"`: FAIL (compile error).
- [ ] **Step 4:** Implement.
- [ ] **Step 5:** Run `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "Status!=KnownBug"`, `timeout 30m dotnet test ./Backend/Test/Engine.Test/ --filter "Category!=LocalSupabase"` (the stored-format tests meet the new `Income` subclass), `timeout 30m dotnet test ./Backend/Test/Server.Test/`: all PASS.
- [ ] **Step 6: Commit**

```bash
git add Backend
git commit -m "feat(engine): the two artifacts with an income" -m "1 knowledge and 1 ore, or 2 power tokens placed in area III, in each income phase." -m "<co-author line>"
```

---

### Task 5: The server shows the artifacts and offers the examination, and the page posts it

**Commit rule:** commit on `feat/lost-fleet-artifacts` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

Follow the `api-contract` skill: both sides of the contract in this task's commit.

**Files:**
- Create: `Backend/Libraries/ViewModels/Actions/ExamineArtifactActionViewModel.cs`
- Modify: `Backend/Libraries/ViewModels/Board/ShipViewModel.cs`, `Players/PlayerStateViewModel.cs`, `Players/IncomeViewModel.cs`, `AvailableActions/InteractionStateViewModel.cs`, `Game/MoveEventViewModel.cs`
- Modify: `Backend/Server/Games/Views/BoardViews.cs`, `PlayerViews.cs`, `LogViews.cs` (`MoveEvents`), `ActivePlayerResolver.cs`; `Backend/Server/Games/ActionReader.cs`
- Modify: `Frontend/Web/src/lib/dto/enums.ts`, `interfaces.ts`; `Frontend/Web/src/lib/utils/types.ts`, `localization.ts`; `Frontend/Web/src/lib/game-page/workflows/action-workflow.base.svelte.ts`, `workflows/utils.ts`; Create: `Frontend/Web/src/lib/game-page/workflows/rounds-phase/examine-artifact.workflow.ts`
- Create: `Backend/Test/Server.Test/ExamineArtifactTests.cs`; Modify: `Backend/Test/Server.Test/DictatedSetupTests.cs`

**Interfaces:**
- Consumes: `ShipState.Artifacts`, `PlayerState.Artifacts`, `MoveEvent.Artifact`, `AreaThreePowerTokenIncome`, `ExamineArtifactActionHandler.ExaminableArtifacts`.
- Produces:

```csharp
// ViewModels/Actions/ExamineArtifactActionViewModel.cs, as ShipActionViewModel is built
public class ExamineArtifactActionViewModel : ActionViewModel     // Type => ActionType.ExamineArtifact; ArtifactType Artifact
// ShipViewModel
/// <summary>The Twilight's artifact places in order: the artifact on each, null once taken. Null, and left out, on a ship without the list.</summary>
[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
public List<ArtifactType?> Artifacts { get; set; }
// PlayerStateViewModel
/// <summary>The artifacts the player took, in the order taken; null, and left out, when none.</summary>
[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
public List<ArtifactType> Artifacts { get; set; }
// IncomeViewModel
/// <summary>The power tokens placed in area III in each income phase (an artifact); null when there are none, and then left out.</summary>
[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
public int? AreaThreePowerTokens { get; set; }
// InteractionStateViewModel
/// <summary>The artifacts of the Twilight the player can take; only on that action.</summary>
[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
public List<ArtifactType> ClickableArtifacts { get; set; }
// MoveEventViewModel
[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
public ArtifactType? Artifact { get; set; }
```

```ts
// enums.ts, appended after the last enum, in the engine's order
export enum ArtifactType {
	Income1Knowledge1Ore, Immediate3Credits3Ores, Immediate3Knowledge1Qic, Immediate5Credits2Ores, AsteroidMine,
	Immediate3PointsPerDeepSpaceSector, RescoreFederationToken, Immediate3PointsPerGaiaformationLevel,
	Immediate3PointsPlus1PerPlanetType, ProtoplanetMine, IncomePowerTokensInAreaThree, Immediate3PointsPerScienceLevel,
	Immediate3PointsPerAreaAtLevel3,
}
// interfaces.ts
// ShipDto
/** The Twilight's artifact places in order: the artifact on each, null once taken. Absent on the other ships and in a game set up before the artifacts. */
artifacts?: (ArtifactType | null)[];
// PlayerStateDto
/** The artifacts the player took from the Twilight: absent when none. */
artifacts?: ArtifactType[];
// IncomeDto
/** The power tokens placed in area III in each income phase (an artifact): absent when there are none. */
areaThreePowerTokens?: number;
// InteractionStateDto
/** the artifacts of the Twilight the player can take, only on that action */
clickableArtifacts?: ArtifactType[];
// MoveEventDto
artifact?: ArtifactType;
// utils/types.ts, InteractiveElementType, appended
/** an artifact on the Twilight: its id is the ArtifactType */
Artifact
```

  - `BoardViews`: a ship's `Artifacts` is the stored list as it is (the nulls kept: they are the empty places), null when the ship has none. `PlayerViews`: `Artifacts` is the player's list, null when null or empty; `Income`'s `AreaThreePowerTokens` is the sum of the `AreaThreePowerTokenIncome` of the incomes the view already counts, null when 0 (the resource income of the other artifact is in the sums the view already makes). `LogViews.MoveEvents` copies `Artifact`.
  - `ActionReader`: `case ActionType.ExamineArtifact` reads an `ExamineArtifactActionViewModel` into an `ExamineArtifactAction`, as the case of `ShipAction` does.
  - `ActivePlayerResolver`, among the actions of a player who owes the turn's action, after the spaceship action: when `ExaminableArtifacts(game, player)` is not empty, `new AvailableActionViewModel { Type = ActionType.ExamineArtifact, Description = "Examine an artifact", InteractionState = new InteractionStateViewModel { ClickableArtifacts = <those> } }`. Nothing is added to the moves a player is left with: an examination is never owed.
  - Website. `localization.ts`: `'ArtifactType'` added to the union `LocalizableEnum` and to the `Map` `dictionaries`, with its own `Map<ArtifactType, string>` of the thirteen texts of the table of "The rules of this part" (`localizeEnum` answers "NOT LOCALIZED" for a missing entry and `pnpm check` does not see it: read the thirteen back against the table). `action-workflow.base.svelte.ts`: `enabled(InteractiveElementType.Artifact, is?.clickableArtifacts)`. `examine-artifact.workflow.ts`, built as `ShipActionWorkflow` is: `ExamineArtifactWorkflow(interaction: InteractionStateDto)` with the state `Select an artifact on the Twilight` (commands Abort, `view: ActiveView.Ships`) and a confirmation `Discard 6 power tokens and take the artifact: {its text}?` (commands Cancel and Confirm; the chosen artifact shown selected); Confirm posts `{ Type: ActionType.ExamineArtifact, Artifact: <the number> }`. `fromRoundsAction`: `case ActionType.ExamineArtifact` returns it. (The artifacts are not drawn before Task 6: until then the action is listed and its first step shows the Ships view with nothing to click, and Abort leaves it.)

- [ ] **Step 1: Write the failing tests** (`ExamineArtifactTests.cs`; the 2-player game is made as `ShipActionTests` of `Server.Test` makes its game, from `scripts/fixtures/setups/lost-fleet-2p.json`, which now names the artifacts `[1,4]`. The fixture names no round scoring tiles, and a mine artifact scores 2 VP more when round 1's tile is `PointsPerMine2`: this class's create command adds the key `roundScoringTiles` to the fixture's setup (the file is not changed; read it as a `JsonNode` and set the key, as `Server.Test/DictatedSetupTests.InDevelopment_AnExtensionTileThatIsNoAdvancedTileIsA400` changes a key), the six `Tiles` of Task 2 as their numbers, `[3,2,4,5,6,7]` (checked against `RoundScoringTileType` on 2026-12-04), so that round 1 scores no mine; positions are arranged in storage as that class arranges them (a shuttle with its `PutAShuttle`, the power areas on the player's state)):

```csharp
[Fact] public async Task TheTwilightShowsItsArtifacts()
// boardState.ships: the Twilight has artifacts [1,4]; the T F Mars and the Eclipse have no "artifacts" key; no player has
// one. With the first place set to null in storage: [null,4]
[Fact] public async Task AnArtifactIsOfferedWithAShuttleAndSixTokensAndAcceptedWhenPosted()
// the active player with a shuttle on the Twilight and power 3, 3, 0: ExamineArtifact is among the available actions with
// the description "Examine an artifact" and clickableArtifacts [1,4]. Posted {Type: ExamineArtifact, Artifact: 1} is
// handled: the view then shows the Twilight's artifacts [null,4], the player's artifacts [1], 3 credits and 3 ore more,
// the three power areas empty, the last log group's events with one of kind ArtifactTaken whose "artifact" is 1, and
// ExamineArtifact no longer among the actions (the turn's action is taken). On a fresh copy of the game the post of 4 is
// handled: the player's artifacts are [4], knownPlanetTypes is 1 more, buildings.mines is what it was, points exactly 7 more
// (round 1's tile is PointsPerTradingStation3 by the dictated tiles)
[Fact] public async Task NothingIsOfferedWithoutTheShuttleOrTheTokens()
// without a shuttle on the Twilight: ExamineArtifact is not offered, and the post of 1 is refused with "Exploration
// Shuttle on the Twilight" (asserted as ExploreSpaceshipTests asserts a refused post). With the shuttle and power 1, 1,
// 3: not offered, the post refused with "6 power tokens". The other player, not active, is offered nothing
[Fact] public async Task TheIncomeShowsTheArtifacts()
// the Twilight's artifacts set to [10, 0] in storage. Before: the active player's income has no "areaThreePowerTokens"
// key. The post of 10 is handled: the income holds areaThreePowerTokens 2. On a fresh copy the post of 0 is handled:
// the income's ores and knowledge are 1 more each
[Fact] public async Task NothingNewWithoutArtifacts()
// the views of a recorded base game (opening-2p), of the recording opening-solo-lost-fleet and of this class's game with
// the Twilight's Artifacts set to null in storage and a shuttle of the active player there: no "artifacts" key under any
// ship or player, no "clickableArtifacts", no "areaThreePowerTokens", no "artifact" in any event; ExamineArtifact is not
// offered, and in this class's game so arranged the post of 1 is refused with "not on the Twilight"
```

  In `Server.Test/DictatedSetupTests.cs` two more cases beside `InDevelopment_AnIllegalSetupIsA400WithItsReason` (or facts, as that file is built): the 2-player fixture's command with `"artifacts":[1]` answers 400 with "exactly 2 artifacts"; a base game's command with `"setup":{"artifacts":[1,4]}` answers 400 with "need a Lost Fleet game".

- [ ] **Step 2:** Run `timeout 30m dotnet test ./Backend/Test/Server.Test/ --filter "FullyQualifiedName~ExamineArtifactTests"`: FAIL. **Step 3:** implement. **Step 4:** run `timeout 30m dotnet test ./Backend/Test/Server.Test/` and `cd Frontend/Web && pnpm check`: all PASS (every recording: their Twilight holds no list, so no view of theirs changes), 0 errors. Read the enum, the five members of `interfaces.ts` and the thirteen texts back against the C# side and say in the report that you did.
- [ ] **Step 5: Commit**

```bash
git add Backend Frontend/Web/src
git commit -m "feat: the Twilight's artifacts are shown, offered, read and posted by the page" -m "The ships' view holds the Twilight's places, the players' views their artifacts and the income of area III; a player who can examine is offered the artifacts, and the page's workflow posts the choice." -m "<co-author line>"
```

---

### Task 6: The Ships view draws the artifacts, the player's area shows those taken

**Commit rule:** commit on `feat/lost-fleet-artifacts` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

**Shared machine:** the local database is shared with the owner's other checkout, whose apps may be running on ports 5080 and 3000: never reset the database, never stop the stack, never kill a process you did not start; this checkout's apps run on 5090 (API) and 3010 (website), and the robot takes `WALK_API_URL=http://localhost:5090 WALK_APP_URL=http://localhost:3010`.

**Files:**
- Create: `Frontend/Web/src/lib/game-page/game-board/Artifact.svelte`
- Modify: `Frontend/Web/src/lib/game-page/game-board/ships/Ship.svelte`, `ship-layouts.ts`; `Frontend/Web/src/lib/game-page/game-board/players/PlayerArea.svelte`, `InitializedPlayerBox.svelte`
- Modify: `Frontend/Web/src/lib/game-page/animation/anim-keys.ts`, `event-targets.ts`, `Sprite.svelte`; `Frontend/Web/src/lib/game-page/moves/event-parts.ts`; `Frontend/Web/src/lib/game-page/logs/EntryText.svelte`

**Interfaces:**
- Consumes: `ShipDto.artifacts`, `PlayerStateDto.artifacts`, `IncomeDto.areaThreePowerTokens`, `MoveEventDto.artifact`, `InteractiveElementType.Artifact`, the dictionary `'ArtifactType'` of Task 5.
- Produces (the robot of Task 7 relies on the `data-` attributes named here):
  - `Artifact.svelte` (`{ type: ArtifactType }`): the picture `Boards/Artifacts/{name}.webp` in a box of ratio 344 to 265, with the title `localizeEnum(type, 'ArtifactType')`. The names, in a `Record<ArtifactType, string>` so that `pnpm check` sees a missing one: `1k1o`, `3c3o`, `3k1q`, `5c2o`, `asteroid`, `deep`, `fed`, `gaia`, `planet`, `proto`, `pwt`, `sci`, `track` (the "Picture" column of the rules' table, in the enum's order).
  - `ship-layouts.ts`: `ShipLayout` gains the optional `artifactPlaces: [number, number][]` (the centres of the places in their order) and `artifactWidth: number`, given for the Twilight only. Starting values, read from the picture (the four ovals: upper left, upper right, lower left, lower right), to be corrected in Step 3: `[74.0, 27.9]`, `[90.0, 27.9]`, `[74.0, 71.1]`, `[89.7, 71.1]`, width `11.5`.
  - `Ship.svelte`: for each entry of `ship.artifacts` that is not null, at the place of its index: an element with `data-artifact="{the artifact's number}"` that is an animation target with `animKey.artifact(type)`, holding the `Artifact` and a click layer that is clickable and selected through `interactionState(store, InteractiveElementType.Artifact, type)` and calls `elementSelected(type, InteractiveElementType.Artifact)`, as an action space does. A null entry and a ship without the list draw nothing.
  - `anim-keys.ts`: `artifact: (artifact: ArtifactType) => string`, the key `artifact:` followed by the number. `event-targets.ts`: `SpriteSpec` gains `{ kind: 'artifact'; artifact: ArtifactType }`; `case MoveEventKind.ArtifactTaken` flies that sprite from the artifact's key to the player's box and marks the box changed (the flight is found only while the Ships view is shown, as for a ship's action space). `Sprite.svelte` draws the new kind with `Artifact`.
  - `event-parts.ts`: `EntryPart` gains `{ artifact: ArtifactType }`, and `clauseOf` answers `[text('Took'), { artifact: event.artifact! }]` for `ArtifactTaken`; it is not bookkeeping, so the short line of an examination is this clause. `EntryText.svelte` draws the part with `Artifact` at the width of a tile (`w-7`).
  - `PlayerArea.svelte`: with `player.state.artifacts` there, a row under the technology tiles, each artifact 8% wide in an element with `data-own-artifact="{the number}"`.
  - `InitializedPlayerBox.svelte`: beside the mines (after "+LP"), `+A` once for each of the player's artifacts that is `AsteroidMine` or `ProtoplanetMine`, in an element with `data-artifact-mines="{how many}"` and the title `Artifacts that count as a mine`; in the power income, after the tokens, ` (+{n} III)` in an element with `data-income-area3`, only when `income.areaThreePowerTokens` is there.
  - Nothing is judged on the page: what is clickable comes from the server, and the engine answers a wrong click.

- [ ] **Step 1:** Implement. **Step 2:** `cd Frontend/Web && pnpm check && pnpm build`: 0 errors.
- [ ] **Step 3: Set the percentages on a test page** in the scratch folder: the Twilight's picture with an artifact on each of its four places; screenshot, read, correct until every artifact lies inside its oval and none touches the six crossed tokens between them.
- [ ] **Step 4: Look at the real page once.** This checkout's apps on ports 5090 and 3010 (the `local-dev` skill), the two port variables in front of each command; every robot command, the throwaway script of (b) included, is run one at a time as the Global Constraints say (a background task, `timeout 15m node <script>`). (a) A 2-player Lost Fleet game created with the fixture (`WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-2p.json timeout 15m node scripts/walk/walk.mjs`): its Ships tab shows the artifacts "3 Credits 3 Ores" and "7VP, a mine on asteroids" on the Twilight's two upper places, the two lower ones empty, nothing clickable. (b) In that game, with a short throwaway Playwright script in the scratch folder (two signed-in pages, as `scripts/walk/06-round.mjs` opens them), play on by the page until a player has explored the Twilight and it is their turn again: the Actions sheet lists "Examine an artifact"; choosing it shows the Ships view with both artifacts clickable; click the asteroid one and confirm: its place is empty, the player's area shows it, their box shows "+A" beside the mines and one planet type more, and the log line reads "Took" with the artifact's picture. (c) A solo Lost Fleet game (`WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-planets.json WALK_AUTOMA_FACTION=11 WALK_START_HEXES=1-7,3-16 STEPS=4 timeout 15m node scripts/walk/solo.mjs`): its Ships tab holds no artifact. (d) The 2-player game on a phone-sized viewport (390 x 844): the artifacts lie inside the ovals in the Ships section. Save `.walk/artifacts-ships.png`, `artifacts-choice.png`, `artifacts-taken.png`, `artifacts-solo.png`, `artifacts-mobile.png` and read them. If (b) cannot be reached, say so in the report: Task 7's robot reaches it. Stop what you started.
- [ ] **Step 5: Commit** (`git add Frontend/Web/src`; message `"feat(web): the Twilight's artifacts on the Ships view and in the player's area"` with the co-author line). If the apps cannot be started: commit Steps 1 to 3 and report that the look is owed.

---

### Task 7: The robot examines an artifact, and the recordings

**Commit rule:** commit on `feat/lost-fleet-artifacts` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

**Shared machine:** the local database is shared with the owner's other checkout, whose apps may be running on ports 5080 and 3000: never reset the database, never stop the stack, never kill a process you did not start; this checkout's apps run on 5090 (API) and 3010 (website), and the robot takes `WALK_API_URL=http://localhost:5090 WALK_APP_URL=http://localhost:3010`.

**Files:** `scripts/walk/walk.mjs`, `scripts/walk/06-round.mjs`, `scripts/walk/03-create.mjs`, `scripts/walk/solo.mjs`, `scripts/walk/common.mjs`, `.claude/skills/local-dev/SKILL.md`; under `Backend/Test/Server.Test`: the recording `opening-2p-lost-fleet` replaced and `2p-artifact-lost-fleet` added, each with its snapshot folders. The solo recordings are not touched: a solo game is set up as before this part and its views hold nothing new. Artifacts exist in 2-player games only, and the robot's Lost Fleet moves live in the solo walk: this task gives the two-player walk the little it needs.

**Interfaces — produces:**
- `common.mjs`, beside `checkShipPieces` (4d) and 4e's `checkBoardPieces` and `checkBoardPiecesOnPage` (follow the names and the shape 4e committed): `checkArtifacts(game, lostFleet, setup)`: in a 2-player Lost Fleet game the game read back has, on the Twilight (ship 0), `artifacts` with 2 entries, neither null, different, each 0 to 12; in a solo Lost Fleet game (no Twilight) no ship has the key; no other ship and no player has it; with a setup that names `artifacts`, those numbers in that order; a base game has no `ships`. It throws on a miss, as the walks' other creation checks do, and answers what it saw, for the log. `checkArtifactsOnPage(p, game, lostFleet)`: the tab "Ships" (clicked by a dispatched event, as `checkBoardPiecesOnPage` clicks its tabs; only what is drawn counts) holds one `[data-artifact="<n>"]` for each artifact the API lists and no other; a miss is an ERROR line; then back to "Map". A base game has no tab "Ships": the page check is for a Lost Fleet game only.
- `03-create.mjs`, right after the game is created, beside its call of `checkShipPieces`: `checkArtifacts`; then, after its page checks, `checkArtifactsOnPage` in a Lost Fleet game.
- `solo.mjs`, beside its creation checks: `checkArtifacts` (no ship of a solo Lost Fleet game has `artifacts`).
- `walk.mjs` reads `WALK_PREFER`: the two-player walk knows the value `artifacts` only (another value: exit 2 with a line saying so). With it, the preferences given to every call of `06-round.mjs` are `end turn,examine,explore,colonize,research,charge` in place of `end turn,colonize,research,charge`. After the first round call it prints the line `walk: artifacts: p1 <n>, p2 <m>` from the line `artifacts: ...` that `06-round.mjs` logged. `step()` is not changed: it already writes the called script's output before it looks at the exit status, so on a failed call `06-round.mjs`'s own `artifacts:` line is in the output even though `walk.mjs` exits before its summary line.
- `06-round.mjs`:
  - `WALK_START_HEXES=<id,id,...>`: in the setup, the first hex of the list that is among the clickable hexes (their `data-hex-id`) is the one clicked, as `solo.mjs` aims its starting structures; without the variable, and for every other click, as today.
  - with `examine` among its preferences: after it chose an action whose text starts with "Explore", the Twilight's hex (the hex whose `spaceship` is 0 in the API's map) is clicked when it is among the clickable hexes, otherwise the usual one; in a full game `examine` and `explore` stand in front of `VARIETY`; at its end it logs `artifacts: p1 <n>, p2 <m>` (from the API: the length of each player's `state.artifacts`, 0 without the key), and with `WALK_EXPECT_ARTIFACT=1` an ERROR line when both are 0.
  - the examination itself needs nothing new: "Examine an artifact" shows the Ships view, an artifact's click layer is an `.interactive-element.clickable` like every other, and Confirm is the primary command. The confirmation's text holds none of the words the script reads as a refusal ("do not have", "cannot", "not allowed", "invalid").
- `local-dev` ("Recordings and the walk") documents: the creation and page checks; for the two-player walk the variables `WALK_START_HEXES`, `WALK_PREFER=artifacts` and `WALK_EXPECT_ARTIFACT=1` and the printed line; next to `WALK_SETUP` the setup key `artifacts` (as many `ArtifactType` numbers, 0 to 12, as players, all different; a Lost Fleet game with the Twilight only) and that `lost-fleet-2p.json` names `[1,4]`; the command of game I below with the recording that came from it.

- [ ] **Step 1:** Change the four scripts and the skill text.
- [ ] **Step 2:** This checkout's apps on ports 5090 and 3010. Run, one at a time, each as the Global Constraints say (a background task, its limit in the command) and with `WALK_API_URL=http://localhost:5090 WALK_APP_URL=http://localhost:3010` in front:

```bash
WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-2p.json timeout 15m node scripts/walk/walk.mjs   # game B: its 12 steps of the opening must pass (two of its live checks fail on main too)
WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-2p.json WALK_START_HEXES=1-7,3-16,1-8,2-10,3-18 WALK_PREFER=artifacts WALK_EXPECT_ARTIFACT=1 STEPS=20 timeout 15m node scripts/walk/walk.mjs   # game I: a shuttle on the Twilight, then an artifact
WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-planets.json WALK_AUTOMA_FACTION=11 WALK_START_HEXES=1-7,3-16 STEPS=8 timeout 15m node scripts/walk/solo.mjs   # a solo game: its creation check finds no artifact; not recorded
WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-2p.json WALK_START_HEXES=1-7,3-16,1-8,2-10,3-18 WALK_PREFER=artifacts WALK_FULL=1 timeout 45m node scripts/walk/walk.mjs   # a whole 2-player game; not recorded
```

  Game B is the command slice 4e recorded it with (if the `local-dev` text names another for it, use that one; if 4e had to record game B by the form, because its opening did not pass with the fixture, run game B here as 4e did and say so: the fixture is then proven by game I only). Game I: the fixture seats the Xenos first and the Terrans second; the starting hexes are those of the rule tests' board (the Terrans on `1-7` and `3-16`, the Xenos on `1-8`, `2-10` and `3-18`), from which the Terrans reach the Twilight on `I1-0` with their starting Q.I.C. Seven of the 20 steps are the setup; in the others each player explores when they can (the Twilight first), and a player with a shuttle there examines on their next turn, taking the first artifact offered. Game I is judged as game B is: its 20 steps of the first round call must pass and its `artifacts` line must show a number above 0 (read from `walk: artifacts: ...`, or from `06-round.mjs`'s own `artifacts: p1 <n>, p2 <m>` line in the output); the same two live checks that fail on `main` may fail here too, and the walk then exits 1 for that reason alone, which is not a failure of this task. Say in the report which checks were red. When the first round call fails because no artifact was taken, read `.walk`'s log of the round: if the examination was not yet offered when the steps ran out (power charges and conversions count as steps), run it again with `STEPS=28` (one of its three runs); if the Twilight was never among the hexes offered for an exploration, stop and report it with the log's lines: do not loosen the expectation. After three runs without an artifact taken, the proof is reported as owed, as the Global Constraints say, and the task goes on. The whole game must print `walk: ENDED`; its `artifacts` line is reported; it is run twice at the most. A whole 2-player Lost Fleet game was not a required check of an earlier slice: when this one does not end for a reason that is not this part's (the report quotes the log's last lines), it is owed to slice 9 with the header's (a); a failure in an examination or in what follows it is this part's and is fixed here.

  | Game | Recording | |
  |---|---|---|
  | B | `opening-2p-lost-fleet` | replaced |
  | I | `2p-artifact-lost-fleet` | new |

  The replaced recording still passes before this step (its Twilight holds no list); it is replaced so that the recorded 2-player game is one the present rules set up, with the artifacts in every view.
- [ ] **Step 3:** Replace the first recording and add the second, by the table: for the replaced one, delete the old `Recordings/<name>.jsonl.gz` and the snapshot folders of that name (`GameListsTests` keeps one folder per recording and line: an old folder left behind fails the unused-snapshot check), then, for both, `pnpm recording:add <game id> <name>` and `UPDATE_SNAPSHOTS=1 timeout 30m dotnet test ./Backend/Test/Server.Test/ --filter "FullyQualifiedName~GameListsTests"`. `git status --short Backend/Test/Server.Test` lists only files of these two names; `timeout 30m dotnet test ./Backend/Test/Server.Test/`: every case passes.
- [ ] **Step 4:** Stop what you started; ports 5090 and 3010 free. **Step 5: Commit** (`git add scripts .claude/skills/local-dev/SKILL.md Backend/Test/Server.Test`; message `"test: the robot examines an artifact, and the 2-player Lost Fleet game is recorded again"` with the co-author line). If the apps cannot be started: commit Step 1 only and report that the recordings are owed (the old one still passes).

---

### Task 8: The checks CI runs

**Commit rule:** commit on `feat/lost-fleet-artifacts` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

**Shared machine:** the local database is shared with the owner's other checkout, whose apps may be running on ports 5080 and 3000: never reset the database, never stop the stack, never kill a process you did not start; this checkout's apps run on 5090 (API) and 3010 (website), and the robot takes `WALK_API_URL=http://localhost:5090 WALK_APP_URL=http://localhost:3010`.

- [ ] **Step 1:** `pnpm rules:coverage`: it exits 1 as before this plan; compare its uncovered members with a run on an export of the start commit `0df6dff5` (`git archive` into a scratch folder). No member of `Enums/ArtifactType.cs`, `Logic/LostFleet/ArtifactRules.cs`, `LostFleetRules.cs`, `Logic/ActionHandlers/Rounds/ExamineArtifactActionHandler.cs`, `ChooseTechnologyTileActionHandler.cs`, `Logic/Entities/Effects/ArtifactTakenEffect.cs`, `Model/Actions/ExamineArtifactAction.cs`, `Model/Players/Income.cs`, `Logic/Utils/IncomeUtils.cs`, `PointUtils.cs`, `Logic/Board/BoardRandomizer.cs`, `Commands/DictatedSetupValidator.cs`, or of the income phase and the final scoring's count in `Logic/GameManager.cs` may be new in the list without a truthful row in `COVERAGE-EXCEPTIONS.md` (prefer a rule test; a row's reason names the arm and why no rule test reaches it; `ArtifactType`'s `ToDescription` gets the row the other enums' formatters have, when the report lists it). A row whose member is now fully covered is removed, and a note that cites a line number is brought up to date. When this step changed a file, commit before the next step:

```bash
git add Backend/Test/Rules.Test
git commit -m "test: the artifacts are covered or listed with a true reason" -m "<co-author line>"
```

  With nothing to commit, say so in the report.
- [ ] **Step 2:** With a clean tree, run the `local-ci` skill on the sides the diff selects, with base `0df6dff5` (the commit the controller wrote in the header). It is the last thing run.
- [ ] **Step 3:** Report the `local-ci` table, the coverage comparison, what the robot ran and what it did not see on the page, every test of an earlier slice this plan changed, what is owed to slices 5 and 9 (the header's list), and the ten author's calls above as still open for the owner.
