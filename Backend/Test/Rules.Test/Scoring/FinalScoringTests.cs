using System;
using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Actions;
using Rules.Test.Federations;
using Rules.Test.Scenario;
using static Rules.Test.Scenario.RuleSteps;
using static Rules.Test.Scoring.ScoringSteps;
using Xunit;

namespace Rules.Test.Scoring
{
	/// <summary>
	/// The final scoring tiles (RB p.7, p.18), mostly in the 4-player game, where no neutral player ranks (RB p.7). Each test
	/// plays to round 6, arranges the counts, empties every player's resources (so that the resource scoring gives nothing) and
	/// lets every player pass, which ends the game. The second tile on the board is one where every player has 0, so that the
	/// four players tie on it and split 18 + 12 + 6 + 0 = 36: 9 VP each. A Lost Planet comes from the Terrans' Navigation
	/// level 5, which adds 12 VP at the end (RB p.18).
	/// </summary>
	public class FinalScoringTests
	{
		[Fact]
		[Trait("Rule", "SCORE-FINAL-01")]
		public void TheRanksOfAFinalTileScoreEighteenTwelveSixAndZero()
		{
			// RB p.18: 18, 12, 6 and 0 VP from the highest-ranked down. Structures on the board, 2 each to start: Terrans 5,
			// Hadsch Hallas 4, Ambas 3, Geodens 2
			var g = LastRound(FinalScoringTileType.BuildingsOnTheMap, FinalScoringTileType.GaiaPlanets)
				.PlaceBuilding(Race.Terrans, "4-15", BuildingType.Mine)
				.PlaceBuilding(Race.Terrans, "8-0", BuildingType.Mine)
				.PlaceBuilding(Race.Terrans, "6-7", BuildingType.Mine)
				.PlaceBuilding(Race.HadschHallas, "5-10", BuildingType.Mine)
				.PlaceBuilding(Race.HadschHallas, "7-4", BuildingType.Mine)
				.PlaceBuilding(Race.Ambas, "4-12", BuildingType.Mine);
			ExpectNoResearchScoring(g, FourPlayers);

			var vp = PlayGameEnd(EmptyResources(g));

			ExpectGameEndVp(g, vp, (Race.Terrans, 18 + 9), (Race.HadschHallas, 12 + 9), (Race.Ambas, 6 + 9), (Race.Geodens, 0 + 9));
		}

		[Fact]
		[Trait("Rule", "SCORE-FINAL-02")]
		public void TiedPlayersSplitTheVpOfTheRanksTheyShare()
		{
			// RB p.18: tied players add the VP of the ranks they share and split them evenly. Structures: Terrans 4, Hadsch
			// Hallas 4, Ambas 3, Geodens 2: (18 + 12) / 2 = 15 each, then 6 and 0
			var g = LastRound(FinalScoringTileType.BuildingsOnTheMap, FinalScoringTileType.GaiaPlanets)
				.PlaceBuilding(Race.Terrans, "4-15", BuildingType.Mine)
				.PlaceBuilding(Race.Terrans, "8-0", BuildingType.Mine)
				.PlaceBuilding(Race.HadschHallas, "5-10", BuildingType.Mine)
				.PlaceBuilding(Race.HadschHallas, "7-4", BuildingType.Mine)
				.PlaceBuilding(Race.Ambas, "4-12", BuildingType.Mine);
			ExpectNoResearchScoring(g, FourPlayers);

			var vp = PlayGameEnd(EmptyResources(g));

			ExpectGameEndVp(g, vp, (Race.Terrans, 15 + 9), (Race.HadschHallas, 15 + 9), (Race.Ambas, 6 + 9), (Race.Geodens, 0 + 9));
		}

