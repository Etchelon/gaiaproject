using System.Linq.Expressions;
using GaiaProject.Core.DataAccess.Abstractions;
using GaiaProject.Core.Model;

namespace GaiaProject.Snapshot;

/// <summary>
/// The users behind GameManager's UserManager. Reading a game never looks a user up, so every member throws.
/// </summary>
public class NoUsers : IProvideUserData
{
	public Task<string> GetUsername(string userId) => throw new NotSupportedException();
	public Task<User> GetUser(string id) => throw new NotSupportedException();
	public Task<User> GetUserByUsername(string username) => throw new NotSupportedException();
	public Task<User[]> GetUsers(Expression<Func<User, bool>> predicate) => throw new NotSupportedException();
	public Task<User[]> GetAllUsers() => throw new NotSupportedException();
	public Task<long> CountUnreadNotifications(string userId) => throw new NotSupportedException();
	public Task<List<Notification>> GetUserNotifications(string userId, DateTime earlierThan, int pageSize) => throw new NotSupportedException();
	public Task<List<Notification>> GetUserNotificationsByGame(string userId, string gameId) => throw new NotSupportedException();
	public Task SetNotificationRead(string notificationId) => throw new NotSupportedException();
	public Task SetNotificationsRead(IEnumerable<string> notificationIds) => throw new NotSupportedException();
	public Task<string> CreateUserNotification(Notification notification) => throw new NotSupportedException();
}
