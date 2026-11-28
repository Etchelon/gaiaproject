using System.Text.Json;
using GaiaProject.Core.Logic;
using GaiaProject.Engine.Model;
using GaiaProject.Server.Games;
using GaiaProject.Server.Games.Views;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Options;

namespace GaiaProject.Server.Live;

/// <summary>
/// Pushes GameStateChanged to the users who joined the game through the hub: the active player gets their own view,
/// every other joined user the view of a non-active player, and after the game has ended everyone gets the anonymous
/// view. The payload is the view as a JSON string, written as the HTTP answers are. The user id is the one the hub
/// knows (the token's sub): no profile lookup.
/// </summary>
public sealed class HubAnnouncer(IHubContext<GaiaHub> hub, ActiveGamesRegistry activeGamesRegistry, UserManager userManager, IOptions<JsonOptions> jsonOptions)
	: IGameAnnouncer
{
	public async Task GameChanged(GaiaProjectGame game)
	{
		var joined = activeGamesRegistry.GetUsersInGame(game.Id).ToList();
		if (joined.Count == 0)
		{
			return;
		}
		var users = await GameViews.LoadUsers(userManager, [game]);
		var activePlayerId = game.ActivePlayerId;
		if (activePlayerId == null)
		{
			await Push(joined, Payload(GameViews.State(game, null, users)));
			return;
		}

		if (joined.Contains(activePlayerId))
		{
			await Push([activePlayerId], Payload(GameViews.State(game, activePlayerId, users)));
		}
		var others = joined.Where(id => id != activePlayerId).ToList();
		if (others.Count > 0)
		{
			var nonActivePlayerId = game.Players.First(p => p.Id != activePlayerId).Id;
			await Push(others, Payload(GameViews.State(game, nonActivePlayerId, users)));
		}
	}

	private string Payload(object view) => JsonSerializer.Serialize(view, jsonOptions.Value.SerializerOptions);

	private async Task Push(IEnumerable<string> userIds, string payload)
	{
		foreach (var userId in userIds)
		{
			await hub.Clients.User(userId).SendAsync(GaiaHub.GameStateChanged, payload);
		}
	}
}
