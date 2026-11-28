using GaiaProject.Engine.Model;

namespace GaiaProject.Server.Games;

/// <summary>
/// Tells the players of a game that it changed: after a handled action, after a rollback, and after CreateGame when the
/// first active player is not the creator; never after a refused action or a delete. Not awaited by the request.
/// </summary>
public interface IGameAnnouncer
{
	Task GameChanged(GaiaProjectGame game);
}

/// <summary>Announces nothing: the live-update hub plugs in here.</summary>
public sealed class NoGameAnnouncer : IGameAnnouncer
{
	public Task GameChanged(GaiaProjectGame game) => Task.CompletedTask;
}
