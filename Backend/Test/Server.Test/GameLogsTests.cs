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
