using System.Collections.Generic;
using System.Text.Json.Serialization;
using GaiaProject.Engine.Enums;

namespace GaiaProject.ViewModels.Board
{
    public class BoardStateViewModel
    {
        public MapViewModel Map { get; set; }
        public ScoringBoardViewModel ScoringBoard { get; set; }
        public ResearchBoardViewModel ResearchBoard { get; set; }
        public List<RoundBoosterTileViewModel> AvailableRoundBoosters { get; set; }
        public List<FederationTokenStackViewModel> AvailableFederations { get; set; }
        /// <summary>Null in a base game.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<ShipViewModel> Ships { get; set; }
        /// <summary>The scoring board extension; null in a base game and in a game set up before it, and then left out.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public ScoringBoardExtensionViewModel Extension { get; set; }
        /// <summary>The terraforming board's row, spaces 1 to 7 (LF p.8); null in a base game and in a Lost Fleet game stored before it was laid, and then left out.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<PlanetType> TerraformingRow { get; set; }
    }
}