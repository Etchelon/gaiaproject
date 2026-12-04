using System;
using System.Collections.Generic;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Abstractions;
using GaiaProject.Engine.Logic.Entities;
using GaiaProject.Engine.Logic.Entities.Effects;
using GaiaProject.Engine.Logic.Entities.Effects.Gains;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Decisions;

namespace GaiaProject.Engine.Logic.ActionHandlers.Rounds
{
	/// <summary>
	/// The action of the Tinkeroids' planetary institute (LF p.13): once a round, as the turn's action, the action of their
	/// current tinkering tile. A mine tile leaves a mine owed with its free terraforming steps, as the Space Giants' special
	/// action does; the other four give their power or resources and end the action. GameManager checks the race only for a
	/// RaceAction, never for a PlanetaryInstituteAction, so this handler refuses another faction, through
	/// TinkeringTiles.ActionRefusal like every other check.
	/// </summary>
	public class TinkeroidsUseTinkeringTileActionHandler : ActionHandlerBase<TinkeroidsUseTinkeringTileAction>
	{
		protected override List<Effect> HandleImpl(GaiaProjectGame game, TinkeroidsUseTinkeringTileAction action)
		{
			var tile = Player.State.CurrentTinkeringTile.Value;
			var effects = new List<Effect> { new SpecialActionUsedEffect(null, SpecialActionType.PlanetaryInstitute) };
			if (TinkeringTiles.FreeSteps(tile) is { } freeSteps)
			{
				effects.Add(new TempTerraformationStepsGain(freeSteps));
				effects.Add(new PassTurnToPlayerEffect(Player.Id, ActionType.ColonizePlanet));
				return effects;
			}
			effects.Add(tile switch
			{
				TinkeringTileType.ChargeFourPower => new PowerGain(4),
				TinkeringTileType.OneQic => new ResourcesGain(new Resources { Qic = 1 }, "Tinkering tile"),
				TinkeringTileType.ThreeKnowledge => new ResourcesGain(new Resources { Knowledge = 3 }, "Tinkering tile"),
				TinkeringTileType.TwoQic => new ResourcesGain(new Resources { Qic = 2 }, "Tinkering tile"),
				_ => throw new ArgumentOutOfRangeException(nameof(tile), tile, "Not a tinkering tile"),
			});
			effects.Add(new PendingDecisionEffect(new PerformConversionOrPassTurnDecision()));
			return effects;
		}

		protected override (bool isValid, string errorMessage) Validate(GaiaProjectGame game, TinkeroidsUseTinkeringTileAction action)
		{
			// Out of their turn the Tinkeroids can be the active player for a decision, and GameManager leaves the move to this
			// handler. Not in ActionRefusal: the views read it for every viewer, whose turn it mostly is not
			if (!Player.Actions.IsCurrentPlayer)
			{
				return (false, "It is not your turn");
			}
			var refusal = TinkeringTiles.ActionRefusal(Player);
			return refusal != null ? (false, refusal) : (true, null);
		}
	}
}
