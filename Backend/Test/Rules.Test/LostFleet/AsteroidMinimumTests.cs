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
	/// The asteroid minimum (LF p.4): "If you are using the Final Scoring tile 'Most asteroids colonized,' then you must have
	/// at least 6 asteroids in play. If this is not the case, flip Deep Space Sector tile 16."
	/// </summary>
	public class AsteroidMinimumTests
	{
		private const int Games = 200;
		private const int SoloGames = 60;
		private const int DictatedMapGames = 60;

		/// <summary>The asteroids of each side of the deep space tiles 11 to 16 (LF art Sectors/DeepSpace).</summary>
		private static readonly Dictionary<string, int> AsteroidsPerSide = new()
		{
			["11a"] = 1, ["11b"] = 1, ["12a"] = 0, ["12b"] = 1, ["13a"] = 1, ["13b"] = 1,
			["14a"] = 1, ["14b"] = 1, ["15a"] = 0, ["15b"] = 1, ["16a"] = 0, ["16b"] = 2,
		};

		/// <summary>The asteroids of the interspace set of 2 players and of the solo game (LF p.4, p.11).</summary>
		private const int InterspaceAsteroids = 2;

		private static readonly FinalScoringTileType[] WithAsteroids = { FinalScoringTileType.Asteroids, FinalScoringTileType.GaiaPlanets };
		private static readonly FinalScoringTileType[] WithoutAsteroids = { FinalScoringTileType.GaiaPlanets, FinalScoringTileType.Satellites };

		/// <summary>A 2-player Lost Fleet game created by GameManager.CreateGame with this setup.</summary>
		private static RuleGame Create(DictatedSetup setup) =>
			RuleGame.Create(
				new CreateGameCommand { PlayerIds = new[] { RuleGame.SeatId(2) }, Options = new GameOptions { GameName = "Asteroids", Expansion = Expansion.LostFleet }, Setup = setup },
				RuleGame.SeatId(1));

		/// <summary>A solo Lost Fleet game created by GameManager.CreateGame with this setup.</summary>
		private static RuleGame CreateSolo(DictatedSetup setup) =>
			RuleGame.Create(
				new CreateGameCommand { PlayerIds = new string[0], Options = new GameOptions { GameName = "Asteroids", Expansion = Expansion.LostFleet, Automa = new AutomaOptions() }, Setup = setup },
				RuleGame.SeatId(1));

		private static int Asteroids(RuleGame g) => g.Game.BoardState.Map.Hexes.Count(h => h.PlanetType == PlanetType.Asteroids);

		private static List<string> Faces(RuleGame g) =>
			g.Game.BoardState.Map.Hexes.Where(h => h.TileKind == TileKind.DeepSpace).Select(h => h.SectorId).Distinct().ToList();

		/// <summary>The side tile 16 lies on: the last letter of its face.</summary>
		private static string Side(RuleGame g) => Faces(g).Single(f => f.StartsWith("16"))[^1..];

		private static FinalScoringTileType[] FinalTiles(RuleGame g) =>
			new[] { g.Game.BoardState.ScoringBoard.FinalScoring1.Id, g.Game.BoardState.ScoringBoard.FinalScoring2.Id };

		/// <summary>The board of the rule tests with these deep space faces, in its turns.</summary>
		private static DictatedMap MapWith(params string[] deepSpace)
		{
			var map = Boards.LostFleet(2);
			map.DeepSpace = deepSpace;
			return map;
		}

		[Fact]
		[Trait("Rule", "LF-MAP-12")]
		public void WithTheAsteroidTileTheBoardHoldsAtLeastSixAsteroids()
		{
			var games = Enumerable.Range(0, Games).Select(_ => Create(new DictatedSetup { FinalScoringTiles = WithAsteroids })).ToList();
			foreach (var g in games)
			{
				Assert.True(Asteroids(g) >= 6, $"asteroids on the board {string.Join(", ", Faces(g))}: {Asteroids(g)}");
			}
			// 12a and 15a hold none: with 16a too the board would hold 5, so tile 16 has been turned
			var poor = games.Where(g => Faces(g).Contains("12a") && Faces(g).Contains("15a")).ToList();
			Assert.NotEmpty(poor);
			Assert.All(poor, g => Assert.Equal("b", Side(g)));
			var others = games.Except(poor).Select(Side).Distinct().OrderBy(s => s).ToList();
			Assert.Equal(new[] { "a", "b" }, others);

			for (var i = 0; i < SoloGames; i++)
			{
				var solo = CreateSolo(new DictatedSetup { FinalScoringTiles = WithAsteroids });
				Assert.True(Asteroids(solo) >= 6, $"asteroids on the solo board {string.Join(", ", Faces(solo))}: {Asteroids(solo)}");
			}
		}

		[Fact]
		[Trait("Rule", "LF-MAP-12")]
		public void WithoutTheAsteroidTileTile16KeepsItsDrawnSide()
		{
			var games = Enumerable.Range(0, Games).Select(_ => Create(new DictatedSetup { FinalScoringTiles = WithoutAsteroids })).ToList();
			Assert.All(games, g => Assert.True(Asteroids(g) >= 5, $"asteroids on the board {string.Join(", ", Faces(g))}: {Asteroids(g)}"));
			var five = games.Where(g => Asteroids(g) == 5).ToList();
			Assert.NotEmpty(five);
			Assert.All(five, g => Assert.Subset(Faces(g).ToHashSet(), new HashSet<string> { "12a", "15a", "16a" }));
		}

		[Theory]
		[Trait("Rule", "LF-MAP-12")]
		[InlineData("16a")]
		[InlineData("16b")]
		public void TurningTile16AlwaysReachesSix(string tile16)
		{
			var choices = 0;
			var fives = 0;
			for (var sides = 0; sides < 32; sides++)
			{
				var faces = Enumerable.Range(0, 5).Select(t => $"{11 + t}{(((sides >> t) & 1) == 0 ? "a" : "b")}").Append(tile16).ToArray();
				var asteroids = MapService.AsteroidsOf(MapShape.LostFleet2P, MapWith(faces));
				Assert.Equal(faces.Sum(f => AsteroidsPerSide[f]) + InterspaceAsteroids, asteroids);
				if (tile16 == "16b")
				{
					Assert.InRange(asteroids, 7, 9);
				}
				else if (faces.Contains("12a") && faces.Contains("15a"))
				{
					Assert.Equal(5, asteroids);
					fives++;
				}
				else
				{
					Assert.InRange(asteroids, 6, 7);
				}
				choices++;
			}
			Assert.Equal(32, choices);
			Assert.Equal(tile16 == "16a" ? 8 : 0, fives);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void ADictatedMapIsNeverTurned()
		{
			// The author's call 10: a dictated map is laid as named
			var poorMap = MapWith("11a", "12a", "13a", "14a", "15a", "16a");

			var dictated = Create(new DictatedSetup { Map = poorMap, FinalScoringTiles = WithoutAsteroids });
			Assert.Equal("a", Side(dictated));
			Assert.Equal(5, Asteroids(dictated));
			Assert.Equal(WithoutAsteroids, FinalTiles(dictated));

			for (var i = 0; i < DictatedMapGames; i++)
			{
				var drawn = Create(new DictatedSetup { Map = poorMap });
				Assert.DoesNotContain(FinalScoringTileType.Asteroids, FinalTiles(drawn));
				Assert.Equal("a", Side(drawn));
			}

			var rich = Create(new DictatedSetup { Map = Boards.LostFleet(2), FinalScoringTiles = WithAsteroids });
			Assert.Equal(WithAsteroids, FinalTiles(rich));
			Assert.Equal("b", Side(rich));
			Assert.Equal(8, Asteroids(rich));
		}
	}
}
