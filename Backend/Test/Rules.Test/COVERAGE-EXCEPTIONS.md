# Coverage exceptions

Engine members the rule tests do not cover, each with the reason. `pnpm rules:coverage` compares this table with the real report: an uncovered member missing here, or a listed member that is now fully covered, fails the run.

Reason is one of `dead` (nothing reaches it), `not a rule` (plumbing, serialization, display), `known bug` (reached only by a test marked KnownBug). Member is the C# member name as written in source (`HandleAction`; the property getter `get_ActivePlayerId` is `ActivePlayerId`; constructors `.ctor`). File is relative to `Backend/Libraries/Engine`.

| File | Member | Reason | Note |
|------|--------|--------|------|
| Enums/ActionType.cs | ToDescription | not a rule | Display text of the enum value for logs and messages; the uncovered half is the fallback to the value name, or values never shown |
| Enums/AdvancedTechnologyTileType.cs | ToDescription | not a rule | Display text of the enum value for logs and messages; the uncovered half is the fallback to the value name, or values never shown |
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
| Logic/ActionEffectsApplier.cs | ApplyActionEffects | dead | The `RawStateChangeEffect` step (lines 45-50) runs for no effect: no handler creates one. The remaining branch, a `MergeFederationsEffect` to apply, is reached only by the ACT-FED-22 known-bug tests |
| Logic/ActionHandlers/Rounds/AcceptOrDeclineLastStepActionHandler.cs | Validate | not a rule | Defensive: the answer comes only with the decision, which the engine asks only at level 4 (TILE-STD-15 tests both answers); an answer without it, or an acceptance below level 4, cannot happen in a valid game |
| Logic/ActionHandlers/Rounds/ChargePowerActionHandler.cs | Validate | not a rule | Defensive: `GameManager.HandleAction` refuses moves of a player who is not active before this handler runs (POWER-16 tests that refusal), and only a player asked about an offer answers it |
| Logic/ActionHandlers/Rounds/ChooseTechnologyTileActionHandler.cs | HandleImpl | not a rule | PENDING OWNER: lines 113-121 raise the recorded power value of formed federations when the 4-power tile is taken; they run in a valid game (a federation formed before the tile), but only the Ivits' expansions read that value and RB p.24 leaves formed federations as they were, so whether the value should change is open (LATER.md line 35). Lines 163-166 are dead: a step below level 5 never asks a decision (only Navigation level 5 does, through the accept-or-decline path) |
| Logic/ActionHandlers/Rounds/ColonizePlanetActionHandler.cs | HandleImpl | known bug | The merge of two federations (lines 112-121) is reached only by the ACT-FED-22 known-bug test; the null branch of line 101 and line 129 (other own planets next to the mine joining the federation) only by the ACT-FED-25 known-bug test |
| Logic/ActionHandlers/Rounds/ConversionsActionHandler.cs | HandleImpl | known bug | Lines 171-173 (the Gleens refused 4 power for a Q.I.C.) are reached only by the RACE-GLEENS-10 known-bug test. Also uncovered: lines 197-200 (PENDING OWNER), the Taklons' brainstone coming back with an ore turned into a token after it was discarded, which the rulebook does not settle (LATER.md line 37); the `default` throw (line 261), dead since every conversion has a case |
| Logic/ActionHandlers/Rounds/ItarsBurnPowerForTechnologyTileActionHandler.cs | Validate | not a rule | Defensive: the decision is asked only with 4 tokens in the Gaia area (RACE-ITARS-04, RACE-ITARS-05) |
| Logic/ActionHandlers/Rounds/IvitsPlaceSpaceStationActionHandler.cs | HandleImpl | not a rule | Only lines 61-74 are uncovered (a station away from the federation is tested by RACE-IVITS-14). PENDING OWNER: a space station placed next to the Ivits' federation is added to it. RB p.20 connects stations like planets but calls them no colonized planet, and RB p.14 enlarges a federation only with colonized planets: the rulebook does not settle it, and connecting the station in the next expansion gives the same power value (LATER.md line 36) |
| Logic/ActionHandlers/Rounds/IvitsPlaceSpaceStationActionHandler.cs | IsHexAvailable | dead | The Lost Planet check (lines 113-117) follows the planet check, which already refuses a Lost Planet hex (RACE-IVITS-11 tests the refusal of a planet) |
| Logic/ActionHandlers/Rounds/PassActionHandler.cs | HandleImpl | not a rule | PENDING OWNER: the Bal T'aks' Gaiaformers turned into Q.I.C. when they pass, a convenience giving what the free action of RB p.21 gives (LATER.md line 30) |
| Logic/ActionHandlers/Rounds/PassActionHandler.cs | Validate | not a rule | Defensive: a player who passed is never the active player again that round, so `GameManager.HandleAction` refuses their move first |
| Logic/ActionHandlers/Rounds/PassTurnActionHandler.cs | Validate | not a rule | Defensive: `GameManager.HandleAction` refuses moves of a player who is not active before this check |
| Logic/ActionHandlers/Rounds/PlaceLostPlanetActionHandler.cs | HandleImpl | known bug | The merge of two federations (lines 88-97) is reached only by the ACT-FED-22 known-bug test of the Lost Planet. The null branch of line 77, other own planets next to the Lost Planet joining its federation, is the ACT-FED-25 bug of `ColonizePlanetActionHandler` copied here, not tested a second time |
| Logic/ActionHandlers/Rounds/PowerActionHandler.cs | HandleImpl | dead | The `default` throws of lines 52 and 66: every power action has a case. The engine's own burn (lines 37-47) is tested as ACT-POWERQIC-21 |
| Logic/ActionHandlers/Rounds/QicActionHandler.cs | HandleImpl | dead | The `default` throw: every Q.I.C. action has a case |
| Logic/ActionHandlers/Rounds/SortIncomesActionHandler.cs | HandleImpl | dead | The `default` throw: an income to sort is always a power or power token income |
| Logic/ActionHandlers/Rounds/SortIncomesActionHandler.cs | Validate | not a rule | Defensive: the answer comes only with the decision and lists the incomes the decision offered (INCOME-11 tests the order chosen) |
| Logic/ActionHandlers/Rounds/TaklonsLeechActionHandler.cs | Validate | not a rule | Defensive, as in `ChargePowerActionHandler.Validate`: moves of a player who is not active are refused before, and only the Taklons asked answer |
| Logic/ActionHandlers/Rounds/TerransDecideIncomeActionHandler.cs | Validate | not a rule | Defensive: the decision is asked only of the Terrans with their planetary institute (RACE-TERRANS-06) |
| Logic/ActionHandlers/Rounds/UpgradeExistingStructureActionHandler.cs | HandleImpl | dead | Lines 90-93 and the false branch of line 77: the inner `if (action.AndPass)` repeats the outer one, so its `else` never runs |
| Logic/ActionHandlers/Rounds/UseRoundBoosterActionHandler.cs | HandleImpl | dead | The `default` throw: only boosters with an action reach this handler |
| Logic/ActionHandlers/Rounds/UseTechnologyTileActionHandler.cs | HandleImpl | dead | The `default` throws: only tiles with an action reach this handler |
| Logic/ActionHandlers/Setup/BidForRaceActionHandler.cs | HandleImpl | not a rule | Defensive: the short-circuit of line 65 meets the bidder only when every other player already holds a race, and then the auction has ended |
| Logic/ActionHandlers/Setup/BidForRaceActionHandler.cs | Validate | dead | Lines 88-89: `HasEnoughPoints` always returns true (its check is commented out; no rule caps a bid, LATER.md line 39). Lines 80-85 are defensive: a player holding a race is never active again in the auction |
| Logic/ActionHandlers/Setup/PlaceInitialStructureActionHandler.cs | DetermineNextPlayer | dead | The branch of line 58 for an Ivits planetary institute already placed: the Ivits place it last (RACE-IVITS-04), so it is never counted placed while a next player is sought |
| Logic/ActionHandlers/Setup/SelectRaceActionHandler.cs | Validate | not a rule | Defensive: a player who chose a race is not asked again (VAR-04) |
| Logic/Board/BoardRandomizer.cs | .ctor | dead | The `useCustomMap` branch: no caller asks for the custom map |
| Logic/Board/Map/HexesExtensions.cs | Colonizable | not a rule | Used only by `MapService.GetColonizableHexesOfType` and `GetHexesColonizableBy`. Called only by the server's view of what the active player may do (`ActivePlayerResolver`): what the website offers, not a rule |
| Logic/Board/Map/HexesExtensions.cs | Distinct | not a rule | Defensive: the callers always pass at least one cluster |
| Logic/Board/Map/HexesExtensions.cs | Empty | not a rule | Called only by the server's view of what the active player may do (`ActivePlayerResolver`): what the website offers, not a rule |
| Logic/Board/Map/HexesExtensions.cs | EmptyOrWithSatellites | dead | No caller |
| Logic/Board/Map/HexesExtensions.cs | Gaia | not a rule | Called only by the server's view of what the active player may do (`ActivePlayerResolver`): what the website offers, not a rule |
| Logic/Board/Map/HexesExtensions.cs | InSector | dead | No caller |
| Logic/Board/Map/HexesExtensions.cs | Space | not a rule | Used only by `Colonizable` and the server's `ActivePlayerResolver`: what the website offers, not a rule |
| Logic/Board/Map/HexesExtensions.cs | Transdim | dead | No caller |
| Logic/Board/Map/HexesExtensions.cs | WithConcretePlanet | dead | No caller |
| Logic/Board/Map/HexesExtensions.cs | WithIvitsSpaceStation | not a rule | Defensive: the null branch of `FirstOrDefault()?` is for a hex with no building, and `Federation.Enlarge` passes only hexes with one |
| Logic/Board/Map/HexesExtensions.cs | WithLantidsMine | not a rule | Used only by `MapService.GetPlayersHexes` with `includeWithLantidsMine: false`, which only the server's `ActivePlayerResolver` asks for: what the website offers, not a rule |
| Logic/Board/Map/HexesExtensions.cs | WithSatellites | dead | No caller passes `includeIvitsSpaceStations: true` |
| Logic/Board/Map/MapService.cs | CreateMap | not a rule | The restart after 10 failed attempts to fix a random board; the rule tests play fixed boards and SETUP-06 tests the result |
| Logic/Board/Map/MapService.cs | FindHexesWithinDistance | not a rule | Defensive: no caller passes a negative distance or 0 (ranges start at 1, RB p.11) |
| Logic/Board/Map/MapService.cs | FixInvalidHexes | not a rule | A `Debug.Assert`, logging for developers |
| Logic/Board/Map/MapService.cs | GetBuildingCluster | dead | The overload taking a hex id has no caller |
| Logic/Board/Map/MapService.cs | GetColonizableHexesOfType | not a rule | Called only by the server's view of what the active player may do (`ActivePlayerResolver`): what the website offers, not a rule |
| Logic/Board/Map/MapService.cs | GetHexesColonizableBy | not a rule | Called only by the server's view of what the active player may do (`ActivePlayerResolver`): what the website offers, not a rule |
| Logic/Board/Map/MapService.cs | GetPlayersHexes | not a rule | The `includeWithLantidsMine: false` branch is asked only by the server's `ActivePlayerResolver`: what the website offers, not a rule |
| Logic/Entities/ActionEffects.cs | .ctor | dead | Nothing creates an `ActionEffects` |
| Logic/Entities/ActionEffects.cs | Action | dead | Nothing creates an `ActionEffects` |
| Logic/Entities/ActionEffects.cs | Add | dead | Nothing creates an `ActionEffects` |
| Logic/Entities/ActionEffects.cs | Costs | dead | Nothing creates an `ActionEffects` |
| Logic/Entities/ActionEffects.cs | Decisions | dead | Nothing creates an `ActionEffects` |
| Logic/Entities/ActionEffects.cs | Description | dead | Nothing creates an `ActionEffects` |
| Logic/Entities/ActionEffects.cs | Gains | dead | Nothing creates an `ActionEffects` |
| Logic/Entities/Effects/AmbasBuildingsSwappedEffect.cs | ApplyTo | not a rule | Lines 42-45 raise the recorded power value of the federation holding the mine that becomes the institute. Only the Ivits' expansions read that value (RB p.20); for the Ambas the federation keeps its makeup (RACE-AMBAS-04) |
| Logic/Entities/Effects/BuildingDeployedEffect.cs | ApplyTo | dead | The `default` throw: every building type deployed has a case |
| Logic/Entities/Effects/ConversionEffect.cs | ApplyTo | not a rule | Line 152 is the null default of the range boost and line 153 the wording of the log line |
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
| Logic/Entities/Effects/EnlargeFederationEffect.cs | ApplyTo | known bug | The additional clusters of line 27 are reached only by the ACT-FED-25 known-bug test |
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
| Logic/Entities/Effects/IvitsFederationExpandedEffect.cs | ApplyTo | not a rule | Defensive: a hex of the expansion already in the federation, or with a structure of another player, which the finder never hands over |
| Logic/Entities/Effects/LogEffect.cs | ApplyTo | not a rule | Logging: the branch for a log line of no player |
| Logic/Entities/Effects/MergeFederationsEffect.cs | .ctor | known bug | The merge of two federations, created only by a mine or the Lost Planet next to two own federations: reached only by the ACT-FED-22 known-bug tests, where it throws (line 37) before the rest runs |
| Logic/Entities/Effects/MergeFederationsEffect.cs | AdditionalClusters | known bug | The merge of two federations, created only by a mine or the Lost Planet next to two own federations: reached only by the ACT-FED-22 known-bug tests, where it throws (line 37) before the rest runs |
| Logic/Entities/Effects/MergeFederationsEffect.cs | ApplyTo | known bug | The merge of two federations, created only by a mine or the Lost Planet next to two own federations: reached only by the ACT-FED-22 known-bug tests, where it throws (line 37) before the rest runs |
| Logic/Entities/Effects/MergeFederationsEffect.cs | ConnectingHex | known bug | The merge of two federations, created only by a mine or the Lost Planet next to two own federations: reached only by the ACT-FED-22 known-bug tests, where it throws (line 37) before the rest runs |
| Logic/Entities/Effects/MergeFederationsEffect.cs | FederationIds | known bug | The merge of two federations, created only by a mine or the Lost Planet next to two own federations: reached only by the ACT-FED-22 known-bug tests, where it throws (line 37) before the rest runs |
| Logic/Entities/Effects/PowerReturnsFromGaiaAreaEffect.cs | ApplyTo | dead | Only the Itars' handler creates it, always with 4 tokens after checking the Gaia area holds them, so the zero branches and the Taklons' brainstone branch never run |
| Logic/Entities/Effects/RawStateChangeEffect.cs | .ctor | dead | Nothing creates a `RawStateChangeEffect` |
| Logic/Entities/Effects/RawStateChangeEffect.cs | ApplyTo | dead | Nothing creates a `RawStateChangeEffect` |
| Logic/Entities/Effects/RawStateChangeEffect.cs | ChangeFn | dead | Nothing creates a `RawStateChangeEffect` |
| Logic/Entities/Effects/SpecialActionUsedEffect.cs | ApplyTo | dead | The `default` throw: every special action type has a case |
| Logic/Entities/Effects/TechnologyTrackBonusTakenEffect.cs | ApplyTo | dead | The `default` throw: only areas with a level-5 reward reach it |
| Logic/FederationRules/FederationFinder.cs | Complete | not a rule | Suggesting federations is an aid of the website, not a rule: the rules are judged by `FederationFinder.Judge`, and this code is proven by Engine.Test/Logic/FederationRules |
| Logic/FederationRules/FederationFinder.cs | MoreExist | not a rule | Suggesting federations is an aid of the website, not a rule: the rules are judged by `FederationFinder.Judge`, and this code is proven by Engine.Test/Logic/FederationRules |
| Logic/FederationRules/FederationFinder.cs | Offers | not a rule | Suggesting federations is an aid of the website, not a rule: the rules are judged by `FederationFinder.Judge`, and this code is proven by Engine.Test/Logic/FederationRules |
| Logic/FederationRules/FederationFinder.cs | Suggest | not a rule | Suggesting federations is an aid of the website, not a rule: the rules are judged by `FederationFinder.Judge`, and this code is proven by Engine.Test/Logic/FederationRules |
| Logic/FederationRules/FederationFinder.cs | Suggestions | not a rule | Suggesting federations is an aid of the website, not a rule: the rules are judged by `FederationFinder.Judge`, and this code is proven by Engine.Test/Logic/FederationRules |
| Logic/FederationRules/FederationFinder.cs | CanTakeTokenWithoutExpanding | not a rule | Suggesting federations is an aid of the website, not a rule: the rules are judged by `FederationFinder.Judge`, and this code is proven by Engine.Test/Logic/FederationRules |
| Logic/FederationRules/FederationFinder.cs | Buildings | not a rule | Accessors of the suggestion records, read by the website only; the suggestions are not a rule, see `Suggest` |
| Logic/FederationRules/FederationFinder.cs | Satellites | not a rule | Accessors of the suggestion records, read by the website only; the suggestions are not a rule, see `Suggest` |
| Logic/FederationRules/FederationFinder.cs | PowerValue | not a rule | Accessors of the suggestion records, read by the website only; the suggestions are not a rule, see `Suggest` |
| Logic/FederationRules/FederationFinder.cs | Error | not a rule | Accessor of the selection record: read only on a refusal, whose messages the rule tests read; the accessor of a legal selection is never read |
| Logic/FederationRules/FederationFinder.cs | IsLegal | not a rule | Accessor of the selection record, covered through the handler; the uncovered line is the record declaration |
| Logic/FederationRules/FederationFinder.cs | .ctor | not a rule | Accessors of the records built by `Suggest`, which no rule scenario calls |
| Logic/FederationRules/FederationFinder.cs | IsStructure | not a rule | Defensive: the Gaiaformer half of the test; a Gaiaformer is never counted as a structure of a federation |
| Logic/FederationRules/FederationFinder.cs | Judge | not a rule | Defensive: null or unknown hex ids in a selection, which the website never sends |
| Logic/FederationRules/FederationProblem.cs | .ctor | not a rule | Suggesting federations is an aid of the website, not a rule: the rules are judged by `FederationFinder.Judge`, and this code is proven by Engine.Test/Logic/FederationRules |
| Logic/FederationRules/FederationProblem.cs | HexIds | not a rule | Suggesting federations is an aid of the website, not a rule: the rules are judged by `FederationFinder.Judge`, and this code is proven by Engine.Test/Logic/FederationRules |
| Logic/FederationRules/FederationProblem.cs | MaxSatellites | not a rule | Suggesting federations is an aid of the website, not a rule: the rules are judged by `FederationFinder.Judge`, and this code is proven by Engine.Test/Logic/FederationRules |
| Logic/FederationRules/FederationProblem.cs | PowerValue | not a rule | Suggesting federations is an aid of the website, not a rule: the rules are judged by `FederationFinder.Judge`, and this code is proven by Engine.Test/Logic/FederationRules |
| Logic/FederationRules/FederationSearch.cs | .ctor | not a rule | Suggesting federations is an aid of the website, not a rule: the rules are judged by `FederationFinder.Judge`, and this code is proven by Engine.Test/Logic/FederationRules (the search; `Judge` runs the same search for one selection) |
| Logic/FederationRules/FederationSearch.cs | AllGroups | not a rule | Suggesting federations is an aid of the website, not a rule: the rules are judged by `FederationFinder.Judge`, and this code is proven by Engine.Test/Logic/FederationRules (the search; `Judge` runs the same search for one selection) |
| Logic/FederationRules/FederationSearch.cs | Claim | not a rule | Suggesting federations is an aid of the website, not a rule: the rules are judged by `FederationFinder.Judge`, and this code is proven by Engine.Test/Logic/FederationRules (the search; `Judge` runs the same search for one selection) |
| Logic/FederationRules/FederationSearch.cs | Closure | not a rule | Suggesting federations is an aid of the website, not a rule: the rules are judged by `FederationFinder.Judge`, and this code is proven by Engine.Test/Logic/FederationRules (the search; `Judge` runs the same search for one selection) |
| Logic/FederationRules/FederationSearch.cs | Complete | not a rule | Suggesting federations is an aid of the website, not a rule: the rules are judged by `FederationFinder.Judge`, and this code is proven by Engine.Test/Logic/FederationRules (the search; `Judge` runs the same search for one selection) |
| Logic/FederationRules/FederationSearch.cs | Connection | not a rule | Suggesting federations is an aid of the website, not a rule: the rules are judged by `FederationFinder.Judge`, and this code is proven by Engine.Test/Logic/FederationRules (the search; `Judge` runs the same search for one selection) |
| Logic/FederationRules/FederationSearch.cs | Federations | not a rule | Suggesting federations is an aid of the website, not a rule: the rules are judged by `FederationFinder.Judge`, and this code is proven by Engine.Test/Logic/FederationRules (the search; `Judge` runs the same search for one selection) |
| Logic/FederationRules/FederationSearch.cs | Find | not a rule | Suggesting federations is an aid of the website, not a rule: the rules are judged by `FederationFinder.Judge`, and this code is proven by Engine.Test/Logic/FederationRules (the search; `Judge` runs the same search for one selection) |
| Logic/FederationRules/FederationSearch.cs | Groups | not a rule | Suggesting federations is an aid of the website, not a rule: the rules are judged by `FederationFinder.Judge`, and this code is proven by Engine.Test/Logic/FederationRules (the search; `Judge` runs the same search for one selection) |
| Logic/FederationRules/FederationSearch.cs | IsClosed | not a rule | Suggesting federations is an aid of the website, not a rule: the rules are judged by `FederationFinder.Judge`, and this code is proven by Engine.Test/Logic/FederationRules (the search; `Judge` runs the same search for one selection) |
| Logic/FederationRules/FederationSearch.cs | IsConnected | not a rule | Suggesting federations is an aid of the website, not a rule: the rules are judged by `FederationFinder.Judge`, and this code is proven by Engine.Test/Logic/FederationRules (the search; `Judge` runs the same search for one selection) |
| Logic/FederationRules/FederationSearch.cs | Relax | not a rule | Suggesting federations is an aid of the website, not a rule: the rules are judged by `FederationFinder.Judge`, and this code is proven by Engine.Test/Logic/FederationRules (the search; `Judge` runs the same search for one selection) |
| Logic/FederationRules/FederationSearch.cs | Search | not a rule | Suggesting federations is an aid of the website, not a rule: the rules are judged by `FederationFinder.Judge`, and this code is proven by Engine.Test/Logic/FederationRules (the search; `Judge` runs the same search for one selection) |
| Logic/FederationRules/FederationSearch.cs | Solve | not a rule | Suggesting federations is an aid of the website, not a rule: the rules are judged by `FederationFinder.Judge`, and this code is proven by Engine.Test/Logic/FederationRules (the search; `Judge` runs the same search for one selection) |
| Logic/FederationRules/FederationSearch.cs | Take | not a rule | Suggesting federations is an aid of the website, not a rule: the rules are judged by `FederationFinder.Judge`, and this code is proven by Engine.Test/Logic/FederationRules (the search; `Judge` runs the same search for one selection) |
| Logic/FederationRules/FederationSearch.cs | Within | not a rule | Suggesting federations is an aid of the website, not a rule: the rules are judged by `FederationFinder.Judge`, and this code is proven by Engine.Test/Logic/FederationRules (the search; `Judge` runs the same search for one selection) |
| Logic/FederationRules/FederationSearch.cs | PowerValue | not a rule | Suggesting federations is an aid of the website, not a rule: the rules are judged by `FederationFinder.Judge`, and this code is proven by Engine.Test/Logic/FederationRules (the search; `Judge` runs the same search for one selection) |
| Logic/FederationRules/FederationSearch.cs | Satellites | not a rule | Suggesting federations is an aid of the website, not a rule: the rules are judged by `FederationFinder.Judge`, and this code is proven by Engine.Test/Logic/FederationRules (the search; `Judge` runs the same search for one selection) |
| Logic/FederationRules/FederationSearch.cs | MinimumSatellites | not a rule | Suggesting federations is an aid of the website, not a rule: the rules are judged by `FederationFinder.Judge`, and this code is proven by Engine.Test/Logic/FederationRules (the search; `Judge` runs the same search for one selection) |
| Logic/FederationRules/FederationSearch.cs | Verdict | not a rule | Suggesting federations is an aid of the website, not a rule: the rules are judged by `FederationFinder.Judge`, and this code is proven by Engine.Test/Logic/FederationRules (the search; `Judge` runs the same search for one selection) |
| Logic/FederationRules/FederationSearch.cs | CostAt | not a rule | Defensive: the branch for a set of terminals with no recorded cost; no selection reaches it |
| Logic/FederationRules/FederationSearch.cs | HexNeighbours | not a rule | Defensive: the branch for a hex the graph does not hold; the finder gives the graph map hexes only |
| Logic/FederationRules/FederationSearch.cs | Judge | not a rule | Defensive: a selection with no groups at all, and the guards of the search that only `Suggest` reaches |
| Logic/GameManager.cs | DeleteGame | not a rule | Game deletion (spec: not a rule) |
| Logic/GameManager.cs | GetAllGames | not a rule | Game lists (spec: not a rule) |
| Logic/GameManager.cs | GetGameBySlug | not a rule | Game lookup by the URL slug (game management, like the game lists) |
| Logic/GameManager.cs | GetGameAtAction | not a rule | Rollback and its pass step (spec: not a rule) |
| Logic/GameManager.cs | GetHandlerType | not a rule | Reflection plumbing: the null-conditional branches of the type scan |
| Logic/GameManager.cs | GetPlayerNotes | not a rule | Notes (spec: not a rule) |
| Logic/GameManager.cs | GetUserFinishedGames | not a rule | Game lists (spec: not a rule) |
| Logic/GameManager.cs | GetUserGames | not a rule | Game lists (spec: not a rule) |
| Logic/GameManager.cs | HandleAction | not a rule | Defensive: the null-conditional branches of line 300 are for a pending decision effect without a decision, which no handler creates |
| Logic/GameManager.cs | LoadGame | not a rule | Defensive: a move on an ended game; after the game end nobody is the active player, so no valid move reaches it |
| Logic/GameManager.cs | PerformFinalScoring | not a rule | PENDING OWNER: lines 705-708 move the Taklons' brainstone for the leftover-power count of the resource scoring, a convenience RB p.18 does not have (LATER.md lines 23 and 29) |
| Logic/GameManager.cs | PerformUpkeep | dead | The `default` throw (line 369) and the `GaiaDecisions` subphase (lines 538-546), which nothing sets (the Gaia phase decisions use `IncomeDecisions`); the `?? throw` of line 567 is defensive |
| Logic/GameManager.cs | SavePlayerNotes | not a rule | Notes (spec: not a rule) |
| Logic/GameManager.cs | UpdateFinalScorings | dead | The `default` throw: every final scoring tile has a case |
| Logic/GameManager.cs | ValidateCreateGameCommand | not a rule | Create-game validation (spec: not a rule) |
| Logic/HandleActionResult.cs | NewState | not a rule | Read by the server, not by the engine |
| Logic/InvalidEffectException.cs | .ctor | dead | Never thrown |
| Logic/InvalidPhaseException.cs | .ctor | not a rule | Defensive: thrown for a move of another game phase, which the website never sends |
| Logic/PlanetaryInstituteActionAttribute.cs | Race | dead | The attribute is checked for presence only; its race is never read |
| Logic/Utils/BuildingUtils.cs | HasSpareBuildingsOfType | dead | Asked only for mines and the upgrade targets: the Gaiaformer, satellite, Lost Planet, space station and `default` arms never run |
| Logic/Utils/Factory.cs | InitialSetupPhase | dead | Line 68 is an unused local |
| Logic/Utils/FederationTokenUtils.cs | GetFederationBonuses | dead | The `default` throw: every federation token type has a case |
| Logic/Utils/FederationTokenUtils.cs | SpendFederationToken | dead | No caller |
| Logic/Utils/GaiaformingUtils.cs | CanStartGaiaProject | not a rule | Called only by the server's view of what the active player may do (`ActivePlayerResolver`): what the website offers, not a rule |
| Logic/Utils/GaiaformingUtils.cs | GetActualCostForGaiaProject | not a rule | Defensive: the `default` throw is for a player with no Gaiaformer unlocked, refused before (ACT-GAIA-04) |
| Logic/Utils/GaiaformingUtils.cs | UnlockGaiaformer | dead | No caller |
| Logic/Utils/IncomeUtils.cs | FromBooster | dead | The `default` throw: every booster has a case |
| Logic/Utils/IncomeUtils.cs | FromEconomyTrack | dead | The `steps == 0` half of line 306: the Economy income is recomputed only after a step up, never at level 0 |
| Logic/Utils/IncomeUtils.cs | FromStandardTechnologyTile | dead | The `default` throw: only income tiles are asked |
| Logic/Utils/IncomeUtils.cs | UpdateIncomeFrom | not a rule | Defensive: the `default` and base-income throws and the player without a booster cannot happen in a valid game |
| Logic/Utils/PointUtils.cs | CountElements | dead | The `default` throw: every final scoring tile has a case |
| Logic/Utils/PointUtils.cs | GetGhostPlayerCount | dead | The `default` throw: every final scoring tile has a case |
| Logic/Utils/PointUtils.cs | ProcessFinalScoring | not a rule | Defensive: the branch for a scored player without a state |
| Logic/Utils/PowerManagementUtils.cs | ChargeablePowerByPlayer | known bug | The 0-VP branch (lines 108-111) and the short-of-VP branch (line 126) are the POWER-15 known bug. Lines 119-120 (PENDING OWNER) drop the offer to a player who passed and whose next income fills the cycle anyway, a convenience since charging then changes nothing (LATER.md line 38) |
| Logic/Utils/PowerManagementUtils.cs | ChargeablePowerByPlayerAfterIncomes | not a rule | PENDING OWNER: part of the convenience of `ChargeablePowerByPlayer`: the power cycle after the next income of a player who passed, used to drop an offer that charging could not change (LATER.md line 38) |
| Logic/Utils/PowerManagementUtils.cs | GetChargePowerEffects | not a rule | PENDING OWNER: lines 39-41 and 55-63, in round 6 for a player who passed: an offer of more than 1 power is dropped (no decision, nothing charged), an offer of 1 power is charged at once (for the Taklons with their institute, the token and the power); the remaining branch of line 89 is the Itars' 1 power after passing, charged at once. Conveniences, since RB p.18 gives power no value at the end (LATER.md line 38) |
| Logic/Utils/RaceUtils.cs | GetColor | not a rule | Called only by the server's views (`ActivePlayerResolver`, `GameInfoViews`): display and what the website offers |
| Logic/Utils/RaceUtils.cs | GetInitialResearchStep | dead | The `default` throw (every starting level is one of the six areas) and the null-conditional of line 111 |
| Logic/Utils/RaceUtils.cs | GetName | not a rule | Called only by the server's views (`ActivePlayerResolver`, `GameInfoViews`): display and what the website offers |
| Logic/Utils/RaceUtils.cs | GetPlanetaryInstituteActionInfo | not a rule | Called only by the server's views (`ActivePlayerResolver`, `GameInfoViews`): display and what the website offers |
| Logic/Utils/RaceUtils.cs | GetRaceActionInfo | not a rule | Called only by the server's views (`ActivePlayerResolver`, `GameInfoViews`): display and what the website offers |
| Logic/Utils/RaceUtils.cs | GetRacePlanetType | not a rule | Called only by the server's views (`ActivePlayerResolver`, `GameInfoViews`): display and what the website offers |
| Logic/Utils/RaceUtils.cs | GetRightAcademyActionInfo | not a rule | Called only by the server's views (`ActivePlayerResolver`, `GameInfoViews`): display and what the website offers |
| Logic/Utils/RaceUtils.cs | Id | not a rule | Called only by the server's views (`ActivePlayerResolver`, `GameInfoViews`): display and what the website offers |
| Logic/Utils/RaceUtils.cs | Name | not a rule | Called only by the server's views (`ActivePlayerResolver`, `GameInfoViews`): display and what the website offers |
| Logic/Utils/ResearchUtils.cs | ApplyStep | not a rule | Defensive: lines 39-41 throw for a level 5 the research handler already refused (ACT-RESEARCH-07, ACT-RESEARCH-08); line 49 is the `default` throw |
| Logic/Utils/ResearchUtils.cs | CanPlayerAdvanceToLevel | not a rule | Defensive: the callers always ask for the level above the current one |
| Logic/Utils/ResourceUtils.cs | ApplyCost | dead | The `default` throw: every cost type applied has a case |
| Logic/Utils/ResourceUtils.cs | ApplyGain | not a rule | PENDING OWNER: lines 360-364 give the Taklons' brainstone back with the first power token gained after it was discarded, which the rulebook does not settle (LATER.md line 37). Dead or defensive otherwise: the `default` throw (334), a return after a charge already spent (437-438), a terraforming cost below 1 (473-474) and null defaults (373, 529) |
| Logic/Utils/ResourceUtils.cs | CanPayCost | dead | The Gaia project and federation token cost arms (lines 57-58, 207-231) are never asked (the token arm would even call itself); no resource cost carries power (lines 95-114); the brainstone outside the bowls (lines 197-202) is never part of a cost |
| Logic/Utils/ResourceUtils.cs | CanPayPowerCost | not a rule | Defensive: lines 122-124 return for a cost of 0, which no power action has (RB p.23). The burn computed below them is tested as ACT-POWERQIC-21 |
| Logic/Utils/ResourceUtils.cs | GetBaseResources | dead | No caller |
| Logic/Utils/TerraformationUtils.cs | GetActualTerraformationCost | dead | The `default` throw: every terraforming cost has a case (the Transdim mine fails before, LATER.md) |
| Logic/Utils/TurnOrderUtils.cs | GetNextPlayer | dead | No caller passes `onlyActive: false` or `backwards: true`; lines 47-49 are defensive |
| Model/Actions/NullAction.cs | Type | not a rule | The type tag of the class, for serialization and the website |
| Model/Actions/PlayerAction.cs | Clone | not a rule | Copy plumbing |
| Model/Actions/PlayerAction.cs | SpawnedFromActionId | not a rule | Groups log lines under the move that caused them |
| Model/Board/Building.cs | GetActualPowerValue | dead | The `default` label shares its body with the Gaiaformer, satellite and space station cases and is never reached by another type |
| Model/Decisions/AcceptOrDeclineLastStepDecision.cs | Description | not a rule | Display text of the decision |
| Model/Decisions/ChargePowerDecision.cs | Description | not a rule | Display text of the decision |
| Model/Decisions/ChooseTechnologyTileDecision.cs | Description | not a rule | Display text of the decision |
| Model/Decisions/FreeTechnologyStepDecision.cs | Description | not a rule | Display text of the decision |
| Model/Decisions/ItarsBurnPowerForTechnologyTileDecision.cs | Description | not a rule | Display text of the decision |
| Model/Decisions/PerformConversionOrPassTurnDecision.cs | Description | not a rule | Display text of the decision |
| Model/Decisions/PlaceLostPlanetDecision.cs | Description | not a rule | Display text of the decision |
| Model/Decisions/SelectFederationTokenToScoreDecision.cs | Description | not a rule | Display text of the decision |
| Model/Decisions/SelectFederationTokenToScoreDecision.cs | Type | not a rule | The type tag of the class, for serialization and the website |
| Model/Decisions/SortIncomesDecision.cs | Description | not a rule | Display text of the decision |
| Model/Decisions/TaklonsLeechDecision.cs | Description | not a rule | Display text of the decision |
| Model/Decisions/TerransDecideIncomeDecision.cs | Description | not a rule | Display text of the decision |
| Model/Decisions/TerransDecideIncomeDecision.cs | Type | not a rule | The type tag of the class, for serialization and the website |
| Model/GaiaProjectGame.cs | Clone | not a rule | Copy plumbing: the null-conditional branches |
| Model/GaiaProjectGame.cs | LogAction | not a rule | Logging: log lines grouped under a parent move |
| Model/GameLog.cs | IsSystem | not a rule | Read by the server's log views |
| Model/PlayerInGame.cs | ClearTempEffects | not a rule | Defensive: a player without a state |
| Model/PlayerInGame.cs | Clone | not a rule | Copy plumbing: the null-conditional branches |
| Model/PlayerInGame.cs | HasPassed | not a rule | Defensive: a player without an action state |
| Model/Players/ActionState.cs | MustTakeAction | not a rule | Defensive: the `?? throw` for an action type without a phase and the null default |
| Model/Players/AdvancedTechnologyTile.cs | HasAction | not a rule | Called only by the server's view of what the active player may do (`ActivePlayerResolver`): what the website offers, not a rule |
| Model/Players/Federation.cs | Add | not a rule | PENDING OWNER: the satellite-or-station branch of line 25 is reached only when a space station joins the Ivits' federation (`IvitsPlaceSpaceStationActionHandler`, which the rulebook does not settle, LATER.md line 36); lines 18-20 are defensive (the hex added is never a member already) |
| Model/Players/Federation.cs | Enlarge | known bug | Adds other own planets to a federation: reached only by the ACT-FED-25 known-bug test |
| Model/Players/FederationToken.cs | FromFederation | dead | No caller |
| Model/Players/Gaiaformer.cs | AllToUnlock | dead | No caller |
| Model/Players/Income.cs | Type | not a rule | The type tag of the class, for serialization and the website |
| Model/Players/PlayerState.cs | Clone | not a rule | Copy plumbing: the null-conditional branches |
| Model/Players/PowerPools.cs | Empty | dead | No caller |
| Model/Players/RoundBooster.cs | HasAction | not a rule | Called only by the server's view of what the active player may do (`ActivePlayerResolver`): what the website offers, not a rule |
| Model/Players/StandardTechnologyTile.cs | HasAction | not a rule | Called only by the server's view of what the active player may do (`ActivePlayerResolver`): what the website offers, not a rule |
