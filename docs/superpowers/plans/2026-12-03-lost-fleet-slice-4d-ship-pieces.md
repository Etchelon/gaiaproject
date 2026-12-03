# The Lost Fleet, slice 4d: the spaceships' standard tech tiles and federation tokens — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A Lost Fleet game created from now on has, on each spaceship, what the rulebook puts there: a stack of one of the three new standard tech tiles (not on the Twilight) and one of the eight new federation tokens. A player with an Exploration Shuttle on a ship may take its tile whenever they gain a standard tech tile, and its token when they form a federation; the three tiles and the eight tokens do what their pictures and LF p.15 say. The server shows and offers them, the Ships view of the website draws and takes them, the robot takes a ship's tile, and the Lost Fleet games with ships are recorded again.

**Architecture:** The eleven pieces are new members of the two existing enums, in the catalog's set `LostFleetShips`, so no general draw ever sees them; the ships' state holds the stack and the token, dealt by `BoardRandomizer` (or dictated). Taking them goes through the two existing actions (`ChooseTechnologyTile`, `FormFederation`): their handlers look on the ships when the piece is not on the research board or in the supply. The three pieces that give a "Build a Mine" action mark the player with the mine they are owed; one small rule in `GameManager` turns that mark into the move the player is left with (build it, or end the turn without it) at the moment the action that gave it would otherwise be over, so every chain (tile, research step, mine; token, tile, step, mine) ends the same way and no handler sequences another.

**Tech Stack:** C# / .NET 11 (Engine, Server, xunit), SvelteKit 5 (`Frontend/Web`), Playwright scripts (`scripts/walk`).

**Spec:** `docs/superpowers/specs/2026-12-02-lost-fleet-expansion-design.md` — "The switch" (the table of sets: *Lost Fleet, ships only*), "The four ships" (State; Setup; "Standard tech tiles on ships"; "Federation tokens on ships"; Website), "Tiles and tokens" (its table and last paragraph), "A dictated setup, in development only", "Constraints", "Tests and the robot", the paragraph "Slice 4 is built in parts". Rulebook text: `.rulebook/lost-fleet.txt` (git-ignored; `pdftotext -layout ~/Downloads/GP_Exp_Rule_EN_V1_Web.pdf .rulebook/lost-fleet.txt` when missing): LF p.2 (Components), LF p.3 ("do not mix the new Standard Tech tiles"), LF p.6 "Lost Fleet Spaceships", LF p.10 "3) Action: Upgrade Existing Structures" and "4) Action: Form a Federation", LF p.11 (solo setup), LF p.13 (the "Gain a Tech Tile" and "Score a Federation Token Again" actions), LF p.15 "Appendix V: New Tech Tiles" and "Appendix VI: New Federation Tokens". Pictures: `Frontend/Web/static/assets/Resources/Boards/TechTiles/TEClf*.webp`, `Boards/Federations/FEDlf*.webp`, `Boards/Ships/*.webp`.

**Branch:** `feat/lost-fleet-ship-pieces`, cut from `feat/lost-fleet-automa-ships` (slice 4c) once that slice is finished. Start commit: `5738858` (no task creates or switches a branch). Its pull request will target `epic/implement-lost-fleet`, never `main`; nothing is pushed and no pull request is opened by this plan. The `dev-flow` skill still names `develop/upgrade`: that branch is retired, ignore those lines. The plan was reviewed (Gate 2) on 2026-12-03 and the findings are folded in.

**Owed to slice 9, to be said in the pull request:** the spec's robot target for these pieces (each of the 3 ship tech tiles and each of the 8 ship federation tokens taken once, over runs with dictated setups) is not met by this part. Here the robot must take one ship tile; a ship's federation token on the page is reported when a whole game reaches it, and otherwise owed with the rest to the robot's full games of slice 9.

**What slices 4b and 4c leave, which this plan builds on** (read the code, it is the authority; this plan was written while 4b was being built and before 4c started, against their plans): `ShipState { Id, Shuttles, UsedActions }` and `LostFleetRules` (`Ship`, `LowestFreeSpace`, and from 4c `Name(Spaceship)`: "Twilight", "Rebellion", "T F Mars", "Eclipse"); `ShipActionHandler` with the Rebellion's "gain a tech tile" (a `ChooseTechnologyTileDecision`) and the Twilight's "score a federation token again" (`FederationTokenUtils.RescoreOwnToken`); `PlayerState.PendingShipEffect`, cleared by `PlayerInGame.ClearTempEffects`; the forced-move idiom (`PassTurnToPlayerEffect(Player.Id, <moves>)`) and the turn check `GameManager.CheckTheTurnAllowsTheAction`; `ColonizationUtils.IsAFreeMine` / `RetiresAGaiaformer` / `OwesTheEclipsesMine`; the general rule for a mine that follows free terraforming steps, which slice 4b's final fix wave completes (the owner's ruling of 2026-12-03): while the player has `TempTerraformationSteps`, `ColonizePlanetActionHandler` refuses asteroids **and a Gaia planet**, and the offer of that mine leaves those hexes out. This plan relies on that rule and does not implement it; the resolver's switch for the moves a player is left with (`ActivePlayerResolver`), with 4b's branches; `ShipViewModel.UsedActions`, the Ships view with its action spaces (`Ship.svelte`, `ship-layouts.ts`); the robot's `WALK_PREFER` values `ships` and `ship-actions`; from 4c: no Q.I.C. action on a new Lost Fleet board, `DictatedSetup.AutomaShip` (fixture key `automaShip`), `RuleGame.StartLostFleetSolo(person, automa, automaShip)`, the `players` column of `DictatedSetupTests.IllegalSetups`, the recordings `opening-2p-lost-fleet`, `solo-explore-lost-fleet`, `solo-ship-action-lost-fleet` and `solo-automa-ships-lost-fleet`. Where the code differs from a name written here, follow the code and say so in the report.

## Global Constraints

- Enums are stored and sent as numbers and `Frontend/Web/src/lib/dto/enums.ts` mirrors them by order: new members are appended, never inserted. This plan appends 3 members to `StandardTechnologyTileType` (values 9, 10, 11) and 8 to `FederationTokenType` (after `Gleens = 42`: numbered 43 to 50 explicitly, on both sides).
- **Nothing new is written for a base game.** The one new member of a stored class the baseline knows (`PlayerState.OwedMine`) is nullable and carries `[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]`; it is copied in `Clone()`. `ShipState` is written for Lost Fleet games only: its two new members need no attribute and are copied in its `Clone()`. Every new view member is nullable with the same attribute; on the website it is optional (`?:`). `Backend/Test/Engine.Test/DataAccess/StoredMembers.baseline.txt` is never edited. The stored model holds no dictionary.
- A base game never sees a ship piece: not in a draw, on a board, in an offer or among what a handler accepts. The base rule tests, the base recordings and their snapshots stay green and are not edited. The test boards the suites build by listing an enum (`Rules.Test/Scenario/Boards.cs`, `Engine.Test/Logic/ActionHandlers/TestBoardProvider.cs`) are changed in Task 1 to ask the catalog, so the appended members do not enter them.
- **The board is the truth, not the catalog.** A Lost Fleet game stored before this part (every existing recording) has ships without a tile and without a token: nothing of this part is offered or accepted in it, nothing throws, and its views do not change. So every existing recording passes through every task; Task 7 then replaces those that have ships with games the present rules set up. The recordings `opening-solo-lost-fleet` and `solo-asteroid-lost-fleet` are never touched.
- A task that touches a view model, an enum the website reads or what the views offer follows the `api-contract` skill: both sides in that task's commit. No new action type and no new decision: the lists kept by hand for those are not touched.
- A move that is not allowed is refused the engine's usual way (handled false, a message), never by an exception. `InitializeImpl` of a handler runs before `Validate` and also when a rollback replays stored actions without validation: it must never throw for a game without ships, a ship without pieces, a piece that lies nowhere, or a player without a faction.
- `ActionEffectsApplier` applies effects by class in its own hand-written order: the new effect class is placed in it.
- **The local database is shared with the owner's other checkout, whose apps may be running on ports 5080 and 3000.** Never reset the database, never stop the stack, never kill a process this session did not start. This plan adds no migration. Robot runs use this checkout's apps on ports 5090 and 3010 (the `local-dev` skill, "Recordings and the walk").
- A task's own check is the narrow command its steps name. Nobody runs the `local-ci` skill before the last task.
- Every commit is made on `feat/lost-fleet-ship-pieces`; its message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below). Commits are signed by the repository's configuration: never pass `--no-gpg-sign`.
- Rule tests: one row of `Backend/Test/Rules.Test/CHECKLIST.md` per rule, in the table `### Ships`; new ids continue after its last row (LF-SHIP-37: slice 4b added LF-SHIP-32 in an extra task and 4c's rows are LF-SHIP-33 to 37, so this plan's rows are LF-SHIP-38 to 54; if the table ends later, shift them by the same amount and say so in the report). Expected values come from the rulebook (`LF p.N`) and the pictures (`LF art <path>`), never from the engine; tests in `Backend/Test/Rules.Test/LostFleet/` with `[Trait("Rule", id)]`; a test that is not a rule carries `[Trait("Kind", "Other")]`. Games come from `RuleGame.StartLostFleet(...)` (2 players: the Twilight on `I1-0`, the T F Mars on `I3-0`, the Eclipse on `I5-0`) and `RuleGame.StartLostFleetSolo(person, automa)` (the Rebellion in place of the Twilight; the person is `P1`), arranged with the scenario shortcuts; a shuttle is put on a ship with `EditGame` (each test class has its own small `WithShuttle`, as `ShipActionTests` has). Never call `BoardShape` on a Lost Fleet map. A hex a test needs "at distance N" or "of type T" is read from the board's drawing in `Boards.cs` and named in the test with a comment.
- Shell commands run from the repository root unless a step says otherwise. C# files use tabs. Comments say why, in plain English.

## The rules of this part (LF p.2, p.3, p.6, p.10, p.11, p.13, p.15; LF art Boards/TechTiles, Boards/Federations, Boards/Ships)

**Setup (LF p.6, p.11).** "Place the new Standard Tech tiles at random ... onto the corresponding 2 or 3 spots on the spaceships. If there are only 2 players, return the remaining Standard Tech tiles to the box." The Rebellion, the T F Mars and the Eclipse each have a place for a stack (the grey panel on the right of their pictures); the Twilight has none (its right side holds the four artifact places). There are "12 Standard Tech tiles; 4 each of" three kinds (LF p.2): a stack holds 4. "Take 4 of the new Federation tokens and distribute them on the 4 spaceships at random. If there are 2 players ... take 3": one token per ship, all different (the 8 are 8 different tokens). Solo: "Place a different new Standard Tech tile and a new Federation token on each of the 3 ships at random." The new tiles are never mixed with the base ones (LF p.3); the supply's tokens and the research board's tiles stay base pieces (the spec).

**Taking a ship's tile (LF p.10, p.13).** "If you have an Exploration Shuttle on a spaceship in the Lost Fleet, you can take the Standard Tech you find there when you upgrade a structure to a Research Lab or Academy. If you do, advance 1 level in a Research Area of your choosing." The Rebellion's "Gain a Tech Tile" action too: "If you have an Exploration Shuttle on a Lost Fleet ship, you can take the Standard Tech tile there." The spec: whenever a player takes a standard tech tile. The base rule that nobody owns two of a kind holds.

**Taking a ship's token (LF p.10).** "If you have an Exploration Shuttle on a Lost Fleet spaceship and there is still a Federation token there, you can gain that token when you form a Federation", "in addition to the Federation tokens in the general supply".

**The three tiles.** Values are the enum members this plan adds:

| Member (value) | Picture | Effect | Source |
|---|---|---|---|
| `Immediate1Ore3Knowledge` (9) | `TEClfOreKnw` | at once: 1 ore and 3 knowledge | LF art (the rulebook has no text for it) |
| `ImmediateMineWith2Steps` (10) | `TEClfTer` | "Immediately and only once receive a 'Build a Mine' action with up to 2 free terraforming steps and without paying the cost for that mine. You may spend additional ore to get a third terraforming step, and you may spend Q.I.C.s to increase the range" | LF p.15 |
| `PassiveRange1` (11) | `TEClfNav` | "Your basic range increases by 1 for the rest of the game, as long as the tile is not covered by an Advanced Tech tile" | LF p.15 |

**The eight tokens.** All eight have a green side, the 12 VP one included ("Unlike the 12-point Federation tokens in the base game, this token also has a green side", LF p.15):

