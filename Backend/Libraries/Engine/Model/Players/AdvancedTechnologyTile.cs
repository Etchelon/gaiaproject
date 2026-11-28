using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model.Players
{
	public class AdvancedTechnologyTile
	{
		public AdvancedTechnologyTileType Id { get; set; }
		public StandardTechnologyTileType CoveredTile { get; set; }
		public bool Used { get; set; }

		public bool HasAction => Id == AdvancedTechnologyTileType.ActionGain1Qic5Credits
								 || Id == AdvancedTechnologyTileType.ActionGain3Knowledge
								 || Id == AdvancedTechnologyTileType.ActionGain3Ores;

		public AdvancedTechnologyTile Clone()
		{
			return new AdvancedTechnologyTile
			{
				Id = Id,
				CoveredTile = CoveredTile,
				Used = Used
			};
		}
	}
}