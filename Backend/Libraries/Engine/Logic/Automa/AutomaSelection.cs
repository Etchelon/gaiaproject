using System;
using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Logic.Board.Map;
using GaiaProject.Engine.Model.Board;

namespace GaiaProject.Engine.Logic.Automa
{
	public static class AutomaSelection
	{
		public static int Distance(Hex a, Hex b) => MapService.Distance(a, b);

		// Columns left to right, each from the bottom up.
		public static IReadOnlyList<Hex> BoardOrder(IEnumerable<Hex> hexes) =>
			hexes.OrderBy(h => h.Column).ThenByDescending(h => h.Row).ToList();

		public static Hex Directional(IReadOnlyList<Hex> candidates, AutomaDirection direction) =>
			direction == AutomaDirection.Right ? candidates[0] : candidates[candidates.Count - 1];

		public static int NumberedIndex(int count, int number, AutomaDirection direction)
		{
			if (count == 0)
			{
				return -1;
			}
			var fromStart = (number - 1) % count;
			return direction == AutomaDirection.Right ? fromStart : count - 1 - fromStart;
		}

		public static IReadOnlyList<T> Prefer<T>(IReadOnlyList<T> candidates, Func<T, bool> preferred)
		{
			var kept = candidates.Where(preferred).ToList();
			return kept.Count > 0 ? kept : candidates;
		}

		public static IReadOnlyList<T> Fewest<T>(IReadOnlyList<T> candidates, Func<T, int?> key)
		{
			var keys = candidates.Select(key).Where(k => k.HasValue).ToList();
			if (keys.Count == 0)
			{
				return candidates;
			}
			var min = keys.Min();
			return candidates.Where(c => key(c) == min).ToList();
		}

		public static IReadOnlyList<T> Most<T>(IReadOnlyList<T> candidates, Func<T, int?> key)
		{
			var keys = candidates.Select(key).Where(k => k.HasValue).ToList();
			if (keys.Count == 0)
			{
				return candidates;
			}
			var max = keys.Max();
			return candidates.Where(c => key(c) == max).ToList();
		}
	}
}
