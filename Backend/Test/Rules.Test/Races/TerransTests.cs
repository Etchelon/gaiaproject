using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Decisions;
using Rules.Test.Scenario;
using Xunit;
using static Rules.Test.Races.RaceSteps;
using static Rules.Test.Scenario.RuleSteps;

namespace Rules.Test.Races
{
	/// <summary>
	/// The Terrans (RB p.6, p.20; FAQ "During the Gaia phase, in what order"). Their starting state is the rulebook's example of
	/// a faction board: the Setup chapter's tests carry those rows. 2-player games on the 2-player introductory map: the
	/// Terrans' starting mines stand on 1-7 and 3-16, the Hadsch Hallas' on 1-18 and 4-4, the Itars' on 5outlined-0 and 2-7.
	/// </summary>
	public class TerransTests
	{
		[Fact]
		[Trait("Rule", "RACE-TERRANS-04")]
		public void TheTerransHomePlanetTypeIsTerra()
		{
			// RB p.20: the Terrans' planet type is Terra; RB p.19: starting mines go on planets of the home type. 1-7 is Terra,
			// 1-6 Swamp
			ExpectHomePlanet(Race.Terrans, Race.Taklons, "1-7", "1-6");
		}

		[Fact]
		[Trait("Rule", "RACE-TERRANS-05")]
		public void InTheGaiaPhaseTheTerransGaiaAreaTokensMoveToAreaII()
		{
			// RB p.20: in the Gaia phase the Terrans move the tokens of their Gaia area to area II, not area I (RB p.10). With 3
			// tokens there and none in areas I and II, no power charge of their income can move a token on the way
			var g = RuleGame.Start(Race.Terrans, Race.HadschHallas).SkipSetupWithDefaults()
				.Edit(Race.Terrans, state => SetPower(state, 0, 0, 4, gaiaArea: 3));
			g.Play(Race.Terrans, Pass(RoundBoosterType.TerraformActionGainCredits));
			g.Play(Race.HadschHallas, Pass(RoundBoosterType.GainCreditsGainQic));

			g.SkipToRound(2);

			ExpectPower(g, Race.Terrans, 0, 3, 4);
			g.Expect("Terrans tokens in the Gaia area", 0, g.Player(Race.Terrans).State.Resources.Power.GaiaArea);
		}

		[Fact]
		[Trait("Rule", "RACE-TERRANS-06")]
		public void WithThePlanetaryInstituteThePowerReturningFromTheGaiaAreaPaysForResourceFreeActions()
		{
			// RB p.20: with their planetary institute, the power the Terrans move from the Gaia area to area II pays for free
			// actions that gain resources, as if spent; the rulebook's example turns 4 power into 1 ore (3 power) and 1 credit
			// (1 power), RB p.16. 2 ore would cost 6 power, more than the 4 returning
			var g = RuleGame.Start(Race.Terrans, Race.HadschHallas).SkipSetupWithDefaults()
				.PlaceBuilding(Race.Terrans, "3-16", BuildingType.PlanetaryInstitute)
				.Edit(Race.Terrans, state => SetPower(state, 0, 0, 0, gaiaArea: 4));
			g.Play(Race.Terrans, Pass(RoundBoosterType.TerraformActionGainCredits));
			g.Play(Race.HadschHallas, Pass(RoundBoosterType.GainCreditsGainQic));

			var decision = PlayToGaiaPhaseDecision<TerransDecideIncomeDecision>(g, Race.Terrans);
			g.Expect("power returning to area II", 4, decision.Power);
			g.Refuses(Race.Terrans, new TerransDecideIncomeAction { Ores = 2 }, "not have enough power in the Gaia area");
			var before = g.Player(Race.Terrans).State.Resources.Clone();

			g.Play(Race.Terrans, new TerransDecideIncomeAction { Ores = 1, Credits = 1 });

			var after = g.Player(Race.Terrans).State.Resources;
			g.Expect("Terrans ore gained", 1, after.Ores - before.Ores);
			g.Expect("Terrans credits gained", 1, after.Credits - before.Credits);
			g.Expect("Terrans knowledge gained", 0, after.Knowledge - before.Knowledge);
			g.Expect("Terrans Q.I.C. gained", 0, after.Qic - before.Qic);
		}

