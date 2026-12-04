using System;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Catalog;
using Rules.Test.Scenario;
using static Rules.Test.Scenario.RuleSteps;
using static Rules.Test.Scoring.ScoringSteps;
using Xunit;

namespace Rules.Test.Scoring
{
	/// <summary>
	/// The income of the round boosters (RB p.10, p.23), in the 2-player game. What a booster gives is measured against
	/// booster 4, whose income is 2 credits (RB p.23): the income of the next round when the Terrans pass taking the booster,
	/// less the income of the same game when they take booster 4 instead. Booster 4 itself is measured against booster 7,
	/// whose income is 1 knowledge.
	/// </summary>
	public class RoundBoosterIncomeTests
	{
		private static readonly IncomeGained BoosterFourIncome = new(Ore: 0, Credits: 2, Knowledge: 0, Qic: 0, PowerCharged: 0);

		[Fact]
		[Trait("Rule", "BOOST-02")]
		public void TheBoosterPickedInTheSetupGivesItsIncomeInRoundOne()
		{
			// RB p.7: the booster picked in the setup is held in round 1; RB p.10: the income of round 1 includes it. Two games
			// that differ only in the Terrans' pick, booster 1 (1 ore and 1 knowledge) or booster 4 (2 credits, RB p.23)
			var withOne = StartWithBoosters(
				RoundBoosterType.GainOreGainKnowledge, RoundBoosterType.GainCreditsGainQic,
				RoundBoosterType.TerraformActionGainCredits, RoundBoosterType.GainPowerTokensGainOre, RoundBoosterType.BoostRangeGainPower);
			var withFour = StartWithBoosters(
				RoundBoosterType.TerraformActionGainCredits, RoundBoosterType.GainCreditsGainQic,
				RoundBoosterType.GainOreGainKnowledge, RoundBoosterType.GainPowerTokensGainOre, RoundBoosterType.BoostRangeGainPower);

			var one = withOne.Player(Race.Terrans).State.Resources;
			var four = withFour.Player(Race.Terrans).State.Resources;
			withOne.Expect("round 1 ore, booster 1 less booster 4", 1, one.Ores - four.Ores);
			withOne.Expect("round 1 knowledge, booster 1 less booster 4", 1, one.Knowledge - four.Knowledge);
			withOne.Expect("round 1 credits, booster 1 less booster 4", -2, one.Credits - four.Credits);
			withOne.Expect("round 1 Q.I.C., booster 1 less booster 4", 0, one.Qic - four.Qic);
		}

		[Fact]
		[Trait("Rule", "BOOST-02")]
		[Trait("Rule", "BOOST-04")]
		public void BoosterOneGivesOneOreAndOneKnowledge()
		{
			// RB p.23: booster 1 gives 1 ore and 1 knowledge in the income phase of the round it is held
			ExpectIncome(RoundBoosterType.GainOreGainKnowledge, new IncomeGained(Ore: 1, Credits: 0, Knowledge: 1, Qic: 0, PowerCharged: 0));
		}

		[Fact]
		[Trait("Rule", "BOOST-05")]
		public void BoosterTwoGivesTwoCreditsAndOneQic()
		{
			// RB p.23
			ExpectIncome(RoundBoosterType.GainCreditsGainQic, new IncomeGained(Ore: 0, Credits: 2, Knowledge: 0, Qic: 1, PowerCharged: 0));
		}

		[Fact]
		[Trait("Rule", "BOOST-06")]
		public void BoosterThreeGivesTwoPowerTokensAndOneOre()
		{
			// RB p.23: 2 power tokens and 1 ore. The tokens are counted in areas I to III, where the measure starts with 12
			var (g, control, added) = IncomeOver(RoundBoosterType.GainPowerTokensGainOre, RoundBoosterType.TerraformActionGainCredits);

			g.Expect("income of booster 3 less booster 4",
				new IncomeGained(Ore: 1, Credits: 0, Knowledge: 0, Qic: 0, PowerCharged: 0).Minus(BoosterFourIncome), added);
			g.Expect("power tokens gained, booster 3 less booster 4", 2, Tokens(g) - Tokens(control));
		}

