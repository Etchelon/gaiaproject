using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Decisions;
using GaiaProject.Engine.Model.Players;
using Rules.Test.Scenario;
using static Rules.Test.Scenario.RuleSteps;
using Xunit;

namespace Rules.Test.Turns
{
	/// <summary>
	/// Phase I, income (RB p.10, p.13, p.22-24). A 2-player game, the Terrans first, the Geodens second, each income measured
	/// as the change it makes. The Terrans' faction board as RB p.6 prints it shows a base income of 1 knowledge next to its
	/// research labs; the values printed under the other structures are covered in that picture, so the Terrans' rules here
	/// use knowledge only; INCOME-05 to 07 read the structure incomes on the scan of the printed Terrans board instead
	/// (Frontend/Web/static/assets/Resources/Races/Boards_original/Terrans.webp): 3, 4, 4 and 5 credits under the trading
	/// stations, 1 knowledge under each research lab, 4 power and 1 power token under the planetary institute.
	/// </summary>
	public class IncomeTests
	{
		[Fact]
		[Trait("Rule", "INCOME-01")]
		public void IncomeArrivesAtTheStartOfEveryRoundTheFirstIncluded()
		{
			// RB p.10: income at the beginning of each round, the first included. The Terrans' knowledge comes only from the
			// base income of their faction board (RB p.6): their boosters give credits and Q.I.C. (RB p.23 boosters 2 and 4)
			var g = Start(out var beforeSetup);
			g.Expect("Terrans knowledge from round 1's income", 1, Knowledge(g) - beforeSetup.Knowledge);
			var round1 = Knowledge(g);

			PassToRound2(g, RoundBoosterType.TerraformActionGainCredits);

			g.Expect("Terrans knowledge from round 2's income", 1, Knowledge(g) - round1);
		}

		[Fact]
		[Trait("Rule", "INCOME-02")]
		public void IncomeComesFromFactionBoardBoosterTechTilesAndResearchLevels()
		{
			// RB p.10: faction board, booster, tech tiles and research levels all give income. Knowledge in round 2: 1 from the
			// faction board (RB p.6), 1 from the booster of 1 ore and 1 knowledge (RB p.23 booster 1), 1 from the tech tile of
			// 1 knowledge and 1 credit (RB p.24), 1 from level 1 of Science (RB p.22)
			var g = Start(out _)
				.Edit(Race.Terrans, state => state.Resources.Knowledge = 4)
				.GiveTechnologyTile(Race.Terrans, (int)StandardTechnologyTileType.Income1Knowledge1Coin, advanced: false);
			g.Play(Race.Terrans, new ResearchTechnologyAction { TrackId = ResearchTrackType.Science });
			g.Play(Race.Terrans, new PassTurnAction());
			g.Play(Race.Geodens, Pass(RoundBoosterType.TerraformActionGainCredits));
			var before = Knowledge(g);

			g.Play(Race.Terrans, Pass(RoundBoosterType.GainOreGainKnowledge));
			g.SkipToRound(2);

			g.Expect("Terrans knowledge from round 2's income", 4, Knowledge(g) - before);
		}

		[Fact]
		[Trait("Rule", "INCOME-03")]
		public void TheFactionBoardPaysItsPrintedBaseIncome()
		{
			// RB p.10: the faction board gives income; RB p.6: the Terrans' board prints 1 knowledge of base income. Without
			// research labs, tiles, Science levels or a knowledge booster that is all their knowledge income
			var g = Start(out var beforeSetup);

			g.Expect("Terrans knowledge income", 1, Knowledge(g) - beforeSetup.Knowledge);
		}

