using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model.Actions
{
	public class AmbasSwapPlanetaryInstituteAndMineAction : PlayerAction
	{
		public override ActionType Type => ActionType.AmbasSwapPlanetaryInstituteAndMine;
		public string HexId { get; set; }

		public override string ToString()
		{
			return "swaps the planetary institute with a mine";
		}
	}
}