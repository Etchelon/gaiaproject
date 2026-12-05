using System;
using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Commands;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Board.Map;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Board;
using Rules.Test.Scenario;
using Xunit;

namespace Rules.Test.LostFleet
{
	/// <summary>
	/// The board of a Lost Fleet game for 2 players and for the solo game (LF p.4, p.11), and that 3 and 4 seats are created
	/// on their own boards (the layout of those is LargerMapLayoutTests').
	/// </summary>
	public class MapLayoutTests
	{
		private static readonly string[] TwoPlayerSectors = { "1", "2", "3", "4", "5outlined", "6outlined", "7outlined" };
		private static readonly string[] CentreCandidates = { "1", "2", "3", "4" };

		// The layout in the app's coordinates, from the plan's table: the centre sector, the six outer sectors clockwise from the top
		private static readonly (int Row, int Column) CentreSectorPosition = (9, 5);
		private static readonly (int Row, int Column)[] OuterSectorPositions = { (0, 6), (6, 10), (15, 9), (18, 4), (12, 0), (3, 1) };
		private static readonly (int Row, int Column)[] Holes = { (9, 9), (14, 10), (18, 8), (17, 5), (12, 4), (8, 6) };
		private static readonly (int Row, int Column)[] NotchHexes =
		{
			(3, 11), (4, 12), (5, 11), (15, 13), (14, 14), (16, 14), (23, 9), (24, 10), (25, 9),
			(22, 2), (21, 3), (23, 3), (10, 0), (11, 1), (12, 0), (2, 4), (1, 5), (3, 5),
		};

		// The 19 spaces of a sector from its top-left corner, in columns of 3, 4, 5, 4 and 3 spaces
		private static readonly (int Row, int Column)[] SectorOffsets =
		{
			(2, 0), (4, 0), (6, 0), (1, 1), (3, 1), (5, 1), (7, 1), (0, 2), (2, 2), (4, 2), (6, 2), (8, 2),
			(1, 3), (3, 3), (5, 3), (7, 3), (2, 4), (4, 4), (6, 4),
		};

		private static RuleGame TwoPlayerGame() =>
			RuleGame.Create(2, new GameOptions { GameName = "Lost Fleet", Expansion = Expansion.LostFleet });

		private static RuleGame SoloGame() =>
			RuleGame.Create(new CreateGameCommand
			{
				PlayerIds = Array.Empty<string>(),
				Options = new GameOptions { GameName = "Lost Fleet solo", Expansion = Expansion.LostFleet, Automa = new AutomaOptions() },
			}, RuleGame.SeatId(1));

		private static Map TwoPlayerMap() => TwoPlayerGame().Game.BoardState.Map;

		private static Map SoloMap() => SoloGame().Game.BoardState.Map;

		private static IEnumerable<(int Row, int Column)> SectorSpaces((int Row, int Column) position) =>
			SectorOffsets.Select(o => (position.Row + o.Row, position.Column + o.Column));

		private static IEnumerable<(int Row, int Column)> AllPositions() =>
			new[] { CentreSectorPosition }.Concat(OuterSectorPositions).SelectMany(SectorSpaces).Concat(Holes).Concat(NotchHexes);

		private static IEnumerable<(int Row, int Column)> Positions(IEnumerable<Hex> hexes) =>
			hexes.Select(h => (h.Row, h.Column)).OrderBy(p => p);

		/// <summary>The neighbours of a hex by the rule of the app's flat-topped grid: (row ± 2, column) and (row ± 1, column ± 1).</summary>
		private static IEnumerable<Hex> Neighbours(Hex hex, Map map) =>
			map.Hexes.Where(h =>
				(Math.Abs(h.Row - hex.Row) == 2 && h.Column == hex.Column) ||
				(Math.Abs(h.Row - hex.Row) == 1 && Math.Abs(h.Column - hex.Column) == 1));

