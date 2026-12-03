using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model.Actions
{
	/// <summary>Sends an Exploration Shuttle to a Lost Fleet spaceship (LF p.9).</summary>
	public class ExploreSpaceshipAction : PlayerAction
	{
		public override ActionType Type => ActionType.ExploreSpaceship;
		public Spaceship Ship { get; set; }

		public override string ToString()
		{
			return $"explores the {Ship}";
		}
	}
}
