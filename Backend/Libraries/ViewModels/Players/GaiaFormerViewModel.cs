using System.Text.Json.Serialization;

namespace GaiaProject.ViewModels.Players
{
    public class GaiaformerViewModel
    {
        public int Id { get; set; }
        public bool Available { get; set; }
        public bool SpentInGaiaArea { get; set; }
        public string OnHexId { get; set; }

        /// <summary>Used up on asteroids: absent for a Gaiaformer that is not, so a base game's view is unchanged.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public bool Retired { get; set; }
    }
}