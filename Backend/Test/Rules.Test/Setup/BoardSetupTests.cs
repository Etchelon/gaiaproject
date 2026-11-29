using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model;
using Rules.Test.Scenario;
using Xunit;

namespace Rules.Test.Setup
{
	/// <summary>
	/// The game board (RB p.4, p.19). The first-game board is the engine's introductory map, which RuleGame.Start uses; a
	/// created game gets the variable board, built at random by GameManager.CreateGame, so its tests check properties only.
	/// </summary>
	public class BoardSetupTests
	{
		// Enough created games that a property left to chance shows up in at least one of them
		private const int Games = 20;

		// RB p.7: the planets where the first game places each faction's mines
		private static readonly (Race Race, string[] Hexes)[] FirstGameMines2P =
		{
			(Race.HadschHallas, new[] { "1-18", "4-4" }),
			(Race.Xenos, new[] { "1-8", "2-10", "3-18" }),
		};

		private static readonly (Race Race, string[] Hexes)[] FirstGameMines3P =
		{
			(Race.Terrans, new[] { "1-7", "3-16" }),
			(Race.Taklons, new[] { "1-6", "6-6" }),
			(Race.Geodens, new[] { "1-17", "2-1" }),
		};

		private static readonly (Race Race, string[] Hexes)[] FirstGameMines4P =
		{
			(Race.Terrans, new[] { "10-13", "3-16" }),
			(Race.HadschHallas, new[] { "1-18", "2-16" }),
			(Race.Xenos, new[] { "1-8", "3-18", "5-18" }),
			(Race.Taklons, new[] { "2-11", "6-6" }),
		};

		[Fact]
		[Trait("Rule", "SETUP-01")]
		public void FourPlayerBoardUsesAllTenSectorsWithFiveSixAndSevenSolidSideUp()
		{
			// RB p.4, p.19: with 3 or 4 players all ten sector tiles, 05, 06 and 07 on their solid side
			var g = RuleGame.Create(4, Options());

			g.Expect("sectors of a 4-player board", "1,2,3,4,5,6,7,8,9,10", BoardShape.Sectors(g.Game.BoardState.Map));
		}

		[Fact]
		[Trait("Rule", "SETUP-02")]
		public void TwoPlayerBoardUsesSectorsOneToSevenWithFiveSixAndSevenOutlinedSideUp()
		{
			// RB p.4, p.19: with 1 or 2 players sectors 01 to 07 only, 05, 06 and 07 on their outlined side
			var g = RuleGame.Create(2, Options());

			g.Expect("sectors of a 2-player board", "1,2,3,4,5outlined,6outlined,7outlined", BoardShape.Sectors(g.Game.BoardState.Map));
		}

		[Fact]
		[Trait("Rule", "SETUP-03")]
		public void FirstGameBoardForTwoPlayersHasTheRulebookLayout()
		{
			// RB p.4: 01 and 05 on top, 02, 03 and 06 in the middle, 04 and 07 below, every tile as printed
			var g = RuleGame.Start(Race.HadschHallas, Race.Xenos);
			var map = g.Game.BoardState.Map;

			g.Expect("layout", "1 5outlined / 2 3 6outlined / 4 7outlined", BoardShape.Layout(map));
			g.Expect("rotations", "1:0 2:0 3:0 4:0 5outlined:0 6outlined:0 7outlined:0", BoardShape.Rotations(map));
			ExpectHomePlanets(g, FirstGameMines2P);
		}

		[Theory]
		[Trait("Rule", "SETUP-04")]
		[InlineData(3)]
		[InlineData(4)]
		public void FirstGameBoardForThreeOrFourPlayersHasTheRulebookLayout(int players)
		{
			// RB p.4: 10, 01 and 05 on top, 09, 02, 03 and 06 in the middle, 08, 04 and 07 below, every tile as printed
			var mines = players == 3 ? FirstGameMines3P : FirstGameMines4P;
			var g = RuleGame.Start(mines.Select(m => m.Race).ToArray());
			var map = g.Game.BoardState.Map;

			g.Expect("layout", "10 1 5 / 9 2 3 6 / 8 4 7", BoardShape.Layout(map));
			g.Expect("rotations", "1:0 2:0 3:0 4:0 5:0 6:0 7:0 8:0 9:0 10:0", BoardShape.Rotations(map));
			ExpectHomePlanets(g, mines);
		}

		[Theory]
		[Trait("Rule", "SETUP-05")]
		[InlineData(2)]
		[InlineData(4)]
		public void VariableBoardPlacesTheSectorsAtRandomInTheBasicShape(int players)
		{
			// RB p.19: the variable board keeps the basic board's shape, with the tiles placed at random and each rotated
			// as chosen
			var basic = RuleGame.Start(players == 2 ? new[] { Race.Terrans, Race.Taklons } : new[] { Race.Terrans, Race.Taklons, Race.Geodens, Race.Xenos });
			var basicMap = basic.Game.BoardState.Map;
			var maps = Enumerable.Range(0, Games).Select(_ => RuleGame.Create(players, Options()).Game.BoardState.Map).ToList();

			foreach (var map in maps)
			{
				basic.Expect("outline of a variable board", BoardShape.Outline(basicMap), BoardShape.Outline(map));
				basic.Expect("sectors of a variable board", BoardShape.Sectors(basicMap), BoardShape.Sectors(map));
			}
			basic.Expect("a variable board with the tiles placed differently from the basic board", true,
				maps.Any(map => BoardShape.Layout(map) != BoardShape.Layout(basicMap)));
			basic.Expect("a variable board with a rotated tile", true,
				maps.Any(map => BoardShape.Rotations(map) != BoardShape.Rotations(basicMap)));
		}

		[Theory]
		[Trait("Rule", "SETUP-06")]
		[InlineData(2)]
		[InlineData(3)]
		[InlineData(4)]
		public void NoTwoPlanetsOfTheSameHomeTypeTouchOnAVariableBoard(int players)
		{
			// RB p.19: two planets of the same type are never directly adjacent. Read for the seven home planet types:
			// sector 10 itself prints two Transdim planets side by side
			var homeTypes = new HashSet<PlanetType>
			{
				PlanetType.Terra, PlanetType.Swamp, PlanetType.Desert, PlanetType.Oxide,
				PlanetType.Titanium, PlanetType.Volcanic, PlanetType.Ice,
			};
			for (var i = 0; i < Games; i++)
			{
				var g = RuleGame.Create(players, Options());
				var sameTypeNeighbours = BoardShape.TouchingHexes(g.Game.BoardState.Map)
					.Where(pair => pair.A.PlanetType is { } type && type == pair.B.PlanetType && homeTypes.Contains(type))
					.Select(pair => $"{pair.A.Id}/{pair.B.Id}");

				g.Expect("touching planets of the same type", "", string.Join(" ", sameTypeNeighbours));
			}
		}

		private static GameOptions Options()
		{
			return new GameOptions { GameName = "Board", FactionSelectionMode = RaceSelectionMode.Random };
		}

		private static void ExpectHomePlanets(RuleGame g, (Race Race, string[] Hexes)[] mines)
		{
			foreach (var (race, hexes) in mines)
			{
				foreach (var hexId in hexes)
				{
					g.Expect<PlanetType?>($"planet type of {hexId}, where RB p.7 puts a {race} mine", FactionBoards.HomePlanet(race), g.Hex(hexId).PlanetType);
				}
			}
		}
	}
}
