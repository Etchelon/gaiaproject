using System;
using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Board.Map;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Board;
using Rules.Test.Scenario;
using Xunit;

namespace Rules.Test.LostFleet
{
	/// <summary>The boards of a Lost Fleet game for 3 and 4 players (LF p.2, p.4, p.5).</summary>
	public class LargerMapLayoutTests
	{
		private static readonly string[] CentreCandidates = { "1", "2", "3", "4" };
		private static readonly string[] ThreePlayerSectors = { "1", "2", "3", "4", "5outlined", "6outlined", "7outlined", "9", "10" };
		private static readonly string[] FourPlayerSectors = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "10" };
		private static readonly string[] DeepSpaceTiles = { "11", "12", "13", "14", "15", "16", "17", "18" };

		/// <summary>The positions of one board in the app's coordinates, from the plan's tables.</summary>
		private sealed record Layout(
			(int Row, int Column)[] Sectors,
			(int Row, int Column)[] Holes,
			(int Row, int Column)[][] Notches,
			int[][] LegalShipHoles);

		// 3 players: 0 the centre, 1-6 the ring clockwise from the top, 7 and 8 the two sectors placed after the ring (8 last)
		private static readonly Layout ThreePlayers = new(
			new[] { (12, 5), (3, 6), (9, 10), (18, 9), (21, 4), (15, 0), (6, 1), (0, 11), (15, 14) },
			new[] { (12, 9), (8, 11), (18, 13), (17, 10), (21, 8), (20, 5), (15, 4), (11, 6) },
			new[]
			{
				new[] { (2, 9), (1, 10), (3, 10) },
				new[] { (9, 14), (8, 15), (10, 15) },
				new[] { (12, 15), (13, 16), (14, 15) },
				new[] { (23, 14), (24, 15), (25, 14) },
				new[] { (26, 9), (27, 10), (28, 9) },
				new[] { (25, 2), (24, 3), (26, 3) },
				new[] { (13, 0), (14, 1), (15, 0) },
				new[] { (5, 4), (4, 5), (6, 5) },
			},
			new[]
			{
				new[] { 1, 3, 5, 7 }, new[] { 2, 3, 5, 7 }, new[] { 2, 3, 5, 8 }, new[] { 2, 3, 6, 8 }, new[] { 2, 4, 6, 8 },
			});

		// 4 players: 0 and 1 the centres side by side, 2-9 the outer sectors clockwise from the top
		private static readonly Layout FourPlayers = new(
			new[] { (12, 5), (9, 10), (0, 11), (6, 15), (15, 14), (18, 9), (21, 4), (15, 0), (6, 1), (3, 6) },
			new[] { (8, 11), (9, 14), (14, 15), (18, 13), (17, 10), (21, 8), (20, 5), (15, 4), (11, 6), (12, 9) },
			new[]
			{
				new[] { (2, 9), (1, 10), (3, 10) },
				new[] { (3, 16), (4, 17), (5, 16) },
				new[] { (15, 18), (14, 19), (16, 19) },
				new[] { (23, 14), (24, 15), (25, 14) },
				new[] { (26, 9), (27, 10), (28, 9) },
				new[] { (25, 2), (24, 3), (26, 3) },
				new[] { (13, 0), (14, 1), (15, 0) },
				new[] { (5, 4), (4, 5), (6, 5) },
			},
			new[]
			{
				new[] { 1, 3, 5, 7 }, new[] { 1, 3, 5, 8 }, new[] { 1, 3, 5, 9 }, new[] { 1, 3, 6, 8 }, new[] { 1, 3, 6, 9 },
				new[] { 1, 3, 7, 9 }, new[] { 1, 4, 6, 8 }, new[] { 1, 4, 6, 9 }, new[] { 1, 4, 7, 9 }, new[] { 1, 5, 7, 9 },
				new[] { 2, 4, 6, 8 }, new[] { 2, 4, 6, 9 }, new[] { 2, 4, 6, 10 }, new[] { 2, 4, 7, 9 }, new[] { 2, 4, 7, 10 },
				new[] { 2, 4, 8, 10 }, new[] { 2, 5, 7, 9 }, new[] { 2, 6, 8, 10 }, new[] { 3, 5, 7, 9 }, new[] { 3, 6, 8, 10 },
				new[] { 4, 6, 8, 10 },
			});

