using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.LostFleet;

namespace GaiaProject.Engine.Model.Players
{
	public class PlayerState
	{
		public int CurrentRoundTurnOrder { get; set; }
		public int? NextRoundTurnOrder { get; set; }
		public int Points { get; set; }

		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public int? AuctionPoints { get; set; }
		public int TerraformingCost { get; set; } = 3;
		public int? TempTerraformationSteps { get; set; }
		public int Range { get; set; } = 1;
		public int? RangeBoost { get; set; }
		/// <summary>The range before the bonus of a turn: the navigation area's, and 1 more with the range tile of a ship while no advanced tile covers it (LF p.15).</summary>
		[JsonIgnore]
		public int BasicRange => Range + (StandardTechnologyTiles.Any(t => t.Id == StandardTechnologyTileType.PassiveRange1 && !t.CoveredByAdvancedTile) ? 1 : 0);
		public int NavigationRange => BasicRange + (RangeBoost ?? 0);
		public int GaiaPlanets { get; set; }
		public List<string> ColonizedSectors { get; set; } = new List<string>();
		public List<PlanetType> KnownPlanetTypes { get; set; } = new List<PlanetType>();
		public List<ResearchAdvancement> ResearchAdvancements { get; set; } = new List<ResearchAdvancement>();
		public List<Gaiaformer> Gaiaformers { get; set; } = new List<Gaiaformer>();
		public PlayerResources Resources { get; set; }
		public List<Income> Incomes { get; set; } = new List<Income>();
		public DeployedBuildings Buildings { get; set; }
		public List<StandardTechnologyTile> StandardTechnologyTiles { get; set; } = new List<StandardTechnologyTile>();
		public List<AdvancedTechnologyTile> AdvancedTechnologyTiles { get; set; } = new List<AdvancedTechnologyTile>();
		public List<Federation> Federations { get; set; } = new List<Federation>();
		public List<FederationToken> FederationTokens { get; set; } = new List<FederationToken>();

		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public RoundBooster RoundBooster { get; set; }

		/// <summary>
		/// The effect of a spaceship action that the move following it carries out, already paid (LF p.13, p.14): the move's
		/// handler reads it to accept only that move and to charge nothing for it. The booster GaiaProjectActionGainPower sets
		/// InstantGaiaProject too (LF p.14). Cleared with the other temporary effects when that move is made.
		/// </summary>
		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public ShipActionEffect? PendingShipEffect { get; set; }

		/// <summary>
		/// The mine a tech tile or a federation token of the spaceships gave and the player has not built or given up yet (LF
		/// p.15). Not a temporary effect: the moves between the piece and its mine (the Lost Planet) clear those.
		/// </summary>
		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public GrantedMine? OwedMine { get; set; }

		/// <summary>The artifacts the player took from the Twilight, in the order taken (LF p.9); null until the first.</summary>
		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public List<ArtifactType> Artifacts { get; set; }

		/// <summary>
		/// The three standard planet types the Moweyds or the Tinkeroids need 3 terraforming steps for, from the terraforming
		/// board (LF p.8): 1 step for the other four. Null for every other faction.
		/// </summary>
		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public List<PlanetType> ThreeStepPlanetTypes { get; set; }

		/// <summary>The hexes of the Moweyds' power rings (LF p.13), in the order placed; null until the first ring.</summary>
		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public List<string> PowerRingHexIds { get; set; }

		/// <summary>The Tinkeroids' tinkering tiles not yet placed (LF p.13); null for every other player, and for a
		/// Tinkeroids state stored before part 7d, which then plays without them.</summary>
		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public List<TinkeringTileType> TinkeringTiles { get; set; }

		/// <summary>The tinkering tile of this round, on the faction board (LF p.13); null between rounds.</summary>
		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public TinkeringTileType? CurrentTinkeringTile { get; set; }

		/// <summary>Whether a Moweyds' power ring lies on this planet (LF p.13).</summary>
		public bool HasPowerRing(string hexId)
		{
			return PowerRingHexIds?.Contains(hexId) == true;
		}

		public PlayerState Clone()
		{
			return new PlayerState
			{
				CurrentRoundTurnOrder = CurrentRoundTurnOrder,
				NextRoundTurnOrder = NextRoundTurnOrder,
				Points = Points,
				AuctionPoints = AuctionPoints,
				TerraformingCost = TerraformingCost,
				TempTerraformationSteps = TempTerraformationSteps,
				Range = Range,
				RangeBoost = RangeBoost,
				KnownPlanetTypes = KnownPlanetTypes.ToList(),
				GaiaPlanets = GaiaPlanets,
				ColonizedSectors = ColonizedSectors.ToList(),
				ResearchAdvancements = ResearchAdvancements.Select(ra => ra.Clone()).ToList(),
				Gaiaformers = Gaiaformers.Select(gf => gf.Clone()).ToList(),
				Resources = Resources?.Clone(),
				Incomes = Incomes.Select(inc => inc.Clone()).ToList(),
				Buildings = Buildings?.Clone(),
				StandardTechnologyTiles = StandardTechnologyTiles.Select(stt => stt.Clone()).ToList(),
				AdvancedTechnologyTiles = AdvancedTechnologyTiles.Select(att => att.Clone()).ToList(),
				RoundBooster = RoundBooster?.Clone(),
				PendingShipEffect = PendingShipEffect,
				OwedMine = OwedMine,
				Artifacts = Artifacts?.ToList(),
				ThreeStepPlanetTypes = ThreeStepPlanetTypes?.ToList(),
				PowerRingHexIds = PowerRingHexIds?.ToList(),
				TinkeringTiles = TinkeringTiles?.ToList(),
				CurrentTinkeringTile = CurrentTinkeringTile,
				Federations = Federations?.Select(fed => fed.Clone()).ToList(),
				FederationTokens = FederationTokens.Select(fed => fed.Clone()).ToList()
			};
		}
	}
}