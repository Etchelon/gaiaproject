using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using GaiaProject.Engine.Enums;
using MongoDB.Bson.Serialization.Attributes;

namespace GaiaProject.Engine.Model
{
	[BsonNoId]
	public class GameLog
	{
		public DateTime Timestamp { get; set; }
		public string Message { get; set; }
		public bool Important { get; set; }

		[BsonIgnoreIfNull]
		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public int? Turn { get; set; }

		[BsonIgnoreIfNull]
		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public int? ActionId { get; set; }

		[BsonIgnoreIfNull]
		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public string PlayerId { get; set; }

		[BsonIgnoreIfNull]
		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public Race? Race { get; set; }

		[BsonIgnoreIfNull]
		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public List<GameLog> SubLogs { get; set; }

		[BsonIgnore]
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
				SubLogs = SubLogs?.Select(o => o.Clone()).ToList()
			};
		}
	}
}