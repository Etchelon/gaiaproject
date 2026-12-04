using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Board;
using Rules.Test.Scenario;
using Rules.Test.Scoring;
using Xunit;

namespace Rules.Test.LostFleet
{
	/// <summary>
	/// The three new final scoring tiles (LF p.15; LF art Boards/FinalScoring) and the neutral player's count on the revised
	/// tile for planet types (LF p.3), on the board of TileSteps: the Terrans first, their mines on 1-7 and 3-16, the Xenos'
	/// on 1-8, 2-10 and 3-18. Each game is TileSteps.EndWith: the tile tested and the satellites tile, where nobody has a
	/// satellite, so that each race gains the tile's VP plus 9 at the end. With 2 players the neutral player ranks at the
	/// number printed on the tile (RB p.7); ranks score 18, 12, 6 and 0, tied entries sharing (RB p.18).
	/// </summary>
	public class NewFinalTileTests
	{
		private const int SatellitesTile = 9;

		[Fact]
		[Trait("Rule", "LF-TILE-11")]
		public void TheAsteroidTileRanksAgainstTheNeutralPlayersThree()
		{
			// LF p.15: "Most asteroids colonized"; LF art FINast: the neutral player has 3. Four asteroids: Terrans first, the
			// neutral player second, the Xenos (none) third
			var (four, vpFour) = EndWithTerransMines(FinalScoringTileType.Asteroids, "I2-0", "I6-0", "11a-1", "12b-1");
			ExpectVp(four, vpFour, 18, 6);

			// Two: the neutral player first
			var (two, vpTwo) = EndWithTerransMines(FinalScoringTileType.Asteroids, "I2-0", "I6-0");
			ExpectVp(two, vpTwo, 12, 6);

			// Three, tied with the neutral player: (18 + 12) / 2
			var (three, vpThree) = EndWithTerransMines(FinalScoringTileType.Asteroids, "I2-0", "I6-0", "11a-1");
			ExpectVp(three, vpThree, 15, 6);

			// A protoplanet is no asteroid
			var (proto, vpProto) = EndWithTerransMines(FinalScoringTileType.Asteroids, "I2-0", "I6-0", "11a-1", "I4-0");
			ExpectVp(proto, vpProto, 15, 6);
		}

