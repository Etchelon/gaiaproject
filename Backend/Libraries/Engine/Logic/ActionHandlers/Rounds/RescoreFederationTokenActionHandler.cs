using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Abstractions;
using GaiaProject.Engine.Logic.Entities.Effects;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Decisions;

namespace GaiaProject.Engine.Logic.ActionHandlers.Rounds
{
	public class RescoreFederationTokenActionHandler : ActionHandlerBase<RescoreFederationTokenAction>
	{
		protected override List<Effect> HandleImpl(GaiaProjectGame game, RescoreFederationTokenAction action)
		{
			var effects = new List<Effect>
			{
				new RecordEventEffect(new MoveEvent { Kind = MoveEventKind.FederationTokenRescored, Token = action.Token }),
			};

			// LF p.13: a ship's token gives its mine or its tech tile again too
			var (again, decision) = FederationTokenUtils.Again(action.Token, Game);
			effects.AddRange(again);
			effects.Add(new PendingDecisionEffect(decision ?? new PerformConversionOrPassTurnDecision()));
			return effects;
		}

		protected override (bool isValid, string errorMessage) Validate(GaiaProjectGame game, RescoreFederationTokenAction action)
		{
			if (!HasToken(action.Token))
			{
				return (false, "You don't have the selected token and therefore you cannot rescore it");
			}
			return (true, null);
		}

		private bool HasToken(FederationTokenType token)
		{
			return Player.State.FederationTokens.Any(t => t.Type == token);
		}
	}
}