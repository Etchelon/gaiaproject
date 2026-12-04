using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using GaiaProject.Engine.Enums;

namespace GaiaProject.ViewModels.Players
{
	public class PlayerStateViewModel
	{
		public int CurrentRoundTurnOrder { get; set; }
		public int? NextRoundTurnOrder { get; set; }
		public bool HasPassed { get; set; }
		public int Points { get; set; }
		public int? AuctionPoints { get; set; }
		public int TerraformingCost { get; set; }
		public int? TempTerraformingSteps { get; set; }
		public int NavigationRange { get; set; }
		public int? RangeBoost { get; set; }
		public ResearchAdvancementsViewModel ResearchAdvancements { get; set; }
		public List<GaiaformerViewModel> AvailableGaiaformers { get; set; }
		public ResourcesViewModel Resources { get; set; }
		public IncomeViewModel Income { get; set; }
		public DeployedBuildingsViewModel Buildings { get; set; }
		public List<TechnologyTileViewModel> TechnologyTiles { get; set; }
		public RoundBoosterViewModel RoundBooster { get; set; }
		public SpecialActionSpaceViewModel PlanetaryInstituteActionSpace { get; set; }
		public SpecialActionSpaceViewModel RightAcademyActionSpace { get; set; }
		public SpecialActionSpaceViewModel RaceActionSpace { get; set; }
		public List<FederationTokenViewModel> FederationTokens { get; set; }
		public int UsableGaiaformers => AvailableGaiaformers?.Where(g => g.Available).Count() ?? 0;
		/// <summary>The unlocked Gaiaformers that are not retired (a mine on asteroids retires one for good, LF p.10).</summary>
		public int UnlockedGaiaformers => AvailableGaiaformers?.Count(g => !g.Retired) ?? 0;
		public int UsableFederations => FederationTokens?.Where(f => !f.UsedForTechOrAdvancedTile).Count() ?? 0;
		public int NumFederationTokens => FederationTokens?.Count() ?? 0;
		public int KnownPlanetTypes { get; set; }
		public int ColonizedSectors { get; set; }
		public int GaiaPlanets { get; set; }
		public string AdditionalInfo { get; set; }
		/// <summary>The Exploration Shuttles not on a ship yet; null when the board has no Lost Fleet.</summary>
		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public int? ShuttlesLeft { get; set; }
		/// <summary>The artifacts the player took, in the order taken; null, and left out, when none.</summary>
		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public List<ArtifactType> Artifacts { get; set; }
		/// <summary>The side of the Lantids' adjustment tile over their planetary institute's ability (LF p.8): only for the Lantids of a Lost Fleet game with fewer than 4 players.</summary>
		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public LantidsInstituteSide? LantidsInstituteTile { get; set; }
		/// <summary>The three standard planet types the Moweyds or the Tinkeroids need 3 terraforming steps for (LF p.8): only for those two factions.</summary>
		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public List<PlanetType> ThreeStepPlanetTypes { get; set; }
		/// <summary>The Tinkeroids' tinkering tiles not yet placed (LF p.13): only for the Tinkeroids of a game with the tiles.</summary>
		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public List<TinkeringTileType> TinkeringTiles { get; set; }
		/// <summary>The Tinkeroids' tinkering tile of this round, on their board (LF p.13); null between rounds.</summary>
		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public TinkeringTileType? CurrentTinkeringTile { get; set; }
	}
}