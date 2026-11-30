using System;
using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Logic.FederationRules;

namespace Engine.Test.Logic.FederationRules
{
	/// <summary>
	/// A builder for small federation problems, so the tests read as pictures:
	/// new HexGraph().Group("A", 4, "a").Group("B", 3, "b").Space("s").Link("a", "s").Link("s", "b").Problem(neededPower: 7, maxSatellites: 5)
	/// </summary>
	internal sealed class HexGraph
	{
		private readonly List<(string Name, int Power, string[] HexIds)> _groups = new();
		private readonly List<string> _root = new();
		private readonly List<string> _spaces = new();
		private readonly Dictionary<string, List<string>> _links = new();

		/// <summary>Hexes of one group are linked to each other in the order given; a hex that was a space stops being one.</summary>
		public HexGraph Group(string name, int power, params string[] hexIds)
		{
			_groups.Add((name, power, hexIds));
			_spaces.RemoveAll(hexIds.Contains);
			for (var i = 1; i < hexIds.Length; i++)
			{
				Link(hexIds[i - 1], hexIds[i]);
			}
			return this;
		}

		public HexGraph Root(params string[] hexIds)
		{
			_root.AddRange(hexIds);
			_spaces.RemoveAll(hexIds.Contains);
			return this;
		}

		public HexGraph Space(params string[] hexIds)
		{
			foreach (var hexId in hexIds.Where(h => !_spaces.Contains(h)))
			{
				_spaces.Add(hexId);
			}
			return this;
		}

		/// <summary>Both ways.</summary>
		public HexGraph Link(string a, string b)
		{
			AddLink(a, b);
			AddLink(b, a);
			return this;
		}

		/// <summary>Links each hex to the next; unknown ids become spaces.</summary>
		public HexGraph Path(params string[] hexIds)
		{
			foreach (var hexId in hexIds.Where(h => !IsKnown(h)))
			{
				Space(hexId);
			}
			for (var i = 1; i < hexIds.Length; i++)
			{
				Link(hexIds[i - 1], hexIds[i]);
			}
			return this;
		}

		public FederationProblem Problem(int neededPower = 7, int maxSatellites = 10)
		{
			var hexIds = _groups.SelectMany(g => g.HexIds).Concat(_root).Concat(_spaces).Distinct();
			return new FederationProblem
			{
				Groups = _groups.Select(g => new FederationGroup(g.HexIds, g.Power)).ToList(),
				RootHexIds = _root.ToList(),
				Spaces = _spaces.ToList(),
				Neighbours = hexIds.ToDictionary(
					h => h,
					h => (IReadOnlyList<string>)(_links.TryGetValue(h, out var linked) ? linked.ToList() : new List<string>())
				),
				NeededPower = neededPower,
				MaxSatellites = maxSatellites,
			};
		}

		public int IndexOf(string groupName) => _groups.FindIndex(g => g.Name == groupName);

		/// <summary>"A+B:s" style text of a federation: group names joined by +, a colon, satellites joined by commas.</summary>
		public string Describe(LegalFederation federation) =>
			string.Join("+", federation.Groups.Select(i => _groups[i].Name)) + ":" + string.Join(",", federation.Satellites);

		/// <summary>A hexagon of hexes of the given radius with ids "q,r", neighbours by axial coordinates, all spaces.</summary>
		public static HexGraph Hexagon(int radius)
		{
			var graph = new HexGraph();
			var directions = new[] { (1, 0), (1, -1), (0, -1), (-1, 0), (-1, 1), (0, 1) };
			for (var q = -radius; q <= radius; q++)
			{
				for (var r = -radius; r <= radius; r++)
				{
					if (Math.Abs(q + r) > radius)
					{
						continue;
					}
					graph.Space($"{q},{r}");
					foreach (var (dq, dr) in directions)
					{
						var (nq, nr) = (q + dq, r + dr);
						if (Math.Abs(nq) <= radius && Math.Abs(nr) <= radius && Math.Abs(nq + nr) <= radius)
						{
							graph.AddLink($"{q},{r}", $"{nq},{nr}");
						}
					}
				}
			}
			return graph;
		}

		private bool IsKnown(string hexId) =>
			_spaces.Contains(hexId) || _root.Contains(hexId) || _groups.Any(g => g.HexIds.Contains(hexId));

		private void AddLink(string from, string to)
		{
			if (!_links.TryGetValue(from, out var linked))
			{
				linked = new List<string>();
				_links[from] = linked;
			}
			if (!linked.Contains(to))
			{
				linked.Add(to);
			}
		}
	}
}
