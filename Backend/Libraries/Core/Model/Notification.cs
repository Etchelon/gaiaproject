using System;

namespace GaiaProject.Core.Model
{
	public class Notification
	{
		public string Id { get; set; }

		public NotificationType Type { get; protected set; }

		public DateTime DateCreated { get; set; }

		public string TargetUserId { get; set; }

		public string Text { get; set; }

		public bool IsRead { get; set; } = false;

		public DateTime? ReadTimestamp { get; set; }

		public Notification()
		{
			Type = NotificationType.Generic;
		}
	}

	public class GameNotification : Notification
	{
		public string GameId { get; set; }

		public GameNotification()
		{
			Type = NotificationType.Game;
		}
	}
}