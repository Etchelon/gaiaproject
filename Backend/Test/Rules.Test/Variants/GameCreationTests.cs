using System;
using System.Linq;
using GaiaProject.Engine.Commands;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using Rules.Test.Scenario;
using Xunit;

namespace Rules.Test.Variants
{
	/// <summary>
	/// The app's game options at creation: player count, the 3-player board, turn order and starting VP (README, the
	/// new-game page). GameManager.CreateGame randomizes, so these tests check properties only.
	/// </summary>
	public class GameCreationTests
	{
		private const int Games = 30;

		[Theory]
		[Trait("Rule", "VAR-01")]
		[InlineData(2)]
		[InlineData(3)]
		[InlineData(4)]
		public void AGameHasTwoToFourPlayers(int players)
		{
			// README: 2 to 4 people can play
			var g = RuleGame.Create(players, Options());

			g.Expect("players", players, g.Game.Players.Count);
		}

		[Theory]
		[Trait("Rule", "VAR-01")]
		[InlineData(0)]
		[InlineData(4)]
		public void AGameOfOneOrFivePlayersCannotBeCreated(int invited)
		{
			// README: no solo game (the automa is not available) and at most 4 players
			var command = new CreateGameCommand
			{
				PlayerIds = Enumerable.Range(2, invited).Select(RuleGame.SeatId).ToArray(),
				Options = Options(),
			};

			Assert.ThrowsAny<Exception>(() => RuleGame.Create(command, RuleGame.SeatId(1)));
		}

		[Fact]
		[Trait("Rule", "VAR-02")]
		public void ThreePlayerBoardIsTheXShapedOneWithEightSectors()
		{
			// README: with 3 players the map is always X shaped, with 8 sectors: three tiles above, two in the middle,
			// three below; RB p.19 suggests it as the 3-player board without sectors 09 and 10
			for (var i = 0; i < 10; i++)
			{
				var g = RuleGame.Create(3, Options());
				var map = g.Game.BoardState.Map;

				g.Expect("sectors of a 3-player board", "1,2,3,4,5,6,7,8", BoardShape.Sectors(map));
				g.Expect("sector tiles per row", "3,2,3", string.Join(",", BoardShape.Layout(map).Split(" / ").Select(row => row.Split(' ').Length)));
			}
		}

		[Fact]
		[Trait("Rule", "VAR-03")]
		public void TurnOrderIsDecidedAtRandomWhenTheGameIsCreated()
		{
			// Game option: the turn order is drawn when the game is created, so the creator is not always first
			var games = Enumerable.Range(0, Games)
				.Select(_ => RuleGame.Create(4, Options(turnOrder: TurnOrderSelectionMode.Random)))
				.ToList();

			foreach (var g in games)
			{
				g.Expect("turn order places", "1,2,3,4", string.Join(",", g.Game.Players.Select(p => p.TurnOrder).OrderBy(o => o)));
			}
			games[0].Expect("games in which the creator is not first", true,
				games.Any(g => g.PlayerById(RuleGame.SeatId(1)).TurnOrder != 1));
		}

		[Fact]
		[Trait("Rule", "VAR-10")]
		public void FreelyChosenRacesStartWithTheChosenVictoryPoints()
		{
			// Game option: every player starts with the chosen number of VP instead of 10
			var g = RuleGame.StartWithoutRaces(2, new GameOptions
			{
				GameName = "Starting VP",
				FactionSelectionMode = RaceSelectionMode.TurnOrder,
				StartingVPs = 15,
			});

			g.PlayAs("P1", new SelectRaceAction { Race = Race.Terrans });
			g.PlayAs("P2", new SelectRaceAction { Race = Race.Taklons });

			g.Expect("Terrans VP", 15, g.Player(Race.Terrans).State.Points);
			g.Expect("Taklons VP", 15, g.Player(Race.Taklons).State.Points);
		}

		[Fact]
		[Trait("Rule", "VAR-10")]
		[Trait("Status", "KnownBug")]
		public void RandomRacesStartWithTheChosenVictoryPoints()
		{
			// Game option: every player starts with the chosen number of VP instead of 10, however the races are dealt
			var g = RuleGame.Create(2, new GameOptions
			{
				GameName = "Starting VP",
				FactionSelectionMode = RaceSelectionMode.Random,
				StartingVPs = 15,
			});

			foreach (var player in g.Game.Players)
			{
				g.Expect($"{player.RaceId} VP", 15, player.State.Points);
			}
		}

		private static GameOptions Options(TurnOrderSelectionMode turnOrder = TurnOrderSelectionMode.Random)
		{
			return new GameOptions
			{
				GameName = "Creation",
				TurnOrderSelectionMode = turnOrder,
				FactionSelectionMode = RaceSelectionMode.Random,
			};
		}
	}
}
