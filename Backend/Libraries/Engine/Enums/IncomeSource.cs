using System.ComponentModel;
using GaiaProject.Common.Reflection;

namespace GaiaProject.Engine.Enums
{
	public enum IncomeSource
	{
		Base,
		Buildings,
		EconomyTrack,
		ScienceTrack,
		RoundBooster,
		StandardTechnologyTile,
		/// <summary>The artifacts of the Twilight with an income (LF p.15; LF art Boards/Artifacts/1k1o.webp, pwt.webp).</summary>
		Artifact,
	}

	public static partial class EnumFormatters
	{
		public static string ToDescription(this IncomeSource o)
		{
			return o.GetAttributeOfType<DescriptionAttribute>()?.Description ?? o.ToString();
		}
	}
}