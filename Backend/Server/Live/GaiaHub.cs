using GaiaProject.Engine.DataAccess;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace GaiaProject.Server.Live;

/// <summary>
/// Live updates, at hubs/gaia. The website calls JoinGame and LeaveGame; the server sends the messages named by the
/// constants. The user id is SignalR's user identifier, the token's NameIdentifier claim.
/// </summary>
[Authorize]
public sealed class GaiaHub(ActiveGamesRegistry activeGamesRegistry, ActiveUsersRegistry activeUsersRegistry, CachedGameDataProvider cachedGameDataProvider) : Hub
{
	/// <summary>A JSON string: the game view of the receiving player.</summary>
	public const string GameStateChanged = nameof(GameStateChanged);
	/// <summary>The ids of the users in the game, to the user who just joined it.</summary>
	public const string SetOnlineUsers = nameof(SetOnlineUsers);
	/// <summary>The id of the user who joined, to the others in the game.</summary>
	public const string UserJoinedGame = nameof(UserJoinedGame);
	/// <summary>The id of the user who left, to the others in the game.</summary>
	public const string UserLeftGame = nameof(UserLeftGame);

	private string UserId => Context.UserIdentifier!;

	public override Task OnConnectedAsync()
	{
		activeUsersRegistry.SetUserOnline(UserId);
		return Task.CompletedTask;
	}

	public override async Task OnDisconnectedAsync(Exception? exception)
	{
		var userId = UserId;
		foreach (var gameId in activeGamesRegistry.GetUserGames(userId))
		{
			await RemoveUserFromGame(gameId);
		}
		activeUsersRegistry.SetUserOffline(userId);
	}

	/// <summary>Any game id is accepted.</summary>
	public async Task JoinGame(string gameId)
	{
		var userId = UserId;
		var groupName = GroupName(gameId);
		await Groups.AddToGroupAsync(Context.ConnectionId, groupName);
		activeGamesRegistry.SetUserActiveOnGame(userId, gameId);

		await Clients.Caller.SendAsync(SetOnlineUsers, activeGamesRegistry.GetUsersInGame(gameId).ToArray());
		await Clients.GroupExcept(groupName, Context.ConnectionId).SendAsync(UserJoinedGame, userId);
	}

	public async Task LeaveGame(string gameId)
	{
		await RemoveUserFromGame(gameId);
	}

	private static string GroupName(string gameId) => $"GP-Game-{gameId}";

	/// <summary>Tells the others, and drops the game from the games cache once nobody is in it.</summary>
	private async Task RemoveUserFromGame(string gameId)
	{
		var userId = UserId;
		var groupName = GroupName(gameId);
		await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupName);
		await Clients.Group(groupName).SendAsync(UserLeftGame, userId);

		activeGamesRegistry.SetUserInactiveOnGame(userId, gameId);
		if (activeGamesRegistry.CountActiveUsersInGame(gameId) == 0)
		{
			cachedGameDataProvider.FlushGame(gameId);
		}
	}
}