		[Fact]
		[Trait("Rule", "SCORE-FINAL-03")]
		[Trait("Rule", "SCORE-FINAL-02")]
		public void InATwoPlayerGameTheNeutralPlayerRanksAtEightOnTheSatelliteTile()
		{
			// RB p.7: with 2 players a neutral player ranks on each final tile at the value printed on it, 8 for the satellites
			// tile. Three games of Terrans and Hadsch Hallas (0 satellites) that differ only in the Terrans' satellites, so
			// that the other tile's VP are the same in all three. 9 satellites: Terrans 18, neutral 12, Hadsch Hallas 6.
			// 7: neutral 18, Terrans 12, Hadsch Hallas 6. 8, tied with the neutral (RB p.18): Terrans (18 + 12) / 2 = 15,
			// Hadsch Hallas 6
			var (nine, vpNine) = TwoPlayerEndWithTerransSatellites(9);
			var (_, vpSeven) = TwoPlayerEndWithTerransSatellites(7);
			var (_, vpEight) = TwoPlayerEndWithTerransSatellites(8);

			nine.Expect("Terrans VP of the end, 7 satellites less 9", 12 - 18, vpSeven[Race.Terrans] - vpNine[Race.Terrans]);
			nine.Expect("Terrans VP of the end, 8 satellites less 9", 15 - 18, vpEight[Race.Terrans] - vpNine[Race.Terrans]);
			nine.Expect("Hadsch Hallas VP of the end, Terrans with 7 satellites less 9", 0, vpSeven[Race.HadschHallas] - vpNine[Race.HadschHallas]);
			nine.Expect("Hadsch Hallas VP of the end, Terrans with 8 satellites less 9", 0, vpEight[Race.HadschHallas] - vpNine[Race.HadschHallas]);
		}

		[Theory]
		[Trait("Rule", "SCORE-FINAL-03")]
		[InlineData(FinalScoringTileType.KnownPlanetTypes, 5)]
		[InlineData(FinalScoringTileType.Sectors, 6)]
		public void InATwoPlayerGameTheNeutralPlayerRanksAtThePrintedValue(FinalScoringTileType tile, int printed)
		{
			// RB p.7: with 2 players a neutral player ranks on each final tile at the value printed on it: 5 planet types, 6
			// sectors. Two games of Terrans and Hadsch Hallas (1 planet type, 2 sectors) that differ only in the Terrans' count:
			// one above the printed value (Terrans 18, neutral 12) and one below (neutral 18, Terrans 12), so the Terrans' VP of
			// the end differ by 6 and the Hadsch Hallas' (third, 6) not at all. The other tile is the satellites', where nobody
			// has one
			var (above, vpAbove) = TwoPlayerEndWithTerransCount(tile, printed + 1);
			var (_, vpBelow) = TwoPlayerEndWithTerransCount(tile, printed - 1);

			above.Expect("Terrans VP of the end, above less below", 18 - 12, vpAbove[Race.Terrans] - vpBelow[Race.Terrans]);
			above.Expect("Hadsch Hallas VP of the end, above less below", 0, vpAbove[Race.HadschHallas] - vpBelow[Race.HadschHallas]);
		}

		[Fact]
		[Trait("Rule", "SCORE-FINAL-05")]
		public void TheStructuresTileCountsThePlanetaryInstituteAndBothAcademies()
		{
			// RB p.18: every structure on the board. Terrans: the planetary institute on 10-13 and the academies on 3-16 and 4-15,
			// 3 structures; Hadsch Hallas 3 mines: tied, 15 each; Ambas and Geodens 2: (6 + 0) / 2 = 3 each. Nobody has a Gaia
			// planet, the other tile: (18 + 12 + 6 + 0) / 4 = 9 each
			var g = StartFourPlayers(FinalScoringTileType.BuildingsOnTheMap, FinalScoringTileType.GaiaPlanets)
				.PlaceBuilding(Race.Terrans, "10-13", BuildingType.PlanetaryInstitute)
				.PlaceBuilding(Race.Terrans, "3-16", BuildingType.AcademyLeft)
				.PlaceBuilding(Race.Terrans, "4-15", BuildingType.AcademyRight)
				.PlaceBuilding(Race.HadschHallas, "5-10", BuildingType.Mine);
			SkipToLastRound(g);

			var vp = PlayGameEnd(EmptyResources(g));

			ExpectGameEndVp(g, vp, (Race.Terrans, 15 + 9), (Race.HadschHallas, 15 + 9), (Race.Ambas, 3 + 9), (Race.Geodens, 3 + 9));
		}

