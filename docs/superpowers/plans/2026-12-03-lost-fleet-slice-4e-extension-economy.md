# The Lost Fleet, slice 4e: the scoring board extension with its advanced tech tile, and the adjusted Economy tile — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A Lost Fleet game created from now on has the scoring board extension below its scoring board, holding a seventh advanced tech tile that a player takes with at least 25 VP (on the extension's other side: with 3 explored spaceships) instead of a research level; and the adjusted Economy tile, one of its two sides at random, which changes what levels 3 and 4 of the Economy area earn. The server shows and offers both, the website draws them, the robot checks them, and the Lost Fleet games with ships are recorded again.

**Architecture:** Both pieces are state of `BoardState.LostFleet` (null in a base game), laid by `BoardRandomizer` or dictated. The extension's tile is taken through the existing `ChooseTechnologyTile` action: its handler looks on the extension when no research area offers the tile, and puts the extension's condition in the place of the research level. The Economy tile is read in the one place that computes the Economy income (`IncomeUtils`); its victory point is one new kind of stored income (`PointsIncome`) that only a game with that side ever holds, paid in the income phase. No new action, decision, route or migration.

**Tech Stack:** C# / .NET 11 (Engine, Server, xunit), SvelteKit 5 (`Frontend/Web`), Playwright scripts (`scripts/walk`).

**Spec:** `docs/superpowers/specs/2026-12-02-lost-fleet-expansion-design.md` — "The four ships" (State; "The extra advanced tile (LF p.5, p.10)"; "The economy tile (LF p.6)"), "Tiles and tokens" (its last paragraph: 6 advanced tiles on the research board and 1 on the extension), "Where the remaining pieces show on the website" (first bullet), "A dictated setup, in development only", "Decided by the owner" (3), "Constraints", "Tests and the robot", the paragraph "Slice 4 is built in parts". Rulebook text: `.rulebook/lost-fleet.txt` (git-ignored; `pdftotext -layout ~/Downloads/GaiaProject_LostFleet_Rulebook.pdf .rulebook/lost-fleet.txt` when missing; on this machine the text is already made): LF p.2 (Components), LF p.5 "Changes to the Boards" (Scoring Board), LF p.6 (Research Board: "the adjusted Economy Research Area tile"), LF p.10 (the paragraph printed beside "1) Action: Build a Mine": "There will also be 1 additional Advanced Tech available ..."), LF p.11 (solo setup: "the variable setup for 2 players"). Pictures: `Frontend/Web/static/assets/Resources/Boards/Overlays/ScoringBoardExtension.webp`, `AdvancedTileVP.webp`, `AdvancedTileShuttles.webp`, `EconomyPower.webp`, `EconomyVP.webp`; `Boards/ResearchBoard.webp`, `Boards/ScoreTrack.webp`.

**Branch:** `feat/lost-fleet-extension-economy`, cut from `epic/implement-lost-fleet` (which holds slices 1 to 4d, one commit each, and three small fixes). Start commit: `42d12f1d` (the controller made the branch; no task creates or switches a branch). When the slice is done the controller merges it into `epic/implement-lost-fleet` on this machine (owner, 2026-12-03); nothing is pushed, no pull request is opened by this plan, and nothing ever touches `main`. The `dev-flow` skill still names `develop/upgrade`: that branch is retired, ignore those lines.

**Owed to slice 9, to be said in the pull request:** (a) the extension's side with 3 or 4 players (drawn at random in every game, owner 2026-12-02): no Lost Fleet game of 3 or 4 seats can be created yet, so here every game gets the 25 VP side, the side is not in the dictated setup, and the condition of the other side is built and tested on an arranged state only; (b) the spec's robot target "both sides of the extension and of the economy tile" over runs with dictated setups, and, only if game B of Task 6 could not be played with the 2-player fixture, the power side in a recorded 2-player game; (c) the click that takes the extension's tile on the page, unless a whole game of Task 6 reaches it.

**What slices 4b to 4d leave, which this plan builds on** (read the code, it is the authority; this plan was drafted before 4d was built and checked again against the code of the start commit on 2026-12-03): `LostFleetState { Ships }`, `ShipState` (with 4d's `TechTiles` and `FederationToken`), `LostFleetRules` (`Ship`, `LowestFreeSpace`, `Name`, 4d's `HasShuttleOn`); `BoardRandomizer.RandomizeShips` (it makes `Board.LostFleet` for a map with ships); from 4c: no Q.I.C. action on a new Lost Fleet board (so a rule test gains a tech tile by an upgrade to a research lab, never by the base Q.I.C. action), `DictatedSetup.AutomaShip`, the research board's wrapper and colonization overlay in `ResearchBoard.svelte`, the `players` column of `DictatedSetupTests.IllegalSetups`; from 4d: `DictatedSetup.Ships`, `Boards.LostFleetShips(players)`, `RuleGame.StartLostFleet(DictatedShip[] ships, params Race[])` and `StartLostFleetSolo(person, automa, automaShip, ships)`, the ship branches of `ChooseTechnologyTileActionHandler` and `AcquireTechnologyTileEffect`, the first message of `ChooseTechnologyTileWorkflow` ("... (the Ships view has more)"), the robot's `WALK_PREFER=ship-pieces`, the fixtures' key `ships`, the recordings `opening-2p-lost-fleet`, `solo-explore-lost-fleet`, `solo-ship-action-lost-fleet`, `solo-automa-ships-lost-fleet` and `solo-ship-tile-lost-fleet`. Where the code differs from a name written here, follow the code and say so in the report.

## Global Constraints

- Enums are stored and sent as numbers and `Frontend/Web/src/lib/dto/enums.ts` mirrors them by order: new members are appended, never inserted. This plan adds two enums (`ExtensionSide`, `EconomyTileSide`), mirrored on the website in Task 4, and appends one member to `IncomeType` (`Points`, value 3; the website has no mirror of that enum). No member is added to a component enum.
- **Nothing new is written for a base game.** `LostFleetState` and its new class `ScoringBoardExtension` are written for Lost Fleet games only: their new members need no attribute and are copied in `Clone()`. The new stored class `PointsIncome` is appended to the `[JsonDerivedType]` list of `Income`; only a game whose Economy tile shows its VP side ever holds one. Every new view member is nullable and carries `[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]`; on the website it is optional (`?:`). `Backend/Test/Engine.Test/DataAccess/StoredMembers.baseline.txt` is never edited. The stored model holds no dictionary.
- A base game has no extension and no Economy tile: its six advanced tiles, its incomes, its offers, its views and its stored document are what they are today. The base rule tests, the base recordings and their snapshots stay green and are not edited.
- **The board is the truth, not the expansion.** A Lost Fleet game stored before this part (every existing recording) has a `LostFleet` without extension and without Economy tile: the Economy area earns what the board prints, no seventh tile is offered or accepted, nothing throws, and its views do not change. So every existing recording passes through every task; Task 6 then replaces those that have ships with games the present rules set up. The recordings `opening-solo-lost-fleet` and `solo-asteroid-lost-fleet` are never touched.
- A task that touches a view model, an enum the website reads or what the views offer follows the `api-contract` skill: both sides in that task's commit. No new action type and no new decision: the lists kept by hand for those are not touched. The one hand-kept list this plan extends is `Income`'s `[JsonDerivedType]`.
- A move that is not allowed is refused the engine's usual way (handled false, a message), never by an exception: an advanced tile that lies nowhere (a base game, an unknown number, a taken tile, a game without extension) is a clean refusal. One inherited exception stays as it is: an advanced tile chosen with no federation token green side up is not refused by `Validate` in the base game; `ResourceUtils.ApplyCost(UseFederationTokenCost)` throws ("no matching element"), and TILE-ADV-03 asserts that text. This plan neither cleans that refusal nor edits that test, and the extension's tile is refused the same way.
- **The local database and the machine are shared.** Never reset the database, never stop the Supabase stack, never kill a process this session did not start. Ports 5080 and 3000 are left to the owner: robot runs use this checkout's apps on ports 5090 and 3010 (the `local-dev` skill, "Recordings and the walk"). This plan adds no migration.
- **No robot run may hang the work** (owner, 2026-12-03). Every robot command (`scripts/walk/walk.mjs`, `scripts/walk/solo.mjs`, `scripts/web-play.mjs`, `scripts/web-smoke.mjs`) is started as `<variables> timeout <limit> node <script>`: the script itself, not `pnpm walk` or `pnpm walk:solo`, so that the kill reaches it; as a background task (`run_in_background`) whose output goes to a file under the scratchpad, never as a foreground command. The limits: `timeout 15m` for a walk of some steps, `timeout 45m` for a whole game (`WALK_FULL=1`). The walks stop themselves at 12 and 40 minutes: `WALK_TIMEOUT_MIN` is never raised. One walk at a time. A walk that fails or is stopped is run again at most twice (three runs in all; a whole game: two runs in all), with at most one fix in between and only in a script this plan changes; after that its proof is reported as owed, with the last 30 lines of `.walk/solo.log` or of its output, and the task goes on to its next step. Waiting for the API or the website to answer is an until-loop with an end (3 minutes). A `dotnet test` run is started with `timeout 30m` in front. When a task is over, what it started is stopped, ports 5090 and 3010 are free, and a `chrome-headless-shell` process left behind is named in the report, not hunted.
- In a solo Lost Fleet rule test the Automa explores and covers ships on its own turns: a test that plays turns there is made deterministic (the Hadsch Hallas as the Automa, or an arranged deck); such tests were flaky in slices 4b and 4c.
- A task's own check is the commands its steps name. For the engine tasks (1 to 3) that is the whole Rules, Engine and Server suites, on purpose: an engine change can break a base rule test or the replay of a recording, and only the full run shows it. Nobody runs the `local-ci` skill before the last task.
- Every commit is made on `feat/lost-fleet-extension-economy`; its message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below). Never pass `--no-gpg-sign` or `--no-verify`.
- Rule tests: one row of `Backend/Test/Rules.Test/CHECKLIST.md` per rule, in a **new table `### Boards`** placed after the table `### Ships` (the rulebook's chapter "Changes to the Boards"), ids `LF-BOARD-01` to `LF-BOARD-12`. Slices 4b to 4d use `LF-SHIP` ids only (4d's last is LF-SHIP-54) and this plan adds none of those. If a table `### Boards` or an id `LF-BOARD-NN` exists when Task 1 starts, continue after its last row, shift every id of this plan by the same amount and say so in the report. Expected values come from the rulebook (`LF p.N`) and the pictures (`LF art <path>`), never from the engine; tests in `Backend/Test/Rules.Test/LostFleet/` with `[Trait("Rule", id)]`; a test that is not a rule carries `[Trait("Kind", "Other")]`. Games come from `RuleGame.StartLostFleet(...)` (2 players: the Twilight on `I1-0`, the T F Mars on `I3-0`, the Eclipse on `I5-0`) and `RuleGame.StartLostFleetSolo(person, automa)`, arranged with the scenario shortcuts; a shuttle is put on a ship with `EditGame` (each test class has its own small `WithShuttle`, as `ShipActionTests` has). Never call `BoardShape` on a Lost Fleet map.
- Shell commands run from the repository root unless a step says otherwise. C# files use tabs. Comments say why, in plain English.

