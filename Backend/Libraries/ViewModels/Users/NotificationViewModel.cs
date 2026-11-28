using System;
using System.Text.Json.Serialization;
using GaiaProject.Core.Model;

namespace GaiaProject.ViewModels.Users
{
	// Written with the members of its actual class, without a type discriminator
	[JsonDerivedType(typeof(GameNotificationViewModel))]
	public class NotificationViewModel
	{
		public string Id { get; set; }
		public NotificationType Type { get; protected set; }
		public DateTime Timestamp { get; set; }
		public string Text { get; set; }
		public bool IsRead { get; set; } = false;
		public NotificationViewModel()
		{
			Type = NotificationType.Generic;
		}
	}

	public class GameNotificationViewModel : NotificationViewModel
	{
		public string GameId { get; set; }

		public GameNotificationViewModel()
		{
			Type = NotificationType.Game;
		}
	}
}