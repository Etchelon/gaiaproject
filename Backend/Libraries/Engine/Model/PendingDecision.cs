using System.Text.Json.Serialization;
using GaiaProject.Common.Reflection;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Decisions;
using MongoDB.Bson.Serialization.Attributes;

namespace GaiaProject.Engine.Model
{
	[BsonNoId]
	[BsonDiscriminator(RootClass = true)]
	[BsonKnownTypes(
		// Rounds CurrentPhase
		typeof(ChargePowerDecision),
		typeof(ChooseTechnologyTileDecision),
		typeof(FreeTechnologyStepDecision),
		typeof(ItarsBurnPowerForTechnologyTileDecision),
		typeof(PlaceLostPlanetDecision),
		typeof(PerformConversionOrPassTurnDecision),
		typeof(SelectFederationTokenToScoreDecision),
		typeof(SortIncomesDecision),
		typeof(TaklonsLeechDecision),
		typeof(TerransDecideIncomeDecision),
		typeof(AcceptOrDeclineLastStepDecision)
	)]
	[JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
	[JsonDerivedType(typeof(ChargePowerDecision), nameof(ChargePowerDecision))]
	[JsonDerivedType(typeof(ChooseTechnologyTileDecision), nameof(ChooseTechnologyTileDecision))]
	[JsonDerivedType(typeof(FreeTechnologyStepDecision), nameof(FreeTechnologyStepDecision))]
	[JsonDerivedType(typeof(ItarsBurnPowerForTechnologyTileDecision), nameof(ItarsBurnPowerForTechnologyTileDecision))]
	[JsonDerivedType(typeof(PlaceLostPlanetDecision), nameof(PlaceLostPlanetDecision))]
	[JsonDerivedType(typeof(PerformConversionOrPassTurnDecision), nameof(PerformConversionOrPassTurnDecision))]
	[JsonDerivedType(typeof(SelectFederationTokenToScoreDecision), nameof(SelectFederationTokenToScoreDecision))]
	[JsonDerivedType(typeof(SortIncomesDecision), nameof(SortIncomesDecision))]
	[JsonDerivedType(typeof(TaklonsLeechDecision), nameof(TaklonsLeechDecision))]
	[JsonDerivedType(typeof(TerransDecideIncomeDecision), nameof(TerransDecideIncomeDecision))]
	[JsonDerivedType(typeof(AcceptOrDeclineLastStepDecision), nameof(AcceptOrDeclineLastStepDecision))]
	public abstract class PendingDecision
	{
		/// <summary>
		/// Incremental id of the decision
		/// </summary>
		public int Id { get; set; }
		/// <summary>
		/// Type of decision
		/// </summary>
		public abstract PendingDecisionType Type { get; }
		/// <summary>
		/// Id of the player that must take the decision
		/// </summary>
		[JsonInclude]
		public string PlayerId { get; protected set; }
		/// <summary>
		/// The player action that spawned this decision
		/// </summary>
		public int? SpawnedFromActionId { get; set; }
		/// <summary>
		/// Description of what the specific decision is about
		/// </summary>
		public abstract string Description { get; }

		public PendingDecision ForPlayer(string playerId)
		{
			PlayerId = playerId;
			return this;
		}

		public virtual PendingDecision Clone()
		{
			return ReflectionUtils.Clone(this);
		}
	}
}