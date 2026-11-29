using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Threading.Tasks;
using GaiaProject.Core.DataAccess.Abstractions;
using GaiaProject.Core.Model;

namespace Rules.Test.Scenario
{
	/// <summary>
	/// The users behind GameManager's UserManager: a player's username is its id. A rule test never reads users
	/// otherwise, so every other member throws.
	/// </summary>
	public class NoUsers : IProvideUserData
	{
		public Task<string> GetUsername(string userId) => Task.FromResult(userId);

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
}
