using GaiaProject.Core.Model;
using GaiaProject.Engine.Model;
using GaiaProject.Server.Users;
using GaiaProject.ViewModels;

namespace GaiaProject.Server.Games.Views;

public static partial class GameViews
{
	/// <summary>
	/// A game as one viewer sees it (viewerId: the signed-in user, null for an anonymous visitor): only the active
	/// player sees their available actions or pending decision. The players are sorted by turn order.
	/// </summary>
	public static GameStateViewModel State(GaiaProjectGame game, string? viewerId, IReadOnlyDictionary<string, User?> users)
	{
		return new GameStateViewModel
		{
			Id = game.Id,
			Name = game.Name,
			Slug = game.Slug,
			CreatedBy = Profile(users, game.CreatedBy) is { } creator ? UserViews.ToView(creator) : null,
			Created = game.Created,
			Ended = game.Ended,
			CurrentPhase = game.CurrentPhaseId,
			Expansion = ExpansionOf(game),
			Players = Caught(() => game.Players.OrderBy(p => p.State != null ? p.State.CurrentRoundTurnOrder : p.InitialOrder))
				?.Select(p => PlayerInGame(p, game))
				.ToList() ?? [],
			BoardState = game.BoardState is { } board ? BoardState(board, game, users) : null,
			ActivePlayer = new ActivePlayerResolver().Resolve(game, viewerId),
			GameLogs = Caught(() => Logs(game)) ?? [],
			AuctionState = game.Setup?.AuctionState is { } auction ? AuctionState(auction, users) : null,
		};
	}

	/// <summary>
	/// The value, or the default when computing it throws a NullReferenceException or an ArgumentNullException: what the
	/// old mapping did for every member it computed with an expression (a collection then became empty). Only that
	/// computation is caught, as there: mapping the elements it yields is not.
	/// </summary>
	private static T? Caught<T>(Func<T> value)
	{
		try
		{
			return value();
		}
		catch (Exception e) when (e is NullReferenceException or ArgumentNullException)
		{
			return default;
		}
	}
}
