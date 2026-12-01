using System;
using System.Threading.Tasks;
using GaiaProject.Engine.Model;

namespace GaiaProject.Engine.DataAccess.Abstractions
{
	public interface IProvideGameData
	{
		Task<GaiaProjectGame> GetGame(string id);
		Task<GaiaProjectGame> GetGameBySlug(string slug);
		Task<InitialGaiaProjectGameState> GetInitialGameState(string gameId);
		Task<GaiaProjectGame[]> GetUserGames(string userId, bool onlyActive = true);
		Task<GaiaProjectGame[]> GetAllGames(bool active, int page, int pageSize);
		Task<long> CountAllGames(bool active);
		Task<string> CreateGame(GaiaProjectGame game);
		Task SaveGame(GaiaProjectGame game);
		Task<string> GetPlayerNotes(string playerId, string gameId);
		Task SavePlayerNotes(string playerId, string gameId, string notes);
		Task<int?> GetLastSeen(string gameId, string userId);
		Task SaveLastSeen(string gameId, string userId, int actionId);
		/// <summary>Sets every row of the game above the given action id to it.</summary>
		Task ClampLastSeen(string gameId, int latestActionId);
		Task DeleteGame(string id);
	}
}