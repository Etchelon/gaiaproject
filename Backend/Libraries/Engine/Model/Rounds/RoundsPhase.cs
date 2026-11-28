using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model.Rounds
{
	public class RoundsPhase
	{
		public RoundSubPhase SubPhase { get; set; } = RoundSubPhase.Income;
		public int CurrentRound { get; set; } = 1;

		public RoundsPhase Clone()
		{
			return new RoundsPhase
			{
				SubPhase = SubPhase,
				CurrentRound = CurrentRound
			};
		}
	}
}