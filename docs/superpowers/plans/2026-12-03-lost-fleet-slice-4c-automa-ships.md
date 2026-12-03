# The Lost Fleet, slice 4c: the Q.I.C. actions leave the research board, the Automa's ship tiles, the colonization overlay — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A Lost Fleet game created from now on has no Q.I.C. action on its research board; in the solo game the Automa's three spaceship tiles lie there instead, the Automa starts with a shuttle on one ship, explores the others and covers ship action spaces through its "power / Q.I.C. action"; the website draws the colonization overlay (with every player's retired Gaiaformers) and the Automa's tiles; the robot checks both and the Lost Fleet games with ships are recorded again.

**Architecture:** The three `QicActionType` members move to the catalog's `BaseOnly` set, so board creation gives a Lost Fleet game an empty list, and the handler refuses a space the board lacks. The Automa's tiles are **not stored**: a tile lies action side up exactly when the Automa has a shuttle on that ship, and its power tokens are exactly that ship's action tokens of the round (the rulebook always places and removes the two together), so `AutomaShipTiles.Of(game)` reads them from the ships' state that slices 4a and 4b already keep. The Automa's choice gains two step kinds (explore a ship, cover a ship space) after the power actions, in the place the Q.I.C. actions had. The website reads the tiles from one new, optional member of the research board's view.

**Tech Stack:** C# / .NET 11 (Engine, Server, xunit), SvelteKit 5 (`Frontend/Web`), Playwright scripts (`scripts/walk`).

**Spec:** `docs/superpowers/specs/2026-12-02-lost-fleet-expansion-design.md` — "The switch" (the table of sets: *base only*), "New planets" (its last paragraph: the overlay), "The four ships" ("Action: use a ship's action space", last sentence), "The Automa (LF p.11-12)", "Where the remaining pieces show on the website", "Constraints" (Refusals), "Tests and the robot", the paragraph "Slice 4 is built in parts". Rulebook text: `.rulebook/lost-fleet.txt` (git-ignored; `pdftotext -layout ~/Downloads/GP_Exp_Rule_EN_V1_Web.pdf .rulebook/lost-fleet.txt` when missing): LF p.10 "6) Action: Power and Q.I.C. Actions" and "1) Action: Build a Mine", LF p.11 "Changes to the Automa Solo Game", LF p.12 "Power / Q.I.C. Actions". Pictures: `Frontend/Web/static/assets/Resources/Boards/Ships/Automa/*.webp`, `Boards/Overlays/Colonization.webp`. For how the Automa works: `docs/superpowers/plans/2026-11-29-automa-solo.md` and `Backend/Libraries/Engine/Logic/Automa/`.

**Branch:** `feat/lost-fleet-automa-ships`, cut from `feat/lost-fleet-ship-actions` (slice 4b) once that slice is finished. Start commit: `67548cd` (no task creates or switches a branch). The plan was reviewed (Gate 2) on 2026-12-03 and the findings are folded in. Its pull request will target `epic/implement-lost-fleet`, never `main`; nothing is pushed and no pull request is opened by this plan. The `dev-flow` skill still names `develop/upgrade`: that branch is retired, ignore those lines.

**What slice 4b leaves, which this plan builds on** (read the code, it is the authority): `ShipState.UsedActions` (the spaces 1 to 3 covered this round, emptied in `GameManager.PerformUpkeep`), `ShipActions` (the twelve spaces with their costs), `ShipActionAction { Ship, Space }` and its handler (refuses a covered space with "already used this round"), `ActionSpaceKind.Ship` (a move event's `SpaceId` is `(int)ship * 10 + space`), `ShipViewModel.UsedActions` / `ShipDto.usedActions`, the action tokens drawn on the Ships view, the recording `solo-ship-action-lost-fleet`. If 4b ended with recordings owed, Task 6 of this plan makes them.

## Global Constraints

- Enums are stored and sent as numbers and `Frontend/Web/src/lib/dto/enums.ts` mirrors them by order: new members are appended, never inserted. This plan adds no enum member.
- **Nothing new is written for a base game.** This plan adds **no stored member** (the Automa's tiles are read from the ships). The one new view member is nullable and carries `[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]`; on the website it is optional (`?:`). `Backend/Test/Engine.Test/DataAccess/StoredMembers.baseline.txt` is never edited.
- A base game keeps its three Q.I.C. actions and its Automa plays exactly as before: the base rule tests, `Engine.Test/Logic/Automa/*`, the base recordings and their snapshots stay green and are not edited.
- **The board is the truth, not the catalog.** The catalog decides what a *new* game is set up with. A stored Lost Fleet game whose research board still lists Q.I.C. action spaces (every game created before this part: the recordings) keeps them, offers them and accepts them, and has **no** Automa tile. So every existing recording passes through every task; Task 6 then replaces the three that have ships with games created by the new rules. The recordings `opening-solo-lost-fleet` and `solo-asteroid-lost-fleet` are never touched.
- A task that touches a view model or what the views offer follows the `api-contract` skill: both sides in that task's commit.
- A move that is not allowed is refused the engine's usual way (handled false, a message), never by an exception. The Automa's planning never throws for a board without ships, without Q.I.C. actions, or with every option covered.
- **The local database is shared with the owner's other checkout, whose apps may be running on ports 5080 and 3000.** Never reset the database, never stop the stack, never kill a process this session did not start. This plan adds no migration. Robot runs use this checkout's apps on ports 5090 and 3010 (the `local-dev` skill, "Recordings and the walk").
- A task's own check is the narrow command its steps name. Nobody runs the `local-ci` skill before the last task.
- Every commit is made on `feat/lost-fleet-automa-ships`; its message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below). Commits are signed by the repository's configuration: never pass `--no-gpg-sign`.
- Rule tests: one row of `Backend/Test/Rules.Test/CHECKLIST.md` per rule, in the table `### Ships`; new ids continue after its last row, which is LF-SHIP-32 since slice 4b's extra task (the mine after the T F Mars' terraforming step): this plan's new rows are LF-SHIP-33 to 37. Should the table end later still when a task starts, shift them by the same amount and say so in the report. Expected values come from the rulebook (`LF p.N`) and the pictures (`LF art Boards/Ships/Automa`), never from the engine; tests in `Backend/Test/Rules.Test/LostFleet/` with `[Trait("Rule", id)]`; a test that is not a rule carries `[Trait("Kind", "Other")]`. Games come from `RuleGame.StartLostFleet(...)` (2 players: the Twilight on `I1-0`, the T F Mars on `I3-0`, the Eclipse on `I5-0`) and `RuleGame.StartLostFleetSolo(person, automa)` (the Rebellion in place of the Twilight; the person is `P1`), arranged with the scenario shortcuts; a shuttle is put on a ship with `EditGame`. Never call `BoardShape` on a Lost Fleet map.
- Shell commands run from the repository root unless a step says otherwise. C# files use tabs. Comments say why, in plain English.

## The rules of this part (LF p.10-12; LF art Boards/Ships/Automa, Boards/Overlays/Colonization.webp)

**Q.I.C. actions (LF p.10).** "The Q.I.C. actions on the Research board are covered and thus cannot be used." With 2 players the colonization overlay tile covers them; it explains the two new planets and holds the Gaiaformers used up on asteroids ("this spot has no limit").

**The Automa's tiles (LF p.11).** In the solo game the overlay lies near the board and the three Automa spaceship tiles cover the Q.I.C. actions instead, left to right **Rebellion, Eclipse, T F Mars** (the small logos on each tile's picture name its neighbours). One tile, at random, starts action side up "to show that the Automa has already explored this spaceship"; the other two start spaceship side up. The Automa has 3 Exploration Shuttles. The action side shows three spaces in the ship's own order and colours (green Q.I.C., purple power, then blue knowledge on the Rebellion or yellow credits on the Eclipse and the T F Mars): they are the ship's action spaces 1, 2, 3.

