using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model;

namespace GaiaProject.Engine.Logic.Entities.Effects
{
	public class PassTurnToPlayerEffect : Effect
	{
		public List<ActionType> MandatoryActions { get; } = new List<ActionType>();

		public PassTurnToPlayerEffect(string targetPlayer, ActionType? mandatoryAction = null)
		{
			PlayerId = targetPlayer;
			if (mandatoryAction != null)
			{
				MandatoryActions.Add(mandatoryAction.Value);
			}
		}

		public PassTurnToPlayerEffect(string targetPlayer, List<ActionType> mandatoryActions)
		{
			PlayerId = targetPlayer;
			MandatoryActions = mandatoryActions;
		}

		public override void ApplyTo(GaiaProjectGame game)
		{
			var currentPlayer = game.CurrentPlayer;
			// A player's action calls for other actions
			if (currentPlayer != null && currentPlayer.Id == PlayerId && MandatoryActions.Any())
			{
				currentPlayer.Actions.MustTakeAction(MandatoryActions);
				return;
			}

			// When a player passes, the PlayerPassedEffect is executed before this one and
			// therefore there is not a CurrentPlayer anymore
			GiveUpTheOwedMine(game);
			game.CurrentPlayer?.Actions.TurnPassed();
			var nextPlayer = game.Players.Single(p => p.Id == PlayerId);
			if (MandatoryActions.Any())
			{
				nextPlayer.Actions.MustTakeAction(MandatoryActions);
			}
			else
			{
				nextPlayer.Actions.MustTakeMainAction();
			}
			++game.CurrentTurn;
		}

		/// <summary>
		/// The author's call 1: ending the turn gives up the mine a spaceship's piece gave. A move that ends the turn on its own
		/// way (a main action "and pass" slipped in through the turn check's gap while the piece's research step is pending)
		/// would otherwise carry it into a later turn. Logged only when a mine was owed, so an ordinary turn's log is unchanged;
		/// the Lost Planet does not pass the turn while a mine is owed, so it keeps the mine.
		/// </summary>
		private void GiveUpTheOwedMine(GaiaProjectGame game)
		{
			var player = game.CurrentPlayer;
			if (player?.State?.OwedMine == null)
			{
				return;
			}
			player.State.OwedMine = null;
			new LogEffect("gives up the mine") { PlayerId = player.Id, ActionId = ActionId }.ApplyTo(game);
		}
	}
}
