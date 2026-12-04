using System;
using System.Linq;
using GaiaProject.Engine.DataAccess;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Catalog;
using GaiaProject.Engine.Logic.Entities.Effects;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Players;
using Rules.Test.Scenario;
using Xunit;
using static Rules.Test.Scenario.RuleSteps;

namespace Rules.Test.LostFleet
{
	/// <summary>
	/// The income of the adjusted Economy tile (LF p.6). The games are 2-player Lost Fleet games in round 1, the Terrans first
	/// and the Xenos second, with the Economy tile's side the test names, the round boosters and round scoring tiles named so
	/// that two games pass alike and no research step scores. What a level of the Economy area earns is measured as
	/// AddedByLevel does: two games alike but for the Terrans' level (one at the level, one at level 0), each through the next
	/// round's income with the booster of the terraforming action (credits only, no VP on passing); the difference of the two
	/// incomes, and of the VP each gained in the meantime, is what the level adds.
	/// </summary>
	public class EconomyTileTests
	{
		private const RoundBoosterType TerransBooster = RoundBoosterType.TerraformActionGainCredits;

		[Theory]
		[Trait("Rule", "LF-BOARD-10")]
		[InlineData(3, 1, 2, 3)]
		[InlineData(4, 2, 2, 2)]
		public void ThePowerSide(int level, int ore, int credits, int power)
		{
			// LF art EconomyPower.webp: level 3 earns 1 ore, 2 credits and charges 3 power; level 4 2 ore, 2 credits, 2 power
			var (income, vp) = AddedByLevel(EconomyTileSide.Power, level);

			Assert.Equal(new IncomeGained(ore, credits, 0, 0, power), income);
			Assert.Equal(0, vp);
		}

		[Theory]
		[Trait("Rule", "LF-BOARD-11")]
		[InlineData(3, 1, 3)]
		[InlineData(4, 2, 4)]
		public void TheVpSide(int level, int ore, int credits)
		{
			// LF art EconomyVP.webp: level 3 earns 1 ore, 3 credits and 1 VP; level 4 2 ore, 4 credits and 1 VP; no power
			var (income, vp) = AddedByLevel(EconomyTileSide.VictoryPoints, level);

			Assert.Equal(new IncomeGained(ore, credits, 0, 0, 0), income);
			Assert.Equal(1, vp);
		}

		[Theory]
		[Trait("Rule", "LF-BOARD-12")]
		[InlineData(EconomyTileSide.Power)]
		[InlineData(EconomyTileSide.VictoryPoints)]
		public void TheOtherLevelsEarnWhatTheBoardPrints(EconomyTileSide side)
		{
			// LF p.6: the tile covers levels 3 and 4 only. RB p.22: level 1 earns 2 credits and charges 1 power, level 2 1 ore,
			// 2 credits and 2 power, level 5 nothing
			Assert.Equal((new IncomeGained(0, 2, 0, 0, 1), 0), AddedByLevel(side, 1));
			Assert.Equal((new IncomeGained(1, 2, 0, 0, 2), 0), AddedByLevel(side, 2));
			Assert.Equal((new IncomeGained(0, 0, 0, 0, 0), 0), AddedByLevel(side, 5));
		}

