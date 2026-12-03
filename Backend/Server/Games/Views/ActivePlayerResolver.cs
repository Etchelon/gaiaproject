using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json;
using GaiaProject.Common.Reflection;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic;
using GaiaProject.Engine.Logic.ActionHandlers.Rounds;
using GaiaProject.Engine.Logic.Board.Map;
using GaiaProject.Engine.Logic.Catalog;
using GaiaProject.Engine.Logic.Entities;
using GaiaProject.Engine.Logic.Entities.Effects.Costs;
using GaiaProject.Engine.Logic.FederationRules;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Board;
using GaiaProject.Engine.Model.Decisions;
using GaiaProject.Engine.Model.Players;
using GaiaProject.ViewModels.AvailableActions;
using GaiaProject.ViewModels.Decisions;
using GaiaProject.ViewModels.Players;

namespace GaiaProject.Server.Games.Views
{
	/// <summary>
	/// The active player part of the game view, moved from the old server's Mapping/Resolvers with the smallest edits:
	/// Newtonsoft's JsonConvert became JsonSerializer with default options, which keeps the PascalCase keys of the Ivits
	/// AdditionalData that the app parses.
	/// </summary>
	public class ActivePlayerResolver
	{
		private readonly List<PowerActionType> PowerActionsForColonization = new List<PowerActionType> { PowerActionType.Gain1TerraformingStep, PowerActionType.Gain2TerraformingSteps };

		// Id of the player that we're mapping the ViewModel for
		public ActivePlayerInfoViewModel? Resolve(GaiaProjectGame game, string? requestPlayerId)
		{
			if (game.Ended.HasValue)
			{
				return null;
			}

			// If there are players that must take a pending decision, the active player is the first of them in turn order.
			// The turn order has already been calculated when creating the decision
			var decision = game.PendingDecisions.FirstOrDefault();
			if (decision != null)
			{
				var player = game.Players.Single(p => p.Id == decision.PlayerId);
				return new ActivePlayerInfoViewModel
				{
					Id = decision.PlayerId,
					Username = player.Username,
					RaceId = player.RaceId,
					Reason = GetReason(player, decision),
					AvailableActions = new List<AvailableActionViewModel>(),
					PendingDecision = player.Id == requestPlayerId
						? GetPendingDecision(player, decision, game)
						: null
				};
			}

			// Otherwise the current player is the active one
			var currentPlayer = game.CurrentPlayer;
			if (currentPlayer == null)
			{
				return null;
			}

			// The server plays the Automa's turns: nobody can act for it
			if (currentPlayer.IsAutoma)
			{
				return new ActivePlayerInfoViewModel
				{
					Id = currentPlayer.Id,
					Username = currentPlayer.Username,
					RaceId = currentPlayer.RaceId,
					Reason = "Automa is playing",
					AvailableActions = new List<AvailableActionViewModel>()
				};
			}

			var availableActions = GetAvailableActions(currentPlayer, game);
			return new ActivePlayerInfoViewModel
			{
				Id = currentPlayer.Id,
				Username = currentPlayer.Username,
				RaceId = currentPlayer.RaceId,
				Reason = GetReason(currentPlayer, availableActions),
				AvailableActions = currentPlayer.Id == requestPlayerId
					? availableActions
					: new List<AvailableActionViewModel>()
			};
		}

		private string GetReason(PlayerInGame player, PendingDecision decision)
		{
			var raceName = player.RaceId.HasValue
				? Enum.GetName(typeof(Race), player.RaceId.Value)
				: null;
			return raceName != null
				? $"{player.Username} ({raceName}) {decision.Description}"
				: $"{player.Username} {decision.Description}";
		}

		private string GetReason(PlayerInGame player, List<AvailableActionViewModel> availableActions)
		{
			// The conversions offered beside a move the player must make do not make it a choice
			var choices = player.Actions.PossibleActions.Any()
				? availableActions.Where(a => a.Type != ActionType.Conversions).ToList()
				: availableActions;
			var description = choices.Count != 1
				? "should take an action"
				: choices.Single().Description;
			var raceName = player.RaceId.HasValue
				? Enum.GetName(typeof(Race), player.RaceId.Value)
				: null;
			return raceName != null
				? $"{player.Username} ({raceName}) {description}"
				: $"{player.Username} {description}";
		}