**The Automa's "power / Q.I.C. action" (LF p.12).** Its options, counted left to right as they lie: every power action of the research board not covered by an action token (as in the base game), then, tile by tile, a tile on its spaceship side (1 option) or each space of a tile on its action side not covered by a power token (0 to 3 options). The support card's number and direction pick one, as in the base game.

| Option taken | What happens |
|---|---|
| a power action | as in the base game: an action token, no benefit |
| a tile on its spaceship side | the Automa explores that spaceship at no cost: one of its shuttles goes on the ship, the tile is turned to its action side, and the spaces of that ship already used this round are covered on the tile at once |
| a space on an action side | the space is covered by a power token; "if there is a neighboring space to the left of it on the same Spaceship tile and it is still empty", that one is covered too; action tokens go on the matching space(s) of the ship; no benefit |

"Whenever the Automa or you use an action on a spaceship, mark the corresponding space on the Automa Spaceship tile with a power token." At the end of the round the action tokens and the power tokens are removed.

The two pictured examples, used as expected values: LF p.11, the T F Mars tile action side up and nothing covered: "4 from the right" explores the **Eclipse** (the T F Mars' three spaces are 1 to 3 from the right, the Eclipse 4, the Rebellion 5). LF p.12, the Rebellion spaceship side up, the Eclipse action side up with nothing covered, the T F Mars' three spaces covered: "3 from the right" takes **the Q.I.C. action of the Eclipse** (its space 1).

**What follows from the two rules together (the design):** a tile's side is "the Automa has a shuttle on that ship", and its power tokens are that ship's `UsedActions`. Nothing is stored for the tiles; the spec's list of the ships' state says so since this plan (its line "in a solo game, the three Automa ship tiles").

**Author's calls** (the rulebook is silent). **For the owner to confirm:**
1. At setup the Automa's shuttle stands on **shuttle space 1** of the ship whose tile starts action side up (the rulebook only says the tile shows that the Automa "has already explored" it; the spec gives it the shuttle). A person who explores that ship later is therefore not the first: their shuttle goes on space 2 and charges its 2 power.
2. The Automa explores with **no range check**, pays nothing and charges no power, on whichever shuttle space is the lowest free one ("at no cost"; the Automa never gains a benefit).
3. Only the space **directly** to the left is covered with the one the Automa takes (space 3 covers 2, space 2 covers 1; space 3 never covers 1).
4. A Lost Fleet game **created before this part** (its board still lists Q.I.C. action spaces) keeps them and gets no Automa tile: stored games are not changed (the app has no users; the recordings are such games).
5. In the solo game the colonization overlay is drawn **under the research board's Q.I.C. corner**, as wide as the three Q.I.C. spaces (the rulebook: "near the gameboard").
6. A posted Q.I.C. action for a space the board does not have is refused with **"The research board has no such Q.I.C. action."** (a Lost Fleet game, or an unknown action id in any game).

The owner's settled rulings stand and are not re-asked: in a solo game the person has 2 shuttles; exploring is refused with fewer VP than it costs.

Not in this part: the ships' standard tech tiles and federation tokens (4d); the Automa's tiebreaks for the new final scoring tiles and its starting VP by difficulty (slice 8).

## Review Focus

1. A Lost Fleet game stored before this part plays on unchanged: its Q.I.C. actions are offered and accepted, it has no Automa tile, every existing recording passes after every task. Tests in Tasks 1, 2 and 4.
2. The Automa never throws and never stalls on its power / Q.I.C. action: every power action and every tile space covered gives "no power or Q.I.C. action left"; a board without ships or a base game chooses exactly as before. Tests in Task 3; `Engine.Test/Logic/Automa` unchanged.
3. What the Automa covers is refused to the person for the rest of the round, what the person uses is no option of the Automa, both are free again next round, and a rollback over an Automa turn restores shuttles and tokens. Tests in Tasks 2 and 3.
4. A posted Q.I.C. action in a Lost Fleet game, or with an unknown id, is a clean refusal through the route, never a 5xx; the view offers none. Tests in Tasks 1 and 4.
5. The research board of the website with an empty Q.I.C. list: nothing overlaps, nothing is clickable where the overlay or the tiles lie, and a base game's board is pixel-for-pixel what it was. Looked at in Task 5, checked by the robot in Task 6.

---

### Task 1: The Q.I.C. actions leave the research board of a Lost Fleet game

**Commit rule:** commit on `feat/lost-fleet-automa-ships` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); commits are signed by the repository's configuration: never pass `--no-gpg-sign`.

**Files:**
- Modify: `Backend/Libraries/Engine/Enums/QicActionType.cs`, `Backend/Libraries/Engine/Logic/ActionHandlers/Rounds/QicActionHandler.cs`
- Modify: `Backend/Test/Rules.Test/CHECKLIST.md`; Create: `Backend/Test/Rules.Test/LostFleet/CoveredQicActionsTests.cs`

**Interfaces — produces:**
- The three members of `QicActionType` carry `[ComponentSet(ComponentSet.BaseOnly)]`. `BoardRandomizer` already asks `GameCatalog.InPlay<QicActionType>(expansion)`: a new Lost Fleet game's `ResearchBoard.QicActions` is an empty array, a base game's has its three. Nothing else is changed to make that so.
- `QicActionHandler.Validate`: the space is looked up on the board with `SingleOrDefault` (today `Single` throws on a board without it). No such space: `(false, "The research board has no such Q.I.C. action.")`, checked before anything reads the action's cost attribute. A space that is there but covered keeps today's message `"The selected action is not available"`. The handler does not ask whether the game is a Lost Fleet game.
- Until Task 3 the Automa of a new solo Lost Fleet game has only the power actions as options: expected for one commit.

- [ ] **Step 0:** Make the rulebook text when `.rulebook/lost-fleet.txt` is missing (the command in the header).
- [ ] **Step 1: Checklist.** In "### Ships" change the status of LF-SHIP-30 ("In a Lost Fleet game the Q.I.C. actions of the research board are covered and cannot be used | LF p.10") from `not-implemented` to `tested`.
- [ ] **Step 2: Write the failing tests** (`CoveredQicActionsTests.cs`; `StartLostFleet` and `Start` always take their two races, which are the dictated factions: `Race.Terrans, Race.Xenos` here):

