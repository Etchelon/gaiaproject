using System.Collections.Generic;
using GaiaProject.Engine.Enums;

namespace GaiaProject.ViewModels.Game
{
	public class GameLogViewModel
	{
		public string Timestamp { get; set; }

		public string Message { get; set; }

		public bool Important { get; set; }

		public bool IsSystem { get; set; }

		public int? ActionId { get; set; }

		public int? Turn { get; set; }

		public string Player { get; set; }

		public Race? Race { get; set; }

		public List<GameSubLogViewModel> SubLogs { get; set; }

		/// <summary>
		/// A decision's log (a charge, a tile choice...): its events are its own, not its move's
		/// </summary>
		public bool IsDecision { get; set; }

		/// <summary>
		/// What the move changed, in the order the engine applied it; empty when nothing was recorded
		/// </summary>
		public List<MoveEventViewModel> Events { get; set; }
	}
}