		[Fact]
		[Trait("Rule", "SCORE-FINAL-04")]
		public void TheFederationTileCountsStructuresInFederationsTheLostPlanetIncluded()
		{
			// RB p.18: structures in federations, the Lost Planet's mine counted. The Terrans federate their institute on 3-16
			// (power 3), academy on 3-18 (3) and the Lost Planet on 3-13 (1): 3 structures, 7 power (RB p.14). The Hadsch
			// Hallas federate their institute on 4-4, trading stations on 4-0 and 4-8 and a satellite on 4-6: 3 structures.
			// Tied: 15 each; Ambas and Geodens 0: (6 + 0) / 2 = 3 each
			var g = StartFourPlayers(FinalScoringTileType.BuildingsInAFederation, FinalScoringTileType.GaiaPlanets);
			TerransTakeTheLostPlanet(g, "3-13")
				.PlaceBuilding(Race.Terrans, "3-16", BuildingType.PlanetaryInstitute)
				.PlaceBuilding(Race.Terrans, "3-18", BuildingType.AcademyLeft);
			g.Play(Race.Terrans, FederationSteps.Form(new[] { "3-16", "3-18", "3-13" }, Array.Empty<string>()));
			g.Play(Race.Terrans, new PassTurnAction());
			g.SkipToRound(2)
				.PlaceBuilding(Race.HadschHallas, "4-4", BuildingType.PlanetaryInstitute)
				.PlaceBuilding(Race.HadschHallas, "4-0", BuildingType.TradingStation)
				.PlaceBuilding(Race.HadschHallas, "4-8", BuildingType.TradingStation);
			PassUntilTurnOf(g, Race.HadschHallas);
			g.Play(Race.HadschHallas, FederationSteps.Form(new[] { "4-4", "4-0", "4-8" }, new[] { "4-6" }));
			SkipToLastRound(g);

			var vp = PlayGameEnd(EmptyResources(g));

			ExpectGameEndVp(g, vp, (Race.Terrans, 15 + 9 + 12), (Race.HadschHallas, 15 + 9), (Race.Ambas, 3 + 9), (Race.Geodens, 3 + 9));
		}

		[Fact]
		[Trait("Rule", "SCORE-FINAL-05")]
		public void TheStructuresTileCountsTheLostPlanet()
		{
			// RB p.18: structures on the board, the Lost Planet's mine counted. Terrans 2 mines and the Lost Planet on 4-2,
			// Hadsch Hallas 3 mines: tied, 15 each; Ambas and Geodens 2: (6 + 0) / 2 = 3 each
			var g = StartFourPlayers(FinalScoringTileType.BuildingsOnTheMap, FinalScoringTileType.GaiaPlanets);
			TerransTakeTheLostPlanet(g, "4-2").PlaceBuilding(Race.HadschHallas, "5-10", BuildingType.Mine);
			SkipToLastRound(g);

			var vp = PlayGameEnd(EmptyResources(g));

			ExpectGameEndVp(g, vp, (Race.Terrans, 15 + 9 + 12), (Race.HadschHallas, 15 + 9), (Race.Ambas, 3 + 9), (Race.Geodens, 3 + 9));
		}

