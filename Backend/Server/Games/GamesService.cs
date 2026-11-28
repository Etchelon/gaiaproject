using GaiaProject.Engine.Commands;
using GaiaProject.Engine.Logic;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;

namespace GaiaProject.Server.Games;

/// <summary>What changes a game, through the Engine's GameManager, and the announcement that follows.</summary>
public sealed class GamesService(GameManager gameManager, IGameAnnouncer announcer)
{
	public async Task<string> CreateGame(CreateGameCommand command, string creatorId)
	{
		var game = await gameManager.CreateGame(command, creatorId);
		if (game.ActivePlayerId != creatorId)
		{
			Announce(game);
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
			Announce(result.NewState);
		}
		return result;
	}

	public async Task Rollback(string gameId, int actionId)
	{
		var game = await gameManager.GetGameAtAction(gameId, actionId, persist: true);
		Announce(game);
	}

	private void Announce(GaiaProjectGame game)
	{
		_ = announcer.GameChanged(game);
	}
}