## The rules of this part (LF p.2, p.5, p.6, p.10, p.11; LF art Boards/Overlays)

**The scoring board extension (LF p.5).** "Take the Scoring Board Extension. For 2 players, always use the side showing 25 victory points. For 3 or 4 players, use the side showing 3 Exploration Shuttles. In later games, you can decide at random which side to use. Put the Scoring Board Extension below the scoreboard and then place a random additional Advanced Tech tile onto the extension." The solo game uses the 2-player setup (LF p.11): the 25 VP side. The owner decided (2026-12-02) that with 3 or 4 players the side is drawn at random in every game: that draw belongs to slice 9. The seventh tile comes from the same tiles as the six of the research board (LF p.3: the new advanced tiles are shuffled in with the base ones, slice 5; until then the fifteen base tiles): seven different tiles.

**Taking the extension's tile (LF p.10).** "There will also be 1 additional Advanced Tech available. However, when taking this tile, you do not need to meet the first condition for taking an Advanced Tech (i.e. your player token must have reached level 4 or 5 of the research area). Instead, the conditions shown on the Scoring Board Extension are applied (either you have at least 25 victory points or have explored 3 different spaceships in the Lost Fleet; the latter condition only applies in 3- and 4-player games). The second and third conditions for taking an Advanced Tech tile (flip a Federation token and cover a Standard Tech tile with an Advanced Tech tile) remain unchanged." Everything else of an advanced tile is the base rule (RB p.13): it is taken instead of a standard tile whenever a tech tile is gained, the player then advances in a research area of their choice, and the tile is not refilled.

**The adjusted Economy tile (LF p.6).** "Take the adjusted Economy Research Area tile and place it with a random side up so it covers the previous income symbols for levels 3 and 4." The rulebook has no text for the two sides; they are read from the pictures (the upper half is level 4, the lower half level 3, as the board runs):

| Level | The board (RB p.22) | Power side (`EconomyPower.webp`) | VP side (`EconomyVP.webp`) |
|---|---|---|---|
| 3 | 1 ore, 3 credits, charge 3 power | 1 ore, 2 credits, charge 3 power | 1 ore, 3 credits, 1 VP |
| 4 | 2 ore, 4 credits, charge 4 power | 2 ore, 2 credits, charge 2 power | 2 ore, 4 credits, 1 VP |

The values were compared with the ledger of the other implementation (`boardgamers/gaia-project`, `docs/lost-fleet/RULES_CLARIFICATIONS.md` F1 and E6, read 2026-12-03): the same eight numbers, and the same reading of the extension's three conditions.

**The Automa** has no wallet, takes no income and no tech tile from a player's choice (LF p.11-12 change nothing of that): the Economy tile never touches it.

**Author's calls** (the rulebook is silent). **For the owner to confirm:**
1. The 25 VP are a threshold, not a cost: the player needs at least 25 VP at the moment the tile is taken and keeps them (the extension shows the number without a cost arrow; LF p.10 "you have at least 25 victory points").
2. "Explored 3 different spaceships" is counted as the spaceships that hold one of the player's Exploration Shuttles. In the games of this part (2 players, solo) that side never lies; its condition is built now and tested on an arranged state.
3. The Automa never takes the extension's tile. Its rule "at level 4 it removes the area's advanced tile instead of advancing" belongs to a research area, and the extension has none.
4. The Economy tile covers the income symbols of levels 3 and 4 only: the 3 power charged on reaching level 3 (printed between the levels) and level 5's gains stay as the board prints them.
5. The VP of the Economy tile's VP side are gained in the income phase with the player's resources, 1 VP in each income phase the player is at level 3 or 4, before any ordering of power incomes; the player's box shows them with the income.
6. Level 4 of the power side charges less power (2) than level 3 (3): the picture shows it so and the other implementation reads the same. Settle with the physical copy if in doubt.
7. A Lost Fleet game **created before this part** keeps a board without extension and the Economy income the board prints: stored games are not changed (the app has no users; the recordings are such games).
8. The dictated setup names the Economy tile's side and the extension's tile; the extension's side is neither dictated nor drawn before slice 9.
9. On the website the extension is drawn in the Scoring Board view, not on the map view's small scoring track; the tile choice's message says that the Scoring Board has one more tile, and the page does not change view by itself.

The owner's settled rulings stand and are not re-asked: with 3 or 4 players the extension's side is random in every game (slice 9); in a solo game the person has 2 shuttles.

Not in this part: the six new advanced tiles and the revised picture `ADVtypLF` (slice 5); the Twilight's artifacts (4f); the draw of the extension's side (slice 9); anything of the terraforming board (slice 7).

## Review Focus

1. A base game and a Lost Fleet game stored before this part (no extension, no Economy tile: every existing recording) play on unchanged: the printed Economy income, no seventh tile offered or accepted, a clean refusal for a tile that lies nowhere, no new key in any view, no new member in a base document. Tests in Tasks 1, 2, 3 and 4.
2. The two conditions never mix: the extension's tile ignores research levels and asks for 25 VP (24 is refused, 25 accepted, nothing is spent); the six tiles of the research board still ask for level 4 or 5 whatever the VP; the federation token and the covered tile are asked for both; a taken extension tile is gone for everyone. Tests in Task 2.
3. Seven different advanced tiles in every Lost Fleet game, whatever is dictated: the six drawn around a dictated extension tile never hold it, the extension's tile drawn around six dictated ones is none of them, and a setup naming one tile in both places is refused. Tests in Task 1.
4. The Economy tile changes levels 3 and 4 and nothing else: levels 1, 2 and 5, the 3 power of reaching level 3, a step played and a level arranged give the same income, and the VP arrive exactly once per income phase, also when the player must put power incomes in order. Tests in Task 3.
5. What the server offers is what the engine accepts: the extension's tile is clickable exactly when its condition, a green federation token and an uncovered standard tile are there, and is accepted when posted; without one of the three it is not offered, and below 25 VP the post is refused; the income in the player's view holds the tile's VP. Tests in Task 4.

---

### Task 1: The extension and the Economy tile at setup

**Commit rule:** commit on `feat/lost-fleet-extension-economy` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

Follow the `api-contract` skill: both sides of the contract in this task's commit. (The document stored in `games.state` gains `LostFleetState.Extension` and `EconomyTile`; the website does not read them before Task 4.)

**Files:**
- Create: `Backend/Libraries/Engine/Enums/ExtensionSide.cs`, `EconomyTileSide.cs`
- Modify: `Backend/Libraries/Engine/Model/Board/LostFleetState.cs`, `Backend/Libraries/Engine/Logic/Board/BoardRandomizer.cs`, `Backend/Libraries/Engine/Commands/DictatedSetup.cs`, `DictatedSetupValidator.cs`
- Modify: `scripts/fixtures/setups/lost-fleet-2p.json`, `lost-fleet-solo-planets.json`
- Modify (test support): `Backend/Test/Rules.Test/Scenario/Boards.cs`, `RuleGame.cs`; `Backend/Test/Rules.Test/Variants/DictatedSetupTests.cs`; `Backend/Test/Engine.Test/DataAccess/LostFleetStateStoredFormatTests.cs`
- Modify: `Backend/Test/Rules.Test/CHECKLIST.md`; Create: `Backend/Test/Rules.Test/LostFleet/BoardsSetupTests.cs`
- Modify: `docs/superpowers/specs/2026-12-02-lost-fleet-expansion-design.md` ("The author's calls": Step 1)

**Interfaces — produces:**

