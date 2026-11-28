using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model.Decisions
{
	public class TerransDecideIncomeDecision : PendingDecision
	{
		public override PendingDecisionType Type => PendingDecisionType.TerransDecideIncome;
		public int Power { get; set; }
		public override string Description => $"must decide how to convert power returning from Gaia Area";

		public TerransDecideIncomeDecision() { }

		public TerransDecideIncomeDecision(int power)
		{
			Power = power;
		}
	}
}