		[Fact]
		[Trait("Rule", "LF-TILE-11")]
		public void TheAsteroidArtifactIsAnAsteroidColonized()
		{
			// LF p.15: the asteroid artifact "counts for all purposes as a mine on an asteroid". Two mines and the artifact: 3,
			// tied with the neutral player
			var (g, vp) = TileSteps.EndWith(FinalScoringTileType.Asteroids, game =>
			{
				game.PlaceBuilding(Race.Terrans, "I2-0", BuildingType.Mine)
					.PlaceBuilding(Race.Terrans, "I6-0", BuildingType.Mine)
					.Edit(Race.Terrans, state => state.Artifacts = new() { ArtifactType.AsteroidMine });
			});

			ExpectVp(g, vp, 15, 6);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void TheLantidsSharedMineOnAsteroidsIsNotTheirs()
		{
			// The author's call 3: the Lantids' mine beside another player's adds no planet type, so it colonizes no asteroid.
			// The Xenos' mine on I2-0, next to the Lantids' 3-16, then the Lantids' mine beside it
			var g = RuleGame.StartLostFleet(Race.Lantids, Race.Xenos).SkipSetupWithDefaults()
				.PlaceBuilding(Race.Xenos, "I2-0", BuildingType.Mine)
				.Edit(Race.Lantids, state =>
				{
					state.Resources.Ores += 20;
					state.Resources.Credits += 10;
				});

			g.Play(Race.Lantids, new ColonizePlanetAction { TargetHexId = "I2-0" });

			g.Expect("structures on I2-0", 2, g.Hex("I2-0").Buildings.Count);
			g.Expect("asteroids of the Xenos", 1, LostFleetRules.AsteroidsColonizedBy(g.Game, g.Player(Race.Xenos)));
			g.Expect("asteroids of the Lantids", 0, LostFleetRules.AsteroidsColonizedBy(g.Game, g.Player(Race.Lantids)));
		}

		[Fact]
		[Trait("Rule", "LF-TILE-12")]
		public void TheDeepSpaceTileRanksAgainstTheNeutralPlayersThree()
		{
			// LF p.15: "Most Deep Space sectors where you have colonized at least one planet"; LF art FINdsp: the neutral player
			// has 3. Deep space tiles 11, 12, 13 and 14: Terrans first, the Xenos (none) third
			var (four, vpFour) = EndWithTerransMines(FinalScoringTileType.DeepSpaceSectors, "11a-1", "12b-1", "13a-1", "14b-2");
			ExpectVp(four, vpFour, 18, 6);

			// Three planets on 2 deep space tiles, and an interspace tile, which is no sector: 2
			var (two, vpTwo) = EndWithTerransMines(FinalScoringTileType.DeepSpaceSectors, "11a-0", "11a-1", "12b-1", "I2-0");
			ExpectVp(two, vpTwo, 12, 6);

			// Three, tied with the neutral player
			var (three, vpThree) = EndWithTerransMines(FinalScoringTileType.DeepSpaceSectors, "11a-1", "12b-1", "13a-1");
			ExpectVp(three, vpThree, 15, 6);
		}

		[Fact]
		[Trait("Rule", "LF-TILE-12")]
		public void TheLostPlanetColonizesItsDeepSpaceSector()
		{
			// LF p.15: "The Lost Planet counts as a colonized planet". A mine on deep space tile 11, the Lost Planet on the empty
			// space 12b-0 of deep space tile 12
			var g = TileSteps.Start().PlaceBuilding(Race.Terrans, "11a-1", BuildingType.Mine);
			ScoringSteps.TerransTakeTheLostPlanet(g, "12b-0");

			var terrans = g.Game.Players.Single(p => p.RaceId == Race.Terrans);
			g.Expect("Terrans' deep space sectors", 2, PointUtils.CountElements(FinalScoringTileType.DeepSpaceSectors, terrans, g.Game));
		}

		[Fact]
		[Trait("Rule", "LF-TILE-13")]
		public void TheDistanceTileRanksAgainstTheNeutralPlayersEight()
		{
			// LF p.15: "Longest distance between your Planetary Institute and one of your Academies"; LF art FINdst: the neutral
			// player has 8. The institute on 3-16, one academy next to it on 4-0: the farther academy counts, not the nearer nor
			// the sum. 9 spaces: Terrans first
			var (_, vpNine) = EndWithDistance("6outlined-14");
			Assert.Equal(18 + SatellitesTile, vpNine[Race.Terrans]);

			// 7 spaces: the neutral player first
			var (_, vpSeven) = EndWithDistance("7outlined-12");
			Assert.Equal(12 + SatellitesTile, vpSeven[Race.Terrans]);

			// 8, tied with the neutral player: (18 + 12) / 2
			var (_, vpEight) = EndWithDistance("2-0");
			Assert.Equal(15 + SatellitesTile, vpEight[Race.Terrans]);
		}

		[Fact]
		[Trait("Rule", "LF-TILE-14")]
		public void WithoutTheStructuresTheDistanceTileScoresNothing()
		{
			// LF p.15: "You do not score any points if you have not built these structures". The Xenos, without an institute,
			// rank third in each of these games, behind the Terrans and the neutral player, and gain nothing on the tile, though
			// third place pays 6 VP (RB p.18)
			foreach (var academy in new[] { "6outlined-14", "7outlined-12", "2-0" })
			{
				var (_, vp) = EndWithDistance(academy);
				Assert.Equal(0 + SatellitesTile, vp[Race.Xenos]);
			}

			// The Terrans with the institute and no academy
			var (institute, vpInstitute) = TileSteps.EndWith(FinalScoringTileType.InstituteToAcademyDistance,
				g => g.PlaceBuilding(Race.Terrans, "3-16", BuildingType.PlanetaryInstitute));
			ExpectVp(institute, vpInstitute, 0, 0);

			// The Terrans with two academies and no institute
			var (academies, vpAcademies) = TileSteps.EndWith(FinalScoringTileType.InstituteToAcademyDistance, g => g
				.PlaceBuilding(Race.Terrans, "4-0", BuildingType.AcademyLeft)
				.PlaceBuilding(Race.Terrans, "6outlined-14", BuildingType.AcademyRight));
			ExpectVp(academies, vpAcademies, 0, 0);

			// Nobody with any
			var (none, vpNone) = TileSteps.EndWith(FinalScoringTileType.InstituteToAcademyDistance, _ => { });
			ExpectVp(none, vpNone, 0, 0);
		}

		[Fact]
		[Trait("Rule", "LF-TILE-15")]
		public void TheNeutralPlayerHasSixPlanetTypesInALostFleetGame()
		{
			// LF p.3 and LF art FINtypLF: the revised tile's neutral player has 6 planet types (5 on the base game's FINtyp,
			// SCORE-FINAL-03). The Terrans' Terra and Desert, Ice, Titanium, Volcanic, Gaia, asteroids; the Xenos have Desert
			// only, third. Six types, tied with the neutral player: (18 + 12) / 2
			var (six, vpSix) = EndWithPlanetTypes(5);
			ExpectVp(six, vpSix, 15, 6);

			// Seven: Terrans first
			var (seven, vpSeven) = EndWithPlanetTypes(6);
			ExpectVp(seven, vpSeven, 18, 6);

			// Five: the neutral player first
			var (five, vpFive) = EndWithPlanetTypes(4);
			ExpectVp(five, vpFive, 12, 6);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void TheRunningDisplayRanksAsTheEndDoes()
		{
			// The ranking the board shows during the game (no neutral player) is the end's: the Terrans' mine on the asteroids
			// I2-0 puts them first on the asteroid tile; on the distance tile nobody has the structures and nobody scores
			var g = ScoringSteps.WithFinalTiles(TileSteps.Start(), FinalScoringTileType.Asteroids, FinalScoringTileType.InstituteToAcademyDistance)
				.Edit(Race.Terrans, state =>
				{
					state.Resources.Ores += 20;
					state.Resources.Credits += 10;
				});
			g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = "I2-0" });
			g.Play(Race.Terrans, new PassTurnAction());

			var scoring = g.Game.BoardState.ScoringBoard;
			ExpectDisplay(g, scoring.FinalScoring1, Race.Terrans, 1, 18);
			ExpectDisplay(g, scoring.FinalScoring1, Race.Xenos, 0, 12);
			ExpectDisplay(g, scoring.FinalScoring2, Race.Terrans, 0, 0);
			ExpectDisplay(g, scoring.FinalScoring2, Race.Xenos, 0, 0);
			g.Expect("entries on the asteroid tile", 2, scoring.FinalScoring1.Players.Count);
		}