		// The 2-player holes of slice 2's table, H1 to H6
		private static readonly (int Row, int Column)[] TwoPlayerHoles = { (9, 9), (14, 10), (18, 8), (17, 5), (12, 4), (8, 6) };

		// The base boards' sector corners, from shapes 3 and 4 of MapData.json as committed before the Lost Fleet's larger
		// boards: here the base data is the reference, since the test guards that it did not move
		private static readonly (int Row, int Column)[] Standard3PSectors = { (0, 1), (1, 6), (2, 11), (8, 3), (9, 8), (15, 0), (16, 5), (17, 10) };
		private static readonly (int Row, int Column)[] Standard4PSectors = { (0, 3), (1, 8), (2, 13), (7, 0), (8, 5), (9, 10), (10, 15), (15, 2), (16, 7), (17, 12) };

		// The 19 spaces of a sector from its top-left corner, in columns of 3, 4, 5, 4 and 3 spaces
		private static readonly (int Row, int Column)[] SectorOffsets =
		{
			(2, 0), (4, 0), (6, 0), (1, 1), (3, 1), (5, 1), (7, 1), (0, 2), (2, 2), (4, 2), (6, 2), (8, 2),
			(1, 3), (3, 3), (5, 3), (7, 3), (2, 4), (4, 4), (6, 4),
		};

		private static Layout LayoutOf(int seats) => seats == 3 ? ThreePlayers : FourPlayers;

		private static Map Board(int seats) => RandomBoards.LostFleet(seats);

		private static IEnumerable<(int Row, int Column)> SectorSpaces((int Row, int Column) position) =>
			SectorOffsets.Select(o => (position.Row + o.Row, position.Column + o.Column));

		private static IEnumerable<(int Row, int Column)> Positions(IEnumerable<Hex> hexes) =>
			hexes.Select(h => (h.Row, h.Column)).OrderBy(p => p);

		/// <summary>The neighbours of a hex by the rule of the app's flat-topped grid: (row ± 2, column) and (row ± 1, column ± 1).</summary>
		private static IEnumerable<Hex> Neighbours(Hex hex, Map map) =>
			map.Hexes.Where(h =>
				(Math.Abs(h.Row - hex.Row) == 2 && h.Column == hex.Column) ||
				(Math.Abs(h.Row - hex.Row) == 1 && Math.Abs(h.Column - hex.Column) == 1));

		private static bool AreNeighbours(Hex a, Hex b) =>
			(Math.Abs(a.Row - b.Row) == 2 && a.Column == b.Column) ||
			(Math.Abs(a.Row - b.Row) == 1 && Math.Abs(a.Column - b.Column) == 1);

		private static int Distance(Hex a, Hex b)
		{
			var dr = Math.Abs(a.Row - b.Row);
			var dc = Math.Abs(a.Column - b.Column);
			return Math.Max(dc, (dr + dc) / 2);
		}

		private static bool InSpaceSector(Hex hex) => hex.TileKind == TileKind.SpaceSector;

		private static List<Hex> Interspace(Map map) => map.Hexes.Where(h => h.TileKind == TileKind.Interspace).ToList();

		private static List<IGrouping<string, Hex>> DeepSpace(Map map) =>
			map.Hexes.Where(h => h.TileKind == TileKind.DeepSpace).GroupBy(h => h.SectorId).ToList();

		/// <summary>The hole number (H1 = 1) of an interspace hex, by its position in the plan's table.</summary>
		private static int HoleNumber((int Row, int Column)[] holes, Hex hex) => Array.IndexOf(holes, (hex.Row, hex.Column)) + 1;

		/// <summary>The notch number (N1 = 1) whose spaces a deep space tile covers, its hex i on the notch's space i; 0 for none.</summary>
		private static int NotchNumber(Layout layout, IEnumerable<Hex> tile)
		{
			var hexes = tile.ToList();
			var n = Array.FindIndex(layout.Notches, notch => hexes.All(h => notch[h.Index] == (h.Row, h.Column)));
			return n + 1;
		}