		[Fact]
		[Trait("Rule", "SCORE-FINAL-06")]
		public void ThePlanetTypesTileCountsGaiaPlanetsAndTheLostPlanet()
		{
			// RB p.18: planet types colonized, Gaia planets and the Lost Planet included. Terrans: Terra, Gaia (3-6) and the
			// Lost Planet (4-2); Hadsch Hallas: Oxide, Titanium (3-10) and Swamp (4-12): tied at 3, 15 each; Ambas and Geodens
			// 1: 3 each. Nobody has a satellite, the other tile
			var g = StartFourPlayers(FinalScoringTileType.KnownPlanetTypes, FinalScoringTileType.Satellites);
			TerransTakeTheLostPlanet(g, "4-2")
				.PlaceBuilding(Race.Terrans, "3-6", BuildingType.Mine)
				.PlaceBuilding(Race.HadschHallas, "3-10", BuildingType.Mine)
				.PlaceBuilding(Race.HadschHallas, "4-12", BuildingType.Mine);
			SkipToLastRound(g);

			var vp = PlayGameEnd(EmptyResources(g));

			ExpectGameEndVp(g, vp, (Race.Terrans, 15 + 9 + 12), (Race.HadschHallas, 15 + 9), (Race.Ambas, 3 + 9), (Race.Geodens, 3 + 9));
		}

		[Fact]
		[Trait("Rule", "SCORE-FINAL-07")]
		public void TheGaiaTileCountsGaiaPlanets()
		{
			// RB p.18: Gaia planets colonized. Terrans 2 (3-6, 7-11), Hadsch Hallas 1 (5-6), Ambas and Geodens 0: 18, 12 and
			// (6 + 0) / 2 = 3 each. Nobody has a satellite, the other tile
			var g = LastRound(FinalScoringTileType.GaiaPlanets, FinalScoringTileType.Satellites)
				.PlaceBuilding(Race.Terrans, "3-6", BuildingType.Mine)
				.PlaceBuilding(Race.Terrans, "7-11", BuildingType.Mine)
				.PlaceBuilding(Race.HadschHallas, "5-6", BuildingType.Mine);
			ExpectNoResearchScoring(g, FourPlayers);

			var vp = PlayGameEnd(EmptyResources(g));

			ExpectGameEndVp(g, vp, (Race.Terrans, 18 + 9), (Race.HadschHallas, 12 + 9), (Race.Ambas, 3 + 9), (Race.Geodens, 3 + 9));
		}

		[Fact]
		[Trait("Rule", "SCORE-FINAL-08")]
		public void TheSectorsTileCountsTheLostPlanetsSector()
		{
			// RB p.18: sectors with at least one structure, the Lost Planet included. Terrans: sectors 10 and 3, and 4 with the
			// Lost Planet on 4-2; Hadsch Hallas: 1 and 2, and 5 with a mine on 5-10: tied at 3, 15 each; Ambas (2, 6) and
			// Geodens (1, 5) at 2: 3 each
			var g = StartFourPlayers(FinalScoringTileType.Sectors, FinalScoringTileType.GaiaPlanets);
			TerransTakeTheLostPlanet(g, "4-2").PlaceBuilding(Race.HadschHallas, "5-10", BuildingType.Mine);
			SkipToLastRound(g);

			var vp = PlayGameEnd(EmptyResources(g));

			ExpectGameEndVp(g, vp, (Race.Terrans, 15 + 9 + 12), (Race.HadschHallas, 15 + 9), (Race.Ambas, 3 + 9), (Race.Geodens, 3 + 9));
		}

