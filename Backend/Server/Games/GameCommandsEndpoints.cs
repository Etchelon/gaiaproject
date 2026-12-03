using System.Text.Json;
using GaiaProject.Engine.Commands;
using GaiaProject.Engine.Logic;
using GaiaProject.Server.Auth;
using GaiaProject.Server.Recording;
using GaiaProject.ViewModels;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace GaiaProject.Server.Games;

public static class GameCommandsEndpoints
{
	public static void MapGameCommands(this IEndpointRouteBuilder app)
	{
		var games = app.MapGroup("api/GaiaProject").RequireAuthorization();
		games.MapPost("CreateGame", CreateGame).Recorded();
		games.MapPost("Action/{gameId}", Action).Recorded();
		games.MapPost("CheckFederation/{gameId}", CheckFederation);
		games.MapGet("RollbackGameAtAction/{id}", RollbackGameAtAction).Recorded();
		games.MapPost("MarkSeen/{gameId}", MarkSeen);
		games.MapGet("GetNotes/{gameId}", GetNotes);
		games.MapPut("SaveNotes/{gameId}", SaveNotes);
		games.MapDelete("DeleteGame/{id}", DeleteGame);
	}

	/// <summary>
	/// The new game's id and slug. A creator without a username is refused with a text 400; an invalid command throws
	/// in the Engine (500), as on the old server. A dictated setup refused by GamesService.CreateGame (outside
	/// Development, or illegal) is a text 400 with the reason. A missing body is checked first, as MVC's binding did.
	/// </summary>
	private static async Task<Results<Ok<CreatedGameViewModel>, ContentHttpResult>> CreateGame(
		[FromBody] CreateGameCommand? command, HttpRequest request, GamesService games, CurrentUser currentUser)
	{
		if (command == null)
		{
			return MissingBody(request);
		}
		if (string.IsNullOrEmpty(currentUser.Username))
		{
			return TypedResults.Text("Choose a username first.", statusCode: StatusCodes.Status400BadRequest);
		}
		var created = await games.CreateGame(command, currentUser.Id!);
		if (created.Refusal != null)
		{
			return TypedResults.Text(created.Refusal, statusCode: StatusCodes.Status400BadRequest);
		}
		return TypedResults.Ok(new CreatedGameViewModel { Id = created.Id, Slug = created.Slug });
	}

	/// <summary>
	/// A refused move is a 200 too, with handled false and the reason. The Automa's actions are refused with a text 400
	/// before anything else is read.
	/// </summary>
	private static async Task<Results<Ok<ActionAnswer>, ContentHttpResult>> Action(
		string gameId, [FromBody] JsonElement? action, HttpRequest request, GamesService games, CurrentUser currentUser)
	{
		// An empty body arrives as an undefined element
		if (action?.ValueKind is null or JsonValueKind.Undefined)
		{
			return MissingBody(request);
		}
		if (ActionReader.IsPlayedByTheServer(action!.Value))
		{
			return TypedResults.Text("The Automa's moves are played by the server.", statusCode: StatusCodes.Status400BadRequest);
		}
		var playerAction = ActionReader.Read(action.Value);
		var result = await games.HandleAction(gameId, currentUser.Id!, currentUser.Username, playerAction);
		return TypedResults.Ok(new ActionAnswer(result.Handled, result.ErrorMessage));
	}

	/// <summary>
	/// Judges a federation selection for the signed-in player; nothing is changed. A refusal is a 200 with valid false
	/// and the reason, an unknown game a 404. Missing lists count as empty.
	/// </summary>
	private static async Task<Results<Ok<FederationCheckAnswer>, ContentHttpResult, NotFound>> CheckFederation(
		string gameId, [FromBody] CheckFederationData? data, HttpRequest request, GameManager gameManager, GamesService games, CurrentUser currentUser)
	{
		if (data == null)
		{
			return MissingBody(request);
		}
		if (await gameManager.GetGame(gameId) == null)
		{
			return TypedResults.NotFound();
		}
		var (valid, errorMessage) = await games.CheckFederation(gameId, currentUser.Id!, data.SelectedBuildings ?? [], data.SelectedSatellites ?? []);
		return TypedResults.Ok(new FederationCheckAnswer(valid, errorMessage));
	}