		[Fact]
		[Trait("Rule", "LF-BOARD-12")]
		public void ReachingLevelThreeStillChargesThreePower()
		{
			// RB p.22: reaching level 3 of any area charges 3 power; the tile covers the income symbols only
			var g = Game(EconomyTileSide.VictoryPoints);
			AtLevel(g, 2);
			PassUntilTurnOf(g, Race.Terrans);
			g.Edit(Race.Terrans, state =>
			{
				state.Resources.Knowledge = 4;
				SetPower(state, 12, 0, 0);
			});

			g.Play(Race.Terrans, new ResearchTechnologyAction { TrackId = ResearchTrackType.Economy });

			g.Expect("Terrans' Economy level", 3, ResearchLevel(g, Race.Terrans, ResearchTrackType.Economy));
			ExpectPower(g, Race.Terrans, 9, 3, 0);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void APlayedStepEarnsTheTilesIncome()
		{
			// The step played to level 3 recomputes the income as the arranged level does: level 3 of the VP side (1 ore,
			// 3 credits, 1 VP) against level 2 of the board (1 ore, 2 credits, 2 power)
			var played = Game(EconomyTileSide.VictoryPoints);
			AtLevel(played, 2);
			PassUntilTurnOf(played, Race.Terrans);
			played.Edit(Race.Terrans, state => state.Resources.Knowledge = 4);
			played.Play(Race.Terrans, new ResearchTechnologyAction { TrackId = ResearchTrackType.Economy });
			played.Play(Race.Terrans, new PassTurnAction());
			var atLevelTwo = Game(EconomyTileSide.VictoryPoints);
			AtLevel(atLevelTwo, 2);

			var (playedIncome, playedVp) = NextIncome(played);
			var (levelTwoIncome, levelTwoVp) = NextIncome(atLevelTwo);

			Assert.Equal(new IncomeGained(0, 1, 0, 0, -2), playedIncome.Minus(levelTwoIncome));
			Assert.Equal(1, playedVp - levelTwoVp);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void TheVpArriveOnceAlsoWhenThePowerIncomesAreSorted()
		{
			// A planetary institute gives the Terrans 4 power and 1 power token of income (RB p.10, p.18), whose order they
			// decide. The VP of the tile are not a power income: they arrive with the resources, once
			var atLevelThree = Game(EconomyTileSide.VictoryPoints);
			atLevelThree.PlaceBuilding(Race.Terrans, "3-16", BuildingType.PlanetaryInstitute);
			AtLevel(atLevelThree, 3);
			var atLevelZero = Game(EconomyTileSide.VictoryPoints);
			atLevelZero.PlaceBuilding(Race.Terrans, "3-16", BuildingType.PlanetaryInstitute);

			var (atTheChoice, atRoundTwo) = VpOfTheIncomePhase(atLevelThree);
			var (atTheChoiceAtZero, atRoundTwoAtZero) = VpOfTheIncomePhase(atLevelZero);

			Assert.Equal(1, atTheChoice - atTheChoiceAtZero);
			Assert.Equal(1, atRoundTwo - atRoundTwoAtZero);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void WithoutATileTheBoardsIncomeHolds()
		{
			// A Lost Fleet game stored before the tile existed has none: levels 3 and 4 earn what the board prints (RB p.22)
			Action<RuleGame> withoutTile = g => g.EditGame(game => game.BoardState.LostFleet.EconomyTile = null);
			Assert.Equal((new IncomeGained(1, 3, 0, 0, 3), 0), AddedByLevel(EconomyTileSide.Power, 3, withoutTile));
			Assert.Equal((new IncomeGained(2, 4, 0, 0, 4), 0), AddedByLevel(EconomyTileSide.Power, 4, withoutTile));

			// A base game never holds the tile's kind of income
			var baseGame = RuleGame.Start(Race.Terrans, Race.Taklons).SkipSetupWithDefaults();
			ResearchTo(baseGame, Race.Terrans, ResearchTrackType.Economy, 0, 4);
			Assert.DoesNotContain("PointsIncome", GameDocumentSerializer.ToJson(baseGame.Game));
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void TheVpIncomeIsStoredAndCopied()
		{
			var g = Game(EconomyTileSide.VictoryPoints);
			AtLevel(g, 3);

			var stored = GameDocumentSerializer.FromJson<GaiaProjectGame>(GameDocumentSerializer.ToJson(g.Game));
			var state = stored.Players.Single(p => p.RaceId == Race.Terrans).State;
			var income = Assert.Single(state.Incomes.OfType<PointsIncome>());
			Assert.Equal(1, income.Points);
			Assert.Equal(IncomeSource.EconomyTrack, income.SourceType);

			var copy = Assert.Single(state.Clone().Incomes.OfType<PointsIncome>());
			Assert.NotSame(income, copy);
			Assert.Equal(1, copy.Points);
			Assert.Equal(IncomeSource.EconomyTrack, copy.SourceType);
		}

		/// <summary>The game of this class, in round 1's actions, with the Economy tile's side named.</summary>
		private static RuleGame Game(EconomyTileSide side)
		{
			return RuleGame.StartLostFleet(s =>
				{
					s.EconomyTile = side;
					s.RoundBoosters = GameCatalog.InPlay<RoundBoosterType>(Expansion.None).Take(5).ToArray();
					s.RoundScoringTiles = new[]
					{
						RoundScoringTileType.PointsPerMine2,
						RoundScoringTileType.PointsPerTradingStation3,
						RoundScoringTileType.PointsPerTradingStation4,
						RoundScoringTileType.PointsPerGaiaPlanet3,
						RoundScoringTileType.PointsPerGaiaPlanet4,
						RoundScoringTileType.PointsPerBigBuilding5,
					};
				},
				Race.Terrans,
				Race.Xenos)
				.SkipSetupWithDefaults();
		}

		/// <summary>
		/// Puts the Terrans at a level of the Economy area and has the engine recompute that income, as PlaceBuilding does for
		/// buildings. A shortcut: no step is played.
		/// </summary>
		private static void AtLevel(RuleGame g, int level)
		{
			var terransId = g.Player(Race.Terrans).Id;
			g.EditGame(game =>
			{
				var terrans = game.Players.Single(p => p.Id == terransId);
				terrans.State.ResearchAdvancements.Single(a => a.Track == ResearchTrackType.Economy).Steps = level;
				new IncomeVariationEffect(IncomeSource.EconomyTrack) { PlayerId = terransId }.ApplyTo(game);
			});
		}

		/// <summary>What the Terrans' level adds to the next round's income and VP, against level 0 (see the class summary).</summary>
		private static (IncomeGained Income, int Vp) AddedByLevel(EconomyTileSide side, int level, Action<RuleGame>? arrange = null)
		{
			var atLevel = Game(side);
			arrange?.Invoke(atLevel);
			AtLevel(atLevel, level);
			var atLevelZero = Game(side);
			arrange?.Invoke(atLevelZero);

			var (income, vp) = NextIncome(atLevel);
			var (incomeAtZero, vpAtZero) = NextIncome(atLevelZero);
			return (income.Minus(incomeAtZero), vp - vpAtZero);
		}

		/// <summary>The Terrans' next round's income, and the VP they gain until round 2's actions.</summary>
		private static (IncomeGained Income, int Vp) NextIncome(RuleGame g)
		{
			var vp = g.Player(Race.Terrans).State.Points;
			var income = IncomeOfNextRound(g, Race.Terrans, TerransBooster);
			return (income, g.Player(Race.Terrans).State.Points - vp);
		}

		/// <summary>
		/// Everybody passes, the Terrans with their booster, and round 2's income phase asks the Terrans for the order of their
		/// power incomes; SkipToRound then answers it. Returns the VP the Terrans gained from round 1 to that question, and
		/// from round 1 to round 2's actions.
		/// </summary>
		private static (int AtTheChoice, int AtRoundTwo) VpOfTheIncomePhase(RuleGame g)
		{
			var before = g.Player(Race.Terrans).State.Points;
			while (g.Game.Rounds.CurrentRound == 1)
			{
				var race = g.ActiveRace;
				var booster = race == Race.Terrans
					? TerransBooster
					: g.Game.BoardState.RoundBoosters.AvailableRoundBooster.First(b => !b.IsTaken && b.Id != TerransBooster).Id;
				g.Play(race, Pass(booster));
			}
			g.Expect("Terrans decision at round 2's income", PendingDecisionType.SortIncomes, g.Player(Race.Terrans).Actions.PendingDecision?.Type);
			var atTheChoice = g.Player(Race.Terrans).State.Points - before;
			g.SkipToRound(2);
			return (atTheChoice, g.Player(Race.Terrans).State.Points - before);
		}
	}
}
