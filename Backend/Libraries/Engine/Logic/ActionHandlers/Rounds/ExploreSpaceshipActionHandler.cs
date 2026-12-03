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

namespace GaiaProject.Engine.Logic.ActionHandlers.Rounds
{
	/// <summary>
	/// Sends an Exploration Shuttle to a spaceship in range, for the cost of the player's Exploration board (LF p.9). A
	/// shuttle that is not the first on the ship charges the power printed on its space.
	/// </summary>
	public class ExploreSpaceshipActionHandler : ActionHandlerBase<ExploreSpaceshipAction>
	{
		private ActionContext _ctx;
		private ShipState _ship;
		private bool _isInRange;
		private int _requiredQics;
		private ExplorationCost _cost;
		private PowerTokensCost _tokensCost;
		private int _space;

		// A rollback replays stored moves without validating them, after this has run: everything the effects need is worked
		// out here, and nothing here may throw for a move Validate refuses: a game without ships, or the setup, where a
		// player may have no faction yet
		protected override void InitializeImpl(GaiaProjectGame game, ExploreSpaceshipAction action)
		{
			_ctx = new ActionContext(action, game);
			if (game.CurrentPhaseId != GamePhase.Rounds)
			{
				return;
			}
			_ship = LostFleetRules.Ship(game, action.Ship);
			if (_ship == null)
			{
				return;
			}
			_isInRange = IsInRange(game, action.Ship);
			_cost = LostFleetRules.ExplorationCost(Player.RaceId!.Value);
			_tokensCost = _cost.BrainstoneToGaiaArea
				? PowerTokensCost.BrainstoneToGaiaArea()
				: _cost.PowerTokensDiscarded > 0 ? PowerTokensCost.Remove(_cost.PowerTokensDiscarded, Player) : null;
			_space = LostFleetRules.LowestFreeSpace(_ship);
		}

		protected override List<Effect> HandleImpl(GaiaProjectGame game, ExploreSpaceshipAction action)
		{
			var effects = new List<Effect>();
			if (_requiredQics > 0)
			{
				effects.Add(new ResourcesCost(new Resources { Qic = _requiredQics }));
			}
			// The engine has no cost in points: Validate has made sure the player has them
			effects.Add(new PointsGain(-_cost.Points, "Exploring a spaceship"));
			if (_tokensCost != null)
			{
				effects.Add(_tokensCost);
			}
			effects.Add(new ShuttlePlacedEffect(action.Ship));
			// The first shuttle on a ship charges nothing; the others charge at once, with no decision and no VP to pay
			if (_space > 1)
			{
				effects.Add(new PowerGain(LostFleetRules.PowerOfSpace(_space)));
			}
			// A range bonus is used up by the action, as by a mine
			effects.Add(new ClearTempStatsEffect());
			effects.Add(new PendingDecisionEffect(new PerformConversionOrPassTurnDecision()));
			return effects;
		}

		protected override (bool isValid, string errorMessage) Validate(GaiaProjectGame game, ExploreSpaceshipAction action)
		{
			if (game.CurrentPhaseId != GamePhase.Rounds)
			{
				return (false, "A spaceship can only be explored during the rounds.");
			}
			if (_ship == null)
			{
				return (false, "This spaceship is not part of this game.");
			}
			if (LostFleetRules.ShuttlesLeft(game, Player) <= 0)
			{
				return (false, "You have no Exploration Shuttle left.");
			}
			if (_ship.Shuttles.Any(s => s.PlayerId == Player.Id))
			{
				return (false, "You already have an Exploration Shuttle on this spaceship.");
			}
			if (_space == 0)
			{
				return (false, "This spaceship has no free shuttle space.");
			}
			if (!_isInRange)
			{
				return (false, "The spaceship is out of range.");
			}
			// The author's call: points cannot go below 0
			if (Player.State.Points < _cost.Points)
			{
				return (false, $"Exploring a spaceship costs you {_cost.Points} VP.");
			}
			// The author's call: the Taklons' brainstone must be in one of the three power areas
			if (_cost.BrainstoneToGaiaArea && !ResourceUtils.CanPayCost(_tokensCost, _ctx, out _))
			{
				return (false, "Your brainstone must be in a power area to explore a spaceship.");
			}
			if (_cost.PowerTokensDiscarded > 0 && !ResourceUtils.CanPayCost(_tokensCost, _ctx, out _))
			{
				return (false, "You need a power token to discard.");
			}
			return (true, null);
		}

		/// <summary>
		/// The ships the player could explore now, each with its hex and the Q.I.C. its range needs: those this handler's
		/// Validate accepts, so that what the views offer is what a posted action is allowed to do. None without ships.
		/// </summary>
		public static List<(Hex hex, int requiredQics)> ExplorableShips(GaiaProjectGame game, PlayerInGame player)
		{
			var ships = game.BoardState.LostFleet?.Ships ?? new List<ShipState>();
			return ships
				.Select(ship =>
				{
					var action = new ExploreSpaceshipAction { Ship = ship.Id, PlayerId = player.Id };
					var handler = new ExploreSpaceshipActionHandler { Game = game, Player = player };
					handler.InitializeImpl(game, action);
					return (ship: ship.Id, handler, handler.Validate(game, action).isValid);
				})
				.Where(o => o.isValid)
				.Select(o => (game.BoardState.Map.Hexes.Single(h => h.Spaceship == o.ship), o.handler._requiredQics))
				.ToList();
		}

		/// <summary>
		/// Range is measured as for a mine, from the player's planets with their Q.I.C.; the reachable hexes only hold those
		/// the player has the Q.I.C. for. A ship is no planet, so range is never measured from it.
		/// </summary>
		private bool IsInRange(GaiaProjectGame game, Spaceship ship)
		{
			var mapService = new MapService(game.BoardState.Map);
			var (hex, requiredQics) = mapService.GetHexesReachableBy(Player).FirstOrDefault(o => o.hex.Spaceship == ship);
			_requiredQics = requiredQics;
			return hex != null;
		}
	}
}
