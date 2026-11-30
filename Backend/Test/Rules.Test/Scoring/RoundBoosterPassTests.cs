using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Actions;
using Rules.Test.Scenario;
using static Rules.Test.Scenario.RuleSteps;
using static Rules.Test.Scoring.ScoringSteps;
using Xunit;

namespace Rules.Test.Scoring
{
	/// <summary>
	/// The VP of boosters 6 to 10 when the player returns them by passing (RB p.16, p.23), in the 2-player game, the Terrans
	/// holding the booster from the setup and passing first in round 1. Their starting mines stand on 1-7 and 3-16.
	/// </summary>
	public class RoundBoosterPassTests
	{
		[Fact]
		[Trait("Rule", "BOOST-01")]
		public void ABoosterScoresOnlyWhenTheBoosterHeldIsReturned()
		{
			// RB p.23: a booster has effect only while held; RB p.16: its VP come when it is returned by passing. The Terrans,
			// with 2 mines, pass round 1 returning booster 4 (no VP) and taking booster 6 (1 VP per mine): nothing. Passing
			// round 2, they return booster 6: 2 VP
			var g = StartWithBoosters(
				RoundBoosterType.TerraformActionGainCredits, RoundBoosterType.GainOreGainKnowledge,
				RoundBoosterType.PassPointsPerMineGainOre, RoundBoosterType.GainCreditsGainQic, RoundBoosterType.GainPowerTokensGainOre);
			var points = g.Player(Race.Terrans).State.Points;
			g.Play(Race.Terrans, Pass(RoundBoosterType.PassPointsPerMineGainOre));
			g.Expect("Terrans VP gained passing round 1", 0, g.Player(Race.Terrans).State.Points - points);

			g.SkipToRound(2);
			PassUntilTurnOf(g, Race.Terrans);
			points = g.Player(Race.Terrans).State.Points;
			g.Play(Race.Terrans, Pass(FreeBooster(g)));

			g.Expect("Terrans VP gained passing round 2", 2, g.Player(Race.Terrans).State.Points - points);
		}

		[Fact]
		[Trait("Rule", "BOOST-12")]
		public void BoosterSixScoresOneVpPerMineTheLostPlanetIncluded()
		{
			// RB p.23: 1 VP per mine on the board, the Lost Planet's included. The Terrans' 2 starting mines, a third on 4-15
			// and the Lost Planet on 3-17 (RB p.22): 4 VP
			var g = WithBooster(RoundBoosterType.PassPointsPerMineGainOre).PlaceBuilding(Race.Terrans, "4-15", BuildingType.Mine);
			TerransTakeTheLostPlanet(g, "3-17");

			g.Expect("Terrans VP gained passing", 4, PassingVp(g));
		}

		[Fact]
		[Trait("Rule", "BOOST-14")]
		public void BoosterSevenScoresThreeVpPerResearchLab()
		{
			// RB p.23: 3 VP per research lab. The Terrans' labs on 1-7 and 3-16 count, their trading station on 4-15 does not:
			// 6 VP
			var g = WithBooster(RoundBoosterType.PassPointsPerResearchLabsGainKnowledge)
				.PlaceBuilding(Race.Terrans, "1-7", BuildingType.ResearchLab)
				.PlaceBuilding(Race.Terrans, "3-16", BuildingType.ResearchLab)
				.PlaceBuilding(Race.Terrans, "4-15", BuildingType.TradingStation);

			g.Expect("Terrans VP gained passing", 6, PassingVp(g));
		}

		[Fact]
		[Trait("Rule", "BOOST-16")]
		public void BoosterEightScoresTwoVpPerTradingStation()
		{
			// RB p.23: 2 VP per trading station. The Terrans' stations on 1-7 and 3-16 count, their research lab on 4-15 does
			// not: 4 VP
			var g = WithBooster(RoundBoosterType.PassPointsPerTradingStationsGainOre)
				.PlaceBuilding(Race.Terrans, "1-7", BuildingType.TradingStation)
				.PlaceBuilding(Race.Terrans, "3-16", BuildingType.TradingStation)
				.PlaceBuilding(Race.Terrans, "4-15", BuildingType.ResearchLab);

			g.Expect("Terrans VP gained passing", 4, PassingVp(g));
		}

