using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model.Actions
{
	public class TerransDecideIncomeAction : PlayerAction
	{
		public override ActionType Type => ActionType.TerransDecideIncome;
		public int Credits { get; set; }
		public int Ores { get; set; }
		public int Knowledge { get; set; }
		public int Qic { get; set; }

		public override string ToString()
		{
			return $"converts power from Gaia area";
		}
	}
}