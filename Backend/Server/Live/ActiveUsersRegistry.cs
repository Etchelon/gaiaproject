namespace GaiaProject.Server.Live;

/// <summary>The users connected to the hub, in memory, as on the old server (which also never read it); every access holds one lock.</summary>
public sealed class ActiveUsersRegistry
{
	private readonly object _lock = new();
	private readonly List<string> _users = [];

	public List<string> OnlineUsers
	{
		get
		{
			lock (_lock)
			{
				return new(_users);
			}
		}
	}

	public void SetUserOnline(string userId)
	{
		lock (_lock)
		{
			if (!_users.Contains(userId))
			{
				_users.Add(userId);
			}
		}
	}

	public void SetUserOffline(string userId)
	{
		lock (_lock)
		{
			_users.Remove(userId);
		}
	}
}
