using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model.Players
{
	public class ResearchAdvancement
	{
		public ResearchTrackType Track { get; set; }
		public int Steps { get; set; }

		internal ResearchAdvancement Clone()
		{
			return new ResearchAdvancement
			{
				Track = Track,
				Steps = Steps
			};
		}
	}
}