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
		// The Lost Fleet's four factions (LF p.13). They stay in the set LostFleetUnfinished, which no draw, picker or
		// auction offers, until their abilities exist and the faction moves to the set LostFleet.
		[ComponentSet(ComponentSet.LostFleetUnfinished)]
		Darkanians = 15,
		[ComponentSet(ComponentSet.LostFleetUnfinished)]
		Tinkeroids = 16,
		[ComponentSet(ComponentSet.LostFleetUnfinished)]
		Moweyds = 17,
		[ComponentSet(ComponentSet.LostFleetUnfinished)]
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