		private List<AvailableActionViewModel> GetAvailableActions(PlayerInGame player, GaiaProjectGame game)
		{
			var mapService = new MapService(game.BoardState.Map);
			// Special case: player must take main action
			if (!player.Actions.PossibleActions.Any())
			{
				Debug.Assert(!player.Actions.HasPerformedMainAction, "Player has already performed the main action and, if active, should have an action to perform.");

				var availableActions = new List<AvailableActionViewModel>
				{
					new AvailableActionViewModel
					{
						Type = ActionType.Pass,
						Description = "Pass",
						InteractionState = new InteractionStateViewModel
						{
							ClickableRoundBoosters = game.BoardState.RoundBoosters.AvailableRoundBooster
								.Where(b => !b.IsTaken)
								.Select(b => b.Id)
								.ToList()
						}
					},
				};

				// Get all reachable hexes for build and upgrade actions
				var hasAvailableMines = player.State.Buildings.Mines < BuildingUtils.NumMines;
				var colonizableHexesInfo = mapService.GetHexesColonizableBy(player);
				var colonizableHexes = colonizableHexesInfo.Select(o => o.hex).ToList();
				var colonizableTransdimPlanets = colonizableHexes.OfType(PlanetType.Transdim).Empty().Gaiaformed(false).ToArray();
				var colonizableNonTransdimPlanets = colonizableHexes.Except(colonizableTransdimPlanets)
					.Where(h => !LacksTheGaiaformerToRetire(player, h))
					.ToArray();
				if (hasAvailableMines && colonizableNonTransdimPlanets.Any())
				{
					availableActions.Add(new AvailableActionViewModel
					{
						Type = ActionType.ColonizePlanet,
						Description = "Colonize",
						InteractionState = new InteractionStateViewModel
						{
							ClickableHexes = colonizableNonTransdimPlanets.Select(h =>
							{
								var id = h.Id;
								var requiredQics = colonizableHexesInfo.Single(o => o.hex.Id == id).requiredQics;
								return new InteractionStateViewModel.ColonizableHexViewModel { Id = id, RequiredQics = requiredQics };
							}).ToList()
						}
					});
				}

				var hasAvailableGaiaformers = player.State.Gaiaformers.Any(gf => gf.Unlocked && gf.Available);
				if (hasAvailableGaiaformers && colonizableTransdimPlanets.Any() && GaiaformingUtils.CanStartGaiaProject(player, game))
				{
					availableActions.Add(new AvailableActionViewModel
					{
						Type = ActionType.StartGaiaProject,
						Description = "Gaia project",
						InteractionState = new InteractionStateViewModel
						{
							ClickableHexes = colonizableTransdimPlanets.Select(h =>
							{
								var id = h.Id;
								var requiredQics = colonizableHexesInfo.Single(o => o.hex.Id == id).requiredQics;
								return new InteractionStateViewModel.ColonizableHexViewModel { Id = id, RequiredQics = requiredQics };
							}).ToList()
						}
					});
				}

				var exploreSpaceshipAction = GetExploreSpaceshipAction(player, game);
				if (exploreSpaceshipAction != null)
				{
					availableActions.Add(exploreSpaceshipAction);
				}

				var playersHexes = mapService.GetPlayersHexes(player.Id, false, player.RaceId != Race.Lantids);
				var hexesWithUpgradableBuildings = playersHexes
					.Except(playersHexes.WithBuildingType(BuildingType.PlanetaryInstitute))
					.Except(playersHexes.WithBuildingType(BuildingType.AcademyLeft))
					.Except(playersHexes.WithBuildingType(BuildingType.AcademyRight))
					.Except(playersHexes.WithBuildingType(BuildingType.LostPlanet))
					.Except(playersHexes.WithBuildingType(BuildingType.IvitsSpaceStation))
					.Except(playersHexes.WithBuildingType(BuildingType.Satellite))
					.Select(h => h.Id).ToList();
				if (hexesWithUpgradableBuildings.Any())
				{
					availableActions.Add(new AvailableActionViewModel
					{
						Type = ActionType.UpgradeExistingStructure,
						Description = "Upgrade",
						InteractionState = new InteractionStateViewModel
						{
							ClickableHexes = hexesWithUpgradableBuildings.Select(id => new InteractionStateViewModel.ColonizableHexViewModel { Id = id }).ToList(),
						}
					});
				}

				var researchableTechnologies = player.State.ResearchAdvancements
					.Where(rad =>
					{
						var canPayResearchTechnologyCost = ResourceUtils.CanPayCost(
							new ResourcesCost(new Resources { Knowledge = 4 }),
							new ActionContext(new NullAction { PlayerId = player.Id }, game), out _);
						return canPayResearchTechnologyCost && ResearchUtils.CanPlayerAdvanceToLevel(rad.Steps + 1, rad.Track, player.Id, game).can;
					})
					.Select(rad => new InteractionStateViewModel.ResearcheableTechnologyViewModel { Track = rad.Track, NextStep = rad.Steps + 1 })
					.ToList();
				if (researchableTechnologies.Any())
				{
					availableActions.Add(new AvailableActionViewModel
					{
						Type = ActionType.ResearchTechnology,
						Description = "Research",
						InteractionState = new InteractionStateViewModel
						{
							ClickableResearchTracks = researchableTechnologies,
						}
					});
				}

				var availablePowerActions = game.BoardState.ResearchBoard.PowerActions.Where(pa => pa.IsAvailable);
				// If the player has no mines left or cannot colonize any planet, remove the two actions that give terraformation steps
				if (!hasAvailableMines || !colonizableNonTransdimPlanets.Any())
				{
					availablePowerActions = availablePowerActions.Where(o => !PowerActionsForColonization.Contains(o.Type));
				}
				// Nor are they offered when no planet could be paid for with their steps, after their power and every conversion
				availablePowerActions = availablePowerActions
					.Where(o => !PowerActionsForColonization.Contains(o.Type)
						|| SomePlanetMightBePaid(player, mapService, o.Type == PowerActionType.Gain2TerraformingSteps ? 2 : 1, 0, PowerTokensSpentOn(o.Type, player)))
					.ToList();

				var usablePowerActions = availablePowerActions
					.Select(pa =>
					{
						var powerCost = pa.Type.GetAttributeOfType<ActionCostAttribute>().Cost;
						var (canPay, toBurn) = ResourceUtils.CanPayPowerCost(powerCost, new ActionContext(new NullAction { PlayerId = player.Id }, game));
						return new { Type = pa.Type, CanPay = canPay, ToBurn = toBurn };
					})
					.Where(o => o.CanPay)
					.ToList();
				if (usablePowerActions.Any())
				{
					availableActions.Add(new AvailableActionViewModel
					{
						Type = ActionType.Power,
						Description = "Power action",
						InteractionState = new InteractionStateViewModel
						{
							ClickablePowerActions = usablePowerActions.Select(o => new InteractionStateViewModel.UsablePowerActionViewModel
							{
								Type = o.Type,
								PowerToBurn = o.ToBurn,
							})
							.ToList(),
						}
					});
				}

				var usableQicActions = game.BoardState.ResearchBoard.QicActions
					.Where(qa =>
					{
						if (!qa.IsAvailable)
						{
							return false;
						}

						var qicCost = qa.Type.GetAttributeOfType<ActionCostAttribute>().Cost;
						var canPay = ResourceUtils.CanPayCost(
							new ResourcesCost(new Resources { Qic = qicCost }),
							new ActionContext(new NullAction { PlayerId = player.Id }, game), out _
						);
						return canPay;
					})
					.Select(qa => qa.Type)
					.ToList();
				if (usableQicActions.Any())
				{
					availableActions.Add(new AvailableActionViewModel
					{
						Type = ActionType.Qic,
						Description = "Qic action",
						InteractionState = new InteractionStateViewModel
						{
							ClickableQicActions = usableQicActions,
						}
					});
				}

				var usableOwnStandardTiles = player.State.StandardTechnologyTiles
					.Where(st => st.HasAction && !st.CoveredByAdvancedTile && !st.Used)
					.Select(st => st.Id)
					.ToList();
				var usableOwnAdvancedTiles = player.State.AdvancedTechnologyTiles
					.Where(at => at.HasAction && !at.Used)
					.Select(at => at.Id)
					.ToList();
				if (usableOwnStandardTiles.Any() || usableOwnAdvancedTiles.Any())
				{
					availableActions.Add(new AvailableActionViewModel
					{
						Type = ActionType.UseTechnologyTile,
						Description = "Use Tech Tile",
						InteractionState = new InteractionStateViewModel
						{
							ClickableOwnStandardTiles = usableOwnStandardTiles,
							ClickableOwnAdvancedTiles = usableOwnAdvancedTiles
						}
					});
				}

				var canUseOwnRoundBooster = player.State.RoundBooster.HasAction && !player.State.RoundBooster.Used;
				// The boosters' mines are offered only when some planet could be paid for with their step or range, after every
				// conversion
				if (player.State.RoundBooster.Id == RoundBoosterType.TerraformActionGainCredits)
				{
					canUseOwnRoundBooster = canUseOwnRoundBooster && hasAvailableMines && SomePlanetMightBePaid(player, mapService, 1, 0, 0);
				}
				if (player.State.RoundBooster.Id == RoundBoosterType.BoostRangeGainPower)
				{
					// LF p.9: the range also serves to explore a spaceship (never one in a base game, which has none)
					canUseOwnRoundBooster = canUseOwnRoundBooster
						&& ((hasAvailableMines && SomePlanetMightBePaid(player, mapService, 0, 3, 0)) || hasAvailableGaiaformers
							|| SomeShipMightBeExplored(player, game, 3));
				}

				if (canUseOwnRoundBooster)
				{
					availableActions.Add(new AvailableActionViewModel
					{
						Type = ActionType.UseRoundBooster,
						Description = "Use Round Booster",
						InteractionState = new InteractionStateViewModel
						{
							CanUseOwnRoundBooster = true
						}
					});
				}

				var canUsePlanetaryInstitute = RaceUtils.GetPlanetaryInstituteActionInfo(player) != null
											   && player.State.Buildings.PlanetaryInstitute
											   && !player.Actions.HasUsedPlanetaryInstitute;
				var canUseRightAcademy = player.State.Buildings.AcademyRight && !player.Actions.HasUsedRightAcademy;
				var canUseRaceAction = RaceUtils.GetRaceActionInfo(player) != null && !player.Actions.HasUsedRaceAction;

				if (canUsePlanetaryInstitute)
				{
					var actionInfo = RaceUtils.GetPlanetaryInstituteActionInfo(player);
					var clickableHexes = player.RaceId switch
					{
						Race.Ambas => mapService.GetPlayersHexes(player.Id, false, true).WithBuildingType(BuildingType.Mine).Select(h => new InteractionStateViewModel.ColonizableHexViewModel { Id = h.Id }).ToList(),
						Race.Firaks => mapService.GetPlayersHexes(player.Id, false, true).WithBuildingType(BuildingType.ResearchLab).Select(h => new InteractionStateViewModel.ColonizableHexViewModel { Id = h.Id }).ToList(),
						Race.Ivits => mapService.GetHexesReachableBy(player)
							.Where(o => o.hex.IsSpace && BuildingUtils.HasSpareBuildingsOfType(BuildingType.IvitsSpaceStation, player))
							.Select(o => new InteractionStateViewModel.ColonizableHexViewModel { Id = o.hex.Id, RequiredQics = o.requiredQics })
							.ToList(),
						_ => new List<InteractionStateViewModel.ColonizableHexViewModel>()
					};
					if (clickableHexes.Any())
					{
						availableActions.Add(new AvailableActionViewModel
						{
							Type = actionInfo.Id,
							Description = $"PI - {actionInfo.Name}",
							InteractionState = new InteractionStateViewModel
							{
								ClickableHexes = clickableHexes,
								CanUsePlanetaryInstitute = true
							}
						});
					}
				}
				if (canUseRightAcademy)
				{
					var actionInfo = RaceUtils.GetRightAcademyActionInfo(player);
					availableActions.Add(new AvailableActionViewModel
					{
						Type = actionInfo.Id,
						Description = $"AC - {actionInfo.Name}",
						InteractionState = new InteractionStateViewModel
						{
							CanUseRightAcademy = true
						}
					});
				}
				if (canUseRaceAction)
				{
					var actionInfo = RaceUtils.GetRaceActionInfo(player);
					availableActions.Add(new AvailableActionViewModel
					{
						Type = actionInfo.Id,
						Description = $"{player.RaceId} - {actionInfo.Name}",
						InteractionState = new InteractionStateViewModel
						{
							CanUseRaceAction = true
						}
					});
				}

				var formFederationAction = GetFormFederationAction(player, game);
				if (formFederationAction != null)
				{
					availableActions.Add(formFederationAction);
				}

				availableActions.Add(new AvailableActionViewModel
				{
					Type = ActionType.Conversions,
					Description = "Conversions",
				});
				return availableActions;
			}

			var mandatedActions = player.Actions.PossibleActions.Select(type =>
			{
				switch (type)
				{
					default:
						throw new ArgumentOutOfRangeException(nameof(type), $"Action type {type} not handled.");
					case ActionType.ColonizePlanet:
						{
							Debug.Assert(
								player.State.TempTerraformationSteps.HasValue || player.State.RangeBoost.HasValue,
								"A player is mandated to colonize a planet only after obtaining temp boost or terraforming steps from either a Round Booster or a Power Action"
							);

							Debug.Assert(player.RaceId != null, "player.RaceId != null");
							return new AvailableActionViewModel
							{
								Type = ActionType.ColonizePlanet,
								Description = "should colonize a planet",
								InteractionState = new InteractionStateViewModel
								{
									ClickableHexes = PayablePlanetsToColonize(player, mapService)
										.Select(o => new InteractionStateViewModel.ColonizableHexViewModel { Id = o.hex.Id, RequiredQics = o.requiredQics })
										.ToList()
								}
							};
						}
					case ActionType.StartGaiaProject:
						{
							Debug.Assert(player.State.RangeBoost.HasValue,
								"A player is mandated to colonize a planet OR start a gaia project only after obtaining temp boost"
							);
							return GetStartGaiaProjectAction(player, game, mapService);
						}
					case ActionType.ExploreSpaceship:
						{
							return GetExploreSpaceshipAction(player, game, "should explore a spaceship");
						}
					case ActionType.PlaceInitialStructure:
						{
							Debug.Assert(player.RaceId != null, "player.RaceId != null");
							var racePlanetType = RaceUtils.GetRacePlanetType(player.RaceId.Value);
							return new AvailableActionViewModel
							{
								Type = type,
								Description = player.RaceId == Race.Ivits ? "must place the Planetary Institute" : "must place a mine",
								InteractionState = new InteractionStateViewModel
								{
									ClickableHexes = mapService.GetColonizableHexesOfType(racePlanetType).Select(h => new InteractionStateViewModel.ColonizableHexViewModel { Id = h.Id }).ToList()
								}
							};
						}
					case ActionType.SelectRace:
						{
							var allRaces = GameCatalog.Factions(game.Options.Expansion);
							var takenRaces = game.Options.Auction
								? game.Setup.AuctionState.AvailableRaces
								: game.Players
									.Select(p => p.RaceId ?? Race.None)
									.Where(r => r != Race.None)
									.ToList();
							var availableRaces = allRaces
								.Except(allRaces.Where(r =>
									takenRaces.Any(tr => RaceUtils.GetColor(tr) == RaceUtils.GetColor(r))))
								.ToList();
							return new AvailableActionViewModel
							{
								Type = type,
								Description = "must select the race",
								InteractionState = new InteractionStateViewModel
								{
									AvailableRaces = availableRaces
								}
							};
						}
					case ActionType.BidForRace:
						{
							return new AvailableActionViewModel
							{
								Type = type,
								Description = "must bid for a race",
								InteractionState = new InteractionStateViewModel()
							};
						}
					case ActionType.AdjustSectors:
						{
							return new AvailableActionViewModel
							{
								Type = type,
								Description = "can adjust the map",
							};
						}
					case ActionType.SelectStartingRoundBooster:
						{
							var availableRoundBoosters = game.BoardState.RoundBoosters
								.AvailableRoundBooster
								.Where(rb => !rb.IsTaken)
								.Select(rb => rb.Id)
								.ToList();
							return new AvailableActionViewModel
							{
								Type = type,
								Description = "must select the starting round booster",
								InteractionState = new InteractionStateViewModel
								{
									ClickableRoundBoosters = availableRoundBoosters
								}
							};
						}
				}
			})
			.OfType<AvailableActionViewModel>()
			.ToList();
			// Conversions are free actions (RB p.16): a player who must build the mine of their action may raise its cost first
			if (game.CurrentPhaseId == GamePhase.Rounds)
			{
				mandatedActions.Add(new AvailableActionViewModel
				{
					Type = ActionType.Conversions,
					Description = "Conversions",
				});
			}
			return mandatedActions;
		}

