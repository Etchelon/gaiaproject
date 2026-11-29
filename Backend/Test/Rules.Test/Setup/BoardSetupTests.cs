using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model;
using Rules.Test.Scenario;
using Xunit;

namespace Rules.Test.Setup
{
	/// <summary>
	/// The game board (RB p.4, p.19). A created game gets the variable board, built at random by GameManager.CreateGame, so
	/// its tests check properties only. The app never builds the first-game board (SETUP-03, SETUP-04 not implemented);
	/// RuleGame.Start's introductory map stands for the basic board's shape.
	/// </summary>
	public class BoardSetupTests
	{
		// Enough created games that a property left to chance shows up in at least one of them
		private const int Games = 20;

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
	}
}
