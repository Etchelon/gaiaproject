using System.Collections.Generic;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Abstractions;
using GaiaProject.Engine.Logic.Entities.Effects;
using GaiaProject.Engine.Logic.Entities.Effects.Gains;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;

namespace GaiaProject.Engine.Logic.ActionHandlers.Rounds
{
	/// <summary>
	/// The Space Giants' special action (LF p.11): once a round, one "Build a Mine" with 2 free terraforming steps, a third
	/// paid in ore when needed. Shaped as the power action of 2 terraforming steps: a move of its own that leaves the mine owed,
	/// whose handler pays the steps left in ore, refuses asteroids and a Gaia planet, and clears the steps.
	/// </summary>
	public class SpaceGiantsBuildMineActionHandler : ActionHandlerBase<SpaceGiantsBuildMineAction>
	{
		protected override List<Effect> HandleImpl(GaiaProjectGame game, SpaceGiantsBuildMineAction action)
		{
			return new List<Effect>
			{
				new SpecialActionUsedEffect(null, SpecialActionType.RaceAction),
				new TempTerraformationStepsGain(NewFactions.SpaceGiantsFreeSteps),
				new PassTurnToPlayerEffect(Player.Id, ActionType.ColonizePlanet)
			};
		}

		/// <summary>
		/// Another faction is refused by GameManager through the action's RaceAction attribute; a second action of the turn,
		/// or this one while another action's move is owed, by its check of the turn. No check of the expansion: the Space
		/// Giants are only ever in a Lost Fleet game.
		/// </summary>
		protected override (bool isValid, string errorMessage) Validate(GaiaProjectGame game, SpaceGiantsBuildMineAction action)
		{
			// Out of their turn the Space Giants can be the active player for a decision, and GameManager leaves the move to this
			// handler
			if (!Player.Actions.IsCurrentPlayer)
			{
				return (false, "It is not your turn");
			}
			if (Player.Actions.HasUsedRaceAction)
			{
				return (false, "You have already used your special action in this round");
			}
			// The mine would be owed and could never be built: the player would be stuck
			if (!BuildingUtils.HasSpareBuildingsOfType(BuildingType.Mine, Player))
			{
				return (false, "You have no mines left to build");
			}
			return (true, null);
		}
	}
}
