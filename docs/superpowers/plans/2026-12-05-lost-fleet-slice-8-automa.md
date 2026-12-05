# The Lost Fleet, slice 8: the Automa, the rest (its tiebreaks for the new final tiles, its starting VP by level) — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The solo game of the Lost Fleet is complete. The Automa follows the two remaining changes that LF p.12 makes to it, and the robot plays a whole solo game with them.
- **Its tiebreaks for the new final scoring tiles.**
  - "Build a Mine": when the support card names the slot of "most asteroids" or of "most deep space sectors", that tile adds its two conditions (i) and (ii) to tiebreak 3b.
  - "Upgrade": when the "longest distance between your planetary institute and one of your academies" tile is in play, a mine upgraded to a trading station (2b) and a trading station upgraded to a research lab (2d) go to the structure farthest from the Automa's planetary institute, before the base game's tiebreaks.
- **Its starting VP by level.** In a Lost Fleet game the Automa starts with 0, 15, 20, 25 or 10 VP at Automalein, Automa, Automaechtig, Ultoma and Alptrauma. The decks change by level exactly as in the base game. The new-game form tells the player these numbers.
- **The robot** sets the Automa's level, checks its starting VP, and plays a whole solo game with the new final tiles in play. One short dictated game is recorded.

**This slice is small, on purpose.** Earlier slices already did most of what the spec's "The Automa (LF p.11-12)" asks:
- slice 2: the solo map and the Automa's centre;
- slice 3: asteroids as 2 terraforming steps and protoplanets as 3 in its mine tiebreak 3c (`AutomaChoices.TerraformingSteps`, LF-PLANET-09 `tested`);
- slice 4c: its three spaceship tiles, its "power / Q.I.C." options, the marks (LF-SHIP-14, -31, -33 to -37 `tested`);
- slice 5: it holds the new boosters, scores the new round tiles when it passes (LF-TILE-09), and is counted for the new final tiles (`PointUtils.CountElements`);
- its faction list stays the seven base factions (`AutomaFactions`, catalog).

What is left is one comment's worth of code in `AutomaChoices` (line 192: "add their conditions to the Automa's tiebreaks in slice 8 (LF p.12): until then they prefer nothing"), one function in `AutomaRules`, a form's hints, and their proofs.

**Architecture:**
- **No new stored member, no new view member, no new enum member, no route, no migration.** The level is already chosen on the form, sent (`automa.difficulty`), validated and stored (`GameOptions.Automa.Difficulty`). Only the number of VP it gives at creation changes, and only in a Lost Fleet game.
- **Difficulty:** `AutomaRules.StartingVp(AutomaDifficulty, Expansion)`. `Factory.InitialAutomaState` gains the `Expansion` argument, and `GameManager.CreateGame` passes `command.Options.Expansion`. The Automa's VP live in its initial state, which is stored at creation (`initial_game_states`). A replay or a rollback starts from that stored state, so **every stored game, base or Lost Fleet, keeps the VP it was created with.**
- **Tiebreaks:** all in `Logic/Automa/AutomaChoices.cs`.
  - `PreferForFinalTile` gets an arm for `FinalScoringTileType.Asteroids` and one for `DeepSpaceSectors`. Each is a `Prefer` for (i), then a `Fewest` distance for (ii).
  - `ChooseUpgrade` gets one step, `PreferForDistanceTile`, before its `Fewest(DistanceToPerson)`.
  - `AutomaSelection` gains `Most`, the mirror of `Fewest`.
  - These three tiles exist only in Lost Fleet games (`ComponentSet.LostFleet`), so the code asks no "is this an expansion game?" question.

**Tech Stack:** C# / .NET 11 (Engine, Server, xunit), SvelteKit 5 (`Frontend/Web`), Playwright scripts (`scripts/walk`).

**Spec:** `docs/superpowers/specs/2026-12-02-lost-fleet-expansion-design.md`, these sections:
- "The Automa (LF p.11-12)":
  - "'Build a mine' tiebreak: asteroids count as 2 terraforming steps, protoplanets as 3. The new final scoring tiles add their conditions to the tiebreak, and the 'longest distance' tile changes the upgrade tiebreaks, as the table of LF p.12 says."
  - "Difficulty: the Automa's starting VP by level, as LF p.12 lists them."
- "Constraints" (nothing new written for a base game; the contract kept by hand);
- "Tests and the robot" (one checklist line and one rule test per rule; each slice records at least one expansion game; "whole games solo");
- row 8 of "Slices": "Automa, the rest | tiebreaks, difficulty | the full solo game".

The Automa's own design: `docs/superpowers/specs/2026-11-29-automa-solo-design.md`, §1 "Difficulty" and §5 "How the Automa chooses" (the words *empty planet*, *distance*, the tiebreak chain of "Build a mine" and "Upgrade").

**Rulebook text.** `.rulebook/lost-fleet.txt` holds the Lost Fleet's (LF p.11 at about line 525, LF p.12 at about lines 566-616). It is git-ignored; run `pdftotext -layout ~/Downloads/GaiaProject_LostFleet_Rulebook.pdf .rulebook/lost-fleet.txt` when it is missing. **The base Automa rulebook is not on this machine.** Its values (the decks by level, the base 10 VP) are cited from the Automa spec, §1, as `Automa spec §1`.

**Branch:** `feat/lost-fleet-automa`, cut from `epic/implement-lost-fleet` at `6bd3536d` (part 7d merged; its tree equals `658fc5d9`). Start commit: `6bd3536d`.
- The controller makes the branch; no task creates or switches a branch.
- When the slice is done, the controller squash-merges it into `epic/implement-lost-fleet` on this machine.
- Nothing is pushed, this plan opens no pull request, and nothing ever touches `main`.
- The `dev-flow` skill still names `develop/upgrade`: that branch is retired, so ignore those lines.

**Owed to later slices, to be said in the report of the last task:**
- (a) **Slice 9:** nothing of the Automa. The solo game uses the 2-player layout only (LF p.11).
- (b) **The owner's physical copy:** LF p.12's table is read from the text copy. If the owner's copy shows conditions the text lost in the layout, the rows LF-AUTOMA-02 and -03 are corrected then.

**What slices 1 to 7d leave, which this plan builds on.** Read the code, it is the authority. This plan was written on 2026-12-05 against `feat/lost-fleet-tinkeroids` at `43ace0dc`, part 7d's last fix wave, and revised after Gate 2 against `epic/implement-lost-fleet` at `6bd3536d`, the start commit. Where a name or a line below differs from the code at the start commit, follow the code and say so in the report.

**Engine:**
- `Logic/Automa/AutomaRules.cs`:
  - `StartingVp(AutomaDifficulty d) => d == AutomaDifficulty.Automalein ? 0 : 10` (line 45);
  - `StartingCards(d)`, `RemovedCards(d)` and `WithDifficulty(vp, d)` are the base game's and do not change.
- `Logic/Utils/Factory.cs`: `InitialAutomaState(Race faction, AutomaDifficulty difficulty)` (line 114) sets `Points = AutomaRules.StartingVp(difficulty)`.
- `Logic/GameManager.cs`, `CreateGame`: the Automa's seat is made at about line 274, `State = Factory.InitialAutomaState(faction, solo.Difficulty)`. `command.Options.Expansion` is read a few lines further down (`GameCatalog.Factions(command.Options.Expansion)`).
- `Enums/Expansion.cs`: `None = 0`, `LostFleet = 1`. `Enums/AutomaDifficulty.cs`: `Automalein, Automa, Automaechtig, Ultoma, Alptrauma` (0 to 4).
- `Enums/FinalScoringTileType.cs`: `Asteroids` (6), `DeepSpaceSectors` (7), `InstituteToAcademyDistance` (8), each `[ComponentSet(ComponentSet.LostFleet)]`.
- `Logic/Automa/AutomaChoices.cs`:
  - `ChooseMine(game, support, range, tieBreak)` (line 49) narrows in this order: (a) the faction action's tiebreak, (b) `PreferForFinalTile`, (c) `Fewest(TerraformingSteps)`, (d) `Fewest(DistanceToPerson)`, (e) `Directional`.
  - `PreferForFinalTile` (about line 178) reads the slot the support card names (`AutomaFinalTile.Top` = `FinalScoring1`, `Bottom` = `FinalScoring2`). It has arms for `Sectors`, `KnownPlanetTypes` and `GaiaPlanets`, and `_ => candidates` under the slice-8 comment (lines 192-193).
  - `ChooseUpgrade(game, support, list)` (line 80) walks `StandardList` or `FiraksList`. For the first entry with a structure and a spare target, it narrows with `Fewest(DistanceToPerson)`, then `Directional`.
  - `DistanceToPerson(hex, personPlanets)` (about line 212) is `null` when the list is empty, else the smallest `AutomaSelection.Distance`.
  - `AutomaPlanets(game)` and `PersonPlanets(game)` are public.
- `Logic/Automa/AutomaSelection.cs`: `Distance` (`MapService.Distance`), `BoardOrder`, `Directional`, `NumberedIndex`, `Prefer` (keeps all when none match), `Fewest` (ignores null keys; keeps all when every key is null).
- `Logic/LostFleet/LostFleetRules.cs`:
  - `DeepSpaceSectorsOf(game, playerId)` (line 135): the deep space tiles (sector ids) where the player has colonized a planet;
  - `AsteroidsColonizedBy`;
  - `InstituteToAcademyDistance(game, playerId)` (line 180) finds the institute's hex inline.
- `Model/Board/Hex`: `TileKind` (`SpaceSector`, `DeepSpace`, `Interspace`), `SectorId`, `PlanetType`, `Buildings`.
- `Logic/Automa/AutomaFactions.cs`: the Geodens are `Race` 11, the Firaks 10. The Firaks' faction action uses `UpgradeList.Firaks`.

