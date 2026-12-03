using System.ComponentModel;
using GaiaProject.Common.Reflection;
using GaiaProject.Engine.Logic.Catalog;

namespace GaiaProject.Engine.Enums
{
	public enum FederationTokenType
	{
		[Description("6VP, 2 Knowledge")]
		Knowledge,

		[Description("7VP, 6 Credits")]
		Credits,

		[Description("7VP, 2 Ores")]
		Ores,

		[Description("8VP, 2 Power Tokens")]
		PowerTokens,

		[Description("8VP, 1 QIC")]
		Qic,

		[Description("12VP")]
		Points,

		[Description("1 Ore, 1 Knowledge, 2 Credits")]
		Gleens = 42,

		[Description("8VP, 8 Credits")]
		[ComponentSet(ComponentSet.LostFleetShips)]
		ShipCredits = 43,

		[Description("4VP, 4 Knowledge")]
		[ComponentSet(ComponentSet.LostFleetShips)]
		ShipKnowledge = 44,

		[Description("4VP, 2 Ores, 1 QIC")]
		[ComponentSet(ComponentSet.LostFleetShips)]
		ShipOresQic = 45,

		[Description("7VP, 2 Power Tokens in area III")]
		[ComponentSet(ComponentSet.LostFleetShips)]
		ShipPowerTokens = 46,

		[Description("12VP")]
		[ComponentSet(ComponentSet.LostFleetShips)]
		ShipPoints = 47,

		[Description("1 Tech tile")]
		[ComponentSet(ComponentSet.LostFleetShips)]
		ShipTechnologyTile = 48,

		[Description("Mine at any range")]
		[ComponentSet(ComponentSet.LostFleetShips)]
		ShipMineAnyRange = 49,

		[Description("Mine, 3 free steps")]
		[ComponentSet(ComponentSet.LostFleetShips)]
		ShipMineWith3Steps = 50,
	}

	public static partial class EnumFormatters
	{
		public static string ToDescription(this FederationTokenType o)
		{
			return o.GetAttributeOfType<DescriptionAttribute>()?.Description ?? o.ToString();
		}
	}
}