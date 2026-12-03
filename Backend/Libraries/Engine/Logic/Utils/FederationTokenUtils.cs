using System;
using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Entities.Effects;
using GaiaProject.Engine.Logic.Entities.Effects.Gains;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Decisions;
using GaiaProject.Engine.Model.Players;

namespace GaiaProject.Engine.Logic.Utils
{
	public static class FederationTokenUtils
	{
		/// <summary>
		/// Scores one of the player's own federation tokens again, as the base Q.I.C. action and the Twilight's action do
		/// (RB p.23, LF p.13): with one token, or tokens of a single type, what scoring it again gives (Again); otherwise no
		/// effect and the choice of the token to score. The player must own a token. No move event: the base action never
		/// recorded one.
		/// </summary>
		internal static (List<Effect> effects, PendingDecision decision) RescoreOwnToken(PlayerInGame player, GaiaProjectGame game)
		{
			var tokens = player.State.FederationTokens;
			if (tokens.Count == 1 || tokens.DistinctBy(t => t.Type).Count() == 1)
			{
				return Again(tokens.First().Type, game);
			}
			return (new List<Effect>(), new SelectFederationTokenToScoreDecision(tokens.Select(f => f.Type).Distinct().ToList()));
		}

		/// <summary>
		/// What scoring a token again gives (LF p.13: "all other immediate effects" too): its gains, the mark of the mine it
		/// gives, and the decision it calls for (the choice of a tech tile), null without one.
		/// </summary>
		internal static (List<Effect> effects, PendingDecision decision) Again(FederationTokenType token, GaiaProjectGame game)
		{
			var effects = GetFederationTokenGain(token, game, true).Gains.Cast<Effect>().ToList();
			var (beyond, decision) = BeyondItsGains(token);
			effects.AddRange(beyond);
			return (effects, decision);
		}

		/// <summary>
		/// What a token gives besides its gains, each time it is taken or scored again (LF p.15): the mark of the "Build a Mine"
		/// action of ShipMineAnyRange and ShipMineWith3Steps, which GrantedMines makes due once the action is otherwise over,
		/// and the choice of a tech tile of ShipTechnologyTile; null when the token calls for no decision.
		/// </summary>
		internal static (List<Effect> effects, PendingDecision decision) BeyondItsGains(FederationTokenType token)
		{
			return token switch
			{
				FederationTokenType.ShipMineAnyRange => (new List<Effect> { new OwedMineEffect(GrantedMine.AnyRange) }, null),
				FederationTokenType.ShipMineWith3Steps => (new List<Effect> { new OwedMineEffect(GrantedMine.ThreeFreeSteps) }, null),
				FederationTokenType.ShipTechnologyTile => (new List<Effect>(), new ChooseTechnologyTileDecision()),
				_ => (new List<Effect>(), null),
			};
		}

		internal static FederationTokenGain GetFederationTokenGain(FederationTokenType token, GaiaProjectGame game, bool fromQicAction = false)
		{
			var ret = new FederationTokenGain(token);
			ret.Add(GetFederationBonuses(token).ToArray());
			if (fromQicAction)
			{
				return ret;
			}

			var roundNo = game.Rounds.CurrentRound;
			var currentRoundTile = game.BoardState.ScoringBoard.ScoringTiles.First(st => st.RoundNumber == roundNo);
			var roundGivesBonusPoints = currentRoundTile.Id == RoundScoringTileType.PointsPerFederation5;
			if (roundGivesBonusPoints)
			{
				ret.Add(new PointsGain(5, "Scoring Tile"));
			}
			return ret;
		}

