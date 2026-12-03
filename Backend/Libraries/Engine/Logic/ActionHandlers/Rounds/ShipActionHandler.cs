using System;
using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Abstractions;
using GaiaProject.Engine.Logic.Board.Map;
using GaiaProject.Engine.Logic.Entities;
using GaiaProject.Engine.Logic.Entities.Effects;
using GaiaProject.Engine.Logic.Entities.Effects.Costs;
using GaiaProject.Engine.Logic.Entities.Effects.Gains;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Board;
using GaiaProject.Engine.Model.Decisions;
using GaiaProject.Engine.Model.Players;

namespace GaiaProject.Engine.Logic.ActionHandlers.Rounds
{
	/// <summary>
	/// Uses an action space of a spaceship the player has an Exploration Shuttle on (LF p.10): the cost printed above it is
	/// paid, an action token covers it until the end of the round, and its effect follows (LF p.13, p.14).
	/// </summary>
	public class ShipActionHandler : ActionHandlerBase<ShipActionAction>
	{
		private ShipState _ship;
		private ShipActionSpace _space;
		private bool _canPayCost;
		private int? _powerToBurn;

		// A rollback replays stored moves without validating them, after this has run: what paying needs is worked out here,
		// and nothing here may throw for a move Validate refuses: a game without ships, outside the rounds, a space that does
		// not exist
		protected override void InitializeImpl(GaiaProjectGame game, ShipActionAction action)
		{
			if (game.CurrentPhaseId != GamePhase.Rounds)
			{
				return;
			}
			_ship = LostFleetRules.Ship(game, action.Ship);
			_space = ShipActions.Get(action.Ship, action.Space);
			if (_ship == null || _space == null)
			{
				return;
			}
			var ctx = new ActionContext(action, game);
			var (canPayPower, powerToBurn) = ResourceUtils.CanPayPowerCost(_space.Cost.Power, ctx);
			_canPayCost = canPayPower && ResourceUtils.CanPayCost(NonPowerCost(), ctx, out _);
			_powerToBurn = powerToBurn;
		}

