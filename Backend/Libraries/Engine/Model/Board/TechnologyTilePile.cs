using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model.Board
{
	public class TechnologyTilePile
	{
		public StandardTechnologyTileType Type { get; set; }
		public int Total { get; set; }
		public int Remaining { get; set; }
	}
}
