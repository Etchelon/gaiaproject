using System;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Model;

namespace GaiaProject.Engine.Logic.Entities.Effects
{
	public class FederationTokenTakenEffect : Effect
	{
		public FederationTokenType Token { get; }

		public FederationTokenTakenEffect(FederationTokenType token)
		{
			Token = token;
		}

		public override void ApplyTo(GaiaProjectGame game)
		{
			var pile = game.BoardState.Federations.Tokens.SingleOrDefault(p => p.Type == Token);
			if (pile != null)
			{
				pile.Remaining -= 1;
			}
			else
			{
				// LF p.10: a token the supply has no pile of is a spaceship's, which holds no other
				var ship = LostFleetRules.ShipWithFederationToken(game, Token)
					?? throw new InvalidOperationException($"Federation token {Token} lies neither in the supply nor on a spaceship.");
				ship.FederationToken = null;
			}
			game.RecordEvent(ActionId, new MoveEvent { Kind = MoveEventKind.FederationTokenTaken, PlayerId = PlayerId, Token = Token });
		}
	}
}