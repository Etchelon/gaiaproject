using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using GaiaProject.Engine.DataAccess;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model;
using Newtonsoft.Json.Linq;
using Server.Test.Fakes;
using Xunit;

namespace Server.Test
{
	/// <summary>
	/// GameLogs/{id}: every log group of a game, or those after an action, with the move events of each group and sub-log.
	/// </summary>
	public class GameLogsTests
	{
		private const string Games = "api/GaiaProject";

		[Fact]
		public async Task AllGroupsOfAFullGame()
		{
			var recording = Recording.Load("full-2p-basic");
			using var server = new SnapshotServer(await GamesTests.LastStorage(recording), GamesTests.Users(recording));

			var all = await GroupsOf(server, $"{Games}/GameLogs/{recording.GameId}");
			using var view = await server.Send(HttpMethod.Get, $"{Games}/Game/{recording.GameId}", null);
			var shown = (JArray)JsonContract.Parse(await view.Content.ReadAsStringAsync())["gameLogs"]!;

			Assert.Equal(30, shown.Count);
			Assert.True(all.Count > shown.Count, $"{all.Count} groups, Game/{{id}} shows {shown.Count}");
			Assert.True(JToken.DeepEquals(new JArray(all.Skip(all.Count - shown.Count)), shown), "the last groups differ from Game/{id}'s");
		}

		[Fact]
		public async Task GroupsAfterAnAction()
		{
			var recording = Recording.Load("opening-2p");
			using var server = new SnapshotServer(await GamesTests.LastStorage(recording), GamesTests.Users(recording));
			var all = await GroupsOf(server, $"{Games}/GameLogs/{recording.GameId}");
			var withId = all.Where(g => g["actionId"]!.Type != JTokenType.Null).ToList();
			var after = (int)withId[^3]["actionId"]!;

			var returned = await GroupsOf(server, $"{Games}/GameLogs/{recording.GameId}?afterActionId={after}");

			Assert.NotEmpty(returned);
			foreach (var group in returned.Where(g => g["actionId"]!.Type != JTokenType.Null))
			{
				var ids = ((JArray)group["subLogs"]!).Select(sl => sl["actionId"]).Prepend(group["actionId"])
					.Where(id => id!.Type != JTokenType.Null).Select(id => (int)id!);
				Assert.True(ids.Any(id => id > after), $"a group of action {group["actionId"]} returned after {after}");
			}
			// Every group after that action's, system groups included, in order
			var index = all.IndexOf(withId[^3]);
			Assert.True(JToken.DeepEquals(new JArray(all.Skip(index + 1)), new JArray(returned)), "not every group after the action");
			Assert.True(JToken.DeepEquals(all[index + 1], returned[0]), "the first group returned does not follow the action");
		}

		[Fact]
		public async Task SystemGroupsAfterAnActionAreReturned()
		{
			var recording = Recording.Load("opening-2p");
			using var server = new SnapshotServer(await GamesTests.LastStorage(recording), GamesTests.Users(recording));
			var all = await GroupsOf(server, $"{Games}/GameLogs/{recording.GameId}");
			var income = all.FindIndex(g => (string)g["message"]! == "Income Phase");
			var before = all.Take(income).Last(g => g["actionId"]!.Type != JTokenType.Null);
			var after = (int)before["actionId"]!;
			var index = all.IndexOf(before);
			Assert.True((bool)all[index + 1]["isSystem"]!, "the test needs a system group right after the action");

			var returned = await GroupsOf(server, $"{Games}/GameLogs/{recording.GameId}?afterActionId={after}");

			Assert.True(JToken.DeepEquals(all[index + 1], returned[0]), "the system group after the action is not returned first");
			Assert.Contains(returned, g => (string)g["message"]! == "Income Phase");
			Assert.True(JToken.DeepEquals(new JArray(all.Skip(index + 1)), new JArray(returned)), "not every group after the action");
		}

