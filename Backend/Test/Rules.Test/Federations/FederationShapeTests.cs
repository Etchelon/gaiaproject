using System.Linq;
using GaiaProject.Engine.Enums;
using Rules.Test.Scenario;
using Xunit;
using static Rules.Test.Federations.FederationSteps;

namespace Rules.Test.Federations
{
	/// <summary>Form a Federation: which planets and satellites one federation may take (RB p.14).</summary>
	public class FederationShapeTests
	{
		[Fact]
		[Trait("Rule", "ACT-FED-15")]
		public void AllPlanetsAreConnectedInTheAction()
		{
			// RB p.14: all the planets are connected within the action that forms the federation. A satellite on 3-17 leaves 3-10
			// a space short of 3-18: refused; with one on 3-15 too: formed
			var g = WithFarStructures();

			g.Refuses(Race.Terrans, Form(new[] { "3-16", "3-18", "3-10" }, new[] { "3-17" }), "not connected");
			g.Play(Race.Terrans, Form(new[] { "3-16", "3-18", "3-10" }, new[] { "3-17", "3-15" }));
		}

		[Fact]
		[Trait("Rule", "ACT-FED-16")]
		public void AFederationUsesAsFewSatellitesAsPossible()
		{
			// RB p.14: the planets are connected with as few satellites as possible. 3-10 is joined by three satellites on 3-14,
			// 3-9 and 3-7: refused; by two on 3-17 and 3-15: formed
			var g = WithFarStructures();

			g.Refuses(Race.Terrans, Form(new[] { "3-16", "3-18", "3-10" }, new[] { "3-14", "3-9", "3-7" }), "fewer satellites");
			g.Play(Race.Terrans, Form(new[] { "3-16", "3-18", "3-10" }, new[] { "3-17", "3-15" }));
		}

		[Fact]
		[Trait("Rule", "ACT-FED-17")]
		public void AFederationValidWithOnePlanetAndOneSatelliteFewerIsRefused()
		{
			// RB p.14 (and its example of a federation not allowed): the planetary institute on 3-16 (3), the trading station on
			// 3-18 (2) and the one on 4-0 (2) by a satellite on 3-13 make 7 already; adding the trading station on 3-12 by a
			// satellite on 3-14 (9) is refused. The 7 is formed
			var g = WithBaseStructures(Start()).PlaceBuilding(Race.Terrans, "4-0", BuildingType.TradingStation);

			g.Refuses(Race.Terrans, Form(new[] { "3-16", "3-18", "4-0", "3-12" }, new[] { "3-13", "3-14" }), "fewer buildings");
			g.Play(Race.Terrans, Form(new[] { "3-16", "3-18", "4-0" }, new[] { "3-13" }));
		}

		[Fact]
		[Trait("Rule", "ACT-FED-18")]
		public void ThePlayerChoosesThePlanetsFartherOnesToo()
		{
			// RB p.14: the player chooses the planets, also farther ones, as long as the federation is valid. A trading station on
			// 4-0 is one satellite (3-13) from 3-16; one on 3-10 is two (3-17, 3-15) from 3-18. The Terrans take 3-10 and leave 4-0
			var g = WithFarStructures().PlaceBuilding(Race.Terrans, "4-0", BuildingType.TradingStation);

			g.Play(Race.Terrans, Form(new[] { "3-16", "3-18", "3-10" }, new[] { "3-17", "3-15" }));

			g.Expect("Terrans federation", "3-10,3-15,3-16,3-17,3-18", Members(g.Player(Race.Terrans).State.Federations.Single()));
		}

		[Fact]
		[Trait("Rule", "ACT-FED-19")]
		public void APlanetBelongsToOneFederationOnly()
		{
			// RB p.14: a planet is part of one federation only. After the federation of 3-16, 3-18 and 3-12, the planetary
			// institute on 3-16 (3) cannot join the academies on 4-0 and 4-4 (3 + 3) by a satellite on 3-13. Those academies with
			// the research lab on 4-12 (2), by a satellite on 4-7, form a second federation
			var g = WithBaseStructures(Start())
				.PlaceBuilding(Race.Terrans, "4-0", BuildingType.AcademyLeft)
				.PlaceBuilding(Race.Terrans, "4-4", BuildingType.AcademyRight)
				.PlaceBuilding(Race.Terrans, "4-12", BuildingType.ResearchLab);
			g.Play(Race.Terrans, Base());
			EndTurn(g);

			g.Refuses(Race.Terrans, Form(new[] { "3-16", "4-0", "4-4" }, new[] { "3-13" }, FederationTokenType.Ores), "another federation");
			g.Play(Race.Terrans, Form(new[] { "4-0", "4-4", "4-12" }, new[] { "4-7" }, FederationTokenType.Ores));

			g.Expect("Terrans federations", 2, g.Player(Race.Terrans).State.Federations.Count);
		}

