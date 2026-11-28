using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model.Actions
{
	public class SelectStartingRoundBoosterAction : PlayerAction
	{
		public override ActionType Type => ActionType.SelectStartingRoundBooster;
		public RoundBoosterType Booster { get; set; }

		public override string ToString()
		{
			return $"will start the game with round booster {Booster.ToDescription()}";
		}
	}
}