		private static int Distance(Hex a, Hex b)
		{
			var dr = Math.Abs(a.Row - b.Row);
			var dc = Math.Abs(a.Column - b.Column);
			return Math.Max(dc, (dr + dc) / 2);
		}

		private static bool InSpaceSector(Hex hex) => hex.TileKind == TileKind.SpaceSector;

		private static bool InCentreSector(Hex hex) => InSpaceSector(hex) && hex.SectorNumber == 0;

		private static Spaceship[] Ships(Map map) =>
			map.Hexes.Where(h => h.Spaceship.HasValue).Select(h => h.Spaceship!.Value).OrderBy(s => s).ToArray();

		private static int InterspaceWith(Map map, PlanetType planet) =>
			map.Hexes.Count(h => h.TileKind == TileKind.Interspace && h.PlanetType == planet);

		[Fact]
		[Trait("Rule", "LF-MAP-01")]
		public void TwoPlayersUseSectorsOneToSevenWithOneOfTheFirstFourInTheCentre()
		{
			var centres = new HashSet<string>();
			for (var i = 0; i < 40; i++)
			{
				var map = TwoPlayerMap();
				var sectors = map.Hexes.Where(InSpaceSector).Select(h => h.SectorId).Distinct().OrderBy(id => id);
				Assert.Equal(TwoPlayerSectors.OrderBy(id => id), sectors);

				var centre = map.Hexes.Where(InCentreSector).Select(h => h.SectorId).Distinct().Single();
				Assert.Contains(centre, CentreCandidates);
				// The middle space of the centre sector: its corner plus (4, 2)
				var middle = map.Hexes.Single(h => InCentreSector(h) && h.Index == 9);
				Assert.Equal((CentreSectorPosition.Row + 4, CentreSectorPosition.Column + 2), (middle.Row, middle.Column));
				centres.Add(centre);
			}
			Assert.True(centres.Count >= 2, $"the centre sector was always {string.Join(", ", centres)}");
		}

		[Fact]
		[Trait("Rule", "LF-MAP-02")]
		public void EachOuterSectorBordersTheCentreAlongTwoSpacesAndSixHolesSurroundIt()
		{
			var map = TwoPlayerMap();

			Assert.Equal(157, map.Hexes.Count);
			Assert.Equal(133, map.Hexes.Count(InSpaceSector));
			Assert.Equal(6, map.Hexes.Count(h => h.TileKind == TileKind.Interspace));
			Assert.Equal(18, map.Hexes.Count(h => h.TileKind == TileKind.DeepSpace));
			Assert.Equal(AllPositions().OrderBy(p => p), Positions(map.Hexes));

			var outerSectors = map.Hexes.Where(h => InSpaceSector(h) && !InCentreSector(h)).GroupBy(h => h.SectorId).ToList();
			Assert.Equal(6, outerSectors.Count);
			foreach (var outer in outerSectors)
			{
				var bordering = map.Hexes.Where(InCentreSector).Count(c => Neighbours(c, map).Any(n => outer.Contains(n)));
				Assert.True(bordering == 2, $"sector {outer.Key} borders the centre along {bordering} of its spaces");
			}

			var holes = map.Hexes.Where(h => h.TileKind == TileKind.Interspace).ToList();
			Assert.Equal(Holes.OrderBy(p => p), Positions(holes));
			Assert.All(holes, h => Assert.Contains(Neighbours(h, map), InCentreSector));
		}

