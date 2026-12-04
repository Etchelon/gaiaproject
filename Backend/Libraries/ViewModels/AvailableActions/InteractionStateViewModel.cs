using System.Collections.Generic;
using System.Text.Json.Serialization;
using GaiaProject.Engine.Enums;

namespace GaiaProject.ViewModels.AvailableActions
{
	public class InteractionStateViewModel
	{
		public class ColonizableHexViewModel
		{
			public string Id { get; set; }
			public int? RequiredQics { get; set; }
		}

		public class UsablePowerActionViewModel
		{
			public PowerActionType Type { get; set; }
			public int? PowerToBurn { get; set; }
		}

		public class UsableShipActionViewModel
		{
			public Spaceship Ship { get; set; }
			/// <summary>1 to 3, from left to right on the ship's board.</summary>
			public int Space { get; set; }
			/// <summary>The cost printed above the space, as ShipActions.Describe words it.</summary>
			public string Cost { get; set; }
			/// <summary>The power tokens burnt before the power of the cost is spent, as for a power action.</summary>
			[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
			public int? PowerToBurn { get; set; }
		}

		public class ResearcheableTechnologyViewModel
		{
			public ResearchTrackType Track { get; set; }
			public int NextStep { get; set; }
		}

		public List<Race> AvailableRaces { get; set; } = new List<Race>();
		public List<ColonizableHexViewModel> ClickableHexes { get; set; } = new List<ColonizableHexViewModel>();
		public List<RoundBoosterType> ClickableRoundBoosters { get; set; } = new List<RoundBoosterType>();
		public List<ResearcheableTechnologyViewModel> ClickableResearchTracks { get; set; } = new List<ResearcheableTechnologyViewModel>();
		public List<StandardTechnologyTileType> ClickableStandardTiles { get; set; } = new List<StandardTechnologyTileType>();
		public List<AdvancedTechnologyTileType> ClickableAdvancedTiles { get; set; } = new List<AdvancedTechnologyTileType>();
		public List<UsablePowerActionViewModel> ClickablePowerActions { get; set; } = new List<UsablePowerActionViewModel>();
		public List<QicActionType> ClickableQicActions { get; set; } = new List<QicActionType>();
		public List<FederationTokenType> ClickableFederations { get; set; } = new List<FederationTokenType>();
		public List<FederationTokenType> ClickableOwnFederations { get; set; } = new List<FederationTokenType>();
		public List<StandardTechnologyTileType> ClickableOwnStandardTiles { get; set; } = new List<StandardTechnologyTileType>();
		public List<AdvancedTechnologyTileType> ClickableOwnAdvancedTiles { get; set; } = new List<AdvancedTechnologyTileType>();
		public bool CanUseOwnRoundBooster { get; set; }
		public bool CanUsePlanetaryInstitute { get; set; }
		public bool CanUseRightAcademy { get; set; }
		public bool CanUseRaceAction { get; set; }
		public bool CanPerformConversions { get; set; }
		/// <summary>What exploring a spaceship costs the player, as LostFleetRules.Describe words it; only on that action.</summary>
		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public string ExploreCost { get; set; }
		/// <summary>The spaceships' action spaces the player can use; only on that action.</summary>
		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public List<UsableShipActionViewModel> ClickableShipActions { get; set; }
		/// <summary>The one building an upgrade owed by a spaceship's action produces; only on that upgrade.</summary>
		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public BuildingType? UpgradeTarget { get; set; }
		/// <summary>
		/// True on the mine owed by the Eclipse's credit action, free and with no Gaiaformer (LF p.14); left out otherwise.
		/// </summary>
		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public bool? FreeAsteroidMine { get; set; }
		/// <summary>The artifacts of the Twilight the player can take; only on that action.</summary>
		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public List<ArtifactType> ClickableArtifacts { get; set; }
	}
}
