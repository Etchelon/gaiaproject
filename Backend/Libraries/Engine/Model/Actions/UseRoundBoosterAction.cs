using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model.Actions
{
	public class UseRoundBoosterAction : PlayerAction
	{
		public override ActionType Type => ActionType.UseRoundBooster;

		public override string ToString()
		{
			return $"activates the round booster";
		}
	}
}