		/// <summary>
		/// The planets of the colonize move a player must make (no Transdim planet that is not gaiaformed, and no Gaia planet
		/// or asteroids with terraforming steps to use), with the Q.I.C. their range needs, that they could pay for after every
		/// conversion, the Gaiaformer that asteroids retire included.
		/// The range is the one their Q.I.C. give now, as the engine checks it, unless reachOf names a player whose Q.I.C. are
		/// counted instead.
		/// </summary>
		private static List<(Hex hex, int requiredQics)> PayablePlanetsToColonize(PlayerInGame player, MapService mapService, int powerSpentFirst = 0,
			PlayerInGame? reachOf = null)
		{
			var colonizableHexesInfo = mapService.GetHexesColonizableBy(reachOf ?? player);
			IEnumerable<Hex> colonizableHexes = colonizableHexesInfo.Select(o => o.hex);
			colonizableHexes = colonizableHexes
				.Except(colonizableHexes.OfType(PlanetType.Transdim).Gaiaformed(false));
			if (player.State.TempTerraformationSteps.HasValue)
			{
				colonizableHexes = colonizableHexes.Except(colonizableHexes.Gaia()).Except(colonizableHexes.OfType(PlanetType.Asteroids));
			}
			return colonizableHexes
				.Where(h => !LacksTheGaiaformerToRetire(player, h))
				.Select(h => colonizableHexesInfo.Single(o => o.hex.Id == h.Id))
				.Where(o => PayableColonization.MightPay(player, ColonizationUtils.GetColonizationCost(player, o.hex, o.requiredQics, out _), powerSpentFirst,
					ColonizationUtils.RetiresAGaiaformer(player, o.hex)))
				.ToList();
		}

