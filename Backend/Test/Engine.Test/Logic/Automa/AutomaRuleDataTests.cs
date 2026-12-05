using System;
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

		// The table of spec section 1, row by row: number, start, action, VP, pass X, pass booster, setup booster, final tile,
		// range, direction, count and its direction.
		[Theory]
		[InlineData(1, true, AutomaAction.Upgrade, 1, true, 1, 1, AutomaFinalTile.Top, 4, AutomaDirection.Right, 1, AutomaDirection.Right)]
		[InlineData(2, true, AutomaAction.Upgrade, 1, true, 2, 2, AutomaFinalTile.Bottom, 2, AutomaDirection.Right, 2, AutomaDirection.Right)]
		[InlineData(3, false, AutomaAction.ResearchHighest, 1, true, 3, 3, AutomaFinalTile.Top, 2, AutomaDirection.Right, 3, AutomaDirection.Right)]
		[InlineData(4, true, AutomaAction.BuildMine, 1, false, 1, 4, AutomaFinalTile.None, 2, AutomaDirection.Left, 4, AutomaDirection.Left)]
		[InlineData(5, true, AutomaAction.PowerQic, 1, true, 2, 5, AutomaFinalTile.Bottom, 2, AutomaDirection.Left, 5, AutomaDirection.Left)]
		[InlineData(6, false, AutomaAction.BuildMine, 3, false, 3, 1, AutomaFinalTile.Top, 2, AutomaDirection.Right, 1, AutomaDirection.Left)]
		[InlineData(7, true, AutomaAction.ResearchRandom, 0, false, 3, 2, AutomaFinalTile.Top, 2, AutomaDirection.Right, 4, AutomaDirection.Right)]
		[InlineData(8, false, AutomaAction.BuildMine, 3, true, 2, 3, AutomaFinalTile.Bottom, 4, AutomaDirection.Left, 1, AutomaDirection.Left)]
		[InlineData(9, false, AutomaAction.FactionAction, 0, false, 3, 4, AutomaFinalTile.Bottom, 2, AutomaDirection.Left, 2, AutomaDirection.Left)]
		[InlineData(10, false, AutomaAction.Upgrade, 3, true, 1, 5, AutomaFinalTile.Top, 2, AutomaDirection.Left, 3, AutomaDirection.Left)]
		[InlineData(11, false, AutomaAction.Upgrade, 2, false, 2, 1, AutomaFinalTile.Bottom, 4, AutomaDirection.Right, 1, AutomaDirection.Right)]
		[InlineData(12, false, AutomaAction.PowerQic, 3, true, 3, 2, AutomaFinalTile.Top, 2, AutomaDirection.Left, 1, AutomaDirection.Left)]
		[InlineData(13, true, AutomaAction.FactionAction, 0, false, 3, 3, AutomaFinalTile.None, 2, AutomaDirection.Left, 2, AutomaDirection.Left)]
		[InlineData(14, false, AutomaAction.PowerQic, 3, false, 2, 4, AutomaFinalTile.Bottom, 2, AutomaDirection.Left, 3, AutomaDirection.Left)]
		[InlineData(15, false, AutomaAction.ResearchHighest, 1, false, 1, 5, AutomaFinalTile.Top, 2, AutomaDirection.Left, 2, AutomaDirection.Right)]
		[InlineData(16, false, AutomaAction.PowerQic, 3, true, 1, 1, AutomaFinalTile.Top, 2, AutomaDirection.Right, 3, AutomaDirection.Right)]
		[InlineData(17, false, AutomaAction.ResearchRandom, 2, false, 1, 2, AutomaFinalTile.Bottom, 2, AutomaDirection.Right, 5, AutomaDirection.Right)]
		public void EachCardRowAsTheSpecGivesIt(int number, bool start, AutomaAction action, int vp, bool passX, int passBooster, int setupBooster, AutomaFinalTile finalTile, int range, AutomaDirection direction, int count, AutomaDirection countDirection)
		{
			var card = AutomaCards.Get(number);

			Assert.Equal(
				(number, start, action, vp, passX, passBooster, setupBooster, finalTile, range, direction, count, countDirection),
				(card.Number, card.Starting, card.Action, card.Vp, card.PassX, card.PassBooster, card.SetupBooster, card.FinalTile, card.Range, card.Direction, card.Count, card.CountDirection));
		}

		private static string Row(FactionCard f) =>
			$"{f.Race}; setup {f.SetupTrack?.ToString() ?? "none"}; mines {f.StartingMines}; steps [{string.Join(", ", f.Steps.Select(s => $"{s.Kind}/{s.Range?.ToString() ?? "-"}/{s.TieBreak}"))}]; vp {f.Vp}; ongoing {f.Ongoing} {f.OngoingVp}";

		[Fact]
		public void FactionRowsAsTheSpecGivesThem()
		{
			Assert.Equal("Terrans; setup Gaiaformation; mines 2; steps [ResearchGaiaProject/-/None, BuildMine/4/TransdimPlanet]; vp 2; ongoing None 0", Row(AutomaFactions.Get(Race.Terrans)));
			Assert.Equal("Geodens; setup Terraformation; mines 2; steps [ResearchRandom/-/None, PowerQic/-/None]; vp 1; ongoing GeodensFirstPlanetType 2", Row(AutomaFactions.Get(Race.Geodens)));
			Assert.Equal("HadschHallas; setup Economy; mines 2; steps [UpgradeElseBuildMine/3/None]; vp 1; ongoing HadschHallasTradingStation 3", Row(AutomaFactions.Get(Race.HadschHallas)));
			Assert.Equal("Xenos; setup ArtificialIntelligence; mines 3; steps [BuildMine/2/None, PowerQic/-/None]; vp 2; ongoing XenosDoublePowerQic 0", Row(AutomaFactions.Get(Race.Xenos)));
			Assert.Equal("Itars; setup none; mines 2; steps [PowerQic/-/None, PowerQic/-/None]; vp 4; ongoing None 0", Row(AutomaFactions.Get(Race.Itars)));
			Assert.Equal("Taklons; setup none; mines 2; steps [BuildMine/3/NearestToPerson, PowerQic/-/None]; vp 2; ongoing None 0", Row(AutomaFactions.Get(Race.Taklons)));
			Assert.Equal("Firaks; setup none; mines 2; steps [FiraksUpgrade/-/None]; vp 2; ongoing FiraksResearchAfterResearchLab 0", Row(AutomaFactions.Get(Race.Firaks)));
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
		[InlineData(RoundScoringTileType.PointsPerResearchLab4, 4, 8)]
		[InlineData(RoundScoringTileType.PointsPerNewSector3, 3, 6)]
		[InlineData(RoundScoringTileType.PointsPerNewPlanetType3, 4, 6)]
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
			Assert.Equal(0, AutomaRules.StartingVp(AutomaDifficulty.Automalein, Expansion.None));
			Assert.Equal(10, AutomaRules.StartingVp(AutomaDifficulty.Alptrauma, Expansion.None));
			// Automa spec §1: the base game's starting VP by level
			Assert.Equal(new[] { 0, 10, 10, 10, 10 }, Enum.GetValues<AutomaDifficulty>().Select(d => AutomaRules.StartingVp(d, Expansion.None)));
			// LF p.12: the Lost Fleet's
			Assert.Equal(new[] { 0, 15, 20, 25, 10 }, Enum.GetValues<AutomaDifficulty>().Select(d => AutomaRules.StartingVp(d, Expansion.LostFleet)));
			Assert.Equal(4, AutomaRules.WithDifficulty(3, AutomaDifficulty.Alptrauma));
			Assert.Equal(0, AutomaRules.WithDifficulty(0, AutomaDifficulty.Alptrauma));
			Assert.Equal(3, AutomaRules.WithDifficulty(3, AutomaDifficulty.Ultoma));
		}
	}
}
