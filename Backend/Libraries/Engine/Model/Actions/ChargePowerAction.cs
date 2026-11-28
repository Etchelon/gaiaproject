using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model.Actions
{
	public class ChargePowerAction : PlayerAction
	{
		public override ActionType Type => ActionType.ChargePower;
		public bool Accepted { get; set; }

		public override string ToString()
		{
			return Accepted ? "charges power" : "declines to charge power";
		}
	}
}