		/// <summary>A mine on asteroids needs an available Gaiaformer to retire (LF p.10).</summary>
		private static bool LacksTheGaiaformerToRetire(PlayerInGame player, Hex hex)
		{
			return ColonizationUtils.RetiresAGaiaformer(player, hex) && !GaiaformingUtils.HasAvailableGaiaformer(player.State);
		}

		/// <summary>
		/// Whether, after a move that gives these terraforming steps or this range and spends this power, the colonize move it
		/// calls for could have a planet the player could pay for, counting the planets that Q.I.C. from conversions bring in range.
		/// </summary>
		private static bool SomePlanetMightBePaid(PlayerInGame player, MapService mapService, int extraSteps, int extraRange, int powerSpentFirst)
		{
			var boosted = player.Clone();
			if (extraSteps > 0)
			{
				boosted.State.TempTerraformationSteps = (boosted.State.TempTerraformationSteps ?? 0) + extraSteps;
			}
			if (extraRange > 0)
			{
				boosted.State.RangeBoost = (boosted.State.RangeBoost ?? 0) + extraRange;
			}
			return PayablePlanetsToColonize(boosted, mapService, powerSpentFirst, PayableColonization.WithEveryQicForRange(boosted)).Any();
		}

		/// <summary>
		/// Whether a ship could be explored with this much more range: the handler's own checks, run for a copy of the player
		/// whose range is boosted, as the booster's action would leave it.
		/// </summary>
		private static bool SomeShipMightBeExplored(PlayerInGame player, GaiaProjectGame game, int extraRange)
		{
			var boosted = player.Clone();
			boosted.State.RangeBoost = (boosted.State.RangeBoost ?? 0) + extraRange;
			return ExploreSpaceshipActionHandler.ExplorableShips(game, boosted).Any();
		}

