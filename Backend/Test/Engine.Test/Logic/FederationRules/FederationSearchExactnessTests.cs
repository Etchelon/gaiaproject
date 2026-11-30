using System;
using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Logic.FederationRules;
using Xunit;

namespace Engine.Test.Logic.FederationRules
{
	/// <summary>
	/// Find against a brute force written from the definitions, sharing no code with FederationSearch: every set of at
	/// most MaxSatellites spaces, with the groups it touches, gives the connections; f, formable and legal follow.
	/// </summary>
	public class FederationSearchExactnessTests
	{
		private const int MaxSatellites = 5;

		[Fact]
		public void FindAgreesWithBruteForce()
		{
			for (var seed = 1; seed <= 200; seed++)
			{
				var problem = RandomProblem(seed);
				var board = new Board(problem);

				var result = FederationSearch.Find(problem);

				Assert.True(result.Complete, $"seed {seed}: the search did not finish");
				var expected = board.LegalFederations();
				var found = result.Federations.Select(f => (board.GroupSet(f.Groups), f.Satellites.Count)).ToHashSet();
				Assert.True(
					expected.SetEquals(found),
					$"seed {seed}: expected {Text(expected)}, found {Text(found)}"
				);
				foreach (var federation in result.Federations)
				{
					Assert.True(board.IsClosedConnection(federation), $"seed {seed}: {Text(new[] { (board.GroupSet(federation.Groups), federation.Satellites.Count) })} with {string.Join(",", federation.Satellites)}");
					var judgement = FederationSearch.Judge(problem, federation.Groups, federation.Satellites);
					Assert.True(judgement.Verdict == FederationVerdict.Legal, $"seed {seed}: a found federation is judged {judgement.Verdict}");
					Assert.Equal(federation.Groups, judgement.Groups);
				}
			}
		}

		/// <summary>
		/// Hexagon(2) with 3 to 5 groups of one or two hexes and power 1 to 4, never next to each other; on even seeds one
		/// more hex is the root and the needed power is 3.
		/// </summary>
		private static FederationProblem RandomProblem(int seed)
		{
			var random = new Random(seed);
			var graph = HexGraph.Hexagon(2);
			var neighbours = graph.Problem().Neighbours;
			var hexIds = neighbours.Keys.OrderBy(h => h, StringComparer.Ordinal).ToList();
			var withRoot = seed % 2 == 0;
			var root = withRoot ? hexIds[random.Next(hexIds.Count)] : null;
			var groupHexIds = new HashSet<string>();
			var groupCount = random.Next(3, 6);
			for (var (placed, attempts) = (0, 0); placed < groupCount && attempts < 1000; attempts++)
			{
				var first = hexIds[random.Next(hexIds.Count)];
				var hexes = new List<string> { first };
				if (random.Next(2) == 1)
				{
					var options = neighbours[first].OrderBy(h => h, StringComparer.Ordinal).ToList();
					hexes.Add(options[random.Next(options.Count)]);
				}
				if (hexes.Any(h => h == root || groupHexIds.Contains(h) || neighbours[h].Any(groupHexIds.Contains)))
				{
					continue;
				}
				graph.Group($"G{placed}", random.Next(1, 5), hexes.ToArray());
				groupHexIds.UnionWith(hexes);
				placed++;
			}
			if (withRoot)
			{
				graph.Root(root);
			}
			return graph.Problem(neededPower: withRoot ? 3 : 7, maxSatellites: MaxSatellites);
		}

		private static string Text(IEnumerable<(int Groups, int Satellites)> federations) =>
			"[" + string.Join(" ", federations.OrderBy(f => f.Groups).ThenBy(f => f.Satellites).Select(f => $"{f.Groups}:{f.Satellites}")) + "]";

		/// <summary>The problem on bit masks: hexes, groups and sets of groups.</summary>
		private sealed class Board
		{
			private const int Infinite = int.MaxValue;
			private readonly FederationProblem _problem;
			private readonly Dictionary<string, int> _index;
			private readonly ulong[] _neighbours;
			private readonly ulong[] _groupHexes;
			private readonly int[] _power;
			private readonly ulong _root;
			private readonly int[] _spaces;

			public Board(FederationProblem problem)
			{
				_problem = problem;
				var hexIds = problem.Neighbours.Keys.ToList();
				_index = hexIds.Select((h, i) => (h, i)).ToDictionary(x => x.h, x => x.i);
				_neighbours = hexIds.Select(h => problem.Neighbours[h].Aggregate(0UL, (mask, n) => mask | Bit(n))).ToArray();
				_groupHexes = problem.Groups.Select(g => Mask(g.HexIds)).ToArray();
				_power = Enumerable.Range(0, 1 << problem.Groups.Count)
					.Select(set => Enumerable.Range(0, problem.Groups.Count).Where(g => (set & (1 << g)) != 0).Sum(g => problem.Groups[g].PowerValue))
					.ToArray();
				_root = Mask(problem.RootHexIds);
				_spaces = problem.Spaces.Select(h => _index[h]).ToArray();
			}

