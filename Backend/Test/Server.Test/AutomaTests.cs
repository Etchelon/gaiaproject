using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Board;
using GaiaProject.Server.Games.Views;
using Newtonsoft.Json.Linq;
using Server.Test.Fakes;
using Xunit;

namespace Server.Test
{
	/// <summary>
	/// A solo game against the Automa through the routes: its seat shown in the game view (the panel's cards, never the
	/// decks), the game lists and the resolver showing it without a profile, and the Automa's two actions refused when posted.
	/// </summary>
	public class AutomaTests : IAsyncLifetime
	{
		private const string Games = "api/GaiaProject";
		private const string Stranger = "00000000-0000-4000-8000-00000000c0de";
		/// <summary>Taklons (3) at Ultoma (3); the person picks a faction in turn order.</summary>
		private const string SoloCommand = """{"playerIds":[],"options":{"gameName":"solo","factionSelectionMode":1,"turnOrderSelectionMode":0,"auction":false,"rotateSectorsInSetup":false,"mapShape":2,"startingVPs":10,"automa":{"faction":3,"difficulty":3}}}""";

		private readonly Recording recording = Recording.Load("opening-2p");
		private SnapshotServer server = null!;
		private string creator = null!;
		private string gameId = null!;
		private string slug = null!;

		public async Task InitializeAsync()
		{
			server = new SnapshotServer(new InMemoryGameData(), new InMemoryUserData((JArray)recording.Created["players"]!));
			creator = recording.Players[0];
			using var created = await server.Send(HttpMethod.Post, $"{Games}/CreateGame", creator, SoloCommand);
			var body = await created.Content.ReadAsStringAsync();
			Assert.True(created.StatusCode == HttpStatusCode.OK, $"CreateGame: {(int)created.StatusCode} {body}");
			var answer = JsonContract.Parse(body);
			gameId = (string)answer["id"]!;
			slug = (string)answer["slug"]!;
		}

		public Task DisposeAsync()
		{
			server.Dispose();
			return Task.CompletedTask;
		}

		[Theory]
		[InlineData(31)]
		[InlineData(32)]
		public async Task APostedAutomaActionIsABadRequest(int type)
		{
			using var response = await server.Send(HttpMethod.Post, $"{Games}/Action/{gameId}", creator, $$"""{"Type":{{type}}}""");
			Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
			Assert.Equal("The Automa's moves are played by the server.", await response.Content.ReadAsStringAsync());
		}

		[Fact]
		public async Task NoOtherPlayerAndNoAutomaIsStillRefused()
		{
			using var response = await server.Send(HttpMethod.Post, $"{Games}/CreateGame", creator, """{"playerIds":[],"options":{"gameName":"x"}}""");
			Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
		}

		[Fact]
		public async Task ASoloGameIsCreatedAndShowsTheAutomasSeat()
		{
			Assert.Matches("^[0-9a-f]{24}$", gameId);
			Assert.False(string.IsNullOrEmpty(slug));
			var (view, body) = await View($"{Games}/Game/{gameId}", creator);
			var players = (JArray)view["players"]!;

			var automa = players.Single(p => (string)p["id"]! == "Automa");
			Assert.Equal(new[] { "actionCard", "cardsLeft", "difficulty", "discard", "supportCard" },
				((JObject)automa["automa"]!).Properties().Select(p => p.Name).OrderBy(n => n));
			Assert.Equal((3, 9), ((int)automa["automa"]!["difficulty"]!, (int)automa["automa"]!["cardsLeft"]!));
			Assert.Equal(JTokenType.Null, automa["automa"]!["actionCard"]!.Type);
			Assert.Equal(JTokenType.Null, automa["automa"]!["supportCard"]!.Type);
			// The key is absent for the person, not null
			Assert.Null(players.Single(p => (string)p["id"]! == creator)["automa"]);
			Assert.DoesNotContain("decks", body, StringComparison.OrdinalIgnoreCase);
			Assert.DoesNotContain("setupCards", body, StringComparison.OrdinalIgnoreCase);
		}

		[Fact]
		public async Task TheAutomaStartsAtItsLevelsVictoryPoints()
		{
			// The same command at Ultoma, as a Lost Fleet game
			var lostFleetCommand = SoloCommand.Replace("\"startingVPs\":10,", "\"startingVPs\":10,\"expansion\":1,");
			Assert.NotEqual(SoloCommand, lostFleetCommand);
			using var created = await server.Send(HttpMethod.Post, $"{Games}/CreateGame", creator, lostFleetCommand);
			var body = await created.Content.ReadAsStringAsync();
			Assert.True(created.StatusCode == HttpStatusCode.OK, $"CreateGame: {(int)created.StatusCode} {body}");
			var lostFleetId = (string)JsonContract.Parse(body)["id"]!;

			// Automa spec §1: 10 VP in a base game; LF p.12: 25 VP at Ultoma in a Lost Fleet game
			Assert.Equal(10, await AutomaPoints(gameId));
			Assert.Equal(25, await AutomaPoints(lostFleetId));
		}

