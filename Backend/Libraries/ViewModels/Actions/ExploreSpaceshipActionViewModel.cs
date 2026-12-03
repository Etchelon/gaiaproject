using GaiaProject.Engine.Enums;

namespace GaiaProject.ViewModels.Actions
{
	public class ExploreSpaceshipActionViewModel : ActionViewModel
	{
		public override ActionType Type => ActionType.ExploreSpaceship;
		public Spaceship Ship { get; }

		public ExploreSpaceshipActionViewModel(Spaceship ship)
		{
			Ship = ship;
		}
	}
}
