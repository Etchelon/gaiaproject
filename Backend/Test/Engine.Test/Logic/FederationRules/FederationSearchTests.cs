using System;
using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Logic.FederationRules;
using Xunit;

namespace Engine.Test.Logic.FederationRules
{
	public class FederationSearchTests
	{
		[Fact]
		public void ASingleGroupWithEnoughPowerNeedsNoSatellite()
		{
			foreach (var power in new[] { 7, 11 })
			{
				var graph = new HexGraph().Group("A", power, "a");
				Assert.Equal(new[] { "A:" }, Describe(graph, graph.Problem()));
			}
		}

		[Fact]
		public void TooLittlePowerGivesNothing()
		{
			var graph = new HexGraph().Group("A", 3, "a").Group("B", 3, "b").Path("a", "s", "b");

			var result = FederationSearch.Find(graph.Problem());

			Assert.Empty(result.Federations);
			Assert.True(result.Complete);
		}

		[Fact]
		public void TwoGroupsASpaceApartAreJoinedByOneSatellite()
		{
			var graph = new HexGraph().Group("A", 4, "a").Group("B", 3, "b").Path("a", "s", "b");

			var federation = Assert.Single(FederationSearch.Find(graph.Problem()).Federations);

			Assert.Equal("A+B:s", graph.Describe(federation));
			Assert.Equal(7, federation.PowerValue);
		}

		[Fact]
		public void TheShortestConnectionIsTheOnlyOne()
		{
			var graph = new HexGraph().Group("A", 4, "a").Group("B", 3, "b").Path("a", "s", "b").Path("a", "t1", "t2", "b");
			var problem = graph.Problem();

			Assert.Equal(new[] { "A+B:s" }, Describe(graph, problem));
			var judgement = FederationSearch.Judge(problem, Groups(graph, "A", "B"), new[] { "t1", "t2" });
			Assert.Equal(FederationVerdict.FewerSatellites, judgement.Verdict);
			Assert.Equal(1, judgement.MinimumSatellites);
		}

		/// <summary>RB p.14: the mine and its satellite are "not allowed".</summary>
		[Fact]
		public void ANeedlessGroupWithItsSatelliteIsRefused()
		{
			var graph = new HexGraph()
				.Group("AB", 5, "a", "b")
				.Group("C", 2, "c")
				.Group("D", 1, "d")
				.Path("b", "s", "c")
				.Path("a", "t", "d");
			var problem = graph.Problem();

			Assert.Equal(new[] { "AB+C:s" }, Describe(graph, problem));
			var judgement = FederationSearch.Judge(problem, Groups(graph, "AB", "C", "D"), new[] { "s", "t" });
			Assert.Equal(FederationVerdict.FewerBuildings, judgement.Verdict);
		}

		/// <summary>RB p.14: the red and the blue possibilities are both allowed.</summary>
		[Fact]
		public void MorePlanetsForTheSameSatellitesAreAllowed()
		{
			var graph = new HexGraph()
				.Group("PT", 5, "p", "t")
				.Group("T2", 2, "u")
				.Group("M", 1, "m")
				.Path("t", "b1", "b2", "u")
				.Path("t", "r1", "r2", "u")
				.Link("r1", "m");

			var federations = FederationSearch.Find(graph.Problem()).Federations;

			Assert.Equal(new[] { "PT+T2:b1,b2", "PT+T2+M:r1,r2" }, federations.Select(graph.Describe));
			Assert.Equal(new[] { 7, 8 }, federations.Select(f => f.PowerValue));
		}

