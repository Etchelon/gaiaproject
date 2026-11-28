namespace GaiaProject.Server.Live;

/// <summary>
/// Which users joined which game through the hub, in memory, as on the old server (replaced in step 5, so carried over
/// as it was: not thread-safe).
/// </summary>
public sealed class ActiveGamesRegistry
{
	private readonly Dictionary<string, List<string>> _gamesAndUsers = new();

	public List<string> GetUsersInGame(string gameId)
	{
		if (!_gamesAndUsers.TryGetValue(gameId, out var users))
		{
			users = [];
			_gamesAndUsers.Add(gameId, users);
		}
		return users;
	}

	public void SetUserActiveOnGame(string userId, string gameId)
	{
		var users = GetUsersInGame(gameId);
		if (!users.Contains(userId))
		{
			users.Add(userId);
		}
	}

	public void SetUserInactiveOnGame(string userId, string gameId)
	{
		GetUsersInGame(gameId).Remove(userId);
	}

	public int CountActiveUsersInGame(string gameId)
	{
		return GetUsersInGame(gameId).Count;
	}

	public List<string> GetUserGames(string userId)
	{
		return _gamesAndUsers
			.Where(o => o.Value.Contains(userId))
			.Select(o => o.Key)
			.ToList();
	}
}
