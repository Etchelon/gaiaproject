using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model
{
	public class GameLog
	{
		public DateTime Timestamp { get; set; }
		public string Message { get; set; }
		public bool Important { get; set; }

		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public int? Turn { get; set; }

		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public int? ActionId { get; set; }

		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public string PlayerId { get; set; }

		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public Race? Race { get; set; }

		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public List<GameLog> SubLogs { get; set; }

		/// <summary>
		/// A decision's log (a charge, a tile choice...): its events are its own, not its move's
		/// </summary>
		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
		public bool IsDecision { get; set; }

		/// <summary>
		/// What the move changed, in the order the engine applied it
		/// </summary>
		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public List<MoveEvent> Events { get; set; }

		/// <summary>
		/// A final scoring row's place on its objective (1-based, tied entities sharing it)
		/// </summary>
		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public int? Place { get; set; }

		/// <summary>
		/// A final scoring row's points, signed, 0 included
		/// </summary>
		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public int? Points { get; set; }

		public bool IsSystem => PlayerId == null;

		public virtual GameLog Clone()
		{
			return new GameLog
			{
				Timestamp = Timestamp,
				Message = Message,
				Important = Important,
				Turn = Turn,
				ActionId = ActionId,
				PlayerId = PlayerId,
				Race = Race,
				SubLogs = SubLogs?.Select(o => o.Clone()).ToList(),
				IsDecision = IsDecision,
				Events = Events?.Select(e => e.Clone()).ToList(),
				Place = Place,
				Points = Points,
			};
		}
	}
}