		/// <summary>The owner's example: a mine of the player touches the shortest line of satellites and joins.</summary>
		[Fact]
		public void AnOwnPlanetOnTheShortestWayJoins()
		{
			var graph = new HexGraph()
				.Group("P", 4, "p")
				.Group("C", 4, "c")
				.Group("M", 1, "m")
				.Path("p", "s1", "s2", "c")
				.Link("s1", "m")
				.Path("p", "t1", "t2", "t3", "c");
			var problem = graph.Problem();

			var federation = Assert.Single(FederationSearch.Find(problem).Federations);
			Assert.Equal("P+C+M:s1,s2", graph.Describe(federation));
			Assert.Equal(9, federation.PowerValue);

			var detour = FederationSearch.Judge(problem, Groups(graph, "P", "C"), new[] { "t1", "t2", "t3" });
			Assert.Equal(FederationVerdict.FewerSatellites, detour.Verdict);
			Assert.Equal(2, detour.MinimumSatellites);

			var straight = FederationSearch.Judge(problem, Groups(graph, "P", "C"), new[] { "s1", "s2" });
			Assert.Equal(FederationVerdict.Legal, straight.Verdict);
			Assert.Equal(Groups(graph, "P", "C", "M"), straight.Groups);
			Assert.Equal(9, straight.PowerValue);
		}

		[Fact]
		public void ThreeGroupsOfFourGiveThreePairs()
		{
			var graph = ThreePairs();
			var problem = graph.Problem();

			Assert.Equal(new[] { "A+B:x", "A+C:z", "B+C:y" }, Describe(graph, problem));
			var judgement = FederationSearch.Judge(problem, Groups(graph, "A", "B", "C"), new[] { "x", "y" });
			Assert.Equal(FederationVerdict.FewerBuildings, judgement.Verdict);
		}

		[Fact]
		public void OneFederationPerSetOfGroups()
		{
			var graph = new HexGraph().Group("A", 4, "a").Group("B", 3, "b").Path("a", "s1", "b").Path("a", "s2", "b");

			var federation = Assert.Single(FederationSearch.Find(graph.Problem()).Federations);

			Assert.Single(federation.Satellites);
		}

		[Fact]
		public void TheSameAnswerWhateverTheOrderOfTheInput()
		{
			var links = new[] { ("a", "x"), ("x", "b"), ("b", "y"), ("y", "c"), ("a", "z"), ("z", "c") };
			var forward = new HexGraph().Group("A", 4, "a").Group("B", 4, "b").Group("C", 4, "c").Space("x", "y", "z");
			foreach (var (from, to) in links)
			{
				forward.Link(from, to);
			}
			var backward = new HexGraph().Group("A", 4, "a").Group("B", 4, "b").Group("C", 4, "c").Space("z", "y", "x");
			foreach (var (from, to) in links.Reverse())
			{
				backward.Link(to, from);
			}

			Assert.Equal(Describe(forward, forward.Problem()), Describe(backward, backward.Problem()));
		}

		[Fact]
		public void FederationsAreOrderedBySatellitesThenPowerThenHexes()
		{
			var graph = new HexGraph()
				.Group("A", 7, "a")
				.Group("B", 4, "b")
				.Group("C", 3, "c")
				.Path("b", "s", "c")
				.Group("D", 5, "d")
				.Group("E", 3, "e")
				.Path("d", "u", "e");

			Assert.Equal(new[] { "A:", "B+C:s", "D+E:u" }, Describe(graph, graph.Problem()));
		}

		[Fact]
		public void NothingAboveTheSatellitesThePlayerCanPayFor()
		{
			var graph = new HexGraph().Group("A", 4, "a").Group("B", 3, "b").Path("a", "s1", "s2", "b");
			var problem = graph.Problem(maxSatellites: 1);

			Assert.Empty(FederationSearch.Find(problem).Federations);
			var judgement = FederationSearch.Judge(problem, Groups(graph, "A", "B"), new[] { "s1", "s2" });
			Assert.Equal(FederationVerdict.Legal, judgement.Verdict);
		}

		[Fact]
		public void AStraySatelliteIsNotConnected()
		{
			var graph = new HexGraph().Group("A", 4, "a").Group("B", 3, "b").Path("a", "s", "b").Space("z");

			var judgement = FederationSearch.Judge(graph.Problem(), Groups(graph, "A", "B"), new[] { "s", "z" });

			Assert.Equal(FederationVerdict.NotConnected, judgement.Verdict);
			Assert.Equal(-1, judgement.MinimumSatellites);
		}

