using System.Collections.Generic;
using GaiaProject.Engine.Enums;

namespace GaiaProject.ViewModels.Game
{
	public class GameSubLogViewModel
	{
		public string Timestamp { get; set; }

		public string Message { get; set; }

		public string Player { get; set; }

		public Race? Race { get; set; }

		public int? ActionId { get; set; }

		/// <summary>
		/// A decision's own sub-log: its events are its own, not its move's
		/// </summary>
		public bool IsDecision { get; set; }

		/// <summary>
		/// What this sub-log's move changed, in the order the engine applied it; empty when nothing was recorded
		/// </summary>
		public List<MoveEventViewModel> Events { get; set; }
	}
}
