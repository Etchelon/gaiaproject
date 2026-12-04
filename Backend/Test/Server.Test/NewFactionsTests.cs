using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model;
using Newtonsoft.Json.Linq;
using Server.Test.Fakes;
using Xunit;

namespace Server.Test
{
	/// <summary>
	/// The four new factions of The Lost Fleet through the routes (LF p.8, p.13): the starting structure offered on the
	/// faction's starting planet type and placed, the Moweyds' shuttle on the T F Mars, the three-step planet types shown for
	/// the Moweyds and the Tinkeroids only, and no new faction offered where factions are chosen. Each game is created from a
	/// robot fixture with its keys changed, and the setup is left to each test.
	/// </summary>
	public class NewFactionsTests : IAsyncLifetime
	{
		private const string Games = "api/GaiaProject";
		private const string TwoPlayerOptions = "\"factionSelectionMode\":0,\"turnOrderSelectionMode\":1,\"auction\":false,\"rotateSectorsInSetup\":false,\"mapShape\":1,\"startingVPs\":10";
		private const string LostFleet = ",\"expansion\":1";

		private readonly Recording users = Recording.Load("opening-2p");
		private SnapshotServer server = null!;
		private string gameId = null!;

		public Task InitializeAsync()
		{
			server = new SnapshotServer(new InMemoryGameData(), new InMemoryUserData((JArray)users.Created["players"]!));
			return Task.CompletedTask;
		}

		public Task DisposeAsync()
		{
			server.Dispose();
			return Task.CompletedTask;
		}

		[Fact]
		public async Task TheStartingStructuresAreOfferedOnTheirPlanetsAndPlaced()
		{
			await CreateTinkeroidsAndMoweyds();
			var game = await server.GameData.GetGame(gameId);
			var tinkeroids = PlayerOf(game, Race.Tinkeroids);
			var moweyds = PlayerOf(game, Race.Moweyds);

			// Stage 2 of LF p.8, in turn order: the Tinkeroids' planetary institute on an asteroid (LF p.13)
			var offer = Offered(await ActivePlayer(tinkeroids), ActionType.PlaceInitialStructure);
			Assert.Equal("must place the Planetary Institute", (string)offer["description"]!);
			Assert.Equal(FreeHexes(game, PlanetType.Asteroids), ClickableHexes(offer));
			await Play(tinkeroids, PlaceOn("I2-0"));

			// Then the Moweyds' mine on a protoplanet (LF p.13)
			game = await server.GameData.GetGame(gameId);
			offer = Offered(await ActivePlayer(moweyds), ActionType.PlaceInitialStructure);
			Assert.Equal("must place a mine", (string)offer["description"]!);
			Assert.Equal(FreeHexes(game, PlanetType.Protoplanet), ClickableHexes(offer));
			await Play(moweyds, PlaceOn("I4-0"));

			// Then the last in turn order chooses the first round booster (RB p.19)
			game = await server.GameData.GetGame(gameId);
			var last = game.Players.OrderBy(p => p.TurnOrder).Last().Id;
			Assert.NotNull(Offered(await ActivePlayer(last), ActionType.SelectStartingRoundBooster));

			var board = (await View(last))["boardState"]!;
			var building = board["map"]!["sectors"]!.SelectMany(s => s["hexes"]!).Single(h => (string)h["id"]! == "I2-0")["building"]!;
			Assert.Equal(((int)Race.Tinkeroids, (int)BuildingType.PlanetaryInstitute), ((int)building["raceId"]!, (int)building["type"]!));
			// The Moweyds start with a shuttle on the T F Mars (LF p.13)
			var tfMars = ((JArray)board["ships"]!).Single(s => (int)s["id"]! == (int)Spaceship.TFMars);
			var shuttle = ((JArray)tfMars["shuttles"]!).Single();
			Assert.Equal((moweyds, 1), ((string)shuttle["playerId"]!, (int)shuttle["space"]!));
		}

