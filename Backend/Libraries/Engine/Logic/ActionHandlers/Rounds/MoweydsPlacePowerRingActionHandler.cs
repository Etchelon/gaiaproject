using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Abstractions;
using GaiaProject.Engine.Logic.Entities.Effects;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Board;
using GaiaProject.Engine.Model.Decisions;

namespace GaiaProject.Engine.Logic.ActionHandlers.Rounds
{
	/// <summary>
	/// The action of the Moweyds' planetary institute (LF p.13): once a round, as the turn's action, a power ring on a planet
	/// of theirs without one, which raises the power value of their structure there by 2; 6 rings in all (LF p.2). GameManager
	/// checks the race only for a RaceAction, never for a PlanetaryInstituteAction, so this handler refuses another faction,
	/// through NewFactions.PowerRingRefusal like every other check. The ring charges no power to the neighbours and scores
	/// nothing (RB p.17 names only building and upgrading), and it owes no further move.
	/// </summary>
	public class MoweydsPlacePowerRingActionHandler : ActionHandlerBase<MoweydsPlacePowerRingAction>
	{
		private Hex _targetHex;

		protected override void InitializeImpl(GaiaProjectGame game, MoweydsPlacePowerRingAction action)
		{
			// An unknown hex leaves it null, for Validate to refuse: never an exception
			_targetHex = game.BoardState.Map.Hexes.SingleOrDefault(h => h.Id == action.HexId);
		}

		protected override List<Effect> HandleImpl(GaiaProjectGame game, MoweydsPlacePowerRingAction action)
		{
			var effects = new List<Effect> { new PowerRingPlacedEffect(_targetHex.Id) };
			// A federation already formed keeps its makeup and its recorded total rises with the structure, as for an upgrade
			var federation = Player.State.Federations.SingleOrDefault(fed => fed.HexIds.Contains(_targetHex.Id));
			if (federation != null)
			{
				effects.Add(new ChangePowerValueOfFederationEffect(federation.Id, Building.PowerRingValue));
			}
			effects.Add(new SpecialActionUsedEffect(null, SpecialActionType.PlanetaryInstitute));
			effects.Add(new PendingDecisionEffect(new PerformConversionOrPassTurnDecision()));
			return effects;
		}

		protected override (bool isValid, string errorMessage) Validate(GaiaProjectGame game, MoweydsPlacePowerRingAction action)
		{
			// Out of their turn the Moweyds can be the active player for a decision, and GameManager leaves the move to this
			// handler. Not in PowerRingRefusal: the views read it for every viewer, whose turn it mostly is not
			if (!Player.Actions.IsCurrentPlayer)
			{
				return (false, "It is not your turn");
			}
			var refusal = NewFactions.PowerRingRefusal(Player, _targetHex);
			return refusal != null ? (false, refusal) : (true, null);
		}
	}
}
