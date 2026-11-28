using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model.Board
{
	public class RoundBoosters
	{
		public class RoundBoosterTile
		{
			public RoundBoosterType Id { get; set; }
			public string PlayerId { get; set; }

			public bool IsTaken => PlayerId != null;
		}

		public RoundBoosterTile[] AvailableRoundBooster { get; set; }
	}
}
