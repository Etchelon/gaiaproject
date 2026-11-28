using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model.Actions
{
	public class PowerAction : PlayerAction
	{
		public override ActionType Type => ActionType.Power;
		public PowerActionType ActionId { get; set; }

		public override string ToString()
		{
			return $"performs Power action {ActionId.ToDescription()}";
		}
	}
}