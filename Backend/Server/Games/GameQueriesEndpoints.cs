using System.Text.Json;
using GaiaProject.Core.Logic;
using GaiaProject.Engine.Logic;
using GaiaProject.Engine.Model;
using GaiaProject.Server.Auth;
using GaiaProject.Server.Games.Views;
using GaiaProject.ViewModels;
using GaiaProject.ViewModels.Game;
using Microsoft.AspNetCore.Http.HttpResults;

namespace GaiaProject.Server.Games;

public static class GameQueriesEndpoints
{
	public static void MapGameQueries(this IEndpointRouteBuilder app)
	{
		var games = app.MapGroup("api/GaiaProject");
		games.MapGet("UserGames", UserGames).RequireAuthorization();
		games.MapGet("AllGames", AllGames);
		// Anonymous allowed: a token, when sent, picks the viewer
		games.MapGet("Game/{id}", Game);
		games.MapGet("GameBySlug/{slug}", GameBySlug);
		games.MapGet("GameLogs/{id}", GameLogs);
		games.MapGet("LastSeen/{gameId}", LastSeen).RequireAuthorization();
	}

	/// <summary>
	/// kind: waiting (active games where the user is the active player), finished, any other value means active. Without
	/// userId, the signed-in user's games; any signed-in user may list another user's.
	/// </summary>
	private static async Task<Results<Ok<GameInfoViewModel[]>, ContentHttpResult>> UserGames(
		GameManager gameManager, UserManager userManager, CurrentUser currentUser, string? kind = null, string? userId = null)
	{
		if (string.IsNullOrEmpty(kind))
		{
			return ValidationProblem("kind", "The kind field is required.");
		}

		// An empty userId is no userId, as MVC's binding read it
		if (string.IsNullOrEmpty(userId))
		{
			userId = currentUser.Id!;
		}
		var games = kind == "finished"
			? await gameManager.GetUserFinishedGames(userId)
			: await gameManager.GetUserGames(userId);
		if (kind == "waiting")
		{
			games = games.Where(g => g.ActivePlayerId == userId).ToArray();
		}
		var users = await GameViews.LoadUsers(userManager, games);
		return TypedResults.Ok(games.Select(g => GameViews.Info(g, users)).ToArray());
	}

	/// <summary>kind: active, any other value means finished.</summary>
	private static async Task<Results<Ok<Page<GameInfoViewModel>>, ContentHttpResult>> AllGames(
		GameManager gameManager, UserManager userManager, string? kind = null, int page = 0, int pageSize = 10)
	{
		if (string.IsNullOrEmpty(kind))
		{
			return ValidationProblem("kind", "The kind field is required.");
		}

		var (games, hasMore) = await gameManager.GetAllGames(kind == "active", page, pageSize);
		var users = await GameViews.LoadUsers(userManager, games);
		return TypedResults.Ok(new Page<GameInfoViewModel>
		{
			Items = games.Select(g => GameViews.Info(g, users)).ToArray(),
			HasMore = hasMore,
		});
	}

	private static async Task<Results<Ok<GameStateViewModel>, NotFound>> Game(
		string id, GameManager gameManager, UserManager userManager, CurrentUser currentUser)
	{
		return await StateOf(await gameManager.GetGame(id), userManager, currentUser);
	}

	/// <summary>The game page's read: what Game/{id} answers, for the game with that slug.</summary>
	private static async Task<Results<Ok<GameStateViewModel>, NotFound>> GameBySlug(
		string slug, GameManager gameManager, UserManager userManager, CurrentUser currentUser)
	{
		// Slugs are stored lower-case
		return await StateOf(await gameManager.GetGameBySlug(slug.ToLowerInvariant()), userManager, currentUser);
	}

	/// <summary>
	/// Every log group of the game, oldest first, or only those after an action (see GameViews.LogsAfter). Anonymous: the
	/// log is the same for every viewer.
	/// </summary>
	private static async Task<Results<Ok<List<GameLogViewModel>>, NotFound>> GameLogs(string id, GameManager gameManager, int? afterActionId = null)
	{
		var game = await gameManager.GetGame(id);
		if (game == null)
		{
			return TypedResults.NotFound();
		}
		return TypedResults.Ok(GameViews.LogsAfter(game, afterActionId));
	}

	/// <summary>
	/// The last move of the game the signed-in viewer has seen; null for a viewer who is no player or has seen none.
	/// </summary>
	private static async Task<Results<Ok<LastSeenViewModel>, NotFound>> LastSeen(string gameId, GameManager gameManager, CurrentUser currentUser)
	{
		var game = await gameManager.GetGame(gameId);
		if (game == null)
		{
			return TypedResults.NotFound();
		}
		var actionId = game.Players.Any(p => p.Id == currentUser.Id) ? await gameManager.GetLastSeen(gameId, currentUser.Id!) : null;
		return TypedResults.Ok(new LastSeenViewModel { ActionId = actionId });
	}

	private static async Task<Results<Ok<GameStateViewModel>, NotFound>> StateOf(GaiaProjectGame? game, UserManager userManager, CurrentUser currentUser)
	{
		if (game == null)
		{
			return TypedResults.NotFound();
		}
		var users = await GameViews.LoadUsers(userManager, [game]);
		return TypedResults.Ok(GameViews.State(game, currentUser.Id, users));
	}

	/// <summary>
	/// The old server's answer to a request that fails its validation (a missing or empty kind, a missing body...): a 400
	/// validation problem, with MVC's content type. Written as text because TypedResults' ValidationProblem, and Json
	/// given a ProblemDetails, both drop the charset.
	/// </summary>
	internal static ContentHttpResult ValidationProblem(string field, string message)
	{
		var problem = new HttpValidationProblemDetails(new Dictionary<string, string[]> { [field] = [message] })
		{
			Status = StatusCodes.Status400BadRequest,
		};
		return TypedResults.Content(JsonSerializer.Serialize(problem), "application/problem+json; charset=utf-8", statusCode: StatusCodes.Status400BadRequest);
	}
}
