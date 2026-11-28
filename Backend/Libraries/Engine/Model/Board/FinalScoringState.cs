using System.Collections.Generic;
using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model.Board
{
	public class FinalScoringState
	{
		public class PlayerState
		{
			public string PlayerId { get; set; }
			public int Count { get; set; }
			public int Points { get; set; }
		}

		public FinalScoringTileType Id { get; set; }
		public List<PlayerState> Players { get; set; }
	}
}