**Rule tests:**
- `Scenario/RuleGame.cs`:
  - `StartLostFleetSolo(Race person, Race automa, Spaceship automaShip = Eclipse, DictatedShip[]? ships = null)` (line 156);
  - `StartLostFleetSolo(Action<DictatedSetup> dictate, Race person, Race automa)` (line 170), which hard-codes `Difficulty = AutomaDifficulty.Automa` (line 181);
  - `Create(CreateGameCommand, createdBy)` (line 221);
  - `PlaceBuilding(race, hexId, type)` (line 542), which keeps the building counts (the institute and academy flags included), the known planet types and the colonized sectors consistent;
  - `EditGame`, `Expect`, `Hex`.
- `LostFleet/AutomaNewPlanetsTests.cs` is **the model** for every tiebreak test of this plan. It:
  - starts a solo game of the Xenos against a Terrans Automa;
  - places the Automa's mine on `4-0` and the person's on `3-6`;
  - empties of planets every hex in range 2 of the Automa's mine, but the candidates;
  - sets the two final tiles to `Satellites` and `BuildingsInAFederation` (they prefer nothing);
  - asserts the distance from the person's mine to each candidate (3) before it asserts the choice.
  - Its spaces: asteroids `I2-0`, next to `4-0` and 2 spaces from `3-18`; the person's mine on `3-6`, 3 spaces from both.
  - Its cards: `AutomaCards.Get(6)`: range 2, final tile top, direction right. `AutomaCards.Get(4)`: range 2, final tile none, direction **left**.
- **Directions** (`AutomaCards.cs:31-35`; `AutomaSelection.cs:17-18`): `Directional` picks the first candidate in `BoardOrder` going right and the last going left. Card 2 is bottom/right, card 4 none/left, card 6 top/right, card 8 bottom/left. Only cards 4 and 13 name no final tile, and **both go left**. So a control that must tie through (c) and (d) and go right uses card 6 with the Lost Fleet tile moved to the bottom slot and a tile that prefers nothing (`Satellites`) on top, or card 2 with a neutral bottom tile.
- `CHECKLIST.md`, part "The Lost Fleet": tables Game option, Map, New planets, Ships, Boards, Tiles, Base factions, New factions. **No table for "Changes to the Automa Solo Game", and no `LF-AUTOMA-` id.** The guard's id format is `^[A-Z]+(-[A-Z]+)*-\d{2}$`. No `not-implemented` row speaks of the Automa's tiebreaks or difficulty. The base Automa has no checklist rows; its proofs are in `Engine.Test/Logic/Automa`.

**Engine.Test:**
- `Logic/Automa/AutomaRuleDataTests.Difficulties` (line 113) asserts `StartingVp(Automalein) == 0` and `StartingVp(Alptrauma) == 10`.
- `Logic/Automa/SoloGames.cs:40` and `DataAccess/SupabaseSoloGameTests.cs:46` call `Factory.InitialAutomaState(faction, difficulty)`.
- `Logic/Automa/SoloGameTests.EachFactionPlaysAWholeGame` (line 32): a theory over the seven factions and the five levels; `ScriptedPerson.PlayToTheEnd`.
- `SoloCreationTests.LostFleetSolo(store, automaFaction, mode)` (line 119) creates a Lost Fleet solo game; `TheAutomaPlaysTwoRoundsOnTheLostFleetMap` (line 100).
- `AutomaSelectionTests`.

**Server:**
- `Server.Test/AutomaTests.cs`: `SoloCommand` (line 25), a base solo game at difficulty 3; `ASoloGameIsCreatedAndShowsTheAutomasSeat` (line 69).
- The views send the Automa's `state.points` like any player's, and `automa.difficulty` already.

**Website:**
- `src/routes/new-game/+page.svelte`:
  - `expansion` (line 53), `solo`, `automaDifficulty`;
  - `automaDifficulties` (lines 70-76), whose hints are the base game's: "Easier: one card fewer, starts at 0 VP", "Standard", "One more card", "Two more cards", "Two more cards and +1 VP on every gain";
  - the "Difficulty" radiogroup (line 254).
- `src/lib/components/OptionCard.svelte`: the radio's accessible name is the label, its description (`aria-describedby`) the hint.
- `AutomaPlayerBox.svelte` shows the level's name and the points; it needs no change.

**Robot:**
- `scripts/walk/solo.mjs`:
  - `createByApi` sends `automa: { faction: automaFaction, difficulty: 1 }` (line 365, hard-coded);
  - `byForm` leaves the level as preset;
  - at the end it prints `ENDED after round <n>: <user> <points>, Automa <points>` (line 1138).
- Fixture `scripts/fixtures/setups/lost-fleet-solo-tiles.json`: the person Terrans, `"finalScoringTiles":[6,2]`, the map of 8 asteroids. Its command is in `local-dev` ("The new tiles in recorded games"): `WALK_AUTOMA_FACTION=11 WALK_START_HEXES=1-7,3-16`.
- The last game letters used are AD to AH (7d). This plan uses AI to AL.

**Which recordings the tiebreaks could reach, read from them on 2026-12-05.** An Automa turn replays differently only when it reaches a new tiebreak. That means a "Build a mine" whose support card names the slot of tile 6 or 7, or a mine→trading station or trading station→research lab upgrade with tile 8 in play.
- Four solo recordings hold one of the three tiles. Their Automa turns, read from their logs:

| Recording | Final tiles (1, 2) | Automa turns | Reached? |
|---|---|---|---|
| `solo-tiles-lost-fleet` | 6, 2 | mine with support card 2 (bottom: tile 2); mine→TS with no tile 8 | no |
| `solo-gleens-lost-fleet` | 1, 7 | no mine; mine→TS with no tile 8 | no |
| `solo-moweyds-ring-lost-fleet` | 7, 5 | mine with support card 13 (no final tile); mine→TS with no tile 8 | no |
| `solo-darkanians-lost-fleet` | 3, 8 | mine→TS before its institute (2b needs the institute); TS→PI (not 2b or 2d) | no |

- The 2-player recordings with the new tiles have no Automa.
- So **no existing recording should change.** The reading was made with `zcat <name>.jsonl.gz` and a search for `card <n> with support card <m>` in the logs. Task 3's full Server.Test run is the proof.

## Global Constraints

- **Enums are appended, never inserted.** This plan adds no enum member and no enum. Every enum the website reads keeps its mirror in `Frontend/Web/src/lib/dto/enums.ts` unchanged.
- **Nothing new is written for a base game, nor for any game.** This plan adds no stored member and no view member. `StoredMembers.baseline.txt` is never edited.
- **A base game changes in nothing.**
  - In a base solo game, the Automa's starting VP stay those of `Automa spec §1` (0, then 10 at every other level).
  - Its tiebreaks stay the same: the three new tiles never lie in a base game.
  - The rule tests of the earlier slices and parts pass unchanged through every task, and so does every recording.
  - A test that fails is a defect of this plan's code, to be fixed there. Its assertion is changed only when it measured the very value this plan changes on purpose, and the report names it. This plan changes on purpose:
    - the Automa's starting VP in a **Lost Fleet** solo game created from now on. A test that asserts the Automa's absolute VP in a game made by `StartLostFleetSolo` at the level Automa (10 before, 15 now) is that case. As read on 2026-12-05, the LF solo rule tests compare the Automa's VP before and after a move, so none is expected.
  - **Signature changes, not assertion changes** (Task 1):
    - production: `GameManager.cs:274` passes `command.Options.Expansion` to `Factory.InitialAutomaState`;
    - tests: `Engine.Test/Logic/Automa/SoloGames.cs:40` and `Engine.Test/DataAccess/SupabaseSoloGameTests.cs:46` (`InitialAutomaState`), and `Engine.Test/Logic/Automa/AutomaRuleDataTests.cs:122-123` (`StartingVp`), pass `Expansion.None` and keep their assertions.
- **The recordings.**
  - **No existing recording changes** (the table above).
  - If a replay fails after Task 2 or Task 3, read the failing line's Automa turn in the recording:
    - If it is a turn this plan's tiebreak reaches, the table above was wrong. Stop and report it with the turn's text. Do not record it again without the controller: slice 3's precedent re-records only by a plan's own task.
    - Otherwise it is a defect of this plan's code.
  - **One new recording**, of a dictated game (Task 4): `solo-automa-lost-fleet`. The spec asks each slice for one. Its views hold the Automa at 25 VP and the asteroid and distance tiles.
- **The two sides of the contract.** This plan changes no contract: no route, no view model, no enum, no stored model.
  - The new-game page only changes its hint texts.
  - The robot sends `automa.difficulty`, which the contract already holds on both sides: `AutomaOptions.Difficulty` and `GameOptions.automa.difficulty` in `interfaces.ts`, validated by `games.remote.ts` (line 47).
  - Task 1 reads the two sides next to each other as the `api-contract` skill says, and states in its report that nothing changed.
- **A move that is not allowed is refused the engine's usual way.** This plan adds no move. The Automa's choices stay pure functions that return null when nothing is valid; nothing added to them may throw.
  - A missing institute, or a final scoring board without the tile, narrows nothing.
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
- **Solo rule tests stay deterministic.** The tiebreak tests call `AutomaChoices.ChooseMine` and `ChooseUpgrade` directly on an arranged board, with a named support card, as `AutomaNewPlanetsTests` does. They never play an Automa turn drawn from its deck. The difficulty tests read the state that creation leaves.
- **A task's own check is the commands its steps name.**
  - Each task names a narrow command first, for the tests it adds.
  - Tasks 1 to 3 change the engine, so their check ends with the whole Rules, Engine and Server suites, each with `timeout 30m` in front and slice 6's filters:
    - `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "Status!=KnownBug"`;
    - `timeout 30m dotnet test ./Backend/Test/Engine.Test/ --filter "Category!=LocalSupabase"`;
    - `timeout 30m dotnet test ./Backend/Test/Server.Test/`.
  - That is on purpose: the Automa's choices run in every solo recording's replay, and only a full run shows a replay they disturb. The controller accepted the full runs knowingly, as in slices 5 to 7d.
  - The website side's check is `cd Frontend/Web && pnpm check && pnpm build`.
  - Nobody runs the `local-ci` skill before the last task.
