using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace GaiaProject.Engine.Logic.FederationRules
{
	/// <summary>Groups: indexes into FederationProblem.Groups, ascending. Satellites: hex ids, ordinal order.</summary>
	public sealed record LegalFederation(IReadOnlyList<int> Groups, IReadOnlyList<string> Satellites, int PowerValue);

	/// <summary>Complete is false when the work limit stopped the search; Federations then holds what was found before.</summary>
	public sealed record FederationSearchResult(IReadOnlyList<LegalFederation> Federations, bool Complete);

	public enum FederationVerdict
	{
		Legal,
		NotConnected,
		NotEnoughPower,
		FewerSatellites,
		FewerBuildings,
	}

	/// <summary>Groups: the selected groups after closure (R5). MinimumSatellites: the fewest that connect them (R6); -1 when not connected, 0 when not enough power (not worked out).</summary>
	public sealed record FederationJudgement(FederationVerdict Verdict, IReadOnlyList<int> Groups, int PowerValue, int MinimumSatellites);

	/// <summary>
	/// The exact search for legal federations (spec R4 to R8) on an abstract hex graph.
	/// f(X), the fewest satellites that connect the groups X and the root while every other group may be walked through,
	/// comes from the Dreyfus-Wagner dynamic programme for node-weighted Steiner trees, a group or the root weighing 0
	/// and a space BIG + its rank among the spaces in ordinal order: the cheapest tree has the fewest satellites, then the
	/// lowest ranks, which is the connection kept. X is formable when a tree of f(X) satellites touches no group outside X:
	/// the cheapest tree when it does, else the same programme run for X alone without the groups outside X and the spaces next to them.
	/// </summary>
	public static class FederationSearch
	{
		/// <summary>Work steps; a search that uses them all takes about 250 ms on a development machine (Release build).</summary>
		public const int DefaultWorkLimit = 175_000_000;

		private const long Unreachable = long.MaxValue;

		/// <summary>
		/// The steps a table costs per set of terminals, taken before it is built: the tables hold some 25 bytes per set,
		/// so under the default limit a search never holds more than about 30 MB however many groups the player has.
		/// </summary>
		private const int StepsPerSet = 128;

		/// <summary>Every legal federation, ordered by satellites, power value, number of hexes, then the joined hex ids.</summary>
		public static FederationSearchResult Find(FederationProblem problem, int workLimit = DefaultWorkLimit)
		{
			var graph = new Graph(problem, Array.Empty<string>());
			var found = new List<LegalFederation>();
			var complete = true;
			try
			{
				Search(problem, graph, new Work(workLimit), found);
			}
			catch (WorkLimitReachedException)
			{
				complete = false;
			}
			var ordered = found
				.Select(federation => (federation, hexIds: federation.Groups
					.SelectMany(i => problem.Groups[i].HexIds)
					.Concat(federation.Satellites)
					.OrderBy(h => h, StringComparer.Ordinal)
					.ToList()))
				.OrderBy(f => f.federation.Satellites.Count)
				.ThenBy(f => f.federation.PowerValue)
				.ThenBy(f => f.hexIds.Count)
				.ThenBy(f => string.Join(",", f.hexIds), StringComparer.Ordinal)
				.Select(f => f.federation)
				.ToList();
			return new FederationSearchResult(ordered, complete);
		}

		/// <summary>
		/// Closes the selection (every group next to one of its hexes, its satellites or a root hex joins, repeatedly),
		/// then checks, in this order: connected, enough power, fewest satellites, no needless group.
		/// </summary>
		public static FederationJudgement Judge(
			FederationProblem problem,
			IReadOnlyCollection<int> selectedGroups,
			IReadOnlyCollection<string> satellites
		)
		{
			var satelliteIds = satellites.Distinct().ToList();
			var graph = new Graph(problem, satelliteIds);
			var (groups, hexIds) = Closure(problem, graph, selectedGroups, satelliteIds);
			var groupIndexes = graph.OriginalIndexes(groups);
			var power = graph.PowerOf(groups);
			if (!IsConnected(graph, hexIds))
			{
				return new FederationJudgement(FederationVerdict.NotConnected, groupIndexes, power, -1);
			}

			if (power < problem.NeededPower)
			{
				return new FederationJudgement(FederationVerdict.NotEnoughPower, groupIndexes, power, 0);
			}

			var terminals = graph.Terminals(groups);
			var work = new Work(long.MaxValue);
			var table = terminals.Length == 0
				? null
				: Table.Solve(graph, terminals, graph.Everywhere, graph.CostCap(satelliteIds.Count), work);
			var all = (1 << terminals.Length) - 1;
			var minimum = table == null ? 0 : graph.Satellites(table.CostAt(all));
			if (satelliteIds.Count > minimum)
			{
				return new FederationJudgement(FederationVerdict.FewerSatellites, groupIndexes, power, minimum);
			}

			var groupTerminals = terminals.Length - (graph.HasRoot ? 1 : 0);
			var rootBit = graph.HasRoot ? 1 << groupTerminals : 0;
			for (var part = 0; part < (1 << groupTerminals) - 1; part++)
			{
				if (part == 0 && !graph.HasRoot)
				{
					continue;
				}
				var subset = graph.GroupsAt(terminals, part);
				var cost = table.CostAt(part | rootBit);
				if (graph.PowerOf(subset) < problem.NeededPower || cost == Unreachable || graph.Satellites(cost) >= minimum)
				{
					continue;
				}
				if (Connection(graph, table, part | rootBit, subset, graph.Satellites(cost), work) != null)
				{
					return new FederationJudgement(FederationVerdict.FewerBuildings, groupIndexes, power, minimum);
				}
			}
			return new FederationJudgement(FederationVerdict.Legal, groupIndexes, power, minimum);
		}

		private static void Search(FederationProblem problem, Graph graph, Work work, List<LegalFederation> found)
		{
			var groupCount = graph.GroupCount;
			var terminals = graph.Terminals(graph.AllGroups);
			work.Take((1L << terminals.Length) * StepsPerSet);
			var maxSatellites = Math.Max(problem.MaxSatellites, 0);
			var table = Table.Solve(graph, terminals, graph.Everywhere, graph.CostCap(maxSatellites), work);

			// The terminals are the groups in internal order, then the root: a set of groups is its own terminal set.
			var rootBit = graph.HasRoot ? 1 << groupCount : 0;
			var setCount = 1 << groupCount;
			var power = new int[setCount];
			var satellites = new int[setCount];
			for (var set = 0; set < setCount; set++)
			{
				work.Take(1);
				if (set > 0)
				{
					var low = set & -set;
					power[set] = power[set ^ low] + graph.Power[BitOperations.TrailingZeroCount(low)];
				}
				var cost = set == 0 && !graph.HasRoot ? Unreachable : table.CostAt(set | rootBit);
				satellites[set] = cost == Unreachable || power[set] < problem.NeededPower ? -1 : graph.Satellites(cost);
			}

			// A set is dominated once it holds a formable set of enough power with fewer satellites (R8):
			// its formability is then never needed, by itself or for a superset.
			var dominated = new bool[setCount];
			for (var level = 0; level <= maxSatellites; level++)
			{
				var formed = new List<int>();
				for (var set = 0; set < setCount; set++)
				{
					work.Take(1);
					if (satellites[set] != level || dominated[set])
					{
						continue;
					}
					var groups = graph.GroupsAt(terminals, set);
					var tree = Connection(graph, table, set | rootBit, groups, level, work);
					if (tree == null)
					{
						continue;
					}
					formed.Add(set);
					found.Add(new LegalFederation(
						graph.OriginalIndexes(groups),
						tree.Select(node => graph.SpaceIds[node]).OrderBy(h => h, StringComparer.Ordinal).ToList(),
						power[set]
					));
				}
				if (formed.Count == 0)
				{
					continue;
				}
				foreach (var set in formed)
				{
					dominated[set] = true;
				}
				work.Take((long)groupCount * setCount);
				for (var bit = 1; bit < setCount; bit <<= 1)
				{
					for (var set = 0; set < setCount; set++)
					{
						if ((set & bit) != 0 && dominated[set ^ bit])
						{
							dominated[set] = true;
						}
					}
				}
			}
		}

		/// <summary>
		/// The kept connection of groups (and the root) with the given number of satellites that touches no other group,
		/// as the space nodes of its tree; null when there is none (the groups are not formable).
		/// </summary>
		private static List<int> Connection(Graph graph, Table table, int terminalSet, ulong groups, int satellites, Work work)
		{
			if (graph.HasRoot && (graph.Touch[graph.RootNode] & ~groups) != 0)
			{
				return null;
			}
			var tree = table.Tree(terminalSet, graph.NodeCount);
			if (!graph.IsClosed(tree, groups))
			{
				var inner = graph.Terminals(groups);
				work.Take((1L << inner.Length) * StepsPerSet);
				var innerTable = Table.Solve(graph, inner, graph.Within(groups), graph.CostCap(satellites), work);
				var all = (1 << inner.Length) - 1;
				if (innerTable.CostAt(all) == Unreachable)
				{
					return null;
				}
				tree = innerTable.Tree(all, graph.NodeCount);
			}
			return Enumerable.Range(0, graph.NodeCount).Where(node => tree[node] && graph.SpaceIds[node] != null).ToList();
		}

		private static (ulong Groups, HashSet<string> HexIds) Closure(
			FederationProblem problem,
			Graph graph,
			IReadOnlyCollection<int> selectedGroups,
			IReadOnlyList<string> satelliteIds
		)
		{
			var groups = 0UL;
			var hexIds = new HashSet<string>(problem.RootHexIds.Concat(satelliteIds));
			foreach (var index in selectedGroups)
			{
				var group = graph.InternalIndex[index];
				groups |= 1UL << group;
				hexIds.UnionWith(graph.GroupHexIds[group]);
			}
			bool added;
			do
			{
				added = false;
				for (var group = 0; group < graph.GroupCount; group++)
				{
					if ((groups & (1UL << group)) != 0 || !graph.GroupHexIds[group].Any(h => graph.HexNeighbours(h).Overlaps(hexIds)))
					{
						continue;
					}
					groups |= 1UL << group;
					hexIds.UnionWith(graph.GroupHexIds[group]);
					added = true;
				}
			}
			while (added);
			return (groups, hexIds);
		}

		private static bool IsConnected(Graph graph, HashSet<string> hexIds)
		{
			if (hexIds.Count == 0)
			{
				return true;
			}
			var reached = new HashSet<string> { hexIds.First() };
			var pending = new Queue<string>(reached);
			while (pending.TryDequeue(out var hexId))
			{
				foreach (var next in graph.HexNeighbours(hexId).Where(hexIds.Contains))
				{
					if (reached.Add(next))
					{
						pending.Enqueue(next);
					}
				}
			}
			return reached.Count == hexIds.Count;
		}

		/// <summary>
		/// The problem as nodes: one per group (internal order: by smallest hex id), then the root, then one per space
		/// in ordinal order, so that the answer does not depend on the order of the input.
		/// </summary>
		private sealed class Graph
		{
			public readonly int GroupCount;
			public readonly int RootNode = -1;
			public readonly int NodeCount;
			public readonly int[] InternalIndex;
			public readonly string[][] GroupHexIds;
			public readonly int[] Power;
			public readonly long[] Weight;
			public readonly int[][] Adjacent;
			/// <summary>For a space or the root: the groups next to it.</summary>
			public readonly ulong[] Touch;
			/// <summary>For a space: its hex id; null for the other nodes.</summary>
			public readonly string[] SpaceIds;
			public readonly bool[] Everywhere;
			private readonly int[] _originalIndex;
			private readonly long _big;
			private readonly Dictionary<string, int> _nodeOf = new();
			private readonly Dictionary<string, HashSet<string>> _hexNeighbours = new();

			/// <param name="extraSpaces">Hexes treated as spaces besides the problem's own (Judge's satellites).</param>
			public Graph(FederationProblem problem, IReadOnlyList<string> extraSpaces)
			{
				var groups = problem.Groups;
				if (groups.Count > 64)
				{
					throw new ArgumentException("A federation problem has at most 64 groups", nameof(problem));
				}
				GroupCount = groups.Count;
				_originalIndex = Enumerable.Range(0, GroupCount)
					.OrderBy(i => groups[i].HexIds.Count == 0 ? "" : groups[i].HexIds.Min(StringComparer.Ordinal), StringComparer.Ordinal)
					.ThenBy(i => i)
					.ToArray();
				InternalIndex = new int[GroupCount];
				GroupHexIds = new string[GroupCount][];
				Power = new int[GroupCount];
				for (var group = 0; group < GroupCount; group++)
				{
					var original = groups[_originalIndex[group]];
					InternalIndex[_originalIndex[group]] = group;
					GroupHexIds[group] = original.HexIds.ToArray();
					Power[group] = original.PowerValue;
					foreach (var hexId in original.HexIds)
					{
						Claim(hexId, group);
					}
				}
				var next = GroupCount;
				if (problem.RootHexIds.Count > 0)
				{
					RootNode = next++;
					foreach (var hexId in problem.RootHexIds)
					{
						Claim(hexId, RootNode);
					}
				}
				var spaceIds = problem.Spaces
					.Concat(extraSpaces.Where(h => !_nodeOf.ContainsKey(h)))
					.Distinct()
					.OrderBy(h => h, StringComparer.Ordinal)
					.ToList();
				NodeCount = next + spaceIds.Count;
				_big = (long)spaceIds.Count * spaceIds.Count + 1;
				Weight = new long[NodeCount];
				SpaceIds = new string[NodeCount];
				for (var rank = 0; rank < spaceIds.Count; rank++)
				{
					Claim(spaceIds[rank], next + rank);
					Weight[next + rank] = _big + rank;
					SpaceIds[next + rank] = spaceIds[rank];
				}

				foreach (var (hexId, neighbours) in problem.Neighbours)
				{
					foreach (var neighbour in neighbours)
					{
						AddHexNeighbour(hexId, neighbour);
						AddHexNeighbour(neighbour, hexId);
					}
				}
				var adjacent = Enumerable.Range(0, NodeCount).Select(_ => new HashSet<int>()).ToArray();
				Touch = new ulong[NodeCount];
				foreach (var (hexId, neighbours) in _hexNeighbours)
				{
					if (!_nodeOf.TryGetValue(hexId, out var node))
					{
						continue;
					}
					foreach (var neighbour in neighbours)
					{
						if (!_nodeOf.TryGetValue(neighbour, out var other) || other == node)
						{
							continue;
						}
						adjacent[node].Add(other);
						if (node >= GroupCount && other < GroupCount)
						{
							Touch[node] |= 1UL << other;
						}
					}
				}
				Adjacent = adjacent.Select(nodes => nodes.OrderBy(n => n).ToArray()).ToArray();
				Everywhere = Enumerable.Repeat(true, NodeCount).ToArray();
			}

			public bool HasRoot => RootNode >= 0;

			public ulong AllGroups => GroupCount == 64 ? ulong.MaxValue : (1UL << GroupCount) - 1;

			public int Satellites(long cost) => (int)(cost / _big);

			/// <summary>The highest cost of a tree with at most the given number of satellites.</summary>
			public long CostCap(int satellites) => (satellites + 1) * _big - 1;

			public IReadOnlySet<string> HexNeighbours(string hexId) =>
				_hexNeighbours.TryGetValue(hexId, out var neighbours) ? neighbours : new HashSet<string>();

			/// <summary>The nodes of the groups, in internal order, then the root.</summary>
			public int[] Terminals(ulong groups) =>
				Enumerable.Range(0, GroupCount)
					.Where(group => (groups & (1UL << group)) != 0)
					.Concat(HasRoot ? new[] { RootNode } : Array.Empty<int>())
					.ToArray();

			/// <summary>The groups among the given terminals that a terminal set names.</summary>
			public ulong GroupsAt(int[] terminals, int terminalSet)
			{
				var groups = 0UL;
				for (var i = 0; i < terminals.Length; i++)
				{
					if ((terminalSet & (1 << i)) != 0 && terminals[i] < GroupCount)
					{
						groups |= 1UL << terminals[i];
					}
				}
				return groups;
			}

			/// <summary>The nodes a connection of the groups may use without touching another group.</summary>
			public bool[] Within(ulong groups) =>
				Enumerable.Range(0, NodeCount)
					.Select(node => node < GroupCount ? (groups & (1UL << node)) != 0 : (Touch[node] & ~groups) == 0)
					.ToArray();

			/// <summary>Whether a tree holds no group outside the groups and touches none from a space or the root.</summary>
			public bool IsClosed(bool[] tree, ulong groups)
			{
				for (var node = 0; node < NodeCount; node++)
				{
					if (!tree[node])
					{
						continue;
					}
					if (node < GroupCount ? (groups & (1UL << node)) == 0 : (Touch[node] & ~groups) != 0)
					{
						return false;
					}
				}
				return true;
			}

			public IReadOnlyList<int> OriginalIndexes(ulong groups) =>
				Enumerable.Range(0, GroupCount)
					.Where(group => (groups & (1UL << group)) != 0)
					.Select(group => _originalIndex[group])
					.OrderBy(i => i)
					.ToList();

			public int PowerOf(ulong groups) =>
				Enumerable.Range(0, GroupCount).Where(group => (groups & (1UL << group)) != 0).Sum(group => Power[group]);

			private void Claim(string hexId, int node)
			{
				if (_nodeOf.TryGetValue(hexId, out var owner) && owner != node)
				{
					throw new ArgumentException($"Hex {hexId} is named twice in the federation problem");
				}
				_nodeOf[hexId] = node;
			}

			private void AddHexNeighbour(string hexId, string neighbour)
			{
				if (!_hexNeighbours.TryGetValue(hexId, out var neighbours))
				{
					neighbours = new HashSet<string>();
					_hexNeighbours[hexId] = neighbours;
				}
				neighbours.Add(neighbour);
			}
		}

		/// <summary>
		/// Dreyfus-Wagner over node weights: for every set of terminals and every node, the cheapest tree that spans the
		/// terminals and holds the node, with the step that built it, so the tree can be rebuilt.
		/// </summary>
		private sealed class Table
		{
			private readonly int[] _terminals;
			private readonly long[][] _cost;
			/// <summary>0: a terminal alone; above 0: the merge of that terminal set with the rest; below 0: -(node + 1) it was reached from.</summary>
			private readonly int[][] _from;

			private Table(int[] terminals, long[][] cost, int[][] from)
			{
				_terminals = terminals;
				_cost = cost;
				_from = from;
			}

			public static Table Solve(Graph graph, int[] terminals, bool[] allowed, long costCap, Work work)
			{
				var nodeCount = graph.NodeCount;
				var setCount = 1 << terminals.Length;
				var cost = new long[setCount][];
				var from = new int[setCount][];
				for (var set = 1; set < setCount; set++)
				{
					work.Take(1);
					long[] row = null;
					int[] rowFrom = null;
					var low = set & -set;
					var rest = set ^ low;
					if (rest == 0)
					{
						var node = terminals[BitOperations.TrailingZeroCount(low)];
						if (!allowed[node])
						{
							continue;
						}
						(row, rowFrom) = NewRow(nodeCount);
						row[node] = graph.Weight[node];
					}
					else
					{
						for (var part = (rest - 1) & rest; ; part = (part - 1) & rest)
						{
							var sub = low | part;
							work.Take(1);
							var left = cost[sub];
							var right = cost[set ^ sub];
							if (left != null && right != null)
							{
								work.Take(nodeCount);
								for (var node = 0; node < nodeCount; node++)
								{
									if (left[node] == Unreachable || right[node] == Unreachable)
									{
										continue;
									}
									var value = left[node] + right[node] - graph.Weight[node];
									if (value > costCap)
									{
										continue;
									}
									if (row == null)
									{
										(row, rowFrom) = NewRow(nodeCount);
									}
									if (value < row[node])
									{
										row[node] = value;
										rowFrom[node] = sub;
									}
								}
							}
							if (part == 0)
							{
								break;
							}
						}
						if (row == null)
						{
							continue;
						}
					}
					Relax(graph, allowed, row, rowFrom, costCap, work);
					cost[set] = row;
					from[set] = rowFrom;
				}
				return new Table(terminals, cost, from);
			}

			/// <summary>The cost of the cheapest tree spanning a terminal set.</summary>
			public long CostAt(int set) =>
				_cost[set] == null ? Unreachable : _cost[set][_terminals[BitOperations.TrailingZeroCount(set)]];

			/// <summary>The nodes of the cheapest tree spanning a terminal set.</summary>
			public bool[] Tree(int set, int nodeCount)
			{
				var tree = new bool[nodeCount];
				Collect(set, _terminals[BitOperations.TrailingZeroCount(set)], tree);
				return tree;
			}

			private void Collect(int set, int node, bool[] tree)
			{
				while (true)
				{
					tree[node] = true;
					var from = _from[set][node];
					if (from == 0)
					{
						return;
					}
					if (from < 0)
					{
						node = -from - 1;
						continue;
					}
					Collect(from, node, tree);
					set ^= from;
				}
			}

			private static (long[], int[]) NewRow(int nodeCount)
			{
				var row = new long[nodeCount];
				Array.Fill(row, Unreachable);
				return (row, new int[nodeCount]);
			}

			/// <summary>Dijkstra from every node of the row; ties are broken by node index, so every run is the same.</summary>
			private static void Relax(Graph graph, bool[] allowed, long[] row, int[] rowFrom, long costCap, Work work)
			{
				var queue = new PriorityQueue<int, (long, int)>();
				for (var node = 0; node < row.Length; node++)
				{
					if (row[node] != Unreachable)
					{
						queue.Enqueue(node, (row[node], node));
					}
				}
				while (queue.TryDequeue(out var node, out var priority))
				{
					if (priority.Item1 != row[node])
					{
						continue;
					}
					work.Take(1 + graph.Adjacent[node].Length);
					foreach (var next in graph.Adjacent[node])
					{
						var value = row[node] + graph.Weight[next];
						if (!allowed[next] || value > costCap || value >= row[next])
						{
							continue;
						}
						row[next] = value;
						rowFrom[next] = -(node + 1);
						queue.Enqueue(next, (value, next));
					}
				}
			}
		}

		private sealed class Work
		{
			private long _left;

			public Work(long limit)
			{
				_left = limit;
			}

			public void Take(long steps)
			{
				_left -= steps;
				if (_left < 0)
				{
					throw new WorkLimitReachedException();
				}
			}
		}

		private sealed class WorkLimitReachedException : Exception { }
	}
}
