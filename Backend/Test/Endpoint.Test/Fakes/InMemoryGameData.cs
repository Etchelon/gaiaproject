using System;
using System.Collections.Concurrent;
using System.Threading.Tasks;
using GaiaProject.Engine.DataAccess;
using GaiaProject.Engine.DataAccess.Abstractions;
using GaiaProject.Engine.Model;

namespace Endpoint.Test.Fakes
{
	/// <summary>
	/// Game storage for a replay. Keeps every document as the JSON text of GameDocumentSerializer and reads it back on
	/// every call, as SupabaseGameDataProvider does with the database. Members a replay does not use are not supported.
	/// </summary>
	public class InMemoryGameData : IProvideGameData
	{
		private readonly ConcurrentDictionary<string, string> _games = new();
		private readonly ConcurrentDictionary<string, string> _initialStates = new();

		/// <summary>Stores the documents of a recording's created line as they were written.</summary>
		public void Add(string gameId, string gameDocument, string initialStateDocument)
		{
			_games[gameId] = gameDocument;
			_initialStates[gameId] = initialStateDocument;
		}

		public Task<GaiaProjectGame> GetGame(string id)
		{
			return Task.FromResult(_games.TryGetValue(id, out var json) ? GameDocumentSerializer.FromJson<GaiaProjectGame>(json) : null!);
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
			}
			if (_games.ContainsKey(game.Id))
			{
				_games[game.Id] = GameDocumentSerializer.ToJson(game);
			}
			return Task.CompletedTask;
		}

		public Task<GaiaProjectGame[]> GetUserGames(string userId, bool onlyActive = true) => throw new NotSupportedException();
		public Task<GaiaProjectGame[]> GetAllGames(bool active, int page, int pageSize) => throw new NotSupportedException();
		public Task<long> CountAllGames(bool active) => throw new NotSupportedException();
		public Task<string> CreateGame(GaiaProjectGame game) => throw new NotSupportedException();
		public Task<string> GetPlayerNotes(string playerId, string gameId) => throw new NotSupportedException();
		public Task SavePlayerNotes(string playerId, string gameId, string notes) => throw new NotSupportedException();
		public Task DeleteGame(string id) => throw new NotSupportedException();
	}
}
