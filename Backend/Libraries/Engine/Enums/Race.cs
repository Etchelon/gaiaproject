using System.ComponentModel;
using GaiaProject.Common.Reflection;
using GaiaProject.Engine.Logic.Catalog;

namespace GaiaProject.Engine.Enums
{
	public enum Race
	{
		None = 0,
		Terrans,
		Lantids,
		Taklons,
		Ambas,
		Gleens,
		Xenos,
		Ivits,
		HadschHallas,
		Bescods,
		Firaks,
		Geodens,
		BalTaks,
		Nevlas,
		Itars,
		// The Lost Fleet's four factions (LF p.13). A faction stays in the set LostFleetUnfinished, which no draw, picker or
		// auction offers, until the part of slice 7 that finishes its abilities moves it to the set LostFleet: the Darkanians
		// and the Space Giants in part 7b, the Moweyds in part 7c.
		[ComponentSet(ComponentSet.LostFleet)]
		Darkanians = 15,
		[ComponentSet(ComponentSet.LostFleetUnfinished)]
		Tinkeroids = 16,
		[ComponentSet(ComponentSet.LostFleet)]
		Moweyds = 17,
		[ComponentSet(ComponentSet.LostFleet)]
		SpaceGiants = 18,
	}

	public static partial class EnumFormatters
	{
		public static string ToDescription(this Race o)
		{
			return o.GetAttributeOfType<DescriptionAttribute>()?.Description ?? o.ToString();
		}
	}
}