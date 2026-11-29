using System.Collections.Generic;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Actions;
using Rules.Test.Scenario;
using Xunit;
using static Rules.Test.Races.RaceSteps;
using static Rules.Test.Scenario.RuleSteps;

namespace Rules.Test.Races
{
	/// <summary>
	/// The Hadsch Hallas (RB p.6, p.16, p.20). Their faction board, as printed: 4 ore, 15 credits, 3 knowledge and 1 Q.I.C., 2
	/// power tokens in area I and 4 in area II, level 1 of Economy. 2-player games on the 2-player introductory map: the
	/// Hadsch Hallas' starting mines stand on the Oxide planets 1-18 and 4-4, the Geodens' on 1-17 and 5outlined-16; the
	/// Hadsch Hallas' planetary institute goes on 1-18.
	/// </summary>
	public class HadschHallasTests
	{
		[Fact]
		[Trait("Rule", "RACE-HADSCHHALLAS-01")]
		public void TheHadschHallasStartWithTheirFactionBoardsResources()
		{
			// RB p.6: ore, knowledge and credits on the printed starting spaces of the resource track (4, 3 and 15 on the Hadsch
			// Hallas' board), the Q.I.C. below the name (1), the power tokens printed in each area (2 in area I, 4 in area II),
			// level 1 of the research area the board shows (Economy, whose level 1 is an income, not a setup bonus)
			var g = ChosenFirst(Race.HadschHallas);

			ExpectResources(g, Race.HadschHallas, ore: 4, credits: 15, knowledge: 3, qic: 1);
			ExpectStartingPower(g, Race.HadschHallas, 2, 4, 0);
			ExpectResearchLevels(g, Race.HadschHallas, ResearchTrackType.Economy);
		}

		[Fact]
		[Trait("Rule", "RACE-HADSCHHALLAS-02")]
		public void TheHadschHallasHomePlanetTypeIsOxide()
		{
			// RB p.20: the Hadsch Hallas' planet type is Oxide; RB p.19: starting mines go on planets of the home type. 1-18 is
			// Oxide, 1-17 Volcanic
			ExpectHomePlanet(Race.HadschHallas, Race.Geodens, "1-18", "1-17");
		}

		[Fact]
		[Trait("Rule", "RACE-HADSCHHALLAS-03")]
		public void WithThePlanetaryInstituteCreditsPayForAFreeActionInsteadOfPower()
		{
			// RB p.20: with their planetary institute the Hadsch Hallas may spend credits instead of power on free actions that
			// gain resources; the rulebook's example spends 3 credits for the free action that gains 1 ore (3 power, RB p.16).
			// With no power at all, the ore is paid in credits and the power cycle is untouched
			var g = WithPlanetaryInstitute().Edit(Race.HadschHallas, state => SetPower(state, 0, 0, 0));
			var before = g.Player(Race.HadschHallas).State.Resources.Clone();

			Convert(g, Conversion.HadschHallas3CreditsToOre);

			var after = g.Player(Race.HadschHallas).State.Resources;
			g.Expect("Hadsch Hallas ore gained", 1, after.Ores - before.Ores);
			g.Expect("Hadsch Hallas credits spent", 3, before.Credits - after.Credits);
			ExpectPower(g, Race.HadschHallas, 0, 0, 0);
		}

		[Theory]
		[Trait("Rule", "RACE-HADSCHHALLAS-03")]
		[Trait("Rule", "RACE-HADSCHHALLAS-04")]
		[Trait("Rule", "RACE-HADSCHHALLAS-05")]
		[Trait("Rule", "RACE-HADSCHHALLAS-06")]
		[Trait("Status", "KnownBug")]
		[InlineData(Conversion.HadschHallas4CreditsToQic)]
		[InlineData(Conversion.HadschHallas3CreditsToOre)]
		[InlineData(Conversion.HadschHallas4CreditsToKnowledge)]
		public void WithoutThePlanetaryInstituteCreditsDoNotPayForFreeActions(Conversion conversion)
		{
			// RB p.20: paying credits instead of power is the planetary institute's ability; without it a free action that
			// gains resources costs power (RB p.16). The Hadsch Hallas have 15 credits and no institute
			var g = RuleGame.Start(Race.HadschHallas, Race.Geodens).SkipSetupWithDefaults()
				.Edit(Race.HadschHallas, state => state.Resources.Credits = 15);

			g.Refuses(Race.HadschHallas, new ConversionsAction { Conversions = new List<Conversion> { conversion } }, "planetary institute");
		}