		private static (RuleGame G, Dictionary<Race, int> Vp) EndWithTerransMines(FinalScoringTileType tile, params string[] hexIds)
		{
			return TileSteps.EndWith(tile, g =>
			{
				foreach (var hexId in hexIds)
				{
					g.PlaceBuilding(Race.Terrans, hexId, BuildingType.Mine);
				}
			});
		}

		/// <summary>The Terrans' institute on 3-16, an academy on 4-0 (1 space) and the other on the space named.</summary>
		private static (RuleGame G, Dictionary<Race, int> Vp) EndWithDistance(string otherAcademy)
		{
			return TileSteps.EndWith(FinalScoringTileType.InstituteToAcademyDistance, g => g
				.PlaceBuilding(Race.Terrans, "3-16", BuildingType.PlanetaryInstitute)
				.PlaceBuilding(Race.Terrans, "4-0", BuildingType.AcademyLeft)
				.PlaceBuilding(Race.Terrans, otherAcademy, BuildingType.AcademyRight));
		}

		/// <summary>The Terrans' mines on the first planets of Desert, Ice, Titanium, Volcanic, Gaia, asteroids: Terra and that many types more.</summary>
		private static (RuleGame G, Dictionary<Race, int> Vp) EndWithPlanetTypes(int newTypes)
		{
			var planets = new[] { "6outlined-15", "3-12", "4-0", "1-17", "3-6", "I2-0" };
			return TileSteps.EndWith(FinalScoringTileType.KnownPlanetTypes, g =>
			{
				foreach (var hexId in planets.Take(newTypes))
				{
					g.PlaceBuilding(Race.Terrans, hexId, BuildingType.Mine);
				}
				g.Expect("Terrans' planet types", 1 + newTypes, g.Player(Race.Terrans).State.KnownPlanetTypes.Count);
			});
		}

		/// <summary>The VP of the end: the tile's for each race plus the satellites tile's 9.</summary>
		private static void ExpectVp(RuleGame g, Dictionary<Race, int> vp, int terrans, int xenos)
		{
			ScoringSteps.ExpectGameEndVp(g, vp, (Race.Terrans, terrans + SatellitesTile), (Race.Xenos, xenos + SatellitesTile));
		}

		private static void ExpectDisplay(RuleGame g, FinalScoringState tile, Race race, int count, int points)
		{
			var playerId = g.Player(race).Id;
			var entry = tile.Players.Single(p => p.PlayerId == playerId);
			g.Expect($"{race}' count on {tile.Id}", count, entry.Count);
			g.Expect($"{race}' VP on {tile.Id}", points, entry.Points);
		}
	}
}
