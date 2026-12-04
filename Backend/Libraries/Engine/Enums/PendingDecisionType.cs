using System.ComponentModel;
using GaiaProject.Common.Reflection;

namespace GaiaProject.Engine.Enums
{
	public enum PendingDecisionType
	{
		ChargePower,
		PlaceLostPlanet,
		TerransDecideIncome,
		ItarsBurnPowerForTechnologyTile,
		PerformConversionOrPassTurn,
		SortIncomes,
		FreeTechnologyStep,
		ChooseTechnologyTile,
		SelectFederationTokenToScore,
		TaklonsLeech,
		AcceptOrDeclineLastStep,
		ChooseTinkeringTile
	}

	public static partial class EnumFormatters
	{
		public static string ToDescription(this PendingDecisionType o)
		{
			return o.GetAttributeOfType<DescriptionAttribute>()?.Description ?? o.ToString();
		}
	}
}