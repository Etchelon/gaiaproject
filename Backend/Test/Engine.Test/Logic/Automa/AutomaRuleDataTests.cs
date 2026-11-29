using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Automa;
using GaiaProject.Engine.Logic.Utils;
using Xunit;

namespace Engine.Test.Logic.Automa
{
	public class AutomaRuleDataTests
	{
		[Fact]
		public void SeventeenDecisionCards()
		{
			Assert.Equal(Enumerable.Range(1, 17), AutomaCards.All.Select(c => c.Number));
			Assert.Equal(new[] { 1, 2, 4, 5, 7, 13 }, AutomaCards.All.Where(c => c.Starting).Select(c => c.Number));
			Assert.Equal(4, AutomaCards.All.Count(c => c.Action == AutomaAction.Upgrade));
			Assert.Equal(3, AutomaCards.All.Count(c => c.Action == AutomaAction.BuildMine));
			Assert.Equal(4, AutomaCards.All.Count(c => c.Action == AutomaAction.PowerQic));
			Assert.Equal(2, AutomaCards.All.Count(c => c.Action == AutomaAction.ResearchHighest));
			Assert.Equal(2, AutomaCards.All.Count(c => c.Action == AutomaAction.ResearchRandom));
			Assert.Equal(2, AutomaCards.All.Count(c => c.Action == AutomaAction.FactionAction));
			Assert.Equal(new[] { 1, 2, 3, 5, 8, 10, 12, 16 }, AutomaCards.All.Where(c => c.PassX).Select(c => c.Number));
		}

		[Fact]
		public void CardRowsAsPrinted()
		{
			Assert.Equal(new DecisionCard(1, true, AutomaAction.Upgrade, 1, true, 1, 1, AutomaFinalTile.Top, 4, AutomaDirection.Right, 1, AutomaDirection.Right), AutomaCards.Get(1));
			Assert.Equal(new DecisionCard(8, false, AutomaAction.BuildMine, 3, true, 2, 3, AutomaFinalTile.Bottom, 4, AutomaDirection.Left, 1, AutomaDirection.Left), AutomaCards.Get(8));
			Assert.Equal(new DecisionCard(13, true, AutomaAction.FactionAction, 0, false, 3, 3, AutomaFinalTile.None, 2, AutomaDirection.Left, 2, AutomaDirection.Left), AutomaCards.Get(13));
			Assert.Equal(new DecisionCard(15, false, AutomaAction.ResearchHighest, 1, false, 1, 5, AutomaFinalTile.Top, 2, AutomaDirection.Left, 2, AutomaDirection.Right), AutomaCards.Get(15));
			Assert.Equal(new DecisionCard(17, false, AutomaAction.ResearchRandom, 2, false, 1, 2, AutomaFinalTile.Bottom, 2, AutomaDirection.Right, 5, AutomaDirection.Right), AutomaCards.Get(17));
		}

		[Fact]
		public void SevenFactionsOnePerColour()
		{
			Assert.Equal(new[] { Race.Terrans, Race.Geodens, Race.HadschHallas, Race.Xenos, Race.Itars, Race.Taklons, Race.Firaks }, AutomaFactions.All.Select(f => f.Race));
			Assert.Equal(7, AutomaFactions.All.Select(f => RaceUtils.GetColor(f.Race)).Distinct().Count());
			Assert.Equal(new[] { 2, 1, 1, 2, 4, 2, 2 }, AutomaFactions.All.Select(f => f.Vp));
			Assert.Equal(new ResearchTrackType?[] { ResearchTrackType.Gaiaformation, ResearchTrackType.Terraformation, ResearchTrackType.Economy, ResearchTrackType.ArtificialIntelligence, null, null, null }, AutomaFactions.All.Select(f => f.SetupTrack));
			Assert.Equal(new[] { 2, 2, 2, 3, 2, 2, 2 }, AutomaFactions.All.Select(f => f.StartingMines));
			Assert.Equal(new FactionStep(AutomaStepKind.BuildMine, 3, MineTieBreak.NearestToPerson), AutomaFactions.Get(Race.Taklons).Steps[0]);
			Assert.Equal((AutomaOngoing.HadschHallasTradingStation, 3), (AutomaFactions.Get(Race.HadschHallas).Ongoing, AutomaFactions.Get(Race.HadschHallas).OngoingVp));
			Assert.False(AutomaFactions.Plays(Race.Lantids));
		}

		[Theory]
		[InlineData(RoundScoringTileType.PointsPerTerraformingStep2, 4, 6)]
		[InlineData(RoundScoringTileType.PointsPerResearchStep2, 2, 4)]
		[InlineData(RoundScoringTileType.PointsPerMine2, 4, 6)]
		[InlineData(RoundScoringTileType.PointsPerTradingStation3, 3, 6)]
		[InlineData(RoundScoringTileType.PointsPerTradingStation4, 3, 6)]
		[InlineData(RoundScoringTileType.PointsPerGaiaPlanet3, 2, 2)]
		[InlineData(RoundScoringTileType.PointsPerGaiaPlanet4, 2, 2)]
		[InlineData(RoundScoringTileType.PointsPerBigBuilding5, 0, 5)]
		[InlineData(RoundScoringTileType.PointsPerBigBuilding5Bis, 0, 5)]
		[InlineData(RoundScoringTileType.PointsPerFederation5, 0, 5)]
		public void RoundTileVpWhenPassing(RoundScoringTileType tile, int early, int late)
		{
			foreach (var round in new[] { 1, 2, 3 }) Assert.Equal(early, AutomaRules.PassVp(tile, round));
			foreach (var round in new[] { 4, 5, 6 }) Assert.Equal(late, AutomaRules.PassVp(tile, round));
		}

		[Fact]
		public void Difficulties()
		{
			Assert.Equal(new[] { 1, 4, 5, 7, 13 }, AutomaRules.StartingCards(AutomaDifficulty.Automalein));
			Assert.Equal(new[] { 1, 2, 4, 5, 7, 13 }, AutomaRules.StartingCards(AutomaDifficulty.Automa));
			Assert.Equal(new[] { 1, 2, 4, 5, 7, 9, 13 }, AutomaRules.StartingCards(AutomaDifficulty.Automaechtig));
			Assert.Equal(new[] { 1, 2, 4, 5, 7, 9, 13, 15 }, AutomaRules.StartingCards(AutomaDifficulty.Ultoma));
			Assert.Equal(new[] { 1, 2, 4, 5, 7, 9, 13, 15 }, AutomaRules.StartingCards(AutomaDifficulty.Alptrauma));
			Assert.Equal(new[] { 2 }, AutomaRules.RemovedCards(AutomaDifficulty.Automalein));
			Assert.Empty(AutomaRules.RemovedCards(AutomaDifficulty.Ultoma));
			Assert.Equal(0, AutomaRules.StartingVp(AutomaDifficulty.Automalein));
			Assert.Equal(10, AutomaRules.StartingVp(AutomaDifficulty.Alptrauma));
			Assert.Equal(4, AutomaRules.WithDifficulty(3, AutomaDifficulty.Alptrauma));
			Assert.Equal(0, AutomaRules.WithDifficulty(0, AutomaDifficulty.Alptrauma));
			Assert.Equal(3, AutomaRules.WithDifficulty(3, AutomaDifficulty.Ultoma));
		}
	}
}
