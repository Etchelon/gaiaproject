using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Threading.Tasks;
using GaiaProject.Engine.DataAccess;
using GaiaProject.Engine.DataAccess.Abstractions;
using GaiaProject.Engine.Model;

namespace Rules.Test.Scenario
{
	/// <summary>
	/// Game storage for the rule tests, a copy of Server.Test's. Keeps every document as the JSON text of
	/// GameDocumentSerializer and reads it back on every call, as SupabaseGameDataProvider does with the database, and
	/// behaves like it for every member.
	/// </summary>
	public class InMemoryGameData : IProvideGameData
	{
		private const int MaxSlugAttempts = 5;

		private readonly ConcurrentDictionary<string, string> _games = new();
		private readonly ConcurrentDictionary<string, string> _initialStates = new();
		private readonly ConcurrentDictionary<(string PlayerId, string GameId), string> _notes = new();
		private readonly ConcurrentDictionary<(string GameId, string UserId), int> _lastSeen = new();

		/// <summary>Stores the documents of a recording's created line as they were written.</summary>
		public void Add(string gameId, string gameDocument, string initialStateDocument)
		{
			_games[gameId] = gameDocument;
			_initialStates[gameId] = initialStateDocument;
		}

		/// <summary>Stores a game as it is under its id (a new one when it has none), replacing what that id held.</summary>
		public void Put(GaiaProjectGame game)
		{
			game.Id ??= GameIds.New();
			_games[game.Id] = GameDocumentSerializer.ToJson(game);
		}

		public Task<GaiaProjectGame> GetGame(string id)
		{
			return Task.FromResult(_games.TryGetValue(id, out var json) ? GameDocumentSerializer.FromJson<GaiaProjectGame>(json) : null!);
		}

		public Task<GaiaProjectGame> GetGameBySlug(string slug)
		{
			return Task.FromResult(AllGames().FirstOrDefault(g => g.Slug == slug)!);
		}

		public Task<InitialGaiaProjectGameState> GetInitialGameState(string gameId)
		{
			return Task.FromResult(_initialStates.TryGetValue(gameId, out var json) ? GameDocumentSerializer.FromJson<InitialGaiaProjectGameState>(json) : null!);
		}

		public Task SaveGame(GaiaProjectGame game)
		{
			// As SupabaseGameDataProvider: an ended game loses its actions, its initial state and its notes
			if (game.Ended.HasValue)
			{
				game.Actions = null;
				_initialStates.TryRemove(game.Id, out _);
				DropNotes(game.Id);
			}
			if (_games.ContainsKey(game.Id))
			{
				_games[game.Id] = GameDocumentSerializer.ToJson(game);
			}
			return Task.CompletedTask;
		}

		public Task<GaiaProjectGame[]> GetUserGames(string userId, bool onlyActive = true)
		{
			return Task.FromResult(AllGames().Where(g => g.Players.Any(p => p.Id == userId) && (!onlyActive || g.Ended == null)).ToArray());
		}

		public Task<GaiaProjectGame[]> GetAllGames(bool active, int page, int pageSize)
		{
			return Task.FromResult(AllGames()
				.Where(g => (g.Ended == null) == active)
				.OrderByDescending(g => g.Created)
				.Skip(page * pageSize)
				.Take(pageSize)
				.ToArray());
		}

		public virtual Task<long> CountAllGames(bool active)
		{
			return Task.FromResult((long)AllGames().Count(g => (g.Ended == null) == active));
		}

		public Task<string> CreateGame(GaiaProjectGame game)
		{
			game.Id = GameIds.New();
			// As the unique index of the database: a repeated slug is refused, so draw again (at most 5 attempts)
			for (var attempt = 1; ; attempt++)
			{
				game.Slug = GameSlugs.New(game.Name);
				if (!AllGames().Any(g => g.Slug == game.Slug))
				{
					break;
				}
				if (attempt == MaxSlugAttempts)
				{
					throw new InvalidOperationException($"No free slug for the game after {MaxSlugAttempts} attempts");
				}
			}
			_games[game.Id] = GameDocumentSerializer.ToJson(game);
			// The initial state, to be able to time travel
			_initialStates[game.Id] = GameDocumentSerializer.ToJson(new InitialGaiaProjectGameState
			{
				Id = GameIds.New(),
				GameId = game.Id,
				Players = game.Players,
				BoardState = game.BoardState,
				Setup = game.Setup,
			});
			return Task.FromResult(game.Id);
		}

		public Task<string> GetPlayerNotes(string playerId, string gameId)
		{
			return Task.FromResult(_notes.TryGetValue((playerId, gameId), out var notes) ? notes : null!);
		}

		public Task SavePlayerNotes(string playerId, string gameId, string notes)
		{
			_notes[(playerId, gameId)] = notes;
			return Task.CompletedTask;
		}

		public Task<int?> GetLastSeen(string gameId, string userId)
		{
			return Task.FromResult<int?>(_lastSeen.TryGetValue((gameId, userId), out var actionId) ? actionId : null);
		}

		public Task SaveLastSeen(string gameId, string userId, int actionId)
		{
			_lastSeen[(gameId, userId)] = actionId;
			return Task.CompletedTask;
		}

		public Task ClampLastSeen(string gameId, int latestActionId)
		{
			foreach (var key in _lastSeen.Keys.Where(k => k.GameId == gameId))
			{
				_lastSeen[key] = Math.Min(_lastSeen[key], latestActionId);
			}
			return Task.CompletedTask;
		}

		public Task DeleteGame(string id)
		{
			// As the database does: the initial state and the notes follow by cascade
			_games.TryRemove(id, out _);
			_initialStates.TryRemove(id, out _);
			DropNotes(id);
			foreach (var key in _lastSeen.Keys.Where(k => k.GameId == id))
			{
				_lastSeen.TryRemove(key, out _);
			}
			return Task.CompletedTask;
		}

		/// <summary>Replaces what this instance holds with a copy of what the other holds; the two are independent afterwards.</summary>
		public void CopyFrom(InMemoryGameData other)
		{
			Replace(_games, other._games);
			Replace(_initialStates, other._initialStates);
			Replace(_notes, other._notes);
			Replace(_lastSeen, other._lastSeen);
		}

		private static void Replace<TKey, TValue>(ConcurrentDictionary<TKey, TValue> target, ConcurrentDictionary<TKey, TValue> source) where TKey : notnull
		{
			var copy = source.ToArray();
			target.Clear();
			foreach (var (key, value) in copy)
			{
				target[key] = value;
			}
		}

		private GaiaProjectGame[] AllGames()
		{
			return _games.Values.Select(GameDocumentSerializer.FromJson<GaiaProjectGame>).ToArray();
		}

		private void DropNotes(string gameId)
		{
			foreach (var key in _notes.Keys.Where(k => k.GameId == gameId))
			{
				_notes.TryRemove(key, out _);
			}
		}
	}
}
