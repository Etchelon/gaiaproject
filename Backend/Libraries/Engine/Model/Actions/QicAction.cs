using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model.Actions
{
	public class QicAction : PlayerAction
	{
		public override ActionType Type => ActionType.Qic;
		public QicActionType ActionId { get; set; }

		public override string ToString()
		{
			return $"performs Qic action {ActionId.ToDescription()}";
		}
	}
}