- **Every commit is made on `feat/lost-fleet-automa`.** Its message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below; today it is `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`). Never pass `--no-gpg-sign` or `--no-verify`.
- **Rule tests and the checklist.**
  - A new table `### Automa` goes at the end of the part "The Lost Fleet" in `Backend/Test/Rules.Test/CHECKLIST.md`, after `### New factions`. It gets five new rows, `LF-AUTOMA-01` to `LF-AUTOMA-05`, wording below.
    - Each row is added by its task with status `tested`, together with its tests.
    - Before adding, `grep -n "LF-AUTOMA" Backend/Test/Rules.Test/CHECKLIST.md` must find nothing. If it finds a row, stop and report it.
  - LF-PLANET-09 (asteroids 2 steps, protoplanets 3) is already `tested` by slice 3 and is not touched.
  - Expected values come from the rulebook (`LF p.N`), the Automa spec for base Automa values (`Automa spec §1`, since the base Automa rulebook is not on this machine), and the decision cards' table in that spec. Never from the engine.
    - The board, the candidates and the cards are inputs, which a test arranges and asserts (distances, kinds).
    - **Every tiebreak test also has a control:** the same board with the condition absent (another support card, the tile out of play, the institute's condition unmet), where the base chain picks the other candidate. So each test fails without its rule.
  - Tests go in `Backend/Test/Rules.Test/` with `[Trait("Rule", id)]`; a test that is not a rule carries `[Trait("Kind", "Other")]`.
  - Never call `BoardShape` on a Lost Fleet map.
- **Shell and code style.** Shell commands run from the repository root unless a step says otherwise. C# files use tabs. Comments say why, in plain English.
- **What the robot runs of slices 4e to 7d taught:**
  - A solo walk empties `.walk/` when it starts: copy its game id and any screenshot to the scratchpad before the next walk.
  - `UPDATE_SNAPSHOTS=1` churns the line endings of every other recording's snapshots. Restore those with `git checkout -- <those files>` only after `git diff --ignore-cr-at-eol --stat` shows they changed only in line endings. Never touch a file of a recording this task made.
  - `pnpm rules:coverage` on Windows compares backslash paths with the rows' forward slashes, so it lists every member as unlisted: compare member lists by hand, as 4e to 7d did.
  - **Zero is a value** (7d's Gate 2, minor 4: tile 0 is falsy). `AutomaDifficulty.Automalein` is 0, and its starting VP are 0. The robot parses `WALK_AUTOMA_DIFFICULTY` with `Number(...)` and an `Number.isInteger` check, never `||`. It compares VP with `===`, never by truthiness.
  - **Two known bugs lie outside this slice** (slice 5's whole-game runs, owner notified). Either can stall a whole solo game, and the walk's no-progress guard then stops it (five refused or unchanged steps in a row). Such a stop is environment-class, not this slice's failure: the report quotes the log's last lines and names which of the two it was.
    - The conversions offered beside an owed move can spend the Q.I.C. its range needed, and the move then has no hex and cannot be given up.
    - The owed mine of the T F Mars' terraforming action (space 2-3) can be unpayable.

## The rules of this slice (LF p.11, p.12; Automa spec §1, §5)

**The Automa in the expansion (LF p.11).** "The overall gameplay for the Automa functions as in the base game, but with a few adaptations ... The Automa cannot be used to control any of the new factions from the expansion."

**"Build a Mine", 3. Tiebreaker (LF p.12).**
- "c. For the new planet types: The asteroids require 2 terraforming steps and the protoplanets require 3 terraforming steps." Done in slice 3 (LF-PLANET-09).
- "The following table shows the Final Scoring tiles that add an additional condition to the tiebreaker (3b)":

| Final scoring tile | `FinalScoringTileType` | (i) | (ii) |
|---|---|---|---|
| Most asteroids colonized | `Asteroids` (6) | "Asteroid planets." | "Planets closest to an uncolonized asteroid." |
| Present in the most Deep Space sectors | `DeepSpaceSectors` (7) | "Planets in Deep Space sectors in which the Automa has no colonized planets yet." | "Planets closest to an uncolonized planet in a Deep Space sector in which the Automa has no colonized planets yet." |

- Tiebreak 3b reads the final scoring tile that the support card names ("top" = `FinalScoring1`, "bottom" = `FinalScoring2`, "none" = skip; Automa spec §5 and its call 5).
- The base chain around it (Automa spec §5): (a) the faction action's; (b) the final tile; (c) fewest terraforming steps; (d) smallest distance to any of the person's planets; (e) directional selection. "A tie-break that no candidate satisfies leaves the candidates as they are."
- The third new final tile, the distance tile, is not in the table: it adds nothing to "Build a Mine".

**"Upgrade", 3. Tiebreaker (LF p.12).** "If the final scoring tile 'Longest distance between your Planetary Institute and one of your Academies' is in play, then for the following 'Valid Options', use this tiebreaker before those from the base game rules:
- 2b. Upgrade a mine into a Trading Station: If the Automa has already built its Planetary Institute but neither of its Academies yet, choose the mine furthest away from its Planetary Institute.
- 2d. Upgrade a Trading Station into a Research Lab: Choose the Trading Station that is furthest away from its Planetary Institute."

The base upgrade list, in order (Automa spec §5): trading station to planetary institute (2a); mine to trading station (2b); research lab to academy (2c); trading station to research lab (2d). Its tiebreaks: smallest distance to any of the person's planets, then directional selection.

**Difficulty Levels (LF p.12).** "When adjusting the difficulty level in the Lost Fleet expansion, apply the usual deck modifications and also adjust the Automa's starting victory points as follows":

| Level | `AutomaDifficulty` | LF p.12 | Base game (Automa spec §1) | Deck (Automa spec §1, unchanged) | Round 1 deck size (starting cards + 1 set-aside, Automa spec §3) |
|---|---|---|---|---|---|
| Automalein | 0 | 0 VP "(no changes)" | 0 | card 2 leaves the game | 5 + 1 = 6 |
| Automa | 1 | 15 VP | 10 | no change | 6 + 1 = 7 |
| Automächtig | 2 | 20 VP | 10 | card 9 joins the starting cards | 7 + 1 = 8 |
| Ultoma | 3 | 25 VP | 10 | cards 9 and 15 join | 8 + 1 = 9 |
| Alptrauma | 4 | 10 VP "(no changes)" | 10 | as Ultoma, and +1 VP on every gain | 8 + 1 = 9 |

- LF p.12's two "(no changes)" agree with the base values the Automa spec gives (0 and 10): a check of that spec's reading.
- Alptrauma's 10 is lower than Ultoma's 25. That is what LF p.12 prints, and the plan follows it.
- As in the base game, the Automa's starting VP do not follow `GameOptions.StartingVPs` (Automa spec §1).

**Words (Automa spec §5).** *Distance* is `AutomaSelection.Distance` (`MapService.Distance`). *Empty planet* is a planet hex with no building (a Gaiaformer counts as a building).

## Author's calls (the rulebook is silent). For the owner to confirm:

1. **(ii) decides only when (i) keeps nothing.** (i) and (ii) narrow in that order, by the general rule "a tie-break that no candidate satisfies leaves the candidates as they are".
   - A candidate that meets (i) is itself an uncolonized asteroid, or an uncolonized planet of a deep space sector without the Automa. So its distance to the nearest such hex is 0 for each, and (ii) changes nothing after a successful (i).
   - So (ii) is "the nearest such hex, the candidate itself included". The other reading, "another such hex", would make (ii) rank asteroids by their neighbours, which the table does not suggest.
2. **"Uncolonized" is the Automa's "empty":** a planet hex with no building at all (Automa spec §5; a Gaiaformer counts as a building). The hexes may lie anywhere on the map, in range or not.
   - (ii) with no such hex on the map narrows nothing (`Fewest` with every key null).
   - **The one difference from `LostFleetRules.Colonizes`** (`LostFleetRules.cs:196-199`, which leaves out the Gaiaformer, the satellite and the space station): a Transdim planet holding a Gaiaformer. It is uncolonized for the final scoring and for `DeepSpaceSectorsOf`, but not "uncolonized" for (ii) here, since the Automa could not build on it. The Automa has no Gaiaformers, so `DeepSpaceSectorsOf(game, AutomaId)` in (i) is not affected.
3. **The distance tile's tiebreak also applies to the Firaks' faction action.** Its list (Automa spec §1) has its own "trading station from a mine" and "research lab" entries. LF p.12 names the valid options 2b and 2d by what they upgrade, and the Firaks' card only reorders the list. Its "trading station by downgrading a research lab" entry is neither, so it is untouched.
4. **2d without an institute on the map narrows nothing.** In practice it cannot happen: 2d is reached only when 2a found no spare institute or no trading station.
5. **"In play" means in either final slot, whatever the support card names.** LF p.12 says "is in play", unlike the "Build a Mine" table, which adds to 3b.
6. **"Furthest away" is the largest `AutomaSelection.Distance`.** A tie keeps all the tied structures for the base tiebreaks (person, then direction).
7. **No gate for Lost Fleet games stored before this slice.** Their Automa turns replay through the new tiebreaks when a turn reaches one.
   - Lost Fleet games exist only on the epic branch, the app has no users, and the spec migrates no stored game.
   - No recording reaches a new tiebreak (the table above).
   - Their starting VP are stored and stay as they were.
   - A stored flag to keep old games on the old choices would be a dead branch forever.
8. **The form says the starting VP of a Lost Fleet game in every level's hint.** The base hints stay word for word.
   - Lost Fleet hints: "Easier: one card fewer, starts at 0 VP"; "Standard, starts at 15 VP"; "One more card, starts at 20 VP"; "Two more cards, starts at 25 VP"; "Two more cards and +1 VP on every gain, starts at 10 VP".
9. **The rows' table is named `### Automa`**, after the rulebook's chapter "Changes to the Automa Solo Game". Its ids are `LF-AUTOMA-nn`. The Automa rows of earlier slices stay where they are (LF-PLANET-09, LF-SHIP-14 and others, LF-TILE-09).
10. **The robot does not judge the tiebreaks.** It plays the game to the end with the tiles in play and checks the starting VP. The rule tests prove the choices (spec: "The robot proves that the website can play these; the rule tests prove the rules").

## Open questions for the owner (a fallback is in the plan)

1. **The reading of (i) and (ii)** (calls 1 and 2). Fallback: successive, the candidate itself counting in (ii), "uncolonized" meaning no building.
2. **The Firaks' faction action and the distance tile** (call 3). Fallback: its mine→TS and TS→RL entries use the tiebreak.
3. **Old Lost Fleet solo games replay through the new tiebreaks** (call 7). Fallback: yes, no gate; only local games of the epic branch are concerned.
4. **Alptrauma at 10 VP, under Ultoma's 25.** LF p.12 prints it so ("no changes"). Confirm against the physical copy. Fallback: 10.
5. **LF p.12's table** is read from the text copy (owed item b). Confirm that the printed page shows only the two tiles and the two conditions each.
6. **Whole Lost Fleet solo games through `ScriptedPerson` have never run** in turn-order mode, and its `SetupAction` expects exactly one possible setup action (`PossibleActions.Single()`, `ScriptedPerson.cs:88`). Fallback: the executor handles an unexpected setup action as risk 7 says; the owner need decide nothing unless the engine offers a setup action the rules do not ask for.
7. **A Transdim planet with a Gaiaformer is not a target of (ii)** (call 2's one difference from `LostFleetRules.Colonizes`). Fallback: not a target, as the Automa's "empty".

Not in this slice: the 3- and 4-player maps (slice 9).

## Review Focus

1. **The order of the chain.** The tiles' conditions sit at 3b: after the faction action's tiebreak (3a), before the steps (3c). They read only the slot the support card names. The distance tile's step comes before the person's distance and the direction, for 2b and 2d only, and 2b only with the institute and no academy (Tasks 2 and 3).
2. **Expected values from LF p.12 and the Automa spec, never the engine.** Each tiebreak test has a control where the base chain picks the other candidate. Its preconditions (distances, tile kinds, which hexes are uncolonized) are asserted before the choice (Tasks 2 and 3).
3. **A base game and every stored game unchanged.** The new arms read only Lost Fleet tiles. `StartingVp` changes only for `Expansion.LostFleet`. The VP are stored at creation. Every recording replays, with the reasons in the table above (Tasks 1 to 3).
4. **The full solo game.** Whole Lost Fleet solo games run in the engine with every new tile in both slots and every level (Task 3). The robot plays one whole game in the browser (Task 4).
5. **The robot's checks fail without the feature:** the Automa's starting VP (25 or 20, not 10) and the form's hint (Task 4).

---

### Task 1: The Automa's starting VP by level in a Lost Fleet game

**Commit rule:** commit on `feat/lost-fleet-automa` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

**Contract:** none changes. Read the two sides of `automa.difficulty` next to each other as the `api-contract` skill says (`AutomaOptions.Difficulty`, `AutomaDifficulty` in `enums.ts`, `GameOptions.automa` in `interfaces.ts`, the schema in `games.remote.ts`), and state in the report that this task changes neither.

**Files:**
- Modify in `Backend/Libraries/Engine/`:
  - `Logic/Automa/AutomaRules.cs`;
  - `Logic/Utils/Factory.cs`;
  - `Logic/GameManager.cs`.
- Modify tests:
  - `Backend/Test/Engine.Test/Logic/Automa/AutomaRuleDataTests.cs`, `SoloGames.cs`, `DataAccess/SupabaseSoloGameTests.cs` (call sites only);
  - `Backend/Test/Rules.Test/Scenario/RuleGame.cs`;
  - `Backend/Test/Rules.Test/CHECKLIST.md`;
  - `Backend/Test/Server.Test/AutomaTests.cs`.
- Create: `Backend/Test/Rules.Test/LostFleet/AutomaDifficultyTests.cs`.
- Modify: `Frontend/Web/src/routes/new-game/+page.svelte`.

**Interfaces:**
```csharp
// AutomaRules
// LF p.12: in a Lost Fleet game the levels' starting VP; Automalein and Alptrauma keep the base game's (Automa spec §1)
public static int StartingVp(AutomaDifficulty d, Expansion expansion) => (expansion, d) switch
{
	(_, AutomaDifficulty.Automalein) => 0,
	(Expansion.LostFleet, AutomaDifficulty.Automa) => 15,
	(Expansion.LostFleet, AutomaDifficulty.Automaechtig) => 20,
	(Expansion.LostFleet, AutomaDifficulty.Ultoma) => 25,
	_ => 10
};

// Factory
public static PlayerState InitialAutomaState(Race faction, AutomaDifficulty difficulty, Expansion expansion)
// GameManager.CreateGame
State = Factory.InitialAutomaState(faction, solo.Difficulty, command.Options.Expansion),

// RuleGame: an optional last parameter on the dictate overload; the other overload is unchanged
public static RuleGame StartLostFleetSolo(Action<DictatedSetup> dictate, Race person, Race automa, AutomaDifficulty difficulty = AutomaDifficulty.Automa)
```
The arguments are required in `AutomaRules` and `Factory`, so no caller forgets the expansion. The test call sites pass `Expansion.None`.

**The checklist row** (new table `### Automa`, at the end of the part "The Lost Fleet"):
> `| LF-AUTOMA-01 | In a Lost Fleet game the Automa starts with 0 VP at Automalein, 15 at Automa, 20 at Automächtig, 25 at Ultoma and 10 at Alptrauma; the levels change its deck as in the base game | LF p.12 | tested |`

- [ ] **Step 0: The rulebook text.** `test -f .rulebook/lost-fleet.txt || pdftotext -layout ~/Downloads/GaiaProject_LostFleet_Rulebook.pdf .rulebook/lost-fleet.txt` (the spec: each plan's first task makes the text copy into a git-ignored path). It exists today, so this is a check. Read LF p.12 there (about lines 566-616) before writing a test.
- [ ] **Step 1: Write the failing tests.**
  - `Rules.Test/LostFleet/AutomaDifficultyTests.cs`, a solo game of the Xenos against a Geodens Automa, made by `StartLostFleetSolo(setup => { }, Race.Xenos, Race.Geodens, level)`:
    - `[Theory] [Trait("Rule", "LF-AUTOMA-01")] TheAutomaStartsWithTheVictoryPointsOfItsLevel(AutomaDifficulty level, int vp)`, rows `(Automalein, 0)`, `(Automa, 15)`, `(Automaechtig, 20)`, `(Ultoma, 25)`, `(Alptrauma, 10)` (LF p.12). It asserts the Automa's `State.Points` in the state creation leaves. The person's starting VP stay 10 (`StartingVPs = 10`; RB p.6), as a control that only the Automa's change.
    - `[Theory] [Trait("Rule", "LF-AUTOMA-01")] TheLevelsChangeTheDeckAsInTheBaseGame(AutomaDifficulty level, int roundOneCards, bool card2InTheGame, bool startsWith9, bool startsWith15)`, rows (Automa spec §1 and §3; LF p.12 "apply the usual deck modifications"):
      - Automalein: 6 cards, card 2 out of the game, `startsWith9` and `startsWith15` false;
      - Automa: 7, card 2 in, false, false;
      - Automaechtig: 8, card 2 in, true, false;
      - Ultoma and Alptrauma: 9, card 2 in, true, true.
      - The round-1 deck is `Automa.Decks[0].Cards`; its size is asserted.
      - Card 2 is in the game when it is in the round-6 deck (`Decks[5]`, which holds every starting card); at Automalein it is asserted absent from all six decks.
      - `startsWith9` and `startsWith15` are asserted **only when true** (the card is in `Decks[0]`). A false value asserts nothing: card 9 or 15 can be drawn as round 1's set-aside card (`AutomaDecks.cs:19-23`), so its presence proves nothing about the starting cards.
    - `[Theory] [Trait("Kind", "Other")] ABaseSoloGameKeepsTheBaseStartingVictoryPoints(AutomaDifficulty level, int vp)`, rows 0, 10, 10, 10, 10 (Automa spec §1; not a checklist row: the base Automa has none). It uses a base solo game by `RuleGame.Create(new CreateGameCommand { PlayerIds = Array.Empty<string>(), Options = <the options of StartLostFleetSolo with Expansion = None and Automa = { Faction = Geodens, Difficulty = level }> }, "P1")`.
  - `Engine.Test/Logic/Automa/AutomaRuleDataTests.Difficulties`: the two `StartingVp` asserts take `Expansion.None` and keep 0 and 10. Add:
    - `Assert.Equal(new[] { 0, 15, 20, 25, 10 }, Enum.GetValues<AutomaDifficulty>().Select(d => AutomaRules.StartingVp(d, Expansion.LostFleet)))` (LF p.12);
    - the same with `Expansion.None` and `{ 0, 10, 10, 10, 10 }` (Automa spec §1).
  - `Server.Test/AutomaTests.cs`, `[Fact] TheAutomaStartsAtItsLevelsVictoryPoints`:
    - Post `SoloCommand` (base, difficulty 3, Ultoma) and the same command with `"expansion":1` added to its options.
    - Read each game's view: the Automa's `state.points` are 10 and 25 (Automa spec §1; LF p.12).
    - This proves the website's request reaches the rule through the route.
  - Run `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "FullyQualifiedName~AutomaDifficultyTests"`: the Lost Fleet rows Automa, Automaechtig and Ultoma fail (10 found). It may not compile before Step 2; then the compile error is the red.
- [ ] **Step 2: Implement** the interfaces above. Pass `Expansion.None` at the three test call sites. Add the optional parameter to the dictate overload of `StartLostFleetSolo` and use it for `Difficulty` (line 181).
- [ ] **Step 3: The form.**
  - In `+page.svelte`, make the hints depend on the game: `const automaDifficulties = $derived(...)`, with the base list unchanged word for word when `expansion === Expansion.None`, and call 8's hints when `Expansion.LostFleet`.
  - Each Lost Fleet hint states its VP with the words `starts at <n> VP`; the robot reads them.
  - Keep the labels and their order: the robot clicks by label.
  - `automaDifficultyLabel` reads the derived list.
  - Comment the numbers with their source (LF p.12).
- [ ] **Step 4: Add the checklist row** (new table, header as the other tables).
- [ ] **Step 5: Check.**
  - Narrow:
    - `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "FullyQualifiedName~AutomaDifficultyTests"`;
    - `timeout 30m dotnet test ./Backend/Test/Engine.Test/ --filter "FullyQualifiedName~AutomaRuleDataTests"`;
    - `timeout 30m dotnet test ./Backend/Test/Server.Test/ --filter "FullyQualifiedName~AutomaTests"`;
    - `cd Frontend/Web && pnpm check && pnpm build`.
  - Then the three full suites of the Global Constraints. Every case passes, every recording included: the stored initial states hold their VP.
  - The guard `ChecklistAndTestsAgree` passes with the new row.
- [ ] **Step 6: Commit.**

```bash
git add Backend Frontend/Web/src
git commit -m "feat: the Automa's starting VP by level in a Lost Fleet game" -m "<co-author line>"
```

---

### Task 2: The Automa's mine follows the asteroid and deep space tiles

**Commit rule:** commit on `feat/lost-fleet-automa` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

**Files:**
- Modify: `Backend/Libraries/Engine/Logic/Automa/AutomaChoices.cs`.
- Create: `Backend/Test/Rules.Test/LostFleet/AutomaFinalTileTests.cs`.
- Modify: `Backend/Test/Rules.Test/CHECKLIST.md`.

**Interfaces** (inside `AutomaChoices`, private):
```csharp
// PreferForFinalTile gains two arms, in place of the slice-8 comment (LF p.12's table; (i) then (ii), the author's calls 1 and 2)
FinalScoringTileType.Asteroids => NearestTo(
	AutomaSelection.Prefer(candidates, h => h.PlanetType == PlanetType.Asteroids),
	UncolonizedPlanets(game, h => h.PlanetType == PlanetType.Asteroids)),
FinalScoringTileType.DeepSpaceSectors => NearestTo(
	AutomaSelection.Prefer(candidates, open),
	UncolonizedPlanets(game, open)),
// where open = h => h.TileKind == TileKind.DeepSpace && !automaDeepSpace.Contains(h.SectorId),
// automaDeepSpace = LostFleetRules.DeepSpaceSectorsOf(game, PlayerInGame.AutomaId)

// The planet hexes with no building at all that the predicate keeps, anywhere on the map (Automa spec §5, "empty")
private static IReadOnlyList<Hex> UncolonizedPlanets(GaiaProjectGame game, Func<Hex, bool> where)

// (ii): the candidates closest to one of the targets, the candidate itself included; nothing narrowed when there is no target
private static IReadOnlyList<Hex> NearestTo(IReadOnlyList<Hex> candidates, IReadOnlyList<Hex> targets) =>
	AutomaSelection.Fewest(candidates, h => DistanceToNearest(h, targets));

// DistanceToPerson is renamed DistanceToNearest(hex, targets): the same body, now read by (ii) and by tiebreak (d)
```
The `Sectors`, `KnownPlanetTypes` and `GaiaPlanets` arms are unchanged. The comment of lines 192-193 is replaced by one saying that the distance tile adds nothing to "Build a Mine" (LF p.12's table names two tiles) and acts on the upgrades.

**The checklist rows** (table `### Automa`):
> `| LF-AUTOMA-02 | When the support card names the final scoring tile "most asteroids", the Automa's mine prefers (i) asteroids, then (ii) the planets closest to an uncolonized asteroid, in its tiebreak 3b | LF p.12 | tested |`
> `| LF-AUTOMA-03 | When the support card names the final scoring tile "most deep space sectors", the Automa's mine prefers (i) planets in deep space sectors where it has no colonized planet, then (ii) the planets closest to an uncolonized planet in such a sector, in its tiebreak 3b | LF p.12 | tested |`

**The test class** follows `AutomaNewPlanetsTests` (read it first) with one helper:
- `Arrange(string[] automaMines, string personMine, FinalScoringTileType top, FinalScoringTileType bottom, params (string HexId, PlanetType Type)[] planets)`.
  - It starts `StartLostFleetSolo(Race.Xenos, Race.Terrans)`.
  - It places the mines and empties of planets every hex in range 2 of any of the Automa's mines, but the named hexes inside that range. With more than one Automa mine, every candidate comes from that one arrangement, never from a mine added afterwards.
  - It sets the two final tiles.
  - **It turns every other asteroid of the map into empty space** (`PlanetType = null`), and, for the deep space tests, every other planet of a deep space tile, so that the targets of (ii) are exactly the hexes the test names. A named hex outside range 2 is a target, not a candidate.
- Each test asserts before the choice:
  - the distance from the person's mine to each candidate (equal, so (d) does not decide);
  - each candidate's planet type and `TileKind`;
  - the distances of (ii) it relies on.
- The terraforming steps of the Terrans (home Terra; RB p.12): Oxide 1, Volcanic 2, Desert 3; asteroids 2 (LF p.12).
- Support cards (Automa spec §1; `AutomaCards.cs:31-35`): card 6 (range 2, final tile top, direction right), card 4 (range 2, no final tile, direction **left**), card 2 (range 2, final tile bottom, direction right). A control that must reach direction and go right uses card 6 with the Lost Fleet tile in the bottom slot and `Satellites` on top (the header's "Directions").
- Pick the hexes with a throwaway read of `Boards.LostFleet(1)` (distances by `AutomaSelection.Distance`). Write the chosen ids as constants with a comment giving their distances, as `AutomaNewPlanetsTests` does. Reuse its spaces where they fit: `4-0`, `3-6`, `I2-0`, `3-18`.

- [ ] **Step 1: Write the failing tests.** One `[Fact]` per assertion kind, so that every control really runs (in a Fact with several asserts, those after the first failure do not run). Private helpers share the arrangements. Which Facts are red before Step 2 is listed at the end of this step.
  - **LF-AUTOMA-02, the asteroid tile, (i).** Automa mine `4-0`, person `3-6`, candidates `I2-0` (asteroids, 2 steps) and `3-18` (Oxide, 1 step).
    - `[Fact] [Trait("Rule", "LF-AUTOMA-02")] TheAsteroidTilePrefersAsteroids`: top `Asteroids`, bottom `Satellites`; card 6 (top) gives `I2-0`, by (i) (LF p.12).
    - `[Fact] [Trait("Rule", "LF-AUTOMA-02")] TheAsteroidTileInTheBottomSlotIsReadByABottomCard`: top `Satellites`, bottom `Asteroids`; card 2 (bottom, right) gives `I2-0`.
    - `[Fact] [Trait("Rule", "LF-AUTOMA-02")] AnAsteroidTileTheCardDoesNotNameChangesNothing` (control): top `Satellites`, bottom `Asteroids`; card 6 gives `3-18` (the tile is read only from the slot the card names, Automa spec §5; then 3c: 1 step before 2). With top `Asteroids` and card 4 (no tile), `3-18` too.
  - **LF-AUTOMA-02, (ii).** Two candidates X and Y of one planet type (equal steps), in range 2, at equal distance from the person's mine; no asteroid in range. X comes first in `AutomaSelection.BoardOrder` (assert it), so direction right picks X.
    - `[Fact] [Trait("Rule", "LF-AUTOMA-02")] WithoutAsteroidsInRangeThePlanetNearestAnUncolonizedAsteroidIsPreferred`: one target asteroid A outside range, with `dist(Y, A) < dist(X, A)` (asserted). Top `Asteroids`, bottom `Satellites`; card 6 gives Y, by (ii).
    - `[Fact] [Trait("Rule", "LF-AUTOMA-02")] WithoutAsteroidsInRangeAndTheTileNotNamedDirectionDecides` (control): the same board with top `Satellites`, bottom `Asteroids`; card 6 ties through (c) and (d), goes right and gives X. (Card 4 would go left and give Y: it is not a control here.)
    - `[Fact] [Trait("Rule", "LF-AUTOMA-02")] AColonizedAsteroidIsNoTarget`: two asteroids outside range: A', holding a second mine of the person (`PlaceBuilding`), and B, empty. Assert `dist(X, A') < min(dist(Y, A'), dist(Y, B))` and `dist(Y, B) < dist(X, B)`. Counting A', X would win, and X is also direction's pick; only the right rule gives Y. Top `Asteroids`; card 6 gives Y (call 2). The person's second mine may change tiebreak (d), so this arrangement has no control; 3b decides before (d).
  - **LF-AUTOMA-03, the deep space tile, (i).** The Automa's mine beside a deep space tile, so that range 2 holds a planet D1 on a deep space tile with no Automa planet, set to Desert (3 steps), and a planet S on a space sector, set to Oxide (1 step), at equal distances to the person's mine.
    - `[Fact] [Trait("Rule", "LF-AUTOMA-03")] TheDeepSpaceTilePrefersADeepSpaceSectorWithoutTheAutoma`: top `DeepSpaceSectors`; card 6 gives D1, by (i).
    - `[Fact] [Trait("Rule", "LF-AUTOMA-03")] ADeepSpaceTileTheCardDoesNotNameChangesNothing` (control): card 4 gives S (3c); top `Satellites`, bottom `DeepSpaceSectors` with card 6 gives S too.
    - `[Fact] [Trait("Rule", "LF-AUTOMA-03")] ADeepSpaceSectorWithTheAutomaIsNotPreferred`: the Automa's mines on the first hex and on another planet of D1's tile (`Arrange` with both). Assert that `LostFleetRules.DeepSpaceSectorsOf(game, AutomaId)` holds D1's tile. The candidates are D1 (Desert), D2 on a deep space tile still without the Automa (Desert too) and S (Oxide), at equal distances to the person's mine. D1 comes first in `BoardOrder` (asserted: direction right would pick D1). Card 6 gives D2: D1's tile no longer counts (LF p.12, "in which the Automa has no colonized planets yet").
  - **LF-AUTOMA-03, (ii).** Two space-sector candidates X and Y, Oxide (equal steps), equal distance to the person; X first in `BoardOrder` (asserted).
    - `[Fact] [Trait("Rule", "LF-AUTOMA-03")] WithoutSuchAPlanetInRangeThePlanetNearestOneIsPreferred`: one target T, an empty planet on a deep space tile without the Automa, outside range, with `dist(Y, T) < dist(X, T)` (asserted). Top `DeepSpaceSectors`; card 6 gives Y, by (ii).
    - `[Fact] [Trait("Rule", "LF-AUTOMA-03")] WithoutSuchAPlanetInRangeAndTheTileNotNamedDirectionDecides` (control): top `Satellites`, bottom `DeepSpaceSectors`; card 6 gives X.
    - `[Fact] [Trait("Rule", "LF-AUTOMA-03")] APlanetInASectorWithTheAutomaIsNeitherPreferredNorATarget`: a second Automa mine on another planet of T's tile, and T still named, as Desert. T now lies in range 2 of that mine, so it is a candidate, in a deep space sector where the Automa has a planet. Assert that the map holds no open target (no empty planet on a deep space tile without the Automa). Top `DeepSpaceSectors`; card 6 gives X: (i) keeps nothing, (ii) has no target, (c) keeps X and Y (1 step before T's 3), direction gives X. An implementation that ignored the Automa's sector would keep T at (i) and give T.
  - **Red before Step 2.** Run `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "FullyQualifiedName~AutomaFinalTileTests"`. Exactly these fail, each because the arms prefer nothing yet, so the chain falls to (c), (d) and direction:
    - `TheAsteroidTilePrefersAsteroids` and `TheAsteroidTileInTheBottomSlotIsReadByABottomCard` (they get `3-18`);
    - `WithoutAsteroidsInRangeThePlanetNearestAnUncolonizedAsteroidIsPreferred` and `AColonizedAsteroidIsNoTarget` (they get X);
    - `TheDeepSpaceTilePrefersADeepSpaceSectorWithoutTheAutoma` and `ADeepSpaceSectorWithTheAutomaIsNotPreferred` (they get S);
    - `WithoutSuchAPlanetInRangeThePlanetNearestOneIsPreferred` (it gets X).
    - These pass before and after: the three controls, and `APlanetInASectorWithTheAutomaIsNeitherPreferredNorATarget`, a guard against a wrong implementation (it gets X before the change through (c) and direction).
    - **No swap makes a rule Fact pass without the rule.** Every rule Fact expects a candidate that direction right does not pick (`3-18` loses by (c), Y comes after X, D2 after D1, S has one step), and its preconditions are asserted.
- [ ] **Step 2: Implement** the interfaces above.
- [ ] **Step 3: Add the two checklist rows.**
- [ ] **Step 4: Check.**
  - Narrow:
    - `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "FullyQualifiedName~AutomaFinalTileTests|FullyQualifiedName~AutomaNewPlanetsTests"`;
    - `timeout 30m dotnet test ./Backend/Test/Engine.Test/ --filter "FullyQualifiedName~AutomaChoicesTests"` (the base tiebreaks; the rename touches tiebreak d).
  - Then the three full suites. Every recording replays; a failure is handled as the Global Constraints say.
- [ ] **Step 5: Commit.**

```bash
git add Backend
git commit -m "feat: the Automa's mine follows the asteroid and deep space final tiles" -m "<co-author line>"
```

---

### Task 3: The Automa's upgrades follow the distance tile; whole Lost Fleet solo games in the engine

**Commit rule:** commit on `feat/lost-fleet-automa` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

**Files:**
- Modify in `Backend/Libraries/Engine/Logic/Automa/`: `AutomaChoices.cs`, `AutomaSelection.cs`.
- Create: `Backend/Test/Rules.Test/LostFleet/AutomaUpgradeTests.cs`.
- Modify tests:
  - `Backend/Test/Engine.Test/Logic/Automa/AutomaSelectionTests.cs`;
  - `SoloGameTests.cs`;
  - possibly `ScriptedPerson.cs` (only if a Lost Fleet game meets a decision it does not answer);
  - `Backend/Test/Rules.Test/CHECKLIST.md`.

**Interfaces:**
```csharp
// AutomaSelection: the mirror of Fewest
public static IReadOnlyList<T> Most<T>(IReadOnlyList<T> candidates, Func<T, int?> key)

// AutomaChoices.ChooseUpgrade, between building the candidates and Fewest(DistanceToNearest(person)):
candidates = PreferForDistanceTile(game, automa, from, to, candidates);

// LF p.12: with the distance tile in either slot (call 5), before the base tiebreaks; 2b only with the institute and no
// academy; the Firaks' list too (call 3); no institute on the map narrows nothing (call 4)
private static IReadOnlyList<Hex> PreferForDistanceTile(GaiaProjectGame game, PlayerInGame automa, BuildingType from, BuildingType to, IReadOnlyList<Hex> candidates)
```
- The tile is in play when `FinalScoring1.Id` or `FinalScoring2.Id` is `InstituteToAcademyDistance`.
- The institute is the hex holding the Automa's `PlanetaryInstitute`.
- The step applies:
  - for `(Mine, TradingStation)` when neither `AcademyLeft` nor `AcademyRight` is built;
  - for `(TradingStation, ResearchLab)` always;
  - for nothing else.
- Then `AutomaSelection.Most(candidates, h => AutomaSelection.Distance(institute, h))`.

**The checklist rows** (table `### Automa`):
> `| LF-AUTOMA-04 | With the final scoring tile for the longest distance between the planetary institute and an academy in play, the Automa upgrading a mine to a trading station, once it has its planetary institute and no academy, takes the mine farthest from its institute, before the base game's tiebreaks; the Firaks' faction action too | LF p.12; author's call 3 | tested |`
> `| LF-AUTOMA-05 | With that tile in play, the Automa upgrading a trading station to a research lab takes the trading station farthest from its planetary institute, before the base game's tiebreaks; the Firaks' faction action too | LF p.12; author's call 3 | tested |`

The Firaks clause is call 3, named in the source column and in the open questions.

**The test class.** A solo game of the Xenos against a Terrans Automa (or a Firaks Automa for the Firaks tests), `StartLostFleetSolo`. The Automa's structures are put by `PlaceBuilding(Race.Terrans, hex, type)`, whose counts keep the institute and academy flags and the supply right. Support card 4 (Automa spec §1: direction left). Each test asserts before the choice:
- the distances from the institute to each candidate (different);
- the distances from the person's mine to each candidate: **the candidate nearer the institute is nearer the person**, so the base tiebreak (d) picks it.

The final tiles are `InstituteToAcademyDistance` and `Satellites` (or `Satellites` and `BuildingsInAFederation` for a control).

- [ ] **Step 1: Write the failing tests.**
  - `AutomaUpgradeTests`:
    - `[Fact] [Trait("Rule", "LF-AUTOMA-04")] WithTheDistanceTileTheMineFarthestFromTheInstituteBecomesATradingStation`:
      - The Automa has its institute on P and mines on M1 (near P and near the person) and M2 (far from P). No academy.
      - Expected `ChooseUpgrade(game, card 4)`: `UpgradeStep(M2, Mine, TradingStation)`. 2a is skipped (no spare institute), 2b chooses by distance from P (LF p.12).
      - Controls: the tile out of play gives M1 (the base tiebreak, Automa spec §5). The tile in the other slot gives M2 (call 5).
    - `[Fact] [Trait("Rule", "LF-AUTOMA-04")] WithAnAcademyTheBaseTiebreakChoosesTheMine`: the same, plus an Automa `AcademyLeft` on another planet. Expected M1 (LF p.12, "neither of its Academies yet").
    - `[Fact] [Trait("Rule", "LF-AUTOMA-04")] BeforeItsInstituteTheBaseTiebreakChoosesTheMine`:
      - The Automa has the two mines M1 and M2 and nothing else: no institute, no trading station. So 2a has no candidate, and 2b's condition ("has already built its Planetary Institute", LF p.12) fails.
      - The distance tile is in play. Expected M1, by the base tiebreak.
      - This also reaches `PreferForDistanceTile`'s "no institute on the map" arm (call 4).
    - `[Fact] [Trait("Rule", "LF-AUTOMA-05")] WithTheDistanceTileTheTradingStationFarthestFromTheInstituteBecomesAResearchLab`:
      - The Automa has its institute on P and trading stations on T1 (near P and the person) and T2 (far from P). No mine, no research lab, no academy. So 2a (no spare institute), 2b (no mine) and 2c (no lab) are skipped.
      - Expected `UpgradeStep(T2, TradingStation, ResearchLab)` (LF p.12).
      - Control: the tile out of play gives T1.
    - `[Fact] [Trait("Rule", "LF-AUTOMA-04")] TheFiraksFactionActionUsesItForAMine` and `[Trait("Rule", "LF-AUTOMA-05")] TheFiraksFactionActionUsesItForATradingStation`: the same two boards with a Firaks Automa and `UpgradeList.Firaks`.
      - The Firaks' list puts "trading station by downgrading a research lab" before the mine; with no research lab it is skipped.
      - Expected M2 and T2; controls M1 and T1. Call 3, cited in each test's summary.
  - `Engine.Test/AutomaSelectionTests`: `MostKeepsTheLargestAndIgnoresNull` (keys 1, 3, 3, null keep the two 3s; all null keeps all), mirroring `Fewest`'s test.
  - `Engine.Test/SoloGameTests`: `[Theory] EachFactionPlaysAWholeLostFleetGameWithTheNewFinalTiles(Race automa, AutomaDifficulty difficulty, Race person, FinalScoringTileType top, FinalScoringTileType bottom)`.
    - It is created as `SoloCreationTests.LostFleetSolo` does: `Expansion.LostFleet`, with `Setup = new DictatedSetup { FinalScoringTiles = new[] { top, bottom } }` only; the map and the rest are drawn.
    - Then `ScriptedPerson.PlayToTheEnd()`. Rows:
      - (Terrans, Automalein, Geodens, Asteroids, InstituteToAcademyDistance);
      - (Geodens, Automa, Terrans, DeepSpaceSectors, InstituteToAcademyDistance);
      - (HadschHallas, Automaechtig, Gleens, Asteroids, DeepSpaceSectors);
      - (Xenos, Ultoma, Ambas, InstituteToAcademyDistance, Asteroids);
      - (Itars, Alptrauma, Bescods, DeepSpaceSectors, Asteroids);
      - (Taklons, Automa, Lantids, InstituteToAcademyDistance, DeepSpaceSectors);
      - (Firaks, Ultoma, HadschHallas, Asteroids, InstituteToAcademyDistance).
    - Each new tile lies in both slots at least once, and each level appears.
    - Checks, as `EachFactionPlaysAWholeGame`: the game ended, round 6, placements, a "Final Scoring" log. Plus the Automa's VP right after creation equal LF p.12's number for the level (read before playing).
    - If `ScriptedPerson.Answer` meets a Lost Fleet decision it does not know, add its answer (the decision's first option) and name it in the report. Its `Assert.Fail` arm stays.
  - Run `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "FullyQualifiedName~AutomaUpgradeTests"`: the rule assertions fail, the controls pass.
- [ ] **Step 2: Implement** the interfaces above.
- [ ] **Step 3: Add the two checklist rows.**
- [ ] **Step 4: Check.**
  - Narrow:
    - `timeout 30m dotnet test ./Backend/Test/Rules.Test/ --filter "FullyQualifiedName~AutomaUpgradeTests"`;
    - `timeout 30m dotnet test ./Backend/Test/Engine.Test/ --filter "FullyQualifiedName~AutomaSelectionTests|FullyQualifiedName~AutomaChoicesTests|FullyQualifiedName~SoloGameTests"`.
  - Then the three full suites. Every recording replays (the table in the header); a failure is handled as the Global Constraints say.
- [ ] **Step 5: Commit.**

```bash
git add Backend
git commit -m "feat: the Automa's upgrades follow the distance tile; whole Lost Fleet solo games in the engine tests" -m "<co-author line>"
```

If Task 3 is blocked, stop before Task 4.

---

### Task 4: The robot sets the Automa's level and plays the new final tiles to the end; one game recorded

**Commit rule:** commit on `feat/lost-fleet-automa` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

**Shared machine:** the local database is shared with the owner's other checkout, whose apps may be running on ports 5080 and 3000: never reset the database, never stop the stack, never kill a process you did not start; this checkout's apps run on 5090 (API) and 3010 (website), and the robot takes `WALK_API_URL=http://localhost:5090 WALK_APP_URL=http://localhost:3010`.

**Files:**
- Modify: `scripts/walk/solo.mjs`, `.claude/skills/local-dev/SKILL.md`.
- Create:
  - `scripts/fixtures/setups/lost-fleet-solo-automa.json`: `lost-fleet-solo-tiles.json` with `"finalScoringTiles":[6,8]` (asteroids top, distance bottom);
  - `scripts/fixtures/setups/lost-fleet-solo-automa-deep.json`: the same with `"finalScoringTiles":[7,8]` (deep space top, distance bottom).
  - Both keep that fixture's map of 8 asteroids. A dictated map is never turned (slice 5).
- Create: `Backend/Test/Server.Test/Recordings/solo-automa-lost-fleet.*` and its snapshots (by the tools).

**The script, `solo.mjs`:**
- **`WALK_AUTOMA_DIFFICULTY=<0..4>`** (default 1, documented in the header comment):
  - parsed with `Number` and `Number.isInteger`, 0 included (Global Constraints, "Zero is a value"); another value exits with a message, as `WALK_EXPECT_AUTOMA_EXPLORED` does;
  - `createByApi` sends it in place of the hard-coded 1;
  - `byForm` clicks, in the radiogroup named "Difficulty", the radio whose name is the level's label (`exact: true`: "Automa" is a prefix of "Automaechtig").
- **The order of `byForm`'s steps** (today it takes its screenshot `solo-01-new-game-form.png` just before "Launch game", `solo.mjs:387`):
  1. the solo checkbox and the game name, as today;
  2. "The Lost Fleet" when `WALK_EXPANSION=lost-fleet`, as today: the hints depend on it, so it comes first;
  3. the two "Random" radios, as today;
  4. the level's radio;
  5. `checkDifficultyHint`;
  6. the screenshot;
  7. "Launch game".
- **The level's VP, a table in the script**, commented with its sources: `STARTING_VP = { base: [0, 10, 10, 10, 10], lostFleet: [0, 15, 20, 25, 10] }` (Automa spec §1; LF p.12).
- **`checkAutomaStart`**, right after `create()` reads the game back, before any move:
  - the Automa's `state.points === STARTING_VP[expansion][level]`;
  - logs `automa start: <label>, <n> VP checked`;
  - a miss is an ERROR line and the walk exits 1 at its end. Without Task 1 a Lost Fleet game at Automa, Automaechtig or Ultoma shows 10, so the walk fails: the check that fails without the feature.
- **`checkDifficultyHint`**, step 5 above:
  - It reads the hints of **all five** radios of the "Difficulty" radiogroup in one `until(..., 10000)`. For each radio, `getAttribute('aria-describedby')`, then the text of `[id="<that id>"]` (the walk uses the Playwright library, which has no `toHaveAccessibleDescription`).
  - In a Lost Fleet game each hint must contain `starts at <n> VP` with that level's number in `STARTING_VP.lostFleet`.
  - In a base game (AL) each hint must equal the base hint of its level word for word: the script holds the five base strings of Task 1's list.
  - It logs `difficulty hint: 5 checked`; a miss is an ERROR line naming the level, and the walk exits 1 at its end.
- **At the end of a whole game** (`WALK_FULL=1`), informational only, never failing:
  - the final scoring entries of the two final tiles for the Automa and the player, read from the API's game (their counts and VP);
  - `automa final tiles: <tile> <count>, <tile> <count>`.
- **`local-dev`** documents `WALK_AUTOMA_DIFFICULTY`, the two fixtures, the commands of games AI to AL below, and the recording that came from AI.

- [ ] **Step 1:** Change the script, add the fixtures and the skill text. `node --check scripts/walk/solo.mjs`. Check each fixture with `node -e "JSON.parse(require('fs').readFileSync(process.argv[1],'utf8'))" <file>`.
- [ ] **Step 2:** `timeout 30m dotnet test ./Backend/Test/Server.Test/`: every case passes before anything is recorded.
- [ ] **Step 3: Run the walks.** This checkout's apps on ports 5090 and 3010. Run them one at a time, each as the Global Constraints say, with `WALK_API_URL=http://localhost:5090 WALK_APP_URL=http://localhost:3010` in front:

```bash
WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-automa.json WALK_AUTOMA_FACTION=11 WALK_AUTOMA_DIFFICULTY=3 WALK_START_HEXES=1-7,3-16 STEPS=10 timeout 15m node scripts/walk/solo.mjs   # game AI: Ultoma, 25 VP, the asteroid and distance tiles; recorded
WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-automa-deep.json WALK_AUTOMA_FACTION=11 WALK_AUTOMA_DIFFICULTY=2 WALK_START_HEXES=1-7,3-16 WALK_FULL=1 WALK_PREFER=new-planets,ships timeout 45m node scripts/walk/solo.mjs   # game AJ: a whole game at Automaechtig, 20 VP, with the deep space and distance tiles; not recorded
WALK_EXPANSION=lost-fleet WALK_AUTOMA_DIFFICULTY=3 STEPS=2 timeout 15m node scripts/walk/solo.mjs   # game AK: by the form, the Lost Fleet's hint and 25 VP; not recorded
WALK_AUTOMA_DIFFICULTY=3 STEPS=2 timeout 15m node scripts/walk/solo.mjs   # game AL: by the form, a base game: the base hint and 10 VP; not recorded
```

  - **How the games are judged.**
    - AI, AK and AL: by their steps passing and by the lines `automa start: ... checked` (and `difficulty hint: 5 checked` for AK and AL).
    - AJ must print `walk:solo: ENDED` with its scores, and `automa start: Automaechtig, 20 VP checked`.
    - The report gives AJ's `automa final tiles` line, the Automa's structures by kind at the end, and its final VP.
    - Each short walk gets at most three runs, AJ two.
    - A starting VP or hint that differs is this slice's, and is fixed here.
  - **When the retry rules meet a fix** (the Global Constraints allow one fix between runs, in a script this plan changes):
    - A fix in `solo.mjs` or a fixture counts as that one fix; the walk's next run is one of its runs.
    - A fix in the engine or the website is allowed here only when the walk shows a defect of Tasks 1 to 3 (a wrong starting VP, a wrong hint). It is committed by itself, before Task 4's commit, with its test. Then the narrow commands of the task it fixes, and the three full suites (and `pnpm check && pnpm build` for the website), run again before the walk's next run, which counts as one of its runs.
    - A defect outside this slice is not fixed here: report it, and the walk's proof as owed, with the log's last lines.
  - **Note the game ids** before the next walk (`solo.mjs` empties `.walk/`). Copy game AK's form screenshot (`.walk/solo-01-new-game-form.png`) to the scratchpad and look at it: the chosen level's hint reads "Two more cards, starts at 25 VP".
- [ ] **Step 4: Add the recording.**
  - Run `pnpm recording:add <game AI's id> solo-automa-lost-fleet`, then `UPDATE_SNAPSHOTS=1 timeout 30m dotnet test ./Backend/Test/Server.Test/ --filter "FullyQualifiedName~GameListsTests"`.
  - Restore the line-ending churn as the Global Constraints say, never touching a file of the new recording.
  - In the end, `git status --short Backend/Test/Server.Test` lists only files of the new recording.
  - Then run `timeout 30m dotnet test ./Backend/Test/Server.Test/`: every case passes.
  - The report says that the recording's first view holds the Automa at 25 VP and the final tiles 6 and 8. It lists the Automa's turns the recording holds (`card <n> with support card <m>: ...`), and whether any reached a new tiebreak: a mine under a support card naming the top slot (asteroids), or an upgrade 2b or 2d. Either answer is fine; the rule tests prove the choices.
- [ ] **Step 5:** Stop what you started; ports 5090 and 3010 free. **Step 6: Commit.**

```bash
git add scripts .claude/skills/local-dev/SKILL.md Backend/Test/Server.Test
git commit -m "test: the robot sets the Automa's level and plays the new final tiles to the end; one game recorded" -m "<co-author line>"
```

If the apps cannot be started: commit Step 1 only, and report that the walks and the recording are owed.

---

### Task 5: The checks CI runs

**Commit rule:** commit on `feat/lost-fleet-automa` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

**Shared machine:** the local database is shared with the owner's other checkout, whose apps may be running on ports 5080 and 3000: never reset the database, never stop the stack, never kill a process you did not start; this checkout's apps run on 5090 (API) and 3010 (website), and the robot takes `WALK_API_URL=http://localhost:5090 WALK_APP_URL=http://localhost:3010`.

- [ ] **Step 1: Compare the coverage.**
  - Run `pnpm rules:coverage`: it exits 1 as before this plan. Compare its uncovered members with a run on an export of the start commit (`git archive` into a scratch folder). Compare the two lists by hand (Windows paths, as slices 4e to 7d did).
  - **No new member may be uncovered without a truthful row** in `COVERAGE-EXCEPTIONS.md`. That covers every member of:
    - `Logic/Automa/AutomaChoices.cs`: `ChooseMine`, `ChooseUpgrade`, `PreferForFinalTile`'s two new arms, `UncolonizedPlanets`, `NearestTo`, `DistanceToNearest`, `PreferForDistanceTile`;
    - `Logic/Automa/AutomaSelection.cs`: `Most`;
    - `Logic/Automa/AutomaRules.cs`: `StartingVp`;
    - `Logic/Utils/Factory.cs`: `InitialAutomaState`;
    - `Logic/GameManager.cs`: `CreateGame`'s changed line.

    Prefer a rule test; a row's reason names the arm and why no rule test reaches it. `PreferForDistanceTile`'s "no institute on the map" arm (call 4) is reached by `BeforeItsInstituteTheBaseTiebreakChoosesTheMine`. If it is not, the row says so.
  - **Covered members.** A listed member that this plan made fully covered is removed from the table (the script fails on it).
  - **Committing.** When this step changed a file, commit before the next step:

```bash
git add Backend/Test/Rules.Test
git commit -m "test: the Automa's tiebreaks and levels are covered or listed with a true reason" -m "<co-author line>"
```

  With nothing to commit, say so in the report.
- [ ] **Step 2: Run `local-ci`.** With a clean tree, run the `local-ci` skill on the sides the diff selects (backend and frontend), with the start commit the controller wrote in the header as base. It is the last thing run.
- [ ] **Step 3: Report.** The report gives:
  - the `local-ci` table;
  - the coverage comparison;
  - the five new checklist rows and their tests, and LF-PLANET-09 left as slice 3 made it;
  - the engine's whole Lost Fleet solo games (Task 3), and any decision added to `ScriptedPerson`;
  - what the robot ran and saw: games AI to AL, AJ's final tiles line, and the recording `solo-automa-lost-fleet` with its Automa turns;
  - that no existing recording changed, and why (the table in the header);
  - any test of an earlier part this plan changed, and why (the Global Constraints' two kinds);
  - what is owed (the header's list);
  - any robot stop counted as environment-class, with its log lines;
  - the ten author's calls and the seven open questions, as still open for the owner;
  - this line, as written: "the epic must not reach `main` before the owner answers slice 8's open questions 1 to 4, with the open questions of the earlier slices".

---

## 7d's Gate 2 lessons, applied from the start

- **Minor 1** (rollback tests are `Kind=Other`): this plan has no rollback test. The replay of the Automa's turns is proven by every solo recording and by `solo-automa-lost-fleet`.
- **Minor 4** (zero is falsy): `AutomaDifficulty.Automalein` is 0 and its VP are 0. The robot parses and compares them without truthiness (Global Constraints).
- **Minor 7** (a check that fails without the feature): `checkAutomaStart` fails on 10 VP in a Lost Fleet game at the levels Automa to Ultoma. Every tiebreak test has a control the base chain answers differently.
- **Minor 8** (every new robot wait is bounded): the hint read is `until(..., 10000)`. The VP check reads the game the walk already read back.
- **Minor 3** (an ERROR line for a missing member): a missing Automa seat or `state.points` in the read-back game is an ERROR line, not a crash.

## Risks

1. **A recording reaches a new tiebreak after all.** The table in the header was read from the logs of the four solo recordings with the new tiles; a turn could hide in a sub-log the search missed. Tasks 2 and 3 run every replay; the Global Constraints say what to do.
2. **Geometry on the Lost Fleet solo board.** The tiebreak tests need hexes at chosen distances. Every distance they rely on is asserted before the choice, and the helper clears the other asteroids and deep-space planets so that (ii)'s targets are exactly the named ones. If a wanted shape does not exist in range 2 of a planet, use card 8 (range 4, final tile bottom; Automa spec §1) with the tile in the bottom slot, and say so.
3. **`ScriptedPerson` in a Lost Fleet game.** It may meet a decision it does not answer (a ship's tech tile, a federation token on a ship), and `Assert.Fail` stops the theory. Add the decision's first option and name it in the report.
4. **`PlaceBuilding` of an institute for the Automa.** It keeps the flag and the counts. If `BuildingUtils.HasSpareBuildingsOfType` reads something it does not set, the 2a skip in the upgrade tests fails visibly (2a chosen). Fix the arrangement, not the engine.
5. **Robot time.** AI, AK and AL up to 15 minutes each, AJ up to 45: about 1 hour and 30 minutes at most, plus retries. The two known bugs can stop AJ (environment-class).
6. **Line numbers.** The plan was written against `43ace0dc` and revised against `6bd3536d`, the start commit. Every line number here is "about"; follow the code at the start commit.
7. **An unexpected setup action in the engine's whole Lost Fleet solo games** (Task 3). `ScriptedPerson.SetupAction` takes `PossibleActions.Single()` and fails on any action it does not know. A Lost Fleet setup may offer more than one action, or one it does not handle. The executor reads which action and why:
   - one the rules ask of the person (a new faction's placement, a pick), with exactly one sensible answer: add its case, and keep the `Assert.Fail` arm;
   - several at once: choose the one the setup's order asks for (`StartingPlacement`), and name it in the report;
   - one the rules do not ask for: stop and report it as a defect of an earlier slice, with the game's options.
   The rows' person factions are base factions, so no new faction's setup step is expected.
8. **LF p.12 read from a text copy.** The table's two columns are interleaved with the Power/Q.I.C. column in the layout. The reading above was checked line by line (lines 575-608 of `.rulebook/lost-fleet.txt`). Open question 5 asks the owner to look at the page.

## Gate 2 review (2026-12-05)

Verdict REVISE: 1 major, 11 minor, 2 open questions. The review confirmed the rule readings, the replay safety (all 25 recordings scanned; the header's table is exact), the stored VP, the bounds and the robot limits. Folded in:

- **M1.** The controls of Task 2's two (ii) Facts could not give X: card 4 goes left (`AutomaCards.cs:33`), and `Directional` picks the last candidate going left (`AutomaSelection.cs:17-18`). Only cards 4 and 13 name no final tile, and both go left. The controls are now card 6 with the Lost Fleet tile in the bottom slot and `Satellites` on top, which ties through (c) and (d), goes right and gives X. The header has a "Directions" line, and Task 2's support cards name each card's direction. Every rule Fact expects a candidate that direction right does not pick, so none passes without its rule.
- **Minor 1.** The deep space (ii) guard keeps T named as Desert, in range of the new Automa mine on its tile, with X and Y Oxide (`APlanetInASectorWithTheAutomaIsNeitherPreferredNorATarget`). An implementation that ignored the Automa's sector would pick T.
- **Minor 2.** `AColonizedAsteroidIsNoTarget` also asserts `dist(X, A') < min(dist(Y, A'), dist(Y, B))`.
- **Minor 3.** The deck theory's parameters are `startsWith9` and `startsWith15`, asserted only when true: card 9 or 15 can be round 1's set-aside card (`AutomaDecks.cs:19-23`).
- **Minor 4.** `byForm`'s order: the Lost Fleet click, the level, the hint check, the screenshot, then "Launch game" (`solo.mjs:387`).
- **Minor 5.** The robot reads the hints of all five radios in one `until(..., 10000)` and compares each with `STARTING_VP`; in base game AL, word for word with the base hints.
- **Minor 6.** The hint is read by `getAttribute('aria-describedby')` and the text of `[id="…"]`: the Playwright library has no `toHaveAccessibleDescription`.
- **Minor 7.** The callers are named exactly: `GameManager.cs:274` passes `command.Options.Expansion`; the test call sites are `SoloGames.cs:40`, `SupabaseSoloGameTests.cs:46` and `AutomaRuleDataTests.cs:122-123`.
- **Minor 8.** Task 2's red claim lists exactly which Facts fail before Step 2. Each assertion kind is its own Fact, so every control runs; the guard Fact that passes before the change is named as such.
- **Minor 9.** LF-AUTOMA-04 and -05 cite "LF p.12; author's call 3" for the Firaks clause.
- **Minor 10.** Task 4 says how a fix meets the retry rules: a script fix is the one fix between runs; an engine or website fix is allowed only for a defect of Tasks 1 to 3, committed by itself with its test, and Tasks 1 to 3's checks run again before the next run.
- **Minor 11.** Task 1 Step 0 makes `.rulebook/lost-fleet.txt` with `pdftotext` if it is missing (a check today).
- **Open questions added:** 6, the whole Lost Fleet solo games through `ScriptedPerson` (with risk 7, an unexpected setup action, and what the executor does); 7, call 2's one difference from `LostFleetRules.Colonizes`, a Transdim planet with a Gaiaformer.
- **Start commit.** The branch is cut from `epic/implement-lost-fleet` at `6bd3536d` (7d merged; tree `658fc5d9`).
