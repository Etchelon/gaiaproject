using GaiaProject.Engine.Enums;

namespace GaiaProject.ViewModels.Actions
{
	public class MoweydsPlacePowerRingActionViewModel : ActionViewModel
	{
		public override ActionType Type => ActionType.MoweydsPlacePowerRing;
		public string HexId { get; }

		public MoweydsPlacePowerRingActionViewModel(string hexId)
		{
			HexId = hexId;
		}
	}
}