		[Fact]
		[Trait("Rule", "INCOME-04")]
		public void TheTwoStartingMinesUncoverOreIncome()
		{
			// RB p.10: the Hadsch Hallas' faction board with its two starting mines placed gives 3 ore, its base income and the
			// two spaces the mines uncovered; RB p.7, p.19: placing the first mines reveals those spaces. Their booster gives
			// credits and Q.I.C. (RB p.23 booster 2)
			var g = RuleGame.Start(Race.HadschHallas, Race.Geodens);
			var before = g.Player(Race.HadschHallas).State.Resources.Ores;

			g.SkipSetup(
				new Dictionary<Race, string[]> { [Race.HadschHallas] = new[] { "1-18", "4-4" }, [Race.Geodens] = new[] { "1-17", "5outlined-16" } },
				new Dictionary<Race, RoundBoosterType> { [Race.HadschHallas] = RoundBoosterType.GainCreditsGainQic, [Race.Geodens] = RoundBoosterType.GainOreGainKnowledge });

			g.Expect("Hadsch Hallas ore from round 1's income", 3, g.Player(Race.HadschHallas).State.Resources.Ores - before);
		}

		[Theory]
		[Trait("Rule", "INCOME-05")]
		[InlineData(1, 3)]
		[InlineData(2, 7)]
		[InlineData(3, 11)]
		[InlineData(4, 16)]
		public void EachTradingStationUncoversItsCreditIncome(int tradingStations, int credits)
		{
			// RB p.10, p.13: a trading station taken off the faction board uncovers the credits printed under it, from the left:
			// 3, 4, 4 and 5 on the Terrans' board. Round 2's income with the trading stations on 3-18, 3-12, 2-10 and 2-7, less
			// the same income without them; both games start the round at 0 credits, below the limit of 30 (RB p.10)
			var g = NoCredits(Start(out _));
			foreach (var hexId in new[] { "3-18", "3-12", "2-10", "2-7" }.Take(tradingStations))
			{
				g.PlaceBuilding(Race.Terrans, hexId, BuildingType.TradingStation);
			}

			var income = IncomeOfNextRound(g, Race.Terrans, RoundBoosterType.TerraformActionGainCredits)
				.Minus(IncomeOfNextRound(NoCredits(Start(out _)), Race.Terrans, RoundBoosterType.TerraformActionGainCredits));

			g.Expect("Terrans credit income of the trading stations", credits, income.Credits);
		}

		[Theory]
		[Trait("Rule", "INCOME-06")]
		[InlineData(1, 1)]
		[InlineData(2, 2)]
		[InlineData(3, 3)]
		public void EachResearchLabUncoversItsKnowledgeIncome(int researchLabs, int knowledge)
		{
			// RB p.10, p.13: a research lab taken off the faction board uncovers the knowledge printed under it, 1 under each on
			// the Terrans' board. Round 2's income with the research labs on 3-18, 3-12 and 2-10, less the same income without
			// them
			var g = Start(out _);
			foreach (var hexId in new[] { "3-18", "3-12", "2-10" }.Take(researchLabs))
			{
				g.PlaceBuilding(Race.Terrans, hexId, BuildingType.ResearchLab);
			}

			var income = IncomeOfNextRound(g, Race.Terrans, RoundBoosterType.TerraformActionGainCredits)
				.Minus(IncomeOfNextRound(Start(out _), Race.Terrans, RoundBoosterType.TerraformActionGainCredits));

			g.Expect("Terrans knowledge income of the research labs", knowledge, income.Knowledge);
		}

		[Theory]
		[Trait("Rule", "INCOME-04")]
		[InlineData(1, 0)]
		[InlineData(2, 1)]
		[InlineData(3, 2)]
		[InlineData(4, 3)]
		[InlineData(5, 4)]
		[InlineData(6, 5)]
		public void EachFurtherMineUncoversTheOrePrintedUnderIt(int mines, int ore)
		{
			// RB p.7, p.10: each mine taken off the faction board uncovers the ore printed under it. After the two starting
			// mines the Terrans' board prints nothing under the third mine and 1 ore under each of the fourth to the eighth.
			// Round 2's income with the further mines on 3-18, 3-12, 2-10, 2-7, 4-4 and 4-8, less the same income without them;
			// both games start the round at 0 ore, below the limit of 15 (RB p.10)
			var g = NoOre(Start(out _));
			foreach (var hexId in new[] { "3-18", "3-12", "2-10", "2-7", "4-4", "4-8" }.Take(mines))
			{
				g.PlaceBuilding(Race.Terrans, hexId, BuildingType.Mine);
			}

			var income = IncomeOfNextRound(g, Race.Terrans, RoundBoosterType.TerraformActionGainCredits)
				.Minus(IncomeOfNextRound(NoOre(Start(out _)), Race.Terrans, RoundBoosterType.TerraformActionGainCredits));

			g.Expect("Terrans ore income of the further mines", ore, income.Ore);
		}

