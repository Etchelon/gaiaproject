using System.Linq;
using GaiaProject.Engine.Commands;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Board;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Board;

namespace Rules.Test.Scenario
{
	/// <summary>
	/// Boards drawn at random as a new game draws them, without creating the game: a test that asks only about the board
	/// draws many of them, and skips the players, the factions and the rounds a whole game would set up.
	/// </summary>
	internal static class RandomBoards
	{
		private static string[] Ids(int seats) => Enumerable.Range(1, seats).Select(RuleGame.SeatId).ToArray();

		/// <summary>The board of a new game of this many seats with these options, and this setup when one is given.</summary>
		internal static BoardState Board(int seats, GameOptions options, DictatedSetup? setup = null)
		{
			var randomizer = new BoardRandomizer(Ids(seats), options, setup);
			randomizer.Randomize();
			return randomizer.Board;
		}

		/// <summary>The map of a new Lost Fleet game of this many seats.</summary>
		internal static Map LostFleet(int seats) =>
			Board(seats, new GameOptions { GameName = "Lost Fleet", Expansion = Expansion.LostFleet }).Map;
	}
}
