using System.Text.Json.Serialization;

namespace GaiaProject.ViewModels.Players
{
    public class IncomeViewModel
    {
        public int Credits { get; set; }
        public int Ores { get; set; }
        public int Knowledge { get; set; }
        public int Qic { get; set; }
        public int Power { get; set; }
        public int PowerTokens { get; set; }
        /// <summary>The VP of each income phase (the Economy tile's VP side); null when there are none, and then left out.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? Points { get; set; }
    }
}