		[Fact]
		[Trait("Rule", "INCOME-07")]
		public void ThePlanetaryInstituteUncoversPowerAndAPowerToken()
		{
			// RB p.10, p.20: the planetary institute taken off the faction board uncovers its income, 4 power and 1 power token on
			// the Terrans' board. Round 2's income with the institute on 3-18, less the same income without it
			var with = Start(out _).PlaceBuilding(Race.Terrans, "3-18", BuildingType.PlanetaryInstitute);
			var without = Start(out _);

			var income = IncomeOfNextRound(with, Race.Terrans, RoundBoosterType.TerraformActionGainCredits)
				.Minus(IncomeOfNextRound(without, Race.Terrans, RoundBoosterType.TerraformActionGainCredits));

			with.Expect("Terrans power income of the institute", 4, income.PowerCharged);
			with.Expect("Terrans tokens gained with the institute, less without", 1, Tokens(with) - Tokens(without));
		}

		[Fact]
		[Trait("Rule", "INCOME-08")]
		public void TheAcademyForIncomeGivesTwoKnowledgeEachRound()
		{
			// RB p.13: one academy gives an income of 2 knowledge each round. Round 2's knowledge is round 1's plus 2
			var g = Start(out var beforeSetup);
			var baseIncome = Knowledge(g) - beforeSetup.Knowledge;
			g.PlaceBuilding(Race.Terrans, "3-16", BuildingType.AcademyLeft);
			var before = Knowledge(g);

			PassToRound2(g, RoundBoosterType.TerraformActionGainCredits);

			g.Expect("Terrans knowledge from round 2's income", baseIncome + 2, Knowledge(g) - before);
		}

		[Fact]
		[Trait("Rule", "INCOME-09")]
		public void AResearchLabUpgradedToAnAcademyCoversItsIncomeSpaceAgain()
		{
			// RB p.13: the upgraded structure goes back on the faction board, so its income space is covered again; the academy
			// for income gives 2 knowledge. The tech tile taken is the terraforming one, which gives no knowledge (RB p.22,
			// p.24). Round 2's knowledge is round 1's plus the academy's 2, without the research lab's
			var g = Start(out var beforeSetup);
			var baseIncome = Knowledge(g) - beforeSetup.Knowledge;
			g.PlaceBuilding(Race.Terrans, "3-16", BuildingType.ResearchLab)
				.Edit(Race.Terrans, state =>
				{
					state.Resources.Credits = 20;
					state.Resources.Ores = 10;
				});
			g.Play(Race.Terrans, new UpgradeExistingStructureAction { TargetHexId = "3-16", TargetBuildingType = BuildingType.AcademyLeft });
			DeclineOffers(g, Race.Terrans);
			g.Play(Race.Terrans, new ChooseTechnologyTileAction { TileId = (int)StandardTechnologyTileType.ActionGain4Power });
			g.Play(Race.Terrans, new PassTurnAction());
			g.Play(Race.Geodens, Pass(RoundBoosterType.BoostRangeGainPower));
			var before = Knowledge(g);

			g.Play(Race.Terrans, Pass(RoundBoosterType.TerraformActionGainCredits));
			g.SkipToRound(2);

			g.Expect("Terrans knowledge from round 2's income", baseIncome + 2, Knowledge(g) - before);
		}

