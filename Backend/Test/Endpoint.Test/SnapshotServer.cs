using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Endpoint.Test.Fakes;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Endpoint.Test
{
	/// <summary>
	/// The server (Backend/Server) in memory on its own fakes, loaded with the given content: a request is sent to it and
	/// its answer checked against a snapshot file (see Snapshots).
	/// </summary>
	public sealed class SnapshotServer : IDisposable
	{
		/// <summary>A signed-in user who plays in no recorded game and has no profile.</summary>
		private const string StrangerId = "00000000-0000-4000-8000-00000000c0de";

		private readonly ReplayApplication _app;
		private readonly HttpClient _client;

		public InMemoryGameData GameData { get; } = new();
		public InMemoryUserData UserData { get; } = new();

		/// <summary>Where AssertSnapshot finds the answers; it must be set before AssertSnapshot is called.</summary>
		public Snapshots? Snapshots { get; set; }

		/// <param name="gameData">Copied into the server's game storage.</param>
		/// <param name="userData">Copied into the server's user storage.</param>
		public SnapshotServer(InMemoryGameData gameData, InMemoryUserData userData)
		{
			GameData.CopyFrom(gameData);
			UserData.CopyFrom(userData);
			_app = new ReplayApplication(GameData, UserData);
			_client = _app.CreateClient();
		}

		/// <summary>Sends a request, its answer checked by the caller.</summary>
		/// <param name="asUser">The signed-in user's id; null sends the request anonymously.</param>
		/// <param name="body">Sent as JSON: a string as it is, anything else serialized.</param>
		public Task<HttpResponseMessage> Send(HttpMethod method, string path, string? asUser, object? body = null)
		{
			return _client.SendAsync(Request(method, path, asUser, body));
		}

		/// <summary>Sends the request and fails unless the answer is the one its file in Snapshots holds.</summary>
		/// <param name="context">Says where in a test the request was sent; names the snapshot file.</param>
		/// <param name="bodyNotStored">Why the snapshot does not keep the body, when it differs per run.</param>
		/// <returns>The server's status.</returns>
		public async Task<HttpStatusCode> AssertSnapshot(HttpMethod method, string path, string? asUser, object? body = null, string? context = null,
			string? bodyNotStored = null)
		{
			var snapshots = Snapshots ?? throw new InvalidOperationException("AssertSnapshot needs Snapshots");
			using var response = await Send(method, path, asUser, body);
			var label = context ?? $"{method} {path} as {asUser ?? "anonymous"}";
			snapshots.Check(method, path, asUser, Json(body), label, response, await response.Content.ReadAsStringAsync(), bodyNotStored);
			return response.StatusCode;
		}

		/// <summary>
		/// Walks the recording on a server loaded with its created game and calls check after the created line and after
		/// every later line.
		/// </summary>
		internal static async Task Replay(Recording recording, Func<SnapshotServer, int, string, Task> check)
		{
			var created = recording.Created;
			var gameData = new InMemoryGameData();
			gameData.Add(recording.GameId, (string)created["gameDocument"]!, (string)created["initialStateDocument"]!);
			using var server = new SnapshotServer(gameData, new InMemoryUserData((JArray)created["players"]!));
			await check(server, 0, $"{recording.Name} line {created["seq"]}");

			for (var index = 1; index < recording.Lines.Count; index++)
			{
				var line = recording.Lines[index];
				var where = $"{recording.Name} line {line["seq"]}";
				var (method, path, body) = recording.RequestOf(line, where);
				using (var response = await server.Send(method, path, (string)line["playerId"]!, body))
				{
					// The server must walk the recorded game, or the states checked are not the recorded ones
					Assert.True((int)response.StatusCode == (int)line["status"]!, $"{where}: status {(int)response.StatusCode}, recorded {line["status"]}");
				}
				await check(server, index, where);
			}
		}

		/// <summary>The text with each player's id written as player1, player2... in the order given: names a snapshot.</summary>
		internal static string Label(string text, string[] players)
		{
			return players.Select((p, i) => (p, i)).Aggregate(text, (label, player) => label.Replace(player.p, $"player{player.i + 1}"));
		}

		/// <summary>Each player, a signed-in stranger and, when asked, an anonymous visitor (no user).</summary>
		internal static IEnumerable<(string viewer, string? asUser)> Viewers(string[] players, bool anonymous)
		{
			var viewers = players.Select(p => (p, (string?)p)).Append(("stranger", StrangerId));
			return anonymous ? viewers.Append(("anonymous", null)) : viewers;
		}

		private static HttpRequestMessage Request(HttpMethod method, string path, string? asUser, object? body)
		{
			var request = new HttpRequestMessage(method, path);
			if (asUser != null)
			{
				request.Headers.Add(TestAuthHandler.UserHeader, asUser);
			}
			if (body != null)
			{
				request.Content = new StringContent(Json(body)!, Encoding.UTF8, "application/json");
			}
			return request;
		}

		/// <summary>A request body as sent: a string as it is, anything else serialized.</summary>
		private static string? Json(object? body) => body == null ? null : body as string ?? JsonConvert.SerializeObject(body);

		public void Dispose()
		{
			_client.Dispose();
			_app.Dispose();
		}
	}
}
