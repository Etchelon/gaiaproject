using GaiaProject.Engine.Commands;
using GaiaProject.Engine.Logic;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;

namespace GaiaProject.Server.Games;

/// <summary>What changes a game, through the Engine's GameManager.</summary>
public sealed class GamesService(GameManager gameManager)
{
	public async Task<(string Id, string Slug)> CreateGame(CreateGameCommand command, string creatorId)
	{
		var game = await gameManager.CreateGame(command, creatorId);
		return (game.Id, game.Slug);
	}

	/// <summary>The action is stamped with the player's id and current username (stored in the game, shown in the log).</summary>
	public async Task<HandleActionResult> HandleAction(string gameId, string playerId, string? username, PlayerAction action)
	{
		action.PlayerId = playerId;
		action.PlayerUsername = username;
		return await gameManager.HandleAction(gameId, action);
	}

	public async Task<(bool valid, string errorMessage)> CheckFederation(string gameId, string playerId, IEnumerable<string> selectedBuildings, IEnumerable<string> selectedSatellites)
	{
		return await gameManager.CheckFederation(gameId, playerId, selectedBuildings, selectedSatellites);
	}

	public async Task Rollback(string gameId, int actionId)
	{
		var rolledBack = await gameManager.GetGameAtAction(gameId, actionId, persist: true);
		// No player has seen moves that no longer exist
		await gameManager.ClampLastSeen(gameId, rolledBack.LatestActionId ?? 0);
	}

	/// <summary>
	/// Remembers the last move the player has seen: never above the game's latest action, never lower than what is
	/// stored. A game without an id (never stored) remembers nothing.
	/// </summary>
	public async Task MarkSeen(GaiaProjectGame game, string userId, int actionId)
	{
		if (game.Id == null)
		{
			return;
		}
		var seen = Math.Min(actionId, game.LatestActionId ?? 0);
		var stored = await gameManager.GetLastSeen(game.Id, userId);
		if (stored >= seen)
		{
			return;
		}
		await gameManager.SaveLastSeen(game.Id, userId, seen);
	}
}
