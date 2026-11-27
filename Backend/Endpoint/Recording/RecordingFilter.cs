using System;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using GaiaProject.Core.DataAccess.Abstractions;
using GaiaProject.Endpoint.Authentication;
using GaiaProject.Endpoint.Controllers;
using GaiaProject.Endpoint.WorkerServices;
using GaiaProject.Engine.DataAccess;
using GaiaProject.Engine.DataAccess.Abstractions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace GaiaProject.Endpoint.Recording
{
	/// <summary>
	/// Development only: records CreateGame, Action and RollbackGameAtAction of GaiaProjectController,
	/// with the views every player and an anonymous visitor would get from Game/{id} afterwards.
	/// It only observes: a failure to record is logged and the request goes on.
	/// </summary>
	public class RecordingFilter : IAsyncActionFilter
	{
		private const string Anonymous = "anonymous";

		private readonly GameRecorder _recorder;
		private readonly IProvideGameData _gameData;
		private readonly IProvideUserData _userData;
		private readonly GamesWorkerService _workerService;
		private readonly JsonSerializerSettings _jsonSettings;
		private readonly ILogger<RecordingFilter> _logger;

		public RecordingFilter(GameRecorder recorder, IProvideGameData gameData, IProvideUserData userData, GamesWorkerService workerService,
			IOptions<MvcNewtonsoftJsonOptions> jsonOptions, ILogger<RecordingFilter> logger)
		{
			_recorder = recorder;
			_gameData = gameData;
			_userData = userData;
			_workerService = workerService;
			_jsonSettings = jsonOptions.Value.SerializerSettings;
			_logger = logger;
		}

		public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
		{
			var action = context.Controller is GaiaProjectController
				? (context.ActionDescriptor as ControllerActionDescriptor)?.ActionName
				: null;
			// Action and RollbackGameAtAction take the game id from the route
			var routeGameId = context.ActionArguments.TryGetValue(action == nameof(GaiaProjectController.Action) ? "gameId" : "id", out var value)
				? value as string
				: null;
			var playerId = (context.HttpContext.User as ActiveUser)?.Id;
			switch (action)
			{
				case nameof(GaiaProjectController.CreateGame):
					{
						var executed = await next();
						if (Status(executed) == 200 && executed.Result is ObjectResult { Value: string gameId })
						{
							await RecordUnderLock(gameId, () => Created(gameId, playerId));
						}
						return;
					}
				case nameof(GaiaProjectController.Action) when routeGameId is string gameId:
					{
						var request = context.ActionArguments.TryGetValue("action", out var body) ? body as JToken : null;
						var gameLock = _recorder.LockFor(gameId);
						await gameLock.WaitAsync();
						try
						{
							var executed = await next();
							await Record(gameId, async () =>
							{
								var status = Status(executed);
								var response = Response(executed, status);
								var line = new JObject
								{
									["kind"] = "action",
									["playerId"] = playerId,
									["request"] = request ?? JValue.CreateNull(),
									["status"] = status,
									["response"] = response,
								};
								if ((response as JObject)?["handled"]?.Value<bool>() == true)
								{
									line["views"] = await Views(gameId);
								}
								return line;
							});
						}
						finally
						{
							gameLock.Release();
						}
						return;
					}
				case nameof(GaiaProjectController.RollbackGameAtAction) when routeGameId is string gameId:
					{
						var actionId = context.ActionArguments.TryGetValue("actionId", out var actionIdValue) && actionIdValue is int id ? id : 0;
						var gameLock = _recorder.LockFor(gameId);
						await gameLock.WaitAsync();
						try
						{
							var executed = await next();
							await Record(gameId, async () =>
							{
								var status = Status(executed);
								var line = new JObject
								{
									["kind"] = "rollback",
									["playerId"] = playerId,
									["actionId"] = actionId,
									["status"] = status,
									["response"] = Response(executed, status),
								};
								if (status == 204)
								{
									line["views"] = await Views(gameId);
								}
								return line;
							});
						}
						finally
						{
							gameLock.Release();
						}
						return;
					}
				default:
					await next();
					return;
			}
		}

		private async Task RecordUnderLock(string gameId, Func<Task<JObject>> build)
		{
			var gameLock = _recorder.LockFor(gameId);
			await gameLock.WaitAsync();
			try
			{
				await Record(gameId, build);
			}
			finally
			{
				gameLock.Release();
			}
		}

		private async Task Record(string gameId, Func<Task<JObject>> build)
		{
			try
			{
				await _recorder.Append(gameId, await build());
			}
			catch (Exception ex)
			{
				_logger.LogWarning(ex, "Could not record a request for game {GameId}", gameId);
			}
		}

		private async Task<JObject> Created(string gameId, string? createdBy)
		{
			// Creating a game does not fill the games cache, so these come from storage
			var game = await _gameData.GetGame(gameId);
			var initialState = await _gameData.GetInitialGameState(gameId);
			var players = new JArray();
			foreach (var player in game.Players)
			{
				var user = await _userData.GetUser(player.Id);
				players.Add(new JObject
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
			return new JObject
			{
				["kind"] = "created",
				["gameId"] = gameId,
				["createdBy"] = createdBy,
				["players"] = players,
				["gameDocument"] = GameDocumentSerializer.ToJson(game),
				["initialStateDocument"] = GameDocumentSerializer.ToJson(initialState),
				["views"] = await Views(gameId),
			};
		}

		/// <summary>What Game/{id} returns to each player and to an anonymous visitor, built by the same method that route uses.</summary>
		private async Task<JObject> Views(string gameId)
		{
			// Saving a handled action clears the cached game, so this reads it back from storage
			var game = await _gameData.GetGame(gameId);
			var views = new JObject();
			foreach (var player in game.Players)
			{
				views[player.Id] = ToJson(await _workerService.GetGame(gameId, player.Id));
			}
			views[Anonymous] = ToJson(await _workerService.GetGame(gameId, null));
			return views;
		}

		private static int Status(ActionExecutedContext executed)
		{
			if (executed.Exception != null && !executed.ExceptionHandled)
			{
				return 500;
			}
			return executed.Result is IStatusCodeActionResult { StatusCode: int status } ? status : 200;
		}

		/// <summary>The body as the API's JSON output formatter writes it; none for a 5xx, whose body is an error page.</summary>
		private JToken Response(ActionExecutedContext executed, int status)
		{
			return status < 500 && executed.Result is ObjectResult result
				? ToJson(result.Value)
				: JValue.CreateNull();
		}

		/// <summary>Serialises as the MVC Newtonsoft formatter does, then parses the text without turning strings into dates.</summary>
		private JToken ToJson(object? value)
		{
			using var writer = new StringWriter(CultureInfo.InvariantCulture);
			JsonSerializer.Create(_jsonSettings).Serialize(writer, value);
			using var reader = new JsonTextReader(new StringReader(writer.ToString()))
			{
				DateParseHandling = DateParseHandling.None,
				MaxDepth = null,
			};
			return JToken.ReadFrom(reader);
		}
	}
}
