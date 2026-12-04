using System.ComponentModel;
using GaiaProject.Common.Reflection;
using GaiaProject.Engine.Logic.Catalog;

namespace GaiaProject.Engine.Enums
{
	public enum FinalScoringTileType
	{
		[Description("Number of buildings that are part of a federations")]
		BuildingsInAFederation,

		[Description("Number of buildings on the map")]
		BuildingsOnTheMap,

		[Description("Number of different planet types")]
		KnownPlanetTypes,

		[Description("Number of colonized Gaia planets")]
		GaiaPlanets,

		[Description("Number of sectors with at least 1 colonized planet")]
		Sectors,

		[Description("Number of satellites used to form federations")]
		Satellites,

		// The Lost Fleet's three final scoring tiles (LF p.15), stored by number: append only

		[ComponentSet(ComponentSet.LostFleet)]
		[Description("Number of colonized asteroids")]
		Asteroids,

		[ComponentSet(ComponentSet.LostFleet)]
		[Description("Number of deep space sectors with at least 1 colonized planet")]
		DeepSpaceSectors,

		[ComponentSet(ComponentSet.LostFleet)]
		[Description("Longest distance between the planetary institute and an academy")]
		InstituteToAcademyDistance,
	}

	public static partial class EnumFormatters
	{
		public static string ToDescription(this FinalScoringTileType o)
		{
			return o.GetAttributeOfType<DescriptionAttribute>()?.Description ?? o.ToString();
		}
	}
}