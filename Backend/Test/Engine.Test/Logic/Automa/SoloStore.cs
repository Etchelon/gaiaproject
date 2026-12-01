using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;
using GaiaProject.Core.DataAccess.Abstractions;
using GaiaProject.Core.Logic;
using GaiaProject.Core.Model;
using GaiaProject.Engine.Commands;
using GaiaProject.Engine.DataAccess;
using GaiaProject.Engine.DataAccess.Abstractions;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic;
using GaiaProject.Engine.Model;
using Microsoft.Extensions.Logging.Abstractions;

namespace Engine.Test.Logic.Automa
{
	/// <summary>
	/// A game manager over an in-memory store that keeps every document as stored JSON and reads it back on every call,
	/// so what a test sees is what the database would hand back.
	/// </summary>
	public class SoloStore
	{
		public const string PersonId = "11111111-1111-4111-8111-111111111111";

		private readonly GameStore _games = new GameStore();

		public GameManager Manager { get; }

		public SoloStore()
		{
			Manager = new GameManager(NullLogger<GameManager>.Instance, _games, new UserManager(new Users()));
		}

		public Task<GaiaProjectGame> Stored(string id) => _games.GetGame(id);

		public string StoredJson(string id) => _games.Json[id];

		public Task<InitialGaiaProjectGameState> InitialState(string id) => _games.GetInitialGameState(id);

		public void Mutate(string id, Action<GaiaProjectGame> change)
		{
			var game = GameDocumentSerializer.FromJson<GaiaProjectGame>(_games.Json[id]);
			change(game);
			_games.Json[id] = GameDocumentSerializer.ToJson(game);
		}

		public static CreateGameCommand Solo(Race? faction, AutomaDifficulty difficulty, RaceSelectionMode mode = RaceSelectionMode.TurnOrder, bool rotateSectors = false)
		{
			return new CreateGameCommand
			{
				PlayerIds = Array.Empty<string>(),
				Options = new GameOptions
				{
					GameName = "Solo",
					MapShape = MapShape.Standard2P,
					TurnOrderSelectionMode = TurnOrderSelectionMode.Random,
					FactionSelectionMode = mode,
					RotateSectorsInSetup = rotateSectors,
					Automa = new AutomaOptions { Faction = faction, Difficulty = difficulty }
				}
			};
		}

		private class GameStore : IProvideGameData
		{
			public Dictionary<string, string> Json { get; } = new Dictionary<string, string>();
			private readonly Dictionary<string, string> _initial = new Dictionary<string, string>();

			public Task<string> CreateGame(GaiaProjectGame game)
			{
				game.Id = GameIds.New();
				game.Slug = game.Id;
				Json[game.Id] = GameDocumentSerializer.ToJson(game);
				_initial[game.Id] = GameDocumentSerializer.ToJson(new InitialGaiaProjectGameState
				{
					Id = GameIds.New(),
					GameId = game.Id,
					Players = game.Players,
					BoardState = game.BoardState,
					Setup = game.Setup
				});
				return Task.FromResult(game.Id);
			}

			public Task SaveGame(GaiaProjectGame game)
			{
				Json[game.Id] = GameDocumentSerializer.ToJson(game);
				return Task.CompletedTask;
			}

			public Task<GaiaProjectGame> GetGame(string id) => Task.FromResult(GameDocumentSerializer.FromJson<GaiaProjectGame>(Json[id]));
			public Task<GaiaProjectGame> GetGameBySlug(string slug) => GetGame(slug);
			public Task<InitialGaiaProjectGameState> GetInitialGameState(string gameId) => Task.FromResult(GameDocumentSerializer.FromJson<InitialGaiaProjectGameState>(_initial[gameId]));

			public Task<GaiaProjectGame[]> GetUserGames(string userId, bool onlyActive = true) =>
				Task.FromResult(Json.Values.Select(GameDocumentSerializer.FromJson<GaiaProjectGame>).Where(g => g.Players.Any(p => p.Id == userId)).ToArray());

			public Task<GaiaProjectGame[]> GetAllGames(bool active, int page, int pageSize) =>
				Task.FromResult(Json.Values.Select(GameDocumentSerializer.FromJson<GaiaProjectGame>).ToArray());

			public Task<long> CountAllGames(bool active) => Task.FromResult((long)Json.Count);
			public Task<string> GetPlayerNotes(string playerId, string gameId) => Task.FromResult<string>(null);
			public Task SavePlayerNotes(string playerId, string gameId, string notes) => Task.CompletedTask;
			public Task<int?> GetLastSeen(string gameId, string userId) => Task.FromResult<int?>(null);
			public Task SaveLastSeen(string gameId, string userId, int actionId) => Task.CompletedTask;
			public Task ClampLastSeen(string gameId, int latestActionId) => Task.CompletedTask;

			public Task DeleteGame(string id)
			{
				Json.Remove(id);
				_initial.Remove(id);
				return Task.CompletedTask;
			}
		}

		private class Users : IProvideUserData
		{
			public Task<string> GetUsername(string userId) => Task.FromResult(userId == PersonId ? "Solo" : "User-" + userId[..4]);

			public Task<User> GetUser(string id) => throw new NotSupportedException();
			public Task<User> GetUserByUsername(string username) => throw new NotSupportedException();
			public Task<User[]> GetUsers(Expression<Func<User, bool>> predicate) => throw new NotSupportedException();
			public Task<User[]> GetAllUsers() => throw new NotSupportedException();
			public Task<long> CountUnreadNotifications(string userId) => throw new NotSupportedException();
			public Task<List<Notification>> GetUserNotifications(string userId, DateTime earlierThan, int pageSize) => throw new NotSupportedException();
			public Task<List<Notification>> GetUserNotificationsByGame(string userId, string gameId) => throw new NotSupportedException();
			public Task SetNotificationRead(string notificationId) => throw new NotSupportedException();
			public Task SetNotificationsRead(IEnumerable<string> notificationIds) => throw new NotSupportedException();
			public Task<string> CreateUserNotification(Notification notification) => throw new NotSupportedException();
		}
	}
}
