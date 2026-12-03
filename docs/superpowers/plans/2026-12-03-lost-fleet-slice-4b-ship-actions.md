# The Lost Fleet, slice 4b: the ships' action spaces — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A player with a shuttle on a ship can use that ship's three action spaces: pay the cost printed above the space, take its effect, and the space is covered for the rest of the round. All twelve spaces of the four ships work, the server offers them, the Ships view of the website shows and takes them, and the robot uses one.

**Architecture:** One new `ActionType.ShipAction` carrying the ship and the space. The twelve spaces are data (`ShipActions`): cost and effect per space, read from the ship pictures. Effects that are complete in themselves are applied by the handler; effects that need a target (an upgrade, a Gaia project, a mine) reuse the engine's own idiom for the terraforming power action: a temporary mark on the player plus a forced next move through the existing handler, which reads the mark. The research board's Q.I.C. actions stay in play in a Lost Fleet game until slice 4c, which removes them together with giving the Automa its ship tiles.

**Tech Stack:** C# / .NET 11 (Engine, Server, xunit), SvelteKit 5 (`Frontend/Web`), Playwright scripts (`scripts/walk`).

**Spec:** `docs/superpowers/specs/2026-12-02-lost-fleet-expansion-design.md` — section "The four ships" ("Action: use a ship's action space", Website), "Constraints", "Tests and the robot", the paragraph "Slice 4 is built in parts". Rulebook text: `.rulebook/lost-fleet.txt` (git-ignored; `pdftotext -layout ~/Downloads/GP_Exp_Rule_EN_V1_Web.pdf .rulebook/lost-fleet.txt` when missing): LF p.10 "6) Action: Power and Q.I.C. Actions", LF p.13 "Appendix II: New Action Spaces", LF p.14 (its continuation).

**Branch:** `feat/lost-fleet-ship-actions`, cut from `feat/lost-fleet-ships-explore` (slice 4a). Start commit: `141a44d`. The plan was reviewed (Gate 2) on 2026-12-03 and the findings are folded in. Its pull request will target `epic/implement-lost-fleet`, never `main`; nothing is pushed and no pull request is opened by this plan. The `dev-flow` skill still names `develop/upgrade`: that branch is retired, ignore those lines.

## Global Constraints

