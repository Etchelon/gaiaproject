using System.Collections.Generic;
using System.Text.Json.Serialization;
using GaiaProject.Engine.Enums;

namespace GaiaProject.ViewModels.Board
{
    public class SectorViewModel
    {
        public string Id { get; set; }
        public int Number { get; set; }
        public int Rotation { get; set; }
        public int Row { get; set; }
        public int Column { get; set; }
        public List<HexViewModel> Hexes { get; set; }

        /// <summary>Null for a space sector.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public TileKind? TileKind { get; set; }
    }
}