		[Fact]
		[Trait("Rule", "RACE-TERRANS-07")]
		[Trait("Rule", "RACE-ITARS-06")]
		public void TheItarsUseTheirPlanetaryInstituteBeforeTheTerransConvert()
		{
			// FAQ "During the Gaia phase, in what order": before the tokens leave the Gaia areas the Itars may discard 4 of theirs
			// for a tech tile (RB p.21); the Terrans convert as the tokens leave. The Terrans play first, both have their
			// planetary institute and 4 tokens in the Gaia area
			var g = RuleGame.Start(Race.Terrans, Race.Itars).SkipSetupWithDefaults()
				.PlaceBuilding(Race.Terrans, "3-16", BuildingType.PlanetaryInstitute)
				.PlaceBuilding(Race.Itars, "5outlined-0", BuildingType.PlanetaryInstitute)
				.Edit(Race.Terrans, state => SetPower(state, 0, 0, 0, gaiaArea: 4))
				.Edit(Race.Itars, state => SetPower(state, 0, 0, 0, gaiaArea: 4));
			g.Play(Race.Terrans, Pass(RoundBoosterType.TerraformActionGainCredits));
			g.Play(Race.Itars, Pass(RoundBoosterType.GainCreditsGainQic));

			PlayToGaiaPhaseDecision<ItarsBurnPowerForTechnologyTileDecision>(g, Race.Itars);
			g.Expect("Terrans tokens in the Gaia area while the Itars decide", 4, g.Player(Race.Terrans).State.Resources.Power.GaiaArea);
			g.Expect("Terrans decision while the Itars decide", null, g.Player(Race.Terrans).Actions.PendingDecision?.Type);
			g.Play(Race.Itars, new ItarsBurnPowerForTechnologyTileAction { Accepted = false });

			g.Expect("Terrans decision after the Itars", PendingDecisionType.TerransDecideIncome, g.Player(Race.Terrans).Actions.PendingDecision?.Type);
		}

		[Theory]
		[Trait("Rule", "RACE-TERRANS-07")]
		[Trait("Rule", "RACE-ITARS-06")]
		[InlineData(false, true)]
		[InlineData(true, false)]
		[InlineData(true, true)]
		public void TheTerransConvertAfterTheItarsWhoeverPlaysFirst(bool itarsFirst, bool itarsTakeTile)
		{
			// FAQ "During the Gaia phase, in what order": the Itars decide before any token leaves a Gaia area, whether they
			// play before or after the Terrans, and the Terrans convert all 4 of their tokens once the Itars have taken their
			// tile (RB p.21) or declined. Both have their planetary institute and 4 tokens in the Gaia area
			var first = itarsFirst ? Race.Itars : Race.Terrans;
			var second = itarsFirst ? Race.Terrans : Race.Itars;
			var g = RuleGame.Start(first, second).SkipSetupWithDefaults()
				.PlaceBuilding(Race.Terrans, "3-16", BuildingType.PlanetaryInstitute)
				.PlaceBuilding(Race.Itars, "5outlined-0", BuildingType.PlanetaryInstitute)
				.Edit(Race.Terrans, state => SetPower(state, 0, 0, 0, gaiaArea: 4))
				.Edit(Race.Itars, state => SetPower(state, 0, 0, 0, gaiaArea: 4));
			g.Play(first, Pass(RoundBoosterType.TerraformActionGainCredits));
			g.Play(second, Pass(RoundBoosterType.GainCreditsGainQic));

			PlayToGaiaPhaseDecision<ItarsBurnPowerForTechnologyTileDecision>(g, Race.Itars);
			g.Expect("Terrans tokens in the Gaia area while the Itars decide", 4, g.Player(Race.Terrans).State.Resources.Power.GaiaArea);
			g.Play(Race.Itars, new ItarsBurnPowerForTechnologyTileAction { Accepted = itarsTakeTile });
			if (itarsTakeTile)
			{
				ChooseTileBelow(g, Race.Itars, ResearchTrackType.Economy);
			}

			var decision = g.Player(Race.Terrans).Actions.PendingDecision as TerransDecideIncomeDecision;
			g.Expect("Terrans power to convert after the Itars", 4, decision?.Power);
			g.Expect("Itars tokens in the Gaia area after their decision", 0, g.Player(Race.Itars).State.Resources.Power.GaiaArea);
		}

	}
}
