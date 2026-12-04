using System.Text.Json.Serialization;
using GaiaProject.Engine.Enums;

namespace GaiaProject.ViewModels.Board
{
	/// <summary>The scoring board extension below the scoring board (LF p.5).</summary>
	public class ScoringBoardExtensionViewModel
	{
		public ExtensionSide Side { get; set; }
		/// <summary>The advanced tech tile on the extension; null once a player took it, and then left out.</summary>
		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public AdvancedTechnologyTileType? AdvancedTile { get; set; }
	}
}
