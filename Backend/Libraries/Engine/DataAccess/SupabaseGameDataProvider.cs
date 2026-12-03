using System;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using GaiaProject.Engine.DataAccess.Abstractions;
using GaiaProject.Engine.DataAccess.Rows;
using GaiaProject.Engine.Model;
using Supabase.Postgrest;
using Supabase.Postgrest.Exceptions;
using static Supabase.Postgrest.Constants;

namespace GaiaProject.Engine.DataAccess
{
	public class SupabaseGameDataProvider : IProvideGameData
	{
		private static readonly QueryOptions NoReturn = new QueryOptions { Returning = QueryOptions.ReturnType.Minimal };

		private const int MaxSlugAttempts = 5;

		private readonly Supabase.Client _client;
		private readonly Func<int> _slugDigits;

		public SupabaseGameDataProvider(Supabase.Client client, Func<int> slugDigits = null)
		{
			_client = client;
			_slugDigits = slugDigits;
		}

		public async Task<string> CreateGame(GaiaProjectGame game)
		{
			game.Id = GameIds.New();
			for (var attempt = 1; ; attempt++)
			{
				game.Slug = GameSlugs.New(game.Name, _slugDigits);
				try
				{
					await _client.From<GameRow>().Insert(ToRow(game), NoReturn);
					break;
				}
				catch (PostgrestException ex) when (attempt < MaxSlugAttempts && ex.Message.Contains("23505") && ex.Message.Contains("games_slug_key"))
				{
					// Another game has this slug: draw again
				}
			}

			// Save initial state to be able to time travel
			var initialState = new InitialGaiaProjectGameState
			{
				Id = GameIds.New(),
				GameId = game.Id,
				Players = game.Players,
				BoardState = game.BoardState,
				Setup = game.Setup
			};
			await _client.From<InitialGameStateRow>().Insert(new InitialGameStateRow { GameId = game.Id, State = ToState(initialState) }, NoReturn);

			return game.Id;
		}

		public async Task<GaiaProjectGame> GetGame(string id)
		{
			var row = await _client.From<GameRow>().Where(r => r.Id == id).Single();
			return row == null ? null : FromState<GaiaProjectGame>(row.State);
		}

		public async Task<GaiaProjectGame> GetGameBySlug(string slug)
		{
			var row = await _client.From<GameRow>().Where(r => r.Slug == slug).Single();
			return row == null ? null : FromState<GaiaProjectGame>(row.State);
		}

		public async Task<InitialGaiaProjectGameState> GetInitialGameState(string gameId)
		{
			var row = await _client.From<InitialGameStateRow>().Where(r => r.GameId == gameId).Single();
			return row == null ? null : FromState<InitialGaiaProjectGameState>(row.State);
		}

		public async Task<GaiaProjectGame[]> GetUserGames(string userId, bool onlyActive = true)
		{
			var query = _client.From<GameRow>().Filter(r => r.PlayerIds, Operator.Contains, new[] { userId }.ToList());
			if (onlyActive)
			{
				query = query.Where(r => r.Ended == null);
			}
			var response = await query.Get();
			return response.Models.Select(r => FromState<GaiaProjectGame>(r.State)).ToArray();
		}

		public async Task<GaiaProjectGame[]> GetAllGames(bool active, int page, int pageSize)
		{
			var skip = page * pageSize;
			var response = await (active
					? _client.From<GameRow>().Where(r => r.Ended == null)
					: _client.From<GameRow>().Where(r => r.Ended != null))
				.Order(r => r.Created, Ordering.Descending)
				.Range(skip, skip + pageSize - 1)
				.Get();
			return response.Models.Select(r => FromState<GaiaProjectGame>(r.State)).ToArray();
		}

		public async Task<long> CountAllGames(bool active)
		{
			var query = active
				? _client.From<GameRow>().Where(r => r.Ended == null)
				: _client.From<GameRow>().Where(r => r.Ended != null);
			return await query.Count(CountType.Exact);
		}

		public async Task SaveGame(GaiaProjectGame game)
		{
			var isOver = game.Ended.HasValue;
			if (isOver)
			{
				game.Actions = null;
				await _client.From<InitialGameStateRow>().Where(r => r.GameId == game.Id).Delete(NoReturn);
				await _client.From<GameNotesRow>().Where(r => r.GameId == game.Id).Delete(NoReturn);
			}
			await _client.From<GameRow>().Where(r => r.Id == game.Id).Update(ToRow(game), NoReturn);
		}

		public async Task<string> GetPlayerNotes(string playerId, string gameId)
		{
			var row = await _client.From<GameNotesRow>().Where(r => r.GameId == gameId && r.UserId == playerId).Single();
			return row?.Notes;
		}

		public async Task SavePlayerNotes(string playerId, string gameId, string notes)
		{
			await _client.From<GameNotesRow>().Upsert(new GameNotesRow { GameId = gameId, UserId = playerId, Notes = notes }, NoReturn);
		}

		public async Task<int?> GetLastSeen(string gameId, string userId)
		{
			var row = await _client.From<GameLastSeenRow>().Where(r => r.GameId == gameId && r.UserId == userId).Single();
			return row?.ActionId;
		}

		public async Task SaveLastSeen(string gameId, string userId, int actionId)
		{
			await _client.From<GameLastSeenRow>().Upsert(
				new GameLastSeenRow { GameId = gameId, UserId = userId, ActionId = actionId, UpdatedAt = DateTime.UtcNow }, NoReturn);
		}

		public async Task ClampLastSeen(string gameId, int latestActionId)
		{
			await _client.From<GameLastSeenRow>()
				.Where(r => r.GameId == gameId && r.ActionId > latestActionId)
				.Set(r => r.ActionId, latestActionId)
				.Update(NoReturn);
		}

		public async Task DeleteGame(string id)
		{
			// initial_game_states, game_notes and game_last_seen follow by cascade
			await _client.From<GameRow>().Where(r => r.Id == id).Delete(NoReturn);
		}

		private static GameRow ToRow(GaiaProjectGame game)
		{
			return new GameRow
			{
				Id = game.Id,
				Name = game.Name,
				Slug = game.Slug,
				CreatedBy = game.CreatedBy,
				Created = game.Created,
				Ended = game.Ended,
				PlayerIds = game.Players.Where(p => !p.IsAutoma).Select(p => p.Id).ToList(),
				Expansion = ExpansionColumn.Of(game.Options),
				State = ToState(game),
			};
		}

		private static JsonElement ToState<T>(T document)
		{
			using var json = JsonDocument.Parse(GameDocumentSerializer.ToJson(document));
			return json.RootElement.Clone();
		}

		private static T FromState<T>(JsonElement state)
		{
			return GameDocumentSerializer.FromJson<T>(state.GetRawText());
		}
	}
}
