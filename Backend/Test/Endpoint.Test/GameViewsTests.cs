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
		/// The collections of a game document that the view reads and the old mapping turns into an empty array when they
		/// are null. (Others, such as a player's incomes or a hex's buildings, make both servers fail: that is not tested here.)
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
		/// active player) and the last one (the game has ended, after federations and a full log). The old server must
		/// answer 200, and both must answer the same for every viewer, in strict mode; each answer is kept as a snapshot.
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
				using var servers = new TwoServers(gameData, new InMemoryUserData((JArray)created["players"]!))
				{
					// Nothing nulled: the document as recorded, whose views other snapshots keep
					Snapshots = nulled.Count == 0 ? null : new Snapshots($"GameViewsTests/{path} null in the {state} document", storage, numbered: false),
				};
				var players = ViewParityTests.Players(recording);
				var route = $"api/GaiaProject/Game/{recording.GameId}";
				foreach (var (viewer, asUser) in ViewParityTests.Viewers(players, anonymous: true))
				{
					var where = $"{state} document, {path} null, viewer {viewer}";
					using (var old = await servers.SendOld(HttpMethod.Get, route, asUser))
					{
						Assert.True(old.StatusCode == HttpStatusCode.OK, $"{where}: old server: status {(int)old.StatusCode}");
					}
					await servers.AssertSame(HttpMethod.Get, route, asUser, context: $"viewer {ViewParityTests.Label(viewer, players)}");
				}
			}
		}

		/// <summary>The stored document once the whole recording has been replayed against the old server.</summary>
		private static async Task<string> LastDocument(Recording recording)
		{
			var last = recording.Lines.Count - 1;
			string? document = null;
			await ViewParityTests.Replay(recording, async (servers, index, _) =>
			{
				if (index == last)
				{
					document = GameDocumentSerializer.ToJson(await servers.OldGameData.GetGame(recording.GameId));
				}
			});
			return document!;
		}
	}
}
