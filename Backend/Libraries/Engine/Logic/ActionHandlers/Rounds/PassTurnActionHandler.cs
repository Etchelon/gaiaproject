using System.Collections.Generic;
using GaiaProject.Engine.Logic.Abstractions;
using GaiaProject.Engine.Logic.Entities.Effects;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;

namespace GaiaProject.Engine.Logic.ActionHandlers.Rounds
{
	public class PassTurnActionHandler : ActionHandlerBase<PassTurnAction>
	{
		protected override List<Effect> HandleImpl(GaiaProjectGame game, PassTurnAction action)
		{
			var nextPlayerId = TurnOrderUtils.GetNextPlayer(action.PlayerId, game, true);
			var effects = new List<Effect>
			{
				new PassTurnToPlayerEffect(nextPlayerId)
			};
			// The author's call 1: ending the turn gives up the mine a spaceship's piece gave, with its free steps when it is due;
			// also while the piece's research step is still pending (the turn check lets the end of the turn through then), so
			// that the mine never comes in a later turn
			if (Player.State?.OwedMine != null)
			{
				if (GrantedMines.IsDue(Player))
				{
					effects.Add(new ClearTempStatsEffect());
				}
				effects.Add(new OwedMineEffect(null));
				effects.Add(new LogEffect("gives up the mine"));
			}
			return effects;
		}

		protected override (bool isValid, string errorMessage) Validate(GaiaProjectGame game, PassTurnAction action)
		{
			if (game.CurrentPlayerId != action.PlayerId)
			{
				return (false, "Player is not the active player.");
			}
			return (true, null);
		}
	}
}
