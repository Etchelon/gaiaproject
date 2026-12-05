using System;
using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Players;
using Rules.Test.Scenario;
using static Rules.Test.Scenario.RuleSteps;
using Xunit;

namespace Rules.Test.Turns
{
	/// <summary>
	/// Phase I, the income each faction board prints (RB p.10, p.13, p.20), one Theory per family: base income, planetary
	/// institute, trading stations, research labs, mines. The values are read on the scans of the printed faction boards,
	/// Frontend/Web/static/assets/Resources/Races/Boards_original/&lt;Race&gt;.webp (BGA's pictures of them now), and for the
	/// Firaks, who had no scan there, on the redrawn Races/Boards_rework/Firaks.webp (removed since; git history keeps
	/// it). The standard board prints a base income of 1 ore (left of the mines) and 1 knowledge (left of the research
	/// labs); 1, 1, nothing, then 1 ore under each of the eight mines; 3, 4, 4 and 5 credits under the trading stations;
	/// 1 knowledge under each research lab; 4 power and 1 power token under the planetary institute. A 2-player game, the
	/// race's opponent of another colour, the starting structures of the setup on the introductory map; structures are
	/// arranged on free planets.
	/// </summary>
	public class FactionBoardIncomeTests
	{
		[Theory]
		[Trait("Rule", "INCOME-03")]
		[Trait("Rule", "RACE-HADSCHHALLAS-07")]
		[Trait("Rule", "RACE-AMBAS-06")]
		[Trait("Rule", "RACE-FIRAKS-07")]
		[Trait("Rule", "RACE-ITARS-09")]
		[Trait("Rule", "RACE-IVITS-18")]
		[Trait("Rule", "RACE-BESCODS-09")]
		// The standard base income and the two starting mines' spaces: 3 ore, 1 knowledge
		[InlineData(Race.Terrans, 3, 1, 0, 0, 0)]
		[InlineData(Race.Lantids, 3, 1, 0, 0, 0)]
		[InlineData(Race.Taklons, 3, 1, 0, 0, 0)]
		[InlineData(Race.Geodens, 3, 1, 0, 0, 0)]
		[InlineData(Race.BalTaks, 3, 1, 0, 0, 0)]
		[InlineData(Race.Gleens, 3, 1, 0, 0, 0)]
		// Three starting mines (RB p.20), the third space prints nothing
		[InlineData(Race.Xenos, 3, 1, 0, 0, 0)]
		// 3 credits of base income, and 2 credits from their starting level 1 of Economy (RB p.22)
		[InlineData(Race.HadschHallas, 3, 1, 5, 0, 0)]
		// 2 ore of base income
		[InlineData(Race.Ambas, 4, 1, 0, 0, 0)]
		// 2 knowledge of base income
		[InlineData(Race.Firaks, 3, 2, 0, 0, 0)]
		// No base knowledge
		[InlineData(Race.Bescods, 3, 0, 0, 0, 0)]
		// The standard base income, and 1 knowledge from their starting level 1 of Science (RB p.22)
		[InlineData(Race.Nevlas, 3, 2, 0, 0, 0)]
		// 1 power token of base income
		[InlineData(Race.Itars, 3, 1, 0, 0, 1)]
		// 1 Q.I.C. of base income; no starting mine, and the starting planetary institute's power token (RB p.20)
		[InlineData(Race.Ivits, 1, 1, 0, 1, 1)]
		public void EachFactionBoardPaysItsPrintedBaseIncome(Race race, int ore, int knowledge, int credits, int qic, int tokens)
		{
			// RB p.10: the faction board's base income is gained every round; RB p.7, p.10: the starting mines uncover the
			// spaces under them. The base income cannot be taken away, so round 2's whole income is measured: the base income,
			// the starting structures and the starting research level, plus the booster that only charges 2 power (RB p.23
			// booster 5), which is not checked
			var g = Start(race);

			var income = Measure(g, race, RoundBoosterType.BoostRangeGainPower);

			g.Expect($"{race} ore income", ore, income.Ore);
			g.Expect($"{race} knowledge income", knowledge, income.Knowledge);
			g.Expect($"{race} credit income", credits, income.Credits);
			g.Expect($"{race} Q.I.C. income", qic, income.Qic);
			g.Expect($"{race} power tokens gained", tokens, Tokens(g, race) - TokensBeforeIncome);
		}