		/// <summary>The power tokens a power action takes from area III: half, rounded up, for the Nevlas with their Planetary Institute.</summary>
		private static int PowerTokensSpentOn(PowerActionType type, PlayerInGame player)
		{
			var cost = type.GetAttributeOfType<ActionCostAttribute>().Cost;
			var isNevlasWithPlanetaryInstitute = player.RaceId == Race.Nevlas && player.State.Buildings.PlanetaryInstitute;
			return isNevlasWithPlanetaryInstitute ? (int)Math.Ceiling((double)cost / 2) : cost;
		}

		private PendingDecisionViewModel GetPendingDecision(PlayerInGame player, PendingDecision decision, GaiaProjectGame game)
		{
			switch (decision)
			{
				default:
					throw new ArgumentOutOfRangeException(nameof(decision.Type), $"Decision type {decision.Type} not handled.");
				case PerformConversionOrPassTurnDecision cop:
					return new PerformConversionOrPassTurnDecisionViewModel();
				case ChargePowerDecision cp:
					return new ChargePowerDecisionViewModel(cp.Amount);
				case AcceptOrDeclineLastStepDecision als:
					return new AcceptOrDeclineLastStepDecisionViewModel(als.Track);
				case PlaceLostPlanetDecision plp:
					{
						var mapService = new MapService(game.BoardState.Map);
						var reachableHexesInfo = mapService.GetHexesReachableBy(player);
						var emptySpaceHexes = reachableHexesInfo.Select(o => o.hex)
							.Space()
							.Empty();
						return new PlaceLostPlanetDecisionViewModel
						{
							InteractionState = new InteractionStateViewModel
							{
								ClickableHexes = emptySpaceHexes.Select(h =>
								{
									var id = h.Id;
									var requiredQics = reachableHexesInfo.Single(o => o.hex.Id == id).requiredQics;
									return new InteractionStateViewModel.ColonizableHexViewModel { Id = id, RequiredQics = requiredQics };
								}).ToList()
							}
						};
					}
				case TerransDecideIncomeDecision cpfg:
					return new TerransConvertPowerFromGaiaDecisionViewModel(cpfg.Power);
				case ItarsBurnPowerForTechnologyTileDecision bpftt:
					return new ItarsBurnPowerForTechnologyTileDecisionViewModel();
				case SortIncomesDecision si:
					return new SortIncomesDecisionViewModel(si.PowerIncomes, si.PowerTokenIncomes);
				case ChooseTechnologyTileDecision chooseTechTile:
					{
						var interaction = new InteractionStateViewModel();
						var selectableStandardTiles = new List<StandardTechnologyTileType>();
						foreach (var type in GameCatalog.InPlay<StandardTechnologyTileType>(game.Options.Expansion))
						{
							if (player.State.StandardTechnologyTiles.Any(t => t.Id == type))
							{
								continue;
							}
							selectableStandardTiles.Add(type);
						}

						interaction.ClickableStandardTiles = selectableStandardTiles;
						var hasFederationTokensToSpend = player.State.FederationTokens.Any(f => !f.UsedForTechOrAdvancedTile);
						var hasStandardTilesToCover = player.State.StandardTechnologyTiles.Any(f => !f.CoveredByAdvancedTile);
						if (hasFederationTokensToSpend && hasStandardTilesToCover)
						{
							var technologiesAtLevel4Or5 = player.State.ResearchAdvancements.Where(adv => adv.Steps >= 4);
							var selectableAdvancedTiles = technologiesAtLevel4Or5
								.Select(tech => game.BoardState.ResearchBoard.Tracks.Single(t => t.Id == tech.Track))
								.Where(track => track.IsAdvancedTileAvailable)
								.Select(track => track.AdvancedTileType)
								.ToList();
							interaction.ClickableAdvancedTiles = selectableAdvancedTiles;
						}
						return new ChooseTechnologyTileDecisionViewModel
						{
							InteractionState = interaction
						};
					}
				case FreeTechnologyStepDecision freeTech:
					{
						IEnumerable<ResearchAdvancement> researchableTechnologies = player.State.ResearchAdvancements;
						if (freeTech.ResearchableTechnologies?.Any() ?? false)
						{
							researchableTechnologies = researchableTechnologies.Where(adv => freeTech.ResearchableTechnologies.Contains(adv.Track));
						}
						var clickableResearchTracks = researchableTechnologies
							.Where(adv =>
								ResearchUtils.CanPlayerAdvanceToLevel(adv.Steps + 1, adv.Track, player.Id, game).can)
							.Select(adv => new InteractionStateViewModel.ResearcheableTechnologyViewModel
							{
								Track = adv.Track,
								NextStep = adv.Steps + 1
							})
							.ToList();
						return new FreeTechnologyStepDecisionViewModel
						{
							InteractionState = new InteractionStateViewModel
							{
								ClickableResearchTracks = clickableResearchTracks
							}
						};
					}
				case SelectFederationTokenToScoreDecision reScoreDecision:
					{
						return new SelectFederationTokenToScoreDecisionViewModel
						{
							InteractionState = new InteractionStateViewModel
							{
								ClickableOwnFederations = reScoreDecision.AvailableTokens.ToList()
							}
						};
					}
				case TaklonsLeechDecision leechDecision:
					{
						return new TaklonsLeechDecisionViewModel(leechDecision.ChargeablePowerBeforeToken, leechDecision.ChargeablePowerAfterToken);
					}
			}
		}