		private static void AssertThePlansPositions(Layout layout, Map map)
		{
			for (var n = 0; n < layout.Sectors.Length; n++)
			{
				var sector = map.Hexes.Where(h => InSpaceSector(h) && h.SectorNumber == n);
				Assert.Equal(SectorSpaces(layout.Sectors[n]).OrderBy(p => p), Positions(sector));
			}
			Assert.Equal(layout.Holes.OrderBy(p => p), Positions(Interspace(map)));
			var notches = DeepSpace(map).Select(t => NotchNumber(layout, t)).OrderBy(n => n);
			Assert.Equal(Enumerable.Range(1, layout.Notches.Length), notches);
		}

		private static void AssertTheEightDeepSpaceTiles(Map map)
		{
			var tiles = DeepSpace(map);
			Assert.Equal(DeepSpaceTiles, tiles.Select(t => t.Key[..^1]).OrderBy(n => int.Parse(n)));
			Assert.All(tiles, t => Assert.Contains(t.Key[^1], "ab"));
			Assert.All(tiles, t => Assert.Equal(3, t.Count()));
		}

		private static string CentreOf(Map map, int number) =>
			map.Hexes.Where(h => InSpaceSector(h) && h.SectorNumber == number).Select(h => h.SectorId).Distinct().Single();

		[Fact]
		[Trait("Rule", "LF-MAP-10")]
		public void ThreePlayersUseNineSectorsWithoutEightAndOneOfTheFirstFourInTheCentre()
		{
			var centres = new HashSet<string>();
			for (var i = 0; i < 40; i++)
			{
				var map = Board(3);
				Assert.Equal(MapShape.LostFleet3P, map.Shape);
				var sectors = map.Hexes.Where(InSpaceSector).Select(h => h.SectorId).Distinct().OrderBy(id => id);
				Assert.Equal(ThreePlayerSectors.OrderBy(id => id), sectors);

				var centre = CentreOf(map, 0);
				Assert.Contains(centre, CentreCandidates);
				centres.Add(centre);

				Assert.Equal(203, map.Hexes.Count);
				Assert.Equal(171, map.Hexes.Count(InSpaceSector));
				Assert.Equal(8, Interspace(map).Count);
				Assert.Equal(24, map.Hexes.Count(h => h.TileKind == TileKind.DeepSpace));
				AssertTheEightDeepSpaceTiles(map);
				AssertThePlansPositions(ThreePlayers, map);
			}
			Assert.True(centres.Count >= 2, $"the centre sector was always {string.Join(", ", centres)}");
		}

		[Fact]
		[Trait("Rule", "LF-MAP-11")]
		public void FourPlayersUseAllTenSectorsWithTwoOfTheFirstFourSideBySideInTheCentre()
		{
			var pairs = new HashSet<string>();
			for (var i = 0; i < 40; i++)
			{
				var map = Board(4);
				Assert.Equal(MapShape.LostFleet4P, map.Shape);
				// The solid sides of 05, 06 and 07: no outlined id
				var sectors = map.Hexes.Where(InSpaceSector).Select(h => h.SectorId).Distinct().OrderBy(id => id);
				Assert.Equal(FourPlayerSectors.OrderBy(id => id), sectors);

				var first = CentreOf(map, 0);
				var second = CentreOf(map, 1);
				Assert.Contains(first, CentreCandidates);
				Assert.Contains(second, CentreCandidates);
				Assert.NotEqual(first, second);
				var firstHexes = map.Hexes.Where(h => InSpaceSector(h) && h.SectorNumber == 0).ToList();
				var secondHexes = map.Hexes.Where(h => InSpaceSector(h) && h.SectorNumber == 1).ToList();
				Assert.True(firstHexes.Any(a => secondHexes.Any(b => AreNeighbours(a, b))), $"the centres {first} and {second} do not touch");
				pairs.Add(string.Join("+", new[] { first, second }.OrderBy(id => id)));

				Assert.Equal(224, map.Hexes.Count);
				Assert.Equal(190, map.Hexes.Count(InSpaceSector));
				Assert.Equal(10, Interspace(map).Count);
				Assert.Equal(24, map.Hexes.Count(h => h.TileKind == TileKind.DeepSpace));
				AssertTheEightDeepSpaceTiles(map);
				AssertThePlansPositions(FourPlayers, map);
			}
			Assert.True(pairs.Count >= 3, $"the centre pairs seen: {string.Join(", ", pairs)}");
		}