		[Fact]
		[Trait("Rule", "BOOST-18")]
		public void BoosterNineScoresFourVpPerPlanetaryInstituteAndAcademy()
		{
			// RB p.23: 4 VP per planetary institute and academy. The Terrans' institute on 1-7 and academy on 3-16 count, their
			// trading station on 4-15 does not: 8 VP
			var g = WithBooster(RoundBoosterType.PassPointsPerBigBuildingsGainPower)
				.PlaceBuilding(Race.Terrans, "1-7", BuildingType.PlanetaryInstitute)
				.PlaceBuilding(Race.Terrans, "3-16", BuildingType.AcademyLeft)
				.PlaceBuilding(Race.Terrans, "4-15", BuildingType.TradingStation);

			g.Expect("Terrans VP gained passing", 8, PassingVp(g));
		}

		[Fact]
		[Trait("Rule", "BOOST-18")]
		public void BoosterNineScoresBothAcademies()
		{
			// RB p.23: 4 VP per planetary institute and academy. The Terrans' institute on 1-7 and academies on 3-16 and 4-15:
			// 12 VP
			var g = WithBooster(RoundBoosterType.PassPointsPerBigBuildingsGainPower)
				.PlaceBuilding(Race.Terrans, "1-7", BuildingType.PlanetaryInstitute)
				.PlaceBuilding(Race.Terrans, "3-16", BuildingType.AcademyLeft)
				.PlaceBuilding(Race.Terrans, "4-15", BuildingType.AcademyRight);

			g.Expect("Terrans VP gained passing", 12, PassingVp(g));
		}

		[Fact]
		[Trait("Rule", "BOOST-18")]
		public void BoosterNineScoresAnAcademyWithoutAPlanetaryInstitute()
		{
			// RB p.23: 4 VP per planetary institute and academy. The Terrans' only big building is the Q.I.C. academy on 3-16: 4 VP
			var g = WithBooster(RoundBoosterType.PassPointsPerBigBuildingsGainPower)
				.PlaceBuilding(Race.Terrans, "3-16", BuildingType.AcademyRight);

			g.Expect("Terrans VP gained passing", 4, PassingVp(g));
		}

		[Fact]
		[Trait("Rule", "BOOST-20")]
		public void BoosterTenScoresOneVpPerGaiaPlanetButNotForAGaiaformer()
		{
			// RB p.23: 1 VP per Gaia planet colonized, none for a Gaiaformer on a Transdim planet. The Terrans' mine on the Gaia
			// planet 3-6 counts; the Gaia project they start on the Transdim planet 1-10, next to 1-7, with their Gaiaformer
			// (level 1 of the Gaia Project area, RB p.6) and 6 power tokens (FAQ errata to RB p.12) does not: 1 VP
			var g = WithBooster(RoundBoosterType.PassPointsPerGaiaPlanetsGainCredits)
				.PlaceBuilding(Race.Terrans, "3-6", BuildingType.Mine)
				.Edit(Race.Terrans, state => SetPower(state, 6, 0, 0));
			g.Play(Race.Terrans, new StartGaiaProjectAction { HexId = "1-10" });
			g.Play(Race.Terrans, new PassTurnAction());
			PassUntilTurnOf(g, Race.Terrans);

			g.Expect("Terrans VP gained passing", 1, PassingVp(g));
		}

		/// <summary>The 2-player game, the Terrans holding the booster from the setup.</summary>
		private static RuleGame WithBooster(RoundBoosterType booster)
		{
			return StartWithBoosters(
				booster, RoundBoosterType.GainOreGainKnowledge,
				RoundBoosterType.GainCreditsGainQic, RoundBoosterType.GainPowerTokensGainOre, RoundBoosterType.TerraformActionGainCredits);
		}

		/// <summary>The VP the Terrans gain passing now, taking a free booster.</summary>
		private static int PassingVp(RuleGame g)
		{
			var points = g.Player(Race.Terrans).State.Points;
			g.Play(Race.Terrans, Pass(FreeBooster(g)));
			return g.Player(Race.Terrans).State.Points - points;
		}
	}
}
