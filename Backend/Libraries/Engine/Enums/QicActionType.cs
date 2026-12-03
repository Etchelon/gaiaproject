using System;
using System.ComponentModel;
using GaiaProject.Common.Reflection;
using GaiaProject.Engine.Logic;
using GaiaProject.Engine.Logic.Catalog;

namespace GaiaProject.Engine.Enums
{
	public enum QicActionType
	{
		[ComponentSet(ComponentSet.BaseOnly)]
		[ActionCost(4)]
		[Description("4 QIC -> Gain Technology Tile")]
		GainTechnologyTile,

		[ComponentSet(ComponentSet.BaseOnly)]
		[ActionCost(3)]
		[Description("3 QIC -> Rescore Federation Token")]
		RescoreFederationBonus,

		[ComponentSet(ComponentSet.BaseOnly)]
		[ActionCost(2)]
		[Description("2 QIC -> Points per Planet Types")]
		GainPointsPerPlanetTypes
	}

	public static partial class EnumFormatters
	{
		public static string ToDescription(this QicActionType o)
		{
			// An id posted for a space that does not exist has no attributes: the move is refused, and its text must not throw
			return Enum.IsDefined(o) ? o.GetAttributeOfType<DescriptionAttribute>()?.Description ?? o.ToString() : o.ToString();
		}
	}
}