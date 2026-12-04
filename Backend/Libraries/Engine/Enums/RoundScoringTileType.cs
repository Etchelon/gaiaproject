using System.ComponentModel;
using GaiaProject.Common.Reflection;
using GaiaProject.Engine.Logic.Catalog;

namespace GaiaProject.Engine.Enums
{
	public enum RoundScoringTileType
	{
		PointsPerTerraformingStep2,
		PointsPerResearchStep2,
		PointsPerMine2,
		PointsPerTradingStation3,
		PointsPerTradingStation4,
		PointsPerGaiaPlanet3,
		PointsPerGaiaPlanet4,
		PointsPerBigBuilding5,
		PointsPerBigBuilding5Bis,
		PointsPerFederation5,

		// The Lost Fleet's three round scoring tiles (LF p.14, Appendix IV), stored by number: append only

		[ComponentSet(ComponentSet.LostFleet)]
		PointsPerResearchLab4,

		[ComponentSet(ComponentSet.LostFleet)]
		PointsPerNewSector3,

		[ComponentSet(ComponentSet.LostFleet)]
		PointsPerNewPlanetType3,
	}

	public static partial class EnumFormatters
	{
		public static string ToDescription(this RoundScoringTileType o)
		{
			return o.GetAttributeOfType<DescriptionAttribute>()?.Description ?? o.ToString();
		}
	}
}
