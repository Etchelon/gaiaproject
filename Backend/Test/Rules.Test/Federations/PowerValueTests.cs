using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Board;
using Rules.Test.Scenario;
using Xunit;
using static Rules.Test.Federations.FederationSteps;

namespace Rules.Test.Federations
{
	/// <summary>Form a Federation: the planets it is made of and their power value (RB p.14).</summary>
	public class PowerValueTests
	{
		[Fact]
		[Trait("Rule", "ACT-FED-01")]
		public void OnlyPlanetsThePlayerColonizedFormAFederation()
		{
			// RB p.14: a federation is made of planets the player colonized. The Terrans' planetary institute on 3-16 and academy
			// on 3-18 are worth 3 + 3 = 6 and need a planet worth 1 more. Neither the Taklons' mine on 3-12 (by a satellite on
			// 3-14) nor the empty planet 4-0 (by a satellite on 3-13) is one; a Terrans mine on 4-0 is. The federation formed last
			// shows what the refusals were about
			var g = Start()
				.PlaceBuilding(Race.Terrans, "3-16", BuildingType.PlanetaryInstitute)
				.PlaceBuilding(Race.Terrans, "3-18", BuildingType.AcademyLeft)
				.PlaceBuilding(Race.Taklons, "3-12", BuildingType.Mine);

			g.Refuses(Race.Terrans, Form(new[] { "3-16", "3-18", "3-12" }, new[] { "3-14" }));
			g.Refuses(Race.Terrans, Form(new[] { "3-16", "3-18", "4-0" }, new[] { "3-13" }));
			g.PlaceBuilding(Race.Terrans, "4-0", BuildingType.Mine);
			g.Play(Race.Terrans, Form(new[] { "3-16", "3-18", "4-0" }, new[] { "3-13" }));

			g.Expect("Terrans federation", "3-13,3-16,3-18,4-0", Members(g.Player(Race.Terrans).State.Federations.Single()));
		}

		[Fact]
		[Trait("Rule", "ACT-FED-01")]
		public void AHexOfTheMapWithoutAStructureOfThePlayerIsRefused()
		{
			// RB p.14: only colonized planets. A hex that is not on the map, and a Gaia planet holding only a Gaiaformer (RB p.11:
			// no mine yet), are no planets the Terrans colonized
			var g = WithBaseStructures(Start()).EditGame(game =>
			{
				var terrans = game.Players.Single(p => p.RaceId == Race.Terrans);
				game.BoardState.Map.Hexes.Single(h => h.Id == "3-6").Buildings.Add(Building.Factory.Create(BuildingType.Gaiaformer, terrans, "3-6", null));
			});

			g.Refuses(Race.Terrans, Form(new[] { "3-16", "3-18", "9-9" }, new[] { "3-14" }), "9-9");
			g.Refuses(Race.Terrans, Form(new[] { "3-16", "3-18", "3-6" }, new[] { "3-14" }), "3-6");
		}

		[Fact]
		[Trait("Rule", "ACT-FED-12")]
		public void ASatelliteOnAHexThatIsNotOnTheMapIsRefused()
		{
			// RB p.14: a satellite goes on a space of the map
			var g = WithBaseStructures(Start());

			g.Refuses(Race.Terrans, Form(new[] { "3-16", "3-18", "3-12" }, new[] { "9-9" }), "doesn't exist");
		}

		[Fact]
		[Trait("Rule", "ACT-FED-02")]
		public void NothingSelectedIsNoFederation()
		{
			// RB p.14: a federation needs a power value of 7; a move that selects no planet and no satellite, or lists none at
			// all, has 0
			var g = WithBaseStructures(Start());

			g.Refuses(Race.Terrans, Form(new string[0], new string[0]), "enough power");
			g.Refuses(Race.Terrans, new GaiaProject.Engine.Model.Actions.FormFederationAction { SelectedFederationToken = FederationTokenType.Credits }, "enough power");
			// a list holding a null entry names no hex
			g.Refuses(Race.Terrans, new GaiaProject.Engine.Model.Actions.FormFederationAction { SelectedBuildings = new List<string> { null! }, SelectedSatellites = new List<string>() }, "doesn't hold one of your buildings");
			g.Refuses(Race.Terrans, new GaiaProject.Engine.Model.Actions.FormFederationAction { SelectedBuildings = new List<string>(), SelectedSatellites = new List<string> { null! } }, "doesn't exist");
		}