		protected override List<Effect> HandleImpl(GaiaProjectGame game, ShipActionAction action)
		{
			var effects = new List<Effect>();
			if (_powerToBurn.HasValue)
			{
				// Burning is a free action taken before the action, as for a power action (RB p.16)
				var conversionsHandler = new ConversionsActionHandler();
				var burning = new ConversionsAction
				{
					PlayerId = action.PlayerId,
					Conversions = Enumerable.Range(0, _powerToBurn.Value).Select(_ => Conversion.BurnPower).ToList(),
				};
				effects.Add(conversionsHandler.Handle(game, burning).Single());
			}
			var cost = _space.Cost;
			effects.Add(new ResourcesCost(new Resources
			{
				Power = PowerToSpend(),
				Qic = cost.Qic,
				Ores = cost.Ores,
				Knowledge = cost.Knowledge,
				Credits = cost.Credits,
			}));
			effects.Add(new ShipActionUsedEffect(action.Ship, action.Space));

			PendingDecision decision = null;
			switch (_space.Effect)
			{
				case ShipActionEffect.RescoreFederationToken:
					{
						// LF p.13: with all the token's immediate effects, its mine or its tech tile included
						var (again, choice) = FederationTokenUtils.RescoreOwnToken(Player, game);
						effects.AddRange(again);
						decision = choice;
						break;
					}
				case ShipActionEffect.GainTechnologyTile:
					decision = new ChooseTechnologyTileDecision();
					break;
				case ShipActionEffect.GainCreditsAndQic:
					effects.Add(new ResourcesGain(new Resources { Credits = 2, Qic = 1 }, "Spaceship action"));
					break;
				case ShipActionEffect.PointsPerStandardTechTile:
					// LF p.13: covered or not, so every standard tile the player took counts
					effects.Add(new PointsGain(2 + Player.State.StandardTechnologyTiles.Count, "Spaceship action"));
					break;
				case ShipActionEffect.PointsPerPlanetType:
					effects.Add(new PointsGain(2 + Player.State.KnownPlanetTypes.Count, "Spaceship action"));
					break;
				case ShipActionEffect.ResearchStep:
					// The next research step costs no knowledge, with the usual rules for level 5
					decision = new FreeTechnologyStepDecision();
					break;
				// The four effects below are carried out by the move that must follow, through that move's own handler, as for
				// the terraforming power action and the range booster: the same player stays current, so nobody plays between
				case ShipActionEffect.RangeBoost:
					// LF p.14: as the base special action "+3 range"; LF p.9: the range also serves to explore a spaceship
					effects.Add(new RangeBoostGain(3));
					effects.Add(new PassTurnToPlayerEffect(Player.Id, new List<ActionType>
					{
						ActionType.ColonizePlanet, ActionType.StartGaiaProject, ActionType.ExploreSpaceship,
					}));
					return effects;
				case ShipActionEffect.TerraformingStep:
					effects.Add(new TempTerraformationStepsGain(1));
					effects.Add(new PassTurnToPlayerEffect(Player.Id, ActionType.ColonizePlanet));
					return effects;
				case ShipActionEffect.UpgradeMineToTradingStation:
				case ShipActionEffect.UpgradeTradingStationToResearchLab:
					// The mark tells the upgrade's handler which upgrade is owed, and that it is paid
					effects.Add(new ShipActionMarkEffect(_space.Effect));
					effects.Add(new PassTurnToPlayerEffect(Player.Id, ActionType.UpgradeExistingStructure));
					return effects;
				case ShipActionEffect.InstantGaiaProject:
					// The mark tells the Gaia project's handler to move no tokens and to turn the planet at once
					effects.Add(new ShipActionMarkEffect(_space.Effect));
					effects.Add(new PassTurnToPlayerEffect(Player.Id, ActionType.StartGaiaProject));
					return effects;
				case ShipActionEffect.AsteroidMine:
					// The mark tells the mine's handler that it goes on asteroids, is free and needs no Gaiaformer
					effects.Add(new ShipActionMarkEffect(_space.Effect));
					effects.Add(new PassTurnToPlayerEffect(Player.Id, ActionType.ColonizePlanet));
					return effects;
				default:
					throw new ArgumentOutOfRangeException(nameof(action), $"Spaceship action effect {_space.Effect} not handled");
			}
			effects.Add(new PendingDecisionEffect(decision ?? new PerformConversionOrPassTurnDecision()));
			return effects;
		}

		protected override (bool isValid, string errorMessage) Validate(GaiaProjectGame game, ShipActionAction action)
		{
			if (game.CurrentPhaseId != GamePhase.Rounds)
			{
				return (false, "A spaceship's action can only be used during the rounds.");
			}
			if (_ship == null)
			{
				return (false, "This spaceship is not part of this game.");
			}
			if (_space == null)
			{
				return (false, "This spaceship has no such action space.");
			}
			if (_ship.Shuttles.All(s => s.PlayerId != Player.Id))
			{
				return (false, "You need an Exploration Shuttle on this spaceship.");
			}
			if (_ship.UsedActions.Contains(action.Space))
			{
				return (false, "This action space was already used this round.");
			}
			if (!_canPayCost)
			{
				return (false, $"You cannot pay {ShipActions.Describe(_space.Cost)} for this action.");
			}
			// The author's call 1: a space whose effect cannot be carried out at all is refused before anything is paid
			var cannot = WhyTheEffectCannotBeCarriedOut(game);
			return cannot == null ? (true, null) : (false, cannot);
		}

