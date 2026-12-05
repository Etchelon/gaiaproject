# Coverage exceptions

Engine members the rule tests do not cover, each with the reason. `pnpm rules:coverage` compares this table with the real report: an uncovered member missing here, or a listed member that is now fully covered, fails the run.

Reason is one of `dead` (nothing reaches it), `not a rule` (plumbing, serialization, display), `known bug` (reached only by a test marked KnownBug). Member is the C# member name as written in source (`HandleAction`; the property getter `get_ActivePlayerId` is `ActivePlayerId`; constructors `.ctor`). File is relative to `Backend/Libraries/Engine`.

| File | Member | Reason | Note |
|------|--------|--------|------|
| Enums/ActionType.cs | ToDescription | not a rule | Display text of the enum value for logs and messages; the uncovered half is the fallback to the value name, or values never shown |
| Enums/AdvancedTechnologyTileType.cs | ToDescription | not a rule | Display text of the enum value for logs and messages; the uncovered half is the fallback to the value name, or values never shown |
| Enums/ArtifactType.cs | ToDescription | not a rule | Display text of the enum value for logs and messages; the uncovered half is the fallback to the value name, or values never shown |
| Enums/BuildingType.cs | ToDescription | not a rule | Display text of the enum value for logs and messages; the uncovered half is the fallback to the value name, or values never shown |
| Enums/Conversion.cs | ToDescription | not a rule | Display text of the enum value for logs and messages; the uncovered half is the fallback to the value name, or values never shown |
| Enums/FactionSelectionMode.cs | ToDescription | not a rule | Display text of the enum value for logs and messages; the uncovered half is the fallback to the value name, or values never shown |
| Enums/FederationTokenType.cs | ToDescription | not a rule | Display text of the enum value for logs and messages; the uncovered half is the fallback to the value name, or values never shown |
| Enums/FinalScoringTileType.cs | ToDescription | not a rule | Display text of the enum value for logs and messages; the uncovered half is the fallback to the value name, or values never shown |
| Enums/GamePhase.cs | ToDescription | not a rule | Display text of the enum value for logs and messages; the uncovered half is the fallback to the value name, or values never shown |
| Enums/IncomeSource.cs | ToDescription | not a rule | Display text of the enum value for logs and messages; the uncovered half is the fallback to the value name, or values never shown |
| Enums/IncomeType.cs | ToDescription | not a rule | Display text of the enum value for logs and messages; the uncovered half is the fallback to the value name, or values never shown |
| Enums/MapShape.cs | ToDescription | not a rule | Display text of the enum value for logs and messages; the uncovered half is the fallback to the value name, or values never shown |
| Enums/PendingDecisionType.cs | ToDescription | not a rule | Display text of the enum value for logs and messages; the uncovered half is the fallback to the value name, or values never shown |
| Enums/PlanetType.cs | ToDescription | not a rule | Display text of the enum value for logs and messages; the uncovered half is the fallback to the value name, or values never shown |
| Enums/PowerActionType.cs | ToDescription | not a rule | Display text of the enum value for logs and messages; the uncovered half is the fallback to the value name, or values never shown |
| Enums/QicActionType.cs | ToDescription | not a rule | Display text of the enum value for logs and messages; the uncovered half is the fallback to the value name, or values never shown |
| Enums/Race.cs | ToDescription | not a rule | Display text of the enum value for logs and messages; the uncovered half is the fallback to the value name, or values never shown |
| Enums/RoundBoosterType.cs | ToDescription | not a rule | Display text of the enum value for logs and messages; the uncovered half is the fallback to the value name, or values never shown |
| Enums/RoundScoringTileType.cs | ToDescription | not a rule | Display text of the enum value for logs and messages; the uncovered half is the fallback to the value name, or values never shown |
| Enums/RoundSubPhase.cs | ToDescription | not a rule | Display text of the enum value for logs and messages; the uncovered half is the fallback to the value name, or values never shown |
| Enums/SetupSubPhase.cs | ToDescription | not a rule | Display text of the enum value for logs and messages; the uncovered half is the fallback to the value name, or values never shown |
| Enums/SpecialActionType.cs | ToDescription | not a rule | Display text of the enum value for logs and messages; the uncovered half is the fallback to the value name, or values never shown |
| Enums/StandardTechnologyTileType.cs | ToDescription | not a rule | Display text of the enum value for logs and messages; the uncovered half is the fallback to the value name, or values never shown |
| Enums/TerraformationCost.cs | ToDescription | not a rule | Display text of the enum value for logs and messages; the uncovered half is the fallback to the value name, or values never shown |
| Enums/TurnOrderSelectionMode.cs | ToDescription | not a rule | Display text of the enum value for logs and messages; the uncovered half is the fallback to the value name, or values never shown |
| Logic/ActionContext.cs | PlayerState | not a rule | Defensive: the null branch is for an action whose player is not in the game; every move comes from a seated player |
| Logic/ActionHandlers/Rounds/AcceptOrDeclineLastStepActionHandler.cs | Validate | not a rule | Defensive: the answer comes only with the decision, which the engine asks only at level 4 (TILE-STD-15 tests both answers); an answer without it, or an acceptance below level 4, cannot happen in a valid game |
| Logic/ActionHandlers/Rounds/ChargePowerActionHandler.cs | Validate | not a rule | Defensive: `GameManager.HandleAction` refuses moves of a player who is not active before this handler runs (POWER-16 tests that refusal), and only a player asked about an offer answers it |
| Logic/ActionHandlers/Rounds/ChooseTechnologyTileActionHandler.cs | HandleImpl | not a rule | PENDING OWNER: lines 125-133 raise the recorded power value of formed federations when the 4-power tile is taken; they run in a valid game (a federation formed before the tile), but only the Ivits' expansions read that value and RB p.24 leaves formed federations as they were, so whether the value should change is open (LATER.md line 33). Lines 175-178 are dead: a step below level 5 never asks a decision (only Navigation level 5 does, through the accept-or-decline path) |
| Logic/ActionHandlers/Rounds/ChooseTechnologyTileActionHandler.cs | Validate | not a rule | Defensive: the `CurrentPhaseId != GamePhase.Rounds` arm of the check on the mine tile (lines 220-221). A tech tile is chosen only in the Rounds phase, the Gaia phase included (a sub-phase of it), so the refusal in the Gaia phase (`TheItarsCannotTakeTheMineTileInTheGaiaPhase`) goes through the sub-phase arm and no valid game reaches the other |
| Logic/ActionHandlers/Rounds/ChooseTinkeringTileActionHandler.cs | Validate | dead | The null branch of `decision.Tiles?` (line 28): the only code that makes a `ChooseTinkeringTileDecision` (`GameManager.PerformUpkeep`'s tinkering step) always gives it the tiles `TinkeringTiles.Choosable` found; the refusals for no decision and for a tile not offered are tested |
| Logic/ActionHandlers/Rounds/ConversionsActionHandler.cs | HandleImpl | not a rule | PENDING OWNER: the Taklons' brainstone coming back with an ore turned into a token after it was discarded, which the rulebook does not settle (LATER.md line 35); the `default` throw, dead since every conversion has a case |
| Logic/ActionHandlers/Rounds/ExamineArtifactActionHandler.cs | HandleImpl | dead | The `default` throw: every artifact has a case (EveryArtifactIsNowAvailable takes each of the 13) |
| Logic/ActionHandlers/Rounds/ItarsBurnPowerForTechnologyTileActionHandler.cs | Validate | not a rule | Defensive: the decision is asked only with 4 tokens in the Gaia area (RACE-ITARS-04, RACE-ITARS-05) |
| Logic/ActionHandlers/Rounds/IvitsPlaceSpaceStationActionHandler.cs | HandleImpl | not a rule | Only lines 62-75 are uncovered (a station away from the federation is tested by RACE-IVITS-14). PENDING OWNER: a space station placed next to the Ivits' federation is added to it. RB p.20 connects stations like planets but calls them no colonized planet, and RB p.14 enlarges a federation only with colonized planets: the rulebook does not settle it, and connecting the station in the next expansion gives the same power value (LATER.md line 34) |
| Logic/ActionHandlers/Rounds/IvitsPlaceSpaceStationActionHandler.cs | IsHexAvailable | dead | The Lost Planet check (lines 123-127) follows the planet check, which already refuses a Lost Planet hex (RACE-IVITS-11 tests the refusal of a planet) |
| Logic/ActionHandlers/Rounds/PassActionHandler.cs | HandleImpl | not a rule | PENDING OWNER: the Bal T'aks' Gaiaformers turned into Q.I.C. when they pass, a convenience giving what the free action of RB p.21 gives (LATER.md line 29) |
| Logic/ActionHandlers/Rounds/PassActionHandler.cs | Validate | not a rule | Defensive: a player who passed is never the active player again that round, so `GameManager.HandleAction` refuses their move first |
| Logic/ActionHandlers/Rounds/PassTurnActionHandler.cs | Validate | not a rule | Defensive: `GameManager.HandleAction` refuses moves of a player who is not active before this check |
| Logic/ActionHandlers/Rounds/PassTurnActionHandler.cs | HandleImpl | not a rule | Defensive: the null-conditional on the player's state (line 23), which a player in a started game always has |
| Logic/ActionHandlers/Rounds/PowerActionHandler.cs | HandleImpl | dead | The `default` throws of lines 52 and 66: every power action has a case. The engine's own burn (lines 37-47) is tested as ACT-POWERQIC-21 |
| Logic/ActionHandlers/Rounds/QicActionHandler.cs | HandleImpl | dead | The `default` throw: every Q.I.C. action has a case |
| Logic/ActionHandlers/Rounds/ShipActionHandler.cs | HandleImpl | dead | The `default` throw: every spaceship action effect has a case |
| Logic/ActionHandlers/Rounds/ShipActionHandler.cs | WhyTheEffectCannotBeCarriedOut | dead | The `default` throw: every spaceship action effect has a case |
| Logic/ActionHandlers/Rounds/SortIncomesActionHandler.cs | HandleImpl | dead | The `default` throw: an income to sort is always a power or power token income |
| Logic/ActionHandlers/Rounds/SortIncomesActionHandler.cs | Validate | not a rule | Defensive: the answer comes only with the decision and lists the incomes the decision offered (INCOME-11 tests the order chosen) |
| Logic/ActionHandlers/Rounds/StartGaiaProjectActionHandler.cs | InitializeImpl | not a rule | Defensive: the null-conditional on the player's state, which a player in a started game always has |
| Logic/ActionHandlers/Rounds/TaklonsLeechActionHandler.cs | Validate | not a rule | Defensive, as in `ChargePowerActionHandler.Validate`: moves of a player who is not active are refused before, and only the Taklons asked answer |
| Logic/ActionHandlers/Rounds/TerransDecideIncomeActionHandler.cs | Validate | not a rule | Defensive: the decision is asked only of the Terrans with their planetary institute (RACE-TERRANS-06) |
| Logic/ActionHandlers/Rounds/TinkeroidsUseTinkeringTileActionHandler.cs | HandleImpl | dead | The `_` throw of the tile switch (line 40): the mine tiles return before it, `TinkeringTiles.ActionRefusal` admits only a tile in play and the other four have an arm |
| Logic/ActionHandlers/Rounds/UpgradeExistingStructureActionHandler.cs | InitializeImpl | not a rule | Defensive: the null-conditional on the player's state, which a player in a started game always has |
| Logic/ActionHandlers/Rounds/UseRoundBoosterActionHandler.cs | HandleImpl | dead | The `default` throw: only boosters with an action reach this handler |
| Logic/ActionHandlers/Rounds/UseTechnologyTileActionHandler.cs | HandleImpl | dead | The `default` throws: only tiles with an action reach this handler |
| Logic/ActionHandlers/Setup/BidForRaceActionHandler.cs | HandleImpl | not a rule | Defensive: the short-circuit of line 65 meets the bidder only when every other player already holds a race, and then the auction has ended |
| Logic/ActionHandlers/Setup/BidForRaceActionHandler.cs | Validate | dead | Lines 92-93: `HasEnoughPoints` always returns true (its check is commented out; no rule caps a bid, LATER.md line 37). Lines 80-81 and 84-85 are defensive: a player holding a race is never active again in the auction |
| Logic/ActionHandlers/Setup/SelectRaceActionHandler.cs | Validate | not a rule | Two refusals no rule test reaches: a player who chose a race is not asked again (VAR-04, defensive), and a faction with the Automa's colour (line 77; `Engine.Test`'s `AutomaGuardTests` reaches it, a rule test does not) |
| Logic/Automa/AutomaChoices.cs | PreferForDistanceTile | dead | Only the one branch of the `(from, to)` switch for a mine upgraded to anything but a trading station, a pair no upgrade list holds. The rest (the tile in either slot, 2b with and without an academy, 2d, 2a and 2c left alone, no institute on the map) is covered by LF-AUTOMA-04 and -05 |
| Logic/Automa/AutomaSelection.cs | Most | dead | Only the arm `keys.Count == 0` (every key null): its one caller keys on `AutomaSelection.Distance`, which is never null. The narrowing itself is covered by LF-AUTOMA-04 and -05 |
| Logic/Automa/AutomaShipTiles.cs | .ctor | not a rule | Compiler-generated plumbing of the record AutomaShipTile: its init accessors and copy constructor, which nothing calls (a tile is built once by `Of` and read) |
| Logic/Automa/AutomaShipTiles.cs | ActionSide | not a rule | Compiler-generated plumbing of the record AutomaShipTile: its init accessors and copy constructor, which nothing calls (a tile is built once by `Of` and read) |
| Logic/Automa/AutomaShipTiles.cs | Marked | not a rule | Compiler-generated plumbing of the record AutomaShipTile: its init accessors and copy constructor, which nothing calls (a tile is built once by `Of` and read) |
| Logic/Automa/AutomaShipTiles.cs | Of | not a rule | Defensive: the null arms of the `?.` chains and of `?? false`, for a game with no board state, no Lost Fleet state, no players or no research board, which every stored game has; they only keep `Of` from throwing for a half-built game. The arms a real game takes (no Automa, no ships, a board still listing Q.I.C. actions) are covered by LF-SHIP-33 |
| Logic/Automa/AutomaShipTiles.cs | Ship | not a rule | Compiler-generated plumbing of the record AutomaShipTile: its init accessors and copy constructor, which nothing calls (a tile is built once by `Of` and read) |
| Logic/Automa/AutomaSteps.cs | AlsoCovers | not a rule | Compiler-generated plumbing of the record ShipSpaceStep: its init accessors and copy constructor, which nothing calls (the planner builds a step once and the applier reads it) |
| Logic/Automa/AutomaSteps.cs | Ship | not a rule | Compiler-generated plumbing of the records ExploreShipStep and ShipSpaceStep: their init accessors and copy constructors, which nothing calls (the planner builds a step once and the applier reads it) |
| Logic/Automa/AutomaSteps.cs | Space | not a rule | Compiler-generated plumbing of the record ShipSpaceStep: its init accessors and copy constructor, which nothing calls (the planner builds a step once and the applier reads it) |
| Logic/Board/BoardRandomizer.cs | MapShapeOfTheGame | not a rule | Only the throw for a seat count that has no Lost Fleet board is uncovered: unreachable, because game creation allows 1 (solo against the Automa), 2, 3 or 4 seats and each has a board (LF-MAP-10 and LF-MAP-11 test 3 and 4) |
| Logic/Board/Map/HexesExtensions.cs | NotEmpty | not a rule | Called only by `IvitsPlaceSpaceStationActionHandler` lines 62-75, a station placed next to the Ivits' federation (PENDING OWNER, LATER.md line 34) |
| Logic/Board/Map/HexesExtensions.cs | Colonizable | not a rule | Used only by `MapService.GetColonizableHexesOfType` and `GetHexesColonizableBy`. Called only by the server's view of what the active player may do (`ActivePlayerResolver`): what the website offers, not a rule |
| Logic/Board/Map/HexesExtensions.cs | Distinct | not a rule | Defensive: the callers always pass at least one cluster |
| Logic/Board/Map/HexesExtensions.cs | Empty | not a rule | Called only by the server's view of what the active player may do (`ActivePlayerResolver`): what the website offers, not a rule |
| Logic/Board/Map/HexesExtensions.cs | EmptyOrWithSatellites | dead | No caller |
| Logic/Board/Map/HexesExtensions.cs | Gaia | not a rule | Called only by the server's view of what the active player may do (`ActivePlayerResolver`): what the website offers, not a rule |
| Logic/Board/Map/HexesExtensions.cs | InSector | dead | No caller |
| Logic/Board/Map/HexesExtensions.cs | Space | not a rule | Called only by the server's view of what the active player may do (`ActivePlayerResolver`): what the website offers, not a rule |
| Logic/Board/Map/HexesExtensions.cs | Transdim | dead | No caller |
| Logic/Board/Map/HexesExtensions.cs | WithConcretePlanet | dead | No caller |
| Logic/Board/Map/HexesExtensions.cs | WithIvitsSpaceStation | not a rule | Defensive: the null branch of `FirstOrDefault()?` is for a hex with no building, and `Federation.Enlarge` passes only hexes with one |
| Logic/Board/Map/HexesExtensions.cs | WithLantidsMine | not a rule | Used only by `MapService.GetPlayersHexes` with `includeWithLantidsMine: false`, which only the server's `ActivePlayerResolver` asks for: what the website offers, not a rule |
| Logic/Board/Map/HexesExtensions.cs | WithSatellites | dead | No caller passes `includeIvitsSpaceStations: true` |
| Logic/Board/Map/LostFleetMapBuilder.cs | DrawInterspace | not a rule | Only the throw for a shape without a legal set of ship holes is uncovered: a defect of `MapData.json` only; every shape has legal sets (`LargerMapLayoutTests` LF-MAP-21) |
| Logic/Board/Map/LostFleetMapBuilder.cs | EnsureTheSetFillsTheHoles | not a rule | Defensive: the throws for a shape whose interspace set does not fill its holes, and for a shape with ships but no minimum distance between them; every shape in MapData.json has a set that does and a distance (the builder is internal and reads its shapes from MapData.json, so no test can hand it a faulty one) |
| Logic/Board/Map/MapService.cs | CentreSectorOf | not a rule | Only the throw is uncovered: the arm for a shape with no centre sector, unreachable because every board shape the Automa plays on has one |
| Logic/Board/Map/MapService.cs | CreateDictatedMap | not a rule | Defensive: the twin planets refusal; `DictatedSetupValidator` refuses such a map beforehand and its own tests cover that |
| Logic/Board/Map/MapService.cs | CreateMap | not a rule | The restart after 10 failed attempts to fix a random board; the rule tests play fixed boards and SETUP-06 tests the result |
| Logic/Board/Map/MapService.cs | FindHexesWithinDistance | not a rule | Defensive: no caller passes a negative distance or 0 (ranges start at 1, RB p.11) |
| Logic/Board/Map/MapService.cs | FixInvalidHexes | not a rule | A `Debug.Assert`, logging for developers |
| Logic/Board/Map/MapService.cs | GetBuildingCluster | dead | The overload taking a hex id has no caller |
| Logic/Board/Map/MapService.cs | GetColonizableHexesOfType | not a rule | Called only by the server's view of what the active player may do (`ActivePlayerResolver`): what the website offers, not a rule |
| Logic/Board/Map/MapService.cs | GetPlayersHexes | not a rule | The `includeWithLantidsMine: false` branch is asked only by the server's `ActivePlayerResolver`: what the website offers, not a rule |
| Logic/Catalog/GameCatalog.cs | SetOf | dead | The null arm of the attribute lookup: the catalog reads only members the enum declares, and each has a field |
| Logic/Catalog/GameCatalog.cs | SetsInPlay | dead | The unknown-expansion arm: the catalog reads it only for the values the Expansion enum declares; an unknown expansion is refused earlier, by `Members<T>.InPlay` |
| Logic/Catalog/GameCatalog.cs | SetsOnShips | dead | The unknown-expansion arm: the catalog reads it only for the values the Expansion enum declares; an unknown expansion is refused earlier, by `Members<T>.OnShips` |
| Logic/Entities/ActionEffects.cs | .ctor | dead | Nothing creates an `ActionEffects` |
| Logic/Entities/ActionEffects.cs | Action | dead | Nothing creates an `ActionEffects` |
| Logic/Entities/ActionEffects.cs | Add | dead | Nothing creates an `ActionEffects` |
| Logic/Entities/ActionEffects.cs | Costs | dead | Nothing creates an `ActionEffects` |
| Logic/Entities/ActionEffects.cs | Decisions | dead | Nothing creates an `ActionEffects` |
| Logic/Entities/ActionEffects.cs | Description | dead | Nothing creates an `ActionEffects` |
| Logic/Entities/ActionEffects.cs | Gains | dead | Nothing creates an `ActionEffects` |
| Logic/Entities/Effects/AcquireTechnologyTileEffect.cs | ApplyTo | not a rule | Defensive: the `?? throw` of lines 83-85 (and the null ship before it), for a standard tile on neither the lower row nor a spaceship. The handler refuses such a tile as "not available" before any effect (`ATileThatLiesNowhereIsRefused`), so no valid move reaches it |
| Logic/Entities/Effects/AmbasBuildingsSwappedEffect.cs | ApplyTo | not a rule | Lines 42-45 raise the recorded power value of the federation holding the mine that becomes the institute. Only the Ivits' expansions read that value (RB p.20); for the Ambas the federation keeps its makeup (RACE-AMBAS-04) |
| Logic/Entities/Effects/BuildingDeployedEffect.cs | ApplyTo | dead | The `default` throw: every building type deployed has a case |
| Logic/Entities/Effects/ConversionEffect.cs | ApplyTo | not a rule | The two uncovered branches are the null default of the range boost (`RangeBoost ??= 0`) and the `" and"` of the log line's wording (`hasGainedResources ? ...`) |
| Logic/Entities/Effects/ConversionEffect.cs | BrainstoneLocation | dead | Set by the constructor and never read |
| Logic/Entities/Effects/Costs/PowerTokensCost.cs | Type | not a rule | The type tag of the class, for serialization and the website |
| Logic/Entities/Effects/Costs/ResourcesCost.cs | BuildingCost | dead | The `default` throw: only buildings bought with resources are asked |
| Logic/Entities/Effects/Costs/ResourcesCost.cs | Credits | not a rule | Defensive: the null branch of `Resources?` is for a cost without resources, which every constructor sets |
| Logic/Entities/Effects/Costs/ResourcesCost.cs | Knowledge | not a rule | Defensive: the null branch of `Resources?` is for a cost without resources, which every constructor sets |
| Logic/Entities/Effects/Costs/ResourcesCost.cs | Ores | not a rule | Defensive: the null branch of `Resources?` is for a cost without resources, which every constructor sets |
| Logic/Entities/Effects/Costs/ResourcesCost.cs | Power | not a rule | Defensive: the null branch of `Resources?` is for a cost without resources, which every constructor sets |
| Logic/Entities/Effects/Costs/ResourcesCost.cs | Qic | not a rule | Defensive: the null branch of `Resources?` is for a cost without resources, which every constructor sets |
| Logic/Entities/Effects/Costs/ResourcesCost.cs | ToString | not a rule | Wording of logs and messages |
| Logic/Entities/Effects/Costs/ResourcesCost.cs | Type | not a rule | The type tag of the class, for serialization and the website |
| Logic/Entities/Effects/Costs/StartGaiaProjectCost.cs | .ctor | dead | Nothing creates a `StartGaiaProjectCost` |
| Logic/Entities/Effects/Costs/StartGaiaProjectCost.cs | HexId | dead | Nothing creates a `StartGaiaProjectCost` |
| Logic/Entities/Effects/Costs/StartGaiaProjectCost.cs | Type | dead | Nothing creates a `StartGaiaProjectCost` |
| Logic/Entities/Effects/Costs/UseFederationTokenCost.cs | Type | not a rule | The type tag of the class, for serialization and the website |
| Logic/Entities/Effects/Effect.cs | ApplyTo | dead | The empty base method: every effect applied overrides it |
| Logic/Entities/Effects/FederationTokenTakenEffect.cs | ApplyTo | not a rule | Defensive: the `?? throw` of lines 28-29, for a token neither in the supply nor on a spaceship. The federation handler refuses such a token as "not available" before any effect (`ATokenThatLiesNowhereIsRefused`), so no valid move reaches it |
| Logic/Entities/Effects/Gains/AreaThreePowerTokensGain.cs | Type | not a rule | The type tag of the class, for serialization and the website |
| Logic/Entities/Effects/Gains/FederationTokenGain.cs | Type | not a rule | The type tag of the class, for serialization and the website |
| Logic/Entities/Effects/Gains/Gain.cs | SourceType | not a rule | A tag for logs and the website |
| Logic/Entities/Effects/Gains/NavigationRangeGain.cs | Type | not a rule | The type tag of the class, for serialization and the website |
| Logic/Entities/Effects/Gains/PointsGain.cs | Type | not a rule | The type tag of the class, for serialization and the website |
| Logic/Entities/Effects/Gains/PowerGain.cs | Type | not a rule | The type tag of the class, for serialization and the website |
| Logic/Entities/Effects/Gains/RangeBoostGain.cs | Type | not a rule | The type tag of the class, for serialization and the website |
| Logic/Entities/Effects/Gains/ResearchStepGain.cs | Type | not a rule | The type tag of the class, for serialization and the website |
| Logic/Entities/Effects/Gains/ResourcesGain.cs | Credits | not a rule | Defensive: the null branch of `Resources?` is for a gain without resources, which every constructor sets |
| Logic/Entities/Effects/Gains/ResourcesGain.cs | Knowledge | not a rule | Defensive: the null branch of `Resources?` is for a gain without resources, which every constructor sets |
| Logic/Entities/Effects/Gains/ResourcesGain.cs | Ores | not a rule | Defensive: the null branch of `Resources?` is for a gain without resources, which every constructor sets |
| Logic/Entities/Effects/Gains/ResourcesGain.cs | PowerTokens | not a rule | Defensive: the null branch of `Resources?` is for a gain without resources, which every constructor sets |
| Logic/Entities/Effects/Gains/ResourcesGain.cs | Qic | not a rule | Defensive: the null branch of `Resources?` is for a gain without resources, which every constructor sets |
| Logic/Entities/Effects/Gains/ResourcesGain.cs | ToString | not a rule | Wording of logs and messages |
| Logic/Entities/Effects/Gains/ResourcesGain.cs | Type | not a rule | The type tag of the class, for serialization and the website |
| Logic/Entities/Effects/Gains/TempTerraformationStepsGain.cs | Type | not a rule | The type tag of the class, for serialization and the website |
| Logic/Entities/Effects/Gains/TerraformationRatioGain.cs | Type | not a rule | The type tag of the class, for serialization and the website |
| Logic/Entities/Effects/Gains/UnlockGaiaformerGain.cs | Type | not a rule | The type tag of the class, for serialization and the website |
| Logic/Entities/Effects/IvitsFederationExpandedEffect.cs | ApplyTo | dead | Line 25: the guard for a hex already in the federation, and the own-structure test of the building count. A rule scenario never reaches them: `FederationFinder.BuildLooseGroups` (line 265) leaves federated hexes out of the groups and `Judge` step 3 refuses a space with the player's own satellite or space station. The guard is tested directly in Engine.Test/Logic/FederationRules/IvitsFederationExpandedEffectTests |
| Logic/Entities/Effects/LogEffect.cs | ApplyTo | not a rule | Logging: the branch for a log line of no player |
| Logic/Entities/Effects/PowerReturnsFromGaiaAreaEffect.cs | ApplyTo | dead | Only the Itars' handler creates it, always with 4 tokens after checking the Gaia area holds them, so the zero branches and the Taklons' brainstone branch never run |
| Logic/Entities/Effects/PowerRingPlacedEffect.cs | ApplyTo | dead | The `building == null` return (line 29): only the ring action makes the effect, its `Validate` refuses a hex where `NewFactions.StructureToRing` finds no structure (`PowerRingRefusal`), the effect looks the structure up with that same function, and a replay applies only actions once accepted. The lookup cannot throw (it takes the first match), and a hex holds at most one building of a player anyway: a Gaiaformer goes only on a Transdim planet with no building (`StartGaiaProjectActionHandler.HexIsTaken`) and the mine built there replaces it (`BuildingDeployedEffect` removes the player's previous building); satellites and space stations stand on spaces without a planet |
| Logic/Entities/Effects/RawStateChangeEffect.cs | ApplyTo | dead | The applier applies this effect through `ChangeFn` (ActionEffectsApplier.cs line 44); `ApplyTo` throws and is never called |
| Logic/Entities/Effects/SpecialActionUsedEffect.cs | ApplyTo | dead | The `default` throw: every special action type has a case |
| Logic/Entities/Effects/TechnologyTrackBonusTakenEffect.cs | ApplyTo | dead | The `default` throw: only areas with a level-5 reward reach it |
| Logic/Entities/Effects/TinkeringTileChosenEffect.cs | ApplyTo | dead | The null branch of `TinkeringTiles?.Remove` (line 22): the effect is made only for a player whose `TinkeringTiles` `Choosable` found set (the decision's handler and the last tile of a group) |
| Logic/FederationRules/FederationFinder.cs | .ctor | not a rule | Lines 17, 19 and 29 are the declarations of the three records: the suggestion records are built only by `Suggest` (below), and the compiler-made copy and setter of `FederationSelection` are never called, the handler reads its values |
| Logic/FederationRules/FederationFinder.cs | Buildings | not a rule | Lines 17 and 29: the getter of `FederationSuggestion` is read only by the website after `Suggest`; the setter of `FederationSelection` is never called |
| Logic/FederationRules/FederationFinder.cs | Satellites | not a rule | Lines 17 and 29: same two accessors as `Buildings`, for the satellite hex ids |
| Logic/FederationRules/FederationFinder.cs | PowerValue | not a rule | Lines 17 and 29: same two accessors as `Buildings`, for the power value |
| Logic/FederationRules/FederationFinder.cs | Suggestions | not a rule | Line 19: the list of `FederationSuggestions`, read only by the website after `Suggest` |
| Logic/FederationRules/FederationFinder.cs | MoreExist | not a rule | Line 19: the "more than the six shown" flag of `FederationSuggestions`, read only by the website |
| Logic/FederationRules/FederationFinder.cs | Complete | not a rule | Line 19: the "search ran to its end" flag of `FederationSuggestions`, read only by the website |
| Logic/FederationRules/FederationFinder.cs | Offers | not a rule | Line 22: whether the website lists the federation action at all; no move of a player calls it |
| Logic/FederationRules/FederationFinder.cs | IsLegal | not a rule | Line 29: the setter of `FederationSelection.IsLegal`, never called; the getter is read by the handler and covered |
| Logic/FederationRules/FederationFinder.cs | Error | not a rule | Line 29: the setter of `FederationSelection.Error`, never called; the getter is read by the handler and covered |
| Logic/FederationRules/FederationFinder.cs | CanTakeTokenWithoutExpanding | not a rule | Line 56: read only by `Offers`; the rule it reports (an Ivits expansion needing 0 power) is covered through `Judge` |
| Logic/FederationRules/FederationFinder.cs | Suggest | not a rule | Lines 127-136: the list of suggestions the website shows; only the website calls it, a player's move is judged by `Judge` |
| Logic/FederationRules/FederationProblem.cs | .ctor | not a rule | Line 7: the declaration of `FederationGroup`; its compiler-made setters are never called |
| Logic/FederationRules/FederationProblem.cs | HexIds | not a rule | Line 7: the setter of `FederationGroup.HexIds`, never called; the getter is read by every judged selection |
| Logic/FederationRules/FederationProblem.cs | PowerValue | not a rule | Line 7: the setter of `FederationGroup.PowerValue`, never called; the getter is read by every judged selection |
| Logic/FederationRules/FederationProblem.cs | MaxSatellites | not a rule | Line 31: read only by `FederationSearch.Search` (the suggestions); `Judge` takes the satellites of the selection instead |
| Logic/FederationRules/FederationSearch.cs | .ctor | dead | Lines 9, 12 and 24: the declarations of the result records, whose setters are never called. Lines 317-319: the guard for more than 64 groups, which no game reaches (a player has at most 24 structures: 8 mines, 4 trading stations, 3 research labs, the institute, 2 academies, 6 space stations). Line 323: the empty-group half of the sort key; every group holds a hex |
| Logic/FederationRules/FederationSearch.cs | AllGroups | dead | Line 400: the half for 64 groups, the guard of `.ctor` (lines 317-319) that no game reaches |
| Logic/FederationRules/FederationSearch.cs | Claim | dead | Lines 466-468: a hex named twice in the problem. The finder's groups are disjoint, its root hexes are federated (so in no group) and its spaces hold no planet, so no move names a hex twice |
| Logic/FederationRules/FederationSearch.cs | Closure | dead | Lines 255 and 259-262: a group next to the selection, its satellites or the root that joins it. Only `Judge` of the search calls this, and `FederationFinder.Judge` has already closed the selection the same way (its step 4), so there is nothing left to add |
| Logic/FederationRules/FederationSearch.cs | Complete | not a rule | Line 12: `FederationSearchResult.Complete`, built only by `Find` |
| Logic/FederationRules/FederationSearch.cs | Federations | not a rule | Line 12: `FederationSearchResult.Federations`, built only by `Find` |
| Logic/FederationRules/FederationSearch.cs | Find | not a rule | Lines 49-74: the whole search for suggestions; only `FederationFinder.Suggest` calls it |
| Logic/FederationRules/FederationSearch.cs | Groups | not a rule | Lines 9 and 24: `LegalFederation.Groups` is built only by `Find`; the setter of `FederationJudgement.Groups` is never called |
| Logic/FederationRules/FederationSearch.cs | HexNeighbours | dead | Line 408: the empty set for a hex the graph does not hold; the finder refuses any hex that is not on the map before the search sees it |
| Logic/FederationRules/FederationSearch.cs | Judge | dead | Lines 103-105 and 107 (the two ternaries on `table`): a selection with no group and no root, which can only reach the solve when the needed power is 0; a rule always needs power, so `NotEnoughPower` returns first. Proven by Engine.Test/Logic/FederationRules/FederationSearchTests, where the needed power is 0 |
| Logic/FederationRules/FederationSearch.cs | MinimumSatellites | dead | Line 24: the setter of `FederationJudgement.MinimumSatellites`, never called; the getter is read by the finder and covered |
| Logic/FederationRules/FederationSearch.cs | PowerValue | not a rule | Lines 9 and 24: `LegalFederation.PowerValue`, built only by `Find`; the setter of `FederationJudgement.PowerValue` is never called |
| Logic/FederationRules/FederationSearch.cs | Satellites | not a rule | Line 9: `LegalFederation.Satellites`, built only by `Find` |
| Logic/FederationRules/FederationSearch.cs | Search | not a rule | Lines 136-206: the enumeration `Find` runs; `Judge` does not use it |
| Logic/FederationRules/FederationSearch.cs | Solve | dead | Lines 518-520: a terminal the search may not use. Only the root can be one, and `Connection` line 214 returns before the second search whenever the root touches a group outside the part, the very test that would forbid it |
| Logic/FederationRules/FederationSearch.cs | Take | not a rule | Lines 659-661: the work limit; `Judge` runs without one (`long.MaxValue`) and only `Find` has a finite limit, a bound on the suggestion search that no federation's legality depends on. Proven by Engine.Test/Logic/FederationRules/FederationSearchTests `ATinyWorkLimitStopsTheSearch` and FederationFinderTests `ATinyWorkLimitKeepsWhatWasFound` |
| Logic/FederationRules/FederationSearch.cs | Verdict | dead | Line 24: the setter of `FederationJudgement.Verdict`, never called; the getter is read by the finder and covered |
| Logic/GameManager.cs | DeleteGame | not a rule | Game deletion (spec: not a rule) |
| Logic/GameManager.cs | GetAllGames | not a rule | Game lists (spec: not a rule) |
| Logic/GameManager.cs | GetGameBySlug | not a rule | Game lookup by the URL slug (game management, like the game lists) |
| Logic/GameManager.cs | GetGameAtAction | not a rule | Rollback and its pass step (spec: not a rule) |
| Logic/GameManager.cs | GetHandlerType | not a rule | Reflection plumbing: the null-conditional branches of the type scan |
| Logic/GameManager.cs | GetPlayerNotes | not a rule | Notes (spec: not a rule) |
| Logic/GameManager.cs | GetUserFinishedGames | not a rule | Game lists (spec: not a rule) |
| Logic/GameManager.cs | GetUserGames | not a rule | Game lists (spec: not a rule) |
| Logic/GameManager.cs | HandleAction | not a rule | Defensive: the null-conditional branches of line 430 are for a pending decision effect without a decision, which no handler creates |
| Logic/GameManager.cs | LoadGame | not a rule | Defensive: a move on an ended game; after the game end nobody is the active player, so no valid move reaches it |
| Logic/GameManager.cs | PerformFinalScoring | not a rule | PENDING OWNER: lines 962-965 move the Taklons' brainstone for the leftover-power count of the resource scoring, a convenience RB p.18 does not have (LATER.md lines 22 and 28) |
| Logic/GameManager.cs | PerformUpkeep | dead | The `default` throw (lines 623-624), the `GaiaDecisions` subphase (lines 833-841), which no rule-suite game path sets (the Gaia phase decisions use `IncomeDecisions`), and the wait of the `TinkeringTileChoice` subphase for a decision left (lines 844-846): only the Tinkeroids choose a tile and a game holds one faction of each, so no other decision is left once theirs is answered; the `?? throw` of line 876 is defensive |
| Logic/GameManager.cs | SavePlayerNotes | not a rule | Notes (spec: not a rule) |
| Logic/GameManager.cs | ValidateCreateGameCommand | not a rule | Create-game validation (spec: not a rule) |
| Logic/HandleActionResult.cs | NewState | not a rule | Read by the server, not by the engine |
| Logic/InvalidEffectException.cs | .ctor | dead | Never thrown |
| Logic/InvalidPhaseException.cs | .ctor | not a rule | Defensive: thrown for a move of another game phase, which the website never sends |
| Logic/LostFleet/GrantedMines.cs | BecomeDue | not a rule | Defensive: the null arm of `player?` (line 51), which `GetPlayer` never returns (it throws for an unknown id), and the null arm of `player.Actions?` (line 52) for a player owed a mine, who always has actions (a player without a faction, whose state is null, is tested) |
| Logic/LostFleet/GrantedMines.cs | IsDue | not a rule | Defensive: the null arm of `player.Actions?` (line 34) and the one arm of the null checks of lines 35-36 that it leads to: a seated player always has actions, with a list of possible moves |
| Logic/LostFleet/LostFleetRules.cs | .ctor | not a rule | Compiler-generated plumbing of the record ExplorationCost: its init accessor and copy constructor, which nothing calls (the cost is built once and read) |
| Logic/LostFleet/LostFleetRules.cs | BrainstoneToGaiaArea | not a rule | Compiler-generated plumbing of the record ExplorationCost: its init accessor and copy constructor, which nothing calls (the cost is built once and read) |
| Logic/LostFleet/LostFleetRules.cs | IsANewSectorFor | dead | The null arm of `?.` on the first hex of the sector: the sector id is read from a hex of the map |
| Logic/LostFleet/LostFleetRules.cs | Points | not a rule | Compiler-generated plumbing of the record ExplorationCost: its init accessor and copy constructor, which nothing calls (the cost is built once and read) |
| Logic/LostFleet/LostFleetRules.cs | PowerTokensDiscarded | not a rule | Compiler-generated plumbing of the record ExplorationCost: its init accessor and copy constructor, which nothing calls (the cost is built once and read) |
| Logic/LostFleet/LostFleetRules.cs | ShipsExploredBy | dead | The `?? 0` arm of `LostFleet?`: it is asked only for a scoring board extension's tile, and an extension exists only on a Lost Fleet board |
| Logic/LostFleet/NewFactions.cs | StartingPlanetType | dead | The `_` throw for a base faction: its one caller, `StartingPlacement.StartingPlanetType`, asks only for a new faction |
| Logic/LostFleet/NewFactions.cs | StartingStructure | dead | The `_` throw for a base faction: its one caller, `StartingPlacement.StartingStructure`, asks only for a new faction |
| Logic/LostFleet/NewFactions.cs | StepsToStandardPlanet | dead | The `_` throw for a base faction (line 133), and the null arm of `ThreeStepPlanetTypes?` (line 132): its callers ask only for a new faction, and `TerraformingBoard.Assign` sets the Moweyds' and the Tinkeroids' types when the game is created, before anyone terraforms |
| Logic/LostFleet/ShipActions.cs | .ctor | not a rule | Compiler-generated plumbing of the record ShipActionSpace: its init accessor and copy constructor, which nothing calls (the twelve spaces are built once and read) |
| Logic/LostFleet/ShipActions.cs | Cost | not a rule | Compiler-generated plumbing of the record ShipActionSpace: its init accessor and copy constructor, which nothing calls (the twelve spaces are built once and read) |
| Logic/LostFleet/ShipActions.cs | Effect | not a rule | Compiler-generated plumbing of the record ShipActionSpace: its init accessor and copy constructor, which nothing calls (the twelve spaces are built once and read) |
| Logic/LostFleet/ShipActions.cs | Ship | not a rule | Compiler-generated plumbing of the record ShipActionSpace: its init accessor and copy constructor, which nothing calls (the twelve spaces are built once and read) |
| Logic/LostFleet/ShipActions.cs | Space | not a rule | Compiler-generated plumbing of the record ShipActionSpace: its init accessor and copy constructor, which nothing calls (the twelve spaces are built once and read) |
| Logic/LostFleet/TinkeringTiles.cs | Choosable | dead | The null branch of `state?` (line 41): `PerformUpkeep` asks it only of players in a started game, who all have a state |
| Logic/LostFleet/TinkeringTiles.cs | IsForRound | dead | The rounds below 1 and above 6 (line 31): the game's rounds are 1 to 6 |
| Logic/LostFleet/TinkeringTiles.cs | Name | dead | The `_` arm (line 59), the value name of a tile out of the enum: `TinkeringTileType` has six members, each with an arm |
| Logic/PlanetaryInstituteActionAttribute.cs | Race | dead | The attribute is checked for presence only; its race is never read |
| Logic/Utils/BuildingUtils.cs | HasSpareBuildingsOfType | dead | Asked only for mines and the upgrade targets: the Gaiaformer, satellite, Lost Planet, space station and `default` arms never run |
| Logic/Utils/ColonizationUtils.cs | OwesTheEclipsesMine | not a rule | Defensive: the null-conditional on the player's state, which a player in a started game always has |
| Logic/Utils/FederationTokenUtils.cs | GetFederationBonuses | dead | The `default` throw: every federation token type has a case |
| Logic/Utils/FederationTokenUtils.cs | SpendFederationToken | dead | No caller |
| Logic/Utils/GaiaformingUtils.cs | CanStartGaiaProject | not a rule | Called only by the server's view of what the active player may do (`ActivePlayerResolver`): what the website offers, not a rule |
| Logic/Utils/GaiaformingUtils.cs | GetActualCostForGaiaProject | not a rule | Defensive: the `default` throw is for a player with no Gaiaformer unlocked, refused before (ACT-GAIA-04) |
| Logic/Utils/GaiaformingUtils.cs | UnlockGaiaformer | dead | No caller |
| Logic/Utils/IncomeUtils.cs | FromBooster | dead | The `default` throw: every booster has a case |
| Logic/Utils/IncomeUtils.cs | FromEconomyTrack | dead | The `steps == 0` half of line 325: the Economy income is recomputed only after a step up, never at level 0 |
| Logic/Utils/IncomeUtils.cs | FromStandardTechnologyTile | dead | The `default` throw: only income tiles are asked |
| Logic/Utils/IncomeUtils.cs | UpdateIncomeFrom | not a rule | Defensive: the `default` and base-income throws and the player without a booster cannot happen in a valid game |
| Logic/Utils/IncomeUtils.cs | UpdateIncomeFromArtifacts | not a rule | Defensive: the `?? new List` arm for a player with no artifacts; `IncomeVariationEffect(IncomeSource.Artifact)` is added only by the move that takes an artifact, after `ArtifactTakenEffect` has given the player one |
| Logic/Utils/PointUtils.cs | CountElements | dead | The `default` throw: every final scoring tile has a case |
| Logic/Utils/PointUtils.cs | GetGhostPlayerCount | dead | The `default` throw: every final scoring tile has a case; and the null arm of `Options?` (the planet-type tile's count of a Lost Fleet game): only a game built by hand has no options (`GameManager.CreateGame` reads `command.Options` before it makes the game, and a rollback copies them), and none of those is played to its final scoring: Engine.Test's `TestGameDataProvider` and `FederationScene` test single moves. `BaseFactionChanges.HoldIn`, asked of any game, is tested with one without options |
| Logic/Utils/PointUtils.cs | GetPointsForBuildingStructure | dead | The `_` arm of the switch: every structure built or upgraded to (mine, trading station, research lab, planetary institute, academy) has a case |
| Logic/Utils/PointUtils.cs | ProcessFinalScoring | not a rule | Defensive: the branch for a scored player without a state |
| Logic/Utils/PowerManagementUtils.cs | ChargeablePowerByPlayer | not a rule | PENDING OWNER: the offer to a player who passed and whose next income fills the cycle anyway is dropped, a convenience since charging then changes nothing (LATER.md line 36) |
| Logic/Utils/PowerManagementUtils.cs | GetChargePowerEffects | not a rule | PENDING OWNER: lines 41-44 and 57-66, in round 6 for a player who passed: an offer of more than 1 power is dropped (no decision, nothing charged), an offer of 1 power is charged at once (for the Taklons with their institute, the token and the power); the remaining branch of line 91 is the Itars' 1 power after passing, charged at once. Conveniences, since RB p.18 gives power no value at the end (LATER.md line 36) |
| Logic/Utils/RaceUtils.cs | GetColor | not a rule | The `None` arm (line 48) is reached only by the server's game lists: `GameInfoViews.PlayerInfo` asks the colour of `player.RaceId ?? Race.None` for a seat with no faction yet, and no test, rule or server, reaches it (no snapshot holds "transparent"). The `_` arm (line 67) is dead: every defined faction has an arm. The callers are `RaceUtils.RandomizeRaces`, `DictatedSetupValidator`, `SelectRaceActionHandler`, `GameManager` (the solo factions) and the server's views (`GameInfoViews`; `ActivePlayerResolver`'s race offer, which drops `None` before it asks); the rule tests reach every other arm through them |
| Logic/Utils/RaceUtils.cs | GetName | not a rule | Called only by the server's views (`ActivePlayerResolver`, `GameInfoViews`): display and what the website offers |
| Logic/Utils/RaceUtils.cs | GetPlanetaryInstituteActionInfo | not a rule | The Ambas', Firaks', Ivits' and Moweyds' arms (lines 100-103) are called only by the server's views (`ActivePlayerResolver`): display and what the website offers; the rule tests reach the ring through the action and the engine's `NewFactions.PowerRingRefusal`. The Tinkeroids' arm (lines 104-105) is read by the test `TheOfferNamesTheTile`; the branches left are the other factions' |
| Logic/Utils/RaceUtils.cs | GetRaceActionInfo | not a rule | Called only by the server's views (`ActivePlayerResolver`, `PlayerViews`), with `(player, game)`: display and what the website offers |
| Logic/Utils/RaceUtils.cs | GetRightAcademyActionInfo | not a rule | Called only by the server's views (`ActivePlayerResolver`): display and what the website offers |
| Logic/Utils/ResearchUtils.cs | ApplyStep | not a rule | Defensive: lines 39-41 throw for a level 5 the research handler already refused (ACT-RESEARCH-07, ACT-RESEARCH-08); line 49 is the `default` throw |
| Logic/Utils/ResearchUtils.cs | CanPlayerAdvanceToLevel | not a rule | Defensive: the callers always ask for the level above the current one |
| Logic/Utils/ResourceUtils.cs | ApplyCost | dead | The `default` throw: every cost type applied has a case |
| Logic/Utils/ResourceUtils.cs | ApplyGain | not a rule | PENDING OWNER: lines 360-364 give the Taklons' brainstone back with the first power token gained after it was discarded, which the rulebook does not settle (LATER.md line 35). Dead or defensive otherwise: the `default` throw (334), a return after a charge already spent (437-438), a terraforming cost below 1 (473-474) and null defaults (373, 529) |
| Logic/Utils/ResourceUtils.cs | CanPayCost | dead | The Gaia project and federation token cost arms (lines 57-58, 207-231) are never asked (the token arm would even call itself); no resource cost carries power (lines 95-114); the brainstone outside the bowls (lines 197-202) is never part of a cost |
| Logic/Utils/ResourceUtils.cs | GetBaseResources | dead | No caller |
| Logic/Utils/SeatedFaction.cs | PlayerId | not a rule | Compiler-generated plumbing of the record struct SeatedFaction: its init accessors, which nothing calls (a seat is built once by its constructor and read) |
| Logic/Utils/SeatedFaction.cs | Race | not a rule | Compiler-generated plumbing of the record struct SeatedFaction: its init accessors, which nothing calls (a seat is built once by its constructor and read) |
| Logic/Utils/SeatedFaction.cs | TurnOrder | not a rule | Compiler-generated plumbing of the record struct SeatedFaction: its init accessors, which nothing calls (a seat is built once by its constructor and read) |
| Logic/Utils/TerraformationUtils.cs | GetActualTerraformationCost | dead | The `default` throw: every terraforming cost has a case (the Transdim mine fails before, LATER.md) |
| Logic/Utils/TurnOrderUtils.cs | GetNextPlayer | dead | No caller passes `onlyActive: false` or `backwards: true`; lines 47-49 are defensive |
| Model/Actions/NullAction.cs | Type | not a rule | The type tag of the class, for serialization and the website |
| Model/Actions/PlayerAction.cs | Clone | not a rule | Copy plumbing |
| Model/Actions/PlayerAction.cs | SpawnedFromActionId | not a rule | Groups log lines under the move that caused them |
| Model/Board/Building.cs | GetActualPowerValue | dead | The `default` label shares its body with the Gaiaformer, satellite and space station cases and is never reached by another type |
| Model/Board/LostFleetState.cs | Clone | not a rule | Copy plumbing: the arm for a Lost Fleet board stored before the extension existed (no `Extension`); only such a stored game reaches it, and the rule tests start new games |
| Model/Decisions/AcceptOrDeclineLastStepDecision.cs | Description | not a rule | Display text of the decision |
| Model/Decisions/ChargePowerDecision.cs | Description | not a rule | Display text of the decision |
| Model/Decisions/ChooseTechnologyTileDecision.cs | Description | not a rule | Display text of the decision |
| Model/Decisions/ChooseTinkeringTileDecision.cs | Description | not a rule | Display text of the decision, read by the server's reason, like the other decisions' |
| Model/Decisions/FreeTechnologyStepDecision.cs | Description | not a rule | Display text of the decision |
| Model/Decisions/ItarsBurnPowerForTechnologyTileDecision.cs | Description | not a rule | Display text of the decision |
| Model/Decisions/PerformConversionOrPassTurnDecision.cs | Description | not a rule | Display text of the decision |
| Model/Decisions/PlaceLostPlanetDecision.cs | Description | not a rule | Display text of the decision |
| Model/Decisions/SelectFederationTokenToScoreDecision.cs | Description | not a rule | Display text of the decision |
| Model/Decisions/SortIncomesDecision.cs | Description | not a rule | Display text of the decision |
| Model/Decisions/TaklonsLeechDecision.cs | Description | not a rule | Display text of the decision |
| Model/Decisions/TerransDecideIncomeDecision.cs | Description | not a rule | Display text of the decision |
| Model/GaiaProjectGame.cs | Clone | not a rule | Copy plumbing: the null-conditional branches |
| Model/GaiaProjectGame.cs | LogAction | not a rule | Logging: log lines grouped under a parent move |
| Model/PlayerInGame.cs | ClearTempEffects | not a rule | Defensive: a player without a state |
| Model/PlayerInGame.cs | Clone | not a rule | Copy plumbing: the null-conditional branches |
| Model/PlayerInGame.cs | HasPassed | not a rule | Defensive: a player without an action state |
| Model/Players/ActionState.cs | MustTakeAction | not a rule | Defensive: the `?? throw` for an action type without a phase and the null default |
| Model/Players/AdvancedTechnologyTile.cs | HasAction | not a rule | Called only by the server's view of what the active player may do (`ActivePlayerResolver`): what the website offers, not a rule |
| Model/Players/Federation.cs | Add | not a rule | PENDING OWNER: the satellite-or-station branch of line 25 is reached only when a space station joins the Ivits' federation (`IvitsPlaceSpaceStationActionHandler`, which the rulebook does not settle, LATER.md line 34); lines 18-20 are defensive (the hex added is never a member already) |
| Model/Players/FederationToken.cs | FromFederation | dead | No caller |
| Model/Players/Gaiaformer.cs | AllToUnlock | dead | No caller |
| Model/Players/Income.cs | Type | not a rule | The type tag of the class, for serialization and the website |
| Model/Players/PlayerState.cs | Clone | not a rule | Copy plumbing: the null-conditional branches |
| Model/Players/PowerPools.cs | Empty | dead | No caller |
| Model/Players/RoundBooster.cs | HasAction | not a rule | Called only by the server's view of what the active player may do (`ActivePlayerResolver`): what the website offers, not a rule |
| Model/Players/StandardTechnologyTile.cs | HasAction | not a rule | Called only by the server's view of what the active player may do (`ActivePlayerResolver`): what the website offers, not a rule |