		[Fact]
		[Trait("Rule", "LF-MAP-03")]
		public void TheTwoPlayerInterspaceTilesAreThreeShipsTwoAsteroidsAndAProtoplanet()
		{
			var eclipsePlaces = new HashSet<(int, int)>();
			for (var i = 0; i < 20; i++)
			{
				var map = TwoPlayerMap();
				Assert.Equal(new[] { Spaceship.Twilight, Spaceship.TFMars, Spaceship.Eclipse }.OrderBy(s => s), Ships(map));
				Assert.All(map.Hexes.Where(h => h.Spaceship.HasValue), h => Assert.Equal(TileKind.Interspace, h.TileKind));
				Assert.Equal(2, InterspaceWith(map, PlanetType.Asteroids));
				Assert.Equal(1, InterspaceWith(map, PlanetType.Protoplanet));
				var eclipse = map.Hexes.Single(h => h.Spaceship == Spaceship.Eclipse);
				eclipsePlaces.Add((eclipse.Row, eclipse.Column));
			}
			Assert.True(eclipsePlaces.Count >= 2, "the Eclipse always lay on the same space");
		}

		[Fact]
		[Trait("Rule", "LF-MAP-04")]
		public void EverySpaceshipIsFiveSpacesFromEveryOther()
		{
			for (var i = 0; i < 20; i++)
			{
				var ships = TwoPlayerMap().Hexes.Where(h => h.Spaceship.HasValue).ToList();
				Assert.Equal(3, ships.Count);
				foreach (var a in ships)
				{
					foreach (var b in ships.Where(b => b != a))
					{
						Assert.Equal(5, Distance(a, b));
					}
				}
			}
		}

		[Fact]
		[Trait("Rule", "LF-MAP-05")]
		public void TheSixDeepSpaceTilesLieOnTheOuterEdgeWithARandomSide()
		{
			var sidesOf11 = new HashSet<char>();
			var placesOf11 = new HashSet<(int, int)>();
			for (var i = 0; i < 40; i++)
			{
				var map = TwoPlayerMap();
				var tiles = map.Hexes.Where(h => h.TileKind == TileKind.DeepSpace).GroupBy(h => h.SectorId).ToList();
				Assert.Equal(new[] { "11", "12", "13", "14", "15", "16" }, tiles.Select(t => t.Key[..^1]).OrderBy(n => n));
				Assert.All(tiles, t => Assert.Contains(t.Key[^1], "ab"));
				Assert.Equal(NotchHexes.OrderBy(p => p), Positions(tiles.SelectMany(t => t)));

				foreach (var tile in tiles)
				{
					Assert.Equal(3, tile.Count());
					Assert.All(tile, a => Assert.All(tile.Where(b => b != a), b => Assert.Contains(b, Neighbours(a, map))));
					var touched = tile.SelectMany(h => Neighbours(h, map)).Where(InSpaceSector).ToList();
					Assert.DoesNotContain(touched, InCentreSector);
					Assert.Equal(2, touched.Select(h => h.SectorId).Distinct().Count());
				}

				var tile11 = tiles.Single(t => t.Key.StartsWith("11"));
				sidesOf11.Add(tile11.Key[^1]);
				var corner = tile11.MinBy(h => (h.Row, h.Column))!;
				placesOf11.Add((corner.Row, corner.Column));
			}
			Assert.Equal(new[] { 'a', 'b' }, sidesOf11.OrderBy(s => s));
			Assert.True(placesOf11.Count >= 2, "tile 11 always lay in the same notch");
		}

		[Fact]
		[Trait("Rule", "LF-MAP-07")]
		public void NoTwoNeighbouringSpaceSectorHexesHoldTheSameStandardPlanet()
		{
			for (var i = 0; i < 500; i++)
			{
				var map = new MapService(2, MapShape.LostFleet2P).Map;
				var planets = map.Hexes
					.Where(h => InSpaceSector(h) && h.PlanetType.HasValue && h.PlanetType != PlanetType.Gaia && h.PlanetType != PlanetType.Transdim)
					.ToList();
				foreach (var hex in planets)
				{
					var twin = Neighbours(hex, map).FirstOrDefault(n => InSpaceSector(n) && n.PlanetType == hex.PlanetType);
					Assert.True(twin == null, $"{hex.Id} and {twin?.Id} are neighbours with the same planet {hex.PlanetType}");
				}
			}
		}

