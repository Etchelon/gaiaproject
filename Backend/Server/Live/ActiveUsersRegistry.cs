namespace GaiaProject.Server.Live;

/// <summary>The users connected to the hub, in memory, as on the old server (which also never read it).</summary>
public sealed class ActiveUsersRegistry
{
	private readonly List<string> _users = [];

	public List<string> OnlineUsers => new(_users);

	public void SetUserOnline(string userId)
	{
		if (!_users.Contains(userId))
		{
			_users.Add(userId);
		}
	}

	public void SetUserOffline(string userId)
	{
		_users.Remove(userId);
	}
}
