using System.ComponentModel;
using GaiaProject.Common.Reflection;

namespace GaiaProject.Engine.Enums
{
	public enum IncomeType
	{
		Resources,
		Power,
		PowerToken,
		/// <summary>Victory points of each income phase: the VP side of the adjusted Economy tile (LF p.6).</summary>
		Points,
		/// <summary>New power tokens placed in area III in each income phase: the artifact of LF p.15.</summary>
		AreaThreePowerToken
	}

	public static partial class EnumFormatters
	{
		public static string ToDescription(this IncomeType o)
		{
			return o.GetAttributeOfType<DescriptionAttribute>()?.Description ?? o.ToString();
		}
	}
}