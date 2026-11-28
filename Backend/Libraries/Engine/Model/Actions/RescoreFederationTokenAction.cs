using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model.Actions
{
	public class RescoreFederationTokenAction : PlayerAction
	{
		public override ActionType Type => ActionType.RescoreFederationToken;
		public FederationTokenType Token { get; set; }

		public override string ToString()
		{
			return $"rescores federation token {Token.ToDescription()}";
		}
	}
}