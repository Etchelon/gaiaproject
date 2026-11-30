using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Board;
using Rules.Test.Scenario;
using Xunit;
using static Rules.Test.Federations.FederationSteps;
using static Rules.Test.Scenario.RuleSteps;

namespace Rules.Test.Federations
{
	/// <summary>Form a Federation: connecting its planets, and the satellites that do it (RB p.14).</summary>
	public class SatelliteTests
	{
		[Fact]
		[Trait("Rule", "ACT-FED-08")]
		public void AdjacentPlanetsAreConnectedWithoutASatellite()
		{
			// RB p.14: planets directly adjacent are connected. The planetary institute on 3-16 (3) touches the trading station on
			// 3-18 (2); the trading station on 4-0 (2) is joined by one satellite on 3-13, which touches 3-16 but not 3-18. The
			// federation of 7 takes that one satellite only
			var g = Start()
				.PlaceBuilding(Race.Terrans, "3-16", BuildingType.PlanetaryInstitute)
				.PlaceBuilding(Race.Terrans, "3-18", BuildingType.TradingStation)
				.PlaceBuilding(Race.Terrans, "4-0", BuildingType.TradingStation);

			g.Play(Race.Terrans, Form(new[] { "3-16", "3-18", "4-0" }, new[] { "3-13" }));

			var state = g.Player(Race.Terrans).State;
			g.Expect("Terrans federation", "3-13,3-16,3-18,4-0", Members(state.Federations.Single()));
			g.Expect("Terrans satellites built", 1, state.Buildings.Satellites);
		}

		[Fact]
		[Trait("Rule", "ACT-FED-08")]
		public void APlanetNextToASatelliteOfTheFederationIsConnectedToo()
		{
			// RB p.14: a satellite connects the planets that touch it. The satellite on 3-14 touches the trading station on 3-12,
			// which is not selected: the federation of 7 takes it with the institute on 3-16 and the trading station on 3-18
			var g = WithBaseStructures(Start());

			g.Play(Race.Terrans, Form(new[] { "3-16", "3-18" }, new[] { "3-14" }));

			g.Expect("Terrans federation", "3-12,3-14,3-16,3-18", Members(g.Player(Race.Terrans).State.Federations.Single()));
		}

		[Fact]
		[Trait("Rule", "ACT-FED-09")]
		public void PlanetsApartAreRefusedWithoutSatellites()
		{
			// RB p.14: planets that are not adjacent are connected by satellites built in the action. 3-12 is a space away from
			// 3-16 and 3-18: with no satellite the federation is refused; with one on 3-14 it is formed
			var g = WithBaseStructures(Start());

			g.Refuses(Race.Terrans, Form(new[] { "3-16", "3-18", "3-12" }, new string[0]), "not connected");
			g.Play(Race.Terrans, Base());
		}

		[Fact]
		[Trait("Rule", "ACT-FED-10")]
		public void EachSatelliteDiscardsOnePowerToken()
		{
			// RB p.14: each satellite costs one power token, discarded. 3-10 is joined to 3-18 by satellites on 3-17 and 3-15; all
			// 4 Terrans tokens are in area I, so 2 leave it, and none goes anywhere else
			var g = Start()
				.PlaceBuilding(Race.Terrans, "3-16", BuildingType.PlanetaryInstitute)
				.PlaceBuilding(Race.Terrans, "3-18", BuildingType.TradingStation)
				.PlaceBuilding(Race.Terrans, "3-10", BuildingType.TradingStation)
				.Edit(Race.Terrans, state => SetPower(state, 4, 0, 0));

			g.Play(Race.Terrans, Form(new[] { "3-16", "3-18", "3-10" }, new[] { "3-17", "3-15" }));

			ExpectPower(g, Race.Terrans, 2, 0, 0);
			g.Expect("Terrans tokens in the Gaia area", 0, g.Player(Race.Terrans).State.Resources.Power.GaiaArea);
		}

		[Fact]
		[Trait("Rule", "ACT-FED-11")]
		public void ASatelliteGoesNextToAPlanetOrSatelliteOfTheFederation()
		{
			// RB p.14: a satellite goes on a space adjacent to one of the federation's planets or satellites. 4-18 touches none of
			// 3-16, 3-18, 3-12 or the satellite on 3-14
			var g = WithBaseStructures(Start());

			g.Refuses(Race.Terrans, Form(new[] { "3-16", "3-18", "3-12" }, new[] { "3-14", "4-18" }));
			g.Play(Race.Terrans, Base());
		}

