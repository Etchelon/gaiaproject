using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace Rules.Test.Scenario
{
	/// <summary>
	/// A rule check that failed: what was checked (the player and the field, or the move), the expected and the actual
	/// value when there are any, and the moves played so far, so the failure can be replayed by reading it.
	/// </summary>
	public class RuleCheckException : Exception
	{
		public RuleCheckException(string message, IReadOnlyList<string> moves)
			: base(Compose(message, moves))
		{
		}

		public static RuleCheckException Mismatch<T>(string what, T expected, T actual, IReadOnlyList<string> moves)
		{
			return new RuleCheckException($"{what}: expected {Show(expected)}, actual {Show(actual)}", moves);
		}

		private static string Compose(string message, IReadOnlyList<string> moves)
		{
			if (moves.Count == 0)
			{
				return $"{message}\nNo move played yet.";
			}
			var lines = moves.Select((move, i) => $"  {i + 1}. {move}");
			return $"{message}\nMoves played:\n{string.Join("\n", lines)}";
		}

		private static string Show(object? value)
		{
			return value switch
			{
				null => "null",
				string text => $"\"{text}\"",
				IEnumerable items => $"[{string.Join(", ", items.Cast<object?>().Select(Show))}]",
				_ => value.ToString() ?? "",
			};
		}
	}
}
