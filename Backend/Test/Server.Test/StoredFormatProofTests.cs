using System.Threading.Tasks;
using GaiaProject.Engine.DataAccess;
using GaiaProject.Engine.Model;
using Xunit;

namespace Server.Test
{
	/// <summary>
	/// The stored format on real data: the game and its initial state as the recording created them, and both again
	/// after every recorded line, as the in-memory storage holds them, are written again unchanged once read back.
	/// </summary>
	public class StoredFormatProofTests
	{
		[Theory]
		[MemberData(nameof(ReplayTests.Recordings), MemberType = typeof(ReplayTests))]
		public async Task EveryRecordedStateRoundTrips(string recording)
		{
			var loaded = Recording.Load(recording);
			var created = loaded.Created;
			var where = $"{recording} line {created["seq"]}";
			AssertRoundTrips(GameDocumentSerializer.FromJson<GaiaProjectGame>((string)created["gameDocument"]!), $"{where} game");
			AssertRoundTrips(GameDocumentSerializer.FromJson<InitialGaiaProjectGameState>((string)created["initialStateDocument"]!), $"{where} initial state");

			var states = 0;
			await SnapshotServer.Replay(loaded, async (server, index, context) =>
			{
				AssertRoundTrips(await server.GameData.GetGame(loaded.GameId), $"{context} game");
				var initialState = await server.GameData.GetInitialGameState(loaded.GameId);
				if (initialState != null)
				{
					AssertRoundTrips(initialState, $"{context} initial state");
				}
				states++;
			});
			Assert.Equal(loaded.Lines.Count, states);
		}

		/// <summary>
		/// Compared from the second generation on: an ended game's stored text has no Actions, and reads back with an
		/// empty list that is then written.
		/// </summary>
		private static void AssertRoundTrips<T>(T document, string context)
		{
			var json = GameDocumentSerializer.ToJson(document);
			Assert.True(GameDocumentSerializer.ToJson(GameDocumentSerializer.FromJson<T>(json)) == json, $"{context}: the stored document changes once read back");
		}
	}
}