		[Fact]
		[Trait("Rule", "BOOST-07")]
		public void BoosterFourGivesTwoCredits()
		{
			// RB p.23: booster 4 gives 2 credits; booster 7, the measure here, 1 knowledge
			var (g, _, added) = IncomeOver(RoundBoosterType.TerraformActionGainCredits, RoundBoosterType.PassPointsPerResearchLabsGainKnowledge);

			g.Expect("income of booster 4 less booster 7",
				BoosterFourIncome.Minus(new IncomeGained(Ore: 0, Credits: 0, Knowledge: 1, Qic: 0, PowerCharged: 0)), added);
		}

		[Fact]
		[Trait("Rule", "BOOST-09")]
		public void BoosterFiveChargesTwoPower()
		{
			// RB p.23
			ExpectIncome(RoundBoosterType.BoostRangeGainPower, new IncomeGained(Ore: 0, Credits: 0, Knowledge: 0, Qic: 0, PowerCharged: 2));
		}

		[Fact]
		[Trait("Rule", "BOOST-11")]
		public void BoosterSixGivesOneOre()
		{
			// RB p.23
			ExpectIncome(RoundBoosterType.PassPointsPerMineGainOre, new IncomeGained(Ore: 1, Credits: 0, Knowledge: 0, Qic: 0, PowerCharged: 0));
		}

		[Fact]
		[Trait("Rule", "BOOST-13")]
		public void BoosterSevenGivesOneKnowledge()
		{
			// RB p.23
			ExpectIncome(RoundBoosterType.PassPointsPerResearchLabsGainKnowledge, new IncomeGained(Ore: 0, Credits: 0, Knowledge: 1, Qic: 0, PowerCharged: 0));
		}

		[Fact]
		[Trait("Rule", "BOOST-15")]
		public void BoosterEightGivesOneOre()
		{
			// RB p.23
			ExpectIncome(RoundBoosterType.PassPointsPerTradingStationsGainOre, new IncomeGained(Ore: 1, Credits: 0, Knowledge: 0, Qic: 0, PowerCharged: 0));
		}

		[Fact]
		[Trait("Rule", "BOOST-17")]
		public void BoosterNineChargesFourPower()
		{
			// RB p.23
			ExpectIncome(RoundBoosterType.PassPointsPerBigBuildingsGainPower, new IncomeGained(Ore: 0, Credits: 0, Knowledge: 0, Qic: 0, PowerCharged: 4));
		}

		[Fact]
		[Trait("Rule", "BOOST-19")]
		public void BoosterTenGivesFourCredits()
		{
			// RB p.23
			ExpectIncome(RoundBoosterType.PassPointsPerGaiaPlanetsGainCredits, new IncomeGained(Ore: 0, Credits: 4, Knowledge: 0, Qic: 0, PowerCharged: 0));
		}

		/// <summary>Fails unless the booster's income, measured against booster 4, is the income given less booster 4's 2 credits.</summary>
		private static void ExpectIncome(RoundBoosterType booster, IncomeGained income)
		{
			var (g, _, added) = IncomeOver(booster, RoundBoosterType.TerraformActionGainCredits);
			g.Expect($"income of {booster} less booster 4", income.Minus(BoosterFourIncome), added);
		}

		/// <summary>
		/// The income the Terrans gain in round 2 when they pass round 1 taking the booster, less the income of the same game
		/// when they take the measure instead (the control game). Both games have the two boosters free on the board.
		/// </summary>
		private static (RuleGame G, RuleGame Control, IncomeGained Added) IncomeOver(RoundBoosterType booster, RoundBoosterType measure)
		{
			var others = GameCatalog.InPlay<RoundBoosterType>(Expansion.None).Except(new[] { booster, measure }).Take(3).ToArray();
			RuleGame NewGame() => StartWithBoosters(others[0], others[1], booster, measure, others[2]);
			var g = NewGame();
			var control = NewGame();
			var added = IncomeOfNextRound(g, Race.Terrans, booster).Minus(IncomeOfNextRound(control, Race.Terrans, measure));
			return (g, control, added);
		}

		/// <summary>The Terrans' power tokens in areas I, II and III.</summary>
		private static int Tokens(RuleGame g)
		{
			var power = g.Player(Race.Terrans).State.Resources.Power;
			return power.Bowl1 + power.Bowl2 + power.Bowl3;
		}
	}
}
