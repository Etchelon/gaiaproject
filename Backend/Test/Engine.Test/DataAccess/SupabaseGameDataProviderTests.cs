using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Engine.Test.Logic.ActionHandlers;
using GaiaProject.Engine.DataAccess;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Decisions;
using Xunit;

namespace Engine.Test.DataAccess
{
	[Trait("Category", "LocalSupabase")]
	public class SupabaseGameDataProviderTests : IClassFixture<LocalSupabaseFixture>
	{
		private readonly LocalSupabaseFixture _fixture;
		private readonly SupabaseGameDataProvider _provider;

		public SupabaseGameDataProviderTests(LocalSupabaseFixture fixture)
		{
			_fixture = fixture;
			_provider = new SupabaseGameDataProvider(fixture.Client);
		}

		/// <summary>
		/// The test game, with real profiles as its players and creator and a unique name.
		/// </summary>
		private async Task<GaiaProjectGame> NewGame(Guid firstPlayer, Guid secondPlayer)
		{
			var game = await new TestGameDataProvider().GetGame("ROUNDS_GAME");
			game.Id = null;
			game.Name = $"Test game {Guid.NewGuid():N}";
			game.Players[0].Id = game.Players[0].Username = firstPlayer.ToString();
			game.Players[1].Id = game.Players[1].Username = secondPlayer.ToString();
			game.CreatedBy = firstPlayer.ToString();
			return game;
		}

		private async Task<(Guid, Guid)> TwoPlayers()
		{
			return (await _fixture.CreateUserWithProfile("player"), await _fixture.CreateUserWithProfile("player"));
		}

		[Fact]
		public async Task CreateThenGet_ReturnsTheSameDocument()
		{
			var (p1, p2) = await TwoPlayers();
			var game = await NewGame(p1, p2);

			var id = await _provider.CreateGame(game);

			Assert.Matches("^[0-9a-f]{24}$", id);
			Assert.Equal(id, game.Id);
			var stored = await _provider.GetGame(id);
			Assert.Equal(GameDocumentSerializer.ToJson(game), GameDocumentSerializer.ToJson(stored));

			var initialState = await _provider.GetInitialGameState(id);
			Assert.Equal(id, initialState.GameId);
			Assert.Equal(game.Players.Select(p => p.Id), initialState.Players.Select(p => p.Id));

			// state is stored as a JSON object, not as a JSON string
			var body = await _fixture.Rest.GetStringAsync($"games?id=eq.{id}&select=name:state->>Name");
			var row = JsonDocument.Parse(body).RootElement.EnumerateArray().Single();
			Assert.Equal(game.Name, row.GetProperty("name").GetString());
		}

		[Fact]
		public async Task CreateSaveGet_WithActionAndPendingDecision_SurvivesTheDatabase()
		{
			var (p1, p2) = await TwoPlayers();
			var game = await NewGame(p1, p2);
			var action = new ColonizePlanetAction { Id = 1, PlayerId = p1.ToString(), TargetHexId = game.BoardState.Map.Hexes.First().Id };
			game.Actions.Add(action);
			// PendingDecision.PlayerId has no public setter: the factory fills it
			game.Players[1].Actions.MustTakeDecision(ChargePowerDecision.FromBuildOrUpgrade(action, 2));

			var id = await _provider.CreateGame(game);
			await _provider.SaveGame(game);
			var loaded = await new SupabaseGameDataProvider(_fixture.Client).GetGame(id);

			Assert.Equal(GameDocumentSerializer.ToJson(game), GameDocumentSerializer.ToJson(loaded));
			Assert.IsType<ColonizePlanetAction>(loaded.Actions.Single());
			Assert.IsType<ChargePowerDecision>(loaded.Players[1].Actions.PendingDecision);
		}

