using GaiaProject.Core.Logic;
using GaiaProject.Core.Model;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;
using GaiaProject.Server.Users;
using GaiaProject.ViewModels;
using GaiaProject.ViewModels.Players;

namespace GaiaProject.Server.Games.Views;

public static partial class GameViews
{
	/// <summary>The avatar of a player whose profile has none, as on the old server.</summary>
	private const string NoAvatar = "https://lorempixel.com/150/150";

	/// <summary>
	/// The profiles of every user the games mention (creators and players), one GetUser per distinct id: the views are
	/// built from this dictionary. An id with no profile maps to null. The Automa has no profile and is never looked up.
	/// </summary>
	public static async Task<IReadOnlyDictionary<string, User?>> LoadUsers(UserManager userManager, IEnumerable<GaiaProjectGame> games)
	{
		var ids = games
			.SelectMany(g => (g.Players ?? []).Where(p => !p.IsAutoma).Select(p => p.Id).Prepend(g.CreatedBy))
			.Where(id => id != null)
			.Distinct();
		var users = new Dictionary<string, User?>();
		foreach (var id in ids)
		{
			users[id] = await userManager.GetUser(id);
		}
		return users;
	}

	/// <summary>A game as the game lists show it. The players are kept in stored order (the game view sorts them).</summary>
	public static GameInfoViewModel Info(GaiaProjectGame game, IReadOnlyDictionary<string, User?> users)
	{
		var activePlayerId = game.ActivePlayerId;
		return new GameInfoViewModel
		{
			Id = game.Id,
			Name = game.Name,
			Slug = game.Slug,
			CreatedBy = Profile(users, game.CreatedBy) is { } creator ? UserViews.ToView(creator) : null,
			Created = game.Created,
			Ended = game.Ended,
			CurrentPhase = game.CurrentPhaseId,
			Expansion = ExpansionOf(game),
			Players = (game.Players ?? []).Select(p => PlayerInfo(p, activePlayerId, users)).ToList(),
		};
	}

	/// <summary>
	/// The username is the one stored in the game. A player without a profile cannot be shown: the old server failed with a
	/// null reference there, and this fails too. The Automa has no profile and no avatar.
	/// </summary>
	private static PlayerInfoViewModel PlayerInfo(PlayerInGame player, string? activePlayerId, IReadOnlyDictionary<string, User?> users)
	{
		var avatarUrl = player.IsAutoma ? null : Avatar(Profile(users, player.Id) ?? throw new InvalidOperationException($"Player {player.Id} has no profile"));
		return new PlayerInfoViewModel
		{
			Id = player.Id,
			Username = player.Username,
			AvatarUrl = avatarUrl,
			RaceId = player.RaceId,
			RaceName = RaceUtils.GetName(player.RaceId ?? Race.None),
			Color = RaceUtils.GetColor(player.RaceId ?? Race.None),
			// A player who has not picked a faction yet has no state
			Points = player.State?.Points ?? 10,
			IsActive = activePlayerId == player.Id,
			Placement = player.Placement,
		};
	}

	/// <summary>The expansion a game is played with: null for a base game (or a game with no options), which names none.</summary>
	private static Expansion? ExpansionOf(GaiaProjectGame game) =>
		game.Options?.Expansion is var expansion and not Expansion.None ? expansion : null;

	private static string Avatar(User profile) => string.IsNullOrEmpty(profile.Avatar) ? NoAvatar : profile.Avatar;

	private static User? Profile(IReadOnlyDictionary<string, User?> users, string? id)
	{
		return id != null && users.TryGetValue(id, out var user) ? user : null;
	}
}