```csharp
[Fact][Trait("Rule", "LF-SHIP-30")] public void ALostFleetGameHasNoQicActionOnItsResearchBoard()
// RuleGame.StartLostFleet(Race.Terrans, Race.Xenos) and RuleGame.StartLostFleetSolo(Race.Terrans, Race.Itars):
// ResearchBoard.QicActions is empty, PowerActions has its 7; RuleGame.Start(Race.Terrans, Race.Xenos), a base game:
// 3 Q.I.C. actions. GameCatalog.InPlay<QicActionType>: empty for LostFleet, 3 for None
[Theory][Trait("Rule", "LF-SHIP-30")]
[InlineData(QicActionType.GainTechnologyTile)] [InlineData(QicActionType.RescoreFederationBonus)] [InlineData(QicActionType.GainPointsPerPlanetTypes)]
public void APostedQicActionIsRefusedInALostFleetGame(QicActionType action)
// round 1 of RuleGame.StartLostFleet(Race.Terrans, Race.Xenos).SkipSetupWithDefaults(), the Terrans given 4 Q.I.C.: refused cleanly (Refusal.Clean), the message contains
// "no such Q.I.C. action", the player's Q.I.C. and VP are unchanged
[Fact][Trait("Kind", "Other")] public void AnUnknownQicActionIsRefusedInABaseGame()
// (QicActionType)99 in RuleGame.Start(Race.Terrans, Race.Xenos).SkipSetupWithDefaults(): refused cleanly with "no such Q.I.C. action" (today it throws)
[Fact][Trait("Kind", "Other")] public void ABoardThatStillListsItsQicActionsKeepsThem()
// author's call 4: a Lost Fleet game whose stored board holds the three spaces (EditGame sets ResearchBoard.QicActions
// to the three types, available, as a game created before this part has them): the 2-Q.I.C. action is accepted and
// gives 3 VP and 1 per planet type colonized (RB: ACT-POWERQIC-19's values); the other player is then refused it with
// "not available"
[Fact][Trait("Kind", "Other")] public void ARoundEndsOnABoardWithoutQicActions()
// RuleGame.StartLostFleet(Race.Terrans, Race.Xenos).SkipSetupWithDefaults(): a power action is used, SkipToRound(2) does not throw and that power
// action is free again
```

- [ ] **Step 3:** Run `dotnet test ./Backend/Test/Rules.Test/ --filter "FullyQualifiedName~CoveredQicActionsTests"`: FAIL (three Q.I.C. actions on the Lost Fleet board; an exception for the unknown id).
- [ ] **Step 4:** Implement.
- [ ] **Step 5:** Run `dotnet test ./Backend/Test/Rules.Test/ --filter "Status!=KnownBug"`, `dotnet test ./Backend/Test/Engine.Test/ --filter "Category!=LocalSupabase"`, `dotnet test ./Backend/Test/Server.Test/`: all PASS, every recording included (their stored boards keep their Q.I.C. spaces). A Lost Fleet test of an earlier slice that used a research-board Q.I.C. action on a new game now fails: move it to a ship's Q.I.C. action or to a base game, whichever keeps its rule, and name it in the report.
- [ ] **Step 6: Commit**

```bash
git add Backend
git commit -m "feat(engine): no Q.I.C. action on the research board of a Lost Fleet game" -m "The three actions are base-only in the catalog, so a new Lost Fleet board has none; a posted action for a space the board lacks is refused. A stored board that still lists them keeps them." -m "<co-author line>"
```

---

### Task 2: The Automa's three spaceship tiles and its first shuttle

**Commit rule:** commit on `feat/lost-fleet-automa-ships` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); commits are signed by the repository's configuration: never pass `--no-gpg-sign`.

**Files:**
- Modify: `Backend/Libraries/Engine/Commands/DictatedSetup.cs`, `Backend/Libraries/Engine/Commands/DictatedSetupValidator.cs`, `Backend/Libraries/Engine/Logic/Board/BoardRandomizer.cs` (`RandomizeShips`)
- Create: `Backend/Libraries/Engine/Logic/Automa/AutomaShipTiles.cs`
- Modify: `scripts/fixtures/setups/lost-fleet-solo-planets.json` (add `"automaShip":3`)
- Modify: `Backend/Test/Rules.Test/Scenario/RuleGame.cs` (`StartLostFleetSolo`), `Backend/Test/Rules.Test/LostFleet/ShipsSetupTests.cs`, `Backend/Test/Rules.Test/Variants/DictatedSetupTests.cs`, `Backend/Test/Rules.Test/CHECKLIST.md`; Create: `Backend/Test/Rules.Test/LostFleet/AutomaShipTilesTests.cs`

**Interfaces:**
- Consumes: Task 1 (a new Lost Fleet board has no Q.I.C. action); 4b's `ShipState.UsedActions` and `ShipActionAction`.
- Produces:

```csharp
// Commands/DictatedSetup.cs — never stored, so no attribute
/// <summary>The spaceship the Automa has explored at the start (its tile lies action side up). A solo Lost Fleet game only.</summary>
public Spaceship? AutomaShip { get; set; }

// DictatedSetupValidator.Validate, after the map:
//   not a Lost Fleet game, or no Automa:                      "A dictated Automa ship needs a solo Lost Fleet game."
//   not one of MapService.ShapeDataOf(MapShape.LostFleet1P).Interspace.Ships (names), an undefined value included:
//                                                             $"{ship} is not a spaceship of the solo game."

// BoardRandomizer.RandomizeShips: in a solo game with ships, one more line of setup (LF p.11):
//   new ShuttleOnShip { PlayerId = PlayerInGame.AutomaId, Space = 1 } on _setup?.AutomaShip, else on one of the game's
//   ships drawn at random (the engine's ThreadSafeRandom). A game with other players gets none.

// Logic/Automa/AutomaShipTiles.cs
/// <summary>One Automa spaceship tile (LF p.11): Marked holds the covered spaces (1 to 3) of an action side, in order; empty on a spaceship side.</summary>
public sealed record AutomaShipTile(Spaceship Ship, bool ActionSide, IReadOnlyList<int> Marked);
public static class AutomaShipTiles
{
	/// <summary>Left to right over the research board's Q.I.C. spaces: Rebellion, Eclipse, T F Mars (LF p.11).</summary>
	public static IReadOnlyList<Spaceship> Order { get; }
	/// <summary>
	/// The tiles of a solo game with ships whose research board has no Q.I.C. action, in Order; empty for every other
	/// game. Pure: it never changes the game and never throws.
	/// </summary>
	public static IReadOnlyList<AutomaShipTile> Of(GaiaProjectGame game);
}

// Rules.Test: RuleGame.StartLostFleetSolo(Race person, Race automa, Spaceship automaShip = Spaceship.Eclipse)
//   passes the ship as DictatedSetup.AutomaShip, so every rule test knows where the Automa's shuttle is
```

  `Of`: a tile's `ActionSide` is "the Automa has a shuttle on that ship"; `Marked` is that ship's `UsedActions`, sorted, when the tile is action side up. Ships that are not in play give no tile.

- [ ] **Step 1: Checklist.** In "### Ships" set LF-SHIP-31 ("In the solo game a spaceship action the person uses is marked on the Automa's spaceship tile | LF p.11") to `tested` and add (the ids continue the table, whose last row is LF-SHIP-32, a rule of slice 4b: if it ends later, shift the new ids and say so in the report):

```markdown
| LF-SHIP-33 | In the solo game the Automa's three spaceship tiles lie on the research board's Q.I.C. actions in the order Rebellion, Eclipse, T F Mars; one of them, drawn at random, lies action side up and the Automa has a shuttle on that spaceship | LF p.11; LF art Boards/Ships/Automa | tested |
| LF-SHIP-34 | At the end of the round the power tokens leave the Automa's spaceship tiles together with the action tokens | LF p.12 | tested |
```

