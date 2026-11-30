using System.Collections.Generic;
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
	/// The Nevlas (RB p.6, p.21; FAQ "Using the ability of their Planetary Institute, can the Nevlas"). Their faction board,
	/// as printed: 4 ore, 15 credits, 2 knowledge and 1 Q.I.C., 2 power tokens in area I and 4 in area II, level 1 of Science. 2-player games on the 2-player
	/// introductory map: the Nevlas' starting mines stand on the Ice planets 5outlined-0 and 2-7, the Geodens' on 1-17 and
	/// 5outlined-16; the Nevlas' planetary institute goes on 5outlined-0 unless a test needs it elsewhere.
	/// </summary>
	public class NevlasTests
	{
		[Fact]
		[Trait("Rule", "RACE-NEVLAS-01")]
		public void TheNevlasStartWithTheirFactionBoardsResources()
		{
			// RB p.6: ore, knowledge and credits on the printed starting spaces of the resource track (4, 2 and 15 on the
			// Nevlas' board), the Q.I.C. below the name (1), the power tokens printed in each area (2 in area I, 4 in area II),
			// level 1 of the research area the board shows (Science, whose level 1 is an income, not a setup bonus)
			var g = ChosenFirst(Race.Nevlas);

			ExpectResources(g, Race.Nevlas, ore: 4, credits: 15, knowledge: 2, qic: 1);
			ExpectStartingPower(g, Race.Nevlas, 2, 4, 0);
			ExpectResearchLevels(g, Race.Nevlas, ResearchTrackType.Science);
		}

		[Fact]
		[Trait("Rule", "RACE-NEVLAS-02")]
		public void TheNevlasHomePlanetTypeIsIce()
		{
			// RB p.21: the Nevlas' planet type is Ice; RB p.19: starting mines go on planets of the home type. 5outlined-0 is
			// Ice, 1-17 Volcanic
			ExpectHomePlanet(Race.Nevlas, Race.Geodens, "5outlined-0", "1-17");
		}

		[Fact]
		[Trait("Rule", "RACE-NEVLAS-03")]
		public void AsAFreeActionTheNevlasMoveATokenFromAreaIIIToTheGaiaAreaForAKnowledge()
		{
			// RB p.21: as a free action the Nevlas move one power token from area III to their Gaia area and gain 1 knowledge
			var g = Start().Edit(Race.Nevlas, state => SetPower(state, 0, 0, 1));
			var knowledge = g.Player(Race.Nevlas).State.Resources.Knowledge;

			Convert(g, Conversion.NevlasPower3ToKnowledge);

			g.Expect("Nevlas knowledge gained", 1, g.Player(Race.Nevlas).State.Resources.Knowledge - knowledge);
			ExpectPower(g, Race.Nevlas, 0, 0, 0);
			g.Expect("Nevlas tokens in the Gaia area", 1, g.Player(Race.Nevlas).State.Resources.Power.GaiaArea);
		}

		[Fact]
		[Trait("Rule", "RACE-NEVLAS-04")]
		public void TheMovedTokenIsNotSpentAndComesBackInTheGaiaPhase()
		{
			// RB p.21: moving the token is not spending power, so it does not go to area I as spent power would (RB p.9), and it
			// follows the Gaia phase rules: RB p.10, in the next Gaia phase it moves to area I. With no tokens in areas I and II
			// and boosters with no power, round 2's income moves no token
			var g = Start().Edit(Race.Nevlas, state => SetPower(state, 0, 0, 2));

			Convert(g, Conversion.NevlasPower3ToKnowledge);

			ExpectPower(g, Race.Nevlas, 0, 0, 1);
			g.Play(Race.Nevlas, Pass(RoundBoosterType.TerraformActionGainCredits));
			g.Play(Race.Geodens, Pass(RoundBoosterType.GainCreditsGainQic));
			g.SkipToRound(2);
			ExpectPower(g, Race.Nevlas, 1, 0, 1);
			g.Expect("Nevlas tokens in the Gaia area in round 2", 0, g.Player(Race.Nevlas).State.Resources.Power.GaiaArea);
		}

		[Fact]
		[Trait("Rule", "RACE-NEVLAS-05")]
		public void WithThePlanetaryInstituteTwoTokensPayAFourPowerAction()
		{
			// RB p.21: with their planetary institute each token the Nevlas spend from area III counts as 2 power; RB p.15, p.23:
			// the power action of 7 credits costs 4 power. 2 tokens pay it and go to area I
			var g = WithPlanetaryInstitute().Edit(Race.Nevlas, state => SetPower(state, 0, 0, 2));
			var credits = g.Player(Race.Nevlas).State.Resources.Credits;

			g.Play(Race.Nevlas, new PowerAction { ActionId = PowerActionType.Gain7Credits });

			g.Expect("Nevlas credits gained", 7, g.Player(Race.Nevlas).State.Resources.Credits - credits);
			ExpectPower(g, Race.Nevlas, 2, 0, 0);
		}

		[Fact]
		[Trait("Rule", "RACE-NEVLAS-05")]
		public void WithThePlanetaryInstituteTwoTokensBuyAQic()
		{
			// RB p.21, p.16: 4 power buy 1 Q.I.C.; with their planetary institute the Nevlas pay them with 2 tokens
			var g = WithPlanetaryInstitute().Edit(Race.Nevlas, state => SetPower(state, 0, 0, 2));
			var qic = g.Player(Race.Nevlas).State.Resources.Qic;

			Convert(g, Conversion.Nevlas2PowerToQic);

			g.Expect("Nevlas Q.I.C. gained", 1, g.Player(Race.Nevlas).State.Resources.Qic - qic);
			ExpectPower(g, Race.Nevlas, 2, 0, 0);
		}

		[Fact]
		[Trait("Rule", "RACE-NEVLAS-05")]
		[Trait("Status", "KnownBug")]
		public void WithoutThePlanetaryInstituteTwoTokensDoNotBuyAQic()
		{
			// RB p.21: tokens count as 2 power only with the planetary institute; without it 2 tokens are 2 power, and a Q.I.C.
			// costs 4 (RB p.16)
			var g = Start().Edit(Race.Nevlas, state => SetPower(state, 0, 0, 2));

			g.Refuses(Race.Nevlas, new ConversionsAction { Conversions = new List<Conversion> { Conversion.Nevlas2PowerToQic } }, "planetary institute");
		}

		[Fact]
		[Trait("Rule", "RACE-NEVLAS-06")]
		public void WithThePlanetaryInstituteAGaiaProjectStillMovesSixTokens()
		{
			// RB p.21: for a Gaia project tokens still count as one each; RB p.12 and the FAQ errata to page 12: at level 1 of
			// Gaia Project a project moves 6 power tokens. The Nevlas, given level 1 and its Gaiaformer and a mine on 4-0 next
			// to the Transdim planet 2-17, move all 6 of their tokens from area III
			var g = WithPlanetaryInstitute()
				.PlaceBuilding(Race.Nevlas, "4-0", BuildingType.Mine)
				.Edit(Race.Nevlas, state =>
				{
					state.ResearchAdvancements.Single(a => a.Track == ResearchTrackType.Gaiaformation).Steps = 1;
					state.Gaiaformers[0].Unlocked = true;
					state.Gaiaformers[0].Available = true;
					SetPower(state, 0, 0, 6);
				});

			g.Play(Race.Nevlas, new StartGaiaProjectAction { HexId = "2-17" });

			g.Expect("Nevlas tokens in the Gaia area", 6, g.Player(Race.Nevlas).State.Resources.Power.GaiaArea);
			ExpectPower(g, Race.Nevlas, 0, 0, 0);
		}

		[Fact]
		[Trait("Rule", "RACE-NEVLAS-06")]
		public void WithThePlanetaryInstituteASatelliteStillDiscardsOneToken()
		{
			// RB p.21: for satellites tokens still count as one each; RB p.14: each satellite discards one token. The Nevlas'
			// planetary institute on 3-16 (3) and trading stations on 3-18 and 3-12 (2 + 2) need one satellite, on 3-14; of
			// their 2 tokens in area III one is left
			var g = Start()
				.PlaceBuilding(Race.Nevlas, "3-16", BuildingType.PlanetaryInstitute)
				.PlaceBuilding(Race.Nevlas, "3-18", BuildingType.TradingStation)
				.PlaceBuilding(Race.Nevlas, "3-12", BuildingType.TradingStation)
				.Edit(Race.Nevlas, state => SetPower(state, 0, 0, 2));

			g.Play(Race.Nevlas, Form(new[] { "3-16", "3-18", "3-12" }, new[] { "3-14" }));

			g.Expect("Nevlas federation", "3-12,3-14,3-16,3-18", Members(g.Player(Race.Nevlas).State.Federations.Single()));
			ExpectPower(g, Race.Nevlas, 0, 0, 1);
		}

		[Theory]
		[Trait("Rule", "RACE-NEVLAS-05")]
		[InlineData(Conversion.NevlasPowerTo2Credits, 1, 0, 2, 0)]
		[InlineData(Conversion.Nevlas2PowerToKnowledge, 2, 0, 0, 1)]
		[InlineData(Conversion.Nevlas3PowerTo2Ores, 3, 2, 0, 0)]
		public void WithThePlanetaryInstituteEachTokenSpentIsTwoPowerOfAnExchange(Conversion conversion, int tokens, int ore, int credits, int knowledge)
		{
			// RB p.21: with the planetary institute each area III token is spent as 2 power; RB p.16: 1 power a credit, 4 power a
			// knowledge, 3 power an ore. 1 token buys 2 credits, 2 tokens 1 knowledge, 3 tokens 2 ore; spent tokens go to area I
			var g = WithPlanetaryInstitute().Edit(Race.Nevlas, state => SetPower(state, 0, 0, 3));
			var before = g.Player(Race.Nevlas).State.Resources.Clone();

			Convert(g, conversion);

			var after = g.Player(Race.Nevlas).State.Resources;
			g.Expect("Nevlas ore gained", ore, after.Ores - before.Ores);
			g.Expect("Nevlas credits gained", credits, after.Credits - before.Credits);
			g.Expect("Nevlas knowledge gained", knowledge, after.Knowledge - before.Knowledge);
			ExpectPower(g, Race.Nevlas, tokens, 0, 3 - tokens);
		}

		[Fact]
		[Trait("Rule", "RACE-NEVLAS-07")]
		public void WithThePlanetaryInstituteAnOddCostPowerActionLosesTheUnusedPower()
		{
			// RB p.21 and FAQ "Using the ability of their Planetary Institute, can the Nevlas": paying an odd power cost of a
			// power action, the unspent power is lost. The power action of 2 power tokens costs 3 power (RB p.23): the Nevlas pay 2 tokens (4 power) of their 3 in area III, and
			// gain 2 tokens in area I (RB p.9, p.23)
			var g = WithPlanetaryInstitute().Edit(Race.Nevlas, state => SetPower(state, 0, 0, 3));

			g.Play(Race.Nevlas, new PowerAction { ActionId = PowerActionType.Gain2PowerTokens });

			ExpectPower(g, Race.Nevlas, 4, 0, 1);
		}

		[Fact]
		[Trait("Rule", "RACE-NEVLAS-08")]
		public void WithThePlanetaryInstituteTwoOddCostFreeActionsShareAToken()
		{
			// FAQ "Using the ability of their Planetary Institute, can the Nevlas": free actions with odd power costs can share a
			// token, as in the FAQ's example: 2 tokens (4 power) pay 1 ore (3 power, RB p.16) and 1 credit (1 power)
			var g = WithPlanetaryInstitute().Edit(Race.Nevlas, state => SetPower(state, 0, 0, 2));
			var before = g.Player(Race.Nevlas).State.Resources.Clone();

			Convert(g, Conversion.Nevlas2PowerToOreAndCredit);

			var after = g.Player(Race.Nevlas).State.Resources;
			g.Expect("Nevlas ore gained", 1, after.Ores - before.Ores);
			g.Expect("Nevlas credits gained", 1, after.Credits - before.Credits);
			ExpectPower(g, Race.Nevlas, 2, 0, 0);
		}

		private static RuleGame Start() => RuleGame.Start(Race.Nevlas, Race.Geodens).SkipSetupWithDefaults();

		private static RuleGame WithPlanetaryInstitute() => Start().PlaceBuilding(Race.Nevlas, "5outlined-0", BuildingType.PlanetaryInstitute);

		private static void Convert(RuleGame g, Conversion conversion)
		{
			g.Play(Race.Nevlas, new ConversionsAction { Conversions = new List<Conversion> { conversion } });
		}
	}
}
