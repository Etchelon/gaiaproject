using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GaiaProject.Engine.DataAccess.Abstractions;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.ActionHandlers.Rounds;
using GaiaProject.Engine.Logic.Entities.Effects;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Decisions;
using GaiaProject.Engine.Model.Players;
using Xunit;

namespace Engine.Test.Logic.ActionHandlers.Rounds
{
	public class BescodsResearchProgressActionHandlerTests : IClassFixture<TestGameDataProvider>
	{
		private readonly IProvideGameData _gameDataProvider;
		private readonly BescodsResearchProgressActionHandler handler = new BescodsResearchProgressActionHandler();

		public BescodsResearchProgressActionHandlerTests(TestGameDataProvider gameDataProvider)
		{
			this._gameDataProvider = gameDataProvider;
		}

		[Fact]
		public async Task ShouldOfferEveryTrackTiedForTheLowestStep()
		{
			var game = (await _gameDataProvider.GetGame("ROUNDS_GAME")).Clone();
			var player = game.Players.First();
			player.RaceId = Race.Bescods;
			player.State.ResearchAdvancements = new List<ResearchAdvancement>
			{
				new ResearchAdvancement { Track = ResearchTrackType.Terraformation, Steps = 2 },
				new ResearchAdvancement { Track = ResearchTrackType.Navigation, Steps = 1 },
				new ResearchAdvancement { Track = ResearchTrackType.ArtificialIntelligence, Steps = 0 },
				new ResearchAdvancement { Track = ResearchTrackType.Gaiaformation, Steps = 3 },
				new ResearchAdvancement { Track = ResearchTrackType.Economy, Steps = 0 },
				new ResearchAdvancement { Track = ResearchTrackType.Science, Steps = 1 },
			};

			var action = new BescodsResearchProgressAction { Id = 1, PlayerId = player.Id };
			var effects = handler.Handle(game, action);

			var decision = Assert.IsType<FreeTechnologyStepDecision>(Assert.Single(effects.OfType<PendingDecisionEffect>()).Decision);
			Assert.Equal(
				new List<ResearchTrackType> { ResearchTrackType.ArtificialIntelligence, ResearchTrackType.Economy },
				decision.ResearchableTechnologies
			);
		}
	}
}
