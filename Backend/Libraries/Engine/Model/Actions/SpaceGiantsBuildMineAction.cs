using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model.Actions
{
	/// <summary>The special action of the Space Giants' Exploration board (LF p.11): a mine with 2 free terraforming steps.</summary>
	public class SpaceGiantsBuildMineAction : PlayerAction
	{
		public override ActionType Type => ActionType.SpaceGiantsBuildMine;

		public override string ToString()
		{
			return "uses the special action of the Exploration board: a mine with 2 free terraforming steps";
		}
	}
}
