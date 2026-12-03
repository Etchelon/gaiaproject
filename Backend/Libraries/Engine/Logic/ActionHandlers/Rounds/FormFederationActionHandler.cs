using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Abstractions;
using GaiaProject.Engine.Logic.Entities;
using GaiaProject.Engine.Logic.Entities.Effects;
using GaiaProject.Engine.Logic.Entities.Effects.Costs;
using GaiaProject.Engine.Logic.FederationRules;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Board;
using GaiaProject.Engine.Model.Decisions;

namespace GaiaProject.Engine.Logic.ActionHandlers.Rounds
{
	public class FormFederationActionHandler : ActionHandlerBase<FormFederationAction>
	{
		private FederationSelection _selection;

		protected override void InitializeImpl(GaiaProjectGame game, FormFederationAction action)
		{
			_selection = new FederationFinder(game, Player.Id).Judge(action.SelectedBuildings, action.SelectedSatellites);
		}

		protected override List<Effect> HandleImpl(GaiaProjectGame game, FormFederationAction action)
		{
			var effects = new List<Effect>
			{
				FederationTokenUtils.GetFederationTokenGain(action.SelectedFederationToken, game),
				new FederationTokenTakenEffect(action.SelectedFederationToken),
			};
			// LF p.15: the mine a ship's token gives is due once the action is over; its tech tile is chosen before the turn ends
			var (beyond, decision) = FederationTokenUtils.BeyondItsGains(action.SelectedFederationToken);
			effects.AddRange(beyond);
			effects.Add(new PendingDecisionEffect(decision ?? new PerformConversionOrPassTurnDecision()));

			var cost = GetActionCost();
			if (cost != null)
			{
				effects.Add(cost);
			}

			var federatedHexIds = _selection.Buildings.Concat(_selection.Satellites).ToList();
			effects.Add(Player.RaceId == Race.Ivits && Player.State.Federations.Count == 1
				? (Effect)new IvitsFederationExpandedEffect(game.BoardState.Map.Hexes.Where(h => federatedHexIds.Contains(h.Id)).ToList())
				: new FederationCreatedEffect(federatedHexIds)
			);

			// Place satellites
			effects.AddRange(_selection.Satellites.Select(hexId => new BuildingDeployedEffect(BuildingType.Satellite, hexId)));

			return effects;
		}

		protected override (bool isValid, string errorMessage) Validate(GaiaProjectGame game, FormFederationAction action)
		{
			if (!_selection.IsLegal)
			{
				return (false, _selection.Error);
			}
			var tokenError = WhyTheTokenCannotBeTaken(action.SelectedFederationToken);
			return tokenError == null ? (true, null) : (false, tokenError);
		}

		/// <summary>
		/// A pile of the supply with a token left, or the token of a ship the player has a shuttle on (LF p.10); null when it
		/// can be taken. A type the supply has no pile of and no ship holds (a base game, an unknown number, a ship's token
		/// already taken) is not available.
		/// </summary>
		private string WhyTheTokenCannotBeTaken(FederationTokenType type)
		{
			var pile = Game.BoardState.Federations.Tokens.SingleOrDefault(t => t.Type == type);
			if (pile != null)
			{
				return pile.Remaining > 0 ? null : "The are no remaining tokens of the selected type";
			}
			var ship = LostFleetRules.ShipWithFederationToken(Game, type);
			if (ship == null)
			{
				return "The selected federation token is not available.";
			}
			return LostFleetRules.HasShuttleOn(ship, Player.Id)
				? null
				: $"You need an Exploration Shuttle on the {LostFleetRules.Name(ship.Id)} to take its federation token.";
		}

		private Cost GetActionCost()
		{
			var satellitesCount = _selection.Satellites.Count;
			if (satellitesCount == 0)
			{
				return null;
			}

			return Player.RaceId == Race.Ivits
				? (Cost)new ResourcesCost(new Resources { Qic = satellitesCount })
				: PowerTokensCost.Remove(satellitesCount, Player);
		}
	}
}