using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;
using GaiaProject.Core.DataAccess.Abstractions;
using GaiaProject.Core.Model;
using Newtonsoft.Json.Linq;

namespace Endpoint.Test.Fakes
{
	/// <summary>
	/// User storage for a replay: the players of a recording's created line. Lookups behave like SupabaseUserDataProvider,
	/// notifications like its stubs.
	/// </summary>
	public class InMemoryUserData : IProvideUserData
	{
		private readonly List<User> _users;

		public InMemoryUserData()
		{
			_users = new List<User>();
		}

		/// <param name="players">The created line's players, parsed with dates as DateTimeOffset.</param>
		public InMemoryUserData(JArray players)
		{
			_users = players.Select(p => new User
			{
				Id = Guid.Parse((string)p["id"]!),
				Username = (string)p["username"]!,
				FirstName = (string)p["firstName"]!,
				MiddleName = (string)p["middleName"]!,
				LastName = (string)p["lastName"]!,
				Avatar = (string)p["avatar"]!,
				// The same instant as on the recording machine, whatever the offset it was written with
				MemberSince = p["createdAt"]!.Value<DateTimeOffset>().UtcDateTime,
			}).ToList();
		}

		public Task<User> GetUser(string id)
		{
			return Task.FromResult(Guid.TryParse(id, out var guid) ? _users.SingleOrDefault(u => u.Id == guid)! : null!);
		}

		public async Task<string> GetUsername(string userId)
		{
			return (await GetUser(userId))?.Username!;
		}

		public Task<long> CountUnreadNotifications(string userId) => Task.FromResult(0L);
		public Task<List<Notification>> GetUserNotifications(string userId, DateTime earlierThan, int pageSize) => Task.FromResult(new List<Notification>());
		public Task<List<Notification>> GetUserNotificationsByGame(string userId, string gameId) => Task.FromResult(new List<Notification>());
		public Task SetNotificationRead(string notificationId) => Task.CompletedTask;
		public Task SetNotificationsRead(IEnumerable<string> notificationIds) => Task.CompletedTask;
		public Task<string> CreateUserNotification(Notification notification) => Task.FromResult("notification.Id");

		public Task<User> GetUserByUsername(string username) => Task.FromResult(_users.SingleOrDefault(u => u.Username == username)!);
		public Task<User[]> GetUsers(Expression<Func<User, bool>> predicate) => Task.FromResult(_users.Where(predicate.Compile()).ToArray());
		public Task<User[]> GetAllUsers() => Task.FromResult(_users.ToArray());

		/// <summary>Replaces the users of this instance with copies of the other's; the two are independent afterwards.</summary>
		public void CopyFrom(InMemoryUserData other)
		{
			var copy = other._users.Select(u => new User
			{
				Id = u.Id,
				Username = u.Username,
				FirstName = u.FirstName,
				MiddleName = u.MiddleName,
				LastName = u.LastName,
				Avatar = u.Avatar,
				Birthdate = u.Birthdate,
				Email = u.Email,
				MemberSince = u.MemberSince,
			}).ToList();
			_users.Clear();
			_users.AddRange(copy);
		}
	}
}
