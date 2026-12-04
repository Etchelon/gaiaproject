using System;
using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Commands;
using GaiaProject.Engine.DataAccess;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Catalog;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Board;
using Rules.Test.Scenario;
using Xunit;

namespace Rules.Test.LostFleet
{
	/// <summary>The scoring board extension and the adjusted Economy tile at setup (LF p.3, p.5, p.6, p.10, p.11).</summary>
	public class BoardsSetupTests
	{
		private const int Games = 20;

		private static readonly AdvancedTechnologyTileType[] FirstSix = GameCatalog.InPlay<AdvancedTechnologyTileType>(Expansion.None).Take(6).ToArray();

		private static List<RuleGame> TwoPlayerGames() =>
			Enumerable.Range(0, Games).Select(_ => RuleGame.Create(2, new GameOptions { GameName = "Boards", Expansion = Expansion.LostFleet })).ToList();

		private static List<RuleGame> SoloGames() =>
			Enumerable.Range(0, Games)
				.Select(_ => RuleGame.Create(1, new GameOptions { GameName = "Boards", Expansion = Expansion.LostFleet, Automa = new AutomaOptions() }))
				.ToList();

		private static List<BoardState> LostFleetBoards() => TwoPlayerGames().Concat(SoloGames()).Select(g => g.Game.BoardState).ToList();

		private static List<AdvancedTechnologyTileType> ResearchAreaTiles(BoardState board) =>
			board.ResearchBoard.Tracks.Select(t => t.AdvancedTileType).ToList();

		[Fact]
		[Trait("Rule", "LF-BOARD-01")]
		public void TheExtensionHoldsASeventhAdvancedTile()
		{
			// LF p.5: one more advanced tile, at random, on the extension; LF p.3: from the same tiles as the research board's
			var inPlay = GameCatalog.InPlay<AdvancedTechnologyTileType>(Expansion.LostFleet);
			var boards = LostFleetBoards();
			foreach (var board in boards)
			{
				var extension = board.LostFleet.Extension;
				Assert.NotNull(extension);
				Assert.True(extension.IsAdvancedTileAvailable, "the extension's tile is available");
				Assert.Contains(extension.AdvancedTile, inPlay);
				var six = ResearchAreaTiles(board);
				Assert.DoesNotContain(extension.AdvancedTile, six);
				Assert.Equal(6, six.Distinct().Count());
			}
			var seen = boards.Select(b => b.LostFleet.Extension.AdvancedTile).Distinct().Count();
			Assert.True(seen >= 4, $"tiles seen on the extension across the games, drawn at random: {seen}");
		}

		[Fact]
		[Trait("Rule", "LF-BOARD-02")]
		public void WithTwoPlayersAndSoloTheExtensionShowsItsSideOf25Vp()
		{
			// LF p.5: with 2 players always the 25 VP side; LF p.11: the solo game uses the 2-player setup
			foreach (var board in LostFleetBoards())
			{
				Assert.Equal(ExtensionSide.VictoryPoints, board.LostFleet.Extension.Side);
			}
		}

		[Fact]
		[Trait("Rule", "LF-BOARD-04")]
		public void TheEconomyTileLiesWithARandomSideUp()
		{
			// LF p.6: the adjusted Economy tile with a random side up
			var sides = LostFleetBoards().Select(b => b.LostFleet.EconomyTile).ToList();
			Assert.DoesNotContain(null, sides);
			Assert.Equal(2, sides.Distinct().Count());
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void ABaseGameHasNeitherPiece()
		{
			for (var i = 0; i < Games; i++)
			{
				var game = RuleGame.Create(2, new GameOptions { GameName = "Base" }).Game;
				Assert.Null(game.BoardState.LostFleet);
				Assert.Equal(6, ResearchAreaTiles(game.BoardState).Distinct().Count());
				var json = GameDocumentSerializer.ToJson(game);
				Assert.DoesNotContain("Extension", json);
				Assert.DoesNotContain("EconomyTile", json);
			}
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void TheRuleTestsBoardsHoldTheirPieces()
		{
			ExpectRuleTestPieces(RuleGame.StartLostFleet(Race.Terrans, Race.Xenos), EconomyTileSide.Power);
			ExpectRuleTestPieces(RuleGame.StartLostFleetSolo(Race.Terrans, Race.Itars), EconomyTileSide.Power);
			ExpectRuleTestPieces(RuleGame.StartLostFleet(s => s.EconomyTile = EconomyTileSide.VictoryPoints, Race.Terrans, Race.Xenos), EconomyTileSide.VictoryPoints);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void DictatedPiecesAreWhereTheSetupPutsThem()
		{
			var all = Create(new DictatedSetup
			{
				EconomyTile = EconomyTileSide.VictoryPoints,
				ExtraAdvancedTile = AdvancedTechnologyTileType.Passive3PointsPerTradingStation,
				AdvancedTiles = FirstSix,
			}).Game.BoardState;
			Assert.Equal(EconomyTileSide.VictoryPoints, all.LostFleet.EconomyTile);
			Assert.Equal(AdvancedTechnologyTileType.Passive3PointsPerTradingStation, all.LostFleet.Extension.AdvancedTile);
			Assert.True(all.LostFleet.Extension.IsAdvancedTileAvailable, "the extension's tile is available");
			Assert.Equal(FirstSix, ResearchAreaTiles(all));

			for (var i = 0; i < Games; i++)
			{
				var board = Create(new DictatedSetup { ExtraAdvancedTile = AdvancedTechnologyTileType.ActionGain3Ores }).Game.BoardState;
				Assert.Equal(AdvancedTechnologyTileType.ActionGain3Ores, board.LostFleet.Extension.AdvancedTile);
				Assert.DoesNotContain(AdvancedTechnologyTileType.ActionGain3Ores, ResearchAreaTiles(board));
			}

			for (var i = 0; i < Games; i++)
			{
				var board = Create(new DictatedSetup { AdvancedTiles = FirstSix }).Game.BoardState;
				Assert.Equal(FirstSix, ResearchAreaTiles(board));
				Assert.DoesNotContain(board.LostFleet.Extension.AdvancedTile, FirstSix);
			}
		}

		/// <summary>A 2-player Lost Fleet game created by GameManager.CreateGame with this setup.</summary>
		private static RuleGame Create(DictatedSetup setup) =>
			RuleGame.Create(
				new CreateGameCommand { PlayerIds = new[] { RuleGame.SeatId(2) }, Options = new GameOptions { GameName = "Boards", Expansion = Expansion.LostFleet }, Setup = setup },
				RuleGame.SeatId(1));

		/// <summary>The pieces of the rule tests' boards: the tile "2 VP per mine" on the extension, available, on its 25 VP side and above no research area.</summary>
		private static void ExpectRuleTestPieces(RuleGame g, EconomyTileSide economyTile)
		{
			var board = g.Game.BoardState;
			g.Expect("the Economy tile", economyTile, board.LostFleet.EconomyTile);
			g.Expect("the extension's tile", AdvancedTechnologyTileType.Immediate2PointsPerMine, board.LostFleet.Extension.AdvancedTile);
			g.Expect("the extension's tile is available", true, board.LostFleet.Extension.IsAdvancedTileAvailable);
			g.Expect("the extension's side", ExtensionSide.VictoryPoints, board.LostFleet.Extension.Side);
			g.Expect("a research area holds the extension's tile", false, ResearchAreaTiles(board).Contains(AdvancedTechnologyTileType.Immediate2PointsPerMine));
		}
	}
}
