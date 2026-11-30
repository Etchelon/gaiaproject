using System;
using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Model.Board;

namespace Rules.Test.Scenario
{
	/// <summary>
	/// Reads the shape of a map as the rulebook draws it: which sector tiles it uses, how they are laid out and which hexes
	/// touch. Hexes of a column are two rows apart, so a hex touches the hexes 2 rows above and below it and the hexes 1
	/// row above and below it in the columns either side.
	/// </summary>
	public static class BoardShape
	{
		// Sector centres of one row of tiles differ by at most two rows; rows of tiles are about seven rows apart
		private const double SameRowOfTiles = 3;

		/// <summary>The sector tiles of the map by number, as "1,2,3,4,5outlined,6outlined,7outlined".</summary>
		public static string Sectors(Map map)
		{
			return string.Join(",", map.Hexes.Select(h => h.SectorId).Distinct().OrderBy(Number).ThenBy(id => id, StringComparer.Ordinal));
		}

		/// <summary>The sector tiles in rows, top to bottom and left to right: "1 5outlined / 2 3 6outlined / 4 7outlined".</summary>
		public static string Layout(Map map)
		{
			var rows = new List<List<(string Id, double Row, double Column)>>();
			foreach (var sector in Centres(map).OrderBy(c => c.Row))
			{
				var last = rows.LastOrDefault();
				if (last == null || sector.Row - last[0].Row > SameRowOfTiles)
				{
					rows.Add(new List<(string, double, double)> { sector });
				}
				else
				{
					last.Add(sector);
				}
			}
			return string.Join(" / ", rows.Select(row => string.Join(" ", row.OrderBy(s => s.Column).Select(s => s.Id))));
		}

		/// <summary>The places of the sector tiles, whichever tile is in each: the outline of the board.</summary>
		public static string Outline(Map map)
		{
			return string.Join(" ", Centres(map).Select(c => $"({c.Row:0.#},{c.Column:0.#})").OrderBy(p => p, StringComparer.Ordinal));
		}

		/// <summary>Every pair of hexes that touch, each pair once.</summary>
		public static IEnumerable<(Hex A, Hex B)> TouchingHexes(Map map)
		{
			var byPosition = map.Hexes.ToDictionary(h => (h.Row, h.Column));
			foreach (var hex in map.Hexes)
			{
				// Below and to the right only, so that each pair comes once
				foreach (var (row, column) in new[] { (hex.Row + 2, hex.Column), (hex.Row + 1, hex.Column - 1), (hex.Row + 1, hex.Column + 1) })
				{
					if (byPosition.TryGetValue((row, column), out var other))
					{
						yield return (hex, other);
					}
				}
			}
		}

		/// <summary>The rotation of every sector tile, as "1:0 2:3 ...".</summary>
		public static string Rotations(Map map)
		{
			return string.Join(" ", map.Hexes
				.GroupBy(h => h.SectorId)
				.OrderBy(s => Number(s.Key))
				.Select(s => $"{s.Key}:{s.First().SectorRotation}"));
		}

		private static IEnumerable<(string Id, double Row, double Column)> Centres(Map map)
		{
			return map.Hexes
				.GroupBy(h => h.SectorId)
				.Select(s => (s.Key, s.Average(h => (double)h.Row), s.Average(h => (double)h.Column)));
		}

		private static int Number(string sectorId)
		{
			return int.Parse(new string(sectorId.TakeWhile(char.IsDigit).ToArray()));
		}
	}
}