		[Fact]
		[Trait("Rule", "ACT-FED-17")]
		public void ASmallerFederationBesideAGroupLeftOutMakesTheLargerOneNeedless()
		{
			// RB p.14: a federation still valid with a planet and a satellite fewer is refused. The Terrans' trading station
			// on 2-10 with the mine on 2-7 (3), the institute on 3-6 (3) and the mine on 2-17 (1) make 7 with satellites on 2-12
			// and 3-8 (3-8 touches 2-10 and 3-6 only). The selection also takes the trading stations on 3-0 and 1-18, joined
			// by a satellite on 3-1: 3 satellites for the same 7 and more, refused
			var g = Start()
				.PlaceBuilding(Race.Terrans, "3-6", BuildingType.PlanetaryInstitute)
				.PlaceBuilding(Race.Terrans, "1-18", BuildingType.TradingStation)
				.PlaceBuilding(Race.Terrans, "2-7", BuildingType.Mine)
				.PlaceBuilding(Race.Terrans, "3-0", BuildingType.TradingStation)
				.PlaceBuilding(Race.Terrans, "2-17", BuildingType.Mine)
				.PlaceBuilding(Race.Terrans, "2-10", BuildingType.TradingStation);

			g.Refuses(Race.Terrans, Form(new[] { "2-10", "3-0" }, new[] { "3-1", "2-12", "3-8" }), "fewer buildings");
			g.Play(Race.Terrans, Form(new[] { "2-10", "3-6", "2-17" }, new[] { "2-12", "3-8" }));

			g.Expect("Terrans federation", "2-10,2-12,2-17,2-7,3-6,3-8", Members(g.Player(Race.Terrans).State.Federations.Single()));
		}

		[Fact]
		[Trait("Rule", "ACT-FED-17")]
		public void ASmallerFederationMayNotUseASpaceNextToAPlanetOutsideIt()
		{
			// RB p.14: a planet next to a satellite joins the federation (ACT-FED-08), so a federation cannot be formed with a
			// satellite next to a planet it leaves out. The trading station on 2-10 and the institute on 2-7 (5) with the academy
			// on 3-6 (3) make 8 by one satellite: 3-8 (touching both) or 3-3, which also touches the trading station on 1-18.
			// The selection adds the mine on 3-16, joined by a satellite on 3-11: 2 satellites where 8 needs 1 with 3-8: refused
			var g = Start()
				.PlaceBuilding(Race.Terrans, "2-10", BuildingType.TradingStation)
				.PlaceBuilding(Race.Terrans, "2-7", BuildingType.PlanetaryInstitute)
				.PlaceBuilding(Race.Terrans, "3-6", BuildingType.AcademyLeft)
				.PlaceBuilding(Race.Terrans, "1-18", BuildingType.TradingStation);

			g.Refuses(Race.Terrans, Form(new[] { "2-10", "3-6", "3-16" }, new[] { "3-8", "3-11" }), "fewer buildings");
			g.Play(Race.Terrans, Form(new[] { "2-10", "3-6" }, new[] { "3-8" }));

			g.Expect("Terrans federation", "2-10,2-7,3-6,3-8", Members(g.Player(Race.Terrans).State.Federations.Single()));
		}

		[Fact]
		[Trait("Rule", "ACT-FED-20")]
		public void ANewFederationCannotTouchAnotherOwnFederation()
		{
			// RB p.14: no planet or satellite of a new federation may be adjacent to one of another own federation. The Terrans
			// form the base federation (3-16, 3-18, 3-12, satellite on 3-14), then put academies on 4-0 and 4-4 (3 + 3) and a
			// research lab on the Gaia planet 3-6 (2). Satellites on 3-13 and 3-11 would connect them but touch 3-16 and the
			// satellite on 3-14: refused. Satellites on 2-15 and 3-8 connect them and touch nothing of the first: formed
			var g = WithBaseStructures(Start());
			g.Play(Race.Terrans, Base());
			EndTurn(g);
			g.PlaceBuilding(Race.Terrans, "4-0", BuildingType.AcademyLeft)
				.PlaceBuilding(Race.Terrans, "4-4", BuildingType.AcademyRight)
				.PlaceBuilding(Race.Terrans, "3-6", BuildingType.ResearchLab);

			g.Refuses(Race.Terrans, Form(new[] { "4-0", "4-4", "3-6" }, new[] { "3-13", "3-11" }, FederationTokenType.Ores));
			// A trading station on 3-10 touches the trading station on 3-12 of the first federation: it cannot start another
			g.PlaceBuilding(Race.Terrans, "3-10", BuildingType.TradingStation);
			g.Refuses(Race.Terrans, Form(new[] { "3-10" }, new string[0], FederationTokenType.Ores), "next to one of your federations");
			g.Play(Race.Terrans, Form(new[] { "4-0", "4-4", "3-6" }, new[] { "2-15", "3-8" }, FederationTokenType.Ores));

			g.Expect("Terrans federations", 2, g.Player(Race.Terrans).State.Federations.Count);
		}

		/// <summary>The Terrans' planetary institute on 3-16 (3) next to a trading station on 3-18 (2), and a trading station on 3-10 (2).</summary>
		private static RuleGame WithFarStructures()
		{
			return Start()
				.PlaceBuilding(Race.Terrans, "3-16", BuildingType.PlanetaryInstitute)
				.PlaceBuilding(Race.Terrans, "3-18", BuildingType.TradingStation)
				.PlaceBuilding(Race.Terrans, "3-10", BuildingType.TradingStation);
		}
	}
}