		[Fact]
		[Trait("Rule", "INCOME-10")]
		public void IncomeBeyondTheResourceLimitsIsLost()
		{
			// RB p.10: at most 15 ore, 15 knowledge and 30 credits. The Terrans start round 2 at the limits and gain ore from
			// the booster of 2 tokens and 1 ore (RB p.23 booster 3), knowledge from their faction board (RB p.6), 4 credits
			// from a tech tile (RB p.24)
			var g = Start(out _)
				.GiveTechnologyTile(Race.Terrans, (int)StandardTechnologyTileType.Income4Coins, advanced: false)
				.Edit(Race.Terrans, state =>
				{
					state.Resources.Ores = 15;
					state.Resources.Knowledge = 15;
					state.Resources.Credits = 30;
				});
			g.Play(Race.Terrans, Pass(RoundBoosterType.GainPowerTokensGainOre));
			g.Play(Race.Geodens, Pass(RoundBoosterType.TerraformActionGainCredits));

			g.SkipToRound(2);

			var resources = g.Player(Race.Terrans).State.Resources;
			g.Expect("Terrans ore", 15, resources.Ores);
			g.Expect("Terrans knowledge", 15, resources.Knowledge);
			g.Expect("Terrans credits", 30, resources.Credits);
		}

		[Fact]
		[Trait("Rule", "INCOME-11")]
		public void ThePlayerChargesPowerBeforeGainingTokensWhenTheyChooseSo()
		{
			// RB p.10: the player chooses the order of charging and gaining power. Charge 1 from the tech tile of 1 ore and 1
			// power (RB p.10, p.24), 2 tokens from the booster of 2 tokens and 1 ore (RB p.23 booster 3), areas 0/2/6.
			// Charging first: area I is empty, a token goes from II to III (0/1/7), then 2 new tokens in area I (2/1/7)
			var g = ToSortedIncomes(bowl1: 0, bowl2: 2, bowl3: 6);

			g.Play(Race.Terrans, new SortIncomesAction { SortedIncomes = new List<int> { 0, 1 } });

			ExpectPower(g, Race.Terrans, 2, 1, 7);
		}

		[Fact]
		[Trait("Rule", "INCOME-11")]
		public void ThePlayerGainsTokensBeforeChargingPowerWhenTheyChooseSo()
		{
			// RB p.10: as above, tokens first: 2 new tokens in area I (2/2/6), then the charge moves one of them to II (1/3/6)
			var g = ToSortedIncomes(bowl1: 0, bowl2: 2, bowl3: 6);

			g.Play(Race.Terrans, new SortIncomesAction { SortedIncomes = new List<int> { 1, 0 } });

			ExpectPower(g, Race.Terrans, 1, 3, 6);
		}

		[Fact]
		[Trait("Rule", "INCOME-12")]
		public void TheIncomeOfOneSourceIsTakenAllAtOnce()
		{
			// RB p.10: a source's income is taken all at once before the next source. Level 2 of Economy charges 2 power (RB
			// p.22), the booster gives 2 tokens (RB p.23 booster 3): the player orders two whole incomes, not single units.
			// Areas 0/0/8, tokens first: 2 tokens in area I (2/0/8), then both move to II (0/2/8)
			var g = Start(out _)
				.Edit(Race.Terrans, state =>
				{
					state.Resources.Knowledge = 4;
					state.ResearchAdvancements.Single(a => a.Track == ResearchTrackType.Economy).Steps = 1;
				});
			g.Play(Race.Terrans, new ResearchTechnologyAction { TrackId = ResearchTrackType.Economy });
			g.Play(Race.Terrans, new PassTurnAction());
			g.Edit(Race.Terrans, state => SetPower(state, 0, 0, 8));
			g.Play(Race.Geodens, Pass(RoundBoosterType.TerraformActionGainCredits));
			g.Play(Race.Terrans, Pass(RoundBoosterType.GainPowerTokensGainOre));
			var decision = TerransSortDecision(g);

			g.Expect("power charges to order", "2", string.Join(",", decision.PowerIncomes.Select(i => i.Power)));
			g.Expect("token gains to order", "2", string.Join(",", decision.PowerTokenIncomes.Select(i => i.PowerTokens)));
			g.Play(Race.Terrans, new SortIncomesAction { SortedIncomes = new List<int> { 1, 0 } });
			ExpectPower(g, Race.Terrans, 0, 2, 8);
		}

