# The Lost Fleet, slice 4a: ships, shuttles and exploring — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** In a Lost Fleet game the ships of the map exist as boards with four shuttle spaces each, every player has Exploration Shuttles, and "explore a spaceship" is a new action: pay the cost of your Exploration board, put a shuttle on the ship, charge the power of its space. The website has a Ships view and offers the action; the robot explores a ship. What a shuttle then unlocks (the ships' action spaces, tech tiles, federation tokens, artifacts) comes in the next parts of slice 4.

**Architecture:** `BoardState.LostFleet` (null in a base game) holds one `ShipState` per ship of the map with its shuttles. How many shuttles a player has is a rule computed from the game, not a stored number. A new `ActionType.ExploreSpaceship` with its action class, handler (found by reflection like every handler), request view model, reader case and website workflow.

**Tech Stack:** C# / .NET 11 (Engine, Server, xunit), SvelteKit 5 (`Frontend/Web`), Playwright scripts (`scripts/walk`).

**Spec:** `docs/superpowers/specs/2026-12-02-lost-fleet-expansion-design.md` — section "The four ships" (State, Setup, "Action: explore a ship", Website), "Constraints", "Tests and the robot", row 4 of "Slices". Rulebook text: `.rulebook/lost-fleet.txt` (git-ignored; `pdftotext -layout ~/Downloads/GP_Exp_Rule_EN_V1_Web.pdf .rulebook/lost-fleet.txt` when missing): the action is "11) Action: Explore a Lost Fleet Spaceship" (LF p.9), the ships' setup LF p.6, the shuttles LF p.8.

**Branch:** `feat/lost-fleet-ships-explore`, cut from `feat/lost-fleet-planets` (slice 3). Start commit: `d1b49269`. Its pull request will target `epic/implement-lost-fleet`, never `main`; nothing is pushed and no pull request is opened by this plan. The `dev-flow` skill still names `develop/upgrade`: that branch is retired, ignore those lines.

## Global Constraints

- Enums are stored and sent as numbers and `Frontend/Web/src/lib/dto/enums.ts` mirrors them by order: new members are appended, never inserted.
- **Nothing new is written for a base game.** Every member this plan adds to a stored class or to a view model is nullable, or a bool/enum whose base value is the type's default, and carries `[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]` (`WhenWritingDefault` for a bool or such an enum). On the website the matching member is optional (`?:`). Each new stored member is copied in its class's `Clone()`; a new stored class has a `Clone()`. `Backend/Test/Engine.Test/DataAccess/StoredMembers.baseline.txt` is never edited. The stored model holds no dictionary.
- A base game has no ship, so nothing here may change how a base game plays, is stored or is shown. The base rule tests, the base recordings and their snapshots stay green and are not edited. **A Lost Fleet game stored before this part has no ships in its document, and must keep playing and looking as it did:** wherever the board's `LostFleet` is null (every base game, and those older Lost Fleet games) there are no ships, no shuttles (0), nothing new in the views, and exploring is neither offered nor accepted. So the three Lost Fleet recordings of the earlier slices keep passing through every task: `dotnet test ./Backend/Test/Server.Test/` is green after each one.
- A task that touches a view model, an enum the website reads, an action or what the views offer follows the `api-contract` skill: both sides in that task's commit. The lists kept by hand for a new action: the `[JsonDerivedType]` list of `PlayerAction`, its `[AvailableInPhase]` attribute, its `*ActionViewModel`, its case in `ActionReader`, its workflow in `lib/game-page/workflows/` and its case in `workflows/utils.ts`.
- A move that is not allowed is refused the engine's usual way (handled false, a message), never by an exception. An expansion action in a base game is refused with a message.
- `ActionEffectsApplier` applies effects in a hand-written order: a new effect class is placed in it.
- **The local database is shared with the owner's other checkout, whose apps may be running on ports 5080 and 3000.** Never reset the database, never stop the stack, never kill a process this session did not start. This plan adds no migration. Robot runs use this checkout's apps on ports 5090 and 3010 (the `local-dev` skill, "Recordings and the walk").
- A task's own check is the narrow command its steps name. Nobody runs the `local-ci` skill before the last task.
- Every commit is made on `feat/lost-fleet-ships-explore`; its message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below). Commits are signed by the repository's configuration: never pass `--no-gpg-sign`.
- Rule tests: one row of `Backend/Test/Rules.Test/CHECKLIST.md` per rule, ids `LF-SHIP-NN` in a new table `### Ships` under "## The Lost Fleet", expected values from the rulebook (`LF p.N`) and the ship pictures (`LF art Boards/Ships/<ship>.webp`), never from the engine; tests in `Backend/Test/Rules.Test/LostFleet/` with `[Trait("Rule", id)]`; a test that is not a rule carries `[Trait("Kind", "Other")]`. Games come from `RuleGame.StartLostFleet(...)` (2 players, on `Boards.LostFleet(2)`: the Eclipse, the T F Mars and the Twilight lie on three of its holes; its doc comment draws it) and `RuleGame.StartLostFleetSolo(person, automa)`, arranged with the scenario shortcuts. Never call `BoardShape` on a Lost Fleet map.
- Shell commands run from the repository root unless a step says otherwise. C# files use tabs. Comments say why, in plain English.

## The rules of this part (LF p.6, p.8, p.9, p.11)