		[Theory]
		[Trait("Rule", "INCOME-07")]
		[Trait("Rule", "RACE-AMBAS-07")]
		[Trait("Rule", "RACE-BESCODS-10")]
		[Trait("Rule", "RACE-LANTIDS-11")]
		[Trait("Rule", "RACE-GLEENS-11")]
		[Trait("Rule", "RACE-XENOS-05")]
		// The standard institute: 4 power and 1 power token
		[InlineData(Race.Terrans, 1, 0, 0)]
		[InlineData(Race.HadschHallas, 1, 0, 0)]
		[InlineData(Race.Taklons, 1, 0, 0)]
		[InlineData(Race.Geodens, 1, 0, 0)]
		[InlineData(Race.BalTaks, 1, 0, 0)]
		[InlineData(Race.Firaks, 1, 0, 0)]
		[InlineData(Race.Nevlas, 1, 0, 0)]
		[InlineData(Race.Itars, 1, 0, 0)]
		// 4 power and 2 power tokens
		[InlineData(Race.Ambas, 2, 0, 0)]
		[InlineData(Race.Bescods, 2, 0, 0)]
		// 4 power and no power token
		[InlineData(Race.Lantids, 0, 0, 0)]
		// 4 power and 1 ore
		[InlineData(Race.Gleens, 0, 1, 0)]
		// 4 power and 1 Q.I.C.
		[InlineData(Race.Xenos, 0, 0, 1)]
		public void ThePlanetaryInstituteUncoversItsPrintedIncome(Race race, int tokens, int ore, int qic)
		{
			// RB p.10, p.20: the planetary institute taken off the faction board uncovers its income; every board prints 4
			// power. Round 2's income with the institute on a free planet, less the same income without it. The Ivits start
			// with theirs (RB p.20): its token is in their base income's case
			var with = Start(race);
			with.PlaceBuilding(race, FreePlanets(with).First(), BuildingType.PlanetaryInstitute);
			var without = Start(race);

			var income = Measure(with, race, RoundBoosterType.TerraformActionGainCredits)
				.Minus(Measure(without, race, RoundBoosterType.TerraformActionGainCredits));

			with.Expect($"{race} power income of the institute", 4, income.PowerCharged);
			with.Expect($"{race} tokens gained with the institute, less without", tokens, Tokens(with, race) - Tokens(without, race));
			with.Expect($"{race} ore income of the institute", ore, income.Ore);
			with.Expect($"{race} Q.I.C. income of the institute", qic, income.Qic);
			with.Expect($"{race} credit income of the institute", 0, income.Credits);
			with.Expect($"{race} knowledge income of the institute", 0, income.Knowledge);
		}

