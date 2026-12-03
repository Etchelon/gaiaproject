using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Server.Test.Fakes;
using GaiaProject.Engine.DataAccess;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Server.Test
{
	/// <summary>The game view in the cases the recordings never reach.</summary>
	public class GameViewsTests
	{
		private const string RecordingName = "full-2p-basic";

		/// <summary>Replayed once for all the cases.</summary>
		private static readonly Lazy<Task<string>> Ended = new(() => LastDocument(Recording.Load(RecordingName)));

		/// <summary>
		/// The collections of a game document that the view reads and turns into an empty array when they are null (as the
		/// old mapping did). (Others, such as a player's incomes or a hex's buildings, make the view fail: that is not tested here.)
		/// </summary>
		public static TheoryData<string> OptionalCollections() => new()
		{
			"GameLogs",
			"GameLogs[*].SubLogs",
			"Players[*].State.Gaiaformers",
			"Players[*].State.FederationTokens",
			"Players[*].State.KnownPlanetTypes",
			"Players[*].State.ColonizedSectors",
			"Players[*].State.AdvancedTechnologyTiles",
			"BoardState.Federations.Tokens",
			"BoardState.RoundBoosters.AvailableRoundBooster",
			"BoardState.ScoringBoard.ScoringTiles",
			"BoardState.ScoringBoard.FinalScoring1.Players",
			"BoardState.ScoringBoard.FinalScoring2.Players",
			"BoardState.ResearchBoard.Tracks",
			"BoardState.ResearchBoard.FreeStandardTiles",
			"BoardState.ResearchBoard.PowerActions",
			"BoardState.ResearchBoard.QicActions",
		};

		/// <summary>
		/// Each collection set to null, alone, in two documents of a recorded game: the created one (the setup, with an
		/// active player) and the last one (the game has ended, after federations and a full log). Every viewer gets a 200
		/// and the answer its snapshot holds; with nothing nulled (a collection the created document does not have yet) the
		/// view is the recorded one, which other snapshots keep: a 200 is all that is checked.
		/// </summary>
		[Theory]
		[MemberData(nameof(OptionalCollections))]
		public async Task NullCollectionsBecomeEmptyArrays(string path)
		{
			var recording = Recording.Load(RecordingName);
			var created = recording.Created;
			var documents = new[] { ("created", (string)created["gameDocument"]!), ("ended", await Ended.Value) };
			foreach (var (state, json) in documents)
			{
				var document = JObject.Parse(json);
				var nulled = document.SelectTokens(path).ToList();
				Assert.True(nulled.Count > 0 || state == "created", $"{state}: {path} is not in the document");
				nulled.ForEach(t => t.Replace(JValue.CreateNull()));

				var gameData = new InMemoryGameData();
				gameData.Add(recording.GameId, document.ToString(Formatting.None), (string)created["initialStateDocument"]!);
				var storage = Snapshots.At(recording, state == "created" ? 0 : recording.Lines.Count - 1, $"{path} set to null");
				using var server = new SnapshotServer(gameData, new InMemoryUserData((JArray)created["players"]!))
				{
					Snapshots = nulled.Count == 0 ? null : new Snapshots($"GameViewsTests/{path} null in the {state} document", storage, numbered: false),
				};
				var players = recording.Players;
				var route = $"api/GaiaProject/Game/{recording.GameId}";
				foreach (var (viewer, asUser) in SnapshotServer.Viewers(players, anonymous: true))
				{
					var where = $"{state} document, {path} null, viewer {viewer}";
					if (nulled.Count == 0)
					{
						using var response = await server.Send(HttpMethod.Get, route, asUser);
						Assert.True(response.StatusCode == HttpStatusCode.OK, $"{where}: status {(int)response.StatusCode}");
						continue;
					}
					var status = await server.AssertSnapshot(HttpMethod.Get, route, asUser, context: $"viewer {SnapshotServer.Label(viewer, players)}");
					Assert.True(status == HttpStatusCode.OK, $"{where}: status {(int)status}");
				}
			}
		}

		/// <summary>A base game's map is sent as before the Lost Fleet: no sector names a tile kind, no hex a ship.</summary>
		[Fact]
		public async Task ABaseGamesMapNamesNoTileKindAndNoShip()
		{
			var recording = Recording.Load("opening-2p");
			var created = recording.Created;
			var gameData = new InMemoryGameData();
			gameData.Add(recording.GameId, (string)created["gameDocument"]!, (string)created["initialStateDocument"]!);
			using var server = new SnapshotServer(gameData, new InMemoryUserData((JArray)created["players"]!));
			var (_, asUser) = SnapshotServer.Viewers(recording.Players, anonymous: true).First();

			using var response = await server.Send(HttpMethod.Get, $"api/GaiaProject/Game/{recording.GameId}", asUser);
			Assert.Equal(HttpStatusCode.OK, response.StatusCode);
			var view = JObject.Parse(await response.Content.ReadAsStringAsync());

			var sectors = view.SelectTokens("$..boardState.map.sectors[*]").Cast<JObject>().ToList();
			Assert.NotEmpty(sectors);
			Assert.All(sectors, s => Assert.False(s.ContainsKey("tileKind")));
			var hexes = sectors.SelectMany(s => s["hexes"]!).Cast<JObject>().ToList();
			Assert.NotEmpty(hexes);
			Assert.All(hexes, h => Assert.False(h.ContainsKey("spaceship")));
		}

		/// <summary>A base game's views name no ship on the board and no shuttle count on a player.</summary>
		[Fact]
		public async Task ABaseGamesViewsNameNoShipsAndNoShuttles()
		{
			var view = await ViewOfOpeningGame(_ => { });

			var boards = view.SelectTokens("$..boardState").Cast<JObject>().ToList();
			var states = view.SelectTokens("$..players[*].state").Cast<JObject>().ToList();
			Assert.NotEmpty(boards);
			Assert.NotEmpty(states);
			Assert.All(boards, b => Assert.False(b.ContainsKey("ships")));
			Assert.All(states, s => Assert.False(s.ContainsKey("shuttlesLeft")));
		}

		/// <summary>A base game's Gaiaformers are sent as before the Lost Fleet: none names a retirement.</summary>
		[Fact]
		public async Task ABaseGamesGaiaformersNameNoRetirement()
		{
			// The opening document has no Gaiaformer yet: give each player the unlocked and the locked ones a base game has
			var view = await ViewOfOpeningGame(document =>
			{
				foreach (var state in document.SelectTokens("Players[*].State").Cast<JObject>())
				{
					state["Gaiaformers"] = new JArray(
						new JObject { ["Id"] = 0, ["Unlocked"] = true, ["Available"] = true },
						new JObject { ["Id"] = 1, ["Unlocked"] = true, ["Available"] = false, ["OnHexId"] = "1-1" },
						new JObject { ["Id"] = 2, ["Unlocked"] = false, ["Available"] = false });
				}
			});

			var gaiaformers = view.SelectTokens("$..state.availableGaiaformers[*]").Cast<JObject>().ToList();
			Assert.NotEmpty(gaiaformers);
			Assert.All(gaiaformers, g => Assert.False(g.ContainsKey("retired")));
		}

		/// <summary>A retired Gaiaformer stays in the list, marked, and counts as neither usable nor unlocked.</summary>
		[Fact]
		public async Task ARetiredGaiaformerIsShownRetiredAndCountedNowhere()
		{
			var view = await ViewOfOpeningGame(document =>
			{
				foreach (var state in document.SelectTokens("Players[*].State").Cast<JObject>())
				{
					state["Gaiaformers"] = new JArray(
						new JObject { ["Id"] = 0, ["Unlocked"] = true, ["Available"] = true },
						new JObject { ["Id"] = 1, ["Unlocked"] = true, ["Available"] = false, ["Retired"] = true },
						new JObject { ["Id"] = 2, ["Unlocked"] = false, ["Available"] = false });
				}
			});

			var states = view.SelectTokens("$..players[*].state").Cast<JObject>().ToList();
			Assert.NotEmpty(states);
			Assert.All(states, state =>
			{
				var listed = state["availableGaiaformers"]!.Cast<JObject>().ToList();
				Assert.Equal(2, listed.Count);
				Assert.Single(listed, g => g.Value<bool?>("retired") == true);
				Assert.Equal(1, (int)state["usableGaiaformers"]!);
				Assert.Equal(1, (int)state["unlockedGaiaformers"]!);
			});
		}

		/// <summary>The view an anonymous viewer gets of the first document of a recorded base game, which the change is applied to first.</summary>
		private static async Task<JObject> ViewOfOpeningGame(Action<JObject> change)
		{
			var recording = Recording.Load("opening-2p");
			var created = recording.Created;
			var document = JObject.Parse((string)created["gameDocument"]!);
			change(document);
			var gameData = new InMemoryGameData();
			gameData.Add(recording.GameId, document.ToString(Formatting.None), (string)created["initialStateDocument"]!);
			using var server = new SnapshotServer(gameData, new InMemoryUserData((JArray)created["players"]!));
			var (_, asUser) = SnapshotServer.Viewers(recording.Players, anonymous: true).First();

			using var response = await server.Send(HttpMethod.Get, $"api/GaiaProject/Game/{recording.GameId}", asUser);
			Assert.Equal(HttpStatusCode.OK, response.StatusCode);
			return JObject.Parse(await response.Content.ReadAsStringAsync());
		}

		/// <summary>The stored document once the whole recording has been walked on the server.</summary>
		private static async Task<string> LastDocument(Recording recording)
		{
			var last = recording.Lines.Count - 1;
			string? document = null;
			await SnapshotServer.Replay(recording, async (server, index, _) =>
			{
				if (index == last)
				{
					document = GameDocumentSerializer.ToJson(await server.GameData.GetGame(recording.GameId));
				}
			});
			return document!;
		}
	}
}
