using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Commands
{
	/// <summary>
	/// Pieces the creator fixes instead of having them drawn, for tests and the browser robot. Any list may be missing: what
	/// is missing is drawn as usual. It is never stored: the game holds the board it produced.
	/// </summary>
	public class DictatedSetup
	{
		/// <summary>One faction per seat: the creator, then CreateGameCommand.PlayerIds in their order. Never the Automa's.</summary>
		public Race[] Factions { get; set; }
		/// <summary>Six, the tile of round 1 first.</summary>
		public RoundScoringTileType[] RoundScoringTiles { get; set; }
		/// <summary>Two: the first and the second final scoring tile.</summary>
		public FinalScoringTileType[] FinalScoringTiles { get; set; }
		/// <summary>Players + 3, the Automa counting as a player.</summary>
		public RoundBoosterType[] RoundBoosters { get; set; }
		/// <summary>Nine: under the six research areas in the order of ResearchTrackType, then the three free ones.</summary>
		public StandardTechnologyTileType[] StandardTiles { get; set; }
		/// <summary>Six: above the research areas in the order of ResearchTrackType.</summary>
		public AdvancedTechnologyTileType[] AdvancedTiles { get; set; }
		/// <summary>
		/// The whole map of a Lost Fleet game: all five lists of it or no map at all. (The design lets any piece be dictated;
		/// a map dictated in part is not needed by the tests or the robot, and is left out on purpose.)
		/// </summary>
		public DictatedMap Map { get; set; }
		/// <summary>The spaceship the Automa has explored at the start (its tile lies action side up). A solo Lost Fleet game only.</summary>
		public Spaceship? AutomaShip { get; set; }
		/// <summary>The pieces on the spaceships of a Lost Fleet game: every ship of the game, each once, or no ship at all.</summary>
		public DictatedShip[] Ships { get; set; }
		/// <summary>The side of the adjusted Economy tile. A Lost Fleet game only.</summary>
		public EconomyTileSide? EconomyTile { get; set; }
		/// <summary>The side of the scoring board extension (LF p.5): the Shuttles side only with 3 or 4 seats. Null: drawn. A Lost Fleet game only.</summary>
		public ExtensionSide? ExtensionSide { get; set; }
		/// <summary>The advanced tech tile on the scoring board extension: none of AdvancedTiles. A Lost Fleet game only.</summary>
		public AdvancedTechnologyTileType? ExtraAdvancedTile { get; set; }
		/// <summary>The artifacts on the Twilight, in the order of its places: as many as players, all different. A Lost Fleet game with the Twilight only.</summary>
		public ArtifactType[] Artifacts { get; set; }
		/// <summary>The terraforming board's row of colours (LF p.8): the seven standard planet types, each once, spaces 1 to 7. A Lost Fleet game only.</summary>
		public PlanetType[] TerraformingRow { get; set; }
	}

	/// <summary>The pieces on one spaceship (LF p.6).</summary>
	public class DictatedShip
	{
		public Spaceship Ship { get; set; }
		/// <summary>The kind of its stack of standard tech tiles: named for a ship with a place for one, null for the Twilight.</summary>
		public StandardTechnologyTileType? TechTile { get; set; }
		public FederationTokenType FederationToken { get; set; }
	}

	/// <summary>A Lost Fleet map as it is laid, never repaired: it must be legal as it stands.</summary>
	public class DictatedMap
	{
		/// <summary>
		/// The space sector ids of the board for the game's seats, the centre first (both centres with 4 players), then the
		/// outer positions in the board's order: 7 for solo and 2 players, 9 for 3, 10 for 4.
		/// </summary>
		public string[] Sectors { get; set; }
		/// <summary>One rotation, 0 to 5, per sector.</summary>
		public int[] SectorRotations { get; set; }
		/// <summary>One deep space face per notch, each tile once: 6 for solo and 2 players ("11a".."16b"), 8 for 3 and 4 ("11a".."18b").</summary>
		public string[] DeepSpace { get; set; }
		/// <summary>One turn, 0 to 2, per notch.</summary>
		public int[] DeepSpaceTurns { get; set; }
		/// <summary>
		/// One interspace tile per hole, H1 first (6 for solo and 2 players, 8 for 3, 10 for 4): "Twilight", "Rebellion",
		/// "TFMars", "Eclipse", "Asteroids", "Protoplanet" or "Empty".
		/// </summary>
		public string[] Interspace { get; set; }
	}
}
