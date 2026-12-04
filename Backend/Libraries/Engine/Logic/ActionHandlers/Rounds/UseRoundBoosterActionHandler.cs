using System;
using System.Collections.Generic;
using System.Linq;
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
	public class UseRoundBoosterActionHandler : ActionHandlerBase<UseRoundBoosterAction>
	{
		protected override List<Effect> HandleImpl(GaiaProjectGame game, UseRoundBoosterAction action)
		{
			var booster = Player.State.RoundBooster.Id;
			var effects = new List<Effect>
			{
				new SpecialActionUsedEffect((int)booster, SpecialActionType.RoundBooster)
			};

			Gain gain;
			var possibleActions = new List<ActionType>();
			switch (booster)
			{
				default:
					throw new Exception("Impossible.");
				case RoundBoosterType.BoostRangeGainPower:
					gain = new RangeBoostGain(3);
					possibleActions.AddRange(new[] { ActionType.ColonizePlanet, ActionType.StartGaiaProject });
					// LF p.9: the range also serves to explore a spaceship. Only on a board with ships, so that a base game's
					// stored moves stay as they were
					if (game.BoardState.LostFleet != null)
					{
						possibleActions.Add(ActionType.ExploreSpaceship);
					}
					break;
				case RoundBoosterType.TerraformActionGainCredits:
					gain = new TempTerraformationStepsGain(1);
					possibleActions.Add(ActionType.ColonizePlanet);
					break;
				case RoundBoosterType.GaiaProjectActionGainPower:
					// LF p.14: the T F Mars' Gaia project. The mark tells the Gaia project's handler to move no tokens and to turn
					// the planet at once; its range and its Q.I.C. are that handler's
					effects.Add(new ShipActionMarkEffect(ShipActionEffect.InstantGaiaProject));
					effects.Add(new PassTurnToPlayerEffect(Player.Id, ActionType.StartGaiaProject));
					return effects;
			}

			effects.Add(gain);
			effects.Add(new PassTurnToPlayerEffect(Player.Id, possibleActions));
			return effects;
		}

		protected override (bool isValid, string errorMessage) Validate(GaiaProjectGame game, UseRoundBoosterAction action)
		{
			if (!IsRoundBoosterAvailable())
			{
				return (false, "You have already used your round booster in this round");
			}
			// The author's call 2: the Gaia project it owes must be possible, or the booster is refused before it is used up
			if (Player.State.RoundBooster.Id == RoundBoosterType.GaiaProjectActionGainPower
				&& !GaiaformingUtils.CanStartInstantGaiaProject(game, Player))
			{
				return (false, "You cannot start a Gaia project now.");
			}
			return (true, null);
		}

		#region Validation

		private bool IsRoundBoosterAvailable()
		{
			return !Player.State.RoundBooster.Used;
		}

		#endregion
	}
}