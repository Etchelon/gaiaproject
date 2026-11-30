using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Abstractions;
using GaiaProject.Engine.Logic.Entities;
using GaiaProject.Engine.Logic.Entities.Effects;
using GaiaProject.Engine.Logic.Entities.Effects.Costs;
using GaiaProject.Engine.Logic.FederationRules;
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
				new PendingDecisionEffect(new PerformConversionOrPassTurnDecision())
			};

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
			if (!IsSelectedTokenAvailable(action.SelectedFederationToken))
			{
				return (false, "The are no remaining tokens of the selected type");
			}
			return (true, null);
		}

		private bool IsSelectedTokenAvailable(FederationTokenType type)
		{
			return Game.BoardState.Federations.Tokens.Single(t => t.Type == type).Remaining > 0;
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