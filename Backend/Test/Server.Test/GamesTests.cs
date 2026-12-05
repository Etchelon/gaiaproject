using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Server.Test.Fakes;
using GaiaProject.Engine.Enums;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Server.Test
{
	/// <summary>
	/// The routes that change a game (Action, CreateGame, RollbackGameAtAction, GetNotes, SaveNotes, DeleteGame) answer
	/// as their snapshots say, on storage the server reaches by walking a recording mid-game or until a full game has
	/// ended (the snapshots were taken while the old server answered the same); and the rows of the spec's "Deliberate
	/// differences" table that concern them answer as the table says.
	/// </summary>
	public class GamesTests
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
			using var server = new SnapshotServer(storage, Users(recording)) { Snapshots = MidGameSnapshots(recording, "Notes") };
			var (creator, other) = CreatorAndOther(recording);
			var notes = $"{Games}/GetNotes/{recording.GameId}";
			var save = $"{Games}/SaveNotes/{recording.GameId}";

			await server.AssertSnapshot(HttpMethod.Get, notes, creator, context: "no notes");
			await server.AssertSnapshot(HttpMethod.Get, notes, null, context: "anonymous");
			await server.AssertSnapshot(HttpMethod.Put, save, creator, """{"notes":"hello"}""", context: "save");
			await server.AssertSnapshot(HttpMethod.Get, notes, creator, context: "saved");
			await server.AssertSnapshot(HttpMethod.Get, notes, other, context: "another player's");
			foreach (var body in new[] { """{"notes":null}""", "{}", """{"notes":""}""", """{"notes":"  "}""", "" })
			{
				await server.AssertSnapshot(HttpMethod.Put, save, creator, body, context: $"save {body}");
			}
			await server.AssertSnapshot(HttpMethod.Put, save, creator, context: "save without a body");
			await server.AssertSnapshot(HttpMethod.Put, save, creator, """{"Notes":"PascalCase"}""", context: "save PascalCase");
			await server.AssertSnapshot(HttpMethod.Get, notes, creator, context: "saved again");
			await server.AssertSnapshot(HttpMethod.Put, save, null, """{"notes":"anonymous"}""", context: "anonymous");
		}

		/// <summary>CheckFederation judges and changes nothing; the ended game is the end of full-2p-new, which holds no federation move.</summary>
		[Fact]
		public async Task CheckFederation()
		{
			var (recording, storage) = await MidGame();
			var active = (await storage.GetGame(recording.GameId)).ActivePlayerId;
			var notActive = recording.Players.Single(p => p != active);
			using var server = new SnapshotServer(storage, Users(recording)) { Snapshots = MidGameSnapshots(recording, "CheckFederation") };
			var check = $"{Games}/CheckFederation/{recording.GameId}";

			await server.AssertSnapshot(HttpMethod.Post, check, null, """{"selectedBuildings":[],"selectedSatellites":[]}""", context: "anonymous");
			await server.AssertSnapshot(HttpMethod.Post, check, notActive, """{"selectedBuildings":[],"selectedSatellites":[]}""", context: "not the active player");
			await server.AssertSnapshot(HttpMethod.Post, check, active, """{"selectedBuildings":[],"selectedSatellites":[]}""", context: "empty selection");
			await server.AssertSnapshot(HttpMethod.Post, check, active, """{"selectedBuildings":["nowhere"],"selectedSatellites":[]}""", context: "unknown hex");
			await server.AssertSnapshot(HttpMethod.Post, check, active, "{}", context: "missing list");
			await server.AssertSnapshot(HttpMethod.Post, check, active, context: "no body");
			await server.AssertSnapshot(HttpMethod.Post, $"{Games}/CheckFederation/000000000000000000000000", active, """{"selectedBuildings":[],"selectedSatellites":[]}""", context: "unknown game");

			var ended = Recording.Load("full-2p-new");
			var endedStorage = await LastStorage(ended);
			Assert.NotNull((await endedStorage.GetGame(ended.GameId)).Ended);
			using var endedServer = new SnapshotServer(endedStorage, Users(ended))
			{
				Snapshots = new Snapshots("GamesTests/CheckFederationEnded", Snapshots.At(ended, ended.Lines.Count - 1)),
			};
			await endedServer.AssertSnapshot(HttpMethod.Post, $"{Games}/CheckFederation/{ended.GameId}", ended.Players[0], """{"selectedBuildings":[],"selectedSatellites":[]}""", context: "ended game");
		}

		[Fact]
		public async Task DeleteGame()
		{
			var (recording, storage) = await MidGame();
			using var server = new SnapshotServer(storage, Users(recording)) { Snapshots = MidGameSnapshots(recording, "DeleteGame") };
			var (creator, other) = CreatorAndOther(recording);
			var delete = $"{Games}/DeleteGame/{recording.GameId}";

			await server.AssertSnapshot(HttpMethod.Delete, delete, null, context: "anonymous");
			await server.AssertSnapshot(HttpMethod.Delete, delete, other, context: "non-creator");
			await server.AssertSnapshot(HttpMethod.Delete, delete, creator, context: "creator");
			await server.AssertSnapshot(HttpMethod.Get, $"{Games}/Game/{recording.GameId}", creator, context: "deleted");
		}

		[Fact]
		public async Task RollbackGameAtAction()
		{
			var (recording, storage) = await MidGame();
			using var server = new SnapshotServer(storage, Users(recording)) { Snapshots = MidGameSnapshots(recording, "RollbackGameAtAction") };
			var (creator, other) = CreatorAndOther(recording);
			var rollback = $"{Games}/RollbackGameAtAction/{recording.GameId}";

			await server.AssertSnapshot(HttpMethod.Get, rollback, creator, context: "no actionId");
			await server.AssertSnapshot(HttpMethod.Get, rollback + "?actionId=0", creator, context: "actionId 0");
			await server.AssertSnapshot(HttpMethod.Get, rollback, other, context: "non-creator, no actionId");
			await server.AssertSnapshot(HttpMethod.Get, rollback + "?actionId=2", null, context: "anonymous");
			await server.AssertSnapshot(HttpMethod.Get, rollback + "?actionId=2", other, context: "non-creator");
			await server.AssertSnapshot(HttpMethod.Get, rollback + "?actionId=2", creator, context: "creator");
			await AssertViews(server, recording.GameId, recording.Players, "after the rollback");
		}

		/// <summary>An ended game cannot be deleted or rolled back: the Engine throws, a 500.</summary>
		[Fact]
		public async Task EndedGame()
		{
			var recording = Recording.Load("full-2p-basic");
			var storage = await LastStorage(recording);
			Assert.NotNull((await storage.GetGame(recording.GameId)).Ended);
			using var server = new SnapshotServer(storage, Users(recording))
			{
				Snapshots = new Snapshots("GamesTests/EndedGame", Snapshots.At(recording, recording.Lines.Count - 1)),
			};
			var (creator, other) = CreatorAndOther(recording);

			await server.AssertSnapshot(HttpMethod.Get, $"{Games}/RollbackGameAtAction/{recording.GameId}?actionId=1", other, context: "rollback, non-creator");
			await server.AssertSnapshot(HttpMethod.Get, $"{Games}/RollbackGameAtAction/{recording.GameId}?actionId=1", creator, context: "rollback, creator");
			await server.AssertSnapshot(HttpMethod.Delete, $"{Games}/DeleteGame/{recording.GameId}", other, context: "delete, non-creator");
			await server.AssertSnapshot(HttpMethod.Delete, $"{Games}/DeleteGame/{recording.GameId}", creator, context: "delete, creator");
			await server.AssertSnapshot(HttpMethod.Post, $"{Games}/Action/{recording.GameId}", creator, """{"Type":16}""", context: "action");
		}

		[Fact]
		public async Task CreateGame()
		{
			var recording = Recording.Load("opening-2p");
			var snapshots = new Snapshots("GamesTests/CreateGame",
				Snapshots.Built("no games; the profiles of the players of opening-2p; {created game} is the id of the game the test creates, {created slug} its slug", wallClockWritten: true));
			using var server = new SnapshotServer(new InMemoryGameData(), Users(recording)) { Snapshots = snapshots };
			var (creator, other) = CreatorAndOther(recording);
			var create = $"{Games}/CreateGame";

			await server.AssertSnapshot(HttpMethod.Post, create, NoProfileId, CreateCommand(creator), context: "creator without a profile");
			await server.AssertSnapshot(HttpMethod.Post, create, null, CreateCommand(other), context: "anonymous");
			await server.AssertSnapshot(HttpMethod.Post, create, creator, "{}", context: "no players");
			await server.AssertSnapshot(HttpMethod.Post, create, creator, """{"playerIds":[],"options":{}}""", context: "empty players");
			await server.AssertSnapshot(HttpMethod.Post, create, creator, "", context: "empty body");
			await server.AssertSnapshot(HttpMethod.Post, create, creator, context: "no body");
			await server.AssertSnapshot(HttpMethod.Post, create, NoProfileId, "", context: "empty body, creator without a profile");

			// Random: status and content type, an id of 24 hex characters, and the game it names viewed by everyone
			using (var created = await server.Send(HttpMethod.Post, create, creator, CreateCommand(other)))
			{
				Assert.Equal(HttpStatusCode.OK, created.StatusCode);
				var answer = await created.Content.ReadAsStringAsync();
				var json = JsonContract.Parse(answer);
				var id = (string)json["id"]!;
				var slug = (string)json["slug"]!;
				Assert.Matches("^[0-9a-f]{24}$", id);
				Assert.NotNull(await server.GameData.GetGame(id));
				snapshots.Check(HttpMethod.Post, create, creator, CreateCommand(other), "created", created, answer, bodyNotStored: "the id and slug of the new game, random");

				snapshots.Alias(id, "{created game}");
				foreach (var (viewer, asUser) in SnapshotServer.Viewers(recording.Players, anonymous: true))
				{
					var status = await server.AssertSnapshot(HttpMethod.Get, $"{Games}/Game/{id}", asUser,
						context: $"created game, viewer {SnapshotServer.Label(viewer, recording.Players)}", bodyNotStored: NewGameView);
					Assert.Equal(HttpStatusCode.OK, status);
				}

				snapshots.Alias(slug, "{created slug}");
				Assert.Equal(HttpStatusCode.OK, await server.AssertSnapshot(HttpMethod.Get, $"{Games}/GameBySlug/{slug}", creator,
					context: "created game by slug", bodyNotStored: NewGameView));
				Assert.Equal(HttpStatusCode.NotFound, await server.AssertSnapshot(HttpMethod.Get, $"{Games}/GameBySlug/no-such-game-000000", creator,
					context: "unknown slug"));
			}
		}

		private static string LostFleetCommand(string otherPlayer, string expansion = "1") =>
			CreateCommand(otherPlayer).Replace("\"options\":{", $"\"options\":{{\"expansion\":{expansion},");

		/// <summary>Game/{id} as the creator, as the other player and signed out, then the creator's list of active games: the "expansion" member of each answer.</summary>
		private static async Task<JToken?[]> ExpansionInEveryView(SnapshotServer server, string gameId, string creator, string other)
		{
			var views = new List<JToken?>();
			foreach (var asUser in new string?[] { creator, other, null })
			{
				using var view = await server.Send(HttpMethod.Get, $"{Games}/Game/{gameId}", asUser);
				var body = await view.Content.ReadAsStringAsync();
				Assert.True(view.StatusCode == HttpStatusCode.OK, $"Game/{gameId} as {asUser}: {(int)view.StatusCode} {body}");
				views.Add(JObject.Parse(body));
			}
			using var list = await server.Send(HttpMethod.Get, $"{Games}/UserGames?kind=active", creator);
			var items = JArray.Parse(await list.Content.ReadAsStringAsync());
			views.Add(Assert.Single(items));
			return views.ToArray();
		}

		[Fact]
		public async Task CreateGame_WithTheLostFleet_SaysSoInEveryView()
		{
			var recording = Recording.Load("opening-2p");
			using var server = new SnapshotServer(new InMemoryGameData(), Users(recording));
			var (creator, other) = CreatorAndOther(recording);
			var (gameId, _) = await Create(server, creator, LostFleetCommand(other));

			Assert.Equal(Expansion.LostFleet, (await server.GameData.GetGame(gameId)).Options.Expansion);
			foreach (var view in await ExpansionInEveryView(server, gameId, creator, other))
			{
				Assert.Equal(1, (int)view!["expansion"]!);
			}
		}

		/// <summary>
		/// A Lost Fleet game of 3 or 4 seats is created on the board of that many players (LF p.4-5): the game view's map has
		/// its shape, and at 4 seats 10 space sectors, 8 deep space tiles and 10 interspace tiles.
		/// </summary>
		[Theory]
		[InlineData(3, 9, 9, 8)]
		[InlineData(4, 10, 10, 10)]
		public async Task CreateGame_WithTheLostFleetForThreeOrFourSeats_DrawsItsBoard(int seats, int shape, int spaceSectors, int interspaceTiles)
		{
			var recording = Recording.Load("opening-2p");
			var (creator, other) = CreatorAndOther(recording);
			// opening-2p has two players: the others are copies of its second one under new ids
			var profiles = (JArray)recording.Created["players"]!.DeepClone();
			var invited = new List<string> { other };
			for (var seat = 3; seat <= seats; seat++)
			{
				var profile = (JObject)profiles.Single(p => (string)p["id"]! == other).DeepClone();
				profile["id"] = $"00000000-0000-4000-8000-00000000000{seat}";
				profile["username"] = $"seat{seat}";
				profiles.Add(profile);
				invited.Add((string)profile["id"]!);
			}
			using var server = new SnapshotServer(new InMemoryGameData(), new InMemoryUserData(profiles));
			var command = LostFleetCommand(other).Replace($"\"playerIds\":[\"{other}\"]", $"\"playerIds\":[{string.Join(",", invited.Select(id => $"\"{id}\""))}]");
			var (gameId, _) = await Create(server, creator, command);

			using var view = await server.Send(HttpMethod.Get, $"{Games}/Game/{gameId}", creator);
			var body = await view.Content.ReadAsStringAsync();
			Assert.True(view.StatusCode == HttpStatusCode.OK, $"Game/{gameId}: {(int)view.StatusCode} {body}");
			var map = JObject.Parse(body)["boardState"]!["map"]!;
			Assert.Equal(seats, (await server.GameData.GetGame(gameId)).Players.Count);
			Assert.Equal(shape, (int)map["shape"]!);
			var sectors = (JArray)map["sectors"]!;
			int Count(int? tileKind) => sectors.Count(s => (int?)s["tileKind"] == tileKind);
			// The wire values of TileKind, DeepSpace 1 and Interspace 2, written out: the website reads these numbers
			Assert.Equal((spaceSectors, 8, interspaceTiles), (Count(null), Count(1), Count(2)));
			Assert.Equal(spaceSectors + 8 + interspaceTiles, sectors.Count);
		}

		[Fact]
		public async Task CreateGame_BaseGame_NamesNoExpansionInAnyView()
		{
			var recording = Recording.Load("opening-2p");
			using var server = new SnapshotServer(new InMemoryGameData(), Users(recording));
			var (creator, other) = CreatorAndOther(recording);
			var (gameId, _) = await Create(server, creator, CreateCommand(other));

			foreach (var view in await ExpansionInEveryView(server, gameId, creator, other))
			{
				Assert.False(((JObject)view!).ContainsKey("expansion"));
			}
		}

		[Theory]
		[InlineData("7")]
		[InlineData("\"lost\"")]
		[InlineData("null")]
		public async Task CreateGame_WithAnUnknownExpansion_CreatesNoGame(string expansion)
		{
			var recording = Recording.Load("opening-2p");
			using var server = new SnapshotServer(new InMemoryGameData(), Users(recording));
			var (creator, other) = CreatorAndOther(recording);

			using var created = await server.Send(HttpMethod.Post, $"{Games}/CreateGame", creator, LostFleetCommand(other, expansion));
			Assert.NotEqual(HttpStatusCode.OK, created.StatusCode);
			using var list = await server.Send(HttpMethod.Get, $"{Games}/UserGames?kind=active", creator);
			Assert.Empty(JArray.Parse(await list.Content.ReadAsStringAsync()));
		}

		/// <summary>
		/// Factions picked in turn order: the first SelectRace, then the next player's with its numbers written as strings
		/// and a camelCase key. The log names the player through the username stamped on the action.
		/// </summary>
		[Fact]
		public async Task SelectRace()
		{
			var recording = Recording.Load("opening-2p");
			var snapshots = new Snapshots("GamesTests/SelectRace", Snapshots.Built(
				"no games, then a game created by the creator of opening-2p with its other player: {created game} is its id, {first} and {second} its players in the random turn order", wallClockWritten: true));
			using var server = new SnapshotServer(new InMemoryGameData(), Users(recording)) { Snapshots = snapshots };
			var (creator, other) = CreatorAndOther(recording);
			var (gameId, _) = await Create(server, creator, CreateCommand(other));
			var action = $"{Games}/Action/{gameId}";
			var players = new[] { creator, other };

			var first = (await server.GameData.GetGame(gameId)).ActivePlayerId;
			var second = players.Single(p => p != first);
			snapshots.Alias(gameId, "{created game}");
			snapshots.Alias(first, "{first}");
			snapshots.Alias(second, "{second}");
			var inTurnOrder = new[] { first, second };
			await server.AssertSnapshot(HttpMethod.Post, action, second, $$"""{"Type":1,"Race":{{(int)Race.Xenos}}}""", context: "not the active player");
			await server.AssertSnapshot(HttpMethod.Post, action, first, $$"""{"Type":1,"Race":{{(int)Race.Terrans}}}""", context: "first SelectRace");
			await AssertViews(server, gameId, inTurnOrder, "after the first SelectRace", NewGameView);
			await server.AssertSnapshot(HttpMethod.Post, action, second, $$"""{"Type":"1","race":"{{(int)Race.Xenos}}"}""", context: "second SelectRace");
			await AssertViews(server, gameId, inTurnOrder, "after the second SelectRace", NewGameView);

			var users = Users(recording);
			using var view = await server.Send(HttpMethod.Get, $"{Games}/Game/{gameId}", null);
			var logs = JsonContract.Parse(await view.Content.ReadAsStringAsync())["gameLogs"]!.ToString();
			foreach (var player in players)
			{
				Assert.Contains((await users.GetUser(player)).Username, logs);
			}
		}

		/// <summary>
		/// A game's slug survives a move and a rollback (both rebuild the game object, which must copy it), and the game is
		/// still found by it.
		/// </summary>
		[Fact]
		public async Task SlugSurvivesMoveAndRollback()
		{
			var recording = Recording.Load("opening-2p");
			using var server = new SnapshotServer(new InMemoryGameData(), Users(recording));
			var (creator, other) = CreatorAndOther(recording);
			var (gameId, slug) = await Create(server, creator, CreateCommand(other));
			Assert.Matches("^[a-z0-9-]+-[0-9]{6}$", slug);
			await AssertFoundBySlug(server, slug, gameId);

			await AssertHandled(server, gameId, (await server.GameData.GetGame(gameId)).ActivePlayerId, $$"""{"Type":1,"Race":{{(int)Race.Terrans}}}""");
			await AssertFoundBySlug(server, slug, gameId);

			await AssertStatus(server, HttpMethod.Get, $"{Games}/RollbackGameAtAction/{gameId}?actionId=1", creator, 204);
			await AssertFoundBySlug(server, slug, gameId);
		}

		/// <summary>{} is Type 0 (AdjustSectors) without its data; the Type key is read as written (PascalCase).</summary>
		[Fact]
		public async Task ActionErrors()
		{
			var (recording, storage) = await MidGame();
			using var server = new SnapshotServer(storage, Users(recording)) { Snapshots = MidGameSnapshots(recording, "ActionErrors") };
			var (creator, _) = CreatorAndOther(recording);
			var action = $"{Games}/Action/{recording.GameId}";

			await server.AssertSnapshot(HttpMethod.Post, action, creator, "{}", context: "{}");
			await server.AssertSnapshot(HttpMethod.Post, action, creator, """{"Type":999}""", context: "unknown Type");
			await server.AssertSnapshot(HttpMethod.Post, action, creator, """{"type":1,"Race":1}""", context: "camelCase type");
			await server.AssertSnapshot(HttpMethod.Post, action, creator, "", context: "empty body");
			await server.AssertSnapshot(HttpMethod.Post, action, creator, context: "no body");
			await server.AssertSnapshot(HttpMethod.Post, action, null, """{"Type":16}""", context: "anonymous");
			await server.AssertSnapshot(HttpMethod.Post, $"{Games}/Action/000000000000000000000000", creator, """{"Type":16}""", context: "unknown game");
		}

		/// <summary>The rows of the spec's "Deliberate differences" table that concern these routes: unknown game (the old server answered 500).</summary>
		[Fact]
		public async Task UnknownGameIsNotFound()
		{
			var (recording, storage) = await MidGame();
			using var server = new SnapshotServer(storage, Users(recording));
			var (creator, _) = CreatorAndOther(recording);
			const string unknown = "000000000000000000000000";

			await AssertStatus(server, HttpMethod.Delete, $"{Games}/DeleteGame/{unknown}", creator, 404);
			await AssertStatus(server, HttpMethod.Get, $"{Games}/RollbackGameAtAction/{unknown}?actionId=1", creator, 404);
		}

		/// <summary>
		/// The rows of the spec's "Deliberate differences" table that concern these routes: a creator whose profile no
		/// longer exists. The old server compared through a view it could not build (a 500); the new one reads the stored creator id.
		/// </summary>
		[Fact]
		public async Task CreatorWithoutProfileIsDecidedOnTheStoredId()
		{
			var (recording, storage) = await MidGame();
			var (creator, other) = CreatorAndOther(recording);
			var profiles = new JArray(((JArray)recording.Created["players"]!).Where(p => (string)p["id"]! != creator));
			using var server = new SnapshotServer(storage, new InMemoryUserData(profiles));
			var rollback = $"{Games}/RollbackGameAtAction/{recording.GameId}?actionId=2";
			var delete = $"{Games}/DeleteGame/{recording.GameId}";

			await AssertStatus(server, HttpMethod.Get, rollback, other, 401);
			await AssertStatus(server, HttpMethod.Get, rollback, creator, 204);
			await AssertStatus(server, HttpMethod.Delete, delete, other, 401);
			await AssertStatus(server, HttpMethod.Delete, delete, creator, 204);
		}

		/// <summary>
		/// Sectors rotated at setup in a game with the auction: the game is still shown to everyone, and the races are
		/// picked, then bid for. The auction's state used to be made only when the setup began with the race choice, so
		/// after the rotation Game/{id} answered 500 for everyone and SelectRace could not be handled.
		/// </summary>
		[Fact]
		public async Task SectorRotationThenAuction()
		{
			var recording = Recording.Load("opening-2p");
			using var server = new SnapshotServer(new InMemoryGameData(), Users(recording));
			var (creator, other) = CreatorAndOther(recording);
			var command = $$$"""{"playerIds":["{{{other}}}"],"options":{"factionSelectionMode":1,"turnOrderSelectionMode":0,"auction":true,"rotateSectorsInSetup":true,"mapShape":1,"startingVPs":10,"gameName":"rotation"}}""";
			var (gameId, _) = await Create(server, creator, command);
			var players = new[] { creator, other };

			await AssertHandled(server, gameId, (await server.GameData.GetGame(gameId)).ActivePlayerId, """{"Type":0,"Adjustments":[]}""");
			await AssertShown(server, gameId, players);
			await AssertHandled(server, gameId, (await server.GameData.GetGame(gameId)).ActivePlayerId, $$"""{"Type":1,"Race":{{(int)Race.Terrans}}}""");
			await AssertShown(server, gameId, players);
			await AssertHandled(server, gameId, (await server.GameData.GetGame(gameId)).ActivePlayerId, $$"""{"Type":1,"Race":{{(int)Race.Xenos}}}""");
			await AssertShown(server, gameId, players);
			Assert.Equal(SetupSubPhase.Auction, (await server.GameData.GetGame(gameId)).Setup.SubPhase);
		}

		/// <summary>Creates a game through CreateGame: its answer is the new game's id and slug.</summary>
		private static async Task<(string id, string slug)> Create(SnapshotServer server, string creator, string command)
		{
			using var created = await server.Send(HttpMethod.Post, $"{Games}/CreateGame", creator, command);
			var body = await created.Content.ReadAsStringAsync();
			Assert.True(created.StatusCode == HttpStatusCode.OK, $"CreateGame: {(int)created.StatusCode} {body}");
			var answer = JsonContract.Parse(body);
			return ((string)answer["id"]!, (string)answer["slug"]!);
		}

		/// <summary>GameBySlug/{slug} answers 200 with the game of that id, still holding the slug.</summary>
		private static async Task AssertFoundBySlug(SnapshotServer server, string slug, string gameId)
		{
			using var response = await server.Send(HttpMethod.Get, $"{Games}/GameBySlug/{slug}", null);
			var body = await response.Content.ReadAsStringAsync();
			Assert.True(response.StatusCode == HttpStatusCode.OK, $"GameBySlug/{slug}: {(int)response.StatusCode} {body}");
			var view = JsonContract.Parse(body);
			Assert.Equal(gameId, (string)view["id"]!);
			Assert.Equal(slug, (string)view["slug"]!);

			using var upper = await server.Send(HttpMethod.Get, $"{Games}/GameBySlug/{slug.ToUpperInvariant()}", null);
			Assert.Equal(HttpStatusCode.OK, upper.StatusCode);
			Assert.Equal(gameId, (string)JsonContract.Parse(await upper.Content.ReadAsStringAsync())["id"]!);
		}

		private static async Task AssertStatus(SnapshotServer server, HttpMethod method, string path, string asUser, int expected)
		{
			using var response = await server.Send(method, path, asUser);
			Assert.True((int)response.StatusCode == expected, $"{method} {path} as {asUser}: {(int)response.StatusCode}, expected {expected}");
		}

		private static async Task AssertHandled(SnapshotServer server, string gameId, string asUser, string action)
		{
			using var response = await server.Send(HttpMethod.Post, $"{Games}/Action/{gameId}", asUser, action);
			var body = await response.Content.ReadAsStringAsync();
			Assert.True(response.StatusCode == HttpStatusCode.OK && (bool)JsonContract.Parse(body)["handled"]!, $"{action}: {(int)response.StatusCode} {body}");
		}

		/// <summary>Game/{id} answers 200 to every player, a stranger and an anonymous visitor.</summary>
		private static async Task AssertShown(SnapshotServer server, string gameId, string[] players)
		{
			foreach (var (_, asUser) in SnapshotServer.Viewers(players, anonymous: true))
			{
				using var response = await server.Send(HttpMethod.Get, $"{Games}/Game/{gameId}", asUser);
				Assert.True(response.StatusCode == HttpStatusCode.OK, $"Game/{gameId} as {asUser}: {(int)response.StatusCode}");
			}
		}

		/// <summary>Game/{id} for every player, a stranger and an anonymous visitor: 200, and the answer its snapshot holds.</summary>
		private static async Task AssertViews(SnapshotServer server, string gameId, string[] players, string where, string? bodyNotStored = null)
		{
			foreach (var (viewer, asUser) in SnapshotServer.Viewers(players, anonymous: true))
			{
				var status = await server.AssertSnapshot(HttpMethod.Get, $"{Games}/Game/{gameId}", asUser,
					context: $"{where}, viewer {SnapshotServer.Label(viewer, players)}", bodyNotStored: bodyNotStored);
				Assert.Equal(HttpStatusCode.OK, status);
			}
		}

		private static Snapshots MidGameSnapshots(Recording recording, string test) =>
			new($"GamesTests/{test}", Snapshots.At(recording, recording.Lines.Count - 1));

		/// <summary>opening-2p at its last line: a game under way.</summary>
		private static async Task<(Recording recording, InMemoryGameData storage)> MidGame()
		{
			var recording = Recording.Load("opening-2p");
			return (recording, await LastStorage(recording));
		}

		/// <summary>The server's game storage once it has walked the whole recording.</summary>
		internal static async Task<InMemoryGameData> LastStorage(Recording recording)
		{
			var storage = new InMemoryGameData();
			await SnapshotServer.Replay(recording, (server, index, _) =>
			{
				if (index == recording.Lines.Count - 1)
				{
					storage.CopyFrom(server.GameData);
				}
				return Task.CompletedTask;
			});
			return storage;
		}

		internal static InMemoryUserData Users(Recording recording) => new((JArray)recording.Created["players"]!);

		internal static (string creator, string other) CreatorAndOther(Recording recording)
		{
			var creator = (string)recording.Created["createdBy"]!;
			return (creator, recording.Players.Single(p => p != creator));
		}
	}
}
