using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GaiaProject.Engine.DataAccess;
using GaiaProject.Engine.Model;
using Xunit;

namespace Server.Test.Fakes
{
	/// <summary>
	/// The fake must behave as SupabaseGameDataProvider does: these mirror SupabaseGameDataProviderTests of Engine.Test,
	/// which runs against the local Supabase stack.
	/// </summary>
	public class InMemoryGameDataTests
	{
		private readonly InMemoryGameData _provider = new();

		private static GaiaProjectGame NewGame(string firstPlayer = "11111111-1111-1111-1111-111111111111", string secondPlayer = "22222222-2222-2222-2222-222222222222")
		{
			var recording = Recording.Load(Recording.Names().First());
			var game = GameDocumentSerializer.FromJson<GaiaProjectGame>((string)recording.Created["gameDocument"]!);
			game.Id = null;
			game.Name = $"Test game {Guid.NewGuid():N}";
			game.Ended = null;
			game.Players[0].Id = game.Players[0].Username = firstPlayer;
			game.Players[1].Id = game.Players[1].Username = secondPlayer;
			game.CreatedBy = firstPlayer;
			return game;
		}

		[Fact]
		public async Task CreateThenGet_ReturnsTheSameDocument()
		{
			var game = NewGame();

			var id = await _provider.CreateGame(game);

			Assert.Matches("^[0-9a-f]{24}$", id);
			Assert.Equal(id, game.Id);
			var stored = await _provider.GetGame(id);
			Assert.Equal(GameDocumentSerializer.ToJson(game), GameDocumentSerializer.ToJson(stored));

			var initialState = await _provider.GetInitialGameState(id);
			Assert.Equal(id, initialState.GameId);
			Assert.Equal(game.Players.Select(p => p.Id), initialState.Players.Select(p => p.Id));
		}

		[Fact]
		public async Task RetriesOnASlugCollision()
		{
			var first = NewGame();
			var second = NewGame();
			second.Name = first.Name;
			var digits = new Queue<int>(new[] { 1, 1, 2 });
			var provider = new InMemoryGameData(() => digits.Dequeue());

			await provider.CreateGame(first);
			await provider.CreateGame(second);

			Assert.EndsWith("-000001", first.Slug);
			Assert.EndsWith("-000002", second.Slug);
			Assert.Equal(first.Id, (await provider.GetGameBySlug(first.Slug)).Id);
			Assert.Equal(second.Id, (await provider.GetGameBySlug(second.Slug)).Id);
		}

		[Fact]
		public async Task GivesUpAfterFiveCollisions()
		{
			var provider = new InMemoryGameData(() => 1);
			await provider.CreateGame(NewGame());
			var other = NewGame();
			other.Name = (await provider.GetUserGames("11111111-1111-1111-1111-111111111111")).Single().Name;

			await Assert.ThrowsAsync<InvalidOperationException>(() => provider.CreateGame(other));
		}

		[Fact]
		public async Task GetGameBySlugFindsTheGame()
		{
			var game = NewGame();
			await _provider.CreateGame(game);

			Assert.Equal(game.Id, (await _provider.GetGameBySlug(game.Slug)).Id);
			Assert.Null(await _provider.GetGameBySlug("no-such-game-000000"));
		}

		[Fact]
		public async Task GetGame_UnknownId_ReturnsNull()
		{
			Assert.Null(await _provider.GetGame(GameIds.New()));
		}

		[Fact]
		public async Task GetUserGames_FiltersByPlayerAndActivity()
		{
			var game = NewGame();
			var id = await _provider.CreateGame(game);
			var second = game.Players[1].Id;

			Assert.Contains(id, (await _provider.GetUserGames(second, onlyActive: true)).Select(g => g.Id));

			game.Ended = DateTime.UtcNow;
			await _provider.SaveGame(game);

			Assert.DoesNotContain(id, (await _provider.GetUserGames(second, onlyActive: true)).Select(g => g.Id));
			Assert.Contains(id, (await _provider.GetUserGames(second, onlyActive: false)).Select(g => g.Id));
			Assert.Empty(await _provider.GetUserGames("33333333-3333-3333-3333-333333333333", onlyActive: false));
		}

		[Fact]
		public async Task GetAllGames_NewestFirst_Paged_AndCounted()
		{
			var now = DateTime.UtcNow;
			var ids = new List<string>();
			for (var i = 0; i < 3; i++)
			{
				var game = NewGame();
				game.Created = now.AddSeconds(i);
				ids.Add(await _provider.CreateGame(game));
			}
			var ended = NewGame();
			ended.Created = now.AddSeconds(10);
			await _provider.CreateGame(ended);
			ended.Ended = now;
			await _provider.SaveGame(ended);

			var seen = new List<string>();
			for (var page = 0; ids.Except(seen).Any(); page++)
			{
				var games = await _provider.GetAllGames(true, page, 2);
				Assert.InRange(games.Length, 1, 2);
				seen.AddRange(games.Select(g => g.Id));
			}

			Assert.Equal(new[] { ids[2], ids[1], ids[0] }, seen);
			Assert.Equal(3, await _provider.CountAllGames(true));
			Assert.Equal(1, await _provider.CountAllGames(false));
			Assert.Equal(ended.Id, (await _provider.GetAllGames(false, 0, 5)).Single().Id);
		}