```csharp
// Enums/ExtensionSide.cs — no ToDescription formatter (it would be one more uncovered member)
/// <summary>The side of the scoring board extension in play: what stands in for the research level when its advanced tech tile is taken (LF p.5, p.10).</summary>
public enum ExtensionSide { VictoryPoints, Shuttles }     // 0: at least 25 VP; 1: 3 different spaceships explored

// Enums/EconomyTileSide.cs — no formatter either
/// <summary>The side of the adjusted Economy tile in play (LF p.6): what levels 3 and 4 of the Economy area earn.</summary>
public enum EconomyTileSide { Power, VictoryPoints }      // 0, 1

// Model/Board/LostFleetState.cs — written for Lost Fleet games only: no attribute; both copied in LostFleetState.Clone()
/// <summary>The scoring board extension with its advanced tech tile (LF p.5); null in a game stored before it was laid.</summary>
public ScoringBoardExtension Extension { get; set; }
/// <summary>The side of the adjusted Economy tile (LF p.6); null in a game stored before it was laid: the board's printed income holds.</summary>
public EconomyTileSide? EconomyTile { get; set; }

public class ScoringBoardExtension
{
	public ExtensionSide Side { get; set; }
	public AdvancedTechnologyTileType AdvancedTile { get; set; }
	/// <summary>False once a player took the tile: it is not refilled (RB p.13).</summary>
	public bool IsAdvancedTileAvailable { get; set; }
	public ScoringBoardExtension Clone();
}

// Commands/DictatedSetup.cs — never stored, so no attribute
/// <summary>The side of the adjusted Economy tile. A Lost Fleet game only.</summary>
public EconomyTileSide? EconomyTile { get; set; }
/// <summary>The advanced tech tile on the scoring board extension: none of AdvancedTiles. A Lost Fleet game only.</summary>
public AdvancedTechnologyTileType? ExtraAdvancedTile { get; set; }

// Rules.Test/Scenario/Boards.cs: the two pieces every Lost Fleet game of the rule tests is created with
public const EconomyTileSide LostFleetEconomyTile = EconomyTileSide.Power;
public const AdvancedTechnologyTileType LostFleetExtensionTile = AdvancedTechnologyTileType.Immediate2PointsPerMine;

// Rules.Test/Scenario/RuleGame.cs
/// <summary>
/// StartLostFleet with more of the setup named: dictate changes the setup the helper would send (the factions, the map of
/// Boards.LostFleet(2), Boards.LostFleetShips(2), Boards.LostFleetEconomyTile, Boards.LostFleetExtensionTile) before the
/// game is created.
/// </summary>
public static RuleGame StartLostFleet(Action<DictatedSetup> dictate, params Race[] racesInTurnOrder);
```

- `RuleGame`: the existing `StartLostFleet` overloads go through the new one; `StartLostFleetSolo` dictates the same two constants. So every Lost Fleet game of the rule tests has the power side and the tile "2 VP per mine" on its extension, and none of its six research areas holds that tile. A call that passes a bare `null` as its first argument is now ambiguous between slice 4d's `StartLostFleet(DictatedShip[] ships, ...)` and the new overload: run `rg -n "StartLostFleet\(null" Backend/Test` and give each hit a typed argument (`(DictatedShip[])null`), changing nothing else of the test.
- `BoardRandomizer`:
  - The advanced tiles. A base game draws its six exactly as today. A Lost Fleet game: the six of the research board are `_setup.AdvancedTiles` when dictated, else the first six of a shuffle of `GameCatalog.InPlay<AdvancedTechnologyTileType>(_expansion)` **without** `_setup.ExtraAdvancedTile`; the extension's tile is `_setup.ExtraAdvancedTile` when dictated, else one drawn at random among the tiles in play that are none of the six.
  - A new step after `RandomizeShips()`, for a board that has a `LostFleet` (the step before made it): `Extension = new ScoringBoardExtension { Side = ExtensionSide.VictoryPoints, AdvancedTile = <that tile>, IsAdvancedTileAvailable = true }` and `EconomyTile = _setup?.EconomyTile ?? <one of the two sides at random>` (`ThreadSafeRandom.ThisThreadsRandom`, as `RandomizeShips` draws). The side of the extension is always `VictoryPoints` here: every game that can be created has 2 seats or is solo (LF p.5, p.11); slice 9 adds the draw for 3 and 4 players. Say so in a comment.
- `DictatedSetupValidator.Validate`, after the checks it has (the map, the Automa's ship, 4d's ship pieces), in this order:

| Check | Message |
|---|---|
| `EconomyTile` named, not a Lost Fleet game | `A dictated Economy tile needs a Lost Fleet game.` |
| `EconomyTile` not a member of the enum | `{value} is not a side of the Economy tile.` |
| `ExtraAdvancedTile` named, not a Lost Fleet game | `A dictated extension tile needs a Lost Fleet game.` |
| `ExtraAdvancedTile` not in play (`GameCatalog.IsInPlay`; an undefined value included) | `{tile} is not one of the game's advanced tech tiles.` |
| `ExtraAdvancedTile` also among the dictated `AdvancedTiles` | `The dictated advanced tech tiles name {tile} twice.` |

- The two fixtures (numbers, as their other keys): `lost-fleet-2p.json` gains `"economyTile":0,"extraAdvancedTile":3`; `lost-fleet-solo-planets.json` gains `"economyTile":1,"extraAdvancedTile":3` (the solo games of the robot show the VP side, the 2-player ones the power side).

- [ ] **Step 0:** Make the rulebook text when `.rulebook/lost-fleet.txt` is missing (the command in the header).
- [ ] **Step 1: Checklist and spec.** Add after the table `### Ships` (if `LF-BOARD` ids exist already, shift as the Global Constraints say):

```markdown
### Boards

| Id | Rule | Source | Status |
|----|------|--------|--------|
| LF-BOARD-01 | The scoring board extension lies below the scoring board with one more advanced tech tile, drawn at random from the same tiles as the six of the research board: seven different tiles | LF p.5; LF p.3 | tested |
| LF-BOARD-02 | With 2 players and in the solo game the extension shows its side of 25 victory points | LF p.5; LF p.10; LF p.11 | tested |
| LF-BOARD-03 | With 3 or 4 players the extension's side, 25 victory points or 3 Exploration Shuttles, is drawn at random in every game | LF p.5; owner ruling 2026-12-02 | not-implemented |
| LF-BOARD-04 | The adjusted Economy tile lies with a random side up over the income of levels 3 and 4 of the Economy area | LF p.6 | tested |
```

  In the spec, append to "The author's calls": `- The scoring board extension's 25 VP are a threshold, not a cost; the Automa never takes the extension's tile; the extension's side is always the 25 VP one until 3 and 4 seats exist (slice 9); the Economy tile covers the income of levels 3 and 4 only, and its VP are gained with the income (slice 4e's plan lists these calls in full).`
- [ ] **Step 2: Write the failing tests** (`BoardsSetupTests.cs`):

```csharp
[Fact][Trait("Rule", "LF-BOARD-01")] public void TheExtensionHoldsASeventhAdvancedTile()
// 20 Lost Fleet games of 2 players and 20 solo ones created without a setup (RuleGame.Create): each has
// LostFleet.Extension with IsAdvancedTileAvailable true and a tile that GameCatalog.InPlay<AdvancedTechnologyTileType>
// (Expansion.LostFleet) holds and none of the six research areas holds; the six are different; over the 40 games at
// least 4 different tiles are seen on the extension
[Fact][Trait("Rule", "LF-BOARD-02")] public void WithTwoPlayersAndSoloTheExtensionShowsItsSideOf25Vp()
// the same 40 games: Extension.Side is ExtensionSide.VictoryPoints in every one
[Fact][Trait("Rule", "LF-BOARD-04")] public void TheEconomyTileLiesWithARandomSideUp()
// the same 40 games: LostFleet.EconomyTile is never null, and both sides are seen over the 40
[Fact][Trait("Kind", "Other")] public void ABaseGameHasNeitherPiece()
// 20 base games (RuleGame.Create): BoardState.LostFleet is null, six different advanced tiles above the areas, and the
// stored document (GameDocumentSerializer.ToJson) holds no "Extension" and no "EconomyTile"
[Fact][Trait("Kind", "Other")] public void TheRuleTestsBoardsHoldTheirPieces()
// StartLostFleet(Terrans, Xenos) and StartLostFleetSolo(Terrans, Itars): the power side, the extension's tile
// Immediate2PointsPerMine, available, side VictoryPoints, and no research area holds that tile.
// StartLostFleet(s => s.EconomyTile = EconomyTileSide.VictoryPoints, Terrans, Xenos): the VP side, everything else the same
[Fact][Trait("Kind", "Other")] public void DictatedPiecesAreWhereTheSetupPutsThem()
// a 2-player Lost Fleet game created with EconomyTile VictoryPoints, ExtraAdvancedTile Passive3PointsPerTradingStation and
// AdvancedTiles the first six members of the enum: exactly those, in their places. Then 20 games with only
// ExtraAdvancedTile ActionGain3Ores dictated: it lies on the extension and never above a research area. Then 20 games
// with only AdvancedTiles (the first six) dictated: the extension's tile is none of the six
```

  In `DictatedSetupTests.IllegalSetups` (rows `{ name, setup, options, players, reason }`), five new rows, each with 2 players: an Economy tile in a base game (`Options()`; "needs a Lost Fleet game"); the side `(EconomyTileSide)2` (`LostFleetOptions()`; "is not a side of the Economy tile"); an extension tile in a base game (`Options()`; "A dictated extension tile needs a Lost Fleet game"); the tile `(AdvancedTechnologyTileType)99` (`LostFleetOptions()`; "is not one of the game's advanced tech tiles"); `ExtraAdvancedTile = ActionGain1Qic5Credits` with `AdvancedTiles` the first six members, which hold it (`LostFleetOptions()`; "twice"). In `LostFleetStateStoredFormatTests`: the state of `ShipsAndShuttlesRoundTripAndCloneDeeply` also holds an extension (`Shuttles` side, `ActionGain3Ores`, available) and the Economy tile `VictoryPoints`: both are read back, the clone's extension is another object with the same values, and changing the clone's `IsAdvancedTileAvailable` leaves the original; a new fact `AStateStoredBeforeTheBoardsReadsWithoutThem`: `{"LostFleet":{"Ships":[]}}` read as a `BoardState` has `Extension` null and `EconomyTile` null.