		private AvailableActionViewModel? GetStartGaiaProjectAction(PlayerInGame player, GaiaProjectGame game, MapService mapService)
		{
			var colonizableHexesInfo = mapService.GetHexesColonizableBy(player);
			var colonizableHexes = colonizableHexesInfo.Select(o => o.hex);
			var colonizableTransdimPlanets = colonizableHexes.OfType(PlanetType.Transdim).Empty().Gaiaformed(false).ToArray();
			var hasAvailableGaiaformers = player.State.Gaiaformers.Any(gf => gf.Unlocked && gf.Available);
			if (hasAvailableGaiaformers && colonizableTransdimPlanets.Any() && GaiaformingUtils.CanStartGaiaProject(player, game))
			{
				return new AvailableActionViewModel
				{
					Type = ActionType.StartGaiaProject,
					Description = "Gaia project",
					InteractionState = new InteractionStateViewModel
					{
						ClickableHexes = colonizableTransdimPlanets.Select(h =>
						{
							var id = h.Id;
							var requiredQics = colonizableHexesInfo.Single(o => o.hex.Id == id).requiredQics;
							return new InteractionStateViewModel.ColonizableHexViewModel { Id = id, RequiredQics = requiredQics };
						}).ToList()
					}
				};
			}

			return null;
		}

