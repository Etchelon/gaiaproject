using System.Text.Json.Serialization;
using GaiaProject.Engine.Enums;
using GaiaProject.ViewModels.AvailableActions;

namespace GaiaProject.ViewModels.Decisions
{
	// Written with the members of its actual class, without a type discriminator
	[JsonDerivedType(typeof(AcceptOrDeclineLastStepDecisionViewModel))]
	[JsonDerivedType(typeof(ChargePowerDecisionViewModel))]
	[JsonDerivedType(typeof(ChooseTechnologyTileDecisionViewModel))]
	[JsonDerivedType(typeof(ChooseTinkeringTileDecisionViewModel))]
	[JsonDerivedType(typeof(FreeTechnologyStepDecisionViewModel))]
	[JsonDerivedType(typeof(ItarsBurnPowerForTechnologyTileDecisionViewModel))]
	[JsonDerivedType(typeof(PerformConversionOrPassTurnDecisionViewModel))]
	[JsonDerivedType(typeof(PlaceLostPlanetDecisionViewModel))]
	[JsonDerivedType(typeof(SelectFederationTokenToScoreDecisionViewModel))]
	[JsonDerivedType(typeof(SortIncomesDecisionViewModel))]
	[JsonDerivedType(typeof(TaklonsLeechDecisionViewModel))]
	[JsonDerivedType(typeof(TerransConvertPowerFromGaiaDecisionViewModel))]
	public abstract class PendingDecisionViewModel
	{
		public abstract PendingDecisionType Type { get; }
		public virtual string Description => "";
		public InteractionStateViewModel InteractionState { get; set; }
	}
}