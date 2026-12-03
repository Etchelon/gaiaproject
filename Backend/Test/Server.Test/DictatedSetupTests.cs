using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Server.Test.Fakes;
using Xunit;

namespace Server.Test
{
	/// <summary>A create command may dictate the setup of a game, but only a server in its Development environment takes it.</summary>
	public class DictatedSetupTests
	{
		private const string Setup = """
			"setup":{"roundScoringTiles":[5,4,3,2,1,0],"finalScoringTiles":[1,0]}
			""";

		[Fact]
		public async Task InDevelopment_TheGameIsCreatedAsDictated()
		{
			var (gameData, response, body) = await Create("Development", Setup);

			Assert.True(response == HttpStatusCode.OK, body);
			var game = (await gameData.GetAllGames(true, 0, 10)).Single();
			var board = game.BoardState.ScoringBoard;
			Assert.Equal([5, 4, 3, 2, 1, 0], board.ScoringTiles.OrderBy(t => t.RoundNumber).Select(t => (int)t.Id));
			Assert.Equal(1, (int)board.FinalScoring1.Id);
			Assert.Equal(0, (int)board.FinalScoring2.Id);
		}

		[Fact]
		public async Task InDevelopment_AnIllegalSetupIsA400WithItsReason()
		{
			var (gameData, response, body) = await Create("Development", """
				"setup":{"finalScoringTiles":[1,1]}
				""");

			Assert.Equal(HttpStatusCode.BadRequest, response);
			Assert.Contains("twice", body);
			Assert.Equal(0, await gameData.CountAllGames(true));
		}

		[Fact]
		public async Task InDevelopment_ASetupForAnUnknownExpansionIsA400()
		{
			var (gameData, response, contentType, body) = await Send("Development", """
				"setup":{"finalScoringTiles":[1,0]}
				""", """
				,"expansion":7
				""");

			Assert.Equal(HttpStatusCode.BadRequest, response);
			Assert.Equal("text/plain", contentType);
			Assert.Contains("Unknown expansion.", body);
			Assert.Equal(0, await gameData.CountAllGames(true));
		}

		[Theory]
		[InlineData("""
			"setup":{"finalScoringTiles":[1,0]}
			""")]
		[InlineData("""
			"setup":{}
			""")]
		public async Task OutsideDevelopment_AnySetupIsRefused(string setup)
		{
			var (gameData, response, body) = await Create("Production", setup);

			Assert.Equal(HttpStatusCode.BadRequest, response);
			Assert.Equal("A dictated setup is only accepted in development.", body);
			Assert.Equal(0, await gameData.CountAllGames(true));
		}

		[Fact]
		public async Task OutsideDevelopment_ACommandWithoutASetupCreatesTheGame()
		{
			var (gameData, response, body) = await Create("Production", null);

			Assert.True(response == HttpStatusCode.OK, body);
			Assert.Equal(1, await gameData.CountAllGames(true));
		}

		private static async Task<(InMemoryGameData gameData, HttpStatusCode status, string body)> Create(string environment, string? setup)
		{
			var (gameData, status, _, body) = await Send(environment, setup, "");
			return (gameData, status, body);
		}

		/// <summary>The extra options are appended to the command's options as written.</summary>
		private static async Task<(InMemoryGameData gameData, HttpStatusCode status, string? contentType, string body)> Send(string environment, string? setup, string extraOptions)
		{
			var recording = Recording.Load("opening-2p");
			var (creator, other) = GamesTests.CreatorAndOther(recording);
			var gameData = new InMemoryGameData();
			using var app = new ReplayApplication(gameData, GamesTests.Users(recording), environment);
			using var client = app.CreateClient();
			var command = $$$"""{"playerIds":["{{{other}}}"],"options":{"factionSelectionMode":1,"turnOrderSelectionMode":0,"auction":false,"rotateSectorsInSetup":false,"mapShape":1,"startingVPs":10,"gameName":"dictated"{{{extraOptions}}}}{{{(setup == null ? "" : "," + setup)}}}}""";
			using var request = new HttpRequestMessage(HttpMethod.Post, "api/GaiaProject/CreateGame")
			{
				Content = new StringContent(command, Encoding.UTF8, "application/json"),
			};
			request.Headers.Add(TestAuthHandler.UserHeader, creator);
			using var response = await client.SendAsync(request);
			return (gameData, response.StatusCode, response.Content.Headers.ContentType?.MediaType, await response.Content.ReadAsStringAsync());
		}
	}
}
