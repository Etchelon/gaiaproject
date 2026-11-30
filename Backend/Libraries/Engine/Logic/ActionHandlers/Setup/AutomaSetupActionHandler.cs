using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Abstractions;
using GaiaProject.Engine.Logic.Automa;
using GaiaProject.Engine.Logic.Entities.Effects;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;

namespace GaiaProject.Engine.Logic.ActionHandlers.Setup
{
	/// <summary>
	/// The Automa places a starting mine or takes its starting round booster, handing the turn on as a person's
	/// placement or pick does.
	/// </summary>
	public class AutomaSetupActionHandler : ActionHandlerBase<AutomaSetupAction>
	{
		protected override List<Effect> HandleImpl(GaiaProjectGame game, AutomaSetupAction action)
		{
			return game.Setup.SubPhase == SetupSubPhase.InitialPlacement
				? PlaceStartingMine(game, action)
				: TakeStartingBooster(game, action);
		}

		private List<Effect> PlaceStartingMine(GaiaProjectGame game, AutomaSetupAction action)
		{
			var hex = AutomaSetup.ChooseStartingMine(game);
			action.Summary = $"places a starting mine in sector {hex.SectorNumber + 1}";
			var ret = new List<Effect>
			{
				new HexColonizedEffect(hex.PlanetType, hex.SectorId),
				new BuildingDeployedEffect(BuildingType.Mine, hex.Id)
			};

			var nextPlayerId = PlaceInitialStructureActionHandler.DetermineNextPlayer(game, Player);
			if (nextPlayerId != null)
			{
				ret.Add(new PassTurnToPlayerEffect(nextPlayerId, ActionType.PlaceInitialStructure));
			}
			else
			{
				var lastPlayer = game.Players.OrderBy(p => p.TurnOrder).Last();
				ret.Add(new PassTurnToPlayerEffect(lastPlayer.Id, ActionType.SelectStartingRoundBooster));
				ret.Add(new GotoSubphaseEffect(SetupSubPhase.SelectRoundBoosters));
			}
			return ret;
		}

		private List<Effect> TakeStartingBooster(GaiaProjectGame game, AutomaSetupAction action)
		{
			var booster = AutomaSetup.ChooseStartingBooster(game);
			action.Summary = $"takes the round booster {booster.ToDescription()}";
			var ret = new List<Effect>
			{
				new AcquireRoundBoosterEffect(booster, null)
			};

			var players = game.Players.OrderBy(p => p.TurnOrder).ToArray();
			var currentPlayerIndex = Player.TurnOrder - 1;
			if (currentPlayerIndex > 0)
			{
				ret.Add(new PassTurnToPlayerEffect(players[currentPlayerIndex - 1].Id, ActionType.SelectStartingRoundBooster));
			}
			else
			{
				ret.Add(new StartRoundsPhaseEffect());
			}
			return ret;
		}

		protected override (bool isValid, string errorMessage) Validate(GaiaProjectGame game, AutomaSetupAction action)
		{
			if (!Player.IsAutoma)
			{
				return (false, "Only the Automa plays the Automa's setup.");
			}
			var subPhase = game.CurrentPhaseId == GamePhase.Setup ? game.Setup?.SubPhase : null;
			if (subPhase != SetupSubPhase.InitialPlacement && subPhase != SetupSubPhase.SelectRoundBoosters)
			{
				return (false, "The Automa only places starting mines and takes its starting round booster.");
			}
			return (true, null);
		}
	}
}
