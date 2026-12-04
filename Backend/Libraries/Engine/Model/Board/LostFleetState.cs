using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model.Board
{
	/// <summary>The spaceship boards in play and the Exploration Shuttles on them (the Lost Fleet).</summary>
	public class LostFleetState
	{
		public List<ShipState> Ships { get; set; } = new();
		/// <summary>The scoring board extension with its advanced tech tile (LF p.5); null in a game stored before it was laid.</summary>
		public ScoringBoardExtension Extension { get; set; }
		/// <summary>The side of the adjusted Economy tile (LF p.6); null in a game stored before it was laid: the board's printed income holds.</summary>
		public EconomyTileSide? EconomyTile { get; set; }
		/// <summary>The terraforming board's row of colours, spaces 1 to 7 as planet types (LF p.8); null in a game stored before it was laid.</summary>
		public List<PlanetType> TerraformingRow { get; set; }

		public LostFleetState Clone()
		{
			return new LostFleetState
			{
				Ships = Ships.Select(s => s.Clone()).ToList(),
				Extension = Extension?.Clone(),
				EconomyTile = EconomyTile,
				TerraformingRow = TerraformingRow?.ToList(),
			};
		}
	}

	/// <summary>The scoring board extension below the scoring board, with one more advanced tech tile (LF p.5).</summary>
	public class ScoringBoardExtension
	{
		public ExtensionSide Side { get; set; }
		public AdvancedTechnologyTileType AdvancedTile { get; set; }
		/// <summary>False once a player took the tile: it is not refilled (RB p.13).</summary>
		public bool IsAdvancedTileAvailable { get; set; }

		public ScoringBoardExtension Clone()
		{
			return new ScoringBoardExtension { Side = Side, AdvancedTile = AdvancedTile, IsAdvancedTileAvailable = IsAdvancedTileAvailable };
		}
	}

	public class ShipState
	{
		public Spaceship Id { get; set; }
		public List<ShuttleOnShip> Shuttles { get; set; } = new();
		/// <summary>The action spaces (1 to 3) covered by an action token this round (LF p.10).</summary>
		public List<int> UsedActions { get; set; } = new();
		/// <summary>The stack of new standard tech tiles on this ship (LF p.6): null on a ship without a place for one, and on a ship of a game stored before the tiles were dealt.</summary>
		public TechnologyTilePile TechTiles { get; set; }
		/// <summary>The new federation token on this ship (LF p.6): null once a player took it, and on a ship of a game stored before the tokens were dealt.</summary>
		public FederationTokenType? FederationToken { get; set; }
		/// <summary>
		/// The Twilight's artifact places in their order (LF p.6): the artifact lying on each, null once a player took it. The
		/// list itself is null on the other ships and on a Twilight stored before the artifacts were dealt.
		/// </summary>
		public List<ArtifactType?> Artifacts { get; set; }

		public ShipState Clone()
		{
			return new ShipState
			{
				Id = Id,
				Shuttles = Shuttles.Select(s => s.Clone()).ToList(),
				UsedActions = UsedActions.ToList(),
				TechTiles = TechTiles == null ? null : new TechnologyTilePile { Type = TechTiles.Type, Total = TechTiles.Total, Remaining = TechTiles.Remaining },
				FederationToken = FederationToken,
				Artifacts = Artifacts?.ToList(),
			};
		}
	}

	public class ShuttleOnShip
	{
		public string PlayerId { get; set; }
		/// <summary>The shuttle space it stands on, 1 to 4.</summary>
		public int Space { get; set; }

		public ShuttleOnShip Clone()
		{
			return new ShuttleOnShip { PlayerId = PlayerId, Space = Space };
		}
	}
}