- [ ] **Step 3:** Run `dotnet test ./Backend/Test/Rules.Test/ --filter "FullyQualifiedName~BoardsSetupTests"`: FAIL (compile error).
- [ ] **Step 4:** Implement.
- [ ] **Step 5:** Run `dotnet test ./Backend/Test/Rules.Test/ --filter "Status!=KnownBug"`, `dotnet test ./Backend/Test/Engine.Test/ --filter "Category!=LocalSupabase"`, `dotnet test ./Backend/Test/Server.Test/`: all PASS, every recording included (their stored boards hold neither piece; the tests that create a game from a fixture now get both, and nothing reads them yet).
- [ ] **Step 6: Commit**

```bash
git add Backend scripts/fixtures/setups docs/superpowers/specs
git commit -m "feat(engine): the scoring board extension and the adjusted Economy tile at setup" -m "A Lost Fleet game gets a seventh advanced tech tile on the extension (its 25 VP side) and one side of the Economy tile, drawn at random or dictated. Nothing reads them yet." -m "<co-author line>"
```

---

### Task 2: Taking the extension's advanced tile

**Commit rule:** commit on `feat/lost-fleet-extension-economy` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

**Files:**
- Modify: `Backend/Libraries/Engine/Logic/LostFleet/LostFleetRules.cs`, `Backend/Libraries/Engine/Logic/ActionHandlers/Rounds/ChooseTechnologyTileActionHandler.cs`, `Backend/Libraries/Engine/Logic/Entities/Effects/AcquireTechnologyTileEffect.cs`
- Modify: `Backend/Test/Rules.Test/CHECKLIST.md`; Create: `Backend/Test/Rules.Test/LostFleet/ExtensionTileTests.cs`

**Interfaces:**
- Consumes: Task 1 (`LostFleetState.Extension`, `Boards.LostFleetExtensionTile`); `TechSteps.Advanced(tile, covered)` and `TechSteps.Covered` of `Rules.Test/Technology/TechSteps.cs` (the same assembly).
- Produces:

