using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Board.Map;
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

		[Fact]
		public async Task InDevelopment_TheRobotsLostFleetSetupLaysItsMap()
		{
			// The setup the browser robot sends, factions included: they can be dictated only when dealt at random
			var setup = File.ReadAllText(Path.Combine(RepositoryRoot(), "scripts", "fixtures", "setups", "lost-fleet-2p.json")).Trim();
			var (gameData, response, _, body) = await Send("Development", $"\"setup\":{setup}", """
				,"expansion":1
				""", factionSelectionMode: 0);

			Assert.True(response == HttpStatusCode.OK, body);
			var map = (await gameData.GetAllGames(true, 0, 10)).Single().BoardState.Map;
			Assert.Equal(MapShape.LostFleet2P, map.Shape);
			// Each dictated face lies on the three spaces of its notch, N1 to N6
			var faces = JsonDocument.Parse(setup).RootElement.GetProperty("map").GetProperty("deepSpace").EnumerateArray().Select(f => f.GetString()).ToList();
			var notches = MapService.ShapeDataOf(MapShape.LostFleet2P).Notches;
			Assert.Equal(notches.Count, faces.Count);
			for (var n = 0; n < notches.Count; n++)
			{
				var spaces = notches[n].Select(p => (p.Row, p.Column)).Order();
				Assert.Equal(spaces, map.Hexes.Where(h => h.TileKind == TileKind.DeepSpace && h.SectorId == faces[n]).Select(h => (h.Row, h.Column)).Order());
			}
		}

		[Fact]
		public async Task InDevelopment_ShipPiecesWithoutEveryShipAreA400()
		{
			// The author's call 8: the pieces are dictated for every ship of the game or not at all
			var setup = JsonNode.Parse(File.ReadAllText(Path.Combine(RepositoryRoot(), "scripts", "fixtures", "setups", "lost-fleet-2p.json")))!.AsObject();
			var ships = setup["ships"]!.AsArray();
			ships.RemoveAt(ships.Count - 1);
			Assert.Equal(2, ships.Count);
			var (gameData, response, _, body) = await Send("Development", $"\"setup\":{setup.ToJsonString()}", """
				,"expansion":1
				""", factionSelectionMode: 0);

			Assert.Equal(HttpStatusCode.BadRequest, response);
			Assert.Contains("each spaceship of the game once", body);
			Assert.Equal(0, await gameData.CountAllGames(true));
		}

		[Fact]
		public async Task InDevelopment_AnExtensionTileThatIsNoAdvancedTileIsA400()
		{
			var setup = JsonNode.Parse(File.ReadAllText(Path.Combine(RepositoryRoot(), "scripts", "fixtures", "setups", "lost-fleet-2p.json")))!.AsObject();
			setup["extraAdvancedTile"] = 99;
			var (gameData, response, _, body) = await Send("Development", $"\"setup\":{setup.ToJsonString()}", """
				,"expansion":1
				""", factionSelectionMode: 0);

			Assert.Equal(HttpStatusCode.BadRequest, response);
			Assert.Contains("is not one of the game's advanced tech tiles", body);
			Assert.Equal(0, await gameData.CountAllGames(true));
		}

		[Fact]
		public async Task InDevelopment_ArtifactsNotOnePerPlayerAreA400()
		{
			// LF p.6: as many artifacts as players
			var setup = JsonNode.Parse(File.ReadAllText(Path.Combine(RepositoryRoot(), "scripts", "fixtures", "setups", "lost-fleet-2p.json")))!.AsObject();
			setup["artifacts"] = new JsonArray(1);
			var (gameData, response, _, body) = await Send("Development", $"\"setup\":{setup.ToJsonString()}", """
				,"expansion":1
				""", factionSelectionMode: 0);

			Assert.Equal(HttpStatusCode.BadRequest, response);
			Assert.Contains("exactly 2 artifacts", body);
			Assert.Equal(0, await gameData.CountAllGames(true));
		}

		[Fact]
		public async Task InDevelopment_ArtifactsInABaseGameAreA400()
		{
			var (gameData, response, body) = await Create("Development", """
				"setup":{"artifacts":[1,4]}
				""");

			Assert.Equal(HttpStatusCode.BadRequest, response);
			Assert.Contains("need a Lost Fleet game", body);
			Assert.Equal(0, await gameData.CountAllGames(true));
		}

		[Fact]
		public async Task InDevelopment_AnEconomyTileInABaseGameIsA400()
		{
			var (gameData, response, body) = await Create("Development", """
				"setup":{"economyTile":0}
				""");

			Assert.Equal(HttpStatusCode.BadRequest, response);
			Assert.Contains("needs a Lost Fleet game", body);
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
		private static async Task<(InMemoryGameData gameData, HttpStatusCode status, string? contentType, string body)> Send(string environment, string? setup, string extraOptions, int factionSelectionMode = 1)
		{
			var recording = Recording.Load("opening-2p");
			var (creator, other) = GamesTests.CreatorAndOther(recording);
			var gameData = new InMemoryGameData();
			using var app = new ReplayApplication(gameData, GamesTests.Users(recording), environment);
			using var client = app.CreateClient();
			var command = $$$"""{"playerIds":["{{{other}}}"],"options":{"factionSelectionMode":{{{factionSelectionMode}}},"turnOrderSelectionMode":0,"auction":false,"rotateSectorsInSetup":false,"mapShape":1,"startingVPs":10,"gameName":"dictated"{{{extraOptions}}}}{{{(setup == null ? "" : "," + setup)}}}}""";
			using var request = new HttpRequestMessage(HttpMethod.Post, "api/GaiaProject/CreateGame")
			{
				Content = new StringContent(command, Encoding.UTF8, "application/json"),
			};
			request.Headers.Add(TestAuthHandler.UserHeader, creator);
			using var response = await client.SendAsync(request);
			return (gameData, response.StatusCode, response.Content.Headers.ContentType?.MediaType, await response.Content.ReadAsStringAsync());
		}

		/// <summary>The folder that holds Backend/Backend.sln, found up from the build output.</summary>
		internal static string RepositoryRoot()
		{
			var folder = new DirectoryInfo(AppContext.BaseDirectory);
			while (folder != null && !File.Exists(Path.Combine(folder.FullName, "Backend", "Backend.sln")))
			{
				folder = folder.Parent;
			}
			return folder?.FullName ?? throw new InvalidOperationException($"no Backend/Backend.sln above {AppContext.BaseDirectory}");
		}
	}
}
