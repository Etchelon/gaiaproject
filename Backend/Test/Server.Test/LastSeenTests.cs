using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Server.Test
{
	/// <summary>
	/// LastSeen/{gameId} and MarkSeen/{gameId}: the last move of a game each player has seen, on the opening of a
	/// two-player game (and the end of a full one).
	/// </summary>
	public class LastSeenTests
	{
		private const string Games = "api/GaiaProject";
		private const string Stranger = "00000000-0000-4000-8000-0000000057a9";

		private static async Task<(SnapshotServer server, string gameId, string player, int latest)> Open(string name = "opening-2p")
		{
			var recording = Recording.Load(name);
			var server = new SnapshotServer(await GamesTests.LastStorage(recording), GamesTests.Users(recording));
			var (creator, _) = GamesTests.CreatorAndOther(recording);
			var game = await server.GameData.GetGame(recording.GameId);
			return (server, recording.GameId, creator, game.LatestActionId!.Value);
		}

		private static async Task<int?> Seen(SnapshotServer server, string gameId, string? user)
		{
			using var response = await server.Send(HttpMethod.Get, $"{Games}/LastSeen/{gameId}", user);
			Assert.Equal(HttpStatusCode.OK, response.StatusCode);
			var id = JObject.Parse(await response.Content.ReadAsStringAsync())["actionId"]!;
			return id.Type == JTokenType.Null ? null : (int)id;
		}

		private static async Task<HttpResponseMessage> Mark(SnapshotServer server, string gameId, string? user, string body) =>
			await server.Send(HttpMethod.Post, $"{Games}/MarkSeen/{gameId}", user, body);

		[Fact]
		public async Task NothingSeenYetIsNull()
		{
			var (server, gameId, player, _) = await Open();
			using var _s = server;
			using var response = await server.Send(HttpMethod.Get, $"{Games}/LastSeen/{gameId}", player);

			Assert.Equal(HttpStatusCode.OK, response.StatusCode);
			Assert.Equal("""{"actionId":null}""", (await response.Content.ReadAsStringAsync()).Replace(" ", ""));
		}

		[Fact]
		public async Task MarkSeenIsReadBack()
		{
			var (server, gameId, player, latest) = await Open();
			using var _s = server;

			using var response = await Mark(server, gameId, player, $$"""{"actionId":{{latest - 1}}}""");

			Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
			Assert.Equal(latest - 1, await Seen(server, gameId, player));
		}

		[Fact]
		public async Task ALowerIdIsIgnored()
		{
			var (server, gameId, player, latest) = await Open();
			using var _s = server;

			(await Mark(server, gameId, player, $$"""{"actionId":{{latest}}}""")).Dispose();
			using var response = await Mark(server, gameId, player, $$"""{"actionId":{{latest - 2}}}""");

			Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
			Assert.Equal(latest, await Seen(server, gameId, player));
		}

		[Fact]
		public async Task AnIdAboveTheLatestIsClamped()
		{
			var (server, gameId, player, latest) = await Open();
			using var _s = server;

			(await Mark(server, gameId, player, $$"""{"actionId":{{latest + 50}}}""")).Dispose();

			Assert.Equal(latest, await Seen(server, gameId, player));
		}

		[Fact]
		public async Task ZeroIsRefused()
		{
			var (server, gameId, player, _) = await Open();
			using var _s = server;

			foreach (var body in new[] { """{"actionId":0}""", """{"actionId":-3}""", """{"actionId":null}""", "{}" })
			{
				using var response = await Mark(server, gameId, player, body);
				Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
				Assert.Equal("\"Action Id must be greater than 0\"", await response.Content.ReadAsStringAsync());
			}
			Assert.Null(await Seen(server, gameId, player));
		}

		[Fact]
		public async Task ASpectatorIsRefusedAndSeesNull()
		{
			var (server, gameId, _, latest) = await Open();
			using var _s = server;

			using var response = await Mark(server, gameId, Stranger, $$"""{"actionId":{{latest}}}""");

			Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
			Assert.Equal("\"Only the players of the game can mark its moves as seen.\"", await response.Content.ReadAsStringAsync());
			Assert.Null(await Seen(server, gameId, Stranger));
		}

		[Fact]
		public async Task AnUnknownGameIs404()
		{
			var (server, _, player, _) = await Open();
			using var _s = server;

			using var read = await server.Send(HttpMethod.Get, $"{Games}/LastSeen/ffffffffffffffffffffffff", player);
			using var write = await Mark(server, "ffffffffffffffffffffffff", player, """{"actionId":1}""");

			Assert.Equal(HttpStatusCode.NotFound, read.StatusCode);
			Assert.Equal(HttpStatusCode.NotFound, write.StatusCode);
		}

		[Fact]
		public async Task AnonymousIs401()
		{
			var (server, gameId, _, _) = await Open();
			using var _s = server;

			using var read = await server.Send(HttpMethod.Get, $"{Games}/LastSeen/{gameId}", null);
			using var write = await Mark(server, gameId, null, """{"actionId":1}""");

			Assert.Equal(HttpStatusCode.Unauthorized, read.StatusCode);
			Assert.Equal(HttpStatusCode.Unauthorized, write.StatusCode);
		}

		[Fact]
		public async Task RollbackClampsLastSeen()
		{
			var (server, gameId, player, latest) = await Open();
			using var _s = server;
			(await Mark(server, gameId, player, $$"""{"actionId":{{latest}}}""")).Dispose();

			using var rollback = await server.Send(HttpMethod.Get, $"{Games}/RollbackGameAtAction/{gameId}?actionId=2", player);

			Assert.Equal(HttpStatusCode.NoContent, rollback.StatusCode);
			var after = (await server.GameData.GetGame(gameId)).LatestActionId!.Value;
			Assert.True(after <= 3 && after < latest, $"latest {latest}, after the rollback {after}");
			Assert.Equal(after, await Seen(server, gameId, player));
		}

		[Fact]
		public async Task AnEndedGameIsAccepted()
		{
			var (server, gameId, player, _) = await Open("full-2p-basic");
			using var _s = server;

			using var response = await Mark(server, gameId, player, """{"actionId":1}""");

			Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
			Assert.Equal(1, await Seen(server, gameId, player));
		}
	}
}
