using System.Threading.Tasks;
using Engine.Test.DataAccess;
using GaiaProject.Engine.DataAccess;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Server.Test
{
	/// <summary>
	/// The new stored format on real data: the game and its initial state as the recording created them, and both again
	/// after every recorded line, as the in-memory storage holds them.
	/// </summary>
	public class StoredFormatProofTests
	{
		[Theory]
		[MemberData(nameof(ReplayTests.Recordings), MemberType = typeof(ReplayTests))]
		public async Task EveryRecordedStateIsEquivalent(string recording)
		{
			var loaded = Recording.Load(recording);
			var created = loaded.Created;
			var where = $"{recording} line {created["seq"]}";
			StoredFormat.AssertEquivalent(BsonGameDocumentSerializer.FromJson<GaiaProject.Engine.Model.GaiaProjectGame>((string)created["gameDocument"]!), $"{where} game");
			StoredFormat.AssertEquivalent(BsonGameDocumentSerializer.FromJson<GaiaProject.Engine.Model.InitialGaiaProjectGameState>((string)created["initialStateDocument"]!), $"{where} initial state");

			var states = 0;
			await SnapshotServer.Replay(loaded, async (server, index, context) =>
			{
				StoredFormat.AssertEquivalent(await server.GameData.GetGame(loaded.GameId), $"{context} game");
				var initialState = await server.GameData.GetInitialGameState(loaded.GameId);
				if (initialState != null)
				{
					StoredFormat.AssertEquivalent(initialState, $"{context} initial state");
				}
				states++;
			});
			Assert.Equal(loaded.Lines.Count, states);
		}
	}
}
