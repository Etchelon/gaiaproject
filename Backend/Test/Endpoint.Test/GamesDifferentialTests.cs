using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Endpoint.Test.Fakes;
using GaiaProject.Engine.Enums;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Endpoint.Test
{
	/// <summary>
	/// The routes that change a game (Action, CreateGame, RollbackGameAtAction, GetNotes, SaveNotes, DeleteGame) answer
	/// the same on the old and the new server, on storage loaded from a recording mid-game or after a full game has
	/// ended, each answer kept as a snapshot; and the rows of the spec's "Deliberate differences" table that concern them
	/// answer as the table says.
	/// </summary>
	public class GamesDifferentialTests
	{
		/// <summary>A signed-in user who plays in no recorded game and has no profile.</summary>
		private const string NoProfileId = "00000000-0000-4000-8000-00000000c0de";

		private const string Games = "api/GaiaProject";

		/// <summary>Why the view of a game created by the test is not kept in its snapshot.</summary>
		private const string NewGameView = "a game created by the test: its board and turn order are random";

		/// <summary>A two-player game whose factions are picked in turn order (RaceSelectionMode.TurnOrder).</summary>
		private static string CreateCommand(string otherPlayer) =>
			$$$"""{"playerIds":["{{{otherPlayer}}}"],"options":{"factionSelectionMode":1,"turnOrderSelectionMode":0,"auction":false,"rotateSectorsInSetup":false,"mapShape":1,"startingVPs":10,"gameName":"differential"}}""";

		[Fact]
		public async Task Notes()
		{
			var (recording, storage) = await MidGame();
			using var servers = new TwoServers(storage, Users(recording)) { Snapshots = MidGameSnapshots(recording, "Notes") };
			var (creator, other) = CreatorAndOther(recording);
			var notes = $"{Games}/GetNotes/{recording.GameId}";
			var save = $"{Games}/SaveNotes/{recording.GameId}";

			await servers.AssertSame(HttpMethod.Get, notes, creator, context: "no notes");
			await servers.AssertSame(HttpMethod.Get, notes, null, context: "anonymous");
			await servers.AssertSame(HttpMethod.Put, save, creator, """{"notes":"hello"}""", context: "save");
			await servers.AssertSame(HttpMethod.Get, notes, creator, context: "saved");
			await servers.AssertSame(HttpMethod.Get, notes, other, context: "another player's");
			foreach (var body in new[] { """{"notes":null}""", "{}", """{"notes":""}""", """{"notes":"  "}""", "" })
			{
				await servers.AssertSame(HttpMethod.Put, save, creator, body, context: $"save {body}");
			}
			await servers.AssertSame(HttpMethod.Put, save, creator, context: "save without a body");
			await servers.AssertSame(HttpMethod.Put, save, creator, """{"Notes":"PascalCase"}""", context: "save PascalCase");
			await servers.AssertSame(HttpMethod.Get, notes, creator, context: "saved again");
			await servers.AssertSame(HttpMethod.Put, save, null, """{"notes":"anonymous"}""", context: "anonymous");
		}

		[Fact]
		public async Task DeleteGame()
		{
			var (recording, storage) = await MidGame();
			using var servers = new TwoServers(storage, Users(recording)) { Snapshots = MidGameSnapshots(recording, "DeleteGame") };
			var (creator, other) = CreatorAndOther(recording);
			var delete = $"{Games}/DeleteGame/{recording.GameId}";

			await servers.AssertSame(HttpMethod.Delete, delete, null, context: "anonymous");
			await servers.AssertSame(HttpMethod.Delete, delete, other, context: "non-creator");
			await servers.AssertSame(HttpMethod.Delete, delete, creator, context: "creator");
			await servers.AssertSame(HttpMethod.Get, $"{Games}/Game/{recording.GameId}", creator, context: "deleted");
		}

		[Fact]
		public async Task RollbackGameAtAction()
		{
			var (recording, storage) = await MidGame();
			using var servers = new TwoServers(storage, Users(recording)) { Snapshots = MidGameSnapshots(recording, "RollbackGameAtAction") };
			var (creator, other) = CreatorAndOther(recording);
			var rollback = $"{Games}/RollbackGameAtAction/{recording.GameId}";

			await servers.AssertSame(HttpMethod.Get, rollback, creator, context: "no actionId");
			await servers.AssertSame(HttpMethod.Get, rollback + "?actionId=0", creator, context: "actionId 0");
			await servers.AssertSame(HttpMethod.Get, rollback, other, context: "non-creator, no actionId");
			await servers.AssertSame(HttpMethod.Get, rollback + "?actionId=2", null, context: "anonymous");
			await servers.AssertSame(HttpMethod.Get, rollback + "?actionId=2", other, context: "non-creator");
			await servers.AssertSame(HttpMethod.Get, rollback + "?actionId=2", creator, context: "creator");
			await AssertSameViews(servers, recording.GameId, Players(recording), "after the rollback");
		}

		/// <summary>An ended game cannot be deleted or rolled back: the Engine throws, a 500 from both.</summary>
		[Fact]
		public async Task EndedGame()
		{
			var recording = Recording.Load("full-2p-basic");
			var storage = await StorageAt(recording, recording.Lines.Count - 1);
			Assert.NotNull((await storage.GetGame(recording.GameId)).Ended);
			using var servers = new TwoServers(storage, Users(recording))
			{
				Snapshots = new Snapshots("GamesDifferentialTests/EndedGame", Snapshots.At(recording, recording.Lines.Count - 1)),
			};
			var (creator, other) = CreatorAndOther(recording);

			await servers.AssertSame(HttpMethod.Get, $"{Games}/RollbackGameAtAction/{recording.GameId}?actionId=1", other, context: "rollback, non-creator");
			await servers.AssertSame(HttpMethod.Get, $"{Games}/RollbackGameAtAction/{recording.GameId}?actionId=1", creator, context: "rollback, creator");
			await servers.AssertSame(HttpMethod.Delete, $"{Games}/DeleteGame/{recording.GameId}", other, context: "delete, non-creator");
			await servers.AssertSame(HttpMethod.Delete, $"{Games}/DeleteGame/{recording.GameId}", creator, context: "delete, creator");
			await servers.AssertSame(HttpMethod.Post, $"{Games}/Action/{recording.GameId}", creator, """{"Type":16}""", context: "action");
		}

		[Fact]
		public async Task CreateGame()
		{
			var recording = Recording.Load("opening-2p");
			var snapshots = new Snapshots("GamesDifferentialTests/CreateGame",
				Snapshots.Built("no games; the profiles of the players of opening-2p; {created game} is the id of the game the test creates", wallClockWritten: true));
			using var servers = new TwoServers(new InMemoryGameData(), Users(recording)) { Snapshots = snapshots };
			var (creator, other) = CreatorAndOther(recording);
			var create = $"{Games}/CreateGame";

			await servers.AssertSame(HttpMethod.Post, create, NoProfileId, CreateCommand(creator), context: "creator without a profile");
			await servers.AssertSame(HttpMethod.Post, create, null, CreateCommand(other), context: "anonymous");
			await servers.AssertSame(HttpMethod.Post, create, creator, "{}", context: "no players");
			await servers.AssertSame(HttpMethod.Post, create, creator, """{"playerIds":[],"options":{}}""", context: "empty players");
			await servers.AssertSame(HttpMethod.Post, create, creator, "", context: "empty body");
			await servers.AssertSame(HttpMethod.Post, create, creator, context: "no body");
			await servers.AssertSame(HttpMethod.Post, create, NoProfileId, "", context: "empty body, creator without a profile");

			// Random: status and content type, then the old server's game loaded into the new one and viewed by everyone
			var (old, @new) = await servers.Send(HttpMethod.Post, create, creator, CreateCommand(other));
			using (old)
			using (@new)
			{
				Assert.Equal(HttpStatusCode.OK, old.StatusCode);
				Assert.Equal(old.StatusCode, @new.StatusCode);
				Assert.Equal(old.Content.Headers.ContentType?.ToString(), @new.Content.Headers.ContentType?.ToString());
				var oldId = await old.Content.ReadAsStringAsync();
				var newId = await @new.Content.ReadAsStringAsync();
				Assert.Matches("^[0-9a-f]{24}$", oldId);
				Assert.Matches("^[0-9a-f]{24}$", newId);
				Assert.NotNull(await servers.NewGameData.GetGame(newId));
				snapshots.Check(HttpMethod.Post, create, creator, CreateCommand(other), "created", @new, newId, bodyNotStored: "the id of the new game, random");

				servers.NewGameData.CopyFrom(servers.OldGameData);
				snapshots.Alias(oldId, "{created game}");
				foreach (var (viewer, asUser) in ViewParityTests.Viewers(Players(recording), anonymous: true))
				{
					await servers.AssertSame(HttpMethod.Get, $"{Games}/Game/{oldId}", asUser, context: $"created game, viewer {ViewParityTests.Label(viewer, Players(recording))}",
						bodyNotStored: NewGameView);
				}
			}
		}

		/// <summary>
		/// Factions picked in turn order: the first SelectRace is sent to both servers, then the next player's with its
		/// numbers written as strings and a camelCase key. The log names the player through the username stamped on the action.
		/// </summary>
		[Fact]
		public async Task SelectRace()
		{
			var recording = Recording.Load("opening-2p");
			var snapshots = new Snapshots("GamesDifferentialTests/SelectRace", Snapshots.Built(
				"no games, then a game created by the creator of opening-2p with its other player: {created game} is its id, {first} and {second} its players in the random turn order", wallClockWritten: true));
			using var servers = new TwoServers(new InMemoryGameData(), Users(recording)) { Snapshots = snapshots };
			var (creator, other) = CreatorAndOther(recording);
			using var created = await servers.SendOld(HttpMethod.Post, $"{Games}/CreateGame", creator, CreateCommand(other));
			var gameId = await created.Content.ReadAsStringAsync();
			servers.NewGameData.CopyFrom(servers.OldGameData);
			var action = $"{Games}/Action/{gameId}";
			var players = new[] { creator, other };

			var first = (await servers.OldGameData.GetGame(gameId)).ActivePlayerId;
			var second = players.Single(p => p != first);
			snapshots.Alias(gameId, "{created game}");
			snapshots.Alias(first, "{first}");
			snapshots.Alias(second, "{second}");
			var inTurnOrder = new[] { first, second };
			await servers.AssertSame(HttpMethod.Post, action, second, $$"""{"Type":1,"Race":{{(int)Race.Xenos}}}""", context: "not the active player");
			await servers.AssertSame(HttpMethod.Post, action, first, $$"""{"Type":1,"Race":{{(int)Race.Terrans}}}""", context: "first SelectRace");
			await AssertSameViews(servers, gameId, inTurnOrder, "after the first SelectRace", NewGameView);
			await servers.AssertSame(HttpMethod.Post, action, second, $$"""{"Type":"1","race":"{{(int)Race.Xenos}}"}""", context: "second SelectRace");
			await AssertSameViews(servers, gameId, inTurnOrder, "after the second SelectRace", NewGameView);

			var users = Users(recording);
			var (_, view) = await servers.Send(HttpMethod.Get, $"{Games}/Game/{gameId}", null);
			var logs = JsonContract.Parse(await view.Content.ReadAsStringAsync())["gameLogs"]!.ToString();
			foreach (var player in players)
			{
				Assert.Contains((await users.GetUser(player)).Username, logs);
			}
		}

		/// <summary>{} is Type 0 (AdjustSectors) without its data; the Type key is read as written (PascalCase).</summary>
		[Fact]
		public async Task ActionErrors()
		{
			var (recording, storage) = await MidGame();
			using var servers = new TwoServers(storage, Users(recording)) { Snapshots = MidGameSnapshots(recording, "ActionErrors") };
			var (creator, _) = CreatorAndOther(recording);
			var action = $"{Games}/Action/{recording.GameId}";

			await servers.AssertSame(HttpMethod.Post, action, creator, "{}", context: "{}");
			await servers.AssertSame(HttpMethod.Post, action, creator, """{"Type":999}""", context: "unknown Type");
			await servers.AssertSame(HttpMethod.Post, action, creator, """{"type":1,"Race":1}""", context: "camelCase type");
			await servers.AssertSame(HttpMethod.Post, action, creator, "", context: "empty body");
			await servers.AssertSame(HttpMethod.Post, action, creator, context: "no body");
			await servers.AssertSame(HttpMethod.Post, action, null, """{"Type":16}""", context: "anonymous");
			await servers.AssertSame(HttpMethod.Post, $"{Games}/Action/000000000000000000000000", creator, """{"Type":16}""", context: "unknown game");
		}

		/// <summary>The rows of the spec's "Deliberate differences" table that concern these routes: unknown game.</summary>
		[Fact]
		public async Task UnknownGameIsNotFound()
		{
			var (recording, storage) = await MidGame();
			using var servers = new TwoServers(storage, Users(recording));
			var (creator, _) = CreatorAndOther(recording);
			const string unknown = "000000000000000000000000";

			await AssertDeliberate(servers, HttpMethod.Delete, $"{Games}/DeleteGame/{unknown}", creator, 500, 404);
			await AssertDeliberate(servers, HttpMethod.Get, $"{Games}/RollbackGameAtAction/{unknown}?actionId=1", creator, 500, 404);
		}

		/// <summary>
		/// The rows of the spec's "Deliberate differences" table that concern these routes: a creator whose profile no
		/// longer exists. The old server compared through a view it could not build; the new one reads the stored creator id.
		/// </summary>
		[Fact]
		public async Task CreatorWithoutProfileIsDecidedOnTheStoredId()
		{
			var (recording, storage) = await MidGame();
			var (creator, other) = CreatorAndOther(recording);
			var profiles = new JArray(((JArray)recording.Created["players"]!).Where(p => (string)p["id"]! != creator));
			using var servers = new TwoServers(storage, new InMemoryUserData(profiles));
			var rollback = $"{Games}/RollbackGameAtAction/{recording.GameId}?actionId=2";
			var delete = $"{Games}/DeleteGame/{recording.GameId}";

			await AssertDeliberate(servers, HttpMethod.Get, rollback, other, 500, 401);
			await AssertDeliberate(servers, HttpMethod.Get, rollback, creator, 500, 204);
			await AssertDeliberate(servers, HttpMethod.Delete, delete, other, 500, 401);
			await AssertDeliberate(servers, HttpMethod.Delete, delete, creator, 500, 204);
		}

		private static async Task AssertDeliberate(TwoServers servers, HttpMethod method, string path, string asUser, int oldStatus, int newStatus)
		{
			var (old, @new) = await servers.Send(method, path, asUser);
			using (old)
			using (@new)
			{
				Assert.True((int)old.StatusCode == oldStatus, $"{method} {path} as {asUser}: old {(int)old.StatusCode}, expected {oldStatus}");
				Assert.True((int)@new.StatusCode == newStatus, $"{method} {path} as {asUser}: new {(int)@new.StatusCode}, expected {newStatus}");
			}
		}

		/// <summary>
		/// Game/{id} for every player, a stranger and an anonymous visitor, after a request both servers handled on their
		/// own storage: compared as the replay compares, since each server wrote its log timestamps at its own instant.
		/// </summary>
		private static async Task AssertSameViews(TwoServers servers, string gameId, string[] players, string where, string? bodyNotStored = null)
		{
			foreach (var (viewer, asUser) in ViewParityTests.Viewers(players, anonymous: true))
			{
				var status = await servers.AssertSame(HttpMethod.Get, $"{Games}/Game/{gameId}", asUser,
					context: $"{where}, viewer {ViewParityTests.Label(viewer, players)}", strict: false, bodyNotStored: bodyNotStored);
				Assert.Equal(HttpStatusCode.OK, status);
			}
		}

		private static Snapshots MidGameSnapshots(Recording recording, string test) =>
			new($"GamesDifferentialTests/{test}", Snapshots.At(recording, recording.Lines.Count - 1));

		/// <summary>opening-2p at its last line: a game under way.</summary>
		private static async Task<(Recording recording, InMemoryGameData storage)> MidGame()
		{
			var recording = Recording.Load("opening-2p");
			return (recording, await StorageAt(recording, recording.Lines.Count - 1));
		}

		/// <summary>The old server's game storage once it has walked the recording up to the line at lastIndex.</summary>
		private static async Task<InMemoryGameData> StorageAt(Recording recording, int lastIndex)
		{
			var gameData = new InMemoryGameData();
			gameData.Add(recording.GameId, (string)recording.Created["gameDocument"]!, (string)recording.Created["initialStateDocument"]!);
			using var servers = new TwoServers(gameData, Users(recording));
			for (var index = 1; index <= lastIndex; index++)
			{
				var line = recording.Lines[index];
				var where = $"{recording.Name} line {line["seq"]}";
				var (method, path, body) = ViewParityTests.RequestOf(recording, line, where);
				using var response = await servers.SendOld(method, path, (string)line["playerId"]!, body);
				Assert.True((int)response.StatusCode == (int)line["status"]!, $"{where}: old server: status {(int)response.StatusCode}, recorded {line["status"]}");
			}
			var storage = new InMemoryGameData();
			storage.CopyFrom(servers.OldGameData);
			return storage;
		}

		private static InMemoryUserData Users(Recording recording) => new((JArray)recording.Created["players"]!);

		private static string[] Players(Recording recording) => ViewParityTests.Players(recording);

		private static (string creator, string other) CreatorAndOther(Recording recording)
		{
			var creator = (string)recording.Created["createdBy"]!;
			return (creator, Players(recording).Single(p => p != creator));
		}
	}
}
