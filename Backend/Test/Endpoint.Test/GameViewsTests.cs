using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Endpoint.Test.Fakes;
using GaiaProject.Engine.DataAccess;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Endpoint.Test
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
