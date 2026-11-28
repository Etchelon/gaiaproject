using GaiaProject.Core.Model;
using GaiaProject.ViewModels.Users;

namespace GaiaProject.Server.Users;

public static class UserViews
{
	public static UserViewModel ToView(User user)
	{
		return new UserViewModel
		{
			Id = user.Id.ToString(),
			Username = user.Username,
			Avatar = user.Avatar,
			FirstName = user.FirstName,
			LastName = user.LastName,
			MemberSince = user.MemberSince,
		};
	}

	/// <summary>Type is not copied: each view class sets its own.</summary>
	public static NotificationViewModel ToView(Notification notification)
	{
		var view = notification is GameNotification game
			? new GameNotificationViewModel { GameId = game.GameId }
			: new NotificationViewModel();
		view.Id = notification.Id;
		view.Timestamp = notification.Timestamp ?? default;
		view.Text = notification.Text;
		view.IsRead = notification.IsRead;
		return view;
	}
}