			private bool HasRoot => _root != 0;

			private int SetCount => 1 << _problem.Groups.Count;

			public int GroupSet(IEnumerable<int> groups) => groups.Aggregate(0, (set, g) => set | (1 << g));

			public HashSet<(int, int)> LegalFederations()
			{
				// f[X]: fewest spaces of a connection of X and the root, other groups free.
				// closed[X]: fewest spaces of a connection of exactly X and the root that touches no other group.
				var f = Enumerable.Repeat(Infinite, SetCount).ToArray();
				var closed = Enumerable.Repeat(Infinite, SetCount).ToArray();
				foreach (var satellites in SpaceSets(0, 0UL, 0))
				{
					var count = CountBits(satellites);
					var touched = Touched(satellites | _root);
					var candidates = Subsets(touched).ToList();
					if (satellites == 0 && !HasRoot)
					{
						candidates.AddRange(Enumerable.Range(0, _problem.Groups.Count).Select(g => 1 << g));
					}
					foreach (var groups in candidates.Distinct())
					{
						var hexes = satellites | _root | Hexes(groups);
						if (hexes == 0 || !IsConnected(hexes))
						{
							continue;
						}
						foreach (var subset in Subsets(groups))
						{
							f[subset] = Math.Min(f[subset], count);
						}
						if ((touched & ~groups) == 0)
						{
							closed[groups] = Math.Min(closed[groups], count);
						}
					}
				}

				bool Formable(int set) =>
					(set != 0 || HasRoot) && _power[set] >= _problem.NeededPower && f[set] <= MaxSatellites && closed[set] == f[set];
				return Enumerable.Range(0, SetCount)
					.Where(Formable)
					.Where(set => !Subsets(set).Any(subset => subset != set && Formable(subset) && f[subset] < f[set]))
					.Select(set => (set, f[set]))
					.ToHashSet();
			}

			/// <summary>The groups, root and satellites form one connected set, and no satellite or root hex touches another group.</summary>
			public bool IsClosedConnection(LegalFederation federation)
			{
				var groups = GroupSet(federation.Groups);
				var satellites = Mask(federation.Satellites);
				return federation.Satellites.All(_problem.Spaces.Contains)
					&& IsConnected(satellites | _root | Hexes(groups))
					&& (Touched(satellites | _root) & ~groups) == 0
					&& federation.PowerValue == _power[groups];
			}

			private IEnumerable<ulong> SpaceSets(int from, ulong chosen, int count)
			{
				yield return chosen;
				if (count == MaxSatellites)
				{
					yield break;
				}
				for (var i = from; i < _spaces.Length; i++)
				{
					foreach (var set in SpaceSets(i + 1, chosen | (1UL << _spaces[i]), count + 1))
					{
						yield return set;
					}
				}
			}

			private int Touched(ulong hexes)
			{
				var around = 0UL;
				for (var i = 0; i < _neighbours.Length; i++)
				{
					if ((hexes & (1UL << i)) != 0)
					{
						around |= _neighbours[i];
					}
				}
				return Enumerable.Range(0, _groupHexes.Length).Where(g => (_groupHexes[g] & around) != 0).Aggregate(0, (set, g) => set | (1 << g));
			}

			private ulong Hexes(int groups) =>
				Enumerable.Range(0, _groupHexes.Length).Where(g => (groups & (1 << g)) != 0).Aggregate(0UL, (mask, g) => mask | _groupHexes[g]);

			private bool IsConnected(ulong hexes)
			{
				var reached = hexes & (~hexes + 1);
				while (true)
				{
					var next = reached;
					for (var i = 0; i < _neighbours.Length; i++)
					{
						if ((reached & (1UL << i)) != 0)
						{
							next |= _neighbours[i] & hexes;
						}
					}
					if (next == reached)
					{
						return reached == hexes;
					}
					reached = next;
				}
			}

			private static IEnumerable<int> Subsets(int set)
			{
				for (var subset = set; ; subset = (subset - 1) & set)
				{
					yield return subset;
					if (subset == 0)
					{
						yield break;
					}
				}
			}

			private static int CountBits(ulong mask) => System.Numerics.BitOperations.PopCount(mask);

			private ulong Bit(string hexId) => _index.TryGetValue(hexId, out var i) ? 1UL << i : 0UL;

			private ulong Mask(IEnumerable<string> hexIds) => hexIds.Aggregate(0UL, (mask, h) => mask | Bit(h));
		}
	}
}
