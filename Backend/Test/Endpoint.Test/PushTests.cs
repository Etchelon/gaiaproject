using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using GaiaProject.Endpoint.Hubs;
using GaiaProject.Server;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Endpoint.Test
{
	/// <summary>
	/// Live updates through the hub at hubs/gaia, against the server of TMarker: the two players of a recorded game join
	/// it, a move is made and rolled back, and every push a player receives is that player's Game/{id} view.
	/// </summary>
	public abstract class PushTestsBase<TMarker> where TMarker : class
	{
		private static readonly TimeSpan Wait = TimeSpan.FromSeconds(5);

		[Fact]
		public async Task JoinedPlayersAreToldOfEveryChange()
		{
			var recording = Recording.Load("opening-2p");
			using var app = ReplayTestsBase<TMarker>.Host(recording);
			using var http = app.CreateClient();
			var gameId = recording.GameId;
			var creator = (string)recording.Created["createdBy"]!;
			var other = ViewParityTests.Players(recording).Single(p => p != creator);

			await using var first = await PushClient.Connect(app, creator);
			await using var second = await PushClient.Connect(app, other);
			await first.Connection.InvokeAsync("JoinGame", gameId);
			Assert.Equal(new[] { creator }, await first.Next<string[]>("SetOnlineUsers"));
			await second.Connection.InvokeAsync("JoinGame", gameId);
			Assert.Equal(new[] { creator, other }, await second.Next<string[]>("SetOnlineUsers"));
			Assert.Equal(other, await first.Next<string>("UserJoinedGame"));

			// The walk's first move after "created" is refused on purpose: the first handled one changes the game
			var move = recording.Lines.Skip(1).First(l => (l["response"] as JObject)?["handled"]?.Value<bool>() == true);
			var (method, path, body) = ViewParityTests.RequestOf(recording, move, $"line {move["seq"]}");
			using (var response = await Send(http, method, path, (string)move["playerId"]!, body))
			{
				Assert.Equal(HttpStatusCode.OK, response.StatusCode);
			}
			await AssertPushedViews(http, gameId, "after the move", first, second);

			using (var response = await Send(http, HttpMethod.Get, $"api/GaiaProject/RollbackGameAtAction/{gameId}?actionId=1", creator, null))
			{
				Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
			}
			await AssertPushedViews(http, gameId, "after the rollback", first, second);

			await second.Connection.InvokeAsync("LeaveGame", gameId);
			Assert.Equal(other, await first.Next<string>("UserLeftGame"));
		}

		/// <summary>
		/// Each client's next GameStateChanged equals what Game/{id} gives that player, compared as the replay compares:
		/// the push is built from the game in memory, whose log timestamps differ in form from the stored ones.
		/// </summary>
		private static async Task AssertPushedViews(HttpClient http, string gameId, string where, params PushClient[] clients)
		{
			foreach (var client in clients)
			{
				var pushed = await client.Next<string>("GameStateChanged");
				using var response = await Send(http, HttpMethod.Get, $"api/GaiaProject/Game/{gameId}", client.PlayerId, null);
				Assert.Equal(HttpStatusCode.OK, response.StatusCode);
				var difference = JsonContract.FirstDifference(JsonContract.Parse(await response.Content.ReadAsStringAsync()), JsonContract.Parse(pushed));
				Assert.True(difference == null, $"{where}, push to {client.PlayerId}: {difference}");
			}
		}

		private static Task<HttpResponseMessage> Send(HttpClient http, HttpMethod method, string path, string asUser, string? body)
		{
			var request = new HttpRequestMessage(method, path);
			request.Headers.Add(TestAuthHandler.UserHeader, asUser);
			if (body != null)
			{
				request.Content = new StringContent(body, Encoding.UTF8, "application/json");
			}
			return http.SendAsync(request);
		}

		/// <summary>A SignalR client signed in as one player, long polling through the in-memory server; it keeps what it receives.</summary>
		private sealed class PushClient : IAsyncDisposable
		{
			private readonly Dictionary<string, Channel<object>> _received = new();

			public HubConnection Connection { get; }
			public string PlayerId { get; }

			private PushClient(HubConnection connection, string playerId)
			{
				Connection = connection;
				PlayerId = playerId;
			}

			public static async Task<PushClient> Connect(ReplayApplication<TMarker> app, string playerId)
			{
				var connection = new HubConnectionBuilder()
					.WithUrl(new Uri(app.Server.BaseAddress, "hubs/gaia"), HttpTransportType.LongPolling, options =>
					{
						options.HttpMessageHandlerFactory = _ => app.Server.CreateHandler();
						options.Headers[TestAuthHandler.UserHeader] = playerId;
					})
					.Build();
				var client = new PushClient(connection, playerId);
				client.Listen<string>("GameStateChanged");
				client.Listen<string[]>("SetOnlineUsers");
				client.Listen<string>("UserJoinedGame");
				client.Listen<string>("UserLeftGame");
				await connection.StartAsync();
				return client;
			}

			private void Listen<T>(string message)
			{
				var channel = Channel.CreateUnbounded<object>();
				_received[message] = channel;
				Connection.On<T>(message, value =>
				{
					channel.Writer.TryWrite(value!);
				});
			}

			/// <summary>The next message of that name, waited for up to 5 seconds.</summary>
			public async Task<T> Next<T>(string message)
			{
				using var timeout = new CancellationTokenSource(Wait);
				try
				{
					return (T)await _received[message].Reader.ReadAsync(timeout.Token);
				}
				catch (OperationCanceledException)
				{
					throw new TimeoutException($"{PlayerId} received no {message} within {Wait.TotalSeconds} seconds");
				}
			}

			public ValueTask DisposeAsync() => Connection.DisposeAsync();
		}
	}

	public class EndpointPushTests : PushTestsBase<GaiaHub>
	{
	}

	public class ServerPushTests : PushTestsBase<ServerAssembly>
	{
	}
}