		/// <summary>The 2-player game in round 1's actions; the Terrans hold the booster of 2 credits and 1 Q.I.C.</summary>
		private static RuleGame Start(out PlayerResources terransBeforeSetup)
		{
			var g = RuleGame.Start(Race.Terrans, Race.Geodens);
			terransBeforeSetup = g.Player(Race.Terrans).State.Resources.Clone();
			return g.SkipSetup(
				new Dictionary<Race, string[]> { [Race.Terrans] = new[] { "1-7", "3-16" }, [Race.Geodens] = new[] { "1-17", "5outlined-16" } },
				new Dictionary<Race, RoundBoosterType> { [Race.Terrans] = RoundBoosterType.GainCreditsGainQic, [Race.Geodens] = RoundBoosterType.GainOreGainKnowledge });
		}

		/// <summary>
		/// Round 2's income of a Terrans player with the tile that charges 1 power and the booster of 2 tokens, stopped at
		/// their choice of the order.
		/// </summary>
		private static RuleGame ToSortedIncomes(int bowl1, int bowl2, int bowl3)
		{
			var g = Start(out _)
				.GiveTechnologyTile(Race.Terrans, (int)StandardTechnologyTileType.Income1Ore1Power, advanced: false)
				.Edit(Race.Terrans, state => SetPower(state, bowl1, bowl2, bowl3));
			g.Play(Race.Terrans, Pass(RoundBoosterType.GainPowerTokensGainOre));
			g.Play(Race.Geodens, Pass(RoundBoosterType.TerraformActionGainCredits));
			var decision = TerransSortDecision(g);
			g.Expect("power charges to order", "1", string.Join(",", decision.PowerIncomes.Select(i => i.Power)));
			g.Expect("token gains to order", "2", string.Join(",", decision.PowerTokenIncomes.Select(i => i.PowerTokens)));
			return g;
		}

		private static SortIncomesDecision TerransSortDecision(RuleGame g)
		{
			while (g.ActiveRace != Race.Terrans)
			{
				var other = g.ActiveRace;
				var sort = (SortIncomesDecision)g.Player(other).Actions.PendingDecision;
				g.Play(other, new SortIncomesAction { SortedIncomes = Enumerable.Range(0, sort.PowerIncomes.Count + sort.PowerTokenIncomes.Count).ToList() });
			}
			var decision = g.Player(Race.Terrans).Actions.PendingDecision;
			g.Expect("Terrans decision at round 2's income", PendingDecisionType.SortIncomes, decision?.Type);
			return (SortIncomesDecision)decision!;
		}

		private static void PassToRound2(RuleGame g, RoundBoosterType terransBooster)
		{
			g.Play(Race.Terrans, Pass(terransBooster));
			g.Play(Race.Geodens, Pass(RoundBoosterType.BoostRangeGainPower));
			g.SkipToRound(2);
		}

		private static void DeclineOffers(RuleGame g, Race actor)
		{
			while (g.ActiveRace != actor && g.Player(g.ActiveRace).Actions.PendingDecision is ChargePowerDecision)
			{
				g.Play(g.ActiveRace, new ChargePowerAction { Accepted = false });
			}
		}

		private static RuleGame NoCredits(RuleGame g) => g.Edit(Race.Terrans, state => state.Resources.Credits = 0);

		private static RuleGame NoOre(RuleGame g) => g.Edit(Race.Terrans, state => state.Resources.Ores = 0);

		private static int Knowledge(RuleGame g) => g.Player(Race.Terrans).State.Resources.Knowledge;

		private static int Tokens(RuleGame g)
		{
			var power = g.Player(Race.Terrans).State.Resources.Power;
			return power.Bowl1 + power.Bowl2 + power.Bowl3 + power.GaiaArea;
		}
	}
}
