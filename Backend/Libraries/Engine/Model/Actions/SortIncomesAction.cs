using System.Collections.Generic;
using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model.Actions
{
	public class SortIncomesAction : PlayerAction
	{
		public override ActionType Type => ActionType.SortIncomes;
		public List<int> SortedIncomes { get; set; }

		public override string ToString()
		{
			return $"sorts power and power token incomes";
		}
	}
}