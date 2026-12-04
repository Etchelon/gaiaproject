using System.ComponentModel;
using GaiaProject.Common.Reflection;
using GaiaProject.Engine.Logic.Catalog;

namespace GaiaProject.Engine.Enums
{
	public enum RoundBoosterType
	{
		[Description("+1 Ore +1 Knw")]
		GainOreGainKnowledge,

		[Description("+2 Tokens +1 Ore")]
		GainPowerTokensGainOre,

		[Description("+2 Credits +1 Qic")]
		GainCreditsGainQic,

		[Description("ACT: terraform; +2 Credits")]
		TerraformActionGainCredits,

		[Description("ACT: +3 Nav; +2 Power")]
		BoostRangeGainPower,

		[Description("Pass: 1VP x M; +1 Ore")]
		PassPointsPerMineGainOre,

		[Description("Pass: 2VP x TS; +1 Ore")]
		PassPointsPerTradingStationsGainOre,

		[Description("Pass: 3VP x RL; +1 Knw")]
		PassPointsPerResearchLabsGainKnowledge,

		[Description("Pass: 4VP x PI-AC; +4 Power")]
		PassPointsPerBigBuildingsGainPower,

		[Description("Pass: 1VP x Gaia; +4 Credits")]
		PassPointsPerGaiaPlanetsGainCredits,

		// The Lost Fleet's four boosters (LF p.14, Appendix III), stored by number: append only

		[Description("Pass: 3VP x Gaiaformer; +1 Ore")]
		[ComponentSet(ComponentSet.LostFleet)]
		PassPointsPerGaiaformerGainOre,

		[Description("Pass: 1VP x Planet type; +1 Ore")]
		[ComponentSet(ComponentSet.LostFleet)]
		PassPointsPerPlanetTypeGainOre,

		[Description("Pass: 2VP x Deep space sector; +3 Credits")]
		[ComponentSet(ComponentSet.LostFleet)]
		PassPointsPerDeepSpaceSectorGainCredits,

		[Description("ACT: Gaia project at once; +2 Power")]
		[ComponentSet(ComponentSet.LostFleet)]
		GaiaProjectActionGainPower,
	}

	public static partial class EnumFormatters
	{
		public static string ToDescription(this RoundBoosterType o)
		{
			return o.GetAttributeOfType<DescriptionAttribute>()?.Description ?? o.ToString();
		}
	}
}