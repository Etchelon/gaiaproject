using System.ComponentModel;
using GaiaProject.Common.Reflection;
using GaiaProject.Engine.Logic.Catalog;

namespace GaiaProject.Engine.Enums
{
	/// <summary>The 13 Artifact tokens of the Twilight (LF p.2, p.15; LF art Boards/Artifacts). Stored by number: append only.</summary>
	public enum ArtifactType
	{
		[Description("+1 Knw +1 Ore")]
		[ComponentSet(ComponentSet.LostFleetShips)]
		Income1Knowledge1Ore,

		[Description("3 Credits 3 Ores")]
		[ComponentSet(ComponentSet.LostFleetShips)]
		Immediate3Credits3Ores,

		[Description("3 Knw 1 Qic")]
		[ComponentSet(ComponentSet.LostFleetShips)]
		Immediate3Knowledge1Qic,

		[Description("5 Credits 2 Ores")]
		[ComponentSet(ComponentSet.LostFleetShips)]
		Immediate5Credits2Ores,

		[Description("7VP, a mine on asteroids")]
		[ComponentSet(ComponentSet.LostFleetShips)]
		AsteroidMine,

		[Description("3VP x Deep space sector")]
		[ComponentSet(ComponentSet.LostFleetShips)]
		Immediate3PointsPerDeepSpaceSector,

		[Description("Rescore Federation Token")]
		[ComponentSet(ComponentSet.LostFleetShips)]
		RescoreFederationToken,

		[Description("3VP x Gaiaformation level")]
		[ComponentSet(ComponentSet.LostFleetShips)]
		Immediate3PointsPerGaiaformationLevel,

		[Description("3VP + 1VP x Planet type")]
		[ComponentSet(ComponentSet.LostFleetShips)]
		Immediate3PointsPlus1PerPlanetType,

		[Description("7VP, a mine on a protoplanet")]
		[ComponentSet(ComponentSet.LostFleetShips)]
		ProtoplanetMine,

		[Description("+2 Tokens in area III")]
		[ComponentSet(ComponentSet.LostFleetShips)]
		IncomePowerTokensInAreaThree,

		[Description("3VP x Science level")]
		[ComponentSet(ComponentSet.LostFleetShips)]
		Immediate3PointsPerScienceLevel,

		[Description("3VP x Area at level 3+")]
		[ComponentSet(ComponentSet.LostFleetShips)]
		Immediate3PointsPerAreaAtLevel3,
	}

	public static partial class EnumFormatters
	{
		public static string ToDescription(this ArtifactType o)
		{
			return o.GetAttributeOfType<DescriptionAttribute>()?.Description ?? o.ToString();
		}
	}
}