		[Fact]
		[Trait("Rule", "ACT-FED-12")]
		public void ASatelliteCannotGoOnAPlanet()
		{
			// RB p.14: satellites cannot go on planets. 3-10 is joined to 3-16 by two satellites on 3-14 and the empty Ice planet
			// 3-12: refused; by two on the empty spaces 3-17 and 3-15: formed
			var g = Start()
				.PlaceBuilding(Race.Terrans, "3-16", BuildingType.PlanetaryInstitute)
				.PlaceBuilding(Race.Terrans, "3-18", BuildingType.TradingStation)
				.PlaceBuilding(Race.Terrans, "3-10", BuildingType.TradingStation);

			g.Refuses(Race.Terrans, Form(new[] { "3-16", "3-18", "3-10" }, new[] { "3-14", "3-12" }));
			g.Play(Race.Terrans, Form(new[] { "3-16", "3-18", "3-10" }, new[] { "3-17", "3-15" }));
		}

		[Fact]
		[Trait("Rule", "ACT-FED-13")]
		public void ASpaceHoldsOneSatelliteOfAPlayer()
		{
			// RB p.14: a space holds at most one satellite of each player. Two Terrans satellites on 3-14 are refused; one is formed
			var g = WithBaseStructures(Start());

			g.Refuses(Race.Terrans, Form(new[] { "3-16", "3-18", "3-12" }, new[] { "3-14", "3-14" }));
			g.Play(Race.Terrans, Base());
		}

		[Fact]
		[Trait("Rule", "ACT-FED-14")]
		public void SatellitesOfDifferentPlayersShareASpace()
		{
			// RB p.14: a space holds one satellite of each player, so players share it. A Taklons satellite stands on 3-14 (an
			// arrangement, as if from a federation of theirs); the Terrans build theirs there too
			var g = WithBaseStructures(Start()).EditGame(game =>
			{
				var taklons = game.Players.Single(p => p.RaceId == Race.Taklons);
				game.BoardState.Map.Hexes.Single(h => h.Id == "3-14").Buildings.Add(Building.Factory.Create(BuildingType.Satellite, taklons, "3-14", null));
				taklons.State.Buildings.Satellites += 1;
			});

			g.Play(Race.Terrans, Base());

			var owners = g.Hex("3-14").Buildings.Where(b => b.Type == BuildingType.Satellite).Select(b => b.PlayerId).OrderBy(id => id);
			var expected = new[] { g.Player(Race.Terrans).Id, g.Player(Race.Taklons).Id }.OrderBy(id => id);
			g.Expect("owners of the satellites on 3-14", string.Join(",", expected), string.Join(",", owners));
		}

		[Fact]
		[Trait("Rule", "ACT-FED-23")]
		public void APlayerHasTwentyThreeSatellitesToBuild()
		{
			// RB p.3: 25 satellites per player; RB p.6: one goes on each of the two final scoring tracks, leaving 23. With 23 on the
			// map already (an arrangement), a federation needing one more is refused; with 22 it is formed
			var g = WithBaseStructures(Start()).Edit(Race.Terrans, state => state.Buildings.Satellites = 23);

			g.Refuses(Race.Terrans, Base());
			g.Edit(Race.Terrans, state => state.Buildings.Satellites = 22);
			g.Play(Race.Terrans, Base());
		}

		[Fact]
		[Trait("Rule", "ACT-FED-13")]
		public void ASpaceWithASatelliteOfTheSamePlayerFromAnEarlierFederationIsRefused()
		{
			// RB p.14: a space holds at most one satellite of each player, in any federation. After the base federation (satellite
			// on 3-14) the Terrans put academies on 4-0 and 4-4: a satellite on 3-14 again is refused, and so is selecting the
			// satellite on 3-14 as if it were a planet (RB p.14: federations are made of planets)
			var g = WithBaseStructures(Start());
			g.Play(Race.Terrans, Base());
			EndTurn(g);
			g.PlaceBuilding(Race.Terrans, "4-0", BuildingType.AcademyLeft)
				.PlaceBuilding(Race.Terrans, "4-4", BuildingType.AcademyRight);

			g.Refuses(Race.Terrans, Form(new[] { "4-0", "4-4" }, new[] { "3-14" }, FederationTokenType.Ores), "already have a satellite");
			g.Refuses(Race.Terrans, Form(new[] { "4-0", "4-4", "3-14" }, new string[0], FederationTokenType.Ores), "3-14");
		}

		[Fact]
		[Trait("Rule", "ACT-FED-23")]
		public void SeveralSatellitesAreRefusedWhenFewerAreLeft()
		{
			// RB p.3, p.6: 23 satellites to build. With 22 on the map, one is left: the two satellites that join 3-10 to the
			// planetary institute and the trading station next to it (3-17, 3-15) are refused
			var g = Start()
				.PlaceBuilding(Race.Terrans, "3-16", BuildingType.PlanetaryInstitute)
				.PlaceBuilding(Race.Terrans, "3-18", BuildingType.TradingStation)
				.PlaceBuilding(Race.Terrans, "3-10", BuildingType.TradingStation)
				.Edit(Race.Terrans, state => state.Buildings.Satellites = 22);

			g.Refuses(Race.Terrans, Form(new[] { "3-16", "3-18", "3-10" }, new[] { "3-17", "3-15" }), "only 1 satellites left");
		}
	}
}
