using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model.Actions
{
	/// <summary>The special action of the Gleens' Exploration board (LF p.11): one mine, Gaia project or exploration with 2 more range.</summary>
	public class GleensBoostRangeAction : PlayerAction
	{
		public override ActionType Type => ActionType.GleensBoostRange;

		public override string ToString()
		{
			return "uses the special action of the Exploration board: 2 more range";
		}
	}
}
