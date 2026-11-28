using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model.Actions
{
	public class AcceptOrDeclineLastStepAction : PlayerAction
	{
		public override ActionType Type => ActionType.AcceptOrDeclineLastStep;
		public bool Accepted { get; set; }
		public ResearchTrackType Track { get; set; }

		public override string ToString()
		{
			return $"advances to the last step of technology {Track.ToDescription()}";
		}
	}
}