| Member (value) | Picture | Effect | Source |
|---|---|---|---|
| `ShipCredits` (43) | `FEDlfCre` | 8 VP and 8 credits | LF art |
| `ShipKnowledge` (44) | `FEDlfKnw` | 4 VP and 4 knowledge | LF art |
| `ShipOresQic` (45) | `FEDlfOre` | 4 VP, 2 ore and 1 Q.I.C. | LF art |
| `ShipPowerTokens` (46) | `FEDlfPwt` | 7 VP and 2 new power tokens, placed in area III | LF art |
| `ShipPoints` (47) | `FEDlfVps` | 12 VP | LF p.15 |
| `ShipTechnologyTile` (48) | `FEDlfTec` | "Immediately and only once receive 1 Tech tile of your choice. The same rules apply as for the action 'Upgrade Existing Structures'" | LF p.15 |
| `ShipMineAnyRange` (49) | `FEDlfNav` | "a 'Build a Mine' action of limitless range and without paying the cost for that mine. You still use ore to pay for any terraforming steps. For Gaia planets, you must pay the required number of Q.I.C.s" | LF p.15 |
| `ShipMineWith3Steps` (50) | `FEDlfTer` | "a 'Build a Mine' action with up to 3 free terraforming steps and without having to pay the build cost for that mine. You may still spend Q.I.C.s to increase your range" | LF p.15 |

The picture values were compared with the ledger of the other implementation (`boardgamers/gaia-project`, `docs/lost-fleet/RULES_CLARIFICATIONS.md` G1 and G4b, read 2026-12-03): the eleven effects are the same. One reading differs, see call 5.

**Scoring a ship's token again (LF p.13).** With the Twilight's Q.I.C. action "you not only gain the victory points and resources again, but also all other immediate effects on that Federation token": the tech tile, or the mine, again.

**The Automa** takes no tech tile and no federation token (LF p.11-12 give it none): nothing of this part changes its play.

