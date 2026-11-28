namespace GaiaProject.Server.Live;

/// <summary>
/// Which users joined which game through the hub, in memory, as on the old server (replaced in step 5). Hub calls
/// change it while announcements read it from other threads, so every access holds one lock and reads return copies.
/// </summary>
public sealed class ActiveGamesRegistry
{
	private readonly object _lock = new();
	private readonly Dictionary<string, List<string>> _gamesAndUsers = new();

	public List<string> GetUsersInGame(string gameId)
	{
		lock (_lock)
		{
			return new List<string>(UsersInGame(gameId));
		}
	}

	public void SetUserActiveOnGame(string userId, string gameId)
	{
		lock (_lock)
		{
			var users = UsersInGame(gameId);
			if (!users.Contains(userId))
			{
				users.Add(userId);
			}
		}
	}

	public void SetUserInactiveOnGame(string userId, string gameId)
	{
		lock (_lock)
		{
			UsersInGame(gameId).Remove(userId);
		}
	}

	public int CountActiveUsersInGame(string gameId)
	{
		lock (_lock)
		{
			return UsersInGame(gameId).Count;
		}
	}

	public List<string> GetUserGames(string userId)
	{
		lock (_lock)
		{
			return _gamesAndUsers
				.Where(o => o.Value.Contains(userId))
				.Select(o => o.Key)
				.ToList();
		}
	}

	/// <summary>The list kept for the game, created when there is none; call it holding the lock.</summary>
	private List<string> UsersInGame(string gameId)
	{
		if (!_gamesAndUsers.TryGetValue(gameId, out var users))
		{
			users = [];
			_gamesAndUsers.Add(gameId, users);
		}
		return users;
	}
}