		[Fact]
		public async Task SoloGameIsViewableByEveryone()
		{
			await View($"{Games}/Game/{gameId}", null);
			await View($"{Games}/Game/{gameId}", Stranger);
			var (bySlug, _) = await View($"{Games}/GameBySlug/{slug}", null);
			Assert.Equal(gameId, (string)bySlug["id"]!);

			var (allGames, _) = await View($"{Games}/AllGames?kind=active", null);
			AssertAutomaEntry(allGames["items"]!.Single(g => (string)g["id"]! == gameId));
			var (userGames, _) = await View($"{Games}/UserGames?kind=active", creator);
			AssertAutomaEntry(userGames.Single(g => (string)g["id"]! == gameId));
		}

		[Fact]
		public async Task ThePersonPlaysOnThroughTheRoute()
		{
			using (var response = await server.Send(HttpMethod.Post, $"{Games}/Action/{gameId}", creator, $$"""{"Type":1,"Race":{{(int)Race.Terrans}}}"""))
			{
				var body = await response.Content.ReadAsStringAsync();
				Assert.True(response.StatusCode == HttpStatusCode.OK && (bool)JsonContract.Parse(body)["handled"]!, $"SelectRace: {(int)response.StatusCode} {body}");
			}

			var (view, _) = await View($"{Games}/Game/{gameId}", creator);
			Assert.Equal(creator, (string)view["activePlayer"]!["id"]!);
		}

		[Fact]
		public async Task TheResolverOffersTheAutomaNothing()
		{
			var game = await server.GameData.GetGame(gameId);
			Assert.Empty(game.PendingDecisions);
			foreach (var player in game.Players)
			{
				player.Actions.IsCurrentPlayer = player.IsAutoma;
			}

			var active = new ActivePlayerResolver().Resolve(game, creator);

			Assert.NotNull(active);
			Assert.Equal("Automa", active.Id);
			Assert.Equal("Automa", active.Username);
			Assert.Equal(Race.Taklons, active.RaceId);
			Assert.Equal("Automa is playing", active.Reason);
			Assert.Empty(active.AvailableActions);
		}

		[Fact]
		public async Task TheAutomasCardsAndBuildingsAreShown()
		{
			var game = await server.GameData.GetGame(gameId);
			var automaPlayer = game.Players.Single(p => p.IsAutoma);
			var deck = automaPlayer.Automa.Decks[0].Cards;
			automaPlayer.Automa.Decks[0].Cards = new[] { 4, 8 }.Concat(deck.Where(c => c != 4 && c != 8)).ToList();
			automaPlayer.Automa.Drawn = 2;
			var hex = game.BoardState.Map.Hexes.First(h => h.PlanetType == PlanetType.Swamp && !h.Buildings.Any());
			hex.Buildings.Add(Building.Factory.Create(BuildingType.Mine, automaPlayer, hex.Id, PlanetType.Swamp));
			await server.GameData.SaveGame(game);

			var (view, _) = await View($"{Games}/Game/{gameId}", creator);

			var automa = ((JArray)view["players"]!).Single(p => (string)p["id"]! == "Automa");
			Assert.Equal((8, "Build a mine · 3 VP"), ((int)automa["automa"]!["actionCard"]!["number"]!, (string)automa["automa"]!["actionCard"]!["text"]!));
			Assert.Equal((4, "range 2 · dir left · 4 left"), ((int)automa["automa"]!["supportCard"]!["number"]!, (string)automa["automa"]!["supportCard"]!["text"]!));
			Assert.Empty((JArray)automa["automa"]!["discard"]!);
			var shownHex = view["boardState"]!["map"]!["sectors"]!.SelectMany(s => s["hexes"]!).Single(h => (string)h["id"]! == hex.Id);
			Assert.Equal("Automa", (string)shownHex["building"]!["username"]!);
		}

		/// <summary>A game list's entry for the solo game: the Automa is listed with no avatar.</summary>
		private static void AssertAutomaEntry(JToken game)
		{
			var automa = (JObject)game["players"]!.Single(p => (string)p["id"]! == "Automa");
			Assert.Equal("Automa", (string)automa["username"]!);
			Assert.True(automa.TryGetValue("avatarUrl", out var avatar) && avatar.Type == JTokenType.Null, $"avatarUrl: {avatar}");
		}

		/// <summary>The Automa's points in the game's view.</summary>
		private async Task<int> AutomaPoints(string id)
		{
			var (view, _) = await View($"{Games}/Game/{id}", creator);
			return (int)((JArray)view["players"]!).Single(p => (string)p["id"]! == "Automa")["state"]!["points"]!;
		}

		/// <summary>GETs the path, which must answer 200; its body parsed and as text.</summary>
		private async Task<(JToken view, string body)> View(string path, string? asUser)
		{
			using var response = await server.Send(HttpMethod.Get, path, asUser);
			var body = await response.Content.ReadAsStringAsync();
			Assert.True(response.StatusCode == HttpStatusCode.OK, $"{path} as {asUser ?? "anonymous"}: {(int)response.StatusCode} {body}");
			return (JsonContract.Parse(body), body);
		}
	}
}