		[Theory]
		[Trait("Rule", "INCOME-05")]
		[Trait("Rule", "RACE-BESCODS-03")]
		// 3 + 4 + 4 + 5 credits
		[InlineData(Race.Terrans, 16, 0)]
		[InlineData(Race.Lantids, 16, 0)]
		[InlineData(Race.Taklons, 16, 0)]
		[InlineData(Race.Ambas, 16, 0)]
		[InlineData(Race.Gleens, 16, 0)]
		[InlineData(Race.Xenos, 16, 0)]
		[InlineData(Race.Ivits, 16, 0)]
		[InlineData(Race.HadschHallas, 16, 0)]
		[InlineData(Race.Geodens, 16, 0)]
		[InlineData(Race.BalTaks, 16, 0)]
		[InlineData(Race.Firaks, 16, 0)]
		[InlineData(Race.Nevlas, 16, 0)]
		[InlineData(Race.Itars, 16, 0)]
		// 1 knowledge under each (RB p.21: the Bescods' trading stations and research labs swap their incomes)
		[InlineData(Race.Bescods, 0, 4)]
		public void AllFourTradingStationsUncoverTheirPrintedIncome(Race race, int credits, int knowledge)
		{
			// RB p.10, p.13: each trading station taken off the faction board uncovers the income printed under it. Round 2's
			// income with the four trading stations on free planets, less the same income without them
			var with = Place(Start(race), race, BuildingType.TradingStation, 4);

			var income = Measure(with, race, RoundBoosterType.TerraformActionGainCredits)
				.Minus(Measure(Start(race), race, RoundBoosterType.TerraformActionGainCredits));

			with.Expect($"{race} credit income of the trading stations", credits, income.Credits);
			with.Expect($"{race} knowledge income of the trading stations", knowledge, income.Knowledge);
			with.Expect($"{race} power income of the trading stations", 0, income.PowerCharged);
		}

		[Theory]
		[Trait("Rule", "INCOME-06")]
		[Trait("Rule", "RACE-BESCODS-03")]
		[Trait("Rule", "RACE-NEVLAS-09")]
		// 1 knowledge under each
		[InlineData(Race.Terrans, 3, 0, 0)]
		[InlineData(Race.Lantids, 3, 0, 0)]
		[InlineData(Race.Taklons, 3, 0, 0)]
		[InlineData(Race.Ambas, 3, 0, 0)]
		[InlineData(Race.Gleens, 3, 0, 0)]
		[InlineData(Race.Xenos, 3, 0, 0)]
		[InlineData(Race.Ivits, 3, 0, 0)]
		[InlineData(Race.HadschHallas, 3, 0, 0)]
		[InlineData(Race.Geodens, 3, 0, 0)]
		[InlineData(Race.BalTaks, 3, 0, 0)]
		[InlineData(Race.Firaks, 3, 0, 0)]
		[InlineData(Race.Itars, 3, 0, 0)]
		// 3 + 4 + 5 credits (RB p.21: swapped with the trading stations)
		[InlineData(Race.Bescods, 0, 12, 0)]
		// 2 power charged under each
		[InlineData(Race.Nevlas, 0, 0, 6)]
		public void AllThreeResearchLabsUncoverTheirPrintedIncome(Race race, int knowledge, int credits, int power)
		{
			// RB p.10, p.13: each research lab taken off the faction board uncovers the income printed under it. Round 2's
			// income with the three research labs on free planets, less the same income without them
			var with = Place(Start(race), race, BuildingType.ResearchLab, 3);

			var income = Measure(with, race, RoundBoosterType.TerraformActionGainCredits)
				.Minus(Measure(Start(race), race, RoundBoosterType.TerraformActionGainCredits));

			with.Expect($"{race} knowledge income of the research labs", knowledge, income.Knowledge);
			with.Expect($"{race} credit income of the research labs", credits, income.Credits);
			with.Expect($"{race} power income of the research labs", power, income.PowerCharged);
		}

