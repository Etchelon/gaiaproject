using GaiaProject.Engine.Commands;
using GaiaProject.Engine.Logic;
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
		await gameManager.GetGameAtAction(gameId, actionId, persist: true);
	}
}
