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
		// The Lost Fleet's four new factions (LF p.13): all four are in play in every draw, picker and auction of a Lost Fleet
		// game since part 7d of slice 7, which finished the last of their abilities (the Tinkeroids' tinkering tiles).
		[ComponentSet(ComponentSet.LostFleet)]
		Darkanians = 15,
		[ComponentSet(ComponentSet.LostFleet)]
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