using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using GaiaProject.Engine.DataAccess.Abstractions;
using GaiaProject.Engine.Model;
using GaiaProject.Server;
using GaiaProject.Server.Games;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Endpoint.Test
{
	/// <summary>
	/// When the new server announces a change (spec, "Live updates"): after a handled action, after a rollback, and after
	/// CreateGame when the first active player is not the creator; never after a refused action or a delete. A failed
	/// announcement does not fail the request.
	/// </summary>
	public class AnnouncementTests
	{
		private const string Games = "api/GaiaProject";

		[Fact]
		public async Task AHandledActionAnnouncesOnceARefusedOneDoesNot()
		{
			var recording = Recording.Load("opening-2p");
			var announcer = new RecordingAnnouncer();
			using var app = Host(recording, announcer);
			using var http = app.CreateClient();

			// The walk's first move after "created" is refused on purpose
			var refused = recording.Lines[1];
			Assert.False((bool)refused["response"]!["handled"]!);
			await Post(http, recording, refused);
			Assert.Empty(announcer.Games);

			await Post(http, recording, FirstHandledMove(recording));
			Assert.Equal(recording.GameId, Assert.Single(announcer.Games).Id);
		}

		[Fact]
		public async Task ARollbackAnnouncesADeleteDoesNot()
		{
			var recording = Recording.Load("opening-2p");
			var announcer = new RecordingAnnouncer();
			using var app = Host(recording, announcer);
			using var http = app.CreateClient();
			var creator = (string)recording.Created["createdBy"]!;
			await Post(http, recording, FirstHandledMove(recording));

			using (var response = await Send(http, HttpMethod.Get, $"{Games}/RollbackGameAtAction/{recording.GameId}?actionId=1", creator))
			{
				Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
			}
			Assert.Equal(2, announcer.Games.Count);

			using (var response = await Send(http, HttpMethod.Delete, $"{Games}/DeleteGame/{recording.GameId}", creator))
			{
				Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
			}
			Assert.Equal(2, announcer.Games.Count);
		}

		/// <summary>
		/// The first active player is drawn at random (turn order Random), so games are created until both cases have
		/// been seen: each creation announces exactly when the stored game's active player is not the creator.
		/// </summary>
		[Fact]
		public async Task CreateGameAnnouncesOnlyWhenTheFirstActivePlayerIsNotTheCreator()
		{
			var recording = Recording.Load("opening-2p");
			var announcer = new RecordingAnnouncer();
			using var app = Host(recording, announcer);
			using var http = app.CreateClient();
			var gameData = app.Services.GetRequiredService<IProvideGameData>();
			var creator = (string)recording.Created["createdBy"]!;
			var other = ViewParityTests.Players(recording).Single(p => p != creator);
			var command = $$$"""{"playerIds":["{{{other}}}"],"options":{"factionSelectionMode":1,"turnOrderSelectionMode":0,"auction":false,"rotateSectorsInSetup":false,"mapShape":1,"startingVPs":10,"gameName":"announcements"}}""";

			bool sawCreatorFirst = false, sawOtherFirst = false;
			for (var attempt = 0; attempt < 50 && !(sawCreatorFirst && sawOtherFirst); attempt++)
			{
				var before = announcer.Games.Count;
				using var response = await Send(http, HttpMethod.Post, $"{Games}/CreateGame", creator, command);
				Assert.Equal(HttpStatusCode.OK, response.StatusCode);
				var game = await gameData.GetGame(await response.Content.ReadAsStringAsync());
				var creatorFirst = game.ActivePlayerId == creator;
				Assert.Equal(creatorFirst ? before : before + 1, announcer.Games.Count);
				sawCreatorFirst |= creatorFirst;
				sawOtherFirst |= !creatorFirst;
			}
			Assert.True(sawCreatorFirst && sawOtherFirst, "50 games created without seeing both first players");
		}

		/// <summary>The move is stored and answered as handled whether the announcer throws at once or fails later.</summary>
		[Theory]
		[InlineData(true)]
		[InlineData(false)]
		public async Task AFailedAnnouncementDoesNotFailTheMove(bool throwsAtOnce)
		{
			var recording = Recording.Load("opening-2p");
			using var app = Host(recording, new FailingAnnouncer(throwsAtOnce));
			using var http = app.CreateClient();
			var move = FirstHandledMove(recording);

			using var response = await Post(http, recording, move);
			Assert.True((bool)JObject.Parse(await response.Content.ReadAsStringAsync())["handled"]!);
			var stored = await app.Services.GetRequiredService<IProvideGameData>().GetGame(recording.GameId);
			Assert.Single(stored.Actions);
		}

		private static WebApplicationFactory<ServerAssembly> Host(Recording recording, IGameAnnouncer announcer)
		{
			return ReplayTestsBase<ServerAssembly>.Host(recording).WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
			{
				services.RemoveAll<IGameAnnouncer>();
				services.AddSingleton(announcer);
			}));
		}

		private static JObject FirstHandledMove(Recording recording)
		{
			return recording.Lines.Skip(1).First(l => (l["response"] as JObject)?["handled"]?.Value<bool>() == true);
		}

		/// <summary>Sends a recorded action line as its player; it must answer 200.</summary>
		private static async Task<HttpResponseMessage> Post(HttpClient http, Recording recording, JObject line)
		{
			var (method, path, body) = ViewParityTests.RequestOf(recording, line, $"line {line["seq"]}");
			var response = await Send(http, method, path, (string)line["playerId"]!, body);
			Assert.Equal(HttpStatusCode.OK, response.StatusCode);
			return response;
		}

		private static Task<HttpResponseMessage> Send(HttpClient http, HttpMethod method, string path, string asUser, string? body = null)
		{
			var request = new HttpRequestMessage(method, path);
			request.Headers.Add(TestAuthHandler.UserHeader, asUser);
			if (body != null)
			{
				request.Content = new StringContent(body, Encoding.UTF8, "application/json");
			}
			return http.SendAsync(request);
		}

		private sealed class RecordingAnnouncer : IGameAnnouncer
		{
			public ConcurrentQueue<GaiaProjectGame> Games { get; } = new();

			public Task GameChanged(GaiaProjectGame game)
			{
				Games.Enqueue(game);
				return Task.CompletedTask;
			}
		}

		private sealed class FailingAnnouncer(bool throwsAtOnce) : IGameAnnouncer
		{
			public Task GameChanged(GaiaProjectGame game)
			{
				var failure = new InvalidOperationException("the announcement failed");
				return throwsAtOnce ? throw failure : Task.FromException(failure);
			}
		}
	}
}