		[Fact]
		public void TheIvitsExpandTheirFederation()
		{
			var graph = new HexGraph().Root("r").Group("A", 3, "a").Path("r", "s", "a").Group("B", 4, "b");

			var federation = Assert.Single(FederationSearch.Find(graph.Problem(neededPower: 3)).Federations);

			Assert.Equal(Groups(graph, "A"), federation.Groups);
			Assert.Equal(new[] { "s" }, federation.Satellites);
			Assert.Equal(3, federation.PowerValue);
		}

		[Fact]
		public void AnExpansionThatNeedsNoPowerMayAddNothing()
		{
			var graph = new HexGraph().Root("r").Group("A", 3, "a").Path("r", "s", "a").Group("G", 1, "g").Link("r", "g");
			var problem = graph.Problem(neededPower: 0);

			var federation = Assert.Single(FederationSearch.Find(problem).Federations);
			Assert.Equal(Groups(graph, "G"), federation.Groups);
			Assert.Empty(federation.Satellites);

			var nothing = FederationSearch.Judge(problem, Array.Empty<int>(), Array.Empty<string>());
			Assert.Equal(FederationVerdict.Legal, nothing.Verdict);
			Assert.Equal(Groups(graph, "G"), nothing.Groups);

			var withA = FederationSearch.Judge(problem, Groups(graph, "A"), new[] { "s" });
			Assert.Equal(FederationVerdict.FewerBuildings, withA.Verdict);
		}

		[Fact]
		public void ATinyWorkLimitStopsTheSearch()
		{
			var result = FederationSearch.Find(ThreePairs().Problem(), workLimit: 1);

			Assert.False(result.Complete);
		}

		[Fact]
		public void ALateGamePositionIsSearchedWithinTheWorkLimit()
		{
			var problem = LateGame(groupCount: 12).Problem(maxSatellites: 8);

			Assert.True(FederationSearch.Find(problem).Complete);
			Assert.True(FederationSearch.Find(problem, FederationSearch.DefaultWorkLimit / 4).Complete);
		}

		/// <summary>Hexagon(7), 169 hexes, with single-hex groups of power 1 to 3 at least two hexes apart, at fixed places.</summary>
		internal static HexGraph LateGame(int groupCount)
		{
			var random = new Random(7);
			var graph = HexGraph.Hexagon(7);
			var hexIds = graph.Problem().Neighbours.Keys.OrderBy(h => h, StringComparer.Ordinal).ToList();
			var placed = new List<(int Q, int R)>();
			while (placed.Count < groupCount)
			{
				var hexId = hexIds[random.Next(hexIds.Count)];
				var coordinates = hexId.Split(',').Select(int.Parse).ToArray();
				var (q, r) = (coordinates[0], coordinates[1]);
				if (placed.Any(p => (Math.Abs(p.Q - q) + Math.Abs(p.R - r) + Math.Abs(p.Q + p.R - q - r)) / 2 < 2))
				{
					continue;
				}
				placed.Add((q, r));
				graph.Group($"G{placed.Count}", random.Next(1, 4), hexId);
			}
			return graph;
		}

		private static HexGraph ThreePairs() =>
			new HexGraph()
				.Group("A", 4, "a")
				.Group("B", 4, "b")
				.Group("C", 4, "c")
				.Path("a", "x", "b")
				.Path("b", "y", "c")
				.Path("a", "z", "c");

		private static IReadOnlyList<string> Describe(HexGraph graph, FederationProblem problem) =>
			FederationSearch.Find(problem).Federations.Select(graph.Describe).ToList();

		private static IReadOnlyList<int> Groups(HexGraph graph, params string[] names) =>
			names.Select(graph.IndexOf).OrderBy(i => i).ToList();
	}
}