		[Fact]
		[Trait("Rule", "LF-MAP-10")]
		public void TheEightDeepSpaceTilesShowEitherSideInAnyTurn()
		{
			foreach (var seats in new[] { 3, 4 })
			{
				var layout = LayoutOf(seats);
				var sides = new Dictionary<string, HashSet<char>> { ["17"] = new(), ["18"] = new() };
				var turns = new Dictionary<string, HashSet<int>> { ["17"] = new(), ["18"] = new() };
				var notches = new Dictionary<string, HashSet<int>> { ["17"] = new(), ["18"] = new() };
				for (var i = 0; i < 60; i++)
				{
					foreach (var tile in DeepSpace(Board(seats)).Where(t => sides.ContainsKey(t.Key[..^1])))
					{
						var number = tile.Key[..^1];
						sides[number].Add(tile.Key[^1]);
						turns[number].Add(tile.First().SectorRotation);
						notches[number].Add(NotchNumber(layout, tile));
					}
				}
				foreach (var number in sides.Keys)
				{
					Assert.Equal(new[] { 'a', 'b' }, sides[number].OrderBy(s => s));
					Assert.Equal(new[] { 0, 1, 2 }, turns[number].OrderBy(t => t));
					Assert.True(notches[number].Count >= 2, $"with {seats} players tile {number} always lay in notch {string.Join(", ", notches[number])}");
				}
			}
		}

		[Theory]
		[Trait("Rule", "LF-MAP-18")]
		[InlineData(3)]
		[InlineData(4)]
		public void TouchingSectorsBorderEachOtherAlongTwoSpacesAndEachHoleLiesBetweenThree(int seats)
		{
			for (var i = 0; i < 20; i++)
			{
				var map = Board(seats);
				var sectors = map.Hexes.Where(InSpaceSector).GroupBy(h => h.SectorNumber).ToList();
				var touchingPairs = 0;
				foreach (var a in sectors)
				{
					foreach (var b in sectors.Where(b => b.Key > a.Key))
					{
						var ofA = a.Count(x => b.Any(y => AreNeighbours(x, y)));
						var ofB = b.Count(y => a.Any(x => AreNeighbours(x, y)));
						if (ofA == 0)
						{
							continue;
						}
						touchingPairs++;
						Assert.True(ofA == 2 && ofB == 2, $"sectors {a.Key} and {b.Key} border each other along {ofA} and {ofB} spaces");
					}
				}
				Assert.Equal(seats == 3 ? 16 : 19, touchingPairs);

				var holes = Interspace(map);
				foreach (var hole in holes)
				{
					var neighbours = Neighbours(hole, map).ToList();
					Assert.Equal(6, neighbours.Count);
					Assert.All(neighbours, n => Assert.True(InSpaceSector(n), $"{hole.Id} borders {n.Id}, no space sector"));
					Assert.Equal(3, neighbours.Select(n => n.SectorNumber).Distinct().Count());
				}
				bool TouchesSector(Hex hole, int number) => Neighbours(hole, map).Any(n => n.SectorNumber == number);
				if (seats == 4)
				{
					Assert.All(holes, h => Assert.True(TouchesSector(h, 0) || TouchesSector(h, 1), $"{h.Id} touches no centre"));
				}
				else
				{
					Assert.Equal(6, holes.Count(h => TouchesSector(h, 0)));
				}

				// The holes by structure alone, not by the map's interspace tiles: every place no space sector covers whose six
				// neighbours all lie in space sectors (LF p.4: 8 holes at 3 players; LF p.5: 10 at 4)
				var covered = map.Hexes.Where(InSpaceSector).Select(h => (h.Row, h.Column)).ToHashSet();
				var enclosed = covered
					.SelectMany(NeighbourPlaces)
					.Where(place => !covered.Contains(place))
					.Distinct()
					.Count(place => NeighbourPlaces(place).All(covered.Contains));
				Assert.Equal(seats == 3 ? 8 : 10, enclosed);
			}
		}