		[Fact]
		[Trait("Rule", "LF-MAP-08")]
		public void TheSoloGameUsesTheSoloInterspaceTiles()
		{
			for (var i = 0; i < 20; i++)
			{
				var map = SoloMap();
				Assert.Equal(MapShape.LostFleet1P, map.Shape);
				Assert.Equal(new[] { Spaceship.Rebellion, Spaceship.TFMars, Spaceship.Eclipse }.OrderBy(s => s), Ships(map));
				Assert.Equal(2, InterspaceWith(map, PlanetType.Asteroids));
				Assert.Equal(1, InterspaceWith(map, PlanetType.Protoplanet));
				Assert.Equal(AllPositions().OrderBy(p => p), Positions(map.Hexes));
			}
		}

		[Fact]
		[Trait("Rule", "LF-MAP-09")]
		public void TheSoloBoardHasALineOfFiveSpacesAlongItsTop()
		{
			// The Automa reads the board column by column from the left: column 0 is the top edge of LF p.11
			var map = SoloMap();
			Assert.Equal(new[] { 10, 12, 14, 16, 18 }, map.Hexes.Where(h => h.Column == 0).Select(h => h.Row).OrderBy(r => r));
		}

		[Theory]
		[Trait("Kind", "Other")]
		[InlineData(3, MapShape.LostFleet3P, 203)]
		[InlineData(4, MapShape.LostFleet4P, 224)]
		public void ALostFleetGameIsCreatedForThreeAndFourSeats(int players, MapShape shape, int hexes)
		{
			// The plan's counts: 171 + 8 + 24 hexes at 3 players, 190 + 10 + 24 at 4
			var map = RuleGame.Create(players, new GameOptions { GameName = "Lost Fleet", Expansion = Expansion.LostFleet }).Game.BoardState.Map;

			Assert.Equal(shape, map.Shape);
			Assert.Equal(hexes, map.Hexes.Count);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void TheRuleTestsStartALostFleetGameOfThreeAndOfFourPlayers()
		{
			foreach (var races in new[] { new[] { Race.Xenos, Race.Terrans, Race.Bescods }, new[] { Race.Xenos, Race.Terrans, Race.Bescods, Race.HadschHallas } })
			{
				var g = RuleGame.StartLostFleet(races);
				var dictated = Boards.LostFleet(races.Length);
				var map = g.Game.BoardState.Map;

				Assert.Equal(races, g.Game.Players.OrderBy(p => p.InitialOrder).Select(p => p.RaceId!.Value));
				Assert.Equal(races.Length == 3 ? MapShape.LostFleet3P : MapShape.LostFleet4P, map.Shape);
				Assert.Equal(dictated.Sectors, map.Hexes.Where(InSpaceSector).OrderBy(h => h.SectorNumber).Select(h => h.SectorId).Distinct());
				// The deep space tiles and the interspace tiles are numbered in the order of their notches and holes
				Assert.Equal(dictated.DeepSpace.Zip(dictated.DeepSpaceTurns), map.Hexes.Where(h => h.TileKind == TileKind.DeepSpace)
					.OrderBy(h => h.SectorNumber).Select(h => (h.SectorId, h.SectorRotation)).Distinct());
				Assert.Equal(dictated.Interspace, map.Hexes.Where(h => h.TileKind == TileKind.Interspace)
					.OrderBy(h => h.SectorNumber).Select(h => h.Spaceship?.ToString() ?? h.PlanetType?.ToString() ?? "Empty"));
			}
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void ABaseGameKeepsItsMap()
		{
			var map = RuleGame.Create(2, new GameOptions { GameName = "Base" }).Game.BoardState.Map;

			Assert.Equal(MapShape.Standard2P, map.Shape);
			Assert.Equal(133, map.Hexes.Count);
			Assert.All(map.Hexes, h => Assert.Equal(TileKind.SpaceSector, h.TileKind));
			Assert.All(map.Hexes, h => Assert.Null(h.Spaceship));
		}
	}
}