- [ ] **Step 2: Write the failing tests** (`AutomaShipTilesTests.cs`; the class summary says: the person is P1 and Terrans, the Automa Itars, on the solo board; the Automa's shuttle is on the Eclipse unless a test names another ship):

```csharp
[Fact][Trait("Rule", "LF-SHIP-33")] public void TheTilesLieInTheirOrderWithOneActionSideUp()
// StartLostFleetSolo(Terrans, Itars): AutomaShipTiles.Of gives Rebellion (spaceship side), Eclipse (action side, no
// mark), T F Mars (spaceship side), in that order; the Automa's one shuttle is on the Eclipse, space 1; its shuttles
// left are 2, the person's 2. With automaShip TFMars: the T F Mars' tile is the action side, the shuttle is there
[Fact][Trait("Rule", "LF-SHIP-33")] public void ARandomSoloGamePutsTheAutomaOnOneOfItsThreeShips()
// 60 solo Lost Fleet games created without a setup (RuleGame.Create with a solo command): each has exactly one Automa
// shuttle, on space 1 of a ship in play, exactly one tile action side up, the tiles always in the order Rebellion,
// Eclipse, T F Mars; over the 60 games each of the three ships is drawn at least once
[Fact][Trait("Rule", "LF-SHIP-06")] public void APersonArrivingAfterTheAutomaChargesThePowerOfSpaceTwo()
// author's call 1: the person, with a mine placed next to the Eclipse's hex I5-0 (PlaceBuilding, as ExploreSpaceshipTests'
// NextToTheEclipse does) and 10 VP, explores it: their shuttle is on space 2, 5 VP are paid and 2 power are charged
// (two tokens move from area I to area II)
[Fact][Trait("Rule", "LF-SHIP-31")] public void AShipActionThePersonUsesIsMarkedOnTheAutomasTile()
// the person with a shuttle on the Eclipse (EditGame, space 2) and 2 Q.I.C. uses its space 1: the Eclipse tile's Marked
// is [1]. On a tile that is spaceship side up nothing is marked: the person with a shuttle on the Rebellion and 2
// knowledge uses its space 3: the Rebellion tile is still the spaceship side with no mark (LF p.12: the marks arrive
// when the Automa explores; Task 3 tests that)
[Fact][Trait("Rule", "LF-SHIP-34")] public void TheMarksLeaveAtTheEndOfTheRound()
// after the Eclipse's space 1 was used in round 1: SkipToRound(2), the Eclipse tile is still action side up and has no mark
[Fact][Trait("Kind", "Other")] public void OnlyASoloGameWithShipsAndNoQicActionHasTiles()
// Of is empty for: a base solo game; a 2-player Lost Fleet game; a solo Lost Fleet game whose board still lists its
// three Q.I.C. actions (EditGame puts them back: author's call 4); a solo Lost Fleet game with BoardState.LostFleet null
// (a game stored before the ships). None throws. A 2-player Lost Fleet game has no shuttle on any ship at its start
```

  In `DictatedSetupTests.cs` the theory `AnIllegalSetupIsRefusedWithItsReason` gains a `players` column: it creates 2 seats today (`Create(setup, options)` with its default), and a solo row would be refused first with "The Automa only plays solo games.", before the setup is judged. The rows of `IllegalSetups` become `{ name, setup, options, players, reason }`, the theory passes `players` to `Create(setup, options, players)`, and every existing row gets 2. Three new rows: an Automa ship in a 2-player Lost Fleet game (`LostFleetOptions()`, players 2) and in a base solo game (`Options()` with `Automa = new AutomaOptions()`, players 1), both with the reason "needs a solo Lost Fleet game"; `Spaceship.Twilight` in a solo Lost Fleet game (`SoloLostFleetOptions()`, players 1) with "Twilight is not a spaceship of the solo game.". In `ShipsSetupTests.cs` two expectations change with the rule: the solo game starts with 1 shuttle on its ships (the Automa's, on the Eclipse) and the Automa has 2 of its 3 shuttles left.

- [ ] **Step 3:** Run `dotnet test ./Backend/Test/Rules.Test/ --filter "FullyQualifiedName~AutomaShipTilesTests"`: FAIL (compile error).
- [ ] **Step 4:** Implement.
- [ ] **Step 5:** Run `dotnet test ./Backend/Test/Rules.Test/ --filter "Status!=KnownBug"`, `dotnet test ./Backend/Test/Engine.Test/ --filter "Category!=LocalSupabase"`, `dotnet test ./Backend/Test/Server.Test/`: all PASS. A test of an earlier slice that arranges the person as the first shuttle on the Eclipse of a solo game now meets the Automa's: give that game another `automaShip`, do not weaken the test.
- [ ] **Step 6: Commit**

```bash
git add Backend scripts/fixtures/setups/lost-fleet-solo-planets.json
git commit -m "feat(engine): the Automa's spaceship tiles and its first shuttle" -m "A solo Lost Fleet game starts with the Automa's shuttle on one ship, drawn at random or dictated. The three tiles are read from the ships: a tile is action side up when the Automa has a shuttle there, and its marks are the ship's action tokens." -m "<co-author line>"
```

---

### Task 3: The Automa's power / Q.I.C. action with its tiles

**Commit rule:** commit on `feat/lost-fleet-automa-ships` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); commits are signed by the repository's configuration: never pass `--no-gpg-sign`.

**Files:**
- Modify: `Backend/Libraries/Engine/Logic/Automa/AutomaSteps.cs`, `AutomaChoices.cs` (`ChoosePowerQic`), `AutomaStepApplier.cs`, `AutomaPlanner.cs` (`Describe`, a method of its private nested class `Turn`)
- Modify: `Backend/Libraries/Engine/Logic/LostFleet/LostFleetRules.cs`, `ShipActions.cs` (the two names below)
- Modify: `Backend/Test/Rules.Test/CHECKLIST.md`; Create: `Backend/Test/Rules.Test/LostFleet/AutomaShipActionTests.cs`
- Modify: `Backend/Test/Rules.Test/LostFleet/ShipActionTests.cs` (`ARollbackReplaysAShipAction`), and any other solo test the paragraph "Earlier solo tests" below finds

**Interfaces:**
- Consumes: Task 2 (`AutomaShipTiles.Of`, `StartLostFleetSolo(person, automa, automaShip)`).
- Produces:

```csharp
// AutomaSteps.cs
public sealed record ExploreShipStep(Spaceship Ship) : AutomaStep;
/// <summary>Space is 1 to 3; AlsoCovers is the space directly to its left when that one was still free, else null (LF p.12).</summary>
public sealed record ShipSpaceStep(Spaceship Ship, int Space, int? AlsoCovers) : AutomaStep;

// AutomaChoices: the return type widens, the name and parameters stay
public static AutomaStep ChoosePowerQic(GaiaProjectGame game, DecisionCard support);

// LostFleetRules: the ship's name in a sentence: "Twilight", "Rebellion", "T F Mars", "Eclipse"
public static string Name(Spaceship ship);
// ShipActions: what a space is paid with, as the rulebook names the action: "Q.I.C." (a Q.I.C. cost), "power" (power in
// its cost), "knowledge", "credit"
public static string Kind(Spaceship ship, int space);
```

  - `ChoosePowerQic`: the options are today's list (free power actions by type, then the board's free Q.I.C. actions by type) followed by, for each tile of `AutomaShipTiles.Of(game)` in its order: a spaceship side gives one `ExploreShipStep`; an action side gives one `ShipSpaceStep` per space 1, 2, 3 that is not in `Marked`, with `AlsoCovers = space - 1` when that space exists and is not marked. `AutomaSelection.NumberedIndex` picks as today. A game without tiles builds exactly today's list.
  - `AutomaStepApplier.Apply`: `ExploreShipStep` adds `ShuttleOnShip { PlayerId = AutomaId, Space = LostFleetRules.LowestFreeSpace(shipState) }` (`LowestFreeSpace` takes the `ShipState`, which is `LostFleetRules.Ship(game, step.Ship)`) and records `MoveEventKind.ShuttlePlaced` with the ship's hex id (as `ShuttlePlacedEffect` does), nothing else: no VP, no power, no log line of its own. `ShipSpaceStep` adds `Space`, then `AlsoCovers` when set, to the ship's `UsedActions` and records one `MoveEventKind.ActionSpaceUsed` each (`Space = ActionSpaceKind.Ship`, `SpaceId = (int)ship * 10 + space`), the chosen space first. Events are recorded only with an action id, as for the other steps.
  - `Describe` of `AutomaPlanner`'s private nested class `Turn` (the summary the log shows): `"explores the {Name}"`; `"takes the {Kind} action of the {Name}"`, followed by `" and covers its {Kind of AlsoCovers} action"` when set. `NothingDone` keeps its text. The Xenos' second power / Q.I.C. action and the factions' `PowerQic` steps need no change: they call `ChoosePowerQic` on the board the step before left.
  - `AutomaTurnActionHandler` is not changed: it applies the plan's steps and offers the person power only for a build.

  **Earlier solo tests, made deterministic in this task's commit.** From this task on, any Automa turn of a solo Lost Fleet game can explore a ship or cover its spaces, from a deck shuffled at creation; slice 4b's tests were flaky once already for the same cause (the Automa's random turn after a turn end). Find the exposed tests: `rg -n "StartLostFleetSolo|LostFleetSolo\(" Backend/Test`, and read each use: a test is exposed when the Automa takes a turn (the person ends a turn or passes) before a later move of the person on a ship. As the code stood on 2026-12-03:
  - `ShipActionTests.ARollbackReplaysAShipAction` (through `Solo()`: an Itars Automa): the Terrans explore the Rebellion, end the turn, then use its space 3. The Itars' faction action is two power / Q.I.C. steps, so that one Automa turn can explore the Rebellion and cover its space 3 (cards 13 and 5 are starting cards: a few runs in a hundred), and the Terrans' move is refused. Give this test its own game, `RuleGame.StartLostFleetSolo(Race.Terrans, Race.HadschHallas).SkipSetupWithDefaults()`: the Hadsch Hallas' faction action has no power / Q.I.C. step and they take no second one, so with at most one such step a turn and the Automa's first shuttle on the Eclipse, the single Automa turn between the two moves can at most explore the Rebellion, never cover a space of it. It is a rollback test: no `EditGame`. Only the Automa's faction changes: its moves and its comparison with the game after the Automa's turn (slice 4b's own fix for its flakiness) stay as they are; the Automa's second turn, after the ship action, changes nothing the Terrans still do. Say why in its comment.
  - The other solo tests of `ShipActionTests` and `ShipActionTargetTests` put the person's shuttle with `WithShuttle` and use the space in the same turn (no Automa turn in between), or only arrange and refuse: nothing to change, and their `Solo()` helpers stay as they are.
  - `Engine.Test`, `SoloCreationTests.TheAutomaPlaysTwoRoundsOnTheLostFleetMap` (20 random games in which the person only passes): it cannot collide and is not edited; from this task it also proves that no tile option throws on a random board, so Step 5 runs it.
  - A solo test slice 4b added after this plan was written (its `Server.Test` `ShipActionTests`, anything the grep shows): read it the same way. A test that needs an Automa turn between two ship moves of the person gets a Hadsch Hallas Automa as above; when it does no rollback it may instead arrange the round's deck with `EditGame` to cards without a power / Q.I.C. action (1, 2, 10, 11 upgrade; 3, 7, 15, 17 research).

  Name every test you changed in the report.

- [ ] **Step 1: Checklist.** In "### Ships" set LF-SHIP-14 ("The Automa explores a spaceship through its spaceship tiles, at no cost | LF p.11") to `tested` and add (continuing after Task 2's rows, shifted like them if they were):

```markdown
| LF-SHIP-35 | The Automa's "power / Q.I.C. action" counts as options the uncovered power actions of the research board, each of its spaceship tiles with the spaceship side up, and each uncovered space of a tile with the action side up | LF p.11; LF p.12 | tested |
| LF-SHIP-36 | When the Automa explores a spaceship its tile is turned to the action side, and the spaces of that spaceship already used this round are covered on it at once | LF p.12 | tested |
| LF-SHIP-37 | A space the Automa takes on a tile's action side is covered, together with the space to its left on the same tile when that one is still empty; action tokens cover the matching spaces of the spaceship; the Automa gains nothing | LF p.12 | tested |
```

- [ ] **Step 2: Write the failing tests** (`AutomaShipActionTests.cs`; games are `StartLostFleetSolo(Race.Terrans, Race.Itars, <ship>).SkipSetupWithDefaults()`; "N from the right" is a card whose `Count` is N and whose `CountDirection` is `Left`: card 12 is 1, card 14 is 3, card 4 is 4, card 5 is 5; card 16 is "3 from the left"):

```csharp
[Fact][Trait("Rule", "LF-SHIP-35")] public void TheTilesCountAfterThePowerActions()
// LF p.11's picture: the Automa on the T F Mars, nothing covered. ChoosePowerQic with card 4 ("4 from the right") is
// ExploreShipStep(Eclipse); card 5 is ExploreShipStep(Rebellion); card 12 is ShipSpaceStep(TFMars, 3, AlsoCovers 2);
// card 14 is ShipSpaceStep(TFMars, 1, null); card 16 ("3 from the left") is the third power action,
// PowerQicStep(Gain2Ores, null)
[Fact][Trait("Rule", "LF-SHIP-35")] public void OnlyUncoveredSpacesOfAnActionSideCount()
// LF p.12's picture: the Automa on the T F Mars and (EditGame) on the Eclipse, the T F Mars' spaces 1, 2 and 3 used:
// card 14 ("3 from the right") is ShipSpaceStep(Eclipse, 1, null), the Eclipse's Q.I.C. action; card 4 is
// ExploreShipStep(Rebellion). A space the person used is no option either: with the Eclipse's space 3 used by the person,
// card 12 ("1 from the right") is ShipSpaceStep(Eclipse, 2, AlsoCovers 1)
[Fact][Trait("Rule", "LF-SHIP-14")] public void TheAutomaExploresForFree()
// the step applied as an Automa turn applies it (EditGame: AutomaStepApplier.Apply(game, new ExploreShipStep(Rebellion),
// actionId: 1)): the Automa's shuttle is on the Rebellion's space 1, its VP and its power areas are unchanged, it has 1
// shuttle left; with the person's shuttle already on the Rebellion's space 1 the Automa's is on space 2 and it still
// gains nothing; no range is asked (the Automa's mines are not moved near the ship)
[Fact][Trait("Rule", "LF-SHIP-36")] public void TheTileIsTurnedAndShowsWhatWasUsedThisRound()
// the Automa on the T F Mars; the person, with a shuttle on the Rebellion, has used its space 3 this round; the Automa
// explores the Rebellion (the step applied): its tile is action side up with Marked [3] at once. The options are then,
// left to right: the 7 power actions, Rebellion 1, Rebellion 2, the Eclipse (spaceship side), T F Mars 1, 2, 3; so
// card 5 ("5 from the right") is ShipSpaceStep(Rebellion, 2, AlsoCovers 1), not the Rebellion's covered space 3
[Fact][Trait("Rule", "LF-SHIP-37")] public void ASpaceTheAutomaTakesIsCoveredWithItsFreeLeftNeighbour()
// Apply(ShipSpaceStep(Eclipse, 3, 2)): the Eclipse's UsedActions hold 2 and 3; the person, with a shuttle on the Eclipse
// and the resources, is refused its spaces 2 and 3 cleanly ("already used this round") and accepted on space 1; the
// Automa's VP, resources and research levels are unchanged. With space 2 already used, the option for space 3 has
// AlsoCovers null; the option for space 1 never has one; space 3 never covers space 1 (author's call 3)
[Fact][Trait("Kind", "Other")] public void AWholeAutomaTurnExploresThroughATile()
// the Automa on the T F Mars; its round deck arranged to start with card 4 then card 12 (Decks[0].Cards = 4, 12, then
// the rest without those two; Drawn 0: the first turn's action card is the second card, its support card the first).
// The person takes the power action "2 power tokens" (a PowerAction with ActionId Gain2PowerTokens; 3 tokens in area
// III arranged) and ends the turn with PassTurnAction: the Automa has
// played, its shuttle is on the Eclipse, it gained card 12's 3 VP and nothing else, the last action's summary is
// "plays card 12 with support card 4: explores the Eclipse", the turn is the person's again
[Fact][Trait("Kind", "Other")] public void TheXenosAutomaTakesItsSecondOptionOnTheBoardTheFirstLeft()
// StartLostFleetSolo(Terrans, Xenos, TFMars): AutomaPlanner.PlanCardTurn(game, card 12, card 4) has the steps
// ExploreShipStep(Eclipse) then ShipSpaceStep(Eclipse, 3, 2) (after the first, "4 from the right" is the Eclipse's
// third space), the summary "explores the Eclipse, then takes the credit action of the Eclipse and covers its power
// action", and the game passed in is unchanged (no Automa shuttle on the Eclipse)
[Fact][Trait("Kind", "Other")] public void WithEverythingCoveredTheAutomaDoesNothing()
// every power action unavailable, the Automa on all three ships, every ship's spaces 1 to 3 used: ChoosePowerQic is
// null for every card and a planned power / Q.I.C. turn says "no power or Q.I.C. action left"
[Fact][Trait("Kind", "Other")] public void ARollbackReplaysAnAutomaTurnWithItsTile()
// A rollback rebuilds the game from its stored start and replays the stored moves: what EditGame arranged (a deck, a
// resource) is not in that start, so this test arranges nothing and plays legal moves only, as
// ShipActionTests.ARollbackReplaysAShipAction. A bounded loop over fresh games, at most 100, each
// RuleGame.StartLostFleetSolo(Race.Terrans, Race.Itars).SkipSetupWithDefaults(): the Terrans explore the Rebellion (in
// reach of 1-7 with their starting Q.I.C., for 5 of their 10 VP) and end the turn with PassTurnAction; the Automa then
// plays its first turn from its own shuffled deck. A game counts when that turn took a tile option: the Automa has a
// second shuttle on a ship, or some ship's UsedActions is not empty (about one game in six; when none of the 100 counts
// the test fails with "the Automa took no tile option in 100 games"). In the game that counts: passId is the id of the
// last action of P1 in Game.Actions (the PassTurnAction), after is the summary of the game as the Automa's turn left it
// (every ship's shuttles and UsedActions, the power actions' availability, the Automa's VP); the Terrans make one more
// move, which the rollback undoes (the answer to a power offer when the Automa's turn left one, as ShipActionTargetTests'
// AnswerOffers, else a pass with a free booster); then Summary(g.GameAtAction(passId)) equals after: a rollback to a
// move that ended the turn plays the Automa's turn again from the stored deck, its tile option included
[Fact][Trait("Kind", "Other")] public void ABaseSoloGameChoosesAsBefore()
// a base solo game (RuleGame.Create with a solo command), all spaces free, counted on the research board's ten spaces
// (7 power actions, then the 4, 3 and 2 Q.I.C. actions): card 5 ("5 from the right") is
// PowerQicStep(Gain1TerraformingStep, null) and card 3 ("3 from the left") PowerQicStep(Gain2Ores, null)
```

- [ ] **Step 3:** Run `dotnet test ./Backend/Test/Rules.Test/ --filter "FullyQualifiedName~AutomaShipActionTests"`: FAIL (compile error).
- [ ] **Step 4:** Implement.
- [ ] **Step 5:** Run `dotnet test ./Backend/Test/Rules.Test/ --filter "Status!=KnownBug"`, `dotnet test ./Backend/Test/Engine.Test/ --filter "Category!=LocalSupabase"` (the Automa's tests there compile and pass without an edit), `dotnet test ./Backend/Test/Server.Test/`: all PASS, every recording included (none of their games has an Automa tile). One green run proves nothing about a deck shuffled at creation, so then run the Lost Fleet rule tests 20 times and the Engine's solo creation tests 5 times:

```bash
for i in $(seq 1 20); do dotnet test ./Backend/Test/Rules.Test/ --no-build --filter "FullyQualifiedName~Rules.Test.LostFleet" || { echo "run $i FAILED"; break; }; done
for i in $(seq 1 5); do dotnet test ./Backend/Test/Engine.Test/ --no-build --filter "FullyQualifiedName~SoloCreationTests" || { echo "run $i FAILED"; break; }; done
```

  Expected: 20 of 20 and 5 of 5 pass, no "FAILED" line. A failing run is a test that depends on the Automa's deck: fix the test as "Earlier solo tests" says, never by loosening what it asserts, and run the 20 again. Report the counts.
- [ ] **Step 6: Commit**

```bash
git add Backend
git commit -m "feat(engine): the Automa explores and covers ship actions through its tiles" -m "Its power / Q.I.C. action counts the tiles after the power actions: a spaceship side explores for free, a space of an action side is covered with its free left neighbour, and the ship's action tokens follow." -m "<co-author line>"
```

---

### Task 4: The server shows the tiles, and offers no Q.I.C. action

**Commit rule:** commit on `feat/lost-fleet-automa-ships` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); commits are signed by the repository's configuration: never pass `--no-gpg-sign`.

Follow the `api-contract` skill: both sides of the contract in this task's commit.

**Files:**
- Modify: `Backend/Libraries/ViewModels/Board/ResearchBoardViewModel.cs` (the new class beside it), `Backend/Server/Games/Views/ResearchViews.cs`
- Modify: `Frontend/Web/src/lib/dto/interfaces.ts`
- Create: `Backend/Test/Server.Test/LostFleetResearchBoardTests.cs`

**Interfaces:**
- Consumes: `AutomaShipTiles.Of(game)`.
- Produces:

```csharp
public class AutomaShipTileViewModel
{
	public Spaceship Ship { get; set; }
	public bool ActionSide { get; set; }
	/// <summary>The covered spaces, 1 to 3; null when none, and then left out.</summary>
	[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
	public List<int> Marked { get; set; }
}
// ResearchBoardViewModel
/// <summary>The Automa's three spaceship tiles, left to right; null without them (every game but a solo Lost Fleet one), and then left out.</summary>
[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
public List<AutomaShipTileViewModel> AutomaShipTiles { get; set; }
```

```ts
export interface AutomaShipTileDto {
	ship: Spaceship;
	actionSide: boolean;
	/** The covered spaces, 1 to 3: absent when none. */
	marked?: number[];
}
// ResearchBoardDto
/** The Automa's spaceship tiles, left to right over the Q.I.C. spaces: only in a solo Lost Fleet game. */
automaShipTiles?: AutomaShipTileDto[];
```

  `ActivePlayerResolver` is not changed: it offers the Q.I.C. actions it finds on the board, so a new Lost Fleet game is offered none and `researchBoard.qicActions` is `[]`.

- [ ] **Step 1: Write the failing tests** (`LostFleetResearchBoardTests.cs`; the 2-player game is made as `ExploreSpaceshipTests` makes its game, the solo game by a create command in Development with the setup of `scripts/fixtures/setups/lost-fleet-solo-planets.json` and Automa options, as `DictatedSetupTests` and `AutomaTests` post theirs):

```csharp
[Fact] public async Task ALostFleetGameListsAndOffersNoQicAction()
// the 2-player game in round 1, the active player given 4 Q.I.C. in storage: the view's researchBoard.qicActions is [],
// no available action has the type ActionType.Qic, the power actions are offered as usual; a posted Q.I.C. action gets
// the status a refused move gets (compare with a posted power action the player cannot pay) and never a 5xx; the same
// arrangement in a base game (the recording opening-2p's game) offers the Q.I.C. action
[Fact] public async Task TheSoloGameShowsTheAutomasThreeTiles()
// the fixture names automaShip 3: researchBoard.automaShipTiles is [{ship 1, actionSide false}, {ship 3, actionSide
// true}, {ship 2, actionSide false}] with no "marked" key; boardState.ships has the Automa's shuttle on the Eclipse,
// space 1. With the Eclipse's UsedActions set to 1 and 2 in storage, its tile has marked [1, 2]
[Fact] public async Task NothingNewWithoutTheAutomasTiles()
// the 2-player Lost Fleet game, a base solo game (as AutomaTests creates it) and the first view of the recording
// opening-solo-lost-fleet (a Lost Fleet game stored before the ships): no "automaShipTiles" key anywhere in the view
```

- [ ] **Step 2:** Run `dotnet test ./Backend/Test/Server.Test/ --filter "FullyQualifiedName~LostFleetResearchBoardTests"`: FAIL. **Step 3:** implement. **Step 4:** run `dotnet test ./Backend/Test/Server.Test/` and `cd Frontend/Web && pnpm check`: all PASS (every recording: none has a tile), 0 errors.
- [ ] **Step 5: Commit**

```bash
git add Backend Frontend/Web/src/lib/dto
git commit -m "feat: the Automa's spaceship tiles in the research board's view" -m "<co-author line>"
```

---

### Task 5: The research board of a Lost Fleet game on the website

**Commit rule:** commit on `feat/lost-fleet-automa-ships` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); commits are signed by the repository's configuration: never pass `--no-gpg-sign`.

**Shared machine:** the local database is shared with the owner's other checkout, whose apps may be running on ports 5080 and 3000: never reset the database, never stop the stack, never kill a process you did not start; this checkout's apps run on 5090 (API) and 3010 (website), and the robot takes `WALK_API_URL=http://localhost:5090 WALK_APP_URL=http://localhost:3010`.

**Files:**
- Create: `Frontend/Web/src/lib/game-page/game-board/research-board/ColonizationOverlay.svelte`, `AutomaShipTile.svelte`
- Modify: `Frontend/Web/src/lib/game-page/game-board/research-board/ResearchBoard.svelte`

**Interfaces:**
- Consumes: `ResearchBoardDto.automaShipTiles`; the store of the game page (`getGamePageContext().store.game`: `expansion`, `players`); `PlayerStateDto.availableGaiaformers[].retired`; the `Building` component (`BuildingType.Gaiaformer`, the player's race) as `PlayerBoard.svelte` draws a Gaiaformer.
- Produces (the robot of Task 6 relies on the `data-` attributes named here):
  - `ResearchBoard.svelte`: `covered` is "the game is a Lost Fleet game and `board.qicActions` is empty". Not covered: exactly today's markup. Covered with `board.automaShipTiles`: inside `.qic-actions`, three slot divs of the class `qic-action` drawn **from `automaShipTiles`** (the existing `{#each board.qicActions}` loop draws no slot for an empty list), one tile in each, in the order given; and the overlay as a strip **under** the board's Q.I.C. corner (right-aligned, 36% of the board's width; author's call 5). The strip is not put inside `.research-board` and that element is not made taller (its `.image` fills it and would stretch): a new wrapper element holds `.research-board`, still exactly `size.width` by `size.height`, and below it the strip. `calculateSize` gets the strip's share (36% of the width times 171/423, about 0.146 of the width) added to its height-to-width ratio when the strip is drawn, so that wrapper, board and strip together fit the box they are given, in the desktop view, the minimap and the mobile column alike. Covered without tiles: the overlay fills the `.qic-actions` area.
  - `ColonizationOverlay.svelte` (no props; players from the store): root element with `data-colonization-overlay`; the picture `Boards/Overlays/Colonization.webp` (423 x 171); over its asteroid field (start from left 65%, top 16%, width 30%, height 70% of the picture) one Gaiaformer of the player's colour per retired Gaiaformer, players in the store's order, wrapping, each with `data-retired-gaiaformer` and the title `"{username}: retired on asteroids"`. Nothing in it is clickable.
  - `AutomaShipTile.svelte` (`{ tile: AutomaShipTileDto }`): root element with `data-automa-ship-tile="{the Spaceship number}"` (1, 3 or 2) and `data-side="actions"` or `"ship"`; the picture `Boards/Ships/Automa/{Rebellion|Eclipse|TFMars}{Actions|Ship}.webp` (132 x 154), contained in its slot; on an action side the power token `Markers/Power.webp` over each marked space, each token image with `data-automa-ship-mark` (centres measured on the three pictures: x 20.5%, 49.2%, 78.2% for the spaces 1, 2, 3, y 73.9%; width 22% of the tile); the title `"Automa: the {ship}, explored"` or `"Automa: the {ship}, not explored yet"` (`localizeEnum(ship, 'Spaceship')`). Nothing in it is clickable.

- [ ] **Step 1:** Implement. **Step 2:** `cd Frontend/Web && pnpm check && pnpm build`: 0 errors.
- [ ] **Step 3: Set the percentages on a test page** in the scratch folder: the three action-side pictures with a power token on each space, and the overlay with six Gaiaformers of two colours; screenshot, read, correct until every token sits on its octagon and every Gaiaformer lies on the asteroid field.
- [ ] **Step 4: Look at the real page once.** This checkout's apps on ports 5090 and 3010 (the `local-dev` skill). With a short throwaway Playwright script in the scratch folder, or the robot and its `.walk/` screenshots: (a) a solo Lost Fleet game (`WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-planets.json WALK_AUTOMA_FACTION=14 WALK_START_HEXES=1-7,3-16 WALK_PREFER=new-planets STEPS=10 pnpm walk:solo`, the two port variables in front), its Research Board tab: three tiles in the order Rebellion, Eclipse, T F Mars, the Eclipse action side up, the overlay under the corner, a retired Gaiaformer on it when the person built on asteroids, and after an Automa turn that took a tile option the flipped tile or its tokens (if no such turn happened in 10 steps, say so); (b) a 2-player Lost Fleet game (`WALK_EXPANSION=lost-fleet pnpm walk`): the overlay over the Q.I.C. spaces, no action token and nothing clickable there, the power actions untouched; (c) a base game: its three Q.I.C. actions as ever; (d) the map view's research-board minimap of the solo game: board and strip inside its corner. Save the four screenshots as `.walk/research-solo.png`, `research-2p.png`, `research-base.png`, `research-minimap.png` and read them. Stop what you started.
- [ ] **Step 5: Commit** (`git add Frontend/Web/src`; message `"feat(web): the colonization overlay and the Automa's spaceship tiles on the research board"` with the co-author line). If the apps cannot be started: commit Steps 1 to 3 and report that the look is owed.

---

### Task 6: The robot checks the research board, and the recordings

**Commit rule:** commit on `feat/lost-fleet-automa-ships` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); commits are signed by the repository's configuration: never pass `--no-gpg-sign`.

**Shared machine:** the local database is shared with the owner's other checkout, whose apps may be running on ports 5080 and 3000: never reset the database, never stop the stack, never kill a process you did not start; this checkout's apps run on 5090 (API) and 3010 (website), and the robot takes `WALK_API_URL=http://localhost:5090 WALK_APP_URL=http://localhost:3010`.

**Files:** `scripts/walk/solo.mjs`, `scripts/walk/03-create.mjs`, `.claude/skills/local-dev/SKILL.md`; under `Backend/Test/Server.Test`: the recordings `opening-2p-lost-fleet`, `solo-explore-lost-fleet` and `solo-ship-action-lost-fleet` replaced and `solo-automa-ships-lost-fleet` added, each with its snapshot folders.

**Interfaces — produces:**
- `03-create.mjs` (the 2-player walk), after the page-mark check: the game read back has `boardState.researchBoard.qicActions.length` 0 in a Lost Fleet game and 3 in a base game, and the page holds a `[data-colonization-overlay]` element exactly in a Lost Fleet game; otherwise it throws, as its other checks do.
- `solo.mjs`, in a Lost Fleet game, once when the rounds begin: it opens the tab "Research Board", requires three `[data-automa-ship-tile]` elements, as many with `data-side="actions"` as the game read from the API has tiles with `actionSide`, and one visible `[data-colonization-overlay]`, then goes back to "Map"; a miss is an ERROR line (the walk fails).
- `solo.mjs`, in a Lost Fleet game, **again at the end of the walk** (after its last step, in a game that ended too): at the start exactly one tile is action side up and nothing is marked, so only this second check sees a tile the Automa turned or a power token. It opens "Research Board" and compares the page with the game read from the API at that moment: the tiles with `data-side="actions"` are exactly those whose `automaShipTiles[]` entry has `actionSide`, and for each tile the number of `[data-automa-ship-mark]` images inside `[data-automa-ship-tile="<ship>"]` is the length of that entry's `marked` (0 without the key). It prints `walk:solo: automa tiles: <a> action side up, <m> spaces marked` (the API's numbers); a difference between page and API is an ERROR line.
- `solo.mjs`, at the end: `walk:solo: automa: <n> ships explored` (the Automa's shuttles on ships, from `boardState.ships`; 1 is the one of the setup), and with `WALK_EXPECT_AUTOMA_EXPLORED=<k>` it exits 1 when `<n>` is below `<k>`.
- `local-dev` ("Recordings and the walk") documents the two checks, the two printed lines and the variable; and, next to `WALK_SETUP`, the setup key `automaShip`: the Spaceship number (1 Rebellion, 2 T F Mars, 3 Eclipse) of the ship the Automa starts on, for a solo Lost Fleet game only, drawn at random without it; `lost-fleet-solo-planets.json` names 3.

- [ ] **Step 1:** Change the two scripts and the skill text.
- [ ] **Step 2:** This checkout's apps on ports 5090 and 3010. Run, each with `WALK_API_URL=http://localhost:5090 WALK_APP_URL=http://localhost:3010` in front:

```bash
WALK_EXPANSION=lost-fleet pnpm walk   # game B: its 12 steps of the opening must pass (two of its live checks fail on main too)
WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-planets.json WALK_AUTOMA_FACTION=11 WALK_START_HEXES=1-7,3-16 WALK_PREFER=ships WALK_EXPECT_SHUTTLE=1 STEPS=8 pnpm walk:solo   # game D
WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-planets.json WALK_AUTOMA_FACTION=11 WALK_START_HEXES=1-7,3-16 WALK_PREFER=ships,ship-actions WALK_SHIP_SPACES=2-3,1-2,3-3 WALK_EXPECT_SHUTTLE=1 WALK_EXPECT_SHIP_ACTION=1 WALK_EXPECT_SHIP_FOLLOW_UP=1 STEPS=14 pnpm walk:solo   # game E
WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-planets.json WALK_AUTOMA_FACTION=14 WALK_START_HEXES=1-7,3-16 WALK_EXPECT_AUTOMA_EXPLORED=2 STEPS=30 pnpm walk:solo   # game F: the Itars Automa (two power / Q.I.C. actions in its faction action)
WALK_EXPANSION=lost-fleet WALK_FULL=1 WALK_PREFER=ships,ship-actions,new-planets pnpm walk:solo   # a whole game: must print walk:solo: ENDED; report its count lines
```

  Games D and E are the commands slice 4b recorded them with (if 4b's `local-dev` text names other variables for them, use those). Game F depends on the Automa's deck: when it exits 1 only because the Automa explored no second ship, run it again, up to three runs; record the first that passes; if none does, record the last and say so in the report. In game F the end-of-walk check is what proves a turned tile (and any power token) on the page: report its `automa tiles` line.

  Which game becomes which recording (each walk prints `game <id>`; the whole game is **not** recorded):

  | Game | Recording | |
  |---|---|---|
  | B | `opening-2p-lost-fleet` | replaced |
  | D | `solo-explore-lost-fleet` | replaced |
  | E | `solo-ship-action-lost-fleet` | replaced (added, if slice 4b left it owed) |
  | F | `solo-automa-ships-lost-fleet` | new |
- [ ] **Step 3:** Replace the three recordings and add the fourth, by the table above: for each, delete the old `Recordings/<name>.jsonl.gz` and the snapshot folders of that name (`GameListsTests` keeps one folder per recording and line: an old folder left behind fails the unused-snapshot check), then `pnpm recording:add <game id> <name>` and `UPDATE_SNAPSHOTS=1 dotnet test ./Backend/Test/Server.Test/ --filter "FullyQualifiedName~GameListsTests"`. `git status --short Backend/Test/Server.Test` lists only files of these four names; `dotnet test ./Backend/Test/Server.Test/`: every case passes.
- [ ] **Step 4:** Stop what you started; ports 5090 and 3010 free. **Step 5: Commit** (`git add scripts .claude/skills/local-dev/SKILL.md Backend/Test/Server.Test`; message `"test: the robot checks the Lost Fleet's research board, and its games are recorded again"` with the co-author line). If the apps cannot be started: commit Step 1 only and report that the recordings are owed (the old ones still pass).

---

### Task 7: The checks CI runs

**Commit rule:** commit on `feat/lost-fleet-automa-ships` only (the controller made it; never create or switch a branch); the message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below); commits are signed by the repository's configuration: never pass `--no-gpg-sign`.

**Shared machine:** the local database is shared with the owner's other checkout, whose apps may be running on ports 5080 and 3000: never reset the database, never stop the stack, never kill a process you did not start; this checkout's apps run on 5090 (API) and 3010 (website), and the robot takes `WALK_API_URL=http://localhost:5090 WALK_APP_URL=http://localhost:3010`.

- [ ] **Step 1:** `pnpm rules:coverage`: it exits 1 as before this plan; compare its uncovered members with a run on an export of the start commit `67548cd` (`git archive` into a scratch folder). No member of `Logic/Automa/AutomaShipTiles.cs`, `AutomaChoices.cs`, `AutomaStepApplier.cs`, `AutomaPlanner.cs`, `Logic/ActionHandlers/Rounds/QicActionHandler.cs`, `Logic/Board/BoardRandomizer.cs`, `Logic/LostFleet/LostFleetRules.cs` or `ShipActions.cs` may be new in the list without a truthful row in `COVERAGE-EXCEPTIONS.md` (prefer a rule test; a row's reason names the arm and why no rule test reaches it). When this step changed a file, commit before the next step:

```bash
git add Backend/Test/Rules.Test
git commit -m "test: the Automa's spaceship tiles are covered or listed with a true reason" -m "<co-author line>"
```

  With nothing to commit, say so in the report.
- [ ] **Step 2:** With a clean tree, run the `local-ci` skill on the sides the diff selects, with base `67548cd` (the commit the controller wrote in the header). It is the last thing run.
- [ ] **Step 3:** Report the `local-ci` table, the coverage comparison, what the robot ran and what it did not, and the six author's calls above as still open for the owner.