using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Threading.Tasks;
using GaiaProject.Engine.DataAccess.Abstractions;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Players;
using Microsoft.Extensions.Caching.Memory;

namespace GaiaProject.Engine.DataAccess
{
	public class CachedGameDataProvider : IProvideGameData
	{
		private readonly IMemoryCache _memoryCache;
		private readonly SupabaseGameDataProvider _gameProvider;

		public CachedGameDataProvider(IMemoryCache memoryCache, SupabaseGameDataProvider gameProvider)
		{
			_memoryCache = memoryCache;
			_gameProvider = gameProvider;
		}

		private string Key<T>(string id) => $"{typeof(T).FullName}_{id}";

		private async Task<T> Get<T>(string id, Func<Task<T>> getter)
		{
			var key = Key<T>(id);
			if (this._memoryCache.TryGetValue<T>(key, out var cachedObj))
			{
				return cachedObj;
			}

			var obj = await getter();
			if (obj != null)
			{
				this._memoryCache.Set(key, obj);
			}
			return obj;
		}

		public void FlushGame(string id)
		{
			var key = Key<GaiaProjectGame>(id);
			this.Flush(key);
		}

		private void Flush<T>(string id)
		{
			var key = Key<T>(id);
			this.Flush(key);
		}

		private void Flush(string key)
		{
			this._memoryCache.Remove(key);
		}

		public Task<string> CreateGame(GaiaProjectGame game)
		{
			return _gameProvider.CreateGame(game);
		}

		public async Task<GaiaProjectGame> GetGame(string id)
		{
			return await Get(id, () => this._gameProvider.GetGame(id));
		}

		public Task<InitialGaiaProjectGameState> GetInitialGameState(string gameId)
		{
			return this._gameProvider.GetInitialGameState(gameId);
		}

		public Task<GaiaProjectGame[]> GetUserGames(string userId, bool onlyActive = true)
		{
			return this._gameProvider.GetUserGames(userId, onlyActive);
		}

		public async Task<GaiaProjectGame[]> GetAllGames(bool active, int page, int pageSize)
		{
			return await this._gameProvider.GetAllGames(active, page, pageSize);
		}

		public async Task<long> CountAllGames(bool active)
		{
			return await this._gameProvider.CountAllGames(active);
		}

		public async Task SaveGame(GaiaProjectGame game)
		{
			await this._gameProvider.SaveGame(game);
			this.FlushGame(game.Id);
		}

		public async Task<string> GetPlayerNotes(string playerId, string gameId)
		{
			return await _gameProvider.GetPlayerNotes(playerId, gameId);
		}

		public async Task SavePlayerNotes(string playerId, string gameId, string notes)
		{
			await _gameProvider.SavePlayerNotes(playerId, gameId, notes);
		}

		public async Task DeleteGame(string id)
		{
			await this._gameProvider.DeleteGame(id);
			this.FlushGame(id);
		}
	}
}