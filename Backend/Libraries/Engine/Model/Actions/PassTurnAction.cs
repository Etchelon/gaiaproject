using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model.Actions
{
	public class PassTurnAction : PlayerAction
	{
		public override ActionType Type => ActionType.PassTurn;

		public override string ToString()
		{
			return $"ends its turn";
		}
	}
}