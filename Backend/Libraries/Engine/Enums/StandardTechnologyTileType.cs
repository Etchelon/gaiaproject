using System.ComponentModel;
using GaiaProject.Common.Reflection;
using GaiaProject.Engine.Logic.Catalog;

namespace GaiaProject.Engine.Enums
{
	public enum StandardTechnologyTileType
	{
		[Description("ACT: +4 Power")]
		ActionGain4Power,

		[Description("1 Ore 1 Qic")]
		Immediate1Ore1Qic,

		[Description("1 Knw x planet type")]
		Immediate1KnowledgePerPlanetType,

		[Description("7VP")]
		Immediate7Points,

		[Description("+1 Ore +1 Power")]
		Income1Ore1Power,

		[Description("+1 Credit +1 Knw")]
		Income1Knowledge1Coin,

		[Description("+4 Credits")]
		Income4Coins,

		[Description("PI-AC: 4 Power")]
		PassiveBigBuildingsWorth4Power,

		[Description("Gaia -> 3VP")]
		Passive3PointsPerGaiaPlanet,

		[Description("1 Ore 3 Knw")]
		[ComponentSet(ComponentSet.LostFleetShips)]
		Immediate1Ore3Knowledge,

		[Description("Mine, 2 free steps")]
		[ComponentSet(ComponentSet.LostFleetShips)]
		ImmediateMineWith2Steps,

		[Description("+1 Range")]
		[ComponentSet(ComponentSet.LostFleetShips)]
		PassiveRange1,
	}

	public static partial class EnumFormatters
	{
		public static string ToDescription(this StandardTechnologyTileType o)
		{
			return o.GetAttributeOfType<DescriptionAttribute>()?.Description ?? o.ToString();
		}
	}
}