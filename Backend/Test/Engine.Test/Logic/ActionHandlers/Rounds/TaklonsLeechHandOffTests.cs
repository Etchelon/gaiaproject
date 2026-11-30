using System.Linq;
using System.Threading.Tasks;
using GaiaProject.Engine.DataAccess.Abstractions;
using GaiaProject.Engine.Logic;
using GaiaProject.Engine.Logic.ActionHandlers.Rounds;
using GaiaProject.Engine.Logic.Entities.Effects;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Decisions;
using Xunit;

namespace Engine.Test.Logic.ActionHandlers.Rounds
{
	public class TaklonsLeechHandOffTests : IClassFixture<TestGameDataProvider>
	{
		private readonly IProvideGameData _gameDataProvider;
		private readonly TaklonsLeechActionHandler handler = new TaklonsLeechActionHandler();
		private readonly ActionEffectsApplier effectsApplier = new ActionEffectsApplier();

		public TaklonsLeechHandOffTests(TestGameDataProvider gameDataProvider)
		{
			this._gameDataProvider = gameDataProvider;
		}

		private async Task<GaiaProjectGame> GetGameWithPendingLeech(bool autoPass)
		{
			var game = await _gameDataProvider.GetGame("ROUNDS_GAME");
			game.GetPlayer("Player1").Actions.AutoPassAfterPendingDecisions = autoPass;
			game.GetPlayer("Player2").Actions.MustTakeDecision(new TaklonsLeechDecision(1, 2).ForPlayer("Player2"));
			return game;
		}

		private static TaklonsLeechAction Answer(bool accepted) =>
			new TaklonsLeechAction { Id = 1, PlayerId = "Player2", Accepted = accepted, ChargeFirstThenToken = true };

		[Fact]
		public async Task AnsweringTheLastLeechPassesTheTurn()
		{
			var game = await GetGameWithPendingLeech(true);
			var action = Answer(true);

			var effects = handler.Handle(game, action);
			var newState = effectsApplier.ApplyActionEffects(action, game, effects);

			Assert.Equal("Player2", Assert.Single(effects.OfType<PassTurnToPlayerEffect>()).PlayerId);
			Assert.Equal("Player2", newState.CurrentPlayerId);
			Assert.Empty(newState.PendingDecisions);
		}

		[Fact]
		public async Task DecliningPassesTheTurnToo()
		{
			var game = await GetGameWithPendingLeech(true);
			var action = Answer(false);

			var effects = handler.Handle(game, action);
			var newState = effectsApplier.ApplyActionEffects(action, game, effects);

			Assert.Equal("Player2", Assert.Single(effects.OfType<PassTurnToPlayerEffect>()).PlayerId);
			Assert.Equal("Player2", newState.CurrentPlayerId);
			Assert.Empty(newState.PendingDecisions);
		}

		[Fact]
		public async Task WithoutAutoPassTheTurnStays()
		{
			var game = await GetGameWithPendingLeech(false);
			var action = Answer(true);

			var effects = handler.Handle(game, action);
			var newState = effectsApplier.ApplyActionEffects(action, game, effects);

			Assert.Empty(effects.OfType<PassTurnToPlayerEffect>());
			Assert.Equal("Player1", newState.CurrentPlayerId);
		}
	}
}
