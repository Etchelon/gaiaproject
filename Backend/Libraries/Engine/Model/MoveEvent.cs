using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Players;

namespace GaiaProject.Engine.Model
{
	/// <summary>
	/// One change a move made that a player can see, stored on the move's log in the order the engine applied it.
	/// Kind says which of the other members are set.
	/// </summary>
	public class MoveEvent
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

		public MoveEvent Clone()
		{
			var clone = (MoveEvent)MemberwiseClone();
			clone.HexIds = HexIds?.ToList();
			clone.SatelliteHexIds = SatelliteHexIds?.ToList();
			return clone;
		}

		/// <summary>
		/// A federation event for the given hexes: those with the player's structures, and those with the player's satellites or space stations
		/// </summary>
		public static MoveEvent OfFederation(MoveEventKind kind, string playerId, IEnumerable<string> hexIds, GaiaProjectGame game)
		{
			var buildings = hexIds
				.Select(id => game.BoardState.Map.Hexes.Single(h => h.Id == id).Buildings.FirstOrDefault(b => b.PlayerId == playerId))
				.Where(b => b != null)
				.ToList();
			bool IsSatellite(Board.Building b) => b.Type == BuildingType.Satellite || b.Type == BuildingType.IvitsSpaceStation;
			return new MoveEvent
			{
				Kind = kind,
				PlayerId = playerId,
				HexIds = buildings.Where(b => !IsSatellite(b)).Select(b => b.HexId).ToList(),
				SatelliteHexIds = buildings.Where(IsSatellite).Select(b => b.HexId).ToList(),
			};
		}
	}
}
