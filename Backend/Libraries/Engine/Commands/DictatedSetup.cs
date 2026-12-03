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
	}
}