		[Fact]
		public async Task RetriesOnASlugCollision()
		{
			var (p1, p2) = await TwoPlayers();
			var first = await NewGame(p1, p2);
			var second = await NewGame(p1, p2);
			second.Name = first.Name;

			await new SupabaseGameDataProvider(_fixture.Client, () => 1).CreateGame(first);
			var digits = new Queue<int>(new[] { 1, 2 });
			await new SupabaseGameDataProvider(_fixture.Client, () => digits.Dequeue()).CreateGame(second);

			Assert.EndsWith("-000001", first.Slug);
			Assert.EndsWith("-000002", second.Slug);
			Assert.Equal(first.Id, (await _provider.GetGameBySlug(first.Slug)).Id);
			Assert.Equal(second.Id, (await _provider.GetGameBySlug(second.Slug)).Id);
		}

		[Fact]
		public async Task GetGameBySlugFindsTheGame()
		{
			var (p1, p2) = await TwoPlayers();
			var game = await NewGame(p1, p2);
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
			var (p1, p2) = await TwoPlayers();
			var stranger = await _fixture.CreateUserWithProfile("stranger");
			var game = await NewGame(p1, p2);
			var id = await _provider.CreateGame(game);

			Assert.Contains(id, (await _provider.GetUserGames(p2.ToString(), onlyActive: true)).Select(g => g.Id));

			game.Ended = DateTime.UtcNow;
			await _provider.SaveGame(game);

			Assert.DoesNotContain(id, (await _provider.GetUserGames(p2.ToString(), onlyActive: true)).Select(g => g.Id));
			Assert.Contains(id, (await _provider.GetUserGames(p2.ToString(), onlyActive: false)).Select(g => g.Id));
			Assert.Empty(await _provider.GetUserGames(stranger.ToString(), onlyActive: false));
		}

		[Fact]
		public async Task GetAllGames_NewestFirst_Paged_AndCounted()
		{
			var (p1, p2) = await TwoPlayers();
			var countBefore = await _provider.CountAllGames(true);
			var now = DateTime.UtcNow;
			var ids = new List<string>();
			for (var i = 0; i < 3; i++)
			{
				var game = await NewGame(p1, p2);
				game.Created = now.AddSeconds(i);
				ids.Add(await _provider.CreateGame(game));
			}

			var seen = new List<string>();
			for (var page = 0; ids.Except(seen).Any(); page++)
			{
				var games = await _provider.GetAllGames(true, page, 2);
				Assert.InRange(games.Length, 1, 2);
				seen.AddRange(games.Select(g => g.Id));
			}

			var ours = seen.Where(ids.Contains).ToList();
			Assert.Equal(new[] { ids[2], ids[1], ids[0] }, ours);
			Assert.True(await _provider.CountAllGames(true) >= countBefore + 3);
		}

		[Fact]
		public async Task SaveGame_Ended_ClearsActionsAndDropsInitialStateAndNotes()
		{
			var (p1, p2) = await TwoPlayers();
			var game = await NewGame(p1, p2);
			game.Actions.Add(new ColonizePlanetAction { Id = 1, PlayerId = p1.ToString(), TargetHexId = game.BoardState.Map.Hexes.First().Id });
			var id = await _provider.CreateGame(game);
			await _provider.SavePlayerNotes(p1.ToString(), id, "my notes");

			game.Ended = DateTime.UtcNow;
			await _provider.SaveGame(game);

			var stored = await _provider.GetGame(id);
			Assert.NotNull(stored.Ended);
			Assert.Empty(stored.Actions);
			Assert.Null(await _provider.GetInitialGameState(id));
			Assert.Null(await _provider.GetPlayerNotes(p1.ToString(), id));
		}

		[Fact]
		public async Task Notes_SaveTwice_KeepsOneRowWithTheLastText()
		{
			var (p1, p2) = await TwoPlayers();
			var id = await _provider.CreateGame(await NewGame(p1, p2));

			await _provider.SavePlayerNotes(p1.ToString(), id, "first");
			await _provider.SavePlayerNotes(p1.ToString(), id, "second");

			Assert.Equal("second", await _provider.GetPlayerNotes(p1.ToString(), id));
			Assert.Null(await _provider.GetPlayerNotes(p2.ToString(), id));
			var body = await _fixture.Rest.GetStringAsync($"game_notes?game_id=eq.{id}&select=user_id");
			Assert.Equal(1, JsonDocument.Parse(body).RootElement.GetArrayLength());
		}

