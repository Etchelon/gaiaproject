using System.Collections.Generic;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Abstractions;
using GaiaProject.Engine.Logic.Entities.Effects;
using GaiaProject.Engine.Logic.Entities.Effects.Gains;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;

namespace GaiaProject.Engine.Logic.ActionHandlers.Rounds
{
	/// <summary>
	/// The Gleens' special action (LF p.11): once a round, one "Build a Mine", "Start a Gaia Project" or "Explore a Lost Fleet
	/// Spaceship" with 2 more range. Shaped as the range booster's action (RB p.23): a move of its own that leaves one of the
	/// three owed, whose handler measures the range and clears the bonus.
	/// </summary>
	public class GleensBoostRangeActionHandler : ActionHandlerBase<GleensBoostRangeAction>
	{
		protected override List<Effect> HandleImpl(GaiaProjectGame game, GleensBoostRangeAction action)
		{
			var possibleActions = new List<ActionType> { ActionType.ColonizePlanet, ActionType.StartGaiaProject };
			if (game.BoardState.LostFleet != null)
			{
				possibleActions.Add(ActionType.ExploreSpaceship);
			}
			return new List<Effect>
			{
				new SpecialActionUsedEffect(null, SpecialActionType.RaceAction),
				new RangeBoostGain(BaseFactionChanges.GleensRangeBonus),
				new PassTurnToPlayerEffect(Player.Id, possibleActions)
			};
		}

		/// <summary>
		/// Another faction is refused by GameManager through the action's RaceAction attribute; a second action of the turn,
		/// or this one while another action's move is owed, by its check of the turn.
		/// </summary>
		protected override (bool isValid, string errorMessage) Validate(GaiaProjectGame game, GleensBoostRangeAction action)
		{
			if (!BaseFactionChanges.HoldIn(game))
			{
				return (false, "The Gleens' special action is on their Exploration board: this game is played without The Lost Fleet.");
			}
			if (Player.Actions.HasUsedRaceAction)
			{
				return (false, "You have already used your special action in this round");
			}
			return (true, null);
		}
	}
}