		/// <summary>The six places next to a place, by the rule of the app's flat-topped grid.</summary>
		private static IEnumerable<(int Row, int Column)> NeighbourPlaces((int Row, int Column) place) => new[]
		{
			(place.Row - 2, place.Column), (place.Row + 2, place.Column),
			(place.Row - 1, place.Column - 1), (place.Row - 1, place.Column + 1),
			(place.Row + 1, place.Column - 1), (place.Row + 1, place.Column + 1),
		};

		[Fact]
		[Trait("Rule", "LF-MAP-19")]
		public void TheThreePlayerInterspaceTilesAreTheFourShipsTwoAsteroidsAProtoplanetAndABlank()
		{
			AssertTheInterspaceSet(3, asteroids: 2);
		}

		[Fact]
		[Trait("Rule", "LF-MAP-20")]
		public void TheFourPlayerInterspaceTilesAreTheFourShipsFourAsteroidsAProtoplanetAndABlank()
		{
			AssertTheInterspaceSet(4, asteroids: 4);
		}

		private static void AssertTheInterspaceSet(int seats, int asteroids)
		{
			var allShips = new[] { Spaceship.Twilight, Spaceship.Rebellion, Spaceship.TFMars, Spaceship.Eclipse }.OrderBy(s => s);
			var blankPlaces = new HashSet<(int, int)>();
			for (var i = 0; i < 20; i++)
			{
				var map = Board(seats);
				var ships = map.Hexes.Where(h => h.Spaceship.HasValue).ToList();
				Assert.Equal(allShips, ships.Select(h => h.Spaceship!.Value).OrderBy(s => s));
				Assert.All(ships, h => Assert.Equal(TileKind.Interspace, h.TileKind));
				var interspace = Interspace(map);
				Assert.Equal(asteroids, interspace.Count(h => h.PlanetType == PlanetType.Asteroids));
				Assert.Equal(1, interspace.Count(h => h.PlanetType == PlanetType.Protoplanet));
				var blank = interspace.Single(h => h.PlanetType == null && h.Spaceship == null);
				blankPlaces.Add((blank.Row, blank.Column));
			}
			Assert.True(blankPlaces.Count >= 2, "the blank tile always lay in the same hole");
		}

		[Theory]
		[Trait("Rule", "LF-MAP-21")]
		[InlineData(3, 5)]
		[InlineData(4, 21)]
		public void NoSpaceshipTileLiesWithinThreeSpacesOfAnother(int seats, int legalSets)
		{
			var layout = LayoutOf(seats);
			Assert.Equal(legalSets, layout.LegalShipHoles.Length);
			var legal = layout.LegalShipHoles.Select(s => string.Join(",", s)).ToHashSet();
			var seen = new HashSet<string>();
			var holesOfShip = new Dictionary<Spaceship, HashSet<int>>();
			for (var i = 0; i < 600; i++)
			{
				var ships = Board(seats).Hexes.Where(h => h.Spaceship.HasValue).ToList();
				foreach (var a in ships)
				{
					foreach (var b in ships.Where(b => b != a))
					{
						Assert.True(Distance(a, b) >= 4, $"{a.Spaceship} and {b.Spaceship} are {Distance(a, b)} spaces apart");
					}
					var hole = HoleNumber(layout.Holes, a);
					Assert.True(hole > 0, $"{a.Spaceship} lies on no hole of the plan's table");
					if (!holesOfShip.TryGetValue(a.Spaceship!.Value, out var holes))
					{
						holesOfShip[a.Spaceship!.Value] = holes = new HashSet<int>();
					}
					holes.Add(hole);
				}
				var set = string.Join(",", ships.Select(h => HoleNumber(layout.Holes, h)).OrderBy(h => h));
				Assert.True(legal.Contains(set), $"the ships lie on the holes {set}, no legal set of the plan's");
				seen.Add(set);
			}
			Assert.Equal(legal.OrderBy(s => s), seen.OrderBy(s => s));
			Assert.Equal(4, holesOfShip.Count);
			Assert.All(holesOfShip, kv => Assert.True(kv.Value.Count >= 3, $"the {kv.Key} lay only on the holes {string.Join(", ", kv.Value)}"));
		}

