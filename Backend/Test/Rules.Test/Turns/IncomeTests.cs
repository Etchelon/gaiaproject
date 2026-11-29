using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Decisions;
using GaiaProject.Engine.Model.Players;
using Rules.Test.Scenario;
using Xunit;

namespace Rules.Test.Turns
{
	/// <summary>
	/// Phase I, income (RB p.10, p.13, p.22-24). A 2-player game, the Terrans first, the Geodens second, each income measured
	/// as the change it makes. The Terrans' faction board as RB p.6 prints it shows a base income of 1 knowledge next to its
	/// research labs; the values printed under the other structures are covered in that picture, so the Terrans' rules here
	/// use knowledge only.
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

			ExpectPower(g, 2, 1, 7);
		}

		[Fact]
		[Trait("Rule", "INCOME-11")]
		public void ThePlayerGainsTokensBeforeChargingPowerWhenTheyChooseSo()
		{
			// RB p.10: as above, tokens first: 2 new tokens in area I (2/2/6), then the charge moves one of them to II (1/3/6)
			var g = ToSortedIncomes(bowl1: 0, bowl2: 2, bowl3: 6);

			g.Play(Race.Terrans, new SortIncomesAction { SortedIncomes = new List<int> { 1, 0 } });

			ExpectPower(g, 1, 3, 6);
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
			ExpectPower(g, 0, 2, 8);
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

		private static void ExpectPower(RuleGame g, int bowl1, int bowl2, int bowl3)
		{
			var power = g.Player(Race.Terrans).State.Resources.Power;
			g.Expect("Terrans tokens in area I", bowl1, power.Bowl1);
			g.Expect("Terrans tokens in area II", bowl2, power.Bowl2);
			g.Expect("Terrans tokens in area III", bowl3, power.Bowl3);
		}

		private static void SetPower(PlayerState state, int bowl1, int bowl2, int bowl3)
		{
			state.Resources.Power.Bowl1 = bowl1;
			state.Resources.Power.Bowl2 = bowl2;
			state.Resources.Power.Bowl3 = bowl3;
			state.Resources.Power.GaiaArea = 0;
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

		private static int Knowledge(RuleGame g) => g.Player(Race.Terrans).State.Resources.Knowledge;

		private static PassAction Pass(RoundBoosterType booster) => new() { SelectedRoundBooster = booster };
	}
}
