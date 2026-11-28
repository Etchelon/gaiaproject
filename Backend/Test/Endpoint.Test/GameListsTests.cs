using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Xunit;

namespace Endpoint.Test
{
	/// <summary>
	/// The game lists (UserGames, AllGames) answer as their snapshots say at six points of each recording: the created
	/// line, four evenly spaced lines and the last line, reached by walking the recording on the server.
	/// </summary>
	public class GameListsTests
	{
		[Theory]
		[MemberData(nameof(ReplayTests.Recordings), MemberType = typeof(ReplayTests))]
		public async Task AtSixPointsOfEachRecording(string recording)
		{
			var loaded = Recording.Load(recording);
			var last = loaded.Lines.Count - 1;
			var checkpoints = Enumerable.Range(0, 6).Select(i => i * last / 5).ToHashSet();
			await SnapshotServer.Replay(loaded, async (server, index, where) =>
			{
				if (checkpoints.Contains(index))
				{
					server.Snapshots = new Snapshots($"GameListsTests/{where}", Snapshots.At(loaded, index), numbered: false);
					await CheckLists(server, loaded.Players);
				}
			});
		}

		private static async Task CheckLists(SnapshotServer server, string[] players)
		{
			foreach (var kind in new[] { "waiting", "finished", "active" })
			{
				var paths = players
					.Select(p => $"api/GaiaProject/UserGames?kind={kind}&userId={p}")
					.Prepend($"api/GaiaProject/UserGames?kind={kind}");
				foreach (var path in paths)
				{
					foreach (var (viewer, asUser) in SnapshotServer.Viewers(players, anonymous: false))
					{
						await server.AssertSnapshot(HttpMethod.Get, path, asUser, context: SnapshotServer.Label($"{path} as {viewer}", players));
					}
				}
			}
			foreach (var kind in new[] { "active", "finished" })
			{
				foreach (var paging in new[] { "", "&page=0&pageSize=1" })
				{
					foreach (var (viewer, asUser) in SnapshotServer.Viewers(players, anonymous: true))
					{
						var path = $"api/GaiaProject/AllGames?kind={kind}{paging}";
						await server.AssertSnapshot(HttpMethod.Get, path, asUser, context: SnapshotServer.Label($"{path} as {viewer}", players));
					}
				}
			}
			// kind is required: a 400 validation problem without it
			foreach (var path in new[] { "api/GaiaProject/UserGames", "api/GaiaProject/UserGames?kind=", "api/GaiaProject/AllGames", "api/GaiaProject/AllGames?kind=" })
			{
				await server.AssertSnapshot(HttpMethod.Get, path, players[0], context: SnapshotServer.Label($"{path} as {players[0]}", players));
			}
		}
	}
}
