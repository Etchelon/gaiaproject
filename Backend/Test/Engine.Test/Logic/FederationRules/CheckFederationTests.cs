using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using GaiaProject.Core.Logic;
using GaiaProject.Engine.DataAccess.Abstractions;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic;
using GaiaProject.Engine.Model;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Engine.Test.Logic.FederationRules
{
	public class CheckFederationTests
	{
		private const string Other = "Other";

		/// <summary>The Terrans' planetary institute on 3-16 (3) next to a trading station on 3-18 (2), and a trading station on 3-12 (2), a space (3-14) away; the Terrans are to move.</summary>
		private static FederationScene BaseScene()
		{
			var scene = FederationScene.For(Race.Terrans)
				.Build("3-16", BuildingType.PlanetaryInstitute)
				.Build("3-18", BuildingType.TradingStation)
				.Build("3-12", BuildingType.TradingStation)
				.Power(0, 0, 5)
				.OtherPlayerBuilds(Race.Ambas, "4-4", BuildingType.Mine);
			scene.Game.Players[0].Actions.MustTakeMainAction();
			return scene;
		}

		private static (GameManager manager, CountingStore store) ManagerOn(GaiaProjectGame game)
		{
			var store = new CountingStore(game);
			return (new GameManager(NullLogger<GameManager>.Instance, store, new UserManager(null)), store);
		}

		[Fact]
		public async Task ALegalSelectionByTheActivePlayerIsValid()
		{
			var scene = BaseScene();
			var (manager, _) = ManagerOn(scene.Game);

			var (valid, error) = await manager.CheckFederation(scene.Game.Id, scene.PlayerId, new[] { "3-16", "3-12" }, new[] { "3-14" });

			Assert.True(valid);
			Assert.Null(error);
		}

		[Fact]
		public async Task ASelectionThatIsNotConnectedIsRefused()
		{
			var scene = BaseScene();
			var (manager, _) = ManagerOn(scene.Game);

			var (valid, error) = await manager.CheckFederation(scene.Game.Id, scene.PlayerId, new[] { "3-16", "3-12" }, Array.Empty<string>());

			Assert.False(valid);
			Assert.Contains("not connected", error);
		}

		[Fact]
		public async Task NullListsCountAsEmpty()
		{
			var scene = BaseScene();
			var (manager, _) = ManagerOn(scene.Game);

			var (valid, error) = await manager.CheckFederation(scene.Game.Id, scene.PlayerId, null, null);

			Assert.False(valid);
			Assert.NotNull(error);
		}

		[Fact]
		public async Task AnotherPlayerIsNotTheActivePlayer()
		{
			var scene = BaseScene();
			var (manager, _) = ManagerOn(scene.Game);

			var (valid, error) = await manager.CheckFederation(scene.Game.Id, Other, new[] { "3-16", "3-12" }, new[] { "3-14" });

			Assert.False(valid);
			Assert.Contains("You are not the active player", error);
		}

		[Fact]
		public async Task AGameStillInSetupIsRefusedWithAReason()
		{
			var scene = BaseScene();
			scene.Game.CurrentPhaseId = GamePhase.Setup;
			var (manager, _) = ManagerOn(scene.Game);

			var (valid, error) = await manager.CheckFederation(scene.Game.Id, scene.PlayerId, new[] { "3-16", "3-12" }, new[] { "3-14" });

			Assert.False(valid);
			Assert.Contains("setup", error);
		}

		[Fact]
		public async Task AnEndedGameIsRefusedWithAReason()
		{
			var scene = BaseScene();
			scene.Game.Ended = DateTime.Now;
			var (manager, _) = ManagerOn(scene.Game);

			var (valid, error) = await manager.CheckFederation(scene.Game.Id, scene.PlayerId, new[] { "3-16", "3-12" }, new[] { "3-14" });

			Assert.False(valid);
			Assert.Contains("over", error);
		}

		[Fact]
		public async Task CheckingSavesNothing()
		{
			var scene = BaseScene();
			var (manager, store) = ManagerOn(scene.Game);

			await manager.CheckFederation(scene.Game.Id, scene.PlayerId, new[] { "3-16", "3-12" }, new[] { "3-14" });
			await manager.CheckFederation(scene.Game.Id, Other, new[] { "3-16", "3-12" }, new[] { "3-14" });

			Assert.Equal(0, store.SaveCount);
		}

		private sealed class CountingStore : IProvideGameData
		{
			private readonly GaiaProjectGame _game;

			public int SaveCount { get; private set; }

			public CountingStore(GaiaProjectGame game) => _game = game;

			public Task<GaiaProjectGame> GetGame(string id) => Task.FromResult(_game);
			public Task SaveGame(GaiaProjectGame game)
			{
				++SaveCount;
				return Task.CompletedTask;
			}

			public Task<GaiaProjectGame> GetGameBySlug(string slug) => throw new NotSupportedException();
			public Task<InitialGaiaProjectGameState> GetInitialGameState(string gameId) => throw new NotSupportedException();
			public Task<GaiaProjectGame[]> GetUserGames(string userId, bool onlyActive = true) => throw new NotSupportedException();
			public Task<GaiaProjectGame[]> GetAllGames(bool active, int page, int pageSize) => throw new NotSupportedException();
			public Task<long> CountAllGames(bool active) => throw new NotSupportedException();
			public Task<string> CreateGame(GaiaProjectGame game) => throw new NotSupportedException();
			public Task<string> GetPlayerNotes(string playerId, string gameId) => throw new NotSupportedException();
			public Task SavePlayerNotes(string playerId, string gameId, string notes) => throw new NotSupportedException();
			public Task<int?> GetLastSeen(string gameId, string userId) => throw new NotSupportedException();
			public Task SaveLastSeen(string gameId, string userId, int actionId) => throw new NotSupportedException();
			public Task ClampLastSeen(string gameId, int latestActionId) => throw new NotSupportedException();
			public Task DeleteGame(string id) => throw new NotSupportedException();
		}
	}
}