	/// <summary>
	/// Creator only. The actionId check comes first, as on the old server; the 400 and 401 bodies are the message as a
	/// JSON string. The creator is the stored creator id, and an unknown game is a 404 (the old server failed on both,
	/// building a view first: two rows of the spec's deliberate differences). Rolling back an ended game throws (500).
	/// </summary>
	private static async Task<Results<BadRequest<string>, JsonHttpResult<string>, NotFound, NoContent>> RollbackGameAtAction(
		string id, GameManager gameManager, GamesService games, CurrentUser currentUser, int actionId = 0)
	{
		if (actionId <= 0)
		{
			return TypedResults.BadRequest("Action Id must be greater than 0");
		}
		var game = await gameManager.GetGame(id);
		if (game == null)
		{
			return TypedResults.NotFound();
		}
		if (currentUser.Id != game.CreatedBy)
		{
			return TypedResults.Json("Only the player who created the game can rollback the state to a certain action.", statusCode: StatusCodes.Status401Unauthorized);
		}
		await games.Rollback(id, actionId);
		return TypedResults.NoContent();
	}

	/// <summary>
	/// Remembers the last move the signed-in player has seen (see GamesService.MarkSeen). The body is checked first, then
	/// the id (the 400 and 401 bodies are the message as a JSON string, as for the rollback); an unknown game is a 404, a
	/// viewer who plays no part in the game a 401. An ended game is accepted.
	/// </summary>
	private static async Task<Results<BadRequest<string>, JsonHttpResult<string>, NotFound, NoContent, ContentHttpResult>> MarkSeen(
		string gameId, [FromBody] MarkSeenData? data, HttpRequest request, GameManager gameManager, GamesService games, CurrentUser currentUser)
	{
		if (data == null)
		{
			return MissingBody(request);
		}
		if (data.ActionId is null or <= 0)
		{
			return TypedResults.BadRequest("Action Id must be greater than 0");
		}
		var game = await gameManager.GetGame(gameId);
		if (game == null)
		{
			return TypedResults.NotFound();
		}
		if (!game.Players.Any(p => p.Id == currentUser.Id))
		{
			return TypedResults.Json("Only the players of the game can mark its moves as seen.", statusCode: StatusCodes.Status401Unauthorized);
		}
		await games.MarkSeen(game, currentUser.Id!, data.ActionId.Value);
		return TypedResults.NoContent();
	}

	/// <summary>The signed-in player's notes as text; none is a 204 with no body.</summary>
	private static async Task<Results<ContentHttpResult, NoContent>> GetNotes(string gameId, GameManager gameManager, CurrentUser currentUser)
	{
		var notes = await gameManager.GetPlayerNotes(currentUser.Id!, gameId);
		return notes == null ? TypedResults.NoContent() : TypedResults.Text(notes);
	}

	/// <summary>
	/// Null notes are refused with a 400 validation problem: the old server's binding required the non-nullable string
	/// (empty text passes that check).
	/// </summary>
	private static async Task<Results<ContentHttpResult, NoContent>> SaveNotes(
		string gameId, [FromBody] SaveNotesData? data, HttpRequest request, GameManager gameManager, CurrentUser currentUser)
	{
		if (data == null)
		{
			return MissingBody(request);
		}
		if (data.Notes == null)
		{
			return GameQueriesEndpoints.ValidationProblem("Notes", "The Notes field is required.");
		}
		await gameManager.SavePlayerNotes(currentUser.Id!, gameId, data.Notes);
		return TypedResults.NoContent();
	}

	/// <summary>
	/// Creator only, decided on the stored creator id; an unknown game is a 404 (see RollbackGameAtAction). Deleting
	/// an ended game throws (500).
	/// </summary>
	private static async Task<Results<JsonHttpResult<string>, NotFound, NoContent>> DeleteGame(string id, GameManager gameManager, CurrentUser currentUser)
	{
		var game = await gameManager.GetGame(id);
		if (game == null)
		{
			return TypedResults.NotFound();
		}
		if (currentUser.Id != game.CreatedBy)
		{
			return TypedResults.Json("Only the player who created the game can delete it.", statusCode: StatusCodes.Status401Unauthorized);
		}
		await gameManager.DeleteGame(id);
		return TypedResults.NoContent();
	}

	/// <summary>
	/// What MVC's body binding answered for a missing body: 415 without a JSON content type (only the status is
	/// contract), otherwise a 400 validation problem.
	/// </summary>
	private static ContentHttpResult MissingBody(HttpRequest request)
	{
		return request.HasJsonContentType()
			? GameQueriesEndpoints.ValidationProblem("", "A non-empty request body is required.")
			: TypedResults.Content(null, statusCode: StatusCodes.Status415UnsupportedMediaType);
	}

	public sealed record ActionAnswer(bool Handled, string? ErrorMessage);

	public sealed record FederationCheckAnswer(bool Valid, string? ErrorMessage);

	public sealed class CheckFederationData
	{
		public List<string>? SelectedBuildings { get; set; }
		public List<string>? SelectedSatellites { get; set; }
	}

	public sealed class MarkSeenData
	{
		public int? ActionId { get; set; }
	}

	public sealed class SaveNotesData
	{
		public string? Notes { get; set; }
	}
}
