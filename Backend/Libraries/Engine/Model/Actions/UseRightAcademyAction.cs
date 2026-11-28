using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model.Actions
{
	public class UseRightAcademyAction : PlayerAction
	{
		public override ActionType Type => ActionType.UseRightAcademy;

		public override string ToString()
		{
			return $"activates the Academy";
		}
	}
}