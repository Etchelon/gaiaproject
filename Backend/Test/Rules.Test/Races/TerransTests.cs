using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Decisions;
using Rules.Test.Scenario;
using Xunit;
using static Rules.Test.Races.RaceSteps;
using static Rules.Test.Scenario.RuleSteps;

namespace Rules.Test.Races
{
	/// <summary>
	/// The Terrans (RB p.6, p.20; FAQ "Terrans and Itars in the Gaia phase"). Their starting state is the rulebook's example of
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
		[Trait("Status", "KnownBug")]
		public void TheItarsUseTheirPlanetaryInstituteBeforeTheTerransConvert()
		{
			// FAQ "Terrans and Itars in the Gaia phase": before the tokens leave the Gaia areas the Itars may discard 4 of theirs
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

		/// <summary>
		/// Answers the income decisions of the next round, each income in the order listed, until the race has a decision of
		/// the type; fails if another player's decision of the Gaia phase comes first.
		/// </summary>
		private static T PlayToGaiaPhaseDecision<T>(RuleGame g, Race race) where T : PendingDecision
		{
			for (var answered = 0; answered < 10 && g.Player(race).Actions.PendingDecision is not T; answered++)
			{
				var active = g.ActiveRace;
				var pending = g.Player(active).Actions.PendingDecision;
				g.Expect($"{active} decision before {race} has {typeof(T).Name}", PendingDecisionType.SortIncomes, pending?.Type);
				var sort = (SortIncomesDecision)pending!;
				g.Play(active, new SortIncomesAction { SortedIncomes = Enumerable.Range(0, sort.PowerIncomes.Count + sort.PowerTokenIncomes.Count).ToList() });
			}
			var decision = g.Player(race).Actions.PendingDecision;
			g.Expect($"{race} decision", typeof(T).Name, decision?.GetType().Name);
			return (T)decision!;
		}
	}
}