		[Theory]
		[Trait("Rule", "INCOME-04")]
		// Six more mines after the two starting ones: the third space prints nothing, the fourth to the eighth 1 ore each
		[InlineData(Race.Terrans, 6, 5)]
		[InlineData(Race.Lantids, 6, 5)]
		[InlineData(Race.Taklons, 6, 5)]
		[InlineData(Race.Ambas, 6, 5)]
		[InlineData(Race.Gleens, 6, 5)]
		[InlineData(Race.HadschHallas, 6, 5)]
		[InlineData(Race.Geodens, 6, 5)]
		[InlineData(Race.BalTaks, 6, 5)]
		[InlineData(Race.Bescods, 6, 5)]
		[InlineData(Race.Nevlas, 6, 5)]
		[InlineData(Race.Itars, 6, 5)]
		[InlineData(Race.Firaks, 6, 5)]
		// Three starting mines (RB p.20): five more uncover the fourth to the eighth space
		[InlineData(Race.Xenos, 5, 5)]
		// No starting mine (RB p.20): all eight spaces, 1 + 1 + 0 + 5 x 1
		[InlineData(Race.Ivits, 8, 7)]
		public void AllEightMinesUncoverTheirPrintedOre(Race race, int mines, int ore)
		{
			// RB p.7, p.10: each mine taken off the faction board uncovers the ore printed under it. Round 2's income with the
			// race's other mines on free planets, less the same income without them
			var with = Place(Start(race), race, BuildingType.Mine, mines);

			var income = Measure(with, race, RoundBoosterType.TerraformActionGainCredits)
				.Minus(Measure(Start(race), race, RoundBoosterType.TerraformActionGainCredits));

			with.Expect($"{race} ore income of the mines", ore, income.Ore);
			with.Expect($"{race} knowledge income of the mines", 0, income.Knowledge);
			with.Expect($"{race} credit income of the mines", 0, income.Credits);
		}

		/// <summary>
		/// IncomeOfNextRound for the race, its ore, credits, knowledge and Q.I.C. first set to 0 so that no income meets the
		/// limits of RB p.10, and the Taklons' brainstone put in area III so that each power charged moves a token from area I.
		/// The Bal T'aks first move their Gaiaformer for a Q.I.C. (RB p.21), which the engine otherwise does at their pass
		/// (LATER.md). Shortcuts, the same in both games of a difference.
		/// </summary>
		private static IncomeGained Measure(RuleGame g, Race race, RoundBoosterType booster)
		{
			if (race == Race.BalTaks)
			{
				PassUntilTurnOf(g, race);
				g.Play(race, new ConversionsAction { Conversions = new List<Conversion> { Conversion.BalTaksGaiaformerToQic } });
			}
			g.Edit(race, state =>
			{
				state.Resources.Ores = 0;
				state.Resources.Credits = 0;
				state.Resources.Knowledge = 0;
				state.Resources.Qic = 0;
				if (state.Resources.Power.Brainstone is { } brainstone && brainstone != PowerPools.BrainstoneLocation.Removed)
				{
					state.Resources.Power.Brainstone = PowerPools.BrainstoneLocation.Bowl3;
				}
			});
			return IncomeOfNextRound(g, race, booster);
		}

		/// <summary>IncomeOfNextRound puts 12 power tokens in area I and no token in the Gaia area before the round ends.</summary>
		private const int TokensBeforeIncome = 12;

		/// <summary>The race against an opponent of another colour, in round 1's actions after the setup's defaults.</summary>
		private static RuleGame Start(Race race)
		{
			var opponent = FactionBoards.HomePlanet(race) == PlanetType.Swamp ? Race.Terrans : Race.Taklons;
			return RuleGame.Start(race, opponent).SkipSetupWithDefaults();
		}

		/// <summary>Structures of the type on the first free planets. A shortcut: no rule runs.</summary>
		private static RuleGame Place(RuleGame g, Race race, BuildingType type, int count)
		{
			foreach (var hexId in FreePlanets(g).Take(count).ToList())
			{
				g.PlaceBuilding(race, hexId, type);
			}
			return g;
		}

		/// <summary>The planets of the seven home types with no structure, by id.</summary>
		private static IEnumerable<string> FreePlanets(RuleGame g)
		{
			return g.Game.BoardState.Map.Hexes
				.Where(h => h.Buildings.Count == 0 && h.PlanetType is { } t && t != PlanetType.Gaia && t != PlanetType.Transdim && t != PlanetType.LostPlanet)
				.Select(h => h.Id)
				.OrderBy(id => id, StringComparer.Ordinal);
		}

		private static int Tokens(RuleGame g, Race race)
		{
			var power = g.Player(race).State.Resources.Power;
			return power.Bowl1 + power.Bowl2 + power.Bowl3 + power.GaiaArea;
		}
	}
}
