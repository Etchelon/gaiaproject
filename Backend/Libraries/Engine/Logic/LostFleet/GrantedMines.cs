using System.Collections.Generic;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Decisions;

namespace GaiaProject.Engine.Logic.LostFleet
{
	public static class GrantedMines
	{
		/// <summary>2, 3 and 0.</summary>
		public static int FreeSteps(GrantedMine mine)
		{
			return mine switch
			{
				GrantedMine.TwoFreeSteps => 2,
				GrantedMine.ThreeFreeSteps => 3,
				_ => 0,
			};
		}

		/// <summary>The player's next mine is the one they were given: they are owed one and it is the move they are left with.</summary>
		public static bool IsDue(PlayerInGame player)
		{
			// Ending the turn is among the moves only when BecomeDue made them: a mine an action calls for (a terraforming
			// power action slipped in through the turn check's gap, say) is not the given one. "PassTurn among the forced moves"
			// is read as "a given mine is due", here and in GameManager.CheckTheTurnAllowsTheAction: a later forced move list
			// that includes PassTurn must revisit both
			var moves = player.Actions?.PossibleActions;
			return player.State?.OwedMine != null
				&& moves != null
				&& moves.Contains(ActionType.ColonizePlanet)
				&& moves.Contains(ActionType.PassTurn);
		}

		/// <summary>
		/// Makes the mine a player is owed the move they are left with, once their action is otherwise over: when the player
		/// has an OwedMine and their pending decision is the end of the turn (PerformConversionOrPassTurnDecision), they get the
		/// mine's free terraforming steps and must build the mine or end the turn (ColonizePlanet, PassTurn). Else nothing:
		/// a player without an OwedMine, and a player whose OwedMine is set while any other decision is pending (the research
		/// step, the last step to accept, the Lost Planet, a tech tile to choose) or no decision at all, are left as they are.
		/// </summary>
		public static void BecomeDue(GaiaProjectGame game, string playerId)
		{
			var player = game.GetPlayer(playerId);
			var mine = player?.State?.OwedMine;
			if (mine == null || player.Actions?.PendingDecision is not PerformConversionOrPassTurnDecision)
			{
				return;
			}
			// The steps are given only now: the moves in between (the Lost Planet) clear the temporary effects. A mine without
			// free steps gets none, so that the rule on mines after free terraforming steps does not apply to it
			var steps = FreeSteps(mine.Value);
			player.State.TempTerraformationSteps = steps > 0 ? steps : null;
			// Free actions stay allowed, as for the mine of a terraforming action
			player.Actions.MustTakeAction(new List<ActionType> { ActionType.ColonizePlanet, ActionType.PassTurn }, true);
		}
	}
}
