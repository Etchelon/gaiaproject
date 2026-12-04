using System.ComponentModel;
using GaiaProject.Common.Reflection;
using GaiaProject.Engine.Logic.Catalog;

namespace GaiaProject.Engine.Enums
{
	public enum AdvancedTechnologyTileType
	{
		[Description("ACT: 1 Qic 5 Credits")]
		ActionGain1Qic5Credits,

		[Description("ACT: 3 Ores")]
		ActionGain3Ores,

		[Description("ACT: 3 Knw")]
		ActionGain3Knowledge,

		[Description("2VP x mine")]
		Immediate2PointsPerMine,

		[Description("4VP x Trading station")]
		Immediate4PointsPerTradingStation,

		[Description("5VP x Federation")]
		Immediate5PointsPerFederation,

		[Description("2VP x Sector")]
		Immediate2PointsPerSector,

		[Description("2VP x Gaia")]
		Immediate2PointsPerGaiaPlanet,

		[Description("1 Ore x Sector")]
		Immediate1OrePerSector,

		[Description("Pass: 3VP x Federation")]
		Pass3PointsPerFederation,

		[Description("Pass: 3VP x Research Lab")]
		Pass3PointsPerResearchLab,

		[Description("Pass: 1VP x Planet type")]
		Pass1PointsPerPlanetType,

		[Description("Research -> 2VP")]
		Passive2PointsPerResearchStep,

		[Description("Mine -> 3VP")]
		Passive3PointsPerMine,

		[Description("Trading Station -> 3VP")]
		Passive3PointsPerTradingStation,

		// The Lost Fleet's six advanced tech tiles (LF p.15; LF art Boards/TechTiles), stored by number: append only

		[ComponentSet(ComponentSet.LostFleet)]
		[Description("Pass: 2VP x Asteroids")]
		Pass2PointsPerAsteroid,

		[ComponentSet(ComponentSet.LostFleet)]
		[Description("6VP x PI-AC")]
		Immediate6PointsPerBigBuilding,

		[ComponentSet(ComponentSet.LostFleet)]
		[Description("4VP x Deep space sector")]
		Immediate4PointsPerDeepSpaceSector,

		[ComponentSet(ComponentSet.LostFleet)]
		[Description("Pass: 2VP x Deep space sector")]
		Pass2PointsPerDeepSpaceSector,

		[ComponentSet(ComponentSet.LostFleet)]
		[Description("Q.I.C. action -> 4VP")]
		Passive4PointsPerQicAction,

		[ComponentSet(ComponentSet.LostFleet)]
		[Description("Terraforming step -> 2VP")]
		Passive2PointsPerTerraformingStep,
	}

	public static partial class EnumFormatters
	{
		public static string ToDescription(this AdvancedTechnologyTileType o)
		{
			return o.GetAttributeOfType<DescriptionAttribute>()?.Description ?? o.ToString();
		}
	}
}