		[Fact]
		[Trait("Rule", "LF-MAP-04")]
		public void TheTwoPlayerShipsStillAlternate()
		{
			var seen = new HashSet<string>();
			for (var i = 0; i < 200; i++)
			{
				var ships = Board(2).Hexes.Where(h => h.Spaceship.HasValue).ToList();
				var set = string.Join(",", ships.Select(h => HoleNumber(TwoPlayerHoles, h)).OrderBy(h => h));
				Assert.True(set is "1,3,5" or "2,4,6", $"the ships lie on the holes {set}");
				seen.Add(set);
			}
			Assert.Equal(new[] { "1,3,5", "2,4,6" }, seen.OrderBy(s => s));
		}

		[Theory]
		[Trait("Rule", "LF-MAP-22")]
		[InlineData(2, false)]
		[InlineData(3, true)]
		[InlineData(4, false)]
		public void TwoDeepSpaceTilesLieSideBySideOnlyInTheThreePlayerLargerGap(int seats, bool hasPair)
		{
			for (var i = 0; i < 10; i++)
			{
				var map = Board(seats);
				var tiles = DeepSpace(map);
				var pairs = tiles
					.SelectMany((a, n) => tiles.Skip(n + 1).Select(b => (A: a, B: b)))
					.Where(p => p.A.Any(x => p.B.Any(y => AreNeighbours(x, y))))
					.ToList();
				if (!hasPair)
				{
					Assert.Empty(pairs);
					continue;
				}
				var pair = Assert.Single(pairs);
				// 8: the sector placed last
				var touched = pair.A.Concat(pair.B)
					.SelectMany(h => Neighbours(h, map))
					.Where(InSpaceSector)
					.Select(h => h.SectorNumber)
					.Distinct()
					.OrderBy(n => n);
				Assert.Equal(new[] { 2, 7, 8 }, touched);
			}
		}

		[Theory]
		[Trait("Rule", "LF-MAP-07")]
		[InlineData(MapShape.LostFleet3P, 3)]
		[InlineData(MapShape.LostFleet4P, 4)]
		public void NoTwoNeighbouringSpaceSectorHexesHoldTheSameStandardPlanetOnTheLargerBoards(MapShape shape, int players)
		{
			for (var i = 0; i < 500; i++)
			{
				var map = new MapService(players, shape).Map;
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

		[Theory]
		[Trait("Kind", "Other")]
		[InlineData(3, MapShape.Standard3P, 152)]
		[InlineData(4, MapShape.Standard4P, 190)]
		public void ABaseBoardOfThreeOrFourSeatsIsMadeAsBefore(int seats, MapShape shape, int hexes)
		{
			var map = RandomBoards.Board(seats, new GameOptions { GameName = "Base" }).Map;

			Assert.Equal(shape, map.Shape);
			Assert.Equal(hexes, map.Hexes.Count);
			Assert.All(map.Hexes, h => Assert.Equal(TileKind.SpaceSector, h.TileKind));
			Assert.All(map.Hexes, h => Assert.Null(h.Spaceship));
			Assert.DoesNotContain(map.Hexes, h => h.SectorId.StartsWith("I") || h.SectorId.EndsWith("a") || h.SectorId.EndsWith("b"));
			var positions = seats == 3 ? Standard3PSectors : Standard4PSectors;
			for (var n = 0; n < positions.Length; n++)
			{
				var sector = map.Hexes.Where(h => h.SectorNumber == n);
				Assert.Equal(SectorSpaces(positions[n]).OrderBy(p => p), Positions(sector));
			}
		}
	}
}
