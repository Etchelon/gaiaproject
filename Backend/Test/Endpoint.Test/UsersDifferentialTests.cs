using System;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Endpoint.Test.Fakes;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Endpoint.Test
{
	/// <summary>
	/// The api/Users routes answer the same on the old and the new server, for the two players of a recording (who have
	/// profiles), a user of another recording (signed in, no profile) and an anonymous visitor; each answer kept as a snapshot.
	/// </summary>
	public class UsersDifferentialTests : IClassFixture<UsersDifferentialTests.Servers>
	{
		private static readonly JArray Players = (JArray)Recording.Load("opening-2p").Created["players"]!;
		private static readonly string First = (string)Players[0]["id"]!;
		private static readonly string Second = (string)Players[1]["id"]!;
		private static readonly string NoProfile = (string)Recording.Load("full-2p-basic").Created["players"]![0]!["id"]!;

		/// <summary>One pair of servers for every case: the users routes change nothing the fakes hold.</summary>
		public sealed class Servers : IDisposable
		{
			public TwoServers Both { get; } = new(new InMemoryGameData(), new InMemoryUserData(Players))
			{
				Snapshots = new Snapshots("UsersDifferentialTests", Snapshots.Built("no games; the profiles of the two players of opening-2p", wallClockWritten: false), numbered: false),
			};

			public void Dispose() => Both.Dispose();
		}

		private readonly TwoServers _servers;

		public UsersDifferentialTests(Servers servers)
		{
			_servers = servers.Both;
		}

		public static TheoryData<string, string, string> Cases()
		{
			// Both players' usernames end with the same suffix (bobzmtgii, alicezmtgii)
			var secondUsername = (string)Players[1]["username"]!;
			var shared = secondUsername[^6..];
			var routes = new (string method, string path)[]
			{
				("GET", $"api/Users/Get/{First}"),
				("GET", $"api/Users/Get/{Second}"),
				("GET", $"api/Users/Get/{NoProfile}"),
				("GET", "api/Users/Search/a"),
				("GET", $"api/Users/Search/{Uri.EscapeDataString(SwapCase(secondUsername[..4]))}"),
				("GET", $"api/Users/Search/{Uri.EscapeDataString(SwapCase(shared))}"),
				("GET", $"api/Users/Search/{Uri.EscapeDataString(SwapCase(shared))}?includeSelf=true"),
				("GET", "api/Users/Search/%28%25*"),
				("GET", "api/Users/CountUnreadNotifications"),
				("GET", "api/Users/GetUserNotifications?earlierThan=2026-11-28T12:00:00.000Z"),
				("GET", "api/Users/GetUserNotifications?earlierThan=2026-11-28T12:00:00.000Z&alsoUnread=true"),
				("GET", "api/Users/GetUserNotifications"),
				("PUT", "api/Users/SetNotificationRead/6745a1b2c3d4e5f601234567"),
			};
			var data = new TheoryData<string, string, string>();
			foreach (var (method, path) in routes)
			{
				foreach (var user in new[] { "first", "noProfile", "anonymous" })
				{
					data.Add(method, path, user);
				}
			}
			return data;
		}

		[Theory]
		[MemberData(nameof(Cases))]
		public async Task AnswersTheSame(string method, string path, string user)
		{
			var asUser = user switch
			{
				"first" => First,
				"noProfile" => NoProfile,
				_ => null,
			};
			var label = $"{method} {path.Replace(First, "first").Replace(Second, "second").Replace(NoProfile, "noProfile")} as {user}";
			await _servers.AssertSame(new HttpMethod(method), path, asUser, context: label);
		}

		private static string SwapCase(string text)
		{
			return string.Concat(text.Select(c => char.IsUpper(c) ? char.ToLowerInvariant(c) : char.ToUpperInvariant(c)));
		}
	}
}
