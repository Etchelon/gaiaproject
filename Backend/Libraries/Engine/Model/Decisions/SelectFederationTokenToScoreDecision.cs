using System.Collections.Generic;
using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model.Decisions
{
	public class SelectFederationTokenToScoreDecision : PendingDecision
	{
		public override PendingDecisionType Type => PendingDecisionType.SelectFederationTokenToScore;
		public override string Description => "must select which Federation token to score";
		public List<FederationTokenType> AvailableTokens { get; set; }

		public SelectFederationTokenToScoreDecision() { }

		public SelectFederationTokenToScoreDecision(List<FederationTokenType> availableTokens)
		{
			AvailableTokens = availableTokens;
		}
	}
}