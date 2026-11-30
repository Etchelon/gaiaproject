using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model
{
	public class AutomaOptions
	{
		public Race? Faction { get; set; }
		public AutomaDifficulty Difficulty { get; set; } = AutomaDifficulty.Automa;

		public AutomaOptions Clone()
		{
			return new AutomaOptions
			{
				Faction = Faction,
				Difficulty = Difficulty
			};
		}
	}
}
