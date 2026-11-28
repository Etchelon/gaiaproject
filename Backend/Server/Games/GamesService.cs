using GaiaProject.Engine.Commands;
using GaiaProject.Engine.Logic;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;

namespace GaiaProject.Server.Games;

/// <summary>What changes a game, through the Engine's GameManager, and the announcement that follows.</summary>
public sealed class GamesService(GameManager gameManager, IGameAnnouncer announcer, ILogger<GamesService> logger)
{
	public async Task<string> CreateGame(CreateGameCommand command, string creatorId)
	{
		var game = await gameManager.CreateGame(command, creatorId);
		if (game.ActivePlayerId != creatorId)
		{
			_ = Announce(game);
		}
		return game.Id;
	}

	/// <summary>The action is stamped with the player's id and current username (stored in the game, shown in the log).</summary>
	public async Task<HandleActionResult> HandleAction(string gameId, string playerId, string? username, PlayerAction action)
	{
		action.PlayerId = playerId;
		action.PlayerUsername = username;
		var result = await gameManager.HandleAction(gameId, action);
		if (result.Handled)
		{
			_ = Announce(result.NewState);
		}
		return result;
	}

	public async Task Rollback(string gameId, int actionId)
	{
		var game = await gameManager.GetGameAtAction(gameId, actionId, persist: true);
		_ = Announce(game);
	}

	/// <summary>
	/// Not awaited by the request. A failed announcement, thrown at once or later, is logged here and never reaches the
	/// request: the change is already stored.
	/// </summary>
	private async Task Announce(GaiaProjectGame game)
	{
		try
		{
			await announcer.GameChanged(game);
		}
		catch (Exception e)
		{
			logger.LogError(e, "Could not announce the change of game {GameId}", game.Id);
		}
	}
}
