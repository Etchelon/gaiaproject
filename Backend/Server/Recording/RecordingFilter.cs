using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Nodes;
using GaiaProject.Core.DataAccess.Abstractions;
using GaiaProject.Core.Logic;
using GaiaProject.Engine.DataAccess;
using GaiaProject.Engine.DataAccess.Abstractions;
using GaiaProject.Engine.Logic;
using GaiaProject.Server.Games.Views;
using GaiaProject.ViewModels;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;

namespace GaiaProject.Server.Recording;

/// <summary>
/// Development only, when Recording:Directory is set: records CreateGame, Action and RollbackGameAtAction with the
/// views every player and an anonymous visitor would get from Game/{id} afterwards, in the line format the old server
/// wrote and the replay tests read (Backend/Test/Server.Test/Recording.cs). It only observes: a failure to record is
/// logged and the request goes on.
/// </summary>
public static class RecordingFilter
{
	private const string Anonymous = "anonymous";

	/// <summary>Records the route when the recorder is on; otherwise the route is left as it is.</summary>
	public static RouteHandlerBuilder Recorded(this RouteHandlerBuilder builder)
	{
		return builder.AddEndpointFilterFactory((factoryContext, next) =>
			factoryContext.ApplicationServices.GetService<GameRecorder>() is { } recorder
				? context => Record(factoryContext.MethodInfo.Name, recorder, context, next)
				: next);
	}

	private static async ValueTask<object?> Record(string route, GameRecorder recorder, EndpointFilterInvocationContext context, EndpointFilterDelegate next)
	{
		var services = context.HttpContext.RequestServices;
		var playerId = context.HttpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
		switch (route)
		{
			case "CreateGame":
				{
					var result = await next(context);
					if (Unwrap(result) is Ok<CreatedGameViewModel> { Value.Id: { } gameId })
					{
						await Locked(recorder, gameId, () => Write(recorder, services, gameId, () => Created(services, gameId, playerId)));
					}
					return result;
				}
			case "Action":
				{
					var gameId = (string)context.HttpContext.GetRouteValue("gameId")!;
					var body = context.Arguments.OfType<JsonElement?>().FirstOrDefault();
					// The old server refused a missing body before its recorder ran
					if (body?.ValueKind is null or JsonValueKind.Undefined)
					{
						return await next(context);
					}
					return await Locked(recorder, gameId, () => Observe(context, next, (status, response) => Write(recorder, services, gameId, async () =>
					{
						var line = new JsonObject
						{
							["kind"] = "action",
							["playerId"] = playerId,
							["request"] = JsonNode.Parse(body.Value.GetRawText()),
							["status"] = status,
							["response"] = response,
						};
						if (response is JsonObject answer && answer["handled"]?.GetValue<bool>() == true)
						{
							line["views"] = await Views(services, gameId);
						}
						return line;
					})));
				}
			case "RollbackGameAtAction":
				{
					var gameId = (string)context.HttpContext.GetRouteValue("id")!;
					var actionId = context.Arguments.OfType<int>().FirstOrDefault();
					return await Locked(recorder, gameId, () => Observe(context, next, (status, response) => Write(recorder, services, gameId, async () =>
					{
						var line = new JsonObject
						{
							["kind"] = "rollback",
							["playerId"] = playerId,
							["actionId"] = actionId,
							["status"] = status,
							["response"] = response,
						};
						if (status == StatusCodes.Status204NoContent)
						{
							line["views"] = await Views(services, gameId);
						}
						return line;
					})));
				}
			default:
				return await next(context);
		}
	}

	private static async Task<T> Locked<T>(GameRecorder recorder, string gameId, Func<Task<T>> body)
	{
		var gameLock = recorder.LockFor(gameId);
		await gameLock.WaitAsync();
		try
		{
			return await body();
		}
		finally
		{
			gameLock.Release();
		}
	}

	private static Task Locked(GameRecorder recorder, string gameId, Func<Task> body) =>
		Locked(recorder, gameId, async () =>
		{
			await body();
			return true;
		});

	/// <summary>
	/// Runs the route, then records it (record must not throw) with its status and its body as the HTTP answer writes it (none for a 5xx, whose
	/// body is an error page). A route that throws is recorded as a 500 and the exception goes on.
	/// </summary>
	private static async Task<object?> Observe(EndpointFilterInvocationContext context, EndpointFilterDelegate next, Func<int, JsonNode?, Task> record)
	{
		object? result;
		try
		{
			result = await next(context);
		}
		catch
		{
			await record(StatusCodes.Status500InternalServerError, null);
			throw;
		}
		var unwrapped = Unwrap(result);
		var status = (unwrapped as IStatusCodeHttpResult)?.StatusCode ?? StatusCodes.Status200OK;
		var response = status < 500 && unwrapped is IValueHttpResult { Value: var value }
			? ToJson(context.HttpContext.RequestServices, value)
			: null;
		await record(status, response);
		return result;
	}

	private static async Task Write(GameRecorder recorder, IServiceProvider services, string gameId, Func<Task<JsonObject>> build)
	{
		try
		{
			await recorder.Append(gameId, await build());
		}
		catch (Exception ex)
		{
			services.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(RecordingFilter)).LogWarning(ex, "Could not record a request for game {GameId}", gameId);
		}
	}

	private static async Task<JsonObject> Created(IServiceProvider services, string gameId, string? createdBy)
	{
		// Read from storage, as every read of a game is
		var gameData = services.GetRequiredService<IProvideGameData>();
		var userData = services.GetRequiredService<IProvideUserData>();
		var game = await gameData.GetGame(gameId);
		var initialState = await gameData.GetInitialGameState(gameId);
		var players = new JsonArray();
		// The Automa's seat has no profile
		foreach (var player in game.Players.Where(p => !p.IsAutoma))
		{
			var user = await userData.GetUser(player.Id);
			players.Add(new JsonObject
			{
				["id"] = user.IdStr,
				["username"] = user.Username,
				["firstName"] = user.FirstName,
				["middleName"] = user.MiddleName,
				["lastName"] = user.LastName,
				["avatar"] = user.Avatar,
				["createdAt"] = user.MemberSince,
			});
		}
		return new JsonObject
		{
			["kind"] = "created",
			["gameId"] = gameId,
			["createdBy"] = createdBy,
			["players"] = players,
			["gameDocument"] = GameDocumentSerializer.ToJson(game),
			["initialStateDocument"] = GameDocumentSerializer.ToJson(initialState),
			["views"] = await Views(services, gameId),
		};
	}

	/// <summary>What Game/{id} returns to each player and to an anonymous visitor, built as that route builds it.</summary>
	private static async Task<JsonObject> Views(IServiceProvider services, string gameId)
	{
		// Read from storage, so this is the game as the handled action saved it
		var game = (await services.GetRequiredService<GameManager>().GetGame(gameId))!;
		var users = await GameViews.LoadUsers(services.GetRequiredService<UserManager>(), [game]);
		var views = new JsonObject();
		foreach (var player in game.Players)
		{
			views[player.Id] = ToJson(services, GameViews.State(game, player.Id, users));
		}
		views[Anonymous] = ToJson(services, GameViews.State(game, null, users));
		return views;
	}

	/// <summary>Written with the HTTP answers' options.</summary>
	private static JsonNode? ToJson(IServiceProvider services, object? value)
	{
		return JsonSerializer.SerializeToNode(value, services.GetRequiredService<IOptions<JsonOptions>>().Value.SerializerOptions);
	}

	/// <summary>The result a Results&lt;...&gt; union holds.</summary>
	private static object? Unwrap(object? result) => result is INestedHttpResult nested ? nested.Result : result;
}