		[Fact]
		[Trait("Rule", "ACT-FED-02")]
		public void AFederationNeedsAPowerValueOfAtLeastSeven()
		{
			// RB p.14: at least 7. A planetary institute on 3-16 (3), a trading station on 3-18 (2) and a mine on 3-12 (1) joined
			// by a satellite on 3-14 make 6: refused. With a trading station on 3-12 they make 7: formed
			var g = Start()
				.PlaceBuilding(Race.Terrans, "3-16", BuildingType.PlanetaryInstitute)
				.PlaceBuilding(Race.Terrans, "3-18", BuildingType.TradingStation)
				.PlaceBuilding(Race.Terrans, "3-12", BuildingType.Mine);

			g.Refuses(Race.Terrans, Base(), "enough power");
			g.PlaceBuilding(Race.Terrans, "3-12", BuildingType.TradingStation);
			g.Play(Race.Terrans, Base());

			g.Expect("Terrans federations", 1, g.Player(Race.Terrans).State.Federations.Count);
		}

		[Fact]
		[Trait("Rule", "ACT-FED-03")]
		public void AMineHasPowerValueOne()
		{
			// RB p.14: a mine is worth 1. With a planetary institute and a trading station (3 + 2) the mine makes 6: refused; with a
			// planetary institute and an academy (3 + 3) it makes 7: formed
			ExpectPowerValue(BuildingType.Mine,
				(BuildingType.PlanetaryInstitute, BuildingType.TradingStation),
				(BuildingType.PlanetaryInstitute, BuildingType.AcademyLeft));
		}

		[Fact]
		[Trait("Rule", "ACT-FED-04")]
		public void ATradingStationHasPowerValueTwo()
		{
			// RB p.14: a trading station is worth 2. With two trading stations (2 + 2) it makes 6: refused; with a planetary
			// institute and a trading station (3 + 2) it makes 7: formed
			ExpectPowerValue(BuildingType.TradingStation,
				(BuildingType.TradingStation, BuildingType.TradingStation),
				(BuildingType.PlanetaryInstitute, BuildingType.TradingStation));
		}

		[Fact]
		[Trait("Rule", "ACT-FED-05")]
		public void AResearchLabHasPowerValueTwo()
		{
			// RB p.14: a research lab is worth 2. With two trading stations (2 + 2) it makes 6: refused; with a planetary
			// institute and a trading station (3 + 2) it makes 7: formed
			ExpectPowerValue(BuildingType.ResearchLab,
				(BuildingType.TradingStation, BuildingType.TradingStation),
				(BuildingType.PlanetaryInstitute, BuildingType.TradingStation));
		}

		[Fact]
		[Trait("Rule", "ACT-FED-06")]
		public void ThePlanetaryInstituteHasPowerValueThree()
		{
			// RB p.14: the planetary institute is worth 3. With a trading station and a mine (2 + 1) it makes 6: refused; with two
			// trading stations (2 + 2) it makes 7: formed
			ExpectPowerValue(BuildingType.PlanetaryInstitute,
				(BuildingType.TradingStation, BuildingType.Mine),
				(BuildingType.TradingStation, BuildingType.TradingStation));
		}

		[Fact]
		[Trait("Rule", "ACT-FED-07")]
		public void AnAcademyHasPowerValueThree()
		{
			// RB p.14: an academy is worth 3. With a trading station and a mine (2 + 1) it makes 6: refused; with two trading
			// stations (2 + 2) it makes 7: formed
			ExpectPowerValue(BuildingType.AcademyLeft,
				(BuildingType.TradingStation, BuildingType.Mine),
				(BuildingType.TradingStation, BuildingType.TradingStation));
		}

		/// <summary>
		/// The structure on 3-12, joined by a satellite on 3-14 to the adjacent pair on 3-16 and 3-18 (RB p.14), with the pair
		/// one short of 7 is refused, and with the pair just enough is formed: so the structure's power value is the one the
		/// pairs' values (RB p.14) leave.
		/// </summary>
		private static void ExpectPowerValue(BuildingType structure, (BuildingType On316, BuildingType On318) pairOneShort, (BuildingType On316, BuildingType On318) pairEnough)
		{
			var g = Start()
				.PlaceBuilding(Race.Terrans, "3-12", structure)
				.PlaceBuilding(Race.Terrans, "3-16", pairOneShort.On316)
				.PlaceBuilding(Race.Terrans, "3-18", pairOneShort.On318);

			g.Refuses(Race.Terrans, Base(), "enough power");
			g.PlaceBuilding(Race.Terrans, "3-16", pairEnough.On316)
				.PlaceBuilding(Race.Terrans, "3-18", pairEnough.On318);
			g.Play(Race.Terrans, Base());

			g.Expect("Terrans federation", "3-12,3-14,3-16,3-18", Members(g.Player(Race.Terrans).State.Federations.Single()));
		}
	}
}
