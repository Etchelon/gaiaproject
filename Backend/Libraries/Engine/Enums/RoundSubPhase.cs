using System.ComponentModel;
using GaiaProject.Common.Reflection;

namespace GaiaProject.Engine.Enums
{
	public enum RoundSubPhase
	{
		Income,
		IncomeDecisions,
		Gaia,
		GaiaDecisions,
		Actions,
		// The Tinkeroids' choice of the round's tinkering tile (LF p.13), after Income and the Gaia phase. Engine-only: the
		// website has no mirror
		TinkeringTileChoice,
	}

	public static partial class EnumFormatters
	{
		public static string ToDescription(this RoundSubPhase o)
		{
			return o.GetAttributeOfType<DescriptionAttribute>()?.Description ?? o.ToString();
		}
	}
}