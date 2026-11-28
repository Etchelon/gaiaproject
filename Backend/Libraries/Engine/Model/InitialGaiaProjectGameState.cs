using System.Collections.Generic;
using GaiaProject.Engine.Model.Board;
using GaiaProject.Engine.Model.Setup;

namespace GaiaProject.Engine.Model
{
	public class InitialGaiaProjectGameState
	{
		public string Id { get; set; }
		public string GameId { get; set; }
		public List<PlayerInGame> Players { get; set; }
		public BoardState BoardState { get; set; }
		public SetupPhase Setup { get; set; }
	}
}