		[Fact]
		[Trait("Rule", "SCORE-FINAL-09")]
		public void TheSatellitesTileCountsTheIvitsSpaceStations()
		{
			// RB p.18: satellites built, the Ivits' space stations counted. Terrans, Ivits (planetary institute on 1-18), Ambas
			// and Geodens. The Ivits place a space station on 1-16 with their institute's action (RB p.20); satellites:
			// Terrans 2, Ivits 1. Tied at 2: 15 each; Ambas and Geodens 0: 3 each
			var g = WithFinalTiles(
				RuleGame.Start(Race.Terrans, Race.Ivits, Race.Ambas, Race.Geodens).SkipSetupWithDefaults(),
				FinalScoringTileType.Satellites, FinalScoringTileType.GaiaPlanets);
			PassUntilTurnOf(g, Race.Ivits);
			g.Play(Race.Ivits, new IvitsPlaceSpaceStationAction { HexId = "1-16" });
			g.Play(Race.Ivits, new PassTurnAction());
			SkipToLastRound(g);
			PlaceSatellite(g, Race.Terrans, "3-13");
			PlaceSatellite(g, Race.Terrans, "3-14");
			PlaceSatellite(g, Race.Ivits, "1-14");
			ExpectNoResearchScoring(g, Race.Terrans, Race.Ivits, Race.Ambas, Race.Geodens);

			var vp = PlayGameEnd(EmptyResources(g));

			ExpectGameEndVp(g, vp, (Race.Terrans, 15 + 9), (Race.Ivits, 15 + 9), (Race.Ambas, 3 + 9), (Race.Geodens, 3 + 9));
		}

		/// <summary>The 4-player game in the action phase of round 6 with these final scoring tiles.</summary>
		private static RuleGame LastRound(FinalScoringTileType first, FinalScoringTileType second)
		{
			return SkipToLastRound(StartFourPlayers(first, second));
		}

		/// <summary>
		/// Terrans and Hadsch Hallas on the 2-player introductory map, the satellites tile and the structures tile on the
		/// board; in round 6 the Terrans get satellites on that many empty spaces of sector 4, then the game ends.
		/// </summary>
		/// <summary>
		/// The 2-player game of Terrans and Hadsch Hallas at its end, with the tile and the satellites' on the board and the
		/// Terrans' mines (shortcuts) raising their planet types or sectors to the count.
		/// </summary>
		private static (RuleGame G, Dictionary<Race, int> Vp) TwoPlayerEndWithTerransCount(FinalScoringTileType tile, int count)
		{
			// Beyond the Terra planets 1-7 (sector 1) and 3-16 (sector 3): planets of a new type, or in a new sector, in order
			var planets = tile == FinalScoringTileType.KnownPlanetTypes
				? new[] { "3-18", "3-12", "4-0", "1-17", "3-6" }
				: new[] { "2-10", "4-15", "5outlined-0", "6outlined-7", "7outlined-12" };
			var already = tile == FinalScoringTileType.KnownPlanetTypes ? 1 : 2;
			var g = SkipToLastRound(WithFinalTiles(
				RuleGame.Start(Race.Terrans, Race.HadschHallas).SkipSetupWithDefaults(),
				tile, FinalScoringTileType.Satellites));
			foreach (var hexId in planets.Take(count - already))
			{
				g.PlaceBuilding(Race.Terrans, hexId, BuildingType.Mine);
			}
			ExpectNoResearchScoring(g, Race.Terrans, Race.HadschHallas);
			return (g, PlayGameEnd(EmptyResources(g)));
		}

		private static (RuleGame G, Dictionary<Race, int> Vp) TwoPlayerEndWithTerransSatellites(int satellites)
		{
			var spaces = new[] { "4-1", "4-2", "4-3", "4-5", "4-6", "4-7", "4-9", "4-10", "4-13" };
			var g = SkipToLastRound(WithFinalTiles(
				RuleGame.Start(Race.Terrans, Race.HadschHallas).SkipSetupWithDefaults(),
				FinalScoringTileType.Satellites, FinalScoringTileType.BuildingsOnTheMap));
			for (var i = 0; i < satellites; i++)
			{
				PlaceSatellite(g, Race.Terrans, spaces[i]);
			}
			ExpectNoResearchScoring(g, Race.Terrans, Race.HadschHallas);
			return (g, PlayGameEnd(EmptyResources(g)));
		}
	}
}