		/// <summary>
		/// A stored log whose first group holds a sub-log of a later action (a decision spawned by the move): after the
		/// group's own action, that group comes back first; after the sub-log's action, it does not.
		/// </summary>
		[Fact]
		public async Task AGroupWithALaterSubLogIsReturnedFirst()
		{
			var recording = Recording.Load("opening-2p");
			var created = recording.Created;
			var player = recording.Players[0];
			var game = GameDocumentSerializer.FromJson<GaiaProjectGame>((string)created["gameDocument"]!);
			var start = new System.DateTime(2026, 12, 1, 10, 0, 0, System.DateTimeKind.Utc);
			game.GameLogs =
			[
				new GameLog
				{
					Timestamp = start,
					Message = "builds a mine",
					Turn = 1,
					ActionId = 1,
					PlayerId = player,
					SubLogs = [new GameLog { Timestamp = start, Message = "charges power", Turn = 1, ActionId = 2, PlayerId = player, IsDecision = true }],
				},
				new GameLog { Timestamp = start.AddMinutes(1), Message = "Income Phase", Important = true },
				new GameLog { Timestamp = start.AddMinutes(2), Message = "upgrades a mine", Turn = 2, ActionId = 3, PlayerId = player },
			];
			var storage = new InMemoryGameData();
			storage.Add(recording.GameId, GameDocumentSerializer.ToJson(game), (string)created["initialStateDocument"]!);
			using var server = new SnapshotServer(storage, GamesTests.Users(recording));

			var afterMove = await GroupsOf(server, $"{Games}/GameLogs/{recording.GameId}?afterActionId=1");
			var afterDecision = await GroupsOf(server, $"{Games}/GameLogs/{recording.GameId}?afterActionId=2");

			Assert.Equal(["builds a mine", "Income Phase", "upgrades a mine"], afterMove.Select(g => (string)g["message"]!));
			var subLog = (JObject)((JArray)afterMove[0]["subLogs"]!).Single();
			Assert.Equal(2, (int)subLog["actionId"]!);
			Assert.True((bool)subLog["isDecision"]!);
			Assert.Equal(["Income Phase", "upgrades a mine"], afterDecision.Select(g => (string)g["message"]!));
		}

		/// <summary>
		/// A stored final scoring card: a system log whose sub-logs are its rows, one for a player and one for the neutral
		/// player (no player id, no race). The group is a system group with its rows, place and points included.
		/// </summary>
		[Fact]
		public async Task ASystemCardCarriesItsRows()
		{
			var recording = Recording.Load("opening-2p");
			var created = recording.Created;
			var player = recording.Players[0];
			var other = recording.Players[1];
			var game = GameDocumentSerializer.FromJson<GaiaProjectGame>((string)created["gameDocument"]!);
			var username = game.GetPlayer(player)!.Username;
			var start = new System.DateTime(2026, 12, 1, 10, 0, 0, System.DateTimeKind.Utc);
			game.GameLogs =
			[
				new GameLog
				{
					Timestamp = start,
					Message = "Objective 1: buildings on the map",
					SubLogs =
					[
						new GameLog { Timestamp = start, Message = "has 12 buildings on the map", PlayerId = player, Race = Race.Terrans, Place = 1, Points = 18 },
						new GameLog { Timestamp = start, Message = "has 11 buildings on the map", Race = Race.Gleens, Place = 2, Points = 12 },
						new GameLog { Timestamp = start, Message = "0 steps above level 2", PlayerId = other, Race = Race.Xenos, Points = 0 },
					],
				},
			];
			var storage = new InMemoryGameData();
			storage.Add(recording.GameId, GameDocumentSerializer.ToJson(game), (string)created["initialStateDocument"]!);
			using var server = new SnapshotServer(storage, GamesTests.Users(recording));

			var card = Assert.Single(await GroupsOf(server, $"{Games}/GameLogs/{recording.GameId}"));

			Assert.True((bool)card["isSystem"]!);
			Assert.Equal("Objective 1: buildings on the map", (string)card["message"]!);
			var rows = ((JArray)card["subLogs"]!).Cast<JObject>().ToList();
			Assert.Equal(3, rows.Count);
			Assert.Equal(username, (string)rows[0]["player"]!);
			Assert.Equal((int)Race.Terrans, (int)rows[0]["race"]!);
			Assert.Equal("has 12 buildings on the map", (string)rows[0]["message"]!);
			Assert.Equal(1, (int)rows[0]["place"]!);
			Assert.Equal(18, (int)rows[0]["points"]!);
			Assert.Equal("", (string)rows[1]["player"]!);
			Assert.Equal(JTokenType.Null, rows[1]["race"]!.Type);
			Assert.Equal(2, (int)rows[1]["place"]!);
			Assert.Equal(12, (int)rows[1]["points"]!);
			Assert.Equal(game.GetPlayer(other)!.Username, (string)rows[2]["player"]!);
			Assert.Equal(JTokenType.Null, rows[2]["place"]!.Type);
			Assert.Equal(0, (int)rows[2]["points"]!);
		}

