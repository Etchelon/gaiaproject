using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Endpoint.Test.Fakes;
using GaiaProject.Endpoint.Hubs;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Endpoint.Test
{
	/// <summary>
	/// The new server's game views equal the old server's on every recorded state. Each recording is replayed against the
	/// old server; after the created line and after every later line, the old server's game storage is copied into the
	/// new server's and both are asked the same questions, their answers compared in strict mode.
	/// </summary>
	public class ViewParityTests
	{
		/// <summary>A signed-in user who plays in no recorded game and has no profile.</summary>
		private const string StrangerId = "00000000-0000-4000-8000-00000000c0de";

		/// <summary>The game lists, at the created line, at four evenly spaced lines and at the last line; each answer kept as a snapshot.</summary>
		[Theory]
		[MemberData(nameof(ReplayTestsBase<GaiaHub>.Recordings), MemberType = typeof(ReplayTestsBase<GaiaHub>))]
		public async Task ListsAreEqual(string recording)
		{
			var loaded = Recording.Load(recording);
			var last = loaded.Lines.Count - 1;
			var checkpoints = Enumerable.Range(0, 6).Select(i => i * last / 5).ToHashSet();
			await Replay(loaded, async (servers, index, where) =>
			{
				if (checkpoints.Contains(index))
				{
					servers.Snapshots = new Snapshots($"ViewParityTests/ListsAreEqual/{where}", Snapshots.At(loaded, index), numbered: false);
					await CompareLists(servers, Players(loaded));
				}
			});
		}

		/// <summary>Game/{id} after every line, for each player, an anonymous visitor and a signed-in stranger.</summary>
		[Theory]
		[MemberData(nameof(ReplayTestsBase<GaiaHub>.Recordings), MemberType = typeof(ReplayTestsBase<GaiaHub>))]
		public async Task GameViewsAreEqual(string recording)
		{
			var loaded = Recording.Load(recording);
			await Replay(loaded, async (servers, _, where) =>
			{
				foreach (var (viewer, asUser) in Viewers(Players(loaded), anonymous: true))
				{
					await servers.AssertSame(HttpMethod.Get, $"api/GaiaProject/Game/{loaded.GameId}", asUser, context: $"{where} viewer {viewer}");
				}
			});
		}

		private static async Task CompareLists(TwoServers servers, string[] players)
		{
			foreach (var kind in new[] { "waiting", "finished", "active" })
			{
				var paths = players
					.Select(p => $"api/GaiaProject/UserGames?kind={kind}&userId={p}")
					.Prepend($"api/GaiaProject/UserGames?kind={kind}");
				foreach (var path in paths)
				{
					foreach (var (viewer, asUser) in Viewers(players, anonymous: false))
					{
						await servers.AssertSame(HttpMethod.Get, path, asUser, context: Label($"{path} as {viewer}", players));
					}
				}
			}
			foreach (var kind in new[] { "active", "finished" })
			{
				foreach (var paging in new[] { "", "&page=0&pageSize=1" })
				{
					foreach (var (viewer, asUser) in Viewers(players, anonymous: true))
					{
						var path = $"api/GaiaProject/AllGames?kind={kind}{paging}";
						await servers.AssertSame(HttpMethod.Get, path, asUser, context: Label($"{path} as {viewer}", players));
					}
				}
			}
			// kind is required: the old server answers a 400 validation problem without it
			foreach (var path in new[] { "api/GaiaProject/UserGames", "api/GaiaProject/UserGames?kind=", "api/GaiaProject/AllGames", "api/GaiaProject/AllGames?kind=" })
			{
				await servers.AssertSame(HttpMethod.Get, path, players[0], context: Label($"{path} as {players[0]}", players));
			}
		}

		/// <summary>
		/// Replays the recording against the old server and calls compare after the created line and after every later
		/// line, once the new server holds a copy of the old server's games.
		/// </summary>
		internal static async Task Replay(Recording recording, Func<TwoServers, int, string, Task> compare)
		{
			var created = recording.Created;
			var gameData = new InMemoryGameData();
			gameData.Add(recording.GameId, (string)created["gameDocument"]!, (string)created["initialStateDocument"]!);
			using var servers = new TwoServers(gameData, new InMemoryUserData((JArray)created["players"]!));
			await compare(servers, 0, $"{recording.Name} line {created["seq"]}");

			for (var index = 1; index < recording.Lines.Count; index++)
			{
				var line = recording.Lines[index];
				var where = $"{recording.Name} line {line["seq"]}";
				var (method, path, body) = RequestOf(recording, line, where);
				using (var response = await servers.SendOld(method, path, (string)line["playerId"]!, body))
				{
					// The old server must walk the recorded game, or the states compared are not the recorded ones
					Assert.True((int)response.StatusCode == (int)line["status"]!, $"{where}: old server: status {(int)response.StatusCode}, recorded {line["status"]}");
				}
				servers.NewGameData.CopyFrom(servers.OldGameData);
				await compare(servers, index, where);
			}
		}

		/// <summary>The request a recorded line (after the created one) stands for.</summary>
		internal static (HttpMethod method, string path, string? body) RequestOf(Recording recording, JObject line, string where)
		{
			return (string)line["kind"]! switch
			{
				"action" => (HttpMethod.Post, $"api/GaiaProject/Action/{recording.GameId}", line["request"]!.ToString(Formatting.None)),
				"rollback" => (HttpMethod.Get, $"api/GaiaProject/RollbackGameAtAction/{recording.GameId}?actionId={(int)line["actionId"]!}", null),
				var kind => throw new InvalidOperationException($"{where}: unknown kind {kind}"),
			};
		}

		internal static string[] Players(Recording recording)
		{
			return ((JArray)recording.Created["players"]!).Select(p => (string)p["id"]!).ToArray();
		}

		/// <summary>The text with each player's id written as player1, player2... in the order given: names a snapshot.</summary>
		internal static string Label(string text, string[] players)
		{
			return players.Select((p, i) => (p, i)).Aggregate(text, (label, player) => label.Replace(player.p, $"player{player.i + 1}"));
		}

		/// <summary>Each player, a signed-in stranger and, when asked, an anonymous visitor (no user).</summary>
		internal static IEnumerable<(string viewer, string? asUser)> Viewers(string[] players, bool anonymous)
		{
			var viewers = players.Select(p => (p, (string?)p)).Append(("stranger", StrangerId));
			return anonymous ? viewers.Append(("anonymous", null)) : viewers;
		}
	}
}
