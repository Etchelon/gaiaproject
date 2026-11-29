using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Actions;
using Rules.Test.Scenario;
using Xunit;
using static Rules.Test.Federations.FederationSteps;
using static Rules.Test.Races.RaceSteps;
using static Rules.Test.Scenario.RuleSteps;

namespace Rules.Test.Races
{
	/// <summary>
	/// The Xenos (RB p.6, p.19, p.20). Their faction board, as printed: 4 ore, 15 credits, 3 knowledge and 1 Q.I.C., 2 power
	/// tokens in area I and 4 in area II, level 1 of Artificial Intelligence; their planetary institute's income space prints
	/// 4 power and 1 Q.I.C. 2-player games on the 2-player introductory map: the Xenos' starting mines stand on the Desert
	/// planets 1-8, 2-10 and 3-18, the Terrans' on 1-7 and 3-16, the Taklons' on 1-6 and 2-11.
	/// </summary>
	public class XenosTests
	{
		[Fact]
		[Trait("Rule", "RACE-XENOS-01")]
		public void TheXenosStartWithTheirFactionBoardsResources()
		{
			// RB p.6: ore, knowledge and credits on the printed starting spaces of the resource track (4, 3 and 15 on the Xenos'
			// board), the Q.I.C. below the name (1), the power tokens printed in each area (2 in area I, 4 in area II), and level
			// 1 of the research area the board shows, Artificial Intelligence, with its one-time bonus: 1 Q.I.C. (RB p.22). 2
			// Q.I.C. in all
			var g = ChosenFirst(Race.Xenos);

			ExpectResources(g, Race.Xenos, ore: 4, credits: 15, knowledge: 3, qic: 2);
			ExpectStartingPower(g, Race.Xenos, 2, 4, 0);
			ExpectResearchLevels(g, Race.Xenos, ResearchTrackType.ArtificialIntelligence);
		}

		[Fact]
		[Trait("Rule", "RACE-XENOS-02")]
		public void TheXenosHomePlanetTypeIsDesert()
		{
			// RB p.20: the Xenos' planet type is Desert; RB p.19: starting mines go on planets of the home type. 1-8 is Desert,
			// 1-6 Swamp
			ExpectHomePlanet(Race.Xenos, Race.Taklons, "1-8", "1-6");
		}

		[Fact]
		[Trait("Rule", "RACE-XENOS-03")]
		public void TheXenosPlaceAThirdStartingMineAfterEveryOtherStartingMine()
		{
			// RB p.19, p.20: after every other starting mine is placed (the first round in turn order, the second in reverse),
			// the Xenos place a third. The Terrans play first, so their second mine is the last of the others
			var g = RuleGame.Start(Race.Terrans, Race.Xenos);
			g.Play(Race.Terrans, Mine("1-7"));
			g.Play(Race.Xenos, Mine("1-8"));
			g.Play(Race.Xenos, Mine("2-10"));
			g.Play(Race.Terrans, Mine("3-16"));

			g.Expect("player placing after the Terrans' second mine", Race.Xenos, g.ActiveRace);
			g.Play(Race.Xenos, Mine("3-18"));

			g.Expect("Xenos mines", 3, g.Player(Race.Xenos).State.Buildings.Mines);
			g.Expect("Terrans mines", 2, g.Player(Race.Terrans).State.Buildings.Mines);
			g.Expect("next setup step", true, g.Player(g.ActiveRace).Actions.PossibleActions.Contains(ActionType.SelectStartingRoundBooster));
		}

		[Fact]
		[Trait("Rule", "RACE-XENOS-04")]
		public void WithThePlanetaryInstituteTheXenosFederateAPowerValueOfSix()
		{
			// RB p.20: with their planetary institute the Xenos form federations of power value 6 instead of 7. The institute on
			// 3-16 (3), a trading station on 3-18 (2) and a mine on 3-12 (1), with a satellite on 3-14: 6 (RB p.14)
			var g = WithStructures(BuildingType.PlanetaryInstitute);

			g.Play(Race.Xenos, Form(new[] { "3-16", "3-18", "3-12" }, new[] { "3-14" }));

			g.Expect("Xenos federation", "3-12,3-14,3-16,3-18", Members(g.Player(Race.Xenos).State.Federations.Single()));
		}

		[Fact]
		[Trait("Rule", "RACE-XENOS-04")]
		public void WithoutThePlanetaryInstituteTheXenosNeedAPowerValueOfSeven()
		{
			// RB p.14: a federation needs a power value of 7; RB p.20: 6 only once the Xenos have their planetary institute. An
			// academy (3) in its place makes the same 6
			var g = WithStructures(BuildingType.AcademyLeft);

			g.Refuses(Race.Xenos, Form(new[] { "3-16", "3-18", "3-12" }, new[] { "3-14" }), "doesn't have enough power");
		}

		[Fact]
		[Trait("Rule", "RACE-XENOS-05")]
		public void TheXenosPlanetaryInstituteGivesQicInsteadOfAPowerToken()
		{
			// RB p.20: the Xenos gain 1 Q.I.C. as income instead of the power token; their board prints 4 power and 1 Q.I.C.
			// under the planetary institute (RB p.10: the space uncovered gives its income). Round 2's income with the institute
			// on 3-16, less the same income without it: 1 Q.I.C., 4 power, no token
			var with = RuleGame.Start(Race.Xenos, Race.Taklons).SkipSetupWithDefaults()
				.PlaceBuilding(Race.Xenos, "3-16", BuildingType.PlanetaryInstitute);
			var without = RuleGame.Start(Race.Xenos, Race.Taklons).SkipSetupWithDefaults();

			var income = IncomeOfNextRound(with, Race.Xenos, RoundBoosterType.TerraformActionGainCredits)
				.Minus(IncomeOfNextRound(without, Race.Xenos, RoundBoosterType.TerraformActionGainCredits));

			with.Expect("Xenos Q.I.C. income of the institute", 1, income.Qic);
			with.Expect("Xenos power income of the institute", 4, income.PowerCharged);
			with.Expect("Xenos tokens with the institute, less without", 0, Tokens(with) - Tokens(without));
		}

		/// <summary>
		/// The Xenos, first, with a big building of the type on 3-16, a trading station on 3-18 (their third starting mine
		/// upgraded) and a mine on 3-12.
		/// </summary>
		private static RuleGame WithStructures(BuildingType onTerra)
		{
			return RuleGame.Start(Race.Xenos, Race.Taklons).SkipSetupWithDefaults()
				.PlaceBuilding(Race.Xenos, "3-16", onTerra)
				.PlaceBuilding(Race.Xenos, "3-18", BuildingType.TradingStation)
				.PlaceBuilding(Race.Xenos, "3-12", BuildingType.Mine);
		}

		private static int Tokens(RuleGame g)
		{
			var power = g.Player(Race.Xenos).State.Resources.Power;
			return power.Bowl1 + power.Bowl2 + power.Bowl3 + power.GaiaArea;
		}

		private static PlaceInitialStructureAction Mine(string hexId) => new() { TargetHexId = hexId };
	}
}