		private static List<Gain> GetFederationBonuses(FederationTokenType federationId)
		{
			var gains = new List<Gain>();
			switch (federationId)
			{
				default:
					throw new Exception($"Federation type {federationId} not handled.");
				case FederationTokenType.Credits:
					gains.Add(new ResourcesGain(new Entities.Resources { Credits = 6 }));
					gains.Add(new PointsGain(7, $"federation {federationId}"));
					break;
				case FederationTokenType.Ores:
					gains.Add(new ResourcesGain(new Entities.Resources { Ores = 2 }));
					gains.Add(new PointsGain(7, $"federation {federationId}"));
					break;
				case FederationTokenType.Knowledge:
					gains.Add(new ResourcesGain(new Entities.Resources { Knowledge = 2 }));
					gains.Add(new PointsGain(6, $"federation {federationId}"));
					break;
				case FederationTokenType.Qic:
					gains.Add(new ResourcesGain(new Entities.Resources { Qic = 1 }));
					gains.Add(new PointsGain(8, $"federation {federationId}"));
					break;
				case FederationTokenType.PowerTokens:
					gains.Add(new ResourcesGain(new Entities.Resources { PowerTokens = 2 }));
					gains.Add(new PointsGain(8, $"federation {federationId}"));
					break;
				case FederationTokenType.Points:
					gains.Add(new PointsGain(12, $"federation {federationId}"));
					break;
				case FederationTokenType.Gleens:
					gains.Add(new ResourcesGain(new Entities.Resources { Credits = 2, Ores = 1, Knowledge = 1 }));
					break;
				// The Lost Fleet's tokens (LF p.15; LF art Boards/Federations); the last three give no VP nor resources, only
				// what BeyondItsGains states
				case FederationTokenType.ShipCredits:
					gains.Add(new ResourcesGain(new Entities.Resources { Credits = 8 }));
					gains.Add(new PointsGain(8, $"federation {federationId}"));
					break;
				case FederationTokenType.ShipKnowledge:
					gains.Add(new ResourcesGain(new Entities.Resources { Knowledge = 4 }));
					gains.Add(new PointsGain(4, $"federation {federationId}"));
					break;
				case FederationTokenType.ShipOresQic:
					gains.Add(new ResourcesGain(new Entities.Resources { Ores = 2, Qic = 1 }));
					gains.Add(new PointsGain(4, $"federation {federationId}"));
					break;
				case FederationTokenType.ShipPowerTokens:
					gains.Add(new AreaThreePowerTokensGain(2));
					gains.Add(new PointsGain(7, $"federation {federationId}"));
					break;
				case FederationTokenType.ShipPoints:
					gains.Add(new PointsGain(12, $"federation {federationId}"));
					break;
				case FederationTokenType.ShipTechnologyTile:
				case FederationTokenType.ShipMineAnyRange:
				case FederationTokenType.ShipMineWith3Steps:
					break;
			}
			return gains;
		}

		internal static PlayerState SpendFederationToken(PlayerInGame player)
		{
			var federationToTurn = player.State.FederationTokens.FirstOrDefault(fed => !fed.UsedForTechOrAdvancedTile);
			if (federationToTurn == null)
			{
				throw new Exception("User has no federations tokens to spend!");
			}
			federationToTurn.UsedForTechOrAdvancedTile = true;
			return player.State;
		}

		public static (bool can, int excessPower) CanIvitsTakeMoreTokens(PlayerInGame player, Federation ivitsFederation)
		{
			const int powerRequiredForFederation = 7;
			var excessPowerValueOfFederation = ivitsFederation.TotalPowerValue % powerRequiredForFederation;
			var federationSize = (int)Math.Floor(ivitsFederation.TotalPowerValue / (double)powerRequiredForFederation);
			// Tokens are not linked to the federation they came from: the one from the top of the Terraforming track is taken out of the count below
			var currentTokensClaimed = player.State.FederationTokens.Count;
			if (player.State.ResearchAdvancements.Single(adv => adv.Track == ResearchTrackType.Terraformation)
				.Steps == ResearchUtils.MaxSteps)
			{
				currentTokensClaimed -= 1;
			}
			return (currentTokensClaimed < federationSize, excessPowerValueOfFederation);
		}
	}
}