		[Fact]
		public async Task TheThreeStepTypesAreShownForTheirFactionsOnly()
		{
			await CreateTinkeroidsAndMoweyds();
			var view = await View(PlayerOf(await server.GameData.GetGame(gameId), Race.Tinkeroids));
			// LF p.8, the row Terra, Swamp, Desert, Oxide, Titanium, Volcanic, Ice and no base faction: in turn order, the
			// Tinkeroids take the first three cubes and the Moweyds the next three
			Assert.Equal(new[] { PlanetType.Terra, PlanetType.Swamp, PlanetType.Desert }, ThreeStepTypes(view, Race.Tinkeroids));
			Assert.Equal(new[] { PlanetType.Oxide, PlanetType.Titanium, PlanetType.Volcanic }, ThreeStepTypes(view, Race.Moweyds));

			await Create("lost-fleet-2p.json", setup =>
			{
				setup["factions"] = new JsonArray((int)Race.Darkanians, (int)Race.Terrans);
				setup["terraformingRow"] = new JsonArray(0, 1, 2, 3, 4, 5, 6);
				NameTheBaseTiles(setup);
			}, TwoPlayerOptions + LostFleet);
			AssertNoStateHasTheKey(await View(PlayerOf(await server.GameData.GetGame(gameId), Race.Darkanians)));

			// The fixture's own factions, the Xenos and the Terrans
			await Create("base-2p.json", null, TwoPlayerOptions);
			AssertNoStateHasTheKey(await View(PlayerOf(await server.GameData.GetGame(gameId), Race.Xenos)));
		}

		[Fact]
		public async Task TheDarkaniansPlaceAfterTheAutomaInASoloGame()
		{
			// The Automa's faction in the options, as solo.mjs sends it: the Geodens, a base faction, place in stage 1 (LF p.8)
			await Create("lost-fleet-solo-planets.json", setup => setup["factions"] = new JsonArray((int)Race.Darkanians),
				"\"factionSelectionMode\":0,\"turnOrderSelectionMode\":0,\"auction\":false,\"rotateSectorsInSetup\":false,\"mapShape\":2,\"startingVPs\":10"
				+ LostFleet + ",\"automa\":{\"faction\":11,\"difficulty\":1}",
				solo: true);

			var game = await server.GameData.GetGame(gameId);
			var automa = game.Players.Single(p => p.RaceId == Race.Geodens);
			Assert.Equal(2, game.BoardState.Map.Hexes.Count(h => h.Buildings.Any(b => b.PlayerId == automa.Id && b.Type == BuildingType.Mine)));
			var darkanians = PlayerOf(game, Race.Darkanians);
			var offer = Offered(await ActivePlayer(darkanians), ActionType.PlaceInitialStructure);
			Assert.Equal("must place a mine", (string)offer["description"]!);
			Assert.Equal(FreeHexes(game, PlanetType.Asteroids), ClickableHexes(offer));
			// The asteroids of the interspace, so that the two lists cannot be equal by being empty
			Assert.Contains("I2-0", ClickableHexes(offer));
		}

		[Fact]
		public async Task ANewFactionIsNeverOffered()
		{
			await Create(null, null,
				"\"factionSelectionMode\":1,\"turnOrderSelectionMode\":0,\"auction\":false,\"rotateSectorsInSetup\":false,\"mapShape\":1,\"startingVPs\":10" + LostFleet);

			var active = (await server.GameData.GetGame(gameId)).ActivePlayer.Id;
			var offer = Offered(await ActivePlayer(active), ActionType.SelectRace);
			var races = offer["interactionState"]!["availableRaces"]!.Select(r => (int)r).OrderBy(r => r);
			// The fourteen base factions, Terrans (1) to Itars (14): none of the Darkanians, Tinkeroids, Moweyds, Space Giants
			Assert.Equal(Enumerable.Range((int)Race.Terrans, 14), races);
		}

		/// <summary>The Tinkeroids, then the Moweyds, on the robot's Lost Fleet board with the row of the terraforming board named.</summary>
		private Task CreateTinkeroidsAndMoweyds() =>
			Create("lost-fleet-2p.json", setup =>
			{
				setup["factions"] = new JsonArray((int)Race.Tinkeroids, (int)Race.Moweyds);
				setup["terraformingRow"] = new JsonArray(0, 1, 2, 3, 4, 5, 6);
				NameTheBaseTiles(setup);
			}, TwoPlayerOptions + LostFleet);

		/// <summary>The base round boosters and round scoring tiles, as BaseFactionsTests names them: no new tile of slice 5 is drawn.</summary>
		private static void NameTheBaseTiles(JsonObject setup)
		{
			setup["roundBoosters"] = new JsonArray(0, 1, 2, 3, 4);
			setup["roundScoringTiles"] = new JsonArray(0, 1, 2, 3, 4, 5);
		}

