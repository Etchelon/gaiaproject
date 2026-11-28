using System.Text.Json.Serialization;
using GaiaProject.Common.Reflection;
using GaiaProject.Engine.Enums;
using MongoDB.Bson.Serialization.Attributes;

namespace GaiaProject.Engine.Model.Actions
{
	/// <summary>
	/// Base class for all actions performed by users.
	/// At its minimum, contains an incremental id which counts the actions taken,
	/// and an action name which is hard coded into all the available actions.
	/// </summary>
	[BsonNoId]
	[BsonKnownTypes(
		// Setup CurrentPhase
		typeof(AdjustSectorsAction),
		typeof(BidForRaceAction),
		typeof(PlaceInitialStructureAction),
		typeof(SelectRaceAction),
		typeof(SelectStartingRoundBoosterAction),
		// Rounds CurrentPhase
		typeof(AmbasSwapPlanetaryInstituteAndMineAction),
		typeof(BescodsResearchProgressAction),
		typeof(ChargePowerAction),
		typeof(ChooseTechnologyTileAction),
		typeof(ColonizePlanetAction),
		typeof(ConversionsAction),
		typeof(FiraksDowngradeResearchLabAction),
		typeof(FormFederationAction),
		typeof(ItarsBurnPowerForTechnologyTileAction),
		typeof(IvitsPlaceSpaceStationAction),
		typeof(PassAction),
		typeof(PassTurnAction),
		typeof(PlaceLostPlanetAction),
		typeof(PowerAction),
		typeof(QicAction),
		typeof(RescoreFederationTokenAction),
		typeof(ResearchTechnologyAction),
		typeof(SortIncomesAction),
		typeof(StartGaiaProjectAction),
		typeof(TaklonsLeechAction),
		typeof(TerransDecideIncomeAction),
		typeof(UpgradeExistingStructureAction),
		typeof(UseRightAcademyAction),
		typeof(UseRoundBoosterAction),
		typeof(UseTechnologyTileAction),
		typeof(AcceptOrDeclineLastStepAction)
	)]
	[JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
	[JsonDerivedType(typeof(AdjustSectorsAction), nameof(AdjustSectorsAction))]
	[JsonDerivedType(typeof(BidForRaceAction), nameof(BidForRaceAction))]
	[JsonDerivedType(typeof(PlaceInitialStructureAction), nameof(PlaceInitialStructureAction))]
	[JsonDerivedType(typeof(SelectRaceAction), nameof(SelectRaceAction))]
	[JsonDerivedType(typeof(SelectStartingRoundBoosterAction), nameof(SelectStartingRoundBoosterAction))]
	[JsonDerivedType(typeof(AmbasSwapPlanetaryInstituteAndMineAction), nameof(AmbasSwapPlanetaryInstituteAndMineAction))]
	[JsonDerivedType(typeof(BescodsResearchProgressAction), nameof(BescodsResearchProgressAction))]
	[JsonDerivedType(typeof(ChargePowerAction), nameof(ChargePowerAction))]
	[JsonDerivedType(typeof(ChooseTechnologyTileAction), nameof(ChooseTechnologyTileAction))]
	[JsonDerivedType(typeof(ColonizePlanetAction), nameof(ColonizePlanetAction))]
	[JsonDerivedType(typeof(ConversionsAction), nameof(ConversionsAction))]
	[JsonDerivedType(typeof(FiraksDowngradeResearchLabAction), nameof(FiraksDowngradeResearchLabAction))]
	[JsonDerivedType(typeof(FormFederationAction), nameof(FormFederationAction))]
	[JsonDerivedType(typeof(ItarsBurnPowerForTechnologyTileAction), nameof(ItarsBurnPowerForTechnologyTileAction))]
	[JsonDerivedType(typeof(IvitsPlaceSpaceStationAction), nameof(IvitsPlaceSpaceStationAction))]
	[JsonDerivedType(typeof(PassAction), nameof(PassAction))]
	[JsonDerivedType(typeof(PassTurnAction), nameof(PassTurnAction))]
	[JsonDerivedType(typeof(PlaceLostPlanetAction), nameof(PlaceLostPlanetAction))]
	[JsonDerivedType(typeof(PowerAction), nameof(PowerAction))]
	[JsonDerivedType(typeof(QicAction), nameof(QicAction))]
	[JsonDerivedType(typeof(RescoreFederationTokenAction), nameof(RescoreFederationTokenAction))]
	[JsonDerivedType(typeof(ResearchTechnologyAction), nameof(ResearchTechnologyAction))]
	[JsonDerivedType(typeof(SortIncomesAction), nameof(SortIncomesAction))]
	[JsonDerivedType(typeof(StartGaiaProjectAction), nameof(StartGaiaProjectAction))]
	[JsonDerivedType(typeof(TaklonsLeechAction), nameof(TaklonsLeechAction))]
	[JsonDerivedType(typeof(TerransDecideIncomeAction), nameof(TerransDecideIncomeAction))]
	[JsonDerivedType(typeof(UpgradeExistingStructureAction), nameof(UpgradeExistingStructureAction))]
	[JsonDerivedType(typeof(UseRightAcademyAction), nameof(UseRightAcademyAction))]
	[JsonDerivedType(typeof(UseRoundBoosterAction), nameof(UseRoundBoosterAction))]
	[JsonDerivedType(typeof(UseTechnologyTileAction), nameof(UseTechnologyTileAction))]
	[JsonDerivedType(typeof(AcceptOrDeclineLastStepAction), nameof(AcceptOrDeclineLastStepAction))]
	public abstract class PlayerAction
	{
		/// <summary>
		/// Id of the action. It's an incremental number
		/// </summary>
		public int Id { get; set; }
		/// <summary>
		/// Type of action
		/// </summary>
		public abstract ActionType Type { get; }
		/// <summary>
		/// Id of the player performing the action
		/// </summary>
		public string PlayerId { get; set; }
		/// <summary>
		/// Username of the player performing the action
		/// </summary>
		public string PlayerUsername { get; set; }
		/// <summary>
		/// Link to another action that caused this one
		/// </summary>
		[BsonIgnoreIfNull]
		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public int? SpawnedFromActionId { get; set; }

		public override string ToString()
		{
			return $"performs action {Type.ToDescription()}";
		}

		public virtual PlayerAction Clone()
		{
			return ReflectionUtils.Clone(this);
		}
	}
}