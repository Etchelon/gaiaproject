using System.Text.Json.Serialization;
using GaiaProject.Engine.Enums;

namespace GaiaProject.ViewModels.Board
{
    public class BuildingViewModel
    {
        public string Username { get; set; }
        public Race RaceId { get; set; }
        public BuildingType Type { get; set; }
        public int PowerValue { get; set; }
        public int PowerValueInFederation { get; set; }
        public string FederationId { get; set; }
        public bool ShowFederationMarker { get; set; }
        /// <summary>The Moweyds' power ring under this structure (LF p.13); left out when false.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public bool PowerRing { get; set; }
    }
}