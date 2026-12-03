using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model.Actions
{
	/// <summary>Uses one of the three action spaces of a Lost Fleet spaceship (LF p.10).</summary>
	public class ShipActionAction : PlayerAction
	{
		public override ActionType Type => ActionType.ShipAction;
		public Spaceship Ship { get; set; }
		/// <summary>The action space, 1 to 3 from left to right on the ship's board.</summary>
		public int Space { get; set; }

		public override string ToString()
		{
			return $"uses action space {Space} of the {Ship}";
		}
	}
}
