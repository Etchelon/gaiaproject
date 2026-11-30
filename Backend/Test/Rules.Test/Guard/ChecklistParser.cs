using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Rules.Test.Guard
{
	public record ChecklistRow(string Id, string Rule, string Source, string Status);

	/// <summary>
	/// Reads CHECKLIST.md: one table per chapter, columns `| Id | Rule | Source | Status |`.
	/// </summary>
	public static class ChecklistParser
	{
		public static readonly IReadOnlyList<string> Statuses = new[] { "tested", "known-bug", "not-implemented", "todo" };

		private static readonly Regex IdFormat = new(@"^[A-Z]+(-[A-Z]+)*-\d{2}$");

		public static IReadOnlyList<ChecklistRow> Parse(string markdown)
		{
			var rows = new List<ChecklistRow>();
			var inChecklistTable = false;
			foreach (var raw in markdown.Split('\n'))
			{
				var line = raw.Trim();
				if (line.StartsWith("#"))
				{
					inChecklistTable = false;
					continue;
				}
				if (!line.StartsWith("|"))
				{
					continue;
				}

				var cells = line.Trim('|').Split('|').Select(c => c.Trim()).ToArray();
				if (cells.Length == 4 && cells[0] == "Id" && cells[1] == "Rule" && cells[2] == "Source" && cells[3] == "Status")
				{
					inChecklistTable = true;
					continue;
				}
				if (!inChecklistTable || cells.All(c => c.Length > 0 && c.All(ch => ch == '-' || ch == ':')))
				{
					continue;
				}
				if (cells.Length != 4)
				{
					throw new FormatException($"Checklist row has {cells.Length} columns instead of 4: {line}");
				}

				var row = new ChecklistRow(cells[0], cells[1], cells[2], cells[3]);
				if (!IdFormat.IsMatch(row.Id))
				{
					throw new FormatException($"Checklist id '{row.Id}' is not of the form PREFIX-NN");
				}
				if (!Statuses.Contains(row.Status))
				{
					throw new FormatException($"Checklist row {row.Id} has the unknown status '{row.Status}' (use {string.Join(", ", Statuses)})");
				}
				if (rows.Any(r => r.Id == row.Id))
				{
					throw new FormatException($"Checklist id {row.Id} appears twice");
				}
				rows.Add(row);
			}
			return rows;
		}
	}
}
