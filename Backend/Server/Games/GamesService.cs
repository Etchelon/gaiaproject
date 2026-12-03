using GaiaProject.Engine.Commands;
using GaiaProject.Engine.Logic;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;

namespace GaiaProject.Server.Games;

/// <summary>What changes a game, through the Engine's GameManager.</summary>
public sealed class GamesService(GameManager gameManager, IHostEnvironment environment)
{
	/// <summary>The new game's id and slug, or why it was refused (then Id and Slug are null).</summary>
	public sealed record CreatedGame(string? Id, string? Slug, string? Refusal);

	/// <summary>
	/// A dictated setup is for tests: it is taken in Development only, whoever the caller, and an illegal one is refused
	/// with its reason. An otherwise invalid command throws in the Engine.
	/// </summary>
	public async Task<CreatedGame> CreateGame(CreateGameCommand command, string creatorId)
	{
		if (command.Setup != null)
		{
			if (!environment.IsDevelopment())
			{
				return new CreatedGame(null, null, "A dictated setup is only accepted in development.");
			}
			var reason = DictatedSetupValidator.Validate(command);
			if (reason != null)
			{
				return new CreatedGame(null, null, reason);
			}
		}
		var game = await gameManager.CreateGame(command, creatorId);
		return new CreatedGame(game.Id, game.Slug, null);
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