		private string WhyTheEffectCannotBeCarriedOut(GaiaProjectGame game)
		{
			switch (_space.Effect)
			{
				case ShipActionEffect.RescoreFederationToken:
					return Player.State.FederationTokens.Count == 0 ? "You have no federation token to score again." : null;
				case ShipActionEffect.ResearchStep:
					{
						var canAdvance = Player.State.ResearchAdvancements.Any(adv =>
							ResearchUtils.CanPlayerAdvanceToLevel(adv.Steps + 1, adv.Track, Player.Id, game).can);
						return canAdvance ? null : "You cannot advance in any research area.";
					}
				case ShipActionEffect.TerraformingStep:
					return BuildingUtils.HasSpareBuildingsOfType(BuildingType.Mine, Player) ? null : "You have no mine left to build.";
				case ShipActionEffect.UpgradeMineToTradingStation:
					return CanUpgradeAny(game) ? null : "You have no mine to upgrade to a trading station.";
				case ShipActionEffect.UpgradeTradingStationToResearchLab:
					return CanUpgradeAny(game) ? null : "You have no trading station to upgrade to a research lab.";
				case ShipActionEffect.InstantGaiaProject:
					{
						// The cost paid here holds no Q.I.C., so the reach the Gaia project will have is the reach now
						var canStart = GaiaformingUtils.HasAvailableGaiaformer(Player.State) && TransdimPlanetsInReach(game, Player).Any();
						return canStart ? null : "You cannot start a Gaia project now.";
					}
				case ShipActionEffect.AsteroidMine:
					{
						if (!BuildingUtils.HasSpareBuildingsOfType(BuildingType.Mine, Player))
						{
							return "You have no mine left to build.";
						}
						// The cost paid here holds no Q.I.C., so the reach the mine will have is the reach now
						return AsteroidsInReach(game, Player).Any() ? null : "You have no asteroids in reach to build on.";
					}
				case ShipActionEffect.GainTechnologyTile:
				case ShipActionEffect.GainCreditsAndQic:
				case ShipActionEffect.PointsPerStandardTechTile:
				case ShipActionEffect.PointsPerPlanetType:
				case ShipActionEffect.RangeBoost:
					// The range is not checked here, as for the range booster: the server offers the space only with a target
					return null;
				default:
					throw new ArgumentOutOfRangeException(nameof(game), $"Spaceship action effect {_space.Effect} not handled");
			}
		}

		/// <summary>Whether the space's upgrade has a building to upgrade, and a building of the new type is left.</summary>
		private bool CanUpgradeAny(GaiaProjectGame game)
		{
			var (from, to) = ShipActions.Upgrade(_space.Effect)!.Value;
			return BuildingUtils.HasSpareBuildingsOfType(to, Player) && BuildingsToUpgrade(game, Player, from).Any();
		}

		/// <summary>
		/// The spaces the player can use now, each with the power tokens to burn first (null when none): those Validate accepts,
		/// so that what the views offer is what a posted action is allowed to do. It changes nothing in the game and never
		/// throws; none in a game without ships, or outside the rounds.
		/// </summary>
		public static IReadOnlyList<(ShipActionSpace Space, int? PowerToBurn)> UsableSpaces(GaiaProjectGame game, PlayerInGame player)
		{
			var ships = game.BoardState.LostFleet?.Ships;
			if (ships == null || game.CurrentPhaseId != GamePhase.Rounds || player.State == null)
			{
				return Array.Empty<(ShipActionSpace, int?)>();
			}
			return ShipActions.All
				.Where(space => ships.Any(ship => ship.Id == space.Ship))
				.Select(space =>
				{
					var action = new ShipActionAction { Ship = space.Ship, Space = space.Space, PlayerId = player.Id };
					var handler = new ShipActionHandler { Game = game, Player = player };
					handler.InitializeImpl(game, action);
					return (space, handler, handler.Validate(game, action).isValid);
				})
				.Where(o => o.isValid)
				.Select(o => (o.space, o.handler._powerToBurn))
				.ToList();
		}

		// The targets of the moves the spaces leave owed, as the handlers of those moves check them, for this handler's checks
		// and for the server's offer of the owed move

