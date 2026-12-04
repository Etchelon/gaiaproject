using System.Collections.Generic;
using System.Text.Json.Serialization;
using GaiaProject.Engine.Enums;

namespace GaiaProject.ViewModels.Board
{
    public class ResearchBoardViewModel
    {
        public List<ResearchTrackViewModel> Tracks { get; set; }
        public List<StandardTechnologyTileStackViewModel> FreeStandardTiles { get; set; }
        public List<PowerActionSpaceViewModel> PowerActions { get; set; }
        public List<QicActionSpaceViewModel> QicActions { get; set; }
        /// <summary>The Automa's three spaceship tiles, left to right; null without them (every game but a solo Lost Fleet one), and then left out.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<AutomaShipTileViewModel> AutomaShipTiles { get; set; }
        /// <summary>The side of the adjusted Economy tile; null without the tile, and then left out.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public EconomyTileSide? EconomyTile { get; set; }
    }

    public class AutomaShipTileViewModel
    {
        public Spaceship Ship { get; set; }
        public bool ActionSide { get; set; }
        /// <summary>The covered spaces, 1 to 3; null when none, and then left out.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<int> Marked { get; set; }
    }
}
