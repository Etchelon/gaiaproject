using System.Collections.Generic;
using System.Text.Json.Serialization;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Players;

namespace GaiaProject.ViewModels.Game
{
	/// <summary>
	/// One change a move made, as the engine's MoveEvent holds it. Kind says which of the other members are set; the
	/// others are left out of the JSON rather than written as null, since a flat event would carry about 25 nulls.
	/// </summary>
	public class MoveEventViewModel
	{
		public MoveEventKind Kind { get; set; }

		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public string PlayerId { get; set; }

		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public string HexId { get; set; }

		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public string OtherHexId { get; set; }

		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public List<string> HexIds { get; set; }

		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public List<string> SatelliteHexIds { get; set; }

		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public BuildingType? Building { get; set; }

		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public BuildingType? FromBuilding { get; set; }

		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public ResearchTrackType? Track { get; set; }

		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public int? FromLevel { get; set; }

		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public int? ToLevel { get; set; }

		/// <summary>
		/// The value of the standard or advanced tile type
		/// </summary>
		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public int? Tile { get; set; }

		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public bool? Advanced { get; set; }

		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public StandardTechnologyTileType? CoveredTile { get; set; }

		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public FederationTokenType? Token { get; set; }

		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public ActionSpaceKind? Space { get; set; }

		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public int? SpaceId { get; set; }

		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public RoundBoosterType? Booster { get; set; }

		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public MoveResource? Resource { get; set; }

		/// <summary>
		/// Signed: a loss is negative
		/// </summary>
		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public int? Amount { get; set; }

		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public bool? Temporary { get; set; }

		/// <summary>
		/// Where power, the brainstone or gaiaformers come from; Removed stands for the supply
		/// </summary>
		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public PowerPools.BrainstoneLocation? From { get; set; }

		/// <summary>
		/// Where power, the brainstone or gaiaformers go; Removed stands for the supply
		/// </summary>
		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public PowerPools.BrainstoneLocation? To { get; set; }

		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public int? VpPaid { get; set; }

		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public Race? Race { get; set; }

		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public string Source { get; set; }

		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public ArtifactType? Artifact { get; set; }
	}
}