		[Fact]
		public async Task DeleteGame_RemovesGameInitialStateAndNotes()
		{
			var (p1, p2) = await TwoPlayers();
			var id = await _provider.CreateGame(await NewGame(p1, p2));
			await _provider.SavePlayerNotes(p1.ToString(), id, "my notes");

			await _provider.DeleteGame(id);

			Assert.Null(await _provider.GetGame(id));
			Assert.Null(await _provider.GetInitialGameState(id));
			Assert.Null(await _provider.GetPlayerNotes(p1.ToString(), id));
		}
		[Fact]
		public async Task LastSeenIsSavedAndRead()
		{
			var (p1, p2) = await TwoPlayers();
			var id = await _provider.CreateGame(await NewGame(p1, p2));

			Assert.Null(await _provider.GetLastSeen(id, p1.ToString()));
			await _provider.SaveLastSeen(id, p1.ToString(), 5);
			await _provider.SaveLastSeen(id, p1.ToString(), 8);

			Assert.Equal(8, await _provider.GetLastSeen(id, p1.ToString()));
			Assert.Null(await _provider.GetLastSeen(id, p2.ToString()));
			var body = await _fixture.Rest.GetStringAsync($"game_last_seen?game_id=eq.{id}&select=user_id");
			Assert.Equal(1, JsonDocument.Parse(body).RootElement.GetArrayLength());
		}

		[Fact]
		public async Task ClampLowersOnlyTheRowsAbove()
		{
			var (p1, p2) = await TwoPlayers();
			var id = await _provider.CreateGame(await NewGame(p1, p2));
			await _provider.SaveLastSeen(id, p1.ToString(), 5);
			await _provider.SaveLastSeen(id, p2.ToString(), 9);

			await _provider.ClampLastSeen(id, 7);

			Assert.Equal(5, await _provider.GetLastSeen(id, p1.ToString()));
			Assert.Equal(7, await _provider.GetLastSeen(id, p2.ToString()));
		}

		[Fact]
		public async Task DeletingTheGameDeletesItsRows()
		{
			var (p1, p2) = await TwoPlayers();
			var id = await _provider.CreateGame(await NewGame(p1, p2));
			await _provider.SaveLastSeen(id, p1.ToString(), 5);

			await _provider.DeleteGame(id);

			Assert.Null(await _provider.GetLastSeen(id, p1.ToString()));
		}

		[Fact]
		public async Task TheExpansionColumnFollowsTheDocument()
		{
			var (p1, p2) = await TwoPlayers();
			var game = await NewGame(p1, p2);
			var id = await _provider.CreateGame(game);

			Assert.Contains("\"none\"", await _fixture.Rest.GetStringAsync($"games?id=eq.{id}&select=expansion"));

			game.Options = new GameOptions { Expansion = Expansion.LostFleet };
			await _provider.SaveGame(game);

			Assert.Contains("\"lost_fleet\"", await _fixture.Rest.GetStringAsync($"games?id=eq.{id}&select=expansion"));
			Assert.Equal(Expansion.LostFleet, (await _provider.GetGame(id)).Options.Expansion);

			// Inserted as a Lost Fleet game, not only updated to one: the column's default is 'none'
			var lostFleet = await NewGame(p1, p2);
			lostFleet.Options = new GameOptions { Expansion = Expansion.LostFleet };
			var lostFleetId = await _provider.CreateGame(lostFleet);

			Assert.Contains("\"lost_fleet\"", await _fixture.Rest.GetStringAsync($"games?id=eq.{lostFleetId}&select=expansion"));
		}

		[Fact]
		public async Task EndingTheGameKeepsItsRows()
		{
			var (p1, p2) = await TwoPlayers();
			var game = await NewGame(p1, p2);
			var id = await _provider.CreateGame(game);
			await _provider.SaveLastSeen(id, p1.ToString(), 5);

			game.Ended = DateTime.UtcNow;
			await _provider.SaveGame(game);

			Assert.Equal(5, await _provider.GetLastSeen(id, p1.ToString()));
		}
	}
}