**Author's calls** (the rulebook is silent). **For the owner to confirm:**
1. The mine a tile or a token gives is the last thing of the action that gave it (after the tile's research step, and after the tech tile of the token `ShipTechnologyTile`), and it **may be given up**: the player builds it, or ends the turn without it and it is lost ("receive a 'Build a Mine' action": an action received can be left unused). So nobody is ever stuck with a mine they cannot build, and the tile or token can be taken for its own sake. Giving up is the turn's end (`PassTurn`), and `GameManager.GetGameAtAction` replays a `PassTurn` that follows the move it rolls back to: a rollback to the research step of such a tile therefore lands after the give-up, and to get the mine back the player rolls back to the move before (the tile's choice).
2. The mine of the tile (2 free steps) and of `ShipMineWith3Steps` cannot go on asteroids or on a Gaia planet: the owner's ruling of 2026-12-03 on mines that follow free terraforming steps, applied to these two through the engine's general rule (slice 4b), since their free steps are the same temporary steps. A planet of the faction's own type (no step needed) is allowed: "up to".
3. The mine of `ShipMineAnyRange` may go on asteroids by the usual rule: an available Gaiaformer is needed and retired (the token frees the range and the mine's cost only). On a protoplanet its 3 steps are paid in ore and the 6 VP are gained.
4. The Itars cannot take the tile `ImmediateMineWith2Steps` in the Gaia phase (the tile their institute buys with tokens from the Gaia area): its mine is built in an action. It is not offered then and refused.
5. A ship's stack holds **4** tiles and every player with a shuttle there may take one (LF p.2 "4 each of"; LF p.10 limits only the federation token with "there is still a Federation token there"; the spec). The other implementation's ledger reads one tile per ship; settle with the physical copy if in doubt. The plan's review observed that the research board's stacks hold one tile per player, and that, nobody owning two of a kind, at most 2 tiles can leave a ship's stack in a 2-player game and 1 in the solo game: the count shown ("×4") is the box's, not what the game can use. Kept at 4 as the spec says.
6. `ShipPowerTokens`: the 2 tokens are new tokens placed in area III (the picture shows the bowl "III" with "+2"; the rulebook has no text). For the Taklons a brainstone that left the game comes back as the first of them, as the engine does for the base token.
7. The Lantids' given mine beside another player's building is free like any given mine (as the Eclipse's mine of slice 4b).
8. The pieces on the ships are dictated whole or not at all (every ship of the game, each with its token, and its tile where it has a place), as the map is.
9. A Lost Fleet game **created before this part** keeps ships without tile and token: stored games are not changed (the app has no users; the recordings are such games).
10. On the website the ship's tile and token are taken on the Ships view; the step's message says that the Ships view has more, and the page does not change view by itself (the research board and the supply stay the first place to look).

The owner's settled rulings stand and are not re-asked: a mine that follows free terraforming steps cannot be on asteroids nor on a Gaia planet; the Lantids' mine beside another player's on asteroids or a protoplanet is an ordinary shared mine; in a solo game the person has 2 shuttles.

**A known gap this part inherits and does not fix** (slice 4b's final review; it is so since the base Q.I.C. action): while a tech-tile choice, a free research step or the choice of a federation token to score is pending, the engine's turn check accepts another main action. An owed mine meets the same turn check, and is not lost by it: `OwedMine` is cleared only by building the mine or giving it up, so a second action slipped in while the tile's research step is pending leaves the mine owed, and it becomes due when that action is over (what the gap costs is the pending choice, as before this part). Once the mine is due no decision is pending, and the turn check refuses every other move. Task 3 pins both.

Not in this part: the extra advanced tile, the economy tile and the scoring board extension (4e); the Twilight's artifacts (4f); the Space Giants' institute, which also gives a tech tile (slice 7); the revised picture `TECtypLF` (slice 5); the robot taking each of the 3 tiles and 8 tokens once with dictated setups (slice 9's full games).

## Review Focus

1. A Lost Fleet game stored before this part (ships without tile and token: every existing recording) and every base game play on unchanged: nothing is offered, nothing throws (the handlers' `Single` lookups become clean refusals), the views hold no new key, a base document writes no new member. Tests in Tasks 1, 2, 3, 4 and 5.
2. Nobody is stuck with a given mine, it cannot be skipped by a second action slipped in through the turn check's known gap, and it never leaks: it can always be given up, it is due exactly once and last, the free steps and the mark are gone after it is built or given up, and an ordinary mine of a later turn costs its usual price; a move that would pass the turn on its own way (the Lost Planet placed "and pass") does not carry the mine into a later turn. Tests in Tasks 3, 4 and 5.
3. The chains end the same way whatever lies between: tile, research step (with its own decisions: the last step, the Lost Planet), mine; token, tech tile, step, mine; the Twilight scoring a token again. Tests in Tasks 3 and 4; a rollback replays a whole chain (Task 3).
4. A ship's token is taken once and by a player with a shuttle there only; the supply is untouched by it; a token or tile that lies nowhere (a base game, an unknown number, a ship already emptied) is a clean refusal. Tests in Tasks 2 and 4.
5. What the server offers is what the engine accepts: every ship tile and token offered is accepted when posted, every hex offered for a given mine is accepted, and "Form a federation" is still offered when only a ship's token is left. Tests in Task 5; the robot in Task 7.

---

### Task 1: The pieces on the ships at setup

**Commit rule:** commit on `feat/lost-fleet-ship-pieces` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); commits are signed by the repository's configuration: never pass `--no-gpg-sign`.

Follow the `api-contract` skill: both sides of the contract in this task's commit. (Two enums the website mirrors gain members.)

**Files:**
- Modify: `Backend/Libraries/Engine/Enums/StandardTechnologyTileType.cs`, `FederationTokenType.cs`; `Backend/Libraries/Engine/Logic/Catalog/GameCatalog.cs`
- Modify: `Backend/Libraries/Engine/Model/Board/LostFleetState.cs` (`ShipState`), `Backend/Libraries/Engine/Logic/LostFleet/LostFleetRules.cs`, `Backend/Libraries/Engine/Logic/Board/BoardRandomizer.cs` (`RandomizeShips`)
- Modify: `Backend/Libraries/Engine/Commands/DictatedSetup.cs`, `DictatedSetupValidator.cs`; `scripts/fixtures/setups/lost-fleet-2p.json`, `lost-fleet-solo-planets.json`
- Modify: `Frontend/Web/src/lib/dto/enums.ts`, `Frontend/Web/src/lib/game-page/game-board/StandardTechnologyTile.svelte`, `FederationToken.svelte` (the two picture maps), `Frontend/Web/src/lib/utils/localization.ts` (the two text maps)
- Modify (test support): `Backend/Test/Rules.Test/Scenario/Boards.cs`, `RuleGame.cs`; `Backend/Test/Engine.Test/Logic/ActionHandlers/TestBoardProvider.cs`; `Backend/Test/Rules.Test/Variants/DictatedSetupTests.cs`; `Backend/Test/Rules.Test/LostFleet/CatalogTests.cs`; `Backend/Test/Engine.Test/DataAccess/LostFleetStateStoredFormatTests.cs`
- Modify: `Backend/Test/Rules.Test/CHECKLIST.md`; Create: `Backend/Test/Rules.Test/LostFleet/ShipPiecesSetupTests.cs`
- Modify: `docs/superpowers/specs/2026-12-02-lost-fleet-expansion-design.md` ("The author's calls": Step 1)

**Interfaces — produces:**

```csharp
// StandardTechnologyTileType, appended; each [ComponentSet(ComponentSet.LostFleetShips)]
[Description("1 Ore 3 Knw")] Immediate1Ore3Knowledge,            // 9
[Description("Mine, 2 free steps")] ImmediateMineWith2Steps,     // 10
[Description("+1 Range")] PassiveRange1,                         // 11

// FederationTokenType, appended after Gleens = 42; each [ComponentSet(ComponentSet.LostFleetShips)]
[Description("8VP, 8 Credits")] ShipCredits = 43,
[Description("4VP, 4 Knowledge")] ShipKnowledge = 44,
[Description("4VP, 2 Ores, 1 QIC")] ShipOresQic = 45,
[Description("7VP, 2 Power Tokens in area III")] ShipPowerTokens = 46,
[Description("12VP")] ShipPoints = 47,
[Description("1 Tech tile")] ShipTechnologyTile = 48,
[Description("Mine at any range")] ShipMineAnyRange = 49,
[Description("Mine, 3 free steps")] ShipMineWith3Steps = 50,

// GameCatalog
/// <summary>The members dealt to the Lost Fleet's spaceships (the set LostFleetShips), in the order of the enum; none in a base game.</summary>
public static IReadOnlyList<T> OnShips<T>(Expansion expansion) where T : struct, Enum;   // an unknown expansion throws, as InPlay does

// ShipState (written for Lost Fleet games only: no attribute; both copied in Clone(), the pile as a new object)
/// <summary>The stack of new standard tech tiles on this ship (LF p.6): null on a ship without a place for one, and on a ship of a game stored before the tiles were dealt.</summary>
public TechnologyTilePile TechTiles { get; set; }
/// <summary>The new federation token on this ship (LF p.6): null once a player took it, and on a ship of a game stored before the tokens were dealt.</summary>
public FederationTokenType? FederationToken { get; set; }

// LostFleetRules
public const int TechTilesOfAStack = 4;                                  // LF p.2: 4 of each kind
/// <summary>Every ship but the Twilight has a place for a stack of standard tech tiles (LF p.6; LF art Boards/Ships).</summary>
public static bool HasATechTilePlace(Spaceship ship);

// Commands/DictatedSetup.cs — never stored, so no attribute
/// <summary>The pieces on the spaceships of a Lost Fleet game: every ship of the game, each once, or no ship at all.</summary>
public DictatedShip[] Ships { get; set; }
public class DictatedShip
{
	public Spaceship Ship { get; set; }
	/// <summary>The kind of its stack of standard tech tiles: named for a ship with a place for one, null for the Twilight.</summary>
	public StandardTechnologyTileType? TechTile { get; set; }
	public FederationTokenType FederationToken { get; set; }
}

// Rules.Test/Scenario/Boards.cs
/// <summary>The pieces on the ships of the rule tests' Lost Fleet boards (2 players, or 1 for the solo board).</summary>
public static DictatedShip[] LostFleetShips(int players);
// Rules.Test/Scenario/RuleGame.cs: both pass Boards.LostFleetShips unless the test names its own pieces
public static RuleGame StartLostFleet(DictatedShip[] ships, params Race[] racesInTurnOrder);          // the existing StartLostFleet(params Race[]) calls it with Boards.LostFleetShips(2)
public static RuleGame StartLostFleetSolo(Race person, Race automa, Spaceship automaShip = Spaceship.Eclipse, DictatedShip[] ships = null);   // null: Boards.LostFleetShips(1)
```

The pieces of `Boards.LostFleetShips`, which every later rule test of this plan counts on:

| Board | Ship | Tile | Token |
|---|---|---|---|
| 2 players | Twilight | none | `ShipTechnologyTile` |
| 2 players | T F Mars | `ImmediateMineWith2Steps` | `ShipMineWith3Steps` |
| 2 players | Eclipse | `PassiveRange1` | `ShipMineAnyRange` |
| solo | Rebellion | `Immediate1Ore3Knowledge` | `ShipPowerTokens` |
| solo | T F Mars | `ImmediateMineWith2Steps` | `ShipMineWith3Steps` |
| solo | Eclipse | `PassiveRange1` | `ShipMineAnyRange` |

The two fixtures get the same pieces as the key `ships` (numbers, as the other keys): `lost-fleet-2p.json` gains `"ships":[{"ship":0,"federationToken":48},{"ship":2,"techTile":10,"federationToken":50},{"ship":3,"techTile":11,"federationToken":49}]`, `lost-fleet-solo-planets.json` gains `"ships":[{"ship":1,"techTile":9,"federationToken":46},{"ship":2,"techTile":10,"federationToken":50},{"ship":3,"techTile":11,"federationToken":49}]`.

- `BoardRandomizer.RandomizeShips`, for a board with ships: with `_setup?.Ships` the pieces named; otherwise the members of `GameCatalog.OnShips<StandardTechnologyTileType>(_expansion)` are shuffled and dealt one kind to each ship in play that has a place, and the members of `GameCatalog.OnShips<FederationTokenType>(_expansion)` are shuffled and dealt one to each ship in play (shuffled as `Draw<T>` shuffles). A stack is `new TechnologyTilePile { Type, Total = 4, Remaining = 4 }`. 4c's line for the Automa's first shuttle stays.
- `DictatedSetupValidator.Validate`, after the map (and 4c's Automa ship), when `Ships` is not null, in this order:

| Check | Message |
|---|---|
| not a Lost Fleet game | `Dictated ship pieces need a Lost Fleet game.` |
| the ships named are not the game's ships, each once (`MapService.ShapeDataOf(shape).Interspace.Ships`, the shape chosen as `ValidateMap` chooses it; that list holds strings, the enum's own names such as `"TFMars"`: turn each into a `Spaceship` with `Enum.Parse<Spaceship>` before comparing) | `The dictated ship pieces must name each spaceship of the game once: {those strings as the shape data holds them, comma-separated}.` |
| a tile on the Twilight | `The Twilight has no place for a standard tech tile.` |
| another ship without a tile, or with one that is not a member of `OnShips` (an undefined value included) | `The {ship} needs one of the spaceships' standard tech tiles.` |
| a kind named twice | `The dictated ship pieces name {tile} twice.` |
| a token that is not a member of `OnShips` | `{token} is not one of the spaceships' federation tokens.` |
| a token named twice | `The dictated ship pieces name {token} twice.` |

- Website: `enums.ts` gains the eleven members in the same order with the same numbers (the tokens numbered explicitly, as `Gleens = 42` is); the picture maps gain `TEClfOreKnw`, `TEClfTer`, `TEClfNav` and `FEDlfCre`, `FEDlfKnw`, `FEDlfOre`, `FEDlfPwt`, `FEDlfVps`, `FEDlfTec`, `FEDlfNav`, `FEDlfTer` (the "Picture" columns above); the text maps of `localization.ts` gain the eleven `Description` texts. These three files hold `Map`s, not `Record`s: `pnpm check` does not see a missing entry (the picture or the text would be `undefined` on the page), so read the eleven entries of each kind back against the two tables of the rules before the commit, and say in the report that you did.
- Test support, so that the appended members change no base board: `Boards.ResearchBoard` and `Boards.Federations` (Rules.Test) and `TestBoardProvider.SetupResearchBoard` / `SetupFederations` (Engine.Test) take their standard tiles and tokens from `GameCatalog.InPlay<...>(Expansion.None)` in place of `Enum.GetValues`; in `DictatedSetupTests.EveryDictatedPieceIsWhereTheSetupPutsIt` the standard tiles are `GameCatalog.InPlay<StandardTechnologyTileType>(Expansion.None).Reverse()` (nine, as before). Run `rg -n "GetValues<(StandardTechnologyTileType|FederationTokenType)>|GetValues\(typeof\((StandardTechnologyTileType|FederationTokenType)" Backend/Test` and read every other hit: one that would now count 12 tiles or 15 tokens is changed the same way; `.Take(n)` of the first base members is left alone.

- [ ] **Step 0:** Make the rulebook text when `.rulebook/lost-fleet.txt` is missing (the command in the header).
- [ ] **Step 1: Checklist and spec.** Add to "### Ships" (the ids continue the table: if its last row is not LF-SHIP-37, shift every id of this plan by the same amount and say so in the report):

```markdown
| LF-SHIP-38 | Each spaceship with a place for one (the Rebellion, the T F Mars, the Eclipse) holds a stack of 4 tiles of one of the 3 new standard tech tiles, dealt at random, a different kind on each; with 2 players the third kind is out; the Twilight holds none | LF p.2; LF p.6; LF p.11 | tested |
| LF-SHIP-39 | Each spaceship in play holds one of the 8 new federation tokens, dealt at random, all different | LF p.6; LF p.11 | tested |
| LF-SHIP-40 | The new standard tech tiles and federation tokens are never mixed with the base ones: the research board and the supply hold base pieces only | LF p.3 | tested |
```

  In the spec, append to "The author's calls": `- The mine a ship's tech tile or federation token gives is the last thing of the action that gave it and may be given up; the two with free terraforming steps cannot go on asteroids or a Gaia planet; the pieces on the ships are dictated whole or not at all (slice 4d's plan lists these calls in full).`
- [ ] **Step 2: Write the failing tests** (`ShipPiecesSetupTests.cs`):

```csharp
[Fact][Trait("Rule", "LF-SHIP-38")] public void EveryShipWithAPlaceHoldsAStackOfFourOfOneNewTile()
// 20 Lost Fleet games of 2 players and 20 solo ones created without a setup (RuleGame.Create): the Twilight has no
// TechTiles; every other ship in play has a pile with Total 4 and Remaining 4 whose Type is one of the three new tiles;
// no two ships of a game share a kind; a 2-player game shows 2 of the 3 kinds, a solo game all 3; over the 20 games of
// each sort the T F Mars is seen with at least 2 different kinds
[Fact][Trait("Rule", "LF-SHIP-39")] public void EveryShipHoldsOneOfTheEightNewTokensAllDifferent()
// the same 40 games: each of the 3 ships has a FederationToken among the eight (43 to 50), all different within a game;
// over the 40 games at least 6 of the 8 are seen
[Fact][Trait("Rule", "LF-SHIP-40")] public void TheNewPiecesNeverMixWithTheBaseOnes()
// the same 40 games and 20 base games: the 9 standard tiles of the research board, the supply's 6 piles and the
// terraforming area's token are base members (values 0 to 8; 0 to 5); a base game has no LostFleet.
// GameCatalog.OnShips: 3 tiles and 8 tokens for LostFleet, none for None; InPlay<StandardTechnologyTileType> has 9 members
// and InPlay<FederationTokenType> 7 for both expansions
[Fact][Trait("Kind", "Other")] public void TheRuleTestsBoardsHoldTheirPieces()
// StartLostFleet(Terrans, Xenos) and StartLostFleetSolo(Terrans, Itars): the six rows of the table above, each stack 4 of 4
[Fact][Trait("Kind", "Other")] public void DictatedPiecesAreOnTheirShips()
// a 2-player Lost Fleet game created with Ships naming the Twilight (ShipPoints), the T F Mars (PassiveRange1, ShipCredits)
// and the Eclipse (Immediate1Ore3Knowledge, ShipKnowledge), and no map: exactly those pieces on those ships
```

  In `DictatedSetupTests.IllegalSetups` (rows `{ name, setup, options, players, reason }` since 4c), nine new rows, each with `LostFleetOptions()` and 2 players unless named: ship pieces in a base game (`Options()`; "need a Lost Fleet game"); two of the three ships; the Eclipse twice (both "each spaceship of the game once"); a tile on the Twilight ("no place for a standard tech tile"); no tile on the Eclipse; the base tile `Immediate7Points` on the Eclipse (both "needs one of the spaceships' standard tech tiles"); `PassiveRange1` on two ships ("twice"); the base token `Credits` ("is not one of the spaceships' federation tokens"); `ShipPoints` on two ships ("twice"). In `CatalogTests` nothing changes: its counts (9 and 7 for a base game) must still pass. In `LostFleetStateStoredFormatTests.ShipsAndShuttlesRoundTripAndCloneDeeply` the ship also holds a pile (`PassiveRange1`, 4, 3) and the token `ShipPoints`: both are read back, and the clone's pile is another object with the same numbers.

- [ ] **Step 3:** Run `dotnet test ./Backend/Test/Rules.Test/ --filter "FullyQualifiedName~ShipPiecesSetupTests"`: FAIL (compile error).
- [ ] **Step 4:** Implement.
- [ ] **Step 5:** Run `dotnet test ./Backend/Test/Rules.Test/ --filter "Status!=KnownBug"`, `dotnet test ./Backend/Test/Engine.Test/ --filter "Category!=LocalSupabase"`, `dotnet test ./Backend/Test/Server.Test/`, `cd Frontend/Web && pnpm check`: all PASS, every recording included (their stored ships hold no piece), 0 errors. A base test that fails because a board now lists 12 tiles or 15 tokens is a listing Step 4 missed: fix the listing, never the test's expectation.
- [ ] **Step 6: Commit**

```bash
git add Backend Frontend/Web/src scripts/fixtures/setups docs/superpowers/specs
git commit -m "feat(engine): the standard tech tiles and federation tokens on the spaceships" -m "Three new tiles and eight new tokens, in the catalog's ships-only set: a stack of 4 on each ship with a place and one token on each ship, dealt at random or dictated. Nothing takes them yet." -m "<co-author line>"
```

---

### Task 2: Taking a ship's tech tile, and the two tiles that are complete in themselves

**Commit rule:** commit on `feat/lost-fleet-ship-pieces` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); commits are signed by the repository's configuration: never pass `--no-gpg-sign`.

**Files:**
- Modify: `Backend/Libraries/Engine/Logic/LostFleet/LostFleetRules.cs`, `Backend/Libraries/Engine/Logic/ActionHandlers/Rounds/ChooseTechnologyTileActionHandler.cs`, `Backend/Libraries/Engine/Logic/Entities/Effects/AcquireTechnologyTileEffect.cs`
- Modify: `Backend/Libraries/Engine/Model/Players/PlayerState.cs` (`BasicRange`), `Backend/Libraries/Engine/Logic/Utils/MoveEventDiff.cs` (the range it compares)
- Modify: `Backend/Test/Rules.Test/CHECKLIST.md`; Create: `Backend/Test/Rules.Test/LostFleet/ShipTechTileTests.cs`

**Interfaces:**
- Consumes: Task 1 (`ShipState.TechTiles`, the three members, `Boards.LostFleetShips`).
- Produces:

```csharp
// LostFleetRules
/// <summary>The ship whose stack is of this kind; null when no ship of the game holds one (a base game, a board without pieces, a tile of the research board).</summary>
public static ShipState ShipWithTechTile(GaiaProjectGame game, StandardTechnologyTileType tile);
public static bool HasShuttleOn(ShipState ship, string playerId);
/// <summary>
/// The kinds of the stacks that still hold a tile on the ships the player has a shuttle on, in the ships' order: what
/// LF p.10 adds to a player's choice of a standard tech tile. Empty without ships. Tiles the player owns are not left out.
/// </summary>
public static IReadOnlyList<StandardTechnologyTileType> TechTilesInReach(GaiaProjectGame game, PlayerInGame player);

// PlayerState: computed, never stored
/// <summary>The range before the bonus of a turn: the navigation area's, and 1 more with the range tile of a ship while no advanced tile covers it (LF p.15).</summary>
[JsonIgnore] public int BasicRange { get; }
public int NavigationRange => BasicRange + (RangeBoost ?? 0);
```

  - `ChooseTechnologyTileActionHandler`, for a standard tile that lies neither under a research area nor in the lower row (today such a tile makes `Tracks.Single` throw): it must be a ship's. `Validate`, before "You already have this tile":

| Check | Message |
|---|---|
| no ship of the game holds a stack of it (a base game, an unknown number, a board without pieces), or the stack is empty | `The selected tile is not available` (today's text) |
| the player has no shuttle on that ship | `You need an Exploration Shuttle on the {LostFleetRules.Name(ship.Id)} to take its tech tile.` (`Name` takes the `Spaceship`, not the `ShipState`) |

    `HandleImpl`: a ship's tile is followed by a `FreeTechnologyStepDecision` with no restriction, as the three tiles of the lower row are (LF p.10); `Immediate1Ore3Knowledge` adds `ResourcesGain` of 1 ore and 3 knowledge; `PassiveRange1` adds nothing (its range is computed); `ImmediateMineWith2Steps` is refused in this task with `This tile is not available yet.` (Task 3 replaces that line; a test here pins it and Task 3 removes that test). A tile of the research board is handled exactly as before.
  - `AcquireTechnologyTileEffect`: a standard tile that is on no pile of the research board takes one from its ship's stack (`Remaining` minus 1); today `FreeStandardTiles.First` throws for it. The event recorded is the same.
  - `MoveEventDiff` compares `BasicRange` where it compares `Range` today, so the log shows the range change of the tile; a player without the tile gives the same numbers as before.
  - The player's view sends `state.Range` as the navigation range today: Task 5 changes that line.

- [ ] **Step 1: Add the checklist rows:**

```markdown
| LF-SHIP-41 | A player who gains a standard tech tile (a research lab, an academy, the Rebellion's Q.I.C. action) may take the tile of a spaceship they have an Exploration Shuttle on; they then advance 1 level in a research area of their choice | LF p.10; LF p.13 | tested |
| LF-SHIP-42 | Spaceship tech tile: gain 1 ore and 3 knowledge at once | LF art Boards/TechTiles/TEClfOreKnw.webp | tested |
| LF-SHIP-43 | Spaceship tech tile: the basic range is 1 higher for the rest of the game, while no advanced tech tile covers the tile | LF p.15; LF art Boards/TechTiles/TEClfNav.webp | tested |
```

- [ ] **Step 2: Write the failing tests** (`ShipTechTileTests.cs`; the class summary names the pieces of the two boards. 2-player games are `RuleGame.StartLostFleet(Race.Terrans, Race.Xenos).SkipSetupWithDefaults()`, solo games `RuleGame.StartLostFleetSolo(Race.Terrans, Race.Itars).SkipSetupWithDefaults()`, the Terrans' mines on `1-7` and `3-16`. A tile is gained by an upgrade to a research lab: a trading station put on `3-16` with `PlaceBuilding`, 3 ore and 5 credits given, `RuleSteps.UpgradeTo("3-16", BuildingType.ResearchLab)`, and the other player's power offer answered when there is one, as `ShipActionTargetTests`' `AnswerOffers` does):

```csharp
[Fact][Trait("Rule", "LF-SHIP-41")] public void AShuttleOnAShipAddsItsTileToTheChoice()
// 2 players, the Terrans with a shuttle on the Eclipse: after the upgrade ChooseTechnologyTileAction for PassiveRange1 is
// accepted: the tile is theirs, the Eclipse's stack is 3 of 4, the pending decision is the free research step with no
// restriction; ResearchTechnologyAction for Economy then costs no knowledge and raises that area by 1; the turn's end follows.
// LostFleetRules.TechTilesInReach is [PassiveRange1] for them and empty for the Xenos
[Fact][Trait("Rule", "LF-SHIP-41")] public void WithoutAShuttleThereTheTileIsRefused()
// the Terrans with a shuttle on the Twilight only, and the Xenos with one on the Eclipse: the Terrans' choice of
// PassiveRange1 is refused cleanly ("Exploration Shuttle"), the stack is still 4; a tile of the research board is accepted
[Fact][Trait("Rule", "LF-SHIP-41")] public void EveryPlayerWithAShuttleThereMayTakeOne()
// both with a shuttle on the Eclipse: the Terrans take the tile, later the Xenos take it too (the stack is 2 of 4);
// the Terrans, gaining a second tile, are refused it ("already have this tile"): TILE-STD-02 holds for a ship's tile
[Fact][Trait("Rule", "LF-SHIP-41")] public void TheRebellionsActionMayTakeTheShipsOwnTile()
// solo (StartLostFleetSolo(Terrans, Itars)): the Terrans with a shuttle on the Rebellion and 3 Q.I.C. use its space 1
// (ShipActionAction), then choose Immediate1Ore3Knowledge: accepted, and the research step of their choice follows
[Fact][Trait("Rule", "LF-SHIP-42")] public void OneOreAndThreeKnowledgeAtOnce()
// solo, the tile taken after an upgrade: exactly +1 ore and +3 knowledge at once; the income of the next round is what
// it was without the tile (RuleSteps.IncomeOfNextRound against a game without it)
[Fact][Trait("Rule", "LF-SHIP-43")] public void TheRangeTileAddsOneToTheBasicRange()
// 2 players, the Terrans (range 1). Their Q.I.C. are set to 0 (Edit) for the range checks: they start with 1, and 1
// Q.I.C. adds 2 range, which would reach those hexes without the tile. With 0 Q.I.C.: a free planet exactly 2 spaces
// from their nearest planet (named from the board) is refused before the tile ("out of range") and accepted after it
// (GiveTechnologyTile), NavigationRange being 2; a spaceship exactly 2 spaces away cannot be explored before and can
// after; with the range booster's +3 the range is 5. Then, with 2 Q.I.C. given: a planet 4 spaces away takes 1 Q.I.C.
// with the tile where it took 2 without it (two games, or the same hex asked before and after)
[Fact][Trait("Rule", "LF-SHIP-43")] public void ACoveredRangeTileGivesNothing()
// the tile covered by an advanced tile (TechSteps.GiveAdvancedTile with covered: PassiveRange1): NavigationRange is 1
// again and, with 0 Q.I.C., the planet 2 spaces away is refused
[Fact][Trait("Kind", "Other")] public void ATileThatLiesNowhereIsRefused()
// each a clean refusal with "not available", the game unchanged: a base game (RuleGame.Start) asked for PassiveRange1
// after an upgrade; any game asked for (StandardTechnologyTileType)99 (today it throws); a Lost Fleet game whose ships
// hold no stack (EditGame sets TechTiles to null, as a game stored before this part) with a shuttle there; a stack
// with Remaining 0
[Fact][Trait("Kind", "Other")] public void TheMineTileWaitsForItsTask()
// ImmediateMineWith2Steps with a shuttle on the T F Mars: refused cleanly with "not available yet" (Task 3 removes this test)
```

- [ ] **Step 3:** Run `dotnet test ./Backend/Test/Rules.Test/ --filter "FullyQualifiedName~ShipTechTileTests"`: FAIL (compile error).
- [ ] **Step 4:** Implement.
- [ ] **Step 5:** Run `dotnet test ./Backend/Test/Rules.Test/ --filter "Status!=KnownBug"`, `dotnet test ./Backend/Test/Engine.Test/ --filter "Category!=LocalSupabase"` (the stored-members guard: `BasicRange` must not be written), `dotnet test ./Backend/Test/Server.Test/`: all PASS.
- [ ] **Step 6: Commit**

```bash
git add Backend
git commit -m "feat(engine): a spaceship's tech tile for a player with a shuttle there" -m "The tile of a ship is among the choices whenever a standard tech tile is gained, with a research step of the player's choice. Two of the three tiles: 1 ore and 3 knowledge, and 1 more basic range while uncovered." -m "<co-author line>"
```

---

### Task 3: A mine given by a piece, and the tile that gives one

**Commit rule:** commit on `feat/lost-fleet-ship-pieces` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); commits are signed by the repository's configuration: never pass `--no-gpg-sign`.

Follow the `api-contract` skill: both sides of the contract in this task's commit. (The stored `PlayerState` gains a member; the website does not read it.)

**Files:**
- Create: `Backend/Libraries/Engine/Logic/LostFleet/GrantedMines.cs`, `Backend/Libraries/Engine/Logic/Entities/Effects/OwedMineEffect.cs`; Modify: `Backend/Libraries/Engine/Logic/ActionEffectsApplier.cs`
- Modify: `Backend/Libraries/Engine/Model/Players/PlayerState.cs`; `Backend/Libraries/Engine/Logic/GameManager.cs` (`HandleAction`, the message of `CheckTheTurnAllowsTheAction`)
- Modify: `Backend/Libraries/Engine/Logic/ActionHandlers/Rounds/ColonizePlanetActionHandler.cs`, `PassTurnActionHandler.cs`, `PlaceLostPlanetActionHandler.cs`, `ChooseTechnologyTileActionHandler.cs`; `Backend/Libraries/Engine/Logic/Utils/ColonizationUtils.cs`
- Modify: `Backend/Test/Rules.Test/CHECKLIST.md`, `Backend/Test/Rules.Test/LostFleet/ShipTechTileTests.cs` (remove `TheMineTileWaitsForItsTask`); Create: `Backend/Test/Rules.Test/LostFleet/GrantedMineTests.cs`

**Interfaces:**
- Consumes: Tasks 1 and 2.
- Produces:

```csharp
// Logic/LostFleet/GrantedMines.cs
/// <summary>A "Build a Mine" action that a piece of the spaceships gives (LF p.15): the tech tile, the token with 3 free steps, the token of limitless range.</summary>
public enum GrantedMine { TwoFreeSteps, ThreeFreeSteps, AnyRange }
public static class GrantedMines
{
	/// <summary>2, 3 and 0.</summary>
	public static int FreeSteps(GrantedMine mine);
	/// <summary>The player's next mine is the one they were given: they are owed one and it is the move they are left with.</summary>
	public static bool IsDue(PlayerInGame player);      // State?.OwedMine != null && Actions.PossibleActions.Contains(ActionType.ColonizePlanet)
	/// <summary>
	/// Makes the mine a player is owed the move they are left with, once their action is otherwise over: when the player
	/// has an OwedMine and their pending decision is the end of the turn (PerformConversionOrPassTurnDecision), they get the
	/// mine's free terraforming steps and must build the mine or end the turn (ColonizePlanet, PassTurn). Else nothing:
	/// a player without an OwedMine, and a player whose OwedMine is set while any other decision is pending (the research
	/// step, the last step to accept, the Lost Planet, a tech tile to choose) or no decision at all, are left as they are.
	/// </summary>
	public static void BecomeDue(GaiaProjectGame game, string playerId);
}

// PlayerState: [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)], copied in Clone(), NOT cleared by PlayerInGame.ClearTempEffects
/// <summary>The mine a tech tile or a federation token of the spaceships gave and the player has not built or given up yet (LF p.15).</summary>
public GrantedMine? OwedMine { get; set; }

// Effects/OwedMineEffect.cs: sets the player's OwedMine; null settles it
public OwedMineEffect(GrantedMine? mine)
```

  - **One rule, in one place.** `GameManager.HandleAction` (the private one every move, replay and Automa turn goes through) calls `GrantedMines.BecomeDue(newState, action.PlayerId)` right after `ApplyActionEffects` and before `PerformUpkeep`. The handlers that give a mine only add `OwedMineEffect(kind)`; whatever decisions lie in between (the tile's research step, a last step to accept, the Lost Planet), the mine comes when the player would be left with the end of their turn. `OwedMine` is not a temporary effect because the moves in between clear those (`PlaceLostPlanetActionHandler` adds `ClearTempStatsEffect`): the free steps are given only when the mine becomes due. `BecomeDue` uses `ActionState.MustTakeAction(List<ActionType>)`, as `PassTurnToPlayerEffect` does for a move an action calls for; free actions stay allowed by the turn check as for those.
  - `PlaceLostPlanetActionHandler`: its `AndPass` (which the website's `place-lost-planet.workflow.ts` offers) ends the turn with `PassTurnToPlayerEffect` or `AutoPassAfterPendingDecisionsEffect` and never leaves the end-of-turn decision, so an owed mine would never become due and would leak into a later turn. While `Player.State.OwedMine != null` the handler ignores `AndPass` and ends with `PerformConversionOrPassTurnDecision`, as without it. This is the only such path: an upgrade that gives a tile cannot pass, and no other move of the chains has an `AndPass`. Without an owed mine the handler behaves exactly as before.
  - `ColonizePlanetActionHandler`, while `GrantedMines.IsDue(Player)` (read in `InitializeImpl`): the mine's own cost is not paid; with `AnyRange` the hex is in range whatever its distance and no Q.I.C. is asked for the range; `ClearTempStatsEffect` (already there) and `OwedMineEffect(null)` are added. With free steps (`TwoFreeSteps`, `ThreeFreeSteps`) the player has `TempTerraformationSteps`, so the engine's general rule (slice 4b: see the header) refuses asteroids and a Gaia planet: nothing is added here for it (the author's call 2). If the handler as you find it refuses only asteroids for a mine after temporary steps, do not add the Gaia check in this task: stop and report it to the controller, since it is slice 4b's to fix. Everything else of a mine happens as usual: terraforming beyond the free steps paid in ore, Q.I.C. for a Gaia planet (`AnyRange`), the Gaiaformer of asteroids (`AnyRange`), the 6 VP of a protoplanet, the round's tile, the neighbours' power. Without a due mine the handler behaves exactly as before.
  - `ColonizationUtils`: `IsAFreeMine` is also true while `GrantedMines.IsDue(player)`; `RetiresAGaiaformer` no longer follows from it and is stated on its own: asteroids, not the Lantids' mine beside another player's, not the Eclipse's mine (the same answers as today for every mine that is not given). The server reads both: its ordinary answers do not change.
  - `PassTurnActionHandler`, while `GrantedMines.IsDue(Player)`: the mine is given up: `ClearTempStatsEffect`, `OwedMineEffect(null)` and a `LogEffect` "gives up the mine" are added. Otherwise exactly as before.
  - `CheckTheTurnAllowsTheAction`: when the moves a player is left with hold `PassTurn`, the refusal of any other move reads `Your action gives you a mine: build it or end your turn, with only free actions besides`.
  - `ChooseTechnologyTileActionHandler`: `ImmediateMineWith2Steps` adds `OwedMineEffect(GrantedMine.TwoFreeSteps)` (its research step follows as for any ship's tile); it is refused outside the action phase of a round (the Itars' tile of the Gaia phase: the author's call 4) with `This tile gives a mine, which is built in an action: it cannot be taken in the Gaia phase.` The line "not available yet" of Task 2 goes.
  - `ActionEffectsApplier`: `OwedMineEffect` is applied next to `ShipActionMarkEffect`.

- [ ] **Step 1: Add the checklist row:**

```markdown
| LF-SHIP-44 | Spaceship tech tile: at once and once, a "Build a Mine" action with up to 2 free terraforming steps and without the mine's cost; a third step is paid in ore; Q.I.C. may extend the range | LF p.15; LF art Boards/TechTiles/TEClfTer.webp | tested |
```

- [ ] **Step 2: Write the failing tests** (`GrantedMineTests.cs`; 2 players as in Task 2 (Terrans and Xenos), the Terrans with a shuttle on the T F Mars take `ImmediateMineWith2Steps` after an upgrade to a research lab as in Task 2, and choose Economy for the research step unless a test says otherwise. For the Terrans Ice and Oxide planets take 1 step, Titanium and Volcanic 2, Desert and Swamp 3, at 3 ore a step (RB p.11 and their faction board)):

```csharp
[Fact][Trait("Rule", "LF-SHIP-44")] public void TheTileGivesAMineWithTwoFreeStepsAndNoCost()
// after the tile and its research step the Terrans are left with ColonizePlanet and PassTurn. With no ore and no credits:
// a mine on a free Titanium or Volcanic planet in range is accepted and spends nothing; in a second game a Terra planet
// (no step) is accepted too. In a third game a Desert or Swamp planet in range: refused cleanly with 2 ore,
// accepted with 3 ore, which are spent, and no credits. A planet 3 spaces away takes 1 Q.I.C. as for any mine
[Fact][Trait("Rule", "LF-SHIP-44")] public void TheMineComesAfterTheResearchStepAndOnlyOnce()
// right after the tile is chosen the pending decision is the research step and OwedMine is TwoFreeSteps with no
// temporary step yet; after the step the mine is due with 2 temporary steps; after the mine OwedMine and the steps are
// gone and the turn's end is pending; in the Terrans' next turn a mine on a planet 1 step away costs 3 ore, 1 ore and 2 credits
[Fact][Trait("Kind", "Other")] public void TheMineMayBeGivenUp()
// the author's call 1: while the mine is due PassTurnAction is accepted: the turn is the Xenos', OwedMine and the
// temporary steps are gone, the tile is still the Terrans'; their next mine costs its usual price
[Fact][Trait("Kind", "Other")] public void WhileTheMineIsDueOnlyItAndFreeActionsAreAccepted()
// a power action, an upgrade and a pass for the round are refused cleanly ("build it or end your turn"); a conversion
// (a ConversionsAction the Terrans can pay, such as 1 ore for 1 credit) is accepted and the mine is still due
[Fact][Trait("Kind", "Other")] public void ASecondActionWhileTheResearchStepIsPendingDoesNotSkipTheMine()
// the inherited gap of the turn check (see the header): with the tile chosen and its research step pending, the Terrans
// post a power action they can pay (for example the one that gives 2 knowledge, its 4 power arranged in area III). Today the engine accepts it: afterwards OwedMine is still
// TwoFreeSteps and the Terrans are left with ColonizePlanet and PassTurn, the mine due with its 2 steps. In a second
// game they post a ColonizePlanetAction instead: it is an ordinary mine at its usual price (the given mine is not due
// yet), and the given mine is due after it, free and with its 2 steps. If the turn check as you find it refuses these
// moves (the gap closed since), assert the clean refusal instead, with OwedMine untouched and the research step still
// pending, and say so in the report
[Fact][Trait("Kind", "Other")] public void TheMineOfATerraformingPieceCannotGoOnAsteroidsOrAGaiaPlanet()
// the author's call 2: with an available Gaiaformer, asteroids in range are refused cleanly ("Asteroids take no
// terraforming"); with 1 Q.I.C., a Gaia planet in range is refused cleanly (the message of the engine's general rule
// for a mine after free terraforming steps: read it in ColonizePlanetActionHandler)
[Fact][Trait("Kind", "Other")] public void APlayerWithNoMineLeftTakesTheTileAndGivesUpItsMine()
// Buildings.Mines set to 8: the tile is accepted, every ColonizePlanetAction is refused cleanly ("no mines left"),
// PassTurnAction ends the turn
[Fact][Trait("Kind", "Other")] public void TheLostPlanetDoesNotSwallowTheMine()
// the Terrans at level 4 of Navigation with a federation token to turn (arranged as Rules.Test/Research tests reach
// level 5): the research step of the tile takes Navigation to 5, the Lost Planet is placed (PlaceLostPlanetAction, which
// clears the temporary effects), and then the mine is due with its 2 steps. A second game, the Lost Planet placed with
// AndPass = true: the turn does not pass, the mine is due with its 2 steps all the same, and after it is built (or given
// up) OwedMine is null. A third, a base game: the Lost Planet placed with AndPass passes the turn as before
[Fact][Trait("Kind", "Other")] public void TheItarsCannotTakeTheMineTileInTheGaiaPhase()
// the author's call 4: StartLostFleet(Itars, Terrans), the Itars with their planetary institute, a shuttle on the T F Mars
// and 4 tokens in the Gaia area at the end of round 1 (arranged as the Itars' rule tests of Rules.Test/Races arrange
// that offer): in round 2's Gaia phase they accept the offer
// (ItarsBurnPowerForTechnologyTileAction), their choice of ImmediateMineWith2Steps is refused cleanly ("Gaia phase"),
// and a tile of the research board is accepted
[Fact][Trait("Kind", "Other")] public void ARollbackReplaysTheTileItsStepAndItsMine()
// A rollback rebuilds the game from its stored start and replays the stored moves: nothing EditGame arranged is in
// that start, so this test plays legal moves only, on a board whose pieces are dictated: StartLostFleetSolo(Terrans,
// HadschHallas, ships: Boards.LostFleetShips(1) with the Rebellion's tile changed to ImmediateMineWith2Steps and the
// T F Mars' to Immediate1Ore3Knowledge).SkipSetupWithDefaults(). The Terrans explore the Rebellion (in reach of 1-7
// with their starting Q.I.C., for 5 of their 10 VP), upgrade the mine on 3-16 to a trading station, then to a research
// lab (their ore and credits of round 1 pay both), take the Rebellion's tile, advance in Navigation (its level 1 gives
// the Q.I.C. back), and build the given mine on the first hex, in hex id order, of MapService.GetHexesColonizableBy
// that the engine accepts (the test fails with "no planet for the given mine" when none is); each turn is ended with
// PassTurnAction and a power offer of the Automa's turn is answered as ShipActionTargetTests' AnswerOffers does. After
// the mine the Terrans end the turn too (PassTurnAction; g.Play then runs the Automa's turn), and only then the
// expected summary is taken: GameManager.GetGameAtAction also replays the stored action that follows the one asked for
// when it is a PassTurn, and then plays the Automa, so GameAtAction(<the id of the mine>) is the game after that pass
// and the Automa's turn, never the game as the mine left it (say so in a comment). Summary(g.GameAtAction(<the id of
// the mine>)) equals that summary (the Terrans' tiles, research levels, resources, OwedMine, temporary steps, the
// buildings on the map, the Rebellion's stack, the Automa's VP), and GameAtAction(<the id of the tile choice>), which
// the research step follows and no pass, has OwedMine TwoFreeSteps, the research decision pending and no mine yet
[Fact][Trait("Kind", "Other")] public void ABaseGameWritesNoOwedMine()
// a base game after a mine and a turn's end: its stored document (GameDocumentSerializer.ToJson) holds no "OwedMine";
// a mine and a PassTurnAction of a base game cost and do what the base rule tests state
```

- [ ] **Step 3:** Run `dotnet test ./Backend/Test/Rules.Test/ --filter "FullyQualifiedName~GrantedMineTests"`: FAIL (compile error).
- [ ] **Step 4:** Implement.
- [ ] **Step 5:** Run `dotnet test ./Backend/Test/Rules.Test/ --filter "Status!=KnownBug"`, `dotnet test ./Backend/Test/Engine.Test/ --filter "Category!=LocalSupabase"` (the stored-members guard checks the new member of `PlayerState`), `dotnet test ./Backend/Test/Server.Test/`: all PASS. The rollback test meets the Automa's shuffled deck, and one green run proves nothing about that, so then:

```bash
for i in $(seq 1 15); do dotnet test ./Backend/Test/Rules.Test/ --no-build --filter "FullyQualifiedName~GrantedMineTests" || { echo "run $i FAILED"; break; }; done
```

  Expected: 15 of 15 pass, no "FAILED" line. A failing run is a test that depends on the Automa's deck: make the test independent of it (another legal order of the same moves, another hex), never loosen what it asserts, and run the 15 again. Report the count.
- [ ] **Step 6: Commit**

```bash
git add Backend
git commit -m "feat(engine): the mine a spaceship's tech tile gives" -m "A piece that gives a mine marks the player; when their action is otherwise over the mine becomes the move they are left with: built with its free steps and without its cost, or given up by ending the turn." -m "<co-author line>"
```

---

### Task 4: A ship's federation token, and the eight tokens

**Commit rule:** commit on `feat/lost-fleet-ship-pieces` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); commits are signed by the repository's configuration: never pass `--no-gpg-sign`.

**Files:**
- Modify: `Backend/Libraries/Engine/Logic/LostFleet/LostFleetRules.cs`, `Backend/Libraries/Engine/Logic/Utils/FederationTokenUtils.cs`, `Backend/Libraries/Engine/Logic/Utils/ResourceUtils.cs` (`ApplyGain`)
- Create: `Backend/Libraries/Engine/Logic/Entities/Effects/Gains/AreaThreePowerTokensGain.cs`; Modify: `Gains/GainType.cs` (a member appended)
- Modify: `Backend/Libraries/Engine/Logic/ActionHandlers/Rounds/FormFederationActionHandler.cs`, `RescoreFederationTokenActionHandler.cs`, `ShipActionHandler.cs` (its `RescoreFederationToken` case), `QicActionHandler.cs` (only the call of the helper whose return type changes); `Backend/Libraries/Engine/Logic/Entities/Effects/FederationTokenTakenEffect.cs`
- Modify: `Backend/Test/Rules.Test/CHECKLIST.md`; Create: `Backend/Test/Rules.Test/LostFleet/ShipFederationTokenTests.cs`

**Interfaces:**
- Consumes: Task 1 (`ShipState.FederationToken`, the eight members), Task 2 (`HasShuttleOn`), Task 3 (`OwedMineEffect`, `GrantedMine`).
- Produces:

```csharp
// LostFleetRules
/// <summary>The ship that holds this token; null when none does (a base game, a token of the supply, a token already taken).</summary>
public static ShipState ShipWithFederationToken(GaiaProjectGame game, FederationTokenType token);
/// <summary>The tokens still on the ships the player has a shuttle on, in the ships' order: what LF p.10 adds to the choice of a player who forms a federation.</summary>
public static IReadOnlyList<FederationTokenType> FederationTokensInReach(GaiaProjectGame game, PlayerInGame player);

// Gains/AreaThreePowerTokensGain.cs: new tokens placed in area III (LF art Boards/Federations/FEDlfPwt.webp)
public AreaThreePowerTokensGain(int tokens)

// FederationTokenUtils
/// <summary>
/// What scoring a token again gives (LF p.13: "all other immediate effects" too): its gains, the mark of the mine it
/// gives, and the decision it calls for (the choice of a tech tile), null without one.
/// </summary>
internal static (List<Effect> effects, PendingDecision decision) Again(FederationTokenType token, GaiaProjectGame game);
// RescoreOwnToken keeps its name and its two cases, and now answers (List<Effect> effects, PendingDecision decision):
// with one token or tokens of one type, Again(that type); otherwise no effect and the choice of the token
```

  - `FederationTokenUtils.GetFederationBonuses` gains the eight cases: the five with gains as the table of the rules states them (`ShipPowerTokens`: 7 VP and `AreaThreePowerTokensGain(2)`), the other three with none. `ResourceUtils.ApplyGain` for the new gain mirrors the gain of power tokens to area I, into area III: the Taklons' brainstone comes back first when it left the game. Every other token behaves exactly as before.
  - `FormFederationActionHandler`. `Validate`, in place of today's check (whose `Single` throws for a type the supply does not have):

| The chosen token | Outcome |
|---|---|
| a pile of the supply with a token left | accepted, as today |
| a pile of the supply that is empty | `The are no remaining tokens of the selected type` (today's text) |
| on a ship the player has a shuttle on | accepted |
| on a ship without their shuttle | `You need an Exploration Shuttle on the {LostFleetRules.Name(ship.Id)} to take its federation token.` |
| nowhere (a base game, an unknown number, a ship's token already taken) | `The selected federation token is not available.` |

    `HandleImpl`: the gains and `FederationTokenTakenEffect` as today; `ShipMineAnyRange` adds `OwedMineEffect(GrantedMine.AnyRange)` and `ShipMineWith3Steps` adds `OwedMineEffect(GrantedMine.ThreeFreeSteps)`, the action ending as today (Task 3's rule then makes the mine due); `ShipTechnologyTile` ends the action with a `ChooseTechnologyTileDecision` in place of the end of the turn. The round's tile for federations, the satellites and their cost do not change.
  - `FederationTokenTakenEffect`: a token the supply has no pile of is taken from its ship (`FederationToken = null`); the event is the same.
  - `RescoreFederationTokenActionHandler` and the `RescoreFederationToken` case of `ShipActionHandler` use `Again` / `RescoreOwnToken`: their effects are added, and the action ends with the decision returned, or with the end of the turn when it is null. For a base token both give exactly what they gave, its gains in the order they have today (the recordings compare the logs). `QicActionHandler` is changed only to read the new return type.
  - Nothing is changed in `FederationToken.FromBonus`: only the base 12 VP token starts used, so the eight are green side up (LF p.15); a test pins it.

- [ ] **Step 1: Add the checklist rows:**

```markdown
| LF-SHIP-45 | A player who forms a federation may take the federation token of a spaceship they have an Exploration Shuttle on, while it is there, instead of one of the supply | LF p.10 | tested |
| LF-SHIP-46 | Each of the 8 new federation tokens has a green side, the 12 VP one included | LF p.15 | tested |
| LF-SHIP-47 | Spaceship federation token: 8 VP and 8 credits | LF art Boards/Federations/FEDlfCre.webp | tested |
| LF-SHIP-48 | Spaceship federation token: 4 VP and 4 knowledge | LF art Boards/Federations/FEDlfKnw.webp | tested |
| LF-SHIP-49 | Spaceship federation token: 4 VP, 2 ore and 1 Q.I.C. | LF art Boards/Federations/FEDlfOre.webp | tested |
| LF-SHIP-50 | Spaceship federation token: 7 VP and 2 power tokens placed in area III | LF art Boards/Federations/FEDlfPwt.webp | tested |
| LF-SHIP-51 | Spaceship federation token: 12 VP | LF p.15; LF art Boards/Federations/FEDlfVps.webp | tested |
| LF-SHIP-52 | Spaceship federation token: at once and once, 1 tech tile of the player's choice, by the rules of an upgrade | LF p.15; LF art Boards/Federations/FEDlfTec.webp | tested |
| LF-SHIP-53 | Spaceship federation token: at once and once, a "Build a Mine" action of limitless range without the mine's cost; terraforming is paid in ore and a Gaia planet in Q.I.C. | LF p.15; LF art Boards/Federations/FEDlfNav.webp | tested |
| LF-SHIP-54 | Spaceship federation token: at once and once, a "Build a Mine" action with up to 3 free terraforming steps and without the mine's cost; Q.I.C. may extend the range | LF p.15; LF art Boards/Federations/FEDlfTer.webp | tested |
```

- [ ] **Step 2: Write the failing tests** (`ShipFederationTokenTests.cs`; 2 players, `RuleGame.StartLostFleet(Race.Terrans, Race.Taklons).SkipSetupWithDefaults()`: the game of `Rules.Test/Federations/FederationSteps` on the Lost Fleet board, the Taklons' mines on 1-6 and 2-11 leaving 3-18 and 3-12 free. The federation is that class's: `WithBaseStructures` (the planetary institute on 3-16, trading stations on 3-18 and 3-12) formed with `FederationSteps.Form(new[] { "3-16", "3-18", "3-12" }, new[] { "3-14" }, token)` and 1 power token to discard for the satellite: sector 3 lies unrotated on the Lost Fleet board, so those hexes hold what they hold there. A token a test needs on a ship that does not hold it is put there with `EditGame`):

```csharp
[Fact][Trait("Rule", "LF-SHIP-45")] public void AShuttleOnAShipAddsItsTokenToTheChoice()
// the Terrans with a shuttle on the Eclipse form the federation with ShipMineAnyRange: accepted; they hold the token,
// the Eclipse has none, every pile of the supply holds what it held. LostFleetRules.FederationTokensInReach was
// [ShipMineAnyRange] for them before and is empty after; it is empty for the Taklons throughout
[Fact][Trait("Rule", "LF-SHIP-45")] public void TheTokenIsThereOnceAndForAShuttleOnly()
// without a shuttle on the Eclipse: refused cleanly ("Exploration Shuttle"), the Eclipse keeps its token, and the same
// federation with a token of the supply is accepted. In a second game the Eclipse's token is already gone (EditGame sets
// it to null, as after another player took it): the Terrans, with a shuttle there, are refused it cleanly ("not available")
[Theory][Trait("Rule", "LF-SHIP-46")]
[InlineData(FederationTokenType.ShipCredits)] [InlineData(FederationTokenType.ShipKnowledge)] [InlineData(FederationTokenType.ShipOresQic)]
[InlineData(FederationTokenType.ShipPowerTokens)] [InlineData(FederationTokenType.ShipPoints)] [InlineData(FederationTokenType.ShipTechnologyTile)]
[InlineData(FederationTokenType.ShipMineAnyRange)] [InlineData(FederationTokenType.ShipMineWith3Steps)]
public void EveryNewTokenHasAGreenSide(FederationTokenType token)
// the token put on the Eclipse and taken with the federation: UsedForTechOrAdvancedTile is false; the base Points token
// taken the same way in another game is used (RB p.15)
[Fact][Trait("Rule", "LF-SHIP-47")] public void EightPointsAndEightCredits()          // +8 VP, +8 credits, nothing else
[Fact][Trait("Rule", "LF-SHIP-48")] public void FourPointsAndFourKnowledge()          // +4 VP, +4 knowledge
[Fact][Trait("Rule", "LF-SHIP-49")] public void FourPointsTwoOreAndAQic()             // +4 VP, +2 ore, +1 Q.I.C.
[Fact][Trait("Rule", "LF-SHIP-50")] public void SevenPointsAndTwoTokensInAreaThree()
// +7 VP; area III holds 2 more tokens than the federation left there, areas I and II are unchanged by the token (the
// satellite's token is discarded as for any federation: the test states the three areas before and after)
[Fact][Trait("Rule", "LF-SHIP-51")] public void TwelvePoints()                        // +12 VP, nothing else
[Fact][Trait("Rule", "LF-SHIP-52")] public void TheTechTileTokenGivesATileOfTheirChoice()
// with a shuttle on the Twilight (which holds ShipTechnologyTile): after the federation the pending decision is the
// choice of a tech tile; a standard tile under a research area is accepted and advances that area (TILE-STD-03); in a
// second game, with a shuttle on the Eclipse too, the Eclipse's PassiveRange1 is accepted and the research step follows;
// in a third, with a shuttle on the T F Mars too, ImmediateMineWith2Steps is accepted, its research step follows, and
// only then its mine is due, once
[Fact][Trait("Rule", "LF-SHIP-53")] public void TheRangeTokenGivesAMineAnywhere()
// after the federation with ShipMineAnyRange the Terrans are left with ColonizePlanet and PassTurn. With no Q.I.C., no
// ore and no credits a free Terra planet farther than 5 spaces from all their planets (named from the board) is
// accepted and spends nothing. In further games: a far planet 1 step away costs 3 ore and no mine cost (refused with 2
// ore); a far Gaia planet costs 1 Q.I.C. (refused without one); a far protoplanet costs 9 ore and gives 6 VP; far
// asteroids take and retire an available Gaiaformer and are refused without one (the author's call 3)
[Fact][Trait("Rule", "LF-SHIP-54")] public void TheTerraformingTokenGivesAMineWithThreeFreeSteps()
// a shuttle on the T F Mars: after the federation with ShipMineWith3Steps a Desert or Swamp planet in range is accepted
// with no ore and no credits; a planet out of range takes Q.I.C. as for any mine; asteroids and a Gaia planet are
// refused cleanly by the engine's general rule (the author's call 2)
[Fact][Trait("Rule", "LF-SHIP-18")] public void TheTwilightScoresAShipsTokenAgainWithItsMineOrItsTile()
// the Terrans with a shuttle on the Twilight and 3 Q.I.C.: owning only ShipMineWith3Steps (FederationToken.FromBonus,
// arranged), its space 1 makes the mine due again, with 3 temporary steps; owning only ShipTechnologyTile, the choice
// of a tech tile is pending; owning ShipCredits and ShipMineAnyRange, the choice of the token is asked, and
// RescoreFederationTokenAction for ShipMineAnyRange makes that mine due; for ShipCredits it gives 8 VP and 8 credits
[Fact][Trait("Kind", "Other")] public void TheMineOfATokenMayBeGivenUp()
// after ShipMineAnyRange, PassTurnAction ends the turn; the token stays theirs, OwedMine is gone
[Fact][Trait("Kind", "Other")] public void ATokenThatLiesNowhereIsRefused()
// each a clean refusal with "not available", the game unchanged: a base game (FederationSteps.Start with the base
// structures) asked for ShipCredits; any game asked for (FederationTokenType)99 (today it throws); a Lost Fleet game
// whose ships hold no token (EditGame, as a game stored before this part) with a shuttle there
[Fact][Trait("Kind", "Other")] public void ABaseTokenScoresAgainAsBefore()
// a base game: the Q.I.C. action that scores a token again gives, for the Credits token, 7 VP and 6 credits and no
// decision (the values of the base rule tests)
```

- [ ] **Step 3:** Run `dotnet test ./Backend/Test/Rules.Test/ --filter "FullyQualifiedName~ShipFederationTokenTests"`: FAIL (compile error).
- [ ] **Step 4:** Implement.
- [ ] **Step 5:** Run `dotnet test ./Backend/Test/Rules.Test/ --filter "Status!=KnownBug"`, `dotnet test ./Backend/Test/Engine.Test/ --filter "Category!=LocalSupabase"`, `dotnet test ./Backend/Test/Server.Test/`: all PASS, every recording included.
- [ ] **Step 6: Commit**

```bash
git add Backend
git commit -m "feat(engine): a spaceship's federation token for a player with a shuttle there" -m "The token of a ship is among the choices of a federation while it is there. The eight tokens: five with VP and resources, a tech tile, a mine at any range, a mine with 3 free steps; all green side up. Scoring one again repeats its tile or its mine." -m "<co-author line>"
```

---

### Task 5: The server shows the pieces and offers them

**Commit rule:** commit on `feat/lost-fleet-ship-pieces` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); commits are signed by the repository's configuration: never pass `--no-gpg-sign`.

Follow the `api-contract` skill: both sides of the contract in this task's commit.

**Files:**
- Modify: `Backend/Libraries/ViewModels/Board/ShipViewModel.cs`, `Backend/Server/Games/Views/BoardViews.cs`, `ResearchViews.cs` (its private `TechnologyTilePile(TechnologyTilePile pile)`, which builds a `StandardTechnologyTileStackViewModel`, is made `internal` and builds `ShipViewModel.TechTiles` too: no second builder), `PlayerViews.cs` (the navigation range), `ActivePlayerResolver.cs`; the class `FormFederationInfoViewModel` (`rg -n "class FormFederationInfoViewModel" Backend`)
- Modify: `Frontend/Web/src/lib/dto/interfaces.ts`
- Create: `Backend/Test/Server.Test/ShipPiecesTests.cs`; Modify: `Backend/Test/Server.Test/DictatedSetupTests.cs`

**Interfaces:**
- Consumes: `LostFleetRules.TechTilesInReach`, `FederationTokensInReach`, `GrantedMines.IsDue`, `PlayerState.BasicRange`, `OwedMine`.
- Produces:

```csharp
// ShipViewModel
/// <summary>The stack of standard tech tiles on the ship; null without one, and then left out.</summary>
[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
public StandardTechnologyTileStackViewModel TechTiles { get; set; }
/// <summary>The federation token on the ship; null once taken or without one, and then left out.</summary>
[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
public FederationTokenType? FederationToken { get; set; }

// FormFederationInfoViewModel (serialized into AdditionalData with its property names as they are)
/// <summary>The tokens of the ships the player has a shuttle on; null when none, and then left out.</summary>
[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
public List<FederationTokenType> ShipTokens { get; set; }
```

```ts
// ShipDto
/** The stack of standard tech tiles on the ship: absent on the Twilight and in a game set up before the tiles. */
techTiles?: StandardTechnologyTileStackDto;
/** The federation token on the ship: absent once a player took it. */
federationToken?: FederationTokenType;
// FormFederationInfoDto
/** The tokens of the ships the player has a shuttle on: absent when there is none. */
ShipTokens?: FederationTokenType[];
```

  - The player's `NavigationRange` in the view is `state.BasicRange` (today `state.Range`; the same number without the range tile).
  - The choice of a tech tile (`ChooseTechnologyTileDecision` in `GetPendingDecision`): `ClickableStandardTiles` is today's list followed by the tiles of `LostFleetRules.TechTilesInReach(game, player)` the player does not own; `ImmediateMineWith2Steps` is left out outside the action phase of a round (the Itars' Gaia phase).
  - "Form a federation" (`GetFormFederationAction`): it is offered while the supply has a token left **or** `FederationTokensInReach` is not empty (today an empty supply ends it); `ShipTokens` holds those tokens.
  - The moves a player is left with (the `switch` whose `default` throws; a failed `Debug.Assert` stops the whole test process in a Debug build). `case ActionType.ColonizePlanet`: its assert also accepts `GrantedMines.IsDue(player)`. With free steps the existing offer serves (the temporary steps are set; the mine's cost is free through `ColonizationUtils`). With `AnyRange`: every planet of the map the existing rules let the player build on and that they might pay for, whatever its distance, each with no Q.I.C. for the range: `PayablePlanetsToColonize` already takes `reachOf`, a player whose reach is counted instead; give it a copy of the player whose `RangeBoost` covers the map, and offer every hex with `RequiredQics` **null** (`ColonizableHexViewModel.RequiredQics` is an `int?`: do not hand on the 0 of the tuple `PayablePlanetsToColonize` returns, so that the key is left out as for a hex in plain range). Under a due mine the `ColonizePlanet` entry is left out when it would hold no hex, and when the player has no mine left (`!BuildingUtils.HasSpareBuildingsOfType(BuildingType.Mine, player)`): this branch, unlike the one of the main actions, does not check for a spare mine today, and the engine lets a player with 8 mines take the tile, so without the check the server would offer hexes the engine refuses. A new `case ActionType.PassTurn`: `new AvailableActionViewModel { Type = ActionType.PassTurn, Description = "Give up the mine" }` (the robot matches actions by their text: this one must not contain "end turn"). Conversions follow as for every such move.

- [ ] **Step 1: Write the failing tests** (`ShipPiecesTests.cs`; the 2-player game is made as `ExploreSpaceshipTests` makes its game, from `scripts/fixtures/setups/lost-fleet-2p.json`, which now names the pieces: the Twilight `48`, the T F Mars `10` and `50`, the Eclipse `11` and `49`; positions are arranged in storage as that class arranges them):

```csharp
[Fact] public async Task TheShipsShowTheirStackAndTheirToken()
// boardState.ships: the Twilight has federationToken 48 and no "techTiles" key; the T F Mars techTiles {type 10, total 4,
// remaining 4} and federationToken 50; the Eclipse {type 11, total 4, remaining 4} and 49. With the Eclipse's token set
// to null in storage its "federationToken" key is gone
[Fact] public async Task AShipsTileIsOfferedWithAShuttleThereAndAcceptedWhenPosted()
// the active player with a shuttle on the Eclipse and a pending ChooseTechnologyTileDecision (arranged in storage): the
// decision's clickableStandardTiles ends with 11 and holds no 10; posted {Type: ChooseTechnologyTile, TileId: 11,
// Advanced: false} is handled; the view then shows the tile among the player's technologyTiles, navigationRange 2
// (it was 1), the Eclipse's stack remaining 3, and a research step offered in every area the player can advance in.
// Without the shuttle the list holds no 11
[Fact] public async Task TheGivenMineIsOfferedWithItsWayOut()
// a shuttle on the T F Mars, tile 10 posted and its research step posted: the available actions are ColonizePlanet,
// PassTurn with the description "Give up the mine", and Conversions; none of ColonizePlanet's hexes is asteroids or a
// Gaia planet; PassTurn posted is handled and passes the turn. The offer keeps a hex the player might pay for after
// burning power and converting (PayableColonization.MightPay), and such a hex posted without those conversions is
// refused: so, before the hexes are posted, the player is given in storage what pays every offered hex outright (9 ore,
// 4 Q.I.C.), and then every hex, posted on a fresh copy of the game, is handled.
// A player who could pay for no planet is offered PassTurn and Conversions only: no ore, no Q.I.C., no knowledge, no
// credits, areas II and III of their power empty (or a conversion to ore keeps a 3-step planet on offer), and every
// planet in range needing 3 steps (arranged).
// A player with no mine left (Buildings.Mines set to 8 in storage) and plenty of everything is offered PassTurn and
// Conversions only
[Fact] public async Task AShipsTokenIsOfferedAtAFederationAndItsMineReachesTheWholeMap()
// a federation arranged for the active player (structures and power as FederationViewsTests arranges them) and a shuttle
// on the Eclipse: FormFederation's additionalData holds "ShipTokens":[49]; the first suggestion posted with
// SelectedFederationToken 49 is handled; the Eclipse then has no token; the view offers ColonizePlanet with a hex the
// player's range and Q.I.C. do not reach, and no hex has a "requiredQics" key. This offer holds protoplanets (9 ore),
// Gaia planets (1 Q.I.C.) and asteroids (a Gaiaformer): the player is given in storage 9 ore, 1 Q.I.C. and an available
// Gaiaformer, so that every offered hex is paid outright, and then each, posted on a fresh copy, is handled
[Fact] public async Task FormingAFederationIsOfferedWhileOnlyAShipsTokenIsLeft()
// every pile of the supply emptied in storage: with a shuttle on the Eclipse FormFederation is still offered and a
// post with token 49 is handled; without the shuttle it is not offered (as FormFederationIsNotOfferedWithoutATokenInTheSupply)
[Fact] public async Task NothingNewWithoutShipPieces()
// the views of a recorded base game (opening-2p), of the recording opening-solo-lost-fleet (stored before the ships)
// and of this class's game with every ship's TechTiles and FederationToken set to null in storage: no "techTiles",
// "federationToken" or "ShipTokens" key anywhere, and a pending tile choice offers only tiles 0 to 8
```

  In `Server.Test/DictatedSetupTests.cs` one more case of `InDevelopment_AnIllegalSetupIsA400WithItsReason` (or a fact beside it, as that file is built): the fixture's command with its `ships` cut to two entries answers 400 with "each spaceship of the game once".

- [ ] **Step 2:** Run `dotnet test ./Backend/Test/Server.Test/ --filter "FullyQualifiedName~ShipPiecesTests"`: FAIL. **Step 3:** implement. **Step 4:** run `dotnet test ./Backend/Test/Server.Test/` and `cd Frontend/Web && pnpm check`: all PASS (every recording: their ships hold no piece, so no view of theirs changes), 0 errors.
- [ ] **Step 5: Commit**

```bash
git add Backend Frontend/Web/src/lib/dto
git commit -m "feat: the spaceships' tech tiles and federation tokens are shown and offered" -m "The ships' view holds the stack and the token; a tile choice and a federation offer those of the ships the player has a shuttle on; a given mine is offered with the way to give it up." -m "<co-author line>"
```

---

### Task 6: The Ships view shows and takes the pieces

**Commit rule:** commit on `feat/lost-fleet-ship-pieces` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); commits are signed by the repository's configuration: never pass `--no-gpg-sign`.

**Shared machine:** the local database is shared with the owner's other checkout, whose apps may be running on ports 5080 and 3000: never reset the database, never stop the stack, never kill a process you did not start; this checkout's apps run on 5090 (API) and 3010 (website), and the robot takes `WALK_API_URL=http://localhost:5090 WALK_APP_URL=http://localhost:3010`.

**Files:**
- Modify: `Frontend/Web/src/lib/game-page/game-board/ships/Ship.svelte`, `ship-layouts.ts`
- Modify: `Frontend/Web/src/lib/game-page/workflows/rounds-phase/choose-technology-tile.workflow.ts`, `form-federation.workflow.ts`, `generic-action.workflow.ts`; `Frontend/Web/src/lib/game-page/workflows/utils.ts`

**Interfaces:**
- Consumes: `ShipDto.techTiles` / `federationToken`, `FormFederationInfoDto.ShipTokens`, the picture and text maps of Task 1; the existing components `StandardTechnologyTile.svelte` (clickable through `InteractiveElementType.StandardTile` and the tile's number) and `FederationToken.svelte`; the click layer of `scoring-board/FederationTokenStack.svelte` (`InteractiveElementType.FederationToken` and the token's number).
- Produces:
  - `ship-layouts.ts`: per ship `federationToken: { x, y, width }` and, for the three ships with a place, `techTile: { x, y, width }` (the centre and the width in percentages of the picture, as the shuttle spaces are given). Starting values, read from the pictures (the grey panel on the right is the tile's place, the shield under the action spaces the token's), to be corrected in Step 3:

| Ship | Tile: x, y, width | Token: x, y, width |
|---|---|---|
| Twilight | none | 60.3, 77.0, 7.5 |
| Rebellion | 82.0, 50.0, 15.0 | 68.0, 65.5, 8.0 |
| T F Mars | 81.0, 48.5, 15.5 | 67.0, 76.0, 7.5 |
| Eclipse | 78.7, 35.0, 15.0 | 68.5, 73.0, 9.5 |

  - `Ship.svelte`: with `ship.techTiles` and at least one tile left, the `StandardTechnologyTile` of that kind at the tile's place, inside an element with `data-ship-tech-tile="{the tile's number}"`, with the number left drawn small beside it ("×3") and the title `"{the tile's text}: {remaining} of {total} left"`; with `ship.federationToken`, the `FederationToken` picture at the token's place inside an element with `data-ship-federation-token="{the token's number}"` and a click layer that is clickable and selected exactly as a stack of the supply is. Both are animation targets with the keys the research board and the supply use (`animKey.standardStack(type)`, `animKey.fedstack(type)`), so a taken piece flies from the ship when the Ships view is the one shown. A ship without the member draws nothing there.
  - `ChooseTechnologyTileWorkflow`: when one of its clickable standard tiles is on a ship (the ships are passed in by `fromDecision`, which has the game), its first message is `Select technology tile (the Ships view has more)`; otherwise the text stays `Select technology tile`. The click on the ship's tile is the existing `elementSelected` path: nothing else changes in it.
  - `FormFederationWorkflow`, the token step: the clickable tokens are those of the supply with a token left, as today, followed by `this._info.ShipTokens ?? []`; with a ship's token on offer the message is `Select an available Federation token (the Ships view has more)`.
  - `fromRoundsAction`: `case ActionType.PassTurn` gives `new GenericActionWorkflow(action.type, player.raceId!, 'End your turn without building the mine?')`, which posts `{ Type: ActionType.PassTurn }` on Confirm.
  - Nothing is judged on the page: what is clickable comes from the server, and the engine answers a wrong click.

- [ ] **Step 1:** Implement. **Step 2:** `cd Frontend/Web && pnpm check && pnpm build`: 0 errors.
- [ ] **Step 3: Set the percentages on a test page** in the scratch folder: the four ship pictures with a tile on each of the three tile places and a token on each of the four token places; screenshot, read, correct until every tile lies inside its grey panel and every token on its shield.
- [ ] **Step 4: Look at the real page once.** This checkout's apps on ports 5090 and 3010 (the `local-dev` skill). (a) A solo Lost Fleet game created with the fixture (`WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-planets.json WALK_AUTOMA_FACTION=11 WALK_START_HEXES=1-7,3-16 WALK_PREFER=ships STEPS=8 pnpm walk:solo`, the two port variables in front), its Ships tab: three stacks (the Rebellion's 1 ore and 3 knowledge, the T F Mars' mine tile, the Eclipse's range tile) and three tokens where the pictures have their places, nothing clickable. (b) In that game, with a short throwaway Playwright script in the scratch folder, play on by the page until the person has a research lab (two upgrades of the mine on 3-16) and is asked for a tech tile: the status bar says that the Ships view has more; on the Ships tab the tile of a ship with the person's shuttle is clickable and the others are not; take it; choose a research area; when it was the mine tile, the Actions sheet lists "should colonize a planet", "Give up the mine" and "Conversions". (c) A base game: no Ships tab, the tile choice says "Select technology tile". Save `.walk/ships-pieces.png`, `ships-tile-choice.png`, `ships-mine-due.png` and read them. If (b) cannot be reached, say so in the report: Task 7's robot reaches it. Stop what you started.
- [ ] **Step 5: Commit** (`git add Frontend/Web/src`; message `"feat(web): the spaceships' tech tiles and federation tokens on the Ships view"` with the co-author line). If the apps cannot be started: commit Steps 1 to 3 and report that the look is owed.

---

### Task 7: The robot takes a ship's tile, and the recordings

**Commit rule:** commit on `feat/lost-fleet-ship-pieces` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); commits are signed by the repository's configuration: never pass `--no-gpg-sign`.

**Shared machine:** the local database is shared with the owner's other checkout, whose apps may be running on ports 5080 and 3000: never reset the database, never stop the stack, never kill a process you did not start; this checkout's apps run on 5090 (API) and 3010 (website), and the robot takes `WALK_API_URL=http://localhost:5090 WALK_APP_URL=http://localhost:3010`.

**Files:** `scripts/walk/solo.mjs`, `scripts/walk/03-create.mjs`, `.claude/skills/local-dev/SKILL.md`; under `Backend/Test/Server.Test`: the recordings `opening-2p-lost-fleet`, `solo-explore-lost-fleet`, `solo-ship-action-lost-fleet` and `solo-automa-ships-lost-fleet` replaced and `solo-ship-tile-lost-fleet` added, each with its snapshot folders.

**Interfaces — produces:**
- Both scripts, right after a Lost Fleet game is created: the game read back has a `federationToken` (43 to 50) on every ship, all different, and `techTiles` with `total 4` and a type 9 to 11 exactly on the ships other than the Twilight (ship 0), all different; with a setup that names `ships`, the pieces are the named ones; a base game has no `ships` key. Otherwise the script throws, as its other creation checks do.
- `solo.mjs`, in a Lost Fleet game, once when the rounds begin (beside 4c's research board check): on the tab "Ships" the page holds as many `[data-ship-tech-tile]` and `[data-ship-federation-token]` elements as the API lists stacks and tokens; a miss is an ERROR line. Then back to "Map".
- The value `ship-pieces` of `WALK_PREFER` (added to `PREFERENCES`):
  - choosing an action: while the player has a shuttle on a ship whose tile they do not own and "Upgrade" is offered (after "Explore" when `ships` is set and it is offered), the robot chooses the upgrade; it aims at a hex holding its own trading station, else at the first hex offered; among the buildings then offered it presses the command whose text holds "research lab", else "trading station" (the choice between commands is made in a short walk too when this value is set);
  - asked for a tech tile (the status bar holds "Select technology tile") with a ship's tile on offer: it opens the tab "Ships" and clicks the clickable layer inside `[data-ship-tech-tile="<n>"]`, `<n>` being `WALK_SHIP_TILE` when that tile is clickable, else the first clickable one; then confirms, and makes the moves the page asks for with its usual choices (the research area; the given mine, which its preference "colonize" picks before "Give up the mine");
  - asked for a federation token with a ship's token on offer: it opens "Ships" and clicks the clickable layer inside `[data-ship-federation-token]`;
  - at the end it prints `walk:solo: ship pieces: <t> tech tiles, <k> federation tokens, <m> given mines built` (from the API: the player's tiles 9 to 11, their tokens 43 to 50, and the mines built by a move made while "Give up the mine" was among the actions).
- `WALK_EXPECT_SHIP_TILE=1` exits 1 when `<t>` is 0; `WALK_EXPECT_GIVEN_MINE=1` exits 1 when `<m>` is 0.
- `local-dev` ("Recordings and the walk") documents the creation check, the page check, the value, the three variables and the printed line; and, next to `WALK_SETUP`, the setup key `ships`: one entry per ship of the game (`ship`: 0 Twilight, 1 Rebellion, 2 T F Mars, 3 Eclipse; `techTile`: 9, 10 or 11, absent for the Twilight; `federationToken`: 43 to 50), all ships or none.

- [ ] **Step 1:** Change the two scripts and the skill text.
- [ ] **Step 2:** This checkout's apps on ports 5090 and 3010. Run, each with `WALK_API_URL=http://localhost:5090 WALK_APP_URL=http://localhost:3010` in front:

```bash
WALK_EXPANSION=lost-fleet pnpm walk   # game B: its 12 steps of the opening must pass (two of its live checks fail on main too)
WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-planets.json WALK_AUTOMA_FACTION=11 WALK_START_HEXES=1-7,3-16 WALK_PREFER=ships WALK_EXPECT_SHUTTLE=1 STEPS=8 pnpm walk:solo   # game D
WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-planets.json WALK_AUTOMA_FACTION=11 WALK_START_HEXES=1-7,3-16 WALK_PREFER=ships,ship-actions WALK_SHIP_SPACES=2-3,1-2,3-3 WALK_EXPECT_SHUTTLE=1 WALK_EXPECT_SHIP_ACTION=1 WALK_EXPECT_SHIP_FOLLOW_UP=1 STEPS=14 pnpm walk:solo   # game E
WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-planets.json WALK_AUTOMA_FACTION=14 WALK_START_HEXES=1-7,3-16 WALK_EXPECT_AUTOMA_EXPLORED=2 STEPS=30 pnpm walk:solo   # game F
WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-planets.json WALK_AUTOMA_FACTION=11 WALK_START_HEXES=1-7,3-16 WALK_PREFER=ships,ship-pieces WALK_SHIP_TILE=10 WALK_EXPECT_SHUTTLE=1 WALK_EXPECT_SHIP_TILE=1 WALK_EXPECT_GIVEN_MINE=1 STEPS=14 pnpm walk:solo   # game G: a lab, the T F Mars' mine tile, its research step, its mine
WALK_EXPANSION=lost-fleet WALK_FULL=1 WALK_PREFER=ships,ship-actions,ship-pieces,new-planets pnpm walk:solo   # a whole game: must print walk:solo: ENDED; report its count lines
```

  Games B, D, E and F are the commands slice 4c recorded them with (if its `local-dev` text names other variables for them, use those; game F depends on the Automa's deck: run it up to three times as that slice did). Game G: the robot explores the Rebellion and the T F Mars, upgrades to a research lab and takes tile 10 when its shuttle is on the T F Mars; when the walk exits 1 only because the T F Mars was not explored before the lab (the tile taken was the Rebellion's) or because no planet was offered for the mine, run it again, up to three runs, then with `WALK_SHIP_TILE=9` and without `WALK_EXPECT_GIVEN_MINE`; record the first run that passes and say in the report which it was and whether the given mine was built on the page. The whole game is **not** recorded; its `ship pieces` line is reported: a federation token taken from a ship there is the only proof on the page of that click in this part, so say whether it happened (when it did not after two whole games, report it as owed to the robot's full games of slice 9).

  | Game | Recording | |
  |---|---|---|
  | B | `opening-2p-lost-fleet` | replaced |
  | D | `solo-explore-lost-fleet` | replaced |
  | E | `solo-ship-action-lost-fleet` | replaced |
  | F | `solo-automa-ships-lost-fleet` | replaced |
  | G | `solo-ship-tile-lost-fleet` | new |

  The four replaced recordings still pass before this step (their ships hold no piece); they are replaced so that every recorded game with ships is one the present rules set up, with its stacks and tokens in every view.
- [ ] **Step 3:** Replace the four recordings and add the fifth, by the table: for each, delete the old `Recordings/<name>.jsonl.gz` and the snapshot folders of that name (`GameListsTests` keeps one folder per recording and line: an old folder left behind fails the unused-snapshot check), then `pnpm recording:add <game id> <name>` and `UPDATE_SNAPSHOTS=1 dotnet test ./Backend/Test/Server.Test/ --filter "FullyQualifiedName~GameListsTests"`. `git status --short Backend/Test/Server.Test` lists only files of these five names; `dotnet test ./Backend/Test/Server.Test/`: every case passes.
- [ ] **Step 4:** Stop what you started; ports 5090 and 3010 free. **Step 5: Commit** (`git add scripts .claude/skills/local-dev/SKILL.md Backend/Test/Server.Test`; message `"test: the robot takes a spaceship's tech tile, and the Lost Fleet games are recorded again"` with the co-author line). If the apps cannot be started: commit Step 1 only and report that the recordings are owed (the old ones still pass).

---

### Task 8: The checks CI runs

**Commit rule:** commit on `feat/lost-fleet-ship-pieces` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); commits are signed by the repository's configuration: never pass `--no-gpg-sign`.

**Shared machine:** the local database is shared with the owner's other checkout, whose apps may be running on ports 5080 and 3000: never reset the database, never stop the stack, never kill a process you did not start; this checkout's apps run on 5090 (API) and 3010 (website), and the robot takes `WALK_API_URL=http://localhost:5090 WALK_APP_URL=http://localhost:3010`.

- [ ] **Step 1:** `pnpm rules:coverage`: it exits 1 as before this plan; compare its uncovered members with a run on an export of the start commit `5738858` (`git archive` into a scratch folder). No member of `Logic/LostFleet/GrantedMines.cs`, `LostFleetRules.cs`, `Logic/Catalog/GameCatalog.cs`, `Logic/Board/BoardRandomizer.cs`, `Commands/DictatedSetupValidator.cs`, `Logic/Utils/FederationTokenUtils.cs`, `ColonizationUtils.cs`, `OwedMineEffect.cs`, `AcquireTechnologyTileEffect.cs`, `FederationTokenTakenEffect.cs`, `AreaThreePowerTokensGain.cs` or of the handlers this plan changed (the tile choice, the federation, scoring a token again, the mine, the Lost Planet, the end of a turn) may be new in the list without a truthful row in `COVERAGE-EXCEPTIONS.md` (prefer a rule test; a row's reason names the arm and why no rule test reaches it). When this step changed a file, commit before the next step:

```bash
git add Backend/Test/Rules.Test
git commit -m "test: the spaceships' pieces are covered or listed with a true reason" -m "<co-author line>"
```

  With nothing to commit, say so in the report.
- [ ] **Step 2:** With a clean tree, run the `local-ci` skill on the sides the diff selects, with base `5738858` (the commit the controller wrote in the header). It is the last thing run.
- [ ] **Step 3:** Report the `local-ci` table, the coverage comparison, what the robot ran and what it did not (the given mine and a ship's federation token on the page), every test of an earlier slice this plan changed, and the ten author's calls above as still open for the owner.