		[Fact]
		public async Task EventsAreInTheView()
		{
			var recording = Recording.Load("opening-2p");
			using var server = new SnapshotServer(await GamesTests.LastStorage(recording), GamesTests.Users(recording));

			var all = await GroupsOf(server, $"{Games}/GameLogs/{recording.GameId}");

			var mine = all.First(g => ((string)g["message"]!).StartsWith("builds a mine"));
			var placed = ((JArray)mine["events"]!).Cast<JObject>().First(e => (int)e["kind"]! == (int)MoveEventKind.BuildingPlaced);
			Assert.Equal(JTokenType.Integer, placed["kind"]!.Type);
			Assert.False(string.IsNullOrEmpty((string?)placed["hexId"]));
			Assert.Null(placed["track"]);
			Assert.Null(placed["otherHexId"]);
			Assert.Null(placed["amount"]);
		}

		[Fact]
		public async Task SystemGroupsCarryTheirEvents()
		{
			var recording = Recording.Load("full-2p-basic");
			using var server = new SnapshotServer(await GamesTests.LastStorage(recording), GamesTests.Users(recording));

			var all = await GroupsOf(server, $"{Games}/GameLogs/{recording.GameId}");

			var income = all.First(g => (string)g["message"]! == "Income Phase");
			Assert.True((bool)income["isSystem"]!);
			Assert.NotEmpty((JArray)income["events"]!);
		}

		[Fact]
		public async Task AnUnknownGameIs404()
		{
			var recording = Recording.Load("opening-2p");
			using var server = new SnapshotServer(new InMemoryGameData(), GamesTests.Users(recording));

			using var response = await server.Send(HttpMethod.Get, $"{Games}/GameLogs/000000000000000000000000", null);

			Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
		}

		[Fact]
		public async Task AnEmptyLogIsAnEmptyList()
		{
			var recording = Recording.Load("opening-2p");
			var created = recording.Created;
			var game = GameDocumentSerializer.FromJson<GaiaProjectGame>((string)created["gameDocument"]!);
			game.GameLogs = [];
			var storage = new InMemoryGameData();
			storage.Add(recording.GameId, GameDocumentSerializer.ToJson(game), (string)created["initialStateDocument"]!);
			using var server = new SnapshotServer(storage, GamesTests.Users(recording));

			using var response = await server.Send(HttpMethod.Get, $"{Games}/GameLogs/{recording.GameId}", null);

			Assert.Equal(HttpStatusCode.OK, response.StatusCode);
			Assert.Equal("[]", await response.Content.ReadAsStringAsync());
		}

		/// <summary>The groups a GameLogs request answers, anonymously; fails unless it answers 200.</summary>
		private static async Task<System.Collections.Generic.List<JObject>> GroupsOf(SnapshotServer server, string path)
		{
			using var response = await server.Send(HttpMethod.Get, path, null);
			var body = await response.Content.ReadAsStringAsync();
			Assert.True(response.StatusCode == HttpStatusCode.OK, $"{path}: {(int)response.StatusCode} {body}");
			return ((JArray)JsonContract.Parse(body)).Cast<JObject>().ToList();
		}
	}
}
