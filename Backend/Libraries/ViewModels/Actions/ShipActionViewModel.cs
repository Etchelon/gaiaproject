using GaiaProject.Engine.Enums;

namespace GaiaProject.ViewModels.Actions
{
	public class ShipActionViewModel : ActionViewModel
	{
		public override ActionType Type => ActionType.ShipAction;
		public Spaceship Ship { get; }
		/// <summary>The action space, 1 to 3 from left to right on the ship's board.</summary>
		public int Space { get; }

		public ShipActionViewModel(Spaceship ship, int space)
		{
			Ship = ship;
			Space = space;
		}
	}
}
