using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model.Actions
{
	public class ResearchTechnologyAction : PlayerAction
	{
		public override ActionType Type => ActionType.ResearchTechnology;
		public ResearchTrackType TrackId { get; set; }

		public override string ToString()
		{
			return $"researches technology {TrackId.ToDescription()}";
		}
	}
}