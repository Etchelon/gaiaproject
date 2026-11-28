using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model.Players
{
	public class StandardTechnologyTile
	{
		public StandardTechnologyTileType Id { get; set; }
		public bool CoveredByAdvancedTile { get; set; }
		public bool Used { get; set; }

		public bool HasAction => Id == StandardTechnologyTileType.ActionGain4Power;

		public StandardTechnologyTile Clone()
		{
			return new StandardTechnologyTile
			{
				Id = Id,
				CoveredByAdvancedTile = CoveredByAdvancedTile,
				Used = Used
			};
		}
	}
}