```csharp
// LostFleetRules
public const int PointsForTheExtensionsTile = 25;     // LF p.5, p.10
public const int ShipsForTheExtensionsTile = 3;       // LF p.5, p.10
/// <summary>
/// The extension, when this advanced tile lies on it and no research area offers the same tile; null otherwise: a base
/// game, a game stored before the extension, the tile already taken, a tile of the research board. A research area
/// offers a tile when its AdvancedTileType is that tile and its IsAdvancedTileAvailable is true.
/// </summary>
public static ScoringBoardExtension ExtensionHolding(GaiaProjectGame game, AdvancedTechnologyTileType tile);
/// <summary>The spaceships that hold one of the player's Exploration Shuttles.</summary>
public static int ShipsExploredBy(GaiaProjectGame game, string playerId);
/// <summary>
/// Null when the player meets what the extension's side asks in place of the research level (LF p.10): at least 25 VP,
/// or a shuttle on 3 different spaceships; otherwise the refusal's text.
/// </summary>
public static string WhyNotTheExtensionsTile(ScoringBoardExtension extension, GaiaProjectGame game, PlayerInGame player);
```

  - The two texts of `WhyNotTheExtensionsTile`: `You need at least 25 VP to take the advanced tile of the scoring board extension: you have {points}.` and `You need an Exploration Shuttle on 3 different spaceships to take the advanced tile of the scoring board extension: you have {ships}.`
  - `ChooseTechnologyTileActionHandler.Validate`, for an advanced tile: it is available when a research area offers it (today's check) **or** `ExtensionHolding` answers; for the extension's tile the level check (`IsAtLevelFourOrFive`, whose `Tracks.Single` would throw for it) is replaced by `WhyNotTheExtensionsTile`; the check of the covered tile and the federation token's cost stay as they are for every advanced tile: `Validate` gets no check of the federation token in this slice, so a token that is already gray is refused by the base game's throw (the Global Constraints name it). `HandleImpl` needs no change: the tile's own effect, the token flipped and the free research step follow from `action.Advanced`. A tile of the research board is handled exactly as before.
  - `AcquireTechnologyTileEffect`: for an advanced tile that `ExtensionHolding` answers, the extension's `IsAdvancedTileAvailable` becomes false (today `Tracks.Single` throws for it); otherwise today's lines. The event recorded is the same.

- [ ] **Step 1: Add the checklist rows:**

```markdown
| LF-BOARD-05 | The extension's advanced tech tile needs no level of a research area: on the side of 25 victory points the player needs at least 25 VP instead | LF p.10; LF art Boards/Overlays/AdvancedTileVP.webp | tested |
| LF-BOARD-06 | On the side of 3 Exploration Shuttles the player needs to have explored 3 different spaceships instead | LF p.10; LF art Boards/Overlays/AdvancedTileShuttles.webp | tested |
| LF-BOARD-07 | The other two conditions hold for the extension's tile: a federation token is flipped to its gray side and one of the player's standard tech tiles is covered; the player then advances in an area of their choice | LF p.10; RB p.13 | tested |
| LF-BOARD-08 | The extension's tile is not refilled: once taken it is gone | LF p.5; RB p.13 | tested |
| LF-BOARD-09 | The six advanced tiles of the research board keep their first condition: level 4 or 5 of their area, whatever the player's VP or shuttles | LF p.10 | tested |
```

- [ ] **Step 2: Write the failing tests** (`ExtensionTileTests.cs`; the class summary says how a test gets ready. Games are `RuleGame.StartLostFleet(Race.Terrans, Race.Xenos).SkipSetupWithDefaults()`: the Terrans' mines on `1-7` and `3-16`, the extension's tile `Boards.LostFleetExtensionTile` (2 VP per mine, RB p.24), every research level of the Terrans below 4. A small helper `ReadyForATile(g, race, hex, points)`: the race gets the standard tile `TechSteps.Covered` (`GiveTechnologyTile`) and a federation token green side up (`FederationToken.FromBonus(FederationTokenType.Credits)`), then gains a tech tile by an upgrade: a trading station put on `hex`, one of its starting mines, with `PlaceBuilding` (always `3-16` for the Terrans and `1-8` for the Xenos, whose three starting mines stand on `1-8`, `2-10` and `3-18`), 3 ore and 5 credits given, `RuleSteps.UpgradeTo(hex, BuildingType.ResearchLab)` played in its own turn, and the other player's power offer answered, as `ShipActionTargetTests`' `AnswerOffers` does (there is one both times: the Xenos' mine on `3-18` touches `3-16`, and the upgrade on `1-8` gives the Terrans one); last, with the tile choice pending, its VP are set to `points` with `Edit`. After that the Terrans have 1 mine and 1 research lab):

```csharp
[Fact][Trait("Rule", "LF-BOARD-05")] public void With25VpTheExtensionsTileIsTakenWithoutAnyResearchLevel()
// ReadyForATile(g, Terrans, "3-16", 25): TechSteps.Advanced(Boards.LostFleetExtensionTile) is accepted; the tile is theirs and
// covers TechSteps.Covered; LostFleet.Extension.IsAdvancedTileAvailable is false; their VP are 25 + 2 (2 VP for their
// one mine: the tile's own effect): the 25 VP are a threshold and nothing was spent
[Fact][Trait("Rule", "LF-BOARD-05")] public void With24VpItIsRefused()
// ReadyForATile(g, Terrans, "3-16", 24): refused cleanly ("at least 25 VP"), the tile still lies on the extension; a standard
// tile of the research board is then accepted
[Fact][Trait("Rule", "LF-BOARD-06")] public void OnTheShuttlesSideThreeExploredSpaceshipsAreNeeded()
// EditGame sets Extension.Side to ExtensionSide.Shuttles (no game of 2 players is created with it: an arranged state).
// ReadyForATile(g, Terrans, "3-16", 40) with their shuttles on the Twilight and the Eclipse: refused cleanly ("3 different
// spaceships"); with a shuttle on the T F Mars too: accepted. A second game on that side with 3 shuttles and 10 VP: accepted
[Fact][Trait("Rule", "LF-BOARD-07")] public void ItFlipsAFederationTokenAndCoversAStandardTile()
// ReadyForATile(g, Terrans, "3-16", 25) and the tile taken: their federation token is gray side up, TechSteps.Covered is
// covered, the pending decision is the free research step with no restriction, and ResearchTechnologyAction for
// Navigation raises it by 1 at no knowledge cost. Two more games. With the token gray side up before the choice:
// g.Refuses(Race.Terrans, TechSteps.Advanced(Boards.LostFleetExtensionTile), "no matching element"), and Clean is NOT
// asserted, exactly as TILE-ADV-03 does (the base engine throws there; this slice does not change it). With no standard
// tile (StandardTechnologyTiles cleared): refused cleanly with "do not have tile", as TILE-ADV-04
[Fact][Trait("Rule", "LF-BOARD-08")] public void OnceTakenItIsGone()
// the Terrans take it, advance in an area and end their turn (PassTurnAction); then
// ReadyForATile(g, Xenos, "1-8", 25): their choice of the same tile is refused cleanly ("not available")
[Fact][Trait("Rule", "LF-BOARD-09")] public void TheSixTilesOfTheResearchBoardStillNeedTheirLevel()
// ReadyForATile(g, Terrans, "3-16", 25): the tile above the Terraforming area (read from the board) is refused ("level"); in a
// second game with their Terraforming steps set to 4 and their VP set to 0 it is accepted: VP play no part for the six
[Fact][Trait("Kind", "Other")] public void ATileThatLiesNowhereIsRefused()
// each a clean refusal with "not available", the game unchanged: a Lost Fleet game whose Extension is null (EditGame, as
// a game stored before this part) asked for Boards.LostFleetExtensionTile with 25 VP; any game asked for
// (AdvancedTechnologyTileType)99; a base game (TechSteps.Start(), a tech tile gained by its Q.I.C. action with 4 Q.I.C.
// given, as TechSteps.ReadyForAdvancedTile does it) asked for an advanced tile that lies above none of its areas
[Fact][Trait("Kind", "Other")] public void ATileOfferedByAResearchAreaIsNeverTheExtensions()
// EditGame puts the extension's tile above the Terraforming area too (TechSteps.PutOnBoard): with 25 VP and level 0 the
// choice is refused ("level"), and LostFleetRules.ExtensionHolding answers null; with the area's tile taken
// (IsAdvancedTileAvailable false) ExtensionHolding answers the extension and the choice is accepted
```

- [ ] **Step 3:** Run `dotnet test ./Backend/Test/Rules.Test/ --filter "FullyQualifiedName~ExtensionTileTests"`: FAIL (compile error). `TheSixTilesOfTheResearchBoardStillNeedTheirLevel` is a guard of behaviour this task must leave alone: it would pass before the change, and this failure proves nothing about it.
- [ ] **Step 4:** Implement.
- [ ] **Step 5:** Run `dotnet test ./Backend/Test/Rules.Test/ --filter "Status!=KnownBug"`, `dotnet test ./Backend/Test/Engine.Test/ --filter "Category!=LocalSupabase"`, `dotnet test ./Backend/Test/Server.Test/`: all PASS. The base tests `TILE-ADV-01` to `TILE-ADV-09` are not edited.
- [ ] **Step 6: Commit**

```bash
git add Backend
git commit -m "feat(engine): the advanced tech tile of the scoring board extension" -m "It is taken like any advanced tile, with the extension's condition in the place of the research level: at least 25 VP, or 3 explored spaceships on the other side." -m "<co-author line>"
```

---

### Task 3: The income of the adjusted Economy tile

**Commit rule:** commit on `feat/lost-fleet-extension-economy` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

Follow the `api-contract` skill: both sides of the contract in this task's commit. (The stored incomes gain a kind, `PointsIncome`, in `Income`'s `[JsonDerivedType]` list; the website does not read the stored incomes, and the view's income is Task 4's.)

**Files:**
- Modify: `Backend/Libraries/Engine/Logic/Utils/IncomeUtils.cs`, `Backend/Libraries/Engine/Logic/Entities/Effects/IncomeVariationEffect.cs`, `Backend/Libraries/Engine/Model/Players/Income.cs`, `Backend/Libraries/Engine/Enums/IncomeType.cs`, `Backend/Libraries/Engine/Logic/GameManager.cs` (the income phase of `PerformUpkeep`)
- Modify: `Backend/Test/Rules.Test/CHECKLIST.md`; Create: `Backend/Test/Rules.Test/LostFleet/EconomyTileTests.cs`

**Interfaces:**
- Consumes: `LostFleetState.EconomyTile`, `RuleGame.StartLostFleet(Action<DictatedSetup>, ...)` of Task 1; `RuleSteps.IncomeOfNextRound`, `IncomeGained`.
- Produces:

```csharp
// Model/Players/Income.cs — [JsonDerivedType(typeof(PointsIncome), nameof(PointsIncome))] appended to Income's list
/// <summary>Victory points of each income phase: the VP side of the adjusted Economy tile (LF p.6). No base game holds one.</summary>
public class PointsIncome : Income
{
	public override IncomeType Type => IncomeType.Points;     // IncomeType gains Points, appended (value 3)
	public int Points { get; set; }
	public override Income Clone();
}

// IncomeUtils: the tile's side is one more argument, null for a board without the tile
public static List<Income> UpdateIncomeFrom(IncomeSource source, PlayerInGame player, EconomyTileSide? economyTile);
```

  - `IncomeVariationEffect.ApplyTo` passes `game.BoardState.LostFleet?.EconomyTile` (its only caller).
  - The Economy income (`FromEconomyTrack`), every entry with the source `EconomyTrack` as today: with no tile, today's values at every level. With a tile, levels 3 and 4 are the table of "The rules of this part": power side, level 3 a `ResourceIncome` of 1 ore and 2 credits and a `PowerIncome` of 3, level 4 2 ore and 2 credits and a `PowerIncome` of 2; VP side, level 3 1 ore and 3 credits and a `PointsIncome` of 1, level 4 2 ore and 4 credits and a `PointsIncome` of 1, and no `PowerIncome`. Levels 0, 1, 2 and 5 never read the tile.
  - The income phase: after the player's resources, the sum of their `PointsIncome`, when above 0, is gained with `ApplyIncome(game, new PointsGain(points, "Income") { PlayerId = p.Id })`: before the power incomes and whether or not their order must be decided. Nothing else of the phase changes; the Automa still takes no income.
  - `ResearchUtils.ApplyStep` is not touched: the 3 power of reaching level 3 and level 5's gains are the board's (the author's call 4).

- [ ] **Step 1: Add the checklist rows:**

```markdown
| LF-BOARD-10 | Economy tile, power side: level 3 earns 1 ore and 2 credits and charges 3 power in each income phase; level 4 earns 2 ore and 2 credits and charges 2 power | LF p.6; LF art Boards/Overlays/EconomyPower.webp | tested |
| LF-BOARD-11 | Economy tile, VP side: level 3 earns 1 ore, 3 credits and 1 VP in each income phase; level 4 earns 2 ore, 4 credits and 1 VP | LF p.6; LF art Boards/Overlays/EconomyVP.webp | tested |
| LF-BOARD-12 | The tile covers the income of levels 3 and 4 only: levels 1, 2 and 5 of the Economy area and the 3 power charged on reaching level 3 are as the board prints them | LF p.6; RB p.22 | tested |
```

- [ ] **Step 2: Write the failing tests** (`EconomyTileTests.cs`; the class summary explains the measure. `Game(side)` is `RuleGame.StartLostFleet(s => { s.EconomyTile = side; s.RoundBoosters = Enum.GetValues<RoundBoosterType>().Take(5).ToArray(); s.RoundScoringTiles = new[] { RoundScoringTileType.PointsPerMine2, RoundScoringTileType.PointsPerTradingStation3, RoundScoringTileType.PointsPerTradingStation4, RoundScoringTileType.PointsPerGaiaPlanet3, RoundScoringTileType.PointsPerGaiaPlanet4, RoundScoringTileType.PointsPerBigBuilding5 }; }, Race.Terrans, Race.Xenos).SkipSetupWithDefaults()`: the boosters are named so that two games pass alike, the round tiles so that no research step scores. `AtLevel(g, level)` sets the Terrans' Economy steps with `Edit` and has the engine recompute that income, as `RuleGame.PlaceBuilding` does for buildings: `new IncomeVariationEffect(IncomeSource.EconomyTrack) { PlayerId = <the Terrans' id> }.ApplyTo(game)` inside `EditGame`. `AddedByLevel(side, level)` plays two such games, one with `AtLevel(g, level)` and one left at level 0, each through `RuleSteps.IncomeOfNextRound(g, Race.Terrans, RoundBoosterType.TerraformActionGainCredits)` (a booster nobody holds after the default setup, with no VP on passing); it returns the difference of the two `IncomeGained` and the difference of the Terrans' VP after the income):

```csharp
[Theory][Trait("Rule", "LF-BOARD-10")]
[InlineData(3, 1, 2, 3)][InlineData(4, 2, 2, 2)]
public void ThePowerSide(int level, int ore, int credits, int power)
// AddedByLevel(EconomyTileSide.Power, level): new IncomeGained(ore, credits, 0, 0, power), and 0 VP
[Theory][Trait("Rule", "LF-BOARD-11")]
[InlineData(3, 1, 3)][InlineData(4, 2, 4)]
public void TheVpSide(int level, int ore, int credits)
// AddedByLevel(EconomyTileSide.VictoryPoints, level): new IncomeGained(ore, credits, 0, 0, 0), and 1 VP
[Theory][Trait("Rule", "LF-BOARD-12")]
[InlineData(EconomyTileSide.Power)][InlineData(EconomyTileSide.VictoryPoints)]
public void TheOtherLevelsEarnWhatTheBoardPrints(EconomyTileSide side)
// level 1: IncomeGained(0, 2, 0, 0, 1); level 2: IncomeGained(1, 2, 0, 0, 2); level 5: IncomeGained(0, 0, 0, 0, 0);
// 0 VP each (RB p.22)
[Fact][Trait("Rule", "LF-BOARD-12")] public void ReachingLevelThreeStillChargesThreePower()
// Game(VictoryPoints), the Terrans at level 2 (AtLevel), 4 knowledge given, their power set to 12, 0, 0: the played
// ResearchTechnologyAction for Economy leaves it at 9, 3, 0 (RB p.22: 3 power on reaching level 3 of any area)
[Fact][Trait("Kind", "Other")] public void APlayedStepEarnsTheTilesIncome()
// two games of Game(VictoryPoints), the Terrans at level 2 in both (AtLevel); in the first they play the step to level 3
// (4 knowledge given) and end the turn. IncomeOfNextRound of the first less the second: IncomeGained(0, 1, 0, 0, -2)
// (level 3 of the VP side against level 2 of the board: 1 credit more, 2 power less), and 1 VP more
[Fact][Trait("Kind", "Other")] public void TheVpArriveOnceAlsoWhenThePowerIncomesAreSorted()
// AddedByLevel's two games on the VP side at level 3, the Terrans with a planetary institute in both (PlaceBuilding on
// 3-16: 4 power and 1 power token of income, whose order they must decide): the next round's income phase asks for the
// order (SkipToRound answers it) and the VP difference is exactly 1
[Fact][Trait("Kind", "Other")] public void WithoutATileTheBoardsIncomeHolds()
// Game(Power) with LostFleet.EconomyTile set to null by EditGame before AtLevel (a game stored before this part):
// level 3 adds IncomeGained(1, 3, 0, 0, 3) and level 4 IncomeGained(2, 4, 0, 0, 4), 0 VP. And a base game
// (RuleGame.Start(Terrans, Taklons).SkipSetupWithDefaults(), RuleSteps.ResearchTo Economy 0 to 4): its stored document
// (GameDocumentSerializer.ToJson) holds no "PointsIncome"
[Fact][Trait("Kind", "Other")] public void TheVpIncomeIsStoredAndCopied()
// Game(VictoryPoints) at level 3: the game read back from GameDocumentSerializer.ToJson holds the Terrans' PointsIncome
// of 1 with the source EconomyTrack, and PlayerState.Clone() copies it as another object
```

- [ ] **Step 3:** Run `dotnet test ./Backend/Test/Rules.Test/ --filter "FullyQualifiedName~EconomyTileTests"`: FAIL (compile error). `TheOtherLevelsEarnWhatTheBoardPrints` and `ReachingLevelThreeStillChargesThreePower` are guards of behaviour this task must leave alone: they would pass before the change, and this failure proves nothing about them.
- [ ] **Step 4:** Implement.
- [ ] **Step 5:** Run `dotnet test ./Backend/Test/Rules.Test/ --filter "Status!=KnownBug"`, `dotnet test ./Backend/Test/Engine.Test/ --filter "Category!=LocalSupabase"` (the stored-format tests meet the new `Income` subclass), `dotnet test ./Backend/Test/Server.Test/`: all PASS. The base tests `RESEARCH-26` to `RESEARCH-30` are not edited. A Lost Fleet rule test of an earlier slice that fails because its player now stands at level 3 or 4 of Economy with the power side is not "fixed" by changing its expected income: stop and report it with the test's name.
- [ ] **Step 6: Commit**

```bash
git add Backend
git commit -m "feat(engine): the income of the adjusted Economy tile" -m "Levels 3 and 4 of the Economy area earn what the tile's side shows: less credits and power on one side, a victory point in place of the power on the other." -m "<co-author line>"
```

---

### Task 4: The server shows the two pieces and offers the extension's tile

**Commit rule:** commit on `feat/lost-fleet-extension-economy` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

Follow the `api-contract` skill: both sides of the contract in this task's commit.

**Files:**
- Create: `Backend/Libraries/ViewModels/Board/ScoringBoardExtensionViewModel.cs`; Modify: `Backend/Libraries/ViewModels/Board/BoardStateViewModel.cs`, `ResearchBoardViewModel.cs`, `Backend/Libraries/ViewModels/Players/IncomeViewModel.cs`
- Modify: `Backend/Server/Games/Views/BoardViews.cs`, `ResearchViews.cs`, `PlayerViews.cs` (`Income`), `ActivePlayerResolver.cs` (the `ChooseTechnologyTileDecision` case)
- Modify: `Frontend/Web/src/lib/dto/enums.ts`, `Frontend/Web/src/lib/dto/interfaces.ts`
- Create: `Backend/Test/Server.Test/ExtensionAndEconomyTileTests.cs`; Modify: `Backend/Test/Server.Test/DictatedSetupTests.cs`

**Interfaces:**
- Consumes: `LostFleetState.Extension` / `EconomyTile`, `LostFleetRules.ExtensionHolding` / `WhyNotTheExtensionsTile`, `PointsIncome`.
- Produces:

```csharp
// ViewModels/Board/ScoringBoardExtensionViewModel.cs
public class ScoringBoardExtensionViewModel
{
	public ExtensionSide Side { get; set; }
	/// <summary>The advanced tech tile on the extension; null once a player took it, and then left out.</summary>
	[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
	public AdvancedTechnologyTileType? AdvancedTile { get; set; }
}
// BoardStateViewModel
/// <summary>The scoring board extension; null in a base game and in a game set up before it, and then left out.</summary>
[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
public ScoringBoardExtensionViewModel Extension { get; set; }
// ResearchBoardViewModel
/// <summary>The side of the adjusted Economy tile; null without the tile, and then left out.</summary>
[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
public EconomyTileSide? EconomyTile { get; set; }
// IncomeViewModel
/// <summary>The VP of each income phase (the Economy tile's VP side); null when there are none, and then left out.</summary>
[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
public int? Points { get; set; }
```

```ts
// enums.ts, appended after Spaceship, in the engine's order
export enum ExtensionSide { VictoryPoints, Shuttles }
export enum EconomyTileSide { Power, VictoryPoints }
// interfaces.ts
export interface ScoringBoardExtensionDto {
	side: ExtensionSide;
	/** The advanced tech tile on the extension: absent once a player took it. */
	advancedTile?: AdvancedTechnologyTileType;
}
// BoardStateDto
/** The scoring board extension: only in a Lost Fleet game set up with it. */
extension?: ScoringBoardExtensionDto;
// ResearchBoardDto
/** The side of the adjusted Economy tile: only in a Lost Fleet game set up with it. */
economyTile?: EconomyTileSide;
// IncomeDto
/** The VP of each income phase (the Economy tile's VP side): absent when there are none. */
points?: number;
```

  - `IncomeViewModel.Points` is the sum of the `PointsIncome` of the incomes the view already counts (the round booster's hidden until the pass, as today), null when 0.
  - The choice of a tech tile: when the player has a federation token green side up and an uncovered standard tile (the existing two checks), `ClickableAdvancedTiles` is today's list followed by the extension's tile when `ExtensionHolding` answers for it and `WhyNotTheExtensionsTile` is null. Nothing else of the decision changes.

- [ ] **Step 1: Write the failing tests** (`ExtensionAndEconomyTileTests.cs`; the 2-player game is made as `ExploreSpaceshipTests` makes its game, from `scripts/fixtures/setups/lost-fleet-2p.json`, which now names the power side (`0`) and the extension's tile `3`; positions are arranged in storage as that class arranges them, a pending tile choice as slice 4d's `ShipPiecesTests` arranges one):

```csharp
[Fact] public async Task TheBoardShowsTheExtensionAndTheEconomyTile()
// boardState.extension is {side 0, advancedTile 3}; boardState.researchBoard.economyTile is 0. With the extension's
// IsAdvancedTileAvailable set to false in storage its "advancedTile" key is gone and "side" stays
[Fact] public async Task TheExtensionsTileIsOfferedWith25VpAndAcceptedWhenPosted()
// the active player with 25 VP, the standard tile Immediate7Points, a federation token green side up, every research
// level below 4 and a pending ChooseTechnologyTileDecision: the decision's clickableAdvancedTiles is [3]; posted
// {Type: ChooseTechnologyTile, TileId: 3, Advanced: true, CoveredTileId: <Immediate7Points>} is handled; the view then
// has no "advancedTile" under boardState.extension, the player's technologyTiles show that tile coveredByAdvancedTile 3,
// and a research step is offered. With 24 VP: clickableAdvancedTiles is empty and the same post is refused with
// "at least 25 VP" (asserted as ExploreSpaceshipTests asserts a refused post). With 25 VP and the token gray side up,
// and with 25 VP and no standard tile: clickableAdvancedTiles is empty
[Fact] public async Task TheVpOfTheEconomyTileAreInTheIncome()
// LostFleet.EconomyTile set to VictoryPoints, the active player's Economy steps to 2 and their knowledge to 4, in
// storage: their income has no "points" key; the research step for Economy posted as the page posts it
// (research-technology.workflow.ts) is handled, and their income then holds points 1
[Fact] public async Task NothingNewWithoutThePieces()
// the views of a recorded base game (opening-2p), of the recording opening-solo-lost-fleet and of this class's game with
// LostFleet.Extension and EconomyTile set to null in storage: no "extension" key under boardState, no "economyTile" key
// under researchBoard, no "points" key under any player's income; and in this class's game so arranged a pending tile
// choice of a player with 25 VP, a green token and a standard tile offers no advanced tile
```

  In `Server.Test/DictatedSetupTests.cs` two more cases beside `InDevelopment_AnIllegalSetupIsA400WithItsReason` (or facts, as that file is built): the 2-player fixture's command with `"extraAdvancedTile":99` answers 400 with "is not one of the game's advanced tech tiles"; a base game's command with `"setup":{"economyTile":0}` answers 400 with "needs a Lost Fleet game".

- [ ] **Step 2:** Run `dotnet test ./Backend/Test/Server.Test/ --filter "FullyQualifiedName~ExtensionAndEconomyTileTests"`: FAIL. **Step 3:** implement. **Step 4:** run `dotnet test ./Backend/Test/Server.Test/` and `cd Frontend/Web && pnpm check`: all PASS (every recording: their boards hold neither piece, so no view of theirs changes), 0 errors. Read the two enums and the four members of `interfaces.ts` back against the C# side and say in the report that you did.
- [ ] **Step 5: Commit**

```bash
git add Backend Frontend/Web/src/lib/dto
git commit -m "feat: the scoring board extension and the Economy tile are shown, the extension's tile offered" -m "The board's view holds the extension with its tile and the Economy tile's side, the income its VP; a tile choice offers the extension's tile to a player who meets its condition." -m "<co-author line>"
```

---

### Task 5: The website draws the extension and the Economy tile

**Commit rule:** commit on `feat/lost-fleet-extension-economy` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

**Shared machine:** the local database is shared with the owner's other checkout, whose apps may be running on ports 5080 and 3000: never reset the database, never stop the stack, never kill a process you did not start; this checkout's apps run on 5090 (API) and 3010 (website), and the robot takes `WALK_API_URL=http://localhost:5090 WALK_APP_URL=http://localhost:3010`.

**Files:**
- Create: `Frontend/Web/src/lib/game-page/game-board/research-board/EconomyTile.svelte`, `Frontend/Web/src/lib/game-page/game-board/scoring-board/ScoringBoardExtension.svelte`
- Modify: `Frontend/Web/src/lib/game-page/game-board/research-board/ResearchBoard.svelte`, `Frontend/Web/src/lib/game-page/game-board/scoring-board/ScoringBoard.svelte`, `Frontend/Web/src/lib/game-page/desktop/DesktopView.svelte`, `Frontend/Web/src/lib/game-page/mobile/MobileView.svelte`, `Frontend/Web/src/lib/game-page/game-board/players/InitializedPlayerBox.svelte`
- Modify: `Frontend/Web/src/lib/game-page/workflows/rounds-phase/choose-technology-tile.workflow.ts`, `Frontend/Web/src/lib/game-page/workflows/utils.ts`

**Interfaces:**
- Consumes: `BoardStateDto.extension`, `ResearchBoardDto.economyTile`, `IncomeDto.points`; the existing `AdvancedTechnologyTile.svelte` (clickable and selected through `InteractiveElementType.AdvancedTile` and the tile's number: nothing changes in it) and `animKey.advancedStack(type)`.
- Produces (the robot of Task 6 relies on the `data-` attributes named here):
  - `EconomyTile.svelte` (`{ side: EconomyTileSide }`): root element with `data-economy-tile="{the side's number}"`; the picture `Boards/Overlays/EconomyPower.webp` or `EconomyVP.webp` (212 x 349) filling its box; the title `"Economy tile: level 3 earns 1 ore, 2 credits and 3 power; level 4 earns 2 ore, 2 credits and 2 power"` or `"Economy tile: level 3 earns 1 ore, 3 credits and 1 VP; level 4 earns 2 ore, 4 credits and 1 VP"`. Nothing in it is clickable, and it takes no pointer events (the research area under it stays clickable).
  - `ResearchBoard.svelte`, with `board.economyTile` there: the tile inside `.research-board`, placed before `.tracks` in the markup so that the players' markers are drawn over it, over the income symbols of levels 3 and 4 of the Economy area (the fifth). Starting box, in percentages of the board, to be corrected in Step 3: left 71.4, top 16.3, width 9.9, height 15.2. Without the member: exactly the markup slice 4c left.
  - `ScoringBoardExtension.svelte` (`{ extension: ScoringBoardExtensionDto }`): root element with `data-scoring-extension` and `data-side="{the side's number}"`; the picture `Boards/Overlays/ScoringBoardExtension.webp` (609 x 214; it shows the shuttles side); on the side `VictoryPoints` the strip `Boards/Overlays/AdvancedTileVP.webp` (316 x 85) over the picture's strip of three shuttles (start from left 37.4%, top 15.4%, width 25.3% of the picture); with `extension.advancedTile` there, the `AdvancedTechnologyTile` of that type on the grey panel (start from left 38%, top 38.5%, width 24%), inside an element with `data-extension-tile="{the tile's number}"` that is an animation target with `animKey.advancedStack(type)`, so that a taken tile flies from here when the Scoring Board is the view shown; once taken the panel is empty. The title: `"The advanced tile here needs at least 25 VP instead of level 4 or 5 of an area"` or `"The advanced tile here needs a shuttle on 3 different spaceships instead of level 4 or 5 of an area"`.
  - `ScoringBoard.svelte` gets the optional prop `extension` (passed by `DesktopView.svelte` and `MobileView.svelte` from `game.boardState.extension`) and draws `ScoringBoardExtension` under `ScoringTrack` in the same column, centred, at 60% of the track's width. The map view's small scoring track (`MainView.svelte`) is not changed (the author's call 9).
  - `InitializedPlayerBox.svelte`: in the row of the incomes, one more indicator shown only when `playerState.income.points` is there: the hand icon and the text `{points} VP`, the element carrying `data-income-points`.
  - `ChooseTechnologyTileWorkflow`: when the extension's tile (passed in by `fromDecision`, which has the game: `game.boardState.extension?.advancedTile`) is among its clickable advanced tiles, the first message says so. With slice 4d's ship tiles the four texts are: `Select technology tile`; `Select technology tile (the Ships view has more)` (4d's, a ship's tile on offer); `Select technology tile (the Scoring Board has one more)` (the extension's tile on offer); `Select technology tile (the Ships view and the Scoring Board have more)` (both). The click on the extension's tile is the existing `elementSelected` path of an advanced tile: nothing else changes in the workflow.
  - Nothing is judged on the page: what is clickable comes from the server, and the engine answers a wrong click.

- [ ] **Step 1:** Implement. **Step 2:** `cd Frontend/Web && pnpm check && pnpm build`: 0 errors.
- [ ] **Step 3: Set the percentages on a test page** in the scratch folder: the research board's picture with each side of the tile over the Economy area, and the extension's picture with the 25 VP strip and an advanced tile on its panel; screenshot, read, correct until the tile covers the two income fields of levels 3 and 4 and nothing of levels 2 and 5, the strip covers the three shuttles, and the advanced tile lies inside the grey panel.
- [ ] **Step 4: Look at the real page once.** This checkout's apps on ports 5090 and 3010 (the `local-dev` skill), the two port variables in front of each command. (a) A solo Lost Fleet game (`WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-planets.json WALK_AUTOMA_FACTION=11 WALK_START_HEXES=1-7,3-16 STEPS=4 timeout 15m node scripts/walk/solo.mjs`): its Research Board tab shows the VP side over levels 3 and 4 of Economy with the colonization overlay and the Automa's tiles untouched; its Scoring Board tab shows the extension under the scoring track with the 25 strip and the tile "2 VP per mine", not clickable. (b) A 2-player Lost Fleet game (`WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-2p.json timeout 15m node scripts/walk/walk.mjs`): the power side. (c) A base game: neither piece, the research board and the Scoring Board as ever. (d) The solo game's map view: the research board's minimap holds the tile inside the board. (e) The solo game on a phone-sized viewport (390 x 844): the extension under the scoring track in the Scoring Board section. Save `.walk/boards-research-solo.png`, `boards-scoring-solo.png`, `boards-research-2p.png`, `boards-base.png`, `boards-mobile.png` and read them. The player's box with the VP of the income and the click that takes the extension's tile are not reached by a short game: say in the report that they were not seen on the page (Task 6's whole game may reach them). Stop what you started.
- [ ] **Step 5: Commit** (`git add Frontend/Web/src`; message `"feat(web): the scoring board extension and the adjusted Economy tile"` with the co-author line). If the apps cannot be started: commit Steps 1 to 3 and report that the look is owed.

---

### Task 6: The robot checks the two pieces, and the recordings

**Commit rule:** commit on `feat/lost-fleet-extension-economy` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

**Shared machine:** the local database is shared with the owner's other checkout, whose apps may be running on ports 5080 and 3000: never reset the database, never stop the stack, never kill a process you did not start; this checkout's apps run on 5090 (API) and 3010 (website), and the robot takes `WALK_API_URL=http://localhost:5090 WALK_APP_URL=http://localhost:3010`.

**Files:** `scripts/walk/solo.mjs`, `scripts/walk/03-create.mjs`, `.claude/skills/local-dev/SKILL.md`; under `Backend/Test/Server.Test`: the recordings `opening-2p-lost-fleet`, `solo-explore-lost-fleet`, `solo-ship-action-lost-fleet`, `solo-automa-ships-lost-fleet` and `solo-ship-tile-lost-fleet` replaced and `solo-economy-power-lost-fleet` added, each with its snapshot folders; Create: `scripts/fixtures/setups/lost-fleet-solo-power.json`. The spec asks each slice to record at least one expansion game and add it: the five replaced recordings, which now carry the extension and the Economy tile in every view, are read as meeting that rule, and one new recording is added besides, so that a solo game on the tile's power side is replayed too.

**Interfaces — produces:**
- Both scripts, right after a Lost Fleet game is created (beside the checks of slices 4c and 4d): the game read back has `boardState.extension` with `side` 0 and an `advancedTile` that none of `boardState.researchBoard.tracks[].advancedTileType` holds, and `boardState.researchBoard.economyTile` 0 or 1; with a setup that names `economyTile` or `extraAdvancedTile`, those values; a base game has neither key. Otherwise the script throws, as its other creation checks do.
- Both scripts, on the page (`03-create.mjs` after its page checks, `solo.mjs` once when the rounds begin, beside the research board check of 4c): in a Lost Fleet game the tab "Research Board" holds exactly one `[data-economy-tile="<the API's side>"]`, and the tab "Scoring Board" exactly one `[data-scoring-extension]` with one `[data-extension-tile="<the API's tile>"]` inside; in a base game none of the three exists. A miss is an ERROR line. Then back to "Map".
- `solo.mjs`: `WALK_STARTING_VPS=<n>` is the `startingVPs` of a game created with `WALK_SETUP` (10 without it; set without `WALK_SETUP` the script exits 2 with a line saying so).
- The value `extension` of `WALK_PREFER` (added to `PREFERENCES`): asked for a tech tile (the status bar holds "Select technology tile"), the robot opens the tab "Scoring Board"; when the layer inside `[data-extension-tile]` is clickable it clicks it, clicks the first clickable standard tile of its own that the page then asks for, confirms, and makes the research step with its usual choice; when it is not clickable it chooses as without this value (a ship's tile first when `ship-pieces` is set).
- `solo.mjs`, at the end, in a Lost Fleet game: `walk:solo: boards: economy tile <power|vp>, Economy level <n>, income <v> VP, extension tile <there|taken>` (from the API: `researchBoard.economyTile`, the player's `researchAdvancements.economy` and `income.points`, 0 without the key, and whether `boardState.extension` still has its `advancedTile`).
- `local-dev` ("Recordings and the walk") documents the two checks, the variable, the value and the printed line; and, next to `WALK_SETUP`, the setup keys `economyTile` (0 the power side, 1 the VP side) and `extraAdvancedTile` (an `AdvancedTechnologyTileType` number, none of `advancedTiles` when that is named too), both for a Lost Fleet game only; that `lost-fleet-2p.json` names the power side, `lost-fleet-solo-planets.json` the VP side, both the tile 3; and the new fixture and the commands of games B and H below with the recordings that came from them.
- `scripts/fixtures/setups/lost-fleet-solo-power.json`: the content of `lost-fleet-solo-planets.json` with `"economyTile":0` in place of `1`, nothing else changed (the same faction, map, ship pieces, Automa ship and extension tile).

- [ ] **Step 1:** Change the two scripts and the skill text.
- [ ] **Step 2:** This checkout's apps on ports 5090 and 3010. Run, one at a time, each as the Global Constraints say (a background task, its limit in the command) and with `WALK_API_URL=http://localhost:5090 WALK_APP_URL=http://localhost:3010` in front:

```bash
WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-2p.json timeout 15m node scripts/walk/walk.mjs   # game B, on the power side: its 12 steps of the opening must pass (two of its live checks fail on main too)
WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-planets.json WALK_AUTOMA_FACTION=11 WALK_START_HEXES=1-7,3-16 WALK_PREFER=ships WALK_EXPECT_SHUTTLE=1 STEPS=8 timeout 15m node scripts/walk/solo.mjs   # game D
WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-planets.json WALK_AUTOMA_FACTION=11 WALK_START_HEXES=1-7,3-16 WALK_PREFER=ships,ship-actions WALK_SHIP_SPACES=2-3,1-2,3-3 WALK_EXPECT_SHUTTLE=1 WALK_EXPECT_SHIP_ACTION=1 WALK_EXPECT_SHIP_FOLLOW_UP=1 STEPS=14 timeout 15m node scripts/walk/solo.mjs   # game E
WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-planets.json WALK_AUTOMA_FACTION=14 WALK_START_HEXES=1-7,3-16 WALK_EXPECT_AUTOMA_EXPLORED=2 STEPS=18 timeout 15m node scripts/walk/solo.mjs   # game F
WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-planets.json WALK_AUTOMA_FACTION=11 WALK_START_HEXES=1-7,3-16 WALK_PREFER=ships,ship-pieces WALK_SHIP_TILE=10 WALK_EXPECT_SHUTTLE=1 WALK_EXPECT_SHIP_TILE=1 WALK_EXPECT_GIVEN_MINE=1 STEPS=14 timeout 15m node scripts/walk/solo.mjs   # game G
WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-power.json WALK_AUTOMA_FACTION=11 WALK_START_HEXES=1-7,3-16 STEPS=8 timeout 15m node scripts/walk/solo.mjs   # game H: a solo game on the power side; its boards line must read "economy tile power"
WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-planets.json WALK_AUTOMA_FACTION=11 WALK_START_HEXES=1-7,3-16 WALK_STARTING_VPS=25 WALK_FULL=1 WALK_PREFER=ships,ship-actions,ship-pieces,extension timeout 45m node scripts/walk/solo.mjs   # a whole game: must print walk:solo: ENDED; report its count lines
```

  Games D, E, F and G are the commands slices 4c and 4d recorded them with (if the `local-dev` text names other variables for them, use those; games F and G depend on the Automa's deck and on the order of the robot's moves: run them as those slices say, three runs each at the most). Game B was recorded by the form until now, with pieces drawn at random; here it is created with the 2-player fixture, so that a recorded 2-player game shows the power side (the solo fixture of D to G names the VP side). If its opening does not pass when created that way, run it as before (`WALK_EXPANSION=lost-fleet timeout 15m node scripts/walk/walk.mjs`), record that game, and report "the power side in a recorded 2-player game" as owed with the header's (b). Game H is new: the plain solo walk on the fixture of the power side. The whole game starts the person at 25 VP so that the extension's condition can hold when a tech tile is gained with a federation token in hand; it is **not** recorded. Its `boards` line is reported: `extension tile taken` is the only proof on the page of that click in this part, and `income <v> VP` above 0 the only one of the VP in the player's box; when its line shows neither, run one more whole game (two in all, never more); when neither shows after that, report both as owed to the robot's full games of slice 9.

  | Game | Recording | |
  |---|---|---|
  | B | `opening-2p-lost-fleet` | replaced |
  | D | `solo-explore-lost-fleet` | replaced |
  | E | `solo-ship-action-lost-fleet` | replaced |
  | F | `solo-automa-ships-lost-fleet` | replaced |
  | G | `solo-ship-tile-lost-fleet` | replaced |
  | H | `solo-economy-power-lost-fleet` | new |

  The five replaced ones still pass before this step (their boards hold neither piece); they are replaced so that every recorded game with ships is one the present rules set up, with the extension and the Economy tile in every view.
- [ ] **Step 3:** Replace the five recordings and add the sixth, by the table: for each replaced one, delete the old `Recordings/<name>.jsonl.gz` and the snapshot folders of that name (`GameListsTests` keeps one folder per recording and line: an old folder left behind fails the unused-snapshot check), then, for all six, `pnpm recording:add <game id> <name>` and `UPDATE_SNAPSHOTS=1 dotnet test ./Backend/Test/Server.Test/ --filter "FullyQualifiedName~GameListsTests"`. `git status --short Backend/Test/Server.Test` lists only files of these six names; `dotnet test ./Backend/Test/Server.Test/`: every case passes.
- [ ] **Step 4:** Stop what you started; ports 5090 and 3010 free. **Step 5: Commit** (`git add scripts .claude/skills/local-dev/SKILL.md Backend/Test/Server.Test`; message `"test: the robot checks the extension and the Economy tile, and the Lost Fleet games are recorded again"` with the co-author line). If the apps cannot be started: commit Step 1 only (the scripts, the skill text and the new fixture) and report that the recordings are owed (the old ones still pass).

---

### Task 7: The checks CI runs

**Commit rule:** commit on `feat/lost-fleet-extension-economy` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); never pass `--no-gpg-sign` or `--no-verify`.

**Shared machine:** the local database is shared with the owner's other checkout, whose apps may be running on ports 5080 and 3000: never reset the database, never stop the stack, never kill a process you did not start; this checkout's apps run on 5090 (API) and 3010 (website), and the robot takes `WALK_API_URL=http://localhost:5090 WALK_APP_URL=http://localhost:3010`.

- [ ] **Step 1:** `pnpm rules:coverage`: it exits 1 as before this plan; compare its uncovered members with a run on an export of the start commit `42d12f1d` (`git archive` into a scratch folder). No member of `Logic/LostFleet/LostFleetRules.cs`, `Logic/Board/BoardRandomizer.cs`, `Commands/DictatedSetupValidator.cs`, `Logic/Utils/IncomeUtils.cs`, `Model/Players/Income.cs`, `Model/Board/LostFleetState.cs`, `Logic/Entities/Effects/IncomeVariationEffect.cs`, `AcquireTechnologyTileEffect.cs`, `Logic/ActionHandlers/Rounds/ChooseTechnologyTileActionHandler.cs` or of the income phase in `Logic/GameManager.cs` may be new in the list without a truthful row in `COVERAGE-EXCEPTIONS.md` (prefer a rule test; a row's reason names the arm and why no rule test reaches it). The rows that file already has for `IncomeUtils.cs` (`FromEconomyTrack`, `UpdateIncomeFrom`) are checked too: a row whose member is now fully covered is removed, and a note that cites a line number is brought up to date. When this step changed a file, commit before the next step:

```bash
git add Backend/Test/Rules.Test
git commit -m "test: the extension and the Economy tile are covered or listed with a true reason" -m "<co-author line>"
```

  With nothing to commit, say so in the report.
- [ ] **Step 2:** With a clean tree, run the `local-ci` skill on the sides the diff selects, with base `42d12f1d` (the commit the controller wrote in the header). It is the last thing run.
- [ ] **Step 3:** Report the `local-ci` table, the coverage comparison, what the robot ran and what it did not see on the page (the extension's tile taken, the VP in the player's box), every test of an earlier slice this plan changed, what is owed to slice 9 (the header's list), and the nine author's calls above as still open for the owner.
