using System;
using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.DataAccess;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Catalog;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Board;
using Rules.Test.Scenario;
using Xunit;

namespace Rules.Test.LostFleet
{
	/// <summary>
	/// The draws of a game's round boosters, round and final scoring tiles and advanced tech tiles (LF p.3): a Lost Fleet game
	/// shuffles the new ones in with the base game's, a base game never sees one.
	/// </summary>
	public class NewTilesDrawTests
	{
		private const int LostFleetGames = 100;

		[Fact]
		[Trait("Rule", "LF-TILE-22")]
		public void ALostFleetGameDrawsFromTheBaseAndTheNewTilesTogether()
		{
			// LF p.3: "Shuffle the new Round Boosters, Final Scoring tiles, Round Scoring tiles, and Advanced Tech tiles in with
			// the base-game components". With 2 players: 5 boosters, 6 round tiles, 2 final tiles, 7 advanced tiles (six areas and
			// the extension, LF p.5)
			var boards = Enumerable.Range(0, LostFleetGames)
				.Select(_ => RuleGame.Create(2, new GameOptions { GameName = "Draws", Expansion = Expansion.LostFleet }).Game.BoardState)
				.ToList();

			foreach (var board in boards)
			{
				ExpectDrawn(Boosters(board), 5, Expansion.LostFleet);
				ExpectDrawn(RoundTiles(board), 6, Expansion.LostFleet);
				ExpectDrawn(FinalTiles(board), 2, Expansion.LostFleet);
				ExpectDrawn(AdvancedTiles(board), 7, Expansion.LostFleet);
			}

			var newMembers = ExpectEveryNewAndABaseMemberSeen(boards.SelectMany(Boosters).ToList())
				+ ExpectEveryNewAndABaseMemberSeen(boards.SelectMany(RoundTiles).ToList())
				+ ExpectEveryNewAndABaseMemberSeen(boards.SelectMany(FinalTiles).ToList())
				+ ExpectEveryNewAndABaseMemberSeen(boards.SelectMany(AdvancedTiles).ToList());
			Assert.Equal(16, newMembers);
			// Slice 4e's draw of the extension's tile takes the new tiles too
			Assert.Contains(boards, b => !GameCatalog.IsInPlay(Expansion.None, b.LostFleet.Extension.AdvancedTile));
		}

		[Fact]
		[Trait("Rule", "LF-TILE-22")]
		public void ANewAdvancedTileCanLieOnTheExtension()
		{
			var g = RuleGame.StartLostFleet(s => s.ExtraAdvancedTile = AdvancedTechnologyTileType.Passive2PointsPerTerraformingStep, Race.Terrans, Race.Xenos);

			var board = g.Game.BoardState;
			g.Expect("the extension's tile", AdvancedTechnologyTileType.Passive2PointsPerTerraformingStep, board.LostFleet.Extension.AdvancedTile);
			g.Expect("the tile above a research area", false,
				board.ResearchBoard.Tracks.Any(t => t.AdvancedTileType == AdvancedTechnologyTileType.Passive2PointsPerTerraformingStep));
		}

		[Fact]
		[Trait("Rule", "LF-TILE-22")]
		public void ABaseGameDrawsNoNewTile()
		{
			// LF p.3: the new components are the expansion's. The new members are the last of each enum: boosters from 10, round
			// tiles from 10, final tiles from 6, advanced tiles from 15
			var games = Enumerable.Range(0, 60).Select(_ => RuleGame.Create(2, new GameOptions { GameName = "Base" }).Game)
				.Concat(Enumerable.Range(0, 20).Select(_ => RuleGame.Create(4, new GameOptions { GameName = "Base" }).Game))
				.ToList();

			foreach (var game in games)
			{
				var board = game.BoardState;
				Assert.All(Boosters(board), b => Assert.True((int)b < 10, $"booster {b}"));
				Assert.All(RoundTiles(board), t => Assert.True((int)t < 10, $"round tile {t}"));
				Assert.All(FinalTiles(board), t => Assert.True((int)t < 6, $"final tile {t}"));
				Assert.All(AdvancedTiles(board), t => Assert.True((int)t < 15, $"advanced tile {t}"));
			}

			// The stored document reads back with the same tiles
			var stored = games[0];
			var read = GameDocumentSerializer.FromJson<GaiaProjectGame>(GameDocumentSerializer.ToJson(stored)).BoardState;
			Assert.Equal(Boosters(stored.BoardState), Boosters(read));
			Assert.Equal(RoundTiles(stored.BoardState), RoundTiles(read));
			Assert.Equal(FinalTiles(stored.BoardState), FinalTiles(read));
			Assert.Equal(AdvancedTiles(stored.BoardState), AdvancedTiles(read));
		}

		private static List<RoundBoosterType> Boosters(BoardState board) =>
			board.RoundBoosters.AvailableRoundBooster.Select(b => b.Id).ToList();

		private static List<RoundScoringTileType> RoundTiles(BoardState board) =>
			board.ScoringBoard.ScoringTiles.OrderBy(t => t.RoundNumber).Select(t => t.Id).ToList();

		private static List<FinalScoringTileType> FinalTiles(BoardState board) =>
			new() { board.ScoringBoard.FinalScoring1.Id, board.ScoringBoard.FinalScoring2.Id };

		/// <summary>The six above the research areas, then the extension's when the board has one.</summary>
		private static List<AdvancedTechnologyTileType> AdvancedTiles(BoardState board)
		{
			var tiles = board.ResearchBoard.Tracks.Select(t => t.AdvancedTileType).ToList();
			if (board.LostFleet?.Extension != null)
			{
				tiles.Add(board.LostFleet.Extension.AdvancedTile);
			}
			return tiles;
		}

		/// <summary>As many different tiles as the game draws, each in the expansion's catalog.</summary>
		private static void ExpectDrawn<T>(List<T> drawn, int count, Expansion expansion) where T : struct, Enum
		{
			Assert.Equal(count, drawn.Count);
			Assert.Equal(count, drawn.Distinct().Count());
			Assert.All(drawn, t => Assert.True(GameCatalog.IsInPlay(expansion, t), $"{typeof(T).Name}.{t} is in the game's catalog"));
		}

		/// <summary>Every member the expansion adds is seen at least once, and a member of the base game too; returns the number added.</summary>
		private static int ExpectEveryNewAndABaseMemberSeen<T>(List<T> seen) where T : struct, Enum
		{
			var added = GameCatalog.InPlay<T>(Expansion.LostFleet).Except(GameCatalog.InPlay<T>(Expansion.None)).ToList();
			Assert.NotEmpty(added);
			Assert.All(added, member => Assert.Contains(member, seen));
			Assert.Contains(seen, member => GameCatalog.IsInPlay(Expansion.None, member));
			return added.Count;
		}
	}
}