		[Fact]
		public async Task SaveGame_Ended_ClearsActionsAndDropsInitialStateAndNotes()
		{
			var game = NewGame();
			var id = await _provider.CreateGame(game);
			await _provider.SavePlayerNotes(game.Players[0].Id, id, "my notes");

			game.Ended = DateTime.UtcNow;
			await _provider.SaveGame(game);

			var stored = await _provider.GetGame(id);
			Assert.NotNull(stored.Ended);
			Assert.Empty(stored.Actions);
			Assert.Null(await _provider.GetInitialGameState(id));
			Assert.Null(await _provider.GetPlayerNotes(game.Players[0].Id, id));
		}

		[Fact]
		public async Task Notes_SaveTwice_KeepsTheLastText()
		{
			var game = NewGame();
			var id = await _provider.CreateGame(game);
			var p1 = game.Players[0].Id;
			var p2 = game.Players[1].Id;

			Assert.Null(await _provider.GetPlayerNotes(p1, id));
			await _provider.SavePlayerNotes(p1, id, "first");
			await _provider.SavePlayerNotes(p1, id, "second");

			Assert.Equal("second", await _provider.GetPlayerNotes(p1, id));
			Assert.Null(await _provider.GetPlayerNotes(p2, id));
		}

		[Fact]
		public async Task DeleteGame_RemovesGameInitialStateAndNotes()
		{
			var game = NewGame();
			var id = await _provider.CreateGame(game);
			await _provider.SavePlayerNotes(game.Players[0].Id, id, "my notes");

			await _provider.DeleteGame(id);

			Assert.Null(await _provider.GetGame(id));
			Assert.Null(await _provider.GetInitialGameState(id));
			Assert.Null(await _provider.GetPlayerNotes(game.Players[0].Id, id));
		}

		[Fact]
		public async Task CopyFrom_IsIndependentOfItsSource()
		{
			var source = new InMemoryGameData();
			var game = NewGame();
			var id = await source.CreateGame(game);
			await source.SavePlayerNotes(game.Players[0].Id, id, "before");
			var copy = new InMemoryGameData();

			copy.CopyFrom(source);

			Assert.NotNull(await copy.GetGame(id));
			Assert.NotNull(await copy.GetInitialGameState(id));
			Assert.Equal("before", await copy.GetPlayerNotes(game.Players[0].Id, id));

			await source.SavePlayerNotes(game.Players[0].Id, id, "source later");
			await source.DeleteGame(id);
			Assert.NotNull(await copy.GetGame(id));
			Assert.Equal("before", await copy.GetPlayerNotes(game.Players[0].Id, id));

			var other = NewGame();
			var otherId = await copy.CreateGame(other);
			await copy.SavePlayerNotes(game.Players[0].Id, otherId, "copy later");
			Assert.Null(await source.GetGame(otherId));
			Assert.Null(await source.GetPlayerNotes(game.Players[0].Id, otherId));
		}

		[Fact]
		public async Task CopyFrom_ReplacesTheContentOfTheTarget()
		{
			var source = new InMemoryGameData();
			var copy = new InMemoryGameData();
			var old = await copy.CreateGame(NewGame());

			copy.CopyFrom(source);

			Assert.Null(await copy.GetGame(old));
		}

		[Fact]
		public async Task CopyFrom_AfterAGameEnded_CopiesItWithoutInitialState()
		{
			var source = new InMemoryGameData();
			var game = NewGame();
			var id = await source.CreateGame(game);
			game.Ended = DateTime.UtcNow;
			await source.SaveGame(game);
			var copy = new InMemoryGameData();

			copy.CopyFrom(source);

			Assert.NotNull((await copy.GetGame(id)).Ended);
			Assert.Null(await copy.GetInitialGameState(id));
		}
		[Fact]
		public async Task LastSeenFollowsTheDatabase()
		{
			var game = NewGame();
			var id = await _provider.CreateGame(game);
			var (p1, p2) = (game.Players[0].Id, game.Players[1].Id);

			Assert.Null(await _provider.GetLastSeen(id, p1));
			await _provider.SaveLastSeen(id, p1, 5);
			await _provider.SaveLastSeen(id, p2, 9);
			Assert.Equal(5, await _provider.GetLastSeen(id, p1));

			// The clamp lowers only the rows above it
			await _provider.ClampLastSeen(id, 7);
			Assert.Equal(5, await _provider.GetLastSeen(id, p1));
			Assert.Equal(7, await _provider.GetLastSeen(id, p2));

			// Ending the game keeps the rows
			game.Ended = DateTime.UtcNow;
			await _provider.SaveGame(game);
			Assert.Equal(5, await _provider.GetLastSeen(id, p1));

			// A copy has its own
			var copy = new InMemoryGameData();
			copy.CopyFrom(_provider);
			Assert.Equal(7, await copy.GetLastSeen(id, p2));

			// Deleting the game deletes them
			await _provider.DeleteGame(id);
			Assert.Null(await _provider.GetLastSeen(id, p1));
			Assert.Null(await _provider.GetLastSeen(id, p2));
		}
	}
}