		/// <summary>
		/// Posts CreateGame with these options and the fixture's dictated setup, its keys changed (no setup when the fixture is
		/// null), and stops there: the setup is left to the test. A 2-player game seats the creator and the other user.
		/// </summary>
		private async Task Create(string? fixture, Action<JsonObject>? keys, string options, bool solo = false)
		{
			var (creator, invited) = GamesTests.CreatorAndOther(users);
			var setup = "";
			if (fixture != null)
			{
				var node = JsonNode.Parse(File.ReadAllText(Path.Combine(DictatedSetupTests.RepositoryRoot(), "scripts", "fixtures", "setups", fixture)))!.AsObject();
				keys?.Invoke(node);
				setup = $",\"setup\":{node.ToJsonString()}";
			}
			var playerIds = solo ? "[]" : $"[\"{invited}\"]";
			var command = $"{{\"playerIds\":{playerIds},\"options\":{{{options},\"gameName\":\"new factions\"}}{setup}}}";
			using var created = await server.Send(HttpMethod.Post, $"{Games}/CreateGame", creator, command);
			var body = await created.Content.ReadAsStringAsync();
			Assert.True(created.StatusCode == HttpStatusCode.OK, $"CreateGame: {(int)created.StatusCode} {body}");
			gameId = (string)JsonContract.Parse(body)["id"]!;
		}

		private static string PlayerOf(GaiaProjectGame game, Race race) => game.Players.Single(p => p.RaceId == race).Id;

		/// <summary>The planets of this type with no building on them, read from the stored map.</summary>
		private static string[] FreeHexes(GaiaProjectGame game, PlanetType type) =>
			game.BoardState.Map.Hexes.Where(h => h.PlanetType == type && !h.Buildings.Any()).Select(h => h.Id).OrderBy(id => id, StringComparer.Ordinal).ToArray();

		private static string[] ClickableHexes(JToken offer) =>
			offer["interactionState"]!["clickableHexes"]!.Select(h => (string)h["id"]!).OrderBy(id => id, StringComparer.Ordinal).ToArray();

		private static string PlaceOn(string hexId) => $$"""{"Type":{{(int)ActionType.PlaceInitialStructure}},"HexId":"{{hexId}}"}""";

		private static JToken Offered(JToken activePlayer, ActionType type) =>
			((JArray)activePlayer["availableActions"]!).Single(a => (int)a["type"]! == (int)type);

		private static JObject State(JToken view, Race race) =>
			(JObject)((JArray)view["players"]!).Single(p => (int?)p["raceId"] == (int)race)["state"]!;

		private static PlanetType[] ThreeStepTypes(JToken view, Race race) =>
			State(view, race)["threeStepPlanetTypes"]!.Select(t => (PlanetType)(int)t).ToArray();

		private static void AssertNoStateHasTheKey(JToken view)
		{
			Assert.All((JArray)view["players"]!, p => Assert.False(((JObject)p["state"]!).ContainsKey("threeStepPlanetTypes"), (string)p["id"]!));
		}

		/// <summary>The game view, as this user sees it.</summary>
		private async Task<JToken> View(string viewer)
		{
			using var response = await server.Send(HttpMethod.Get, $"{Games}/Game/{gameId}", viewer);
			var body = await response.Content.ReadAsStringAsync();
			Assert.True(response.StatusCode == HttpStatusCode.OK, $"Game: {(int)response.StatusCode} {body}");
			return JsonContract.Parse(body);
		}

		/// <summary>The view's active player, who must be this user.</summary>
		private async Task<JToken> ActivePlayer(string playerId)
		{
			var activePlayer = (await View(playerId))["activePlayer"]!;
			Assert.Equal(playerId, (string)activePlayer["id"]!);
			return activePlayer;
		}

		private async Task Play(string playerId, string action)
		{
			using var response = await server.Send(HttpMethod.Post, $"{Games}/Action/{gameId}", playerId, action);
			var body = await response.Content.ReadAsStringAsync();
			Assert.True(response.StatusCode == HttpStatusCode.OK && (bool)JsonContract.Parse(body)["handled"]!, $"{action}: {(int)response.StatusCode} {body}");
		}
	}
}