		[Fact]
		[Trait("Rule", "RACE-HADSCHHALLAS-04")]
		public void WithThePlanetaryInstituteFourCreditsBuyOneQic()
		{
			// RB p.16: 4 power buy 1 Q.I.C.; RB p.20: the Hadsch Hallas with their planetary institute pay it in credits
			ExpectCreditsBuy(Conversion.HadschHallas4CreditsToQic, credits: 4, ore: 0, knowledge: 0, qic: 1);
		}

		[Fact]
		[Trait("Rule", "RACE-HADSCHHALLAS-04")]
		[Trait("Status", "KnownBug")]
		public void WithThePlanetaryInstituteThreeCreditsDoNotBuyAQic()
		{
			// RB p.16: a free action is paid in full; RB p.20: the Q.I.C. costs the Hadsch Hallas 4 credits, and they have 3
			var g = WithPlanetaryInstitute().Edit(Race.HadschHallas, state => state.Resources.Credits = 3);

			var qic = new ConversionsAction { Conversions = new List<Conversion> { Conversion.HadschHallas4CreditsToQic } };

			g.Refuses(Race.HadschHallas, qic, "credits below 0");
		}

		[Fact]
		[Trait("Rule", "RACE-HADSCHHALLAS-04")]
		public void WithThePlanetaryInstituteNoCreditsBuyNoQic()
		{
			// RB p.16: a free action is paid in full; with no credits the Hadsch Hallas cannot buy a Q.I.C.
			var g = WithPlanetaryInstitute().Edit(Race.HadschHallas, state => state.Resources.Credits = 0);

			g.Refuses(Race.HadschHallas, new ConversionsAction { Conversions = new List<Conversion> { Conversion.HadschHallas4CreditsToQic } }, "credits below 0");
		}

		[Fact]
		[Trait("Rule", "RACE-HADSCHHALLAS-05")]
		public void WithThePlanetaryInstituteThreeCreditsBuyOneOre()
		{
			// RB p.16: 3 power buy 1 ore; RB p.20: the Hadsch Hallas with their planetary institute pay it in credits
			ExpectCreditsBuy(Conversion.HadschHallas3CreditsToOre, credits: 3, ore: 1, knowledge: 0, qic: 0);
		}

		[Fact]
		[Trait("Rule", "RACE-HADSCHHALLAS-06")]
		public void WithThePlanetaryInstituteFourCreditsBuyOneKnowledge()
		{
			// RB p.16: 4 power buy 1 knowledge; RB p.20: the Hadsch Hallas with their planetary institute pay it in credits
			ExpectCreditsBuy(Conversion.HadschHallas4CreditsToKnowledge, credits: 4, ore: 0, knowledge: 1, qic: 0);
		}

		/// <summary>The Hadsch Hallas, first, with their planetary institute on 1-18 and 15 credits.</summary>
		private static RuleGame WithPlanetaryInstitute()
		{
			return RuleGame.Start(Race.HadschHallas, Race.Geodens).SkipSetupWithDefaults()
				.PlaceBuilding(Race.HadschHallas, "1-18", BuildingType.PlanetaryInstitute)
				.Edit(Race.HadschHallas, state => state.Resources.Credits = 15);
		}

		private static void Convert(RuleGame g, Conversion conversion)
		{
			g.Play(Race.HadschHallas, new ConversionsAction { Conversions = new List<Conversion> { conversion } });
		}

		/// <summary>The Hadsch Hallas, with their planetary institute, convert once: what they spend and gain.</summary>
		private static void ExpectCreditsBuy(Conversion conversion, int credits, int ore, int knowledge, int qic)
		{
			var g = WithPlanetaryInstitute();
			var before = g.Player(Race.HadschHallas).State.Resources.Clone();

			Convert(g, conversion);

			var after = g.Player(Race.HadschHallas).State.Resources;
			g.Expect("Hadsch Hallas credits spent", credits, before.Credits - after.Credits);
			g.Expect("Hadsch Hallas ore gained", ore, after.Ores - before.Ores);
			g.Expect("Hadsch Hallas knowledge gained", knowledge, after.Knowledge - before.Knowledge);
			g.Expect("Hadsch Hallas Q.I.C. gained", qic, after.Qic - before.Qic);
			g.Expect("Hadsch Hallas power tokens in area III", before.Power.Bowl3, after.Power.Bowl3);
		}
	}
}
