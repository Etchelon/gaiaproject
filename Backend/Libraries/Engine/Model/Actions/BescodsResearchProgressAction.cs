using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model.Actions
{
	public class BescodsResearchProgressAction : PlayerAction
	{
		public override ActionType Type => ActionType.BescodsResearchProgress;
		public override string ToString()
		{
			return "researches one of the least researched technologies";
		}
	}
}