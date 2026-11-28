using GaiaProject.Core.Logic;
using GaiaProject.Server.Auth;
using GaiaProject.ViewModels.Users;
using Microsoft.AspNetCore.Http.HttpResults;

namespace GaiaProject.Server.Users;

public static class UsersEndpoints
{
	public static void MapUsers(this IEndpointRouteBuilder app)
	{
		var users = app.MapGroup("api/Users").RequireAuthorization();
		users.MapGet("Get/{id}", Get);
		users.MapGet("Search/{filter}", Search);
		users.MapGet("CountUnreadNotifications", CountUnreadNotifications);
		users.MapGet("GetUserNotifications", GetUserNotifications);
		users.MapPut("SetNotificationRead/{id}", SetNotificationRead);
	}

	/// <summary>An unknown user is a 204 with no body.</summary>
	private static async Task<Results<Ok<UserViewModel>, NoContent>> Get(string id, UserManager userManager)
	{
		var user = await userManager.GetUser(id);
		return user == null ? TypedResults.NoContent() : TypedResults.Ok(UserViews.ToView(user));
	}

	/// <summary>Username, first or last name containing the filter, in any letter case; fewer than 2 characters finds nobody.</summary>
	private static async Task<UserViewModel[]> Search(string filter, UserManager userManager, CurrentUser currentUser, bool includeSelf = false)
	{
		if (filter.Length < 2)
		{
			return [];
		}

		bool Matches(string? text) => text?.Contains(filter, StringComparison.OrdinalIgnoreCase) == true;
		return (await userManager.GetAllUsers())
			.Where(u => Matches(u.Username) || Matches(u.FirstName) || Matches(u.LastName))
			.Where(u => includeSelf || u.IdStr != currentUser.Id)
			.Select(UserViews.ToView)
			.ToArray();
	}

	private static Task<long> CountUnreadNotifications(UserManager userManager, CurrentUser currentUser)
	{
		return userManager.CountUnreadNotifications(currentUser.Id!);
	}

	/// <summary>Both parameters optional, as on the old server; alsoUnread is not used.</summary>
	private static async Task<NotificationViewModel[]> GetUserNotifications(UserManager userManager, CurrentUser currentUser, DateTime earlierThan = default, bool alsoUnread = false)
	{
		var notifications = await userManager.GetUserNotifications(currentUser.Id!, earlierThan);
		return notifications.Select(UserViews.ToView).ToArray();
	}

	/// <summary>The notification is not checked to be the user's, as on the old server.</summary>
	private static async Task<NoContent> SetNotificationRead(string id, UserManager userManager, CurrentUser currentUser)
	{
		await userManager.SetNotificationRead(currentUser.Id!, id);
		return TypedResults.NoContent();
	}
}