- Enums are stored and sent as numbers and `Frontend/Web/src/lib/dto/enums.ts` mirrors them by order: new members are appended, never inserted; a new enum goes at the end of `enums.ts`.
- **Nothing new is written for a base game.** Every member this plan adds to a stored class the baseline knows (`PlayerState`) or to a view model is nullable and carries `[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]`; on the website the matching member is optional (`?:`). Each new stored member is copied in its class's `Clone()`. `Backend/Test/Engine.Test/DataAccess/StoredMembers.baseline.txt` is never edited. The stored model holds no dictionary.
- A base game has no ship, so nothing here may change how a base game plays, is stored or is shown: the base rule tests, the base recordings and their snapshots stay green and are not edited. A Lost Fleet game stored before the ships existed (no `LostFleet` in its board) is offered nothing new either.
- **Recordings.** The recordings `opening-solo-lost-fleet`, `solo-asteroid-lost-fleet` and `opening-2p-lost-fleet` hold no shuttle on any ship, so no ship action is ever offered in them: they must keep passing through every task. `solo-explore-lost-fleet` holds shuttles: from Task 4 (the offer) its replay cases fail, and Task 6 records it again — a known exception to the `api-contract` rule "a change that breaks a recorded game records it again in the same commit", because recording needs the running apps and the robot. The branch is not pushed in between.
- A task that touches a view model, an enum the website reads, an action or what the views offer follows the `api-contract` skill: both sides in that task's commit. The lists kept by hand for a new action: the `[JsonDerivedType]` list of `PlayerAction`, its `[AvailableInPhase]` attribute, its `*ActionViewModel`, its case in `ActionReader`, its workflow in `lib/game-page/workflows/` and its case in `workflows/utils.ts`.
- A move that is not allowed is refused the engine's usual way (handled false, a message), never by an exception. `InitializeImpl` of a handler runs before `Validate` and also when a rollback replays stored actions without validation: it must never throw for a game without ships, outside the rounds, or for a player without a faction.
- `ActionEffectsApplier` applies effects by class in its own hand-written order: a new effect class is placed in it.
- **The local database is shared with the owner's other checkout, whose apps may be running on ports 5080 and 3000.** Never reset the database, never stop the stack, never kill a process this session did not start. This plan adds no migration. Robot runs use this checkout's apps on ports 5090 and 3010 (the `local-dev` skill, "Recordings and the walk").
- A task's own check is the narrow command its steps name. Nobody runs the `local-ci` skill before the last task.
- Every commit is made on `feat/lost-fleet-ship-actions`; its message ends with the `Co-Authored-By:` line that your own session's attribution notice gives (written `<co-author line>` below). Commits are signed by the repository's configuration: never pass `--no-gpg-sign`.
- Rule tests: one row of `Backend/Test/Rules.Test/CHECKLIST.md` per rule, ids `LF-SHIP-NN` continuing the table `### Ships` (the last id there is LF-SHIP-14), expected values from the rulebook (`LF p.N`) and the ship pictures (`LF art Boards/Ships/<ship>.webp`), never from the engine; tests in `Backend/Test/Rules.Test/LostFleet/` with `[Trait("Rule", id)]`; a test that is not a rule carries `[Trait("Kind", "Other")]`. Games come from `RuleGame.StartLostFleet(...)` (2 players: the Twilight on `I1-0`, the T F Mars on `I3-0`, the Eclipse on `I5-0`) and `RuleGame.StartLostFleetSolo(person, automa)` (the Rebellion in place of the Twilight), arranged with the scenario shortcuts; a shuttle is put on a ship with `EditGame` (add a `ShuttleOnShip` to the ship's list) so that a test does not have to explore first. Never call `BoardShape` on a Lost Fleet map.
- Shell commands run from the repository root unless a step says otherwise. C# files use tabs. Comments say why, in plain English.

## The twelve spaces (LF p.10, p.13, p.14; LF art Boards/Ships)

A space is used as the action of a turn by a player who has a shuttle on that ship, while it is not covered; the cost above it is paid; it is then covered by an action token until the end of the round, for everybody (LF p.10). Spaces are numbered 1 to 3 from left to right on each ship's picture. "Power" is power spent from area III, as for a power action of the research board (burning from area II to reach it is allowed, as there).

| Ship | Space | Cost | Effect |
|---|---|---|---|
| Twilight | 1 | 3 Q.I.C. | Score one of your federation tokens again, with all its immediate effects (LF p.13) |
| Twilight | 2 | 3 power + 2 ore | Upgrade one of your trading stations to a research lab at no further cost (LF p.13); the tech tile of a research lab follows as usual |
| Twilight | 3 | 1 knowledge | +3 range for a mine, a Gaia project or an exploration that must follow (LF p.14: as the base special action "+3 range") |
| Rebellion | 1 | 3 Q.I.C. | Gain a tech tile, as the base Q.I.C. action (LF p.13) |
| Rebellion | 2 | 3 power + 1 ore | Upgrade one of your mines to a trading station at no further cost (LF p.13) |
| Rebellion | 3 | 2 knowledge | Gain 2 credits and 1 Q.I.C. (LF art) |
| T F Mars | 1 | 2 Q.I.C. | Gain 2 VP, plus 1 VP for each of your standard tech tiles, covered or not (LF p.13) |
| T F Mars | 2 | 2 power | Start a Gaia project without moving power tokens to the Gaia area; the transdim planet becomes a Gaia planet at once (LF p.14). The planet must be in range (Q.I.C. allowed) and a Gaiaformer is used as usual: it stands on the planet until the mine is built |
| T F Mars | 3 | 3 credits | 1 free terraforming step for a mine that must follow, as the base power action (LF p.14) |
| Eclipse | 1 | 2 Q.I.C. | Gain 2 VP, plus 1 VP for each planet type you have colonized (LF p.13: the base number is 2) |
| Eclipse | 2 | 3 power + 2 knowledge | Advance 1 level in a research area of your choice; the usual rules for level 5 apply (LF p.14) |
| Eclipse | 3 | 6 credits | Build a mine on asteroids in range at no extra cost: no Gaiaformer is needed or used and the mine itself is free; Q.I.C. may extend the range (LF p.14) |

**Author's calls** (the rulebook is silent): (1) a space whose effect cannot be carried out at all (no federation token to score again, no trading station or mine to upgrade or no spare building for it, no research area that can advance, no free transdim planet or no asteroids in reach, no available Gaiaformer for the Gaia project, no mine left to build) cannot be used: the move is refused before anything is paid; (2) after the T F Mars' terraforming step the mine that follows cannot be on asteroids or a Gaia planet, as after the base power action (slice 3's call); (3) the Lantids may use the Eclipse's asteroid mine beside another player's mine on asteroids: it is free like any mine of that action; (4) the Nevlas' and the Taklons' special ways of paying power (the planetary institute's doubled tokens, the brainstone) apply to the power part of a ship's cost exactly as to a power action; (5) LF p.13 describes the Twilight's and the Rebellion's power actions in one sentence ("upgrade a Mine to a Trading Station, or a Trading Station to a Research Lab"): each ship gives the one upgrade its picture shows (a research lab on the Twilight for 3 power and 2 ore, a trading station on the Rebellion for 3 power and 1 ore), not a choice of both; (6) the Taklons may pay the T F Mars' 2 power with the brainstone when their ordinary tokens in area III are fewer than 2: the brainstone goes to area I and its third power is lost; with 2 ordinary tokens there, those are spent.

Calls (2), (5) and (6) were confirmed by the owner on 2026-12-03; the others stand until the owner says otherwise.

**A known gap this part inherits and does not fix:** while a free research step or a tech-tile choice is pending, the engine's turn check accepts another main action (it is so today for the Q.I.C. tech tile). The Eclipse's research step and the Rebellion's tech tile inherit it.

Not in this part (rows `not-implemented`): the Q.I.C. actions of the research board are covered in a Lost Fleet game, the Automa's ship tiles and its marks when a person uses a ship action (slice 4c); the ship's standard tech tile as a choice of the Rebellion's "gain a tech tile" (slice 4d).

## Review Focus

1. A player is never left with a forced move they cannot make: every follow-up effect is checked before the cost is paid (author's call 1), the offer leaves out a space whose owed move has no target the player can still pay for, and a rollback to before the ship action undoes everything. Tests in Tasks 2, 3 and 4.
2. The temporary mark never leaks: it is cleared when its follow-up move is made, it does not change an ordinary upgrade, Gaia project or mine of a later turn, and a base game never has it. Tests in Tasks 2 and 3.
3. A space used by one player is refused to the other for the rest of the round and free again in the next round; a player without a shuttle on that ship is refused. Tests in Task 1.
4. Power is paid as for a power action: burning from area II when area III is short, the Nevlas with their institute, the Taklons' brainstone, and no area ever goes below zero (the 2-power space with the brainstone). Tests in Tasks 1 and 3.
5. What the server offers is what the engine accepts, for the twelve spaces and for each forced follow-up move. Tests in Task 4.

---

### Task 1: The action spaces in the state, the action, and the six effects that are complete in themselves

Follow the `api-contract` skill: both sides of the contract in this task's commit. (Enums the website mirrors gain members.)

**Files:**
- Create: `Backend/Libraries/Engine/Logic/LostFleet/ShipActions.cs`
- Modify: `Backend/Libraries/Engine/Model/Board/LostFleetState.cs` (`ShipState`)
- Modify: `Backend/Libraries/Engine/Enums/ActionType.cs`, `Backend/Libraries/Engine/Enums/MoveEventKind.cs` (the enum `ActionSpaceKind` in it); `Frontend/Web/src/lib/dto/enums.ts`
- Create: `Backend/Libraries/Engine/Model/Actions/ShipActionAction.cs`; Modify: `Backend/Libraries/Engine/Model/Actions/PlayerAction.cs` (the `[JsonDerivedType]` list)
- Create: `Backend/Libraries/Engine/Logic/ActionHandlers/Rounds/ShipActionHandler.cs`, `Backend/Libraries/Engine/Logic/Entities/Effects/ShipActionUsedEffect.cs`; Modify: `Backend/Libraries/Engine/Logic/ActionEffectsApplier.cs`
- Modify: `Backend/Libraries/Engine/Logic/GameManager.cs` (the end-of-round reset in `PerformUpkeep`, where the power and Q.I.C. action spaces are made available again)
- Modify: `Backend/Test/Rules.Test/CHECKLIST.md`; Create: `Backend/Test/Rules.Test/LostFleet/ShipActionTests.cs`

**Interfaces — produces:**

```csharp
// ShipState gains (a class the baseline does not know: no attribute needed; copied in Clone())
public List<int> UsedActions { get; set; } = new();          // the spaces (1..3) covered this round

// Logic/LostFleet/ShipActions.cs
public enum ShipActionEffect
{
	RescoreFederationToken, UpgradeTradingStationToResearchLab, RangeBoost,      // Twilight 1, 2, 3
	GainTechnologyTile, UpgradeMineToTradingStation, GainCreditsAndQic,          // Rebellion 1, 2, 3
	PointsPerStandardTechTile, InstantGaiaProject, TerraformingStep,             // T F Mars 1, 2, 3
	PointsPerPlanetType, ResearchStep, AsteroidMine                              // Eclipse 1, 2, 3
}
public sealed record ShipActionSpace(Spaceship Ship, int Space, Resources Cost, ShipActionEffect Effect);
public static class ShipActions
{
	public const int Spaces = 3;
	public static IReadOnlyList<ShipActionSpace> All { get; }                    // the twelve, costs as in the table (Resources.Power for power)
	public static ShipActionSpace Get(Spaceship ship, int space);                // null when space is not 1..3
	public static string Describe(Resources cost);                              // "3 Q.I.C.", "3 power and 2 ore", "1 knowledge", "6 credits", ...
}

// ActionType.ShipAction — appended after ExploreSpaceship, [AvailableInPhase(GamePhase.Rounds)], [Description("use a spaceship's action")]
// ActionSpaceKind.Ship — appended; a move event of a used ship space has Space = ActionSpaceKind.Ship and SpaceId = (int)ship * 10 + space
public class ShipActionAction : PlayerAction { public override ActionType Type => ActionType.ShipAction; public Spaceship Ship { get; set; } public int Space { get; set; } }
// ShipActionUsedEffect(Spaceship ship, int space): adds the space to the ship's UsedActions and records MoveEventKind.ActionSpaceUsed as above
```

`ShipActionHandler`. `Validate`, in this order, each a clean refusal:

| Check | Message |
|---|---|
| the game is not in its rounds | `A spaceship's action can only be used during the rounds.` |
| the game has no such ship | `This spaceship is not part of this game.` |
| the space is not 1, 2 or 3 | `This spaceship has no such action space.` |
| the player has no shuttle on the ship | `You need an Exploration Shuttle on this spaceship.` |
| the space is covered | `This action space was already used this round.` |
| the cost cannot be paid | `You cannot pay {cost} for this action.` ({cost} from `ShipActions.Describe`) |
| the effect cannot be carried out | the effect's own message, below |

Paying. Facts of the code that decide how:
- `ResourceUtils.ApplyCost` spends the `Power` of a `ResourcesCost` as a number of tokens, exactly as given: the Nevlas' halving (planetary institute built: half, rounded up) is applied when the cost is built, as the private `PowerActionHandler.GetActionCost` does (lift that rule into a helper both handlers call, or repeat it; `PowerActionHandler`'s behaviour stays identical).
- `ResourceUtils.CanPayCost` checks power in area III without burning: check the part of the cost that is not power with it, and the power part with `ResourceUtils.CanPayPowerCost(rawPower, ctx)`, which also says how many tokens to burn.
- Compute "can pay" and the tokens to burn in `InitializeImpl`, as `PowerActionHandler` does: a rollback replays stored actions without `Validate`.
- Effects, in order: the burn (through `ConversionsActionHandler`, as `PowerActionHandler.HandleImpl`), then one `ResourcesCost` holding the tokens to spend and the rest of the cost, then `ShipActionUsedEffect`, then the space's effect.
- The Taklons and a 2-power cost (author's call 6): `CanPayPowerCost` counts a brainstone in area III as 3, but `ApplyCost` spends the brainstone only for a cost of 3 or more, so a 2-power cost with the brainstone and fewer than 2 ordinary tokens would drive area III below zero. In that case state the power of the `ResourcesCost` as 3 (the brainstone's value): `ApplyCost` then moves the brainstone to area I and no ordinary token. The only 2-power space is the T F Mars' space 2, which Task 3 opens: Task 3's test pins this, write the rule here.

This task's six effects, each followed by the decision that ends a main action (`PerformConversionOrPassTurnDecision`) unless it raises a decision of its own:
- `RescoreFederationToken`: exactly what `QicActionHandler` does for `QicActionType.RescoreFederationBonus` (one token or all of one type: its gains at once; otherwise `SelectFederationTokenToScoreDecision`). Refused with `You have no federation token to score again.` when the player has none. Share the code with `QicActionHandler` (a small helper both call) and keep that handler's behaviour identical: the helper adds no move event (the base path records none today; adding one would change the base recordings), and `QicActionHandler` keeps answering a player without a token the way it does today, while the ship action refuses in `Validate`.
- `GainTechnologyTile`: a `ChooseTechnologyTileDecision`, as the base Q.I.C. action.
- `GainCreditsAndQic`: `ResourcesGain` of 2 credits and 1 Q.I.C., source text "Spaceship action".
- `PointsPerStandardTechTile`: `PointsGain(2 + the number of the player's standard tech tiles, "Spaceship action")`.
- `PointsPerPlanetType`: `PointsGain(2 + KnownPlanetTypes.Count, "Spaceship action")`.
- `ResearchStep`: a `FreeTechnologyStepDecision` (the player's next `ResearchTechnologyAction` then costs no knowledge and the usual level rules apply). Refused with `You cannot advance in any research area.` when `ResearchUtils.CanPlayerAdvanceToLevel` allows no area.
The other six effects are refused in this task with `This action space is not available yet.` (Tasks 2 and 3 replace that line; a test here pins it for the T F Mars' space 2, and Task 3 removes that test).

Round end: where `GameManager.PerformUpkeep` makes the power and Q.I.C. action spaces available again, every ship's `UsedActions` is emptied (when the board has a `LostFleet`).

- [ ] **Step 1: Add the checklist rows** to "### Ships":

```markdown
| LF-SHIP-15 | A player with an Exploration Shuttle on a spaceship can use its action spaces; without a shuttle there they cannot | LF p.10 | tested |
| LF-SHIP-16 | A spaceship's action space is covered by an action token when used and cannot be used again by anyone that round; the tokens leave at the end of the round | LF p.10; LF p.12 | tested |
| LF-SHIP-17 | The cost printed above a spaceship's action space is paid: Q.I.C., power with ore or knowledge, knowledge, or credits | LF p.10; LF art Boards/Ships | tested |
| LF-SHIP-18 | Twilight, Q.I.C. action (3 Q.I.C.): score one of your federation tokens again, with all its immediate effects | LF p.13; LF art Boards/Ships/Twilight.webp | tested |
| LF-SHIP-19 | Rebellion, Q.I.C. action (3 Q.I.C.): gain a tech tile | LF p.13; LF art Boards/Ships/Rebellion.webp | tested |
| LF-SHIP-20 | Rebellion, knowledge action (2 knowledge): gain 2 credits and 1 Q.I.C. | LF art Boards/Ships/Rebellion.webp | tested |
| LF-SHIP-21 | T F Mars, Q.I.C. action (2 Q.I.C.): gain 2 VP and 1 VP for each of your standard tech tiles, covered or not | LF p.13; LF art Boards/Ships/TFMars.webp | tested |
| LF-SHIP-22 | Eclipse, Q.I.C. action (2 Q.I.C.): gain 2 VP and 1 VP for each planet type you have colonized | LF p.13; LF art Boards/Ships/Eclipse.webp | tested |
| LF-SHIP-23 | Eclipse, power action (3 power and 2 knowledge): advance 1 level in a research area of your choice, with the usual rules for level 5 | LF p.14; LF art Boards/Ships/Eclipse.webp | tested |
```

- [ ] **Step 2: Write the failing tests** (`ShipActionTests.cs`; the class summary says which ship lies where and how a shuttle is arranged):

```csharp
[Fact][Trait("Rule", "LF-SHIP-15")] public void AShuttleOnTheShipOpensItsActionSpaces()
// with a shuttle on the Eclipse: its space 1 is accepted; without one: refused cleanly with "Exploration Shuttle"
[Fact][Trait("Rule", "LF-SHIP-16")] public void AUsedSpaceIsCoveredUntilTheEndOfTheRound()
// both players have a shuttle on the Eclipse: after the first uses space 1 the second is refused ("already used this
// round") and may use space 2... (arrange what space 2 needs); after SkipToRound(next) space 1 is accepted again
[Theory][Trait("Rule", "LF-SHIP-17")]
[InlineData(Spaceship.Twilight, 1, 3, 0, 0, 0, 0)]   // ship, space, Q.I.C., power, ore, knowledge, credits
[InlineData(Spaceship.Twilight, 2, 0, 3, 2, 0, 0)]  [InlineData(Spaceship.Twilight, 3, 0, 0, 0, 1, 0)]
[InlineData(Spaceship.Rebellion, 1, 3, 0, 0, 0, 0)] [InlineData(Spaceship.Rebellion, 2, 0, 3, 1, 0, 0)] [InlineData(Spaceship.Rebellion, 3, 0, 0, 0, 2, 0)]
[InlineData(Spaceship.TFMars, 1, 2, 0, 0, 0, 0)]    [InlineData(Spaceship.TFMars, 2, 0, 2, 0, 0, 0)]    [InlineData(Spaceship.TFMars, 3, 0, 0, 0, 0, 3)]
[InlineData(Spaceship.Eclipse, 1, 2, 0, 0, 0, 0)]   [InlineData(Spaceship.Eclipse, 2, 0, 3, 0, 2, 0)]   [InlineData(Spaceship.Eclipse, 3, 0, 0, 0, 0, 6)]
public void EachSpaceHasTheCostPrintedAboveIt(Spaceship ship, int space, int qic, int power, int ore, int knowledge, int credits)
// ShipActions.Get(ship, space).Cost holds exactly these numbers
[Fact][Trait("Rule", "LF-SHIP-17")] public void TheCostIsPaidAndPowerIsPaidAsForAPowerAction()
// Eclipse space 2 (3 power, 2 knowledge): with 3 tokens in area III and 2 knowledge both are spent (the tokens go to
// area I); with 1 knowledge refused cleanly ("cannot pay"); with 2 tokens in area III and 2 in area II one token is
// burnt to reach 3 (as the power action tests of Rules.Test/Research/PowerActionTests.cs expect it); the Nevlas with
// their institute pay with 2 tokens; the Taklons' brainstone in area III counts 3
[Fact][Trait("Rule", "LF-SHIP-18")] public void TheTwilightScoresAFederationTokenAgain()
// a player with one federation token (arranged as Rules.Test/Federations tests arrange an owned token): 3 Q.I.C. are
// spent and the token's gains arrive again; with tokens of two types the choice is asked and the chosen one scores;
// without any token: refused cleanly ("no federation token"), nothing paid
[Fact][Trait("Rule", "LF-SHIP-19")] public void TheRebellionGivesATechTile()
// solo board (StartLostFleetSolo): 3 Q.I.C. spent, then a ChooseTechnologyTileAction for a standard tile is accepted
// and the tile is the player's
[Fact][Trait("Rule", "LF-SHIP-20")] public void TheRebellionTurnsKnowledgeIntoCreditsAndAQic()   // -2 knowledge, +2 credits, +1 Q.I.C.
[Fact][Trait("Rule", "LF-SHIP-21")] public void TheTFMarsScoresStandardTechTiles()
// with 0 tiles 2 VP; with 2 standard tiles, one of them covered by an advanced tile, 4 VP
[Fact][Trait("Rule", "LF-SHIP-22")] public void TheEclipseScoresPlanetTypes()   // 2 known types: 4 VP
[Fact][Trait("Rule", "LF-SHIP-23")] public void TheEclipseAdvancesAResearchArea()
// 3 power and 2 knowledge spent; the next ResearchTechnologyAction costs no knowledge and raises the chosen area by 1;
// a player who cannot advance anywhere (all areas at their limit: arrange it) is refused cleanly, nothing paid
[Fact][Trait("Kind", "Other")] public void AShipActionIsRefusedInABaseGameAndOutsideTheRounds()
// base game: "not part of this game"; initial placement of a Lost Fleet game: "during the rounds"; both clean, game unchanged
[Fact][Trait("Kind", "Other")] public void ASpaceOutsideOneToThreeIsRefused()   // space 0 and 4: "no such action space"
[Fact][Trait("Kind", "Other")] public void ARollbackReplaysAShipAction()        // as ExploreSpaceshipTests.ARollbackReplaysAnExploration
```

- [ ] **Step 3:** fail (compile error), **Step 4:** implement, **Step 5:** run `dotnet test ./Backend/Test/Rules.Test/ --filter "Status!=KnownBug"`, `dotnet test ./Backend/Test/Engine.Test/ --filter "Category!=LocalSupabase"`, `dotnet test ./Backend/Test/Server.Test/`, `cd Frontend/Web && pnpm check`: all PASS (every recording included: nothing is offered yet), 0 errors.

- [ ] **Step 6: Commit**

```bash
git add Backend Frontend/Web/src/lib/dto
git commit -m "feat(engine): the action spaces of the spaceships" -m "A shuttle opens a ship's three spaces: pay the cost, take the effect, the space is covered until the round ends. Six of the twelve effects; the six that need a target follow." -m "<co-author line>"
```

---

### Task 2: The mark, and the four effects that lead to an upgrade or a mine

Follow the `api-contract` skill: both sides of the contract in this task's commit. (The stored `PlayerState` gains a member.)

**Files:**
- Modify: `Backend/Libraries/Engine/Model/Players/PlayerState.cs`, `Backend/Libraries/Engine/Model/PlayerInGame.cs` (`ClearTempEffects`)
- Modify: `Backend/Libraries/Engine/Logic/ActionHandlers/Rounds/ShipActionHandler.cs`, `UpgradeExistingStructureActionHandler.cs`
- Modify: `Backend/Libraries/Engine/Logic/GameManager.cs` (the message of `CheckTheTurnAllowsTheAction`)
- Modify: `Backend/Test/Rules.Test/CHECKLIST.md`; Create: `Backend/Test/Rules.Test/LostFleet/ShipActionTargetTests.cs`

**Interfaces:**
- Consumes: Task 1.
- Produces:
  - `PlayerState.PendingShipEffect` (`ShipActionEffect?`, `[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]`, copied in `Clone()`): set by a ship action whose effect needs a target, cleared by `PlayerInGame.ClearTempEffects` (which already clears the temporary terraforming steps and the range bonus; `ClearTempStatsEffect` calls it). A new effect class may set it; place any new effect class in `ActionEffectsApplier`.
  - Four effects, each ending with `PassTurnToPlayerEffect(Player.Id, <the forced moves>)` as the terraforming power action does (no decision). The same player stays current, so nobody, the Automa included, plays in between:

| Effect | Mark | Forced next move | Refused up front when (message) |
|---|---|---|---|
| `RangeBoost` | none: `RangeBoostGain(3)` | `ColonizePlanet`, `StartGaiaProject`, `ExploreSpaceship` (as the range booster leaves them in a game with ships) | nothing (as the booster; the server's offer guards it, Task 4) |
| `TerraformingStep` | none: `TempTerraformationStepsGain(1)` | `ColonizePlanet` | the player has no mine left (`You have no mine left to build.`) |
| `UpgradeMineToTradingStation` | the effect | `UpgradeExistingStructure` | no mine on the map that can be upgraded, or no trading station left (`You have no mine to upgrade to a trading station.`) |
| `UpgradeTradingStationToResearchLab` | the effect | `UpgradeExistingStructure` | no trading station on the map, or no research lab left (`You have no trading station to upgrade to a research lab.`) |

    "A mine that can be upgraded" leaves out the Lantids' mines beside another player's building: `CanUpgradeSelectedBuilding` refuses those.
  - `UpgradeExistingStructureActionHandler`, while the mark is one of the two upgrades: the upgrade must be exactly that one (otherwise refused: `Your spaceship action upgrades a mine to a trading station.` / `Your spaceship action upgrades a trading station to a research lab.`); it costs nothing (leave the cost out, and skip the payment check inside `CanUpgradeSelectedBuilding`, which today refuses a player who cannot pay the normal price); everything else of an upgrade happens as usual (income, VP of the round's tile, power for the neighbours, the tech tile of a research lab); the mark is cleared by adding `ClearTempStatsEffect` — this handler adds none today, so add it only under the mark. Without the mark the handler behaves exactly as before.
  - While a follow-up is owed, any other move than the forced one is refused by the engine's turn check as for the terraforming power action (conversions stay allowed, as there); make its message name the move that is owed.
  - `InstantGaiaProject` and `AsteroidMine` stay refused with `This action space is not available yet.` (Task 3).

- [ ] **Step 1: Add the checklist rows:**

```markdown
| LF-SHIP-24 | Twilight, power action (3 power and 2 ore): upgrade a trading station to a research lab at no further cost | LF p.13; LF art Boards/Ships/Twilight.webp | tested |
| LF-SHIP-25 | Twilight, knowledge action (1 knowledge): +3 range for a mine, a Gaia project or the exploration of a spaceship | LF p.14; LF art Boards/Ships/Twilight.webp | tested |
| LF-SHIP-26 | Rebellion, power action (3 power and 1 ore): upgrade a mine to a trading station at no further cost | LF p.13; LF art Boards/Ships/Rebellion.webp | tested |
| LF-SHIP-27 | T F Mars, credit action (3 credits): 1 free terraforming step for a mine | LF p.14; LF art Boards/Ships/TFMars.webp | tested |
```

- [ ] **Step 2: Write the failing tests** (`ShipActionTargetTests.cs`):

```csharp
[Fact][Trait("Rule", "LF-SHIP-24")] public void TheTwilightUpgradesATradingStationToAResearchLabForFree()
// 3 power and 2 ore spent by the ship action; the upgrade that follows is accepted for a player with no ore and no
// credits left, spends nothing, the research lab stands, and the tech tile choice follows as for any research lab; an
// upgrade to a planetary institute, or of a mine, in its place is refused cleanly
[Fact][Trait("Rule", "LF-SHIP-25")] public void TheTwilightGivesThreeMoreRange()
// 1 knowledge spent; a mine 4 away (range 1) is then accepted without Q.I.C.; an exploration of a ship 4 away is
// accepted too; the bonus is gone afterwards
[Fact][Trait("Rule", "LF-SHIP-26")] public void TheRebellionUpgradesAMineToATradingStationForFree()
// solo board: the upgrade costs nothing (with and without a neighbour); VP of a round tile for trading stations are
// gained; the neighbour's power offer arrives as usual
[Fact][Trait("Rule", "LF-SHIP-27")] public void TheTFMarsGivesAFreeTerraformingStep()
// 3 credits spent; a mine on a planet 1 step away then costs the mine only; a mine on asteroids is refused (author's call 2)
[Theory][Trait("Kind", "Other")]
[InlineData(Spaceship.Twilight, 2, "no trading station")] [InlineData(Spaceship.Rebellion, 2, "no mine to upgrade")]
public void AnUpgradeSpaceWithNothingToUpgradeIsRefusedBeforeAnythingIsPaid(Spaceship ship, int space, string reason)
// author's call 1: a player who can pay but has no such building (and, for the Rebellion, the Lantids whose only mine
// stands beside another player's): refused cleanly; resources and the space unchanged
[Fact][Trait("Kind", "Other")] public void TheMarkLeavesWithItsUpgradeAndNeverTouchesAnOrdinaryOne()
// after the free upgrade PendingShipEffect is null; a later ordinary upgrade costs its usual price
[Fact][Trait("Kind", "Other")] public void WhileAFollowUpIsOwedOtherMovesAreRefused()
// after the Rebellion's power action a mine or a pass is refused cleanly and the message names the upgrade
[Fact][Trait("Kind", "Other")] public void ARollbackUndoesAShipActionAndItsFollowUp()
// roll back to before the ship action: resources, the space, the building and the mark are as before
[Fact][Trait("Kind", "Other")] public void ABaseGamesUpgradeIsUntouched()
// a base game: an upgrade costs and does exactly what it did (values as the base rule tests state them); the stored
// document of a base game holds no "PendingShipEffect"
```

- [ ] **Step 3:** fail, **Step 4:** implement, **Step 5:** run `dotnet test ./Backend/Test/Rules.Test/ --filter "Status!=KnownBug"`, `dotnet test ./Backend/Test/Engine.Test/ --filter "Category!=LocalSupabase"` (the stored-members guard checks the new member of `PlayerState`), `dotnet test ./Backend/Test/Server.Test/`: all PASS.

- [ ] **Step 6: Commit**

```bash
git add Backend
git commit -m "feat(engine): spaceship actions that lead to an upgrade or a mine" -m "Free upgrades, +3 range and a free terraforming step: each forces its next move through the move's own handler; the upgrades mark the player so that the handler knows the upgrade is paid." -m "<co-author line>"
```

---

### Task 3: A Gaia planet at once, and a mine on asteroids without a Gaiaformer

**Files:**
- Modify: `Backend/Libraries/Engine/Logic/ActionHandlers/Rounds/ShipActionHandler.cs`, `StartGaiaProjectActionHandler.cs`, `ColonizePlanetActionHandler.cs`; `Backend/Libraries/Engine/Logic/Utils/ColonizationUtils.cs`
- Create: `Backend/Libraries/Engine/Logic/Entities/Effects/PlanetTurnedGaiaEffect.cs`; Modify: `Backend/Libraries/Engine/Logic/ActionEffectsApplier.cs`
- Modify: `Backend/Test/Rules.Test/CHECKLIST.md`, `Backend/Test/Rules.Test/LostFleet/ShipActionTargetTests.cs`, `ShipActionTests.cs` (remove the "not available yet" test)

**Interfaces:**
- Consumes: Tasks 1 and 2 (`PlayerState.PendingShipEffect`, cleared by `ClearTempStatsEffect`; the forced-move idiom).
- Produces: the last two effects, each setting the mark and ending with `PassTurnToPlayerEffect(Player.Id, <the forced move>)`:

| Effect | Forced next move | Refused up front when (message) |
|---|---|---|
| `InstantGaiaProject` | `StartGaiaProject` | no available Gaiaformer, or no free transdim planet in reach with the player's Q.I.C. (`You cannot start a Gaia project now.`) |
| `AsteroidMine` | `ColonizePlanet` | no mine left, or no asteroids in reach with the player's Q.I.C. that the player may build on (`You have no asteroids in reach to build on.`) |

  - `StartGaiaProjectActionHandler`, while the mark is `InstantGaiaProject`: the check `HasEnoughPowerTokens` is skipped and the cost that moves tokens to the Gaia area is left out; the Q.I.C. for the range are paid as usual; after the Gaiaformer is placed the planet becomes a Gaia planet at once through `PlanetTurnedGaiaEffect(hexId)` (sets `Hex.WasGaiaformed` and records `MoveEventKind.PlanetTurnedGaia`, as the Gaia phase does for a finished project); in `ActionEffectsApplier` it is applied after `BuildingDeployedEffect`; the mark is cleared (`ClearTempStatsEffect`). The Gaiaformer comes back when the mine is built, by the existing code (`IsGaiaformedTransdim` makes that mine cost the mine only). The Gaia phase turns only hexes that are not yet gaiaformed, so it leaves this planet alone.
  - `ColonizePlanetActionHandler` / `ColonizationUtils`, while the mark is `AsteroidMine`: the target must be asteroids (otherwise refused: `Your spaceship action builds a mine on asteroids.`); no Gaiaformer is needed or retired; the mine costs nothing but the Q.I.C. for the range; the mark is cleared. Split "the mine is free" from "a Gaiaformer is retired" in `ColonizationUtils` (today one predicate, `RetiresAGaiaformer`, decides both): an ordinary asteroid mine keeps both, this one is free without retiring. The server's `PayableColonization` reads the same predicate: keep its ordinary answers unchanged (its tests stay green).
  - Without the mark both handlers behave exactly as before.

- [ ] **Step 1: Add the checklist rows:**

```markdown
| LF-SHIP-28 | T F Mars, power action (2 power): start a Gaia project without moving power tokens to the Gaia area; the transdim planet becomes a Gaia planet at once and can take a mine later in the same round | LF p.14; LF art Boards/Ships/TFMars.webp | tested |
| LF-SHIP-29 | Eclipse, credit action (6 credits): build a mine on asteroids in range at no extra cost, without needing or discarding a Gaiaformer | LF p.14; LF art Boards/Ships/Eclipse.webp | tested |
| LF-SHIP-30 | In a Lost Fleet game the Q.I.C. actions of the research board are covered and cannot be used | LF p.10 | not-implemented |
| LF-SHIP-31 | In the solo game a spaceship action the person uses is marked on the Automa's spaceship tile | LF p.11 | not-implemented |
```

- [ ] **Step 2: Write the failing tests** (added to `ShipActionTargetTests.cs`):

```csharp
[Fact][Trait("Rule", "LF-SHIP-28")] public void TheTFMarsMakesAGaiaPlanetAtOnce()
// 2 power spent; the Gaia project that follows is accepted for a player with no token to spare, moves no tokens to
// the Gaia area, the Gaiaformer stands on the planet and the hex is gaiaformed at once; in the player's next turn of
// the same round a mine there is accepted, costs the mine only, and the Gaiaformer is available again; the Gaia phase
// of the next round changes nothing there; the Terrans, the Itars and the Bal T'aks gain nothing from it
[Fact][Trait("Rule", "LF-SHIP-17")] public void TheTaklonsPayTwoPowerWithTheBrainstone()
// author's call 6: the Taklons with the brainstone and 1 ordinary token in area III use the T F Mars' space 2: the
// brainstone is in area I afterwards, the ordinary token is still in area III, no area is below zero; with 2 ordinary
// tokens in area III those two are spent and the brainstone stays
[Fact][Trait("Rule", "LF-SHIP-29")] public void TheEclipseBuildsOnAsteroidsWithoutAGaiaformer()
// 6 credits spent; with no Gaiaformer unlocked the mine on asteroids in range is accepted, costs no ore and no credits,
// retires nothing; with an available Gaiaformer it stays available; a mine on another planet in its place is refused
// cleanly; asteroids 3 away take 1 Q.I.C.
[Theory][Trait("Kind", "Other")]
[InlineData(Spaceship.TFMars, 2, "cannot start a Gaia project")] [InlineData(Spaceship.Eclipse, 3, "no asteroids in reach")]
public void ASpaceWithoutATargetIsRefusedBeforeAnythingIsPaid(Spaceship ship, int space, string reason)
// author's call 1: a player who can pay but has no target; refused cleanly; resources and the space unchanged
[Fact][Trait("Kind", "Other")] public void TheMarkLeavesWithItsMoveAndNeverTouchesAnOrdinaryMove()
// after each of the two follow-ups PendingShipEffect is null; a later ordinary asteroid mine retires a Gaiaformer and
// a later ordinary Gaia project moves its tokens
[Fact][Trait("Kind", "Other")] public void ABaseGamesGaiaProjectAndMineAreUntouched()
// a base game: a Gaia project and a mine cost and do exactly what they did (values as the base rule tests state them)
```

- [ ] **Step 3:** fail, **Step 4:** implement, **Step 5:** run `dotnet test ./Backend/Test/Rules.Test/ --filter "Status!=KnownBug"`, `dotnet test ./Backend/Test/Engine.Test/ --filter "Category!=LocalSupabase"`, `dotnet test ./Backend/Test/Server.Test/`: all PASS.

- [ ] **Step 6: Commit**

```bash
git add Backend
git commit -m "feat(engine): a Gaia planet at once and a mine on asteroids from the spaceships" -m "The T F Mars' power action starts a Gaia project that moves no tokens and turns the planet at once; the Eclipse's credit action builds a free mine on asteroids without a Gaiaformer." -m "<co-author line>"
```

---

### Task 4: The server reads the action and offers it, with its follow-up moves

Follow the `api-contract` skill: both sides of the contract in this task's commit.

**Files:**
- Create: `Backend/Libraries/ViewModels/Actions/ShipActionViewModel.cs`; Modify: `Backend/Server/Games/ActionReader.cs`
- Modify: `Backend/Libraries/ViewModels/Board/ShipViewModel.cs`, `Backend/Server/Games/Views/BoardViews.cs`; the interaction-state view model; `Backend/Server/Games/Views/ActivePlayerResolver.cs`
- Modify: `Backend/Server/Games/Views/PayableColonization.cs`
- Modify: `Frontend/Web/src/lib/dto/interfaces.ts`; Create: `Frontend/Web/src/lib/game-page/workflows/rounds-phase/ship-action.workflow.ts`; Modify: `Frontend/Web/src/lib/game-page/workflows/rounds-phase/upgrade-existing-structure.workflow.ts`, `Frontend/Web/src/lib/game-page/workflows/utils.ts`, `Frontend/Web/src/lib/utils/types.ts` (`InteractiveElementType`), `Frontend/Web/src/lib/game-page/workflows/action-workflow.base.svelte.ts` (what is clickable), `Frontend/Web/src/lib/utils/localization.ts` (texts)
- Create: `Backend/Test/Server.Test/ShipActionTests.cs`

**Interfaces:**
- Consumes: Tasks 1 to 3. The offer must come from the handler's own checks, as `ExploreSpaceshipActionHandler.ExplorableShips` does for exploring: add `public static IReadOnlyList<(ShipActionSpace Space, int? PowerToBurn)> UsableSpaces(GaiaProjectGame game, PlayerInGame player)` to `ShipActionHandler` (pure; it never changes the game and never throws).
- Produces:
  - `POST api/GaiaProject/Action/{gameId}` with `{ "Type": <ActionType.ShipAction>, "Ship": <Spaceship>, "Space": <1..3> }` (`ShipActionViewModel`).
  - `ShipViewModel.UsedActions` (`List<int>`; null when none is used and then left out: `[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]`); website `ShipDto.usedActions?: number[]`.
  - Among a player's main actions, `ActionType.ShipAction` with the description `"Spaceship action"` when `UsableSpaces` is not empty; its interaction state has the new member `ClickableShipActions`: a list of `{ Ship, Space, Cost (string, ShipActions.Describe), PowerToBurn (int?, left out when null) }` (null elsewhere and left out). Website: `InteractionStateDto.clickableShipActions?: { ship: Spaceship; space: number; cost: string; powerToBurn?: number }[]`.
  - The forced moves of Tasks 2 and 3 in the resolver's switch for the moves a player is left with (`ActivePlayerResolver`: the `switch` whose `default` throws "Action type ... not handled"). Three branches change; each must, or the view throws (a failed `Debug.Assert` stops the whole test process in a Debug build): (1) a new `case ActionType.UpgradeExistingStructure`: the hexes of the mark's upgrade in the form the normal upgrade offer uses, the Lantids' mines beside another player's left out, and the new member `UpgradeTarget` set; (2) `case ActionType.StartGaiaProject`: its assert accepts the mark `InstantGaiaProject` beside the range bonus, and under the mark the offer does not ask for power tokens (`GetStartGaiaProjectAction` requires `GaiaformingUtils.CanStartGaiaProject` today, which counts tokens): the free transdim planets in reach, for a player with an available Gaiaformer; (3) `case ActionType.ColonizePlanet`: its assert accepts the mark `AsteroidMine` beside the temporary steps and the range bonus, and under the mark only asteroid hexes in reach are offered, no Gaiaformer needed, the mine free. After the Twilight's +3 range and the T F Mars' step the existing branches serve, as after the booster and the terraforming power action. Each offered hex must be accepted by the engine.
  - `InteractionStateViewModel.UpgradeTarget` (`BuildingType?`, left out when null): the one building the forced upgrade produces. Website: `InteractionStateDto.upgradeTarget?: BuildingType`; `workflows/rounds-phase/upgrade-existing-structure.workflow.ts`, when the member is present, skips its choice of the target building and posts that one (today it derives the choices from the building's type and would offer a planetary institute, which the engine refuses under the mark). Without the member the workflow behaves exactly as before.
  - **No space is offered that would leave the player stuck.** The engine refuses a space whose effect has no target at all (author's call 1). For the Twilight's +3 range and the T F Mars' terraforming step, "a target the player can still pay for" is judged by the resolver, as it is today for the range booster and the terraforming power action (`SomePlanetMightBePaid`, `SomeShipMightBeExplored`, the available Gaiaformers: read the booster's and the power actions' offers in `ActivePlayerResolver`). The offer filters `UsableSpaces` the same way: `RangeBoost` with the booster's condition, `TerraformingStep` with the 1-step power action's, both judged on what the player holds after the ship's cost. `PayableColonization.MightPay` knows only "power spent first" today: give it the credits and the knowledge spent first too (optional parameters, default 0, so every existing call is unchanged).
  - **The website's workflow** (the robot relies on these texts): the menu entry **"Spaceship action"**; first message **"Select a spaceship's action"**, shown on the Ships view (`ActiveView.Ships`) with the offered spaces clickable (`InteractiveElementType.ShipAction`, appended; the element id is `ship * 10 + space`); confirmation **"Use the {ship}'s action: {text}? It costs {cost}."** with " Burn {n} power first." appended when power must be burnt; the posted action `{ Type: ActionType.ShipAction, Ship, Space }`. The twelve texts ({text}) in `localization.ts`, keyed by ship and space: "score a federation token again", "upgrade a trading station to a research lab for free", "+3 range", "gain a tech tile", "upgrade a mine to a trading station for free", "gain 2 credits and 1 Q.I.C.", "2 VP and 1 VP per standard tech tile", "a Gaia project that turns the planet at once", "1 free terraforming step", "2 VP and 1 VP per planet type", "advance 1 research level", "a free mine on asteroids". Modelled on `power-or-qic-action.workflow.ts`. Until Task 5 draws the spaces on the Ships view, the workflow type-checks and builds but its spaces cannot be clicked: that is expected.

- [ ] **Step 1: Write the failing tests** (`ShipActionTests.cs` of Server.Test, built as `ExploreSpaceshipTests.cs` builds its games):

```csharp
[Fact] public async Task TheSpacesAPlayerCanUseAreOfferedWithTheirCostAndAcceptedWhenPosted()
// a player with shuttles on two ships and plenty of resources: every offered space, posted on a fresh copy of the game,
// answers handled true; a space the player cannot pay, a covered one and a ship without their shuttle are not offered;
// the view's ship then lists the used space in usedActions
[Fact] public async Task EachFollowUpMoveIsOfferedAndEveryOfferedHexIsAccepted()
// after each of the six target effects the view offers exactly the owed move(s); every hex it lists is accepted
[Fact] public async Task NothingIsOfferedWithoutShipsOrWithoutAShuttle()
// a recorded base game, and a Lost Fleet game without a shuttle: no ShipAction among the actions, no
// clickableShipActions and no usedActions key anywhere in the view
[Fact] public async Task ThePowerToBurnIsTold()   // 2 tokens in area III, 2 in area II, a 3-power space: powerToBurn 1, as the power actions tell it
[Fact] public async Task EveryOfferedSpaceLeavesItsOwedMoveATarget()
// for a spread of arranged players (rich; rich but with no mine affordable after the T F Mars' 3 credits; no planet
// and no ship in reach even with +3 range): each offered space, posted on a fresh copy, leaves a view that offers at
// least one target for the owed move; the T F Mars' step and the Twilight's range are not offered to the players who
// could not use them
[Fact] public async Task TheForcedUpgradeNamesItsTargetBuilding()
// after the Twilight's power action the view's forced upgrade lists the trading stations and upgradeTarget is the
// research lab; an ordinary upgrade offer of a base game has no upgradeTarget key
```

- [ ] **Step 2:** fail, **Step 3:** implement, **Step 4:** run `dotnet test ./Backend/Test/Server.Test/` and `cd Frontend/Web && pnpm check && pnpm build`. Expected: every case passes except the replay cases of `solo-explore-lost-fleet` (its recorded views offered no ship action after the explorations: the known exception; Task 6 records it again): list exactly which cases fail; any other failing case is a real failure. 0 website errors.
- [ ] **Step 5: Commit**

```bash
git add Backend Frontend/Web/src
git commit -m "feat: spaceship actions are offered, read and posted by the page" -m "The recording solo-explore-lost-fleet is recorded again by a later commit of this part." -m "<co-author line>"
```

---

### Task 5: The Ships view shows and takes the action spaces

**Files:** `Frontend/Web/src/lib/game-page/game-board/ships/Ship.svelte`, `ship-layouts.ts`; the log's event texts (`Frontend/Web/src/lib/game-page/moves/event-parts.ts`) and the animation targets (`rg -n "ActionSpaceKind" Frontend/Web/src`).

**Interfaces — produces:** on each ship of the Ships view its three action spaces: a click layer over the space (clickable when the workflow offers it, selected when chosen, in the style `game-board/ActionSpace.svelte` gives the research board's spaces) and the action token picture (`Markers/ActionToken.webp`) over a space listed in the ship's `usedActions`. Positions by percentages in `ship-layouts.ts` (three centres and one size per ship), set on a scratch test page as the shuttle spaces were (read the four pictures first: the three octagons under the cost boxes). The log line of a used ship space reads "Used the {ship}'s action" followed by the short text of the space; the animation target of such an event is the space on the Ships view when that view is shown.

- [ ] **Step 1:** Implement. **Step 2:** `cd Frontend/Web && pnpm check && pnpm build`.
- [ ] **Step 3: Set the percentages on a test page** in the scratch folder (the four pictures with a token on each of the twelve spaces; screenshot, read, correct until every token sits on its octagon).
- [ ] **Step 4: Look at the real page once.** This checkout's apps on ports 5090 and 3010; the solo game of `scripts/fixtures/setups/lost-fleet-solo-planets.json` with the robot (`WALK_PREFER=ships`, `WALK_START_HEXES=1-7,3-16`, `WALK_AUTOMA_FACTION=11`) until the person has a shuttle on the Rebellion; and one on the T F Mars (the robot explores both in that game); then with a short throwaway Playwright script use the T F Mars' credit action (3 credits for 1 free terraforming step), which owes a mine: screenshot the confirmation (`.walk/ship-action-confirm.png`), the page asking for the mine (`.walk/ship-action-follow-up.png`) and, after building the mine it offers, the Ships view (`.walk/ship-action-used.png`), and read them: the text and cost, the owed move named and its hexes clickable, the token on the right space, the resources changed, the log line. If the T F Mars cannot be reached in that game, do the same with the Rebellion's knowledge action (no follow-up) and report that the follow-up was not seen. Open a base game: nothing new. Stop what you started.
- [ ] **Step 5: Commit** (`git add Frontend/Web/src`; message `"feat(web): the spaceships' action spaces on the Ships view"` with the co-author line). If the apps cannot be started: commit Steps 1 to 3 and report that the look is owed.

---

### Task 6: The robot uses a ship's action, and the recordings

**Files:** `scripts/walk/solo.mjs`, `.claude/skills/local-dev/SKILL.md`; under `Backend/Test/Server.Test`: `solo-explore-lost-fleet` replaced and `solo-ship-action-lost-fleet` added, each with its snapshot folders.

**Interfaces — produces:** the value `ship-actions` of `WALK_PREFER`: the solo robot chooses "Spaceship action" when it is offered, clicks an offered space on the Ships view (the first offered one, or the first of `WALK_SHIP_SPACES` that is offered: a comma list of `<ship>-<space>` with the ship's number, e.g. `2-3` for the T F Mars' credit action), confirms, and makes the follow-up move the page then asks for with its usual choices; it prints `walk:solo: ship actions: <n> used, <m> with a follow-up move` (counted from the ships' `usedActions` seen after its own moves, and from the owed moves it then made) and exits 1 with `WALK_EXPECT_SHIP_ACTION=1` when `<n>` is 0 and with `WALK_EXPECT_SHIP_FOLLOW_UP=1` when `<m>` is 0. Documented in `local-dev`.

- [ ] **Step 1:** Change `solo.mjs` and the skill text.
- [ ] **Step 2:** This checkout's apps on ports 5090 and 3010. Run, each with the two port variables in front:

```bash
WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-planets.json WALK_AUTOMA_FACTION=11 WALK_START_HEXES=1-7,3-16 WALK_PREFER=ships,ship-actions WALK_SHIP_SPACES=2-3,1-2,3-3 WALK_EXPECT_SHUTTLE=1 WALK_EXPECT_SHIP_ACTION=1 WALK_EXPECT_SHIP_FOLLOW_UP=1 STEPS=14 pnpm walk:solo   # game E: a space with a follow-up move
WALK_EXPANSION=lost-fleet WALK_SETUP=scripts/fixtures/setups/lost-fleet-solo-planets.json WALK_AUTOMA_FACTION=11 WALK_START_HEXES=1-7,3-16 WALK_PREFER=ships WALK_EXPECT_SHUTTLE=1 STEPS=8 pnpm walk:solo   # game D
WALK_EXPANSION=lost-fleet WALK_FULL=1 WALK_PREFER=ships,ship-actions,new-planets pnpm walk:solo   # a whole game: must print walk:solo: ENDED; report its three count lines
```

- [ ] **Step 3:** Replace `solo-explore-lost-fleet` (game D) and add `solo-ship-action-lost-fleet` (game E) with their snapshot folders, as the earlier parts did. `GameListsTests` keeps one snapshot folder per recording and line (`solo-explore-lost-fleet line N`): delete the old folders of `solo-explore-lost-fleet` before making the new ones, or the unused-snapshot check fails. `git status --short Backend/Test/Server.Test` lists only files of these two; `dotnet test ./Backend/Test/Server.Test/`: every case passes.
- [ ] **Step 4:** Stop what you started; ports free. **Step 5: Commit** (`git add scripts .claude/skills/local-dev/SKILL.md Backend/Test/Server.Test`; message `"test: the robot uses a spaceship's action, and its recordings"` with the co-author line). If the apps cannot be started: commit Step 1 only and report that the recordings are owed and which Server.Test cases still fail.

---

### Task 7: The checks CI runs

- [ ] **Step 1:** `pnpm rules:coverage`: it exits 1 as before this plan; compare its uncovered members with a run on an export of the start commit `141a44d`. No member of `Logic/LostFleet/`, `ShipActionHandler.cs`, `ShipActionUsedEffect.cs`, `PlanetTurnedGaiaEffect.cs` or of the three handlers this plan changed (upgrade, Gaia project, mine) may be new in the list without a truthful row in `COVERAGE-EXCEPTIONS.md` (prefer a rule test). Commit before the next step.
- [ ] **Step 2:** With a clean tree, run the `local-ci` skill on the sides the diff selects, with base `141a44d`. It is the last thing run.
- [ ] **Step 3:** Report the `local-ci` table, the coverage comparison, what the robot ran and what it did not.