- **Ships in play.** A game uses the ships of its interspace tiles: with 2 players the Eclipse, the T F Mars and the Twilight; solo the Eclipse, the T F Mars and the Rebellion.
- **Shuttles.** A player has 3 Exploration Shuttles; with 2 players each has 2 (LF p.8). The Automa has 3 (LF p.11). In a solo game the person has 2: the solo game uses the 2-player setup (author's call, in the design).
- **Explore a spaceship (LF p.9)**, a normal action of a turn:
  - the ship's space on the map must be in range of one of the player's planets, with Q.I.C. and range bonuses counting as for a mine; range is never measured from a ship;
  - the player must have a shuttle left, and none on that ship;
  - the cost of the player's Exploration board is paid: 5 VP; the Bal T'aks 7 VP; the Taklons 5 VP and their brainstone moves to their Gaia area; the Nevlas and the Itars 5 VP and discard 1 power token;
  - the shuttle goes on the free shuttle space with the lowest number (1 to 4); unless it is the first on that ship, the player at once charges the power printed on the space: 2 on space 2, 2 on space 3, 3 on space 4 (the same on all four ships: `LF art Boards/Ships/*.webp`).
- **Author's calls** (the rulebook is silent): (1) the power token the Nevlas and the Itars discard is taken from area I if there is one, else from area II, else from area III, the order the engine already uses when tokens leave for a Gaia project; (2) VP cannot go below 0: a player with fewer VP than the cost cannot explore; (3) the Taklons can explore only while their brainstone is in one of the three power areas.

Not in this part (rows `not-implemented`): the Gleens' special action with +2 range (slice 6); the Moweyds' starting shuttle on the T F Mars (slice 7); the Automa exploring through its ship tiles, and everything a shuttle unlocks (the next parts of slice 4).

## Review Focus

1. A base game is untouched: no `LostFleet` key in a base document, no `ships`, `shuttlesLeft` or `exploreCost` key in a base view, and an `ExploreSpaceshipAction` posted to a base game is refused with a message. Tests in Tasks 1, 2 and 3.
2. Paying the cost never leaves a player in a state the engine cannot handle: exactly the cost in VP (0 afterwards is fine), the Taklons' brainstone already in the Gaia area, the Nevlas or Itars with no token in area I. Tests in Task 2.
3. Two players exploring the same ship get spaces 1 and 2, and a rollback to before an exploration frees the space again. Tests in Task 2 and Task 3.
4. What the server offers is what the engine accepts: every ship offered for exploring is accepted when clicked, with the Q.I.C. shown. Test in Task 3.
5. The Ships view never breaks the page of a base game or of a Lost Fleet game stored before this part (no `ships` in its board): it is simply not shown. Looked at in Task 4.

---

### Task 1: Ships and shuttles in the state and the views

Follow the `api-contract` skill: both sides of the contract in this task's commit.

**Files:**
- Create: `Backend/Libraries/Engine/Model/Board/LostFleetState.cs`, `Backend/Libraries/Engine/Logic/LostFleet/LostFleetRules.cs`
- Modify: `Backend/Libraries/Engine/Model/Board/BoardState.cs`, `Backend/Libraries/Engine/Logic/Board/BoardRandomizer.cs`
- Create: `Backend/Libraries/ViewModels/Board/ShipViewModel.cs`; Modify: `Backend/Libraries/ViewModels/Board/BoardStateViewModel.cs`, `Backend/Libraries/ViewModels/Players/PlayerStateViewModel.cs`, `Backend/Server/Games/Views/BoardViews.cs`, `Backend/Server/Games/Views/PlayerViews.cs`
- Modify: `Frontend/Web/src/lib/dto/interfaces.ts`
- Modify: `Backend/Test/Rules.Test/CHECKLIST.md`; Create: `Backend/Test/Rules.Test/LostFleet/ShipsSetupTests.cs`, `Backend/Test/Engine.Test/DataAccess/LostFleetStateStoredFormatTests.cs`; Modify: `Backend/Test/Server.Test/GameViewsTests.cs`

**Interfaces — produces:**

```csharp
// Model/Board/LostFleetState.cs — each class with a Clone()
public class LostFleetState { public List<ShipState> Ships { get; set; } = new(); }
public class ShipState { public Spaceship Id { get; set; } public List<ShuttleOnShip> Shuttles { get; set; } = new(); }
public class ShuttleOnShip { public string PlayerId { get; set; } public int Space { get; set; } }   // Space 1..4

// BoardState
[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public LostFleetState LostFleet { get; set; }   // null in a base game

// Logic/LostFleet/LostFleetRules.cs
public static class LostFleetRules
{
	public const int ShuttleSpaces = 4;
	/// 3; a person has 2 in a game of 2 players, the Automa counted; the Automa has 3. 0 when the board has no LostFleet
	/// (a base game, and a Lost Fleet game stored before the ships existed).
	public static int Shuttles(GaiaProjectGame game, PlayerInGame player)
	public static int ShuttlesLeft(GaiaProjectGame game, PlayerInGame player)        // Shuttles minus those on ships
	public static ShipState Ship(GaiaProjectGame game, Spaceship ship)               // null when not in play
	/// The power charged by a shuttle arriving on a space: 0, 2, 2, 3 for the spaces 1 to 4.
	public static int PowerOfSpace(int space)
}

// Views: BoardStateViewModel.Ships (List<ShipViewModel>, null in a base game and then left out)
public class ShipViewModel { public Spaceship Id; public List<ShuttleViewModel> Shuttles; }
public class ShuttleViewModel { public string PlayerId; public int Space; }
// PlayerStateViewModel.ShuttlesLeft (int?, null when the board has no LostFleet and then left out)
```

Website: `ShipDto { id: Spaceship; shuttles: ShuttleDto[] }`, `ShuttleDto { playerId: string; space: number }`, `BoardStateDto.ships?: ShipDto[]`, `PlayerStateDto.shuttlesLeft?: number` (the interface that holds `availableGaiaformers`).

Setup: when the game's map holds ships (the hexes with a `Spaceship`), `BoardRandomizer` sets `Board.LostFleet` with one `ShipState` per ship on the map, ordered by the `Spaceship` enum, no shuttle on any. `BoardState.Clone()` goes through `ReflectionUtils.Clone`, which calls a member's own `Clone()`: check with the test below that the clone is deep.

- [ ] **Step 1: Add the checklist table** `### Ships` under "## The Lost Fleet":

```markdown
| Id | Rule | Source | Status |
|----|------|--------|--------|
| LF-SHIP-01 | A game uses the spaceship boards of its spaceship tiles: with 2 players the Eclipse, the T F Mars and the Twilight; in the solo game the Eclipse, the T F Mars and the Rebellion | LF p.6; LF p.11 | tested |
| LF-SHIP-02 | A player has 3 Exploration Shuttles, 2 in a 2-player game; the Automa has 3 | LF p.8; LF p.11 | tested |
```

(Check the page numbers against `.rulebook/lost-fleet.txt`: search "Exploration Shuttles".)

- [ ] **Step 2: Write the failing tests**

```csharp
// ShipsSetupTests.cs
[Fact][Trait("Rule", "LF-SHIP-01")] public void TheShipsOfTheMapAreInPlayWithFourEmptyShuttleSpaces()
// 2 players (RuleGame.StartLostFleet): BoardState.LostFleet.Ships are Twilight, TFMars, Eclipse (in enum order), none with
// a shuttle; solo (StartLostFleetSolo): Rebellion, TFMars, Eclipse; in 10 games created at random the ships are those
// of the map's interspace hexes
[Fact][Trait("Rule", "LF-SHIP-02")] public void EveryoneHasTheirShuttles()
// 2 players: LostFleetRules.Shuttles is 2 for both, ShuttlesLeft 2; solo: the person 2 (author's call), the Automa 3
[Fact][Trait("Kind", "Other")] public void ABaseGameHasNoShipsAndNoShuttles()
// RuleGame.Start(...): BoardState.LostFleet is null; Shuttles and ShuttlesLeft are 0; LostFleetRules.Ship(...) is null
```

```csharp
// LostFleetStateStoredFormatTests.cs
[Fact] public void ABaseBoardIsWrittenWithoutTheLostFleet()   // ToJson(new BoardState()) holds no "LostFleet"
[Fact] public void ShipsAndShuttlesRoundTripAndCloneDeeply()
// a BoardState with LostFleet { one ship, one shuttle (player "P1", space 2) }: reads back equal; BoardState.Clone()
// gives another ShipState and another ShuttleOnShip instance with the same values (changing the clone's shuttle
// space does not change the original)
```

```csharp
// GameViewsTests.cs
[Fact] public async Task ABaseGamesViewsNameNoShipsAndNoShuttles()
// a recorded base game: boardState has no key "ships", no player state has the key "shuttlesLeft"
```

- [ ] **Step 3:** fail (compile error), **Step 4:** implement, **Step 5:** run `dotnet test ./Backend/Test/Rules.Test/ --filter "Status!=KnownBug"`, `dotnet test ./Backend/Test/Engine.Test/ --filter "Category!=LocalSupabase"`, `dotnet test ./Backend/Test/Server.Test/`, `cd Frontend/Web && pnpm check`. Expected: all PASS (the stored-members baseline tests and the replays of the three Lost Fleet recordings included: their documents hold no `LostFleet`, so their views do not change), 0 website errors.

- [ ] **Step 6: Commit**

```bash
git add Backend Frontend/Web/src/lib/dto
git commit -m "feat: the ships of a Lost Fleet game and everyone's shuttles" -m "Nothing of it is written for a base game, and a Lost Fleet game stored before has none." -m "<co-author line>"
```

---

### Task 2: The action "explore a spaceship" in the engine

Follow the `api-contract` skill: both sides of the contract in this task's commit. (Two enums the website mirrors gain a member.)

**Files:**
- Modify: `Backend/Libraries/Engine/Enums/ActionType.cs`, `Backend/Libraries/Engine/Enums/MoveEventKind.cs`; `Frontend/Web/src/lib/dto/enums.ts`
- Create: `Backend/Libraries/Engine/Model/Actions/ExploreSpaceshipAction.cs`; Modify: `Backend/Libraries/Engine/Model/Actions/PlayerAction.cs` (the `[JsonDerivedType]` list)
- Create: `Backend/Libraries/Engine/Logic/ActionHandlers/Rounds/ExploreSpaceshipActionHandler.cs`, `Backend/Libraries/Engine/Logic/Entities/Effects/ShuttlePlacedEffect.cs`; Modify: `Backend/Libraries/Engine/Logic/ActionEffectsApplier.cs`, `Backend/Libraries/Engine/Logic/LostFleet/LostFleetRules.cs`, `Backend/Libraries/Engine/Logic/Entities/Effects/Costs/PowerTokensCost.cs` (one factory)
- Modify: `Backend/Libraries/Engine/Logic/ActionHandlers/Rounds/UseRoundBoosterActionHandler.cs` and every other handler that leaves the player exactly the moves `ColonizePlanet` and `StartGaiaProject` after a range bonus (`rg -n "ActionType.StartGaiaProject" Backend/Libraries/Engine/Logic/ActionHandlers`), and the message of `GameManager.CheckTheTurnAllowsTheAction` if it names those two moves
- Modify: `Backend/Test/Rules.Test/CHECKLIST.md`; Create: `Backend/Test/Rules.Test/LostFleet/ExploreSpaceshipTests.cs`

**Interfaces:**
- Consumes: `LostFleetState`, `LostFleetRules` (Task 1); `MapService.GetHexesReachableBy(player)` (every hex in the player's range with the Q.I.C. it needs, measured from the player's structures, satellites excepted — a ship's hex is among them when in range).
- Produces:
  - `ActionType.ExploreSpaceship`, appended after `AutomaTurn`, with `[AvailableInPhase(GamePhase.Rounds)]` and `[Description("explore a spaceship")]`; `MoveEventKind.ShuttlePlaced`, appended. Both mirrored at the same position in `enums.ts`.
  - `public class ExploreSpaceshipAction : PlayerAction { public override ActionType Type => ActionType.ExploreSpaceship; public Spaceship Ship { get; set; } }`, `ToString()` "explores the {Ship}".
  - `LostFleetRules.ExplorationCost(Race race)`: what the Exploration board asks, as a small record `ExplorationCost(int Points, bool BrainstoneToGaiaArea, int PowerTokensDiscarded)`: (5, false, 0); Bal T'aks (7, false, 0); Taklons (5, true, 0); Nevlas and Itars (5, false, 1). `public static string Describe(ExplorationCost cost)`: "5 VP", "7 VP", "5 VP and the brainstone to the Gaia area", "5 VP and 1 power token".
  - `ExploreSpaceshipActionHandler`. `Validate`, in this order, each a clean refusal:

| Check | Message |
|---|---|
| the game has no such ship (a base game included) | `This spaceship is not part of this game.` |
| the player has no shuttle left | `You have no Exploration Shuttle left.` |
| the player has a shuttle on this ship | `You already have an Exploration Shuttle on this spaceship.` |
| the ship's hex is not in range, or the Q.I.C. for the range are missing | `The spaceship is out of range.` |
| fewer VP than the cost | `Exploring a spaceship costs you {n} VP.` |
| the Taklons' brainstone is not in a power area | `Your brainstone must be in a power area to explore a spaceship.` |
| the Nevlas or the Itars have no power token in the areas I, II and III | `You need a power token to discard.` |

  Effects: the Q.I.C. for the range (`ResourcesCost`); the VP as `new PointsGain(-n, "Exploring a spaceship")` (the engine has no points cost class: `CostType.Points` exists but nothing implements it, and `ResourceUtils` throws on an unknown cost; `Validate` has already checked the VP); the Taklons' brainstone through a new factory `PowerTokensCost.BrainstoneToGaiaArea()` (the constructor is private; `ResourceUtils.CanPayCost` and `ApplyCost` already handle a brainstone moving to the Gaia area — use `CanPayCost` for the check of the table above); the Nevlas' and Itars' token as `PowerTokensCost.Remove(1, player)` (it takes from area I, then II, then III: author's call 1, and cannot be paid when there is none); a `ShuttlePlacedEffect`; the power of the space as `new PowerGain(n)` without `spendPoints` (it charges at once, no decision) unless the space is 1; `ClearTempStatsEffect` (a +3 range bonus is used up, as for a mine); then the decision every main action ends with (`PerformConversionOrPassTurnDecision`, as `StartGaiaProjectActionHandler`). `ActionEffectsApplier` applies effects by class in its own order, costs before gains, not in the order a handler lists them: put `ShuttlePlacedEffect` where `BuildingDeployedEffect` is applied.
  - **A rollback replays stored actions without validating them**, and `InitializeImpl` runs before `Validate`: work out the ship's hex, the Q.I.C. needed, the cost and the target space in `InitializeImpl` (as `StartGaiaProjectActionHandler` works out its range there), and never throw there for a game without ships (`FirstOrDefault`, null checks).
  - **The +3 range of a round booster (and any other range bonus that leaves the player the moves `ColonizePlanet` and `StartGaiaProject`) also allows `ExploreSpaceship` — only in a game whose board has ships**, so that a base game's stored possible moves do not change. LF p.9: "You can also use your Q.I.C.s and special actions to increase your range".
  - `ShuttlePlacedEffect(Spaceship ship)`: puts the acting player's shuttle on the ship's free space with the lowest number, writes the log line "Explores the {ship}." and records a move event `MoveEventKind.ShuttlePlaced` with the player and the ship's hex id, as the neighbouring effects record theirs.

Positions on the known board `Boards.LostFleet(2)` (distances measured on the engine's own map): the Eclipse is on `I5-0`, next to `1-8`, `7outlined-18` and `6outlined-2`, and 3 away from `6outlined-15` and `7outlined-11`; the Twilight is on `I1-0`, 2 away from the Terrans' default start `1-7`; the T F Mars is on `I3-0`, next to `4-8`, 3 away from `1-7`; `4-8` is 4 away from both default Terrans planets (`1-7`, `3-16`), so it serves LF-SHIP-04.

- [ ] **Step 1: Add the checklist rows** to "### Ships":

```markdown
| LF-SHIP-03 | A spaceship can be explored when its space on the board is in range of one of the player's planets; Q.I.C. and range bonuses count as for a mine | LF p.9 | tested |
| LF-SHIP-04 | Range is never measured from a spaceship | LF p.9 | tested |
| LF-SHIP-05 | A player needs a shuttle left on their Exploration board, and can never have more than one shuttle on a spaceship | LF p.9 | tested |
| LF-SHIP-06 | The shuttle goes on the free shuttle space with the lowest number; unless it is the first on that spaceship, the player at once charges the power of the space: 2, 2 and 3 for the spaces 2, 3 and 4 | LF p.9; LF art Boards/Ships | tested |
| LF-SHIP-07 | Deploying a shuttle costs 5 VP | LF p.9 | tested |
| LF-SHIP-08 | The Bal T'aks pay 7 VP instead of 5 | LF p.9 | tested |
| LF-SHIP-09 | The Taklons must also move their brainstone to their Gaia area | LF p.9 | tested |
| LF-SHIP-10 | The Nevlas and the Itars must also discard 1 power token | LF p.9 | tested |
| LF-SHIP-11 | Exploring a spaceship is an action of a turn like the others: afterwards the player may convert and ends the turn | LF p.9 | tested |
| LF-SHIP-12 | The Gleens' special action lets them explore a spaceship with 2 more range | LF p.11 | not-implemented |
| LF-SHIP-13 | The Moweyds start with a shuttle on the T F Mars | LF p.13 | not-implemented |
| LF-SHIP-14 | The Automa explores a spaceship through its spaceship tiles, at no cost | LF p.11 | not-implemented |
```

- [ ] **Step 2: Write the failing tests** (`ExploreSpaceshipTests.cs`; say in the class summary which hexes of the known board hold which ship and which planets the tests stand on; put a player's mine next to a ship's hex with `PlaceBuilding`, set VP, Q.I.C. and power with `Edit`):

```csharp
[Fact][Trait("Rule", "LF-SHIP-03")] public void AShipInRangeIsExploredAndQicExtendTheRange()
// range 1, a mine next to the Eclipse's hex: accepted. A mine 3 away: refused with "out of range" without Q.I.C.,
// accepted with 1 Q.I.C., which is spent. With the booster's +3 range used first (UseRoundBoosterAction with the
// booster BoostRangeGainPower, as NewPlanetsTests.AMineOnAsteroidsCanFollowTheBoostersThreeRange arranges it):
// accepted without Q.I.C.
[Fact][Trait("Rule", "LF-SHIP-04")] public void RangeIsNeverMeasuredFromASpaceship()
// after exploring a ship, a planet next to that ship but out of range of every planet of the player cannot be colonized
[Fact][Trait("Rule", "LF-SHIP-05")] public void AShuttleLeftAndNoneOnThatShip()
// the same ship twice: refused with "already have"; with both of a 2-player game's shuttles on two ships, the third
// ship is refused with "no Exploration Shuttle left"
[Fact][Trait("Rule", "LF-SHIP-06")] public void TheLowestFreeSpaceAndItsPower()
// the first player on a ship: space 1, power areas unchanged; the second: space 2 and charges 2 (arrange 4 tokens in
// area I: 2 move to area II). With shuttles of made-up players ("X1", "X2", "X3") arranged with EditGame on spaces
// 1-2 and then 1-3 of another ship: the player lands on space 3 and then, in a second arrangement, on space 4, and
// charges 2 and 3
[Theory][Trait("Rule", "LF-SHIP-07")] [InlineData(Race.Terrans)] [InlineData(Race.Xenos)] [InlineData(Race.Ivits)]
public void DeployingAShuttleCostsFiveVictoryPoints(Race race)   // points 10 -> 5; with 4 points refused ("5 VP"); with exactly 5 accepted -> 0
[Fact][Trait("Rule", "LF-SHIP-08")] public void TheBalTaksPaySeven()      // 10 -> 3; with 6 refused ("7 VP")
[Fact][Trait("Rule", "LF-SHIP-09")] public void TheTaklonsAlsoMoveTheirBrainstoneToTheGaiaArea()
// brainstone in area I, II or III (three cases): afterwards it is in the Gaia area and the points fell by 5; with the
// brainstone already in the Gaia area: refused ("brainstone")
[Theory][Trait("Rule", "LF-SHIP-10")] [InlineData(Race.Nevlas)] [InlineData(Race.Itars)]
public void TheNevlasAndTheItarsAlsoDiscardAPowerToken(Race race)
// the total of tokens in the three areas falls by 1 (taken from area I when it has one: author's call), points by 5;
// with no token in any of the three areas: refused ("power token")
[Fact][Trait("Rule", "LF-SHIP-11")] public void ExploringIsTheTurnsAction()
// after exploring, a second main action (a mine) is refused; the player can pass the turn; the other player is then active
[Fact][Trait("Kind", "Other")] public void ExploringIsRefusedInABaseGame()
// RuleGame.Start(...), SkipSetupWithDefaults: ExploreSpaceshipAction { Ship = Eclipse } refused cleanly, "not part of this game"
[Fact][Trait("Kind", "Other")] public void TheRebellionIsNotInATwoPlayerGame()   // refused cleanly, "not part of this game"
[Fact][Trait("Kind", "Other")] public void ABaseGamesRangeBoosterLeavesTheSameMovesAsBefore()
// a base game: after UseRoundBoosterAction with the +3 range booster the player's possible moves are exactly
// ColonizePlanet and StartGaiaProject; in a Lost Fleet game they also hold ExploreSpaceship
[Fact][Trait("Kind", "Other")] public void ARollbackReplaysAnExploration()
// explore, play one more move, then load the game at the exploration's action id (GameManager.GetGameAtAction through
// the helper the base tests use for rollbacks, or RuleGame's own if it has one): the shuttle is on its space, the
// points and power as right after the exploration
```

- [ ] **Step 3:** fail, **Step 4:** implement, **Step 5:** run `dotnet test ./Backend/Test/Rules.Test/ --filter "Status!=KnownBug"`, `dotnet test ./Backend/Test/Engine.Test/ --filter "Category!=LocalSupabase"` (the stored-format tests find every `PlayerAction` subclass: the new one must be listed as a derived type), `cd Frontend/Web && pnpm check`: PASS, 0 errors.

- [ ] **Step 6: Commit**

```bash
git add Backend Frontend/Web/src/lib/dto
git commit -m "feat(engine): explore a spaceship" -m "A shuttle goes on the ship's lowest free space for the cost of the Exploration board, and charges the space's power unless it is the first." -m "<co-author line>"
```

---

### Task 3: The server reads the action and offers it

Follow the `api-contract` skill: both sides of the contract in this task's commit.

**Files:**
- Create: `Backend/Libraries/ViewModels/Actions/ExploreSpaceshipActionViewModel.cs`; Modify: `Backend/Server/Games/ActionReader.cs`
- Modify: `Backend/Server/Games/Views/ActivePlayerResolver.cs`, the interaction-state view model (`rg -n "class InteractionStateViewModel" Backend/Libraries/ViewModels`); `Frontend/Web/src/lib/dto/interfaces.ts` (`InteractionStateDto`)
- Create: `Frontend/Web/src/lib/game-page/workflows/rounds-phase/explore-spaceship.workflow.ts`; Modify: `Frontend/Web/src/lib/game-page/workflows/utils.ts` (the website's side of the posted action belongs to this commit)
- Create: `Backend/Test/Server.Test/ExploreSpaceshipTests.cs`

**Interfaces:**
- Consumes: Task 2's action, handler and `LostFleetRules`.
- Produces:
  - `POST api/GaiaProject/Action/{gameId}` with `{ "Type": <ActionType.ExploreSpaceship>, "Ship": <Spaceship number> }` is read into an `ExploreSpaceshipAction` (`ExploreSpaceshipActionViewModel { Spaceship Ship }`, read like the neighbouring request classes).
  - Among the actions a player may take when a main action is due, `ActionType.ExploreSpaceship` with the description `"Explore"` is offered when at least one ship can be explored now (a shuttle left, none on that ship, in range with the Q.I.C. the player has, the cost payable). Its interaction state lists the hexes of those ships in `ClickableHexes` (id and `RequiredQics`, the class a mine's hexes use) and carries the new member `ExploreCost` (string; `LostFleetRules.Describe` of the player's cost; null elsewhere and then left out of the JSON). Website: `InteractionStateDto.exploreCost?: string`.
  - Never offered in a base game, and never to a player who could not pay.
  - `ActivePlayerResolver` has a second place, for the moves a player is left with after a range bonus (its switch over the forced moves, which throws on an unknown type): `ExploreSpaceship` gets its case there too, with the same interaction state.
  - **The website's workflow** (the robot of Task 5 relies on these texts): the action menu entry **"Explore"** (the description above); the first message **"Select a spaceship to explore"** (the ships' hexes on the map are clickable, as a mine's planets are); the confirmation **"Explore the {name}? It costs {exploreCost}."**, with " and {n} Q.I.C. for the range" after the cost when the hex needs Q.I.C. ({name}: "Twilight", "Rebellion", "T F Mars", "Eclipse", from the clicked hex's `spaceship`); the posted action `{ Type: ActionType.ExploreSpaceship, Ship }`. Modelled on `start-gaia-project.workflow.ts` (select a hex, confirm, post) and registered in `workflows/utils.ts`.

- [ ] **Step 1: Write the failing tests** (`ExploreSpaceshipTests.cs`; a Lost Fleet game created over HTTP with the robot's fixture `scripts/fixtures/setups/lost-fleet-2p.json` as `DictatedSetupTests.InDevelopment_TheRobotsLostFleetSetupLaysItsMap` does, then changed in storage where a position must be arranged, as `PayableColonizationTests` arranges its games):

```csharp
[Fact] public async Task AShipInReachIsOfferedWithItsCostAndAcceptedWhenPosted()
// the active player's view offers ExploreSpaceship; its clickableHexes hold the hex of each ship in reach, with the
// Q.I.C. needed; exploreCost is "5 VP"; posting { Type, Ship } answers handled true; afterwards the view's
// boardState.ships shows the player's shuttle on space 1 of that ship, the player's shuttlesLeft fell by 1 and the
// points by 5; every offered ship is accepted this way (a fresh copy of the game per ship)
[Fact] public async Task NothingIsOfferedWithoutAShuttleOrWithoutTheVictoryPoints()
[Fact] public async Task ABaseGameIsNeverOfferedExploringAndRefusesIt()
// a recorded base game at a moment when the active player owes a main action (otherwise "You have already taken this
// turn's action" answers first): no available action of the type; the posted action answers handled false with
// "not part of this game", and the game is unchanged
[Fact] public async Task AfterTheRangeBoosterExploringIsAmongTheMovesLeft()
// a Lost Fleet game: after the +3 range booster the view offers ExploreSpaceship beside the mine and the Gaia project
// (when a ship is then in reach), and the view is built without an exception
[Fact] public async Task ARollbackFreesTheShuttleSpace()
// explore, then roll the game back to the action before: the ship has no shuttle, the player's shuttlesLeft is back
```

- [ ] **Step 2:** fail, **Step 3:** implement, **Step 4:** run `dotnet test ./Backend/Test/Server.Test/` (every case passes) and `cd Frontend/Web && pnpm check && pnpm build` (0 errors).
- [ ] **Step 5: Commit**

```bash
git add Backend Frontend/Web/src
git commit -m "feat: exploring a spaceship is offered, read and posted by the page" -m "<co-author line>"
```

---

### Task 4: The website: the Ships view

**Files:**
- Create: `Frontend/Web/src/lib/game-page/game-board/ships/Ships.svelte`, `Ship.svelte`
- Modify: the desktop and mobile views and their tab bar (`Frontend/Web/src/lib/game-page/desktop/DesktopView.svelte`, `mobile/MobileView.svelte`, `ActiveView` in `lib/utils/types.ts`, and where the tabs "Map / Research Board / Scoring Board / Notes" are listed: `rg -n "Scoring Board" Frontend/Web/src`; mobile uses the section id `scoringBoard`)
- Modify: the player's box (`game-board/players/InitializedPlayerBox.svelte`) and the log's event texts (`rg -n "GaiaformerRetired" Frontend/Web/src` shows where the last new kind was added)

**Interfaces:**
- Consumes: `BoardStateDto.ships?`, `PlayerStateDto.shuttlesLeft?`, `InteractionStateDto.exploreCost?` and `clickableHexes`, `HexDto.spaceship?`, `ActionType.ExploreSpaceship`, `MoveEventKind.ShuttlePlaced`, `Spaceship` (member names `Twilight`, `Rebellion`, `TFMars`, `Eclipse`).
- Produces: a tab **"Ships"** on desktop after "Scoring Board" and a section with the heading "Ships" on mobile, both only when the game's board has `ships`. (The explore workflow itself came with Task 3.)

What to build:
- **The Ships view:** each ship of `boardState.ships` as its picture (`Boards/Ships/{Twilight|Rebellion|TFMars|Eclipse}.webp`, the full width of the view, one under the other) with the shuttles drawn over their spaces: `Markers/Shuttles/{colour}.webp`, the colour being the owning player's faction colour (the names of the files: blue, brown, grey, orange, red, white, yellow, pink, turquoise; the views give a player's colour as "gray": map it), placed by percentages of the picture. Starting values for the centre of the four spaces (x%, then y% of spaces 1 to 4), to be corrected by looking: Eclipse 28.7 / 23.6, 42.9, 62.2, 81.5; Rebellion 20.3 / 24.0, 43.0, 60.7, 79.0; T F Mars 22.5 / 26.8, 44.3, 61.9, 78.0; Twilight 23.0 / 27.4, 43.7, 59.8, 77.3. Keep the four tables in one small data file beside the components: later parts add the action spaces, the tech stack, the federation token and the artifacts to it.
- **The player's box:** when the player's state has `shuttlesLeft`, the shuttles left as a small shuttle picture (`Markers/Shuttle.webp`) with the number, where the box shows its other counts.
- **The Exploration boards:** at the bottom of the Ships view, one per player: the player's name, their shuttles left and the picture `Races/Exploration/{faction}.webp` at its natural size (the file names are the faction names as in `Races/`; a player without a faction yet shows none).
- **The log:** a move that placed a shuttle reads "Explored" followed by the ship's name, in the style of the other event texts.
- A game without `ships` (every base game, and a Lost Fleet game stored before this part) shows no Ships tab, no shuttle count and nothing else new.

- [ ] **Step 1:** Implement. **Step 2:** `cd Frontend/Web && pnpm check && pnpm build`: 0 errors.
- [ ] **Step 3: Set the percentages on a test page.** In the session's scratch folder (not in the repository) write one HTML page that shows the four ship pictures (by file path) with a shuttle picture on each of the four spaces of each, placed by the same percentages and the same CSS rule as `Ship.svelte` uses (read them from the data file); screenshot it with Playwright and read the screenshot; correct the percentages in the data file until every shuttle sits inside its space on all four ships. (The real page cannot show this: a player has one shuttle per ship, a solo game has no Twilight, and the Automa does not explore yet.)
- [ ] **Step 4: Look at the real page once.** Start this checkout's apps on ports 5090 and 3010 (the `local-dev` skill, "Recordings and the walk"; never touch the other checkout's apps or the shared database). Create the solo game of `scripts/fixtures/setups/lost-fleet-solo-planets.json` with the solo robot (`WALK_EXPANSION=lost-fleet WALK_SETUP=... WALK_AUTOMA_FACTION=11 WALK_START_HEXES=1-7,3-16 STEPS=0 pnpm walk:solo` plays the setup; from `1-7` the Rebellion is 2 away and the T F Mars 3, both in the Terrans' reach with their starting Q.I.C.), then with a short throwaway Playwright script that signs in by reusing `open()` of `scripts/walk/common.mjs` with the walk's saved session: open the action menu, choose "Explore", click the Rebellion's hex, confirm. Screenshot the confirmation (`.walk/explore-confirm.png`), the Ships tab afterwards (`.walk/ships-view.png`) and the player's box, and read them: the confirmation text of Task 3, the shuttle on space 1 of the Rebellion inside its space, the shuttle count one lower, the Exploration boards at the bottom, the log line. Open a base game too: no Ships tab. Stop what you started.
- [ ] **Step 5: Commit**

```bash
git add Frontend/Web/src
git commit -m "feat(web): the Ships view and the explore workflow" -m "<co-author line>"
```

If the apps cannot be started: commit Steps 1 and 2 and report that the look is owed.

---

### Task 5: The robot explores a ship, and the Lost Fleet games are recorded again

**Files:** `scripts/walk/solo.mjs`, `.claude/skills/local-dev/SKILL.md`; under `Backend/Test/Server.Test`: the recording `opening-2p-lost-fleet` replaced (a 2-player game with ships) and a new recording `solo-explore-lost-fleet`, each with its snapshot folders. The recordings `opening-solo-lost-fleet` and `solo-asteroid-lost-fleet` stay as they are: they prove that a Lost Fleet game stored before the ships existed still plays.

**Interfaces — produces:** `WALK_PREFER` takes a comma-separated list; the new value `ships` makes the solo robot choose "Explore" when it is offered (before the other actions) and click a ship's hex; at the end it prints `walk:solo: ships: <n> explored` (the person's shuttles on ships, read from `boardState.ships` through the API), and with `WALK_EXPECT_SHUTTLE=1` it exits 1 when `<n>` is 0. Both documented in `local-dev`.

- [ ] **Step 1:** Change `solo.mjs` and the skill text.
- [ ] **Step 2:** Start this checkout's apps on ports 5090 and 3010. Run, each with the two port variables in front:

```bash
WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-planets.json WALK_AUTOMA_FACTION=11 WALK_START_HEXES=1-7,3-16 WALK_PREFER=ships WALK_EXPECT_SHUTTLE=1 STEPS=8 pnpm walk:solo   # game D
WALK_EXPANSION=lost-fleet pnpm walk               # game B: its 12 steps of the opening must pass (its live checks fail on main too)
WALK_EXPANSION=lost-fleet WALK_FULL=1 WALK_PREFER=ships,new-planets pnpm walk:solo   # a whole game: must print walk:solo: ENDED; report its ships and new-planets lines
```

From `1-7` the Rebellion is 2 away and the T F Mars 3: both are in the Terrans' reach with their starting Q.I.C. If game D still explores nothing, say exactly what the page offered.

- [ ] **Step 3:** Replace the recording `opening-2p-lost-fleet` (game B) with its snapshot folders (delete; `pnpm recording:add <id> <name>`; `UPDATE_SNAPSHOTS=1 dotnet test ./Backend/Test/Server.Test/ --filter "FullyQualifiedName~GameListsTests"`), add `solo-explore-lost-fleet` (game D) the same way, check with `git status --short Backend/Test/Server.Test` that only files of these two recordings are listed, then `dotnet test ./Backend/Test/Server.Test/`: every case passes.
- [ ] **Step 4:** Stop what you started; ports free. **Step 5: Commit** (`git add scripts .claude/skills/local-dev/SKILL.md Backend/Test/Server.Test`; message `"test: the robot explores a spaceship, and the Lost Fleet games are recorded again"` with the co-author line).

If the apps cannot be started: commit Step 1 only and report that the recordings are owed.

---

### Task 6: The checks CI runs

- [ ] **Step 1:** `pnpm rules:coverage`: it exits 1 as before this plan; compare its uncovered members with a run on an export of the start commit `d1b49269` (`git archive` into a scratch folder). No member of `Logic/LostFleet/`, `Logic/ActionHandlers/Rounds/ExploreSpaceshipActionHandler.cs`, `Logic/Entities/Effects/ShuttlePlacedEffect.cs` or `Model/Board/LostFleetState.cs` may be new in the list without a truthful row in `COVERAGE-EXCEPTIONS.md` (prefer a rule test; a row's reason names the arm and why no rule test reaches it). Commit before the next step.
- [ ] **Step 2:** With a clean tree, run the `local-ci` skill on the sides the diff selects, with base `d1b49269`. It is the last thing run.
- [ ] **Step 3:** Report the `local-ci` table, the coverage comparison, what the robot ran and what it did not.