		/// <summary>
		/// The ships the player can explore now (the handler's own checks: a shuttle left, none on the ship, in range with
		/// their Q.I.C., the cost payable), with the cost of their Exploration board. Null when there is none, as in a game
		/// without ships.
		/// </summary>
		private static AvailableActionViewModel? GetExploreSpaceshipAction(PlayerInGame player, GaiaProjectGame game, string description = "Explore")
		{
			var explorable = ExploreSpaceshipActionHandler.ExplorableShips(game, player);
			if (!explorable.Any())
			{
				return null;
			}

			return new AvailableActionViewModel
			{
				Type = ActionType.ExploreSpaceship,
				Description = description,
				InteractionState = new InteractionStateViewModel
				{
					ClickableHexes = explorable
						.Select(o => new InteractionStateViewModel.ColonizableHexViewModel { Id = o.hex.Id, RequiredQics = o.requiredQics })
						.ToList(),
					ExploreCost = LostFleetRules.Describe(LostFleetRules.ExplorationCost(player.RaceId!.Value)),
				}
			};
		}

		private AvailableActionViewModel? GetFormFederationAction(PlayerInGame player, GaiaProjectGame game)
		{
			if (!game.BoardState.Federations.Tokens.Any(t => t.Remaining > 0))
			{
				return null;
			}

			var finder = new FederationFinder(game, player.Id);
			var suggestions = finder.Suggest();
			if (!suggestions.Offers(finder.CanTakeTokenWithoutExpanding))
			{
				return null;
			}

			var isExpanding = player.RaceId == Race.Ivits && player.State.Federations.Any(fed => fed.HexIds.Any());
			return new AvailableActionViewModel
			{
				Type = ActionType.FormFederation,
				Description = player.RaceId != Race.Ivits ? "Form a federation" : isExpanding ? "Expand your federation" : "Form your federation",
				InteractionState = new InteractionStateViewModel
				{
					ClickableHexes = finder.Groups.SelectMany(g => g.HexIds).Select(id => new InteractionStateViewModel.ColonizableHexViewModel { Id = id }).ToList(),
				},
				AdditionalData = JsonSerializer.Serialize(new FormFederationInfoViewModel
				{
					RequiredPower = finder.NeededPower,
					CanTakeMoreTokens = finder.CanTakeTokenWithoutExpanding,
					MaxSatellites = finder.MaxSatellites,
					Suggestions = suggestions.Suggestions
						.Select(x => new FormFederationInfoViewModel.SuggestionViewModel { Buildings = x.Buildings.ToList(), Satellites = x.Satellites.ToList(), PowerValue = x.PowerValue })
						.ToList(),
					MoreSuggestionsExist = suggestions.MoreExist,
					SearchComplete = suggestions.Complete,
					Groups = finder.Groups
						.Select(g => new FormFederationInfoViewModel.GroupViewModel { HexIds = g.HexIds.ToList(), PowerValue = g.PowerValue })
						.ToList(),
					SatelliteHexes = finder.SatelliteHexes.ToList(),
				})
			};
		}
	}
}