		/// <summary>
		/// The Transdim planets a Gaia project can start on, with the Q.I.C. their range needs: in reach with the player's Q.I.C.,
		/// not turned into Gaia planets yet, with no building (StartGaiaProjectActionHandler's checks of the planet).
		/// </summary>
		public static List<(Hex hex, int requiredQics)> TransdimPlanetsInReach(GaiaProjectGame game, PlayerInGame player)
		{
			return new MapService(game.BoardState.Map).GetHexesReachableBy(player)
				.Where(o => o.hex.PlanetType == PlanetType.Transdim && !(o.hex.WasGaiaformed ?? false) && !o.hex.Buildings.Any())
				.ToList();
		}

		/// <summary>
		/// The asteroids the Eclipse's mine can go on, with the Q.I.C. their range needs: in reach with the player's Q.I.C., free,
		/// or for the Lantids beside another player's mine, and holding none of the player's buildings (ColonizePlanetActionHandler's
		/// checks of the planet).
		/// </summary>
		public static List<(Hex hex, int requiredQics)> AsteroidsInReach(GaiaProjectGame game, PlayerInGame player)
		{
			return new MapService(game.BoardState.Map).GetHexesReachableBy(player)
				.Where(o => o.hex.PlanetType == PlanetType.Asteroids
					&& o.hex.Buildings.All(b => b.PlayerId != player.Id)
					&& (!o.hex.Buildings.Any() || ColonizationUtils.IsLantidsParasiteMine(player, o.hex)))
				.ToList();
		}

		/// <summary>
		/// The hexes with a building of the player of this type that UpgradeExistingStructureActionHandler accepts to upgrade:
		/// the Lantids' mines beside another player's building are left out, as that handler refuses them.
		/// </summary>
		public static List<Hex> BuildingsToUpgrade(GaiaProjectGame game, PlayerInGame player, BuildingType from)
		{
			return game.BoardState.Map.Hexes
				.Where(h => h.Buildings.Any(b => b.PlayerId == player.Id && b.Type == from)
					&& !BuildingUtils.IsLantidsMineOnAnotherPlayersPlanet(player, h))
				.ToList();
		}

		/// <summary>The part of the cost that is not power, which ResourceUtils.CanPayCost checks.</summary>
		private ResourcesCost NonPowerCost()
		{
			var cost = _space.Cost;
			return new ResourcesCost(new Resources { Qic = cost.Qic, Ores = cost.Ores, Knowledge = cost.Knowledge, Credits = cost.Credits });
		}

		/// <summary>
		/// The power the cost states, which ResourceUtils.ApplyCost spends from area III as it is given: the tokens of a power
		/// action (half for the Nevlas with their institute). The author's call 6: when the Taklons' brainstone is in area III
		/// after burning and their ordinary tokens there are fewer than a cost below 3, the brainstone pays it, and its third
		/// power is lost: stating 3 makes ApplyCost move the brainstone and no ordinary token, never driving area III below 0.
		/// </summary>
		private int PowerToSpend()
		{
			var tokens = ResourceUtils.PowerTokensToSpend(_space.Cost.Power, Player);
			if (Player.RaceId != Race.Taklons || tokens == 0 || tokens >= ResourceUtils.BrainstonePowerValue)
			{
				return tokens;
			}
			var power = Player.State.Resources.Power;
			var burns = _powerToBurn ?? 0;
			// The first burn moves the brainstone up from area II instead of an ordinary token
			var brainstoneBurnt = power.Brainstone == PowerPools.BrainstoneLocation.Bowl2 && burns > 0;
			var brainstoneInAreaIII = power.Brainstone == PowerPools.BrainstoneLocation.Bowl3 || brainstoneBurnt;
			var ordinaryInAreaIII = power.Bowl3 + burns - (brainstoneBurnt ? 1 : 0);
			return brainstoneInAreaIII && ordinaryInAreaIII < tokens ? ResourceUtils.BrainstonePowerValue : tokens;
		}
	}
}
