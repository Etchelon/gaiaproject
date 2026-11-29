using System;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using Rules.Test.Scenario;
using Xunit;

namespace Rules.Test.Setup
{
	/// <summary>
	/// The research board, the federation tokens, the scoring board and the round boosters (RB p.4-5). A created game deals
	/// them at random, so these tests check properties of games made by GameManager.CreateGame; where the rulebook leaves a
	/// draw to chance, some of the created games must differ.
	/// </summary>
	public class BoardTilesSetupTests
	{
		private const int Games = 20;

		[Fact]
		[Trait("Rule", "SETUP-07")]
		public void NineStandardTechTileTypesAreDealtOnePerTechSpace()
		{
			// RB p.4: the nine standard tech tiles go one on each tech space: six under the research areas, three below
			var games = CreateGames(2);
			foreach (var g in games)
			{
				var board = g.Game.BoardState.ResearchBoard;
				var underAreas = board.Tracks.Select(t => t.StandardTiles.Type).ToList();
				var lowerRow = board.FreeStandardTiles.Select(p => p.Type).ToList();

				g.Expect("standard tech tiles under the research areas", 6, underAreas.Count);
				g.Expect("standard tech tiles in the lower row", 3, lowerRow.Count);
				g.Expect("standard tech tile types dealt", 9, underAreas.Concat(lowerRow).Distinct().Count());
			}
			ExpectSomeDiffer(games, g => string.Join(",", g.Game.BoardState.ResearchBoard.Tracks.Select(t => t.StandardTiles.Type)));
		}

		[Theory]
		[Trait("Rule", "SETUP-08")]
		[InlineData(2)]
		[InlineData(3)]
		[InlineData(4)]
		public void EveryPlayerCanTakeEveryStandardTechTileType(int players)
		{
			// RB p.2, p.4: each standard tech tile type is a pile of four identical tiles. RB p.13: no faction owns two of
			// the same tile, so a pile is never short while it holds a tile per player; with 4 players it holds all four
			var g = RuleGame.Create(players, Options());
			var board = g.Game.BoardState.ResearchBoard;

			foreach (var pile in board.Tracks.Select(t => t.StandardTiles).Concat(board.FreeStandardTiles))
			{
				g.Expect($"{pile.Type} tiles for {players} players", true, pile.Remaining >= players);
				if (players == 4)
				{
					g.Expect($"{pile.Type} pile with 4 players", 4, pile.Remaining);
				}
			}
		}

		[Fact]
		[Trait("Rule", "SETUP-09")]
		public void SixDifferentAdvancedTechTilesAreDealtOnePerResearchArea()
		{
			// RB p.4: one advanced tech tile of the 15 above each of the six research areas, at random; RB p.13: only six
			// are in each game
			var games = CreateGames(2);
			foreach (var g in games)
			{
				var tracks = g.Game.BoardState.ResearchBoard.Tracks;

				g.Expect("research areas", 6, tracks.Length);
				g.Expect("different advanced tech tiles", 6, tracks.Select(t => t.AdvancedTileType).Distinct().Count());
				g.Expect("advanced tech tiles available", 6, tracks.Count(t => t.IsAdvancedTileAvailable));
			}
			ExpectSomeDiffer(games, g => string.Join(",", g.Game.BoardState.ResearchBoard.Tracks.Select(t => t.AdvancedTileType)));
		}

		[Fact]
		[Trait("Rule", "SETUP-10")]
		public void ARandomFederationTokenOtherThanTheGleensOneGoesOnLevelFiveOfTerraforming()
		{
			// RB p.4: set the Gleens' token aside, then draw one of the others for level 5 of Terraforming
			var games = CreateGames(2);
			foreach (var g in games)
			{
				var terraforming = g.Game.BoardState.ResearchBoard.Tracks.Single(t => t.Id == ResearchTrackType.Terraformation);

				g.Expect("a federation token on level 5 of Terraforming", true, terraforming.IsFederationTokenAvailable);
				g.Expect("the Gleens' token on Terraforming", false, terraforming.Federation == FederationTokenType.Gleens);
			}
			ExpectSomeDiffer(games, g => g.Game.BoardState.ResearchBoard.Tracks.Single(t => t.Id == ResearchTrackType.Terraformation).Federation.ToString());
		}

		[Fact]
		[Trait("Rule", "SETUP-11")]
		public void SupplyHoldsThreeTokensOfEachTypeLessTheOneOnTerraforming()
		{
			// RB p.2: three federation tokens of each of six types (the Gleens' one apart); RB p.4: the rest of them form
			// the supply, by type
			var g = RuleGame.Create(2, Options());
			var onTerraforming = g.Game.BoardState.ResearchBoard.Tracks.Single(t => t.Id == ResearchTrackType.Terraformation).Federation;
			var supply = g.Game.BoardState.Federations.Tokens;

			g.Expect("token types in the supply", 6, supply.Select(p => p.Type).Distinct().Count());
			g.Expect("the Gleens' token in the supply", false, supply.Any(p => p.Type == FederationTokenType.Gleens));
			foreach (var pile in supply)
			{
				g.Expect($"{pile.Type} tokens in the supply", pile.Type == onTerraforming ? 2 : 3, pile.Remaining);
			}
		}

		[Fact]
		[Trait("Rule", "SETUP-12")]
		public void SixRoundScoringTilesAreDrawnOnePerRound()
		{
			// RB p.5: one of the ten round scoring tiles, drawn at random, on each of the six round spaces
			var games = CreateGames(2);
			foreach (var g in games)
			{
				var tiles = g.Game.BoardState.ScoringBoard.ScoringTiles;

				g.Expect("rounds with a scoring tile", "1,2,3,4,5,6", string.Join(",", tiles.Select(t => t.RoundNumber).OrderBy(n => n)));
				g.Expect("different round scoring tiles", 6, tiles.Select(t => t.Id).Distinct().Count());
			}
			ExpectSomeDiffer(games, g => string.Join(",", g.Game.BoardState.ScoringBoard.ScoringTiles.Select(t => t.Id)));
		}

		[Fact]
		[Trait("Rule", "SETUP-13")]
		public void TwoDifferentFinalScoringTilesAreDrawn()
		{
			// RB p.5: two of the six final scoring tiles, drawn at random
			var games = CreateGames(2);
			foreach (var g in games)
			{
				var board = g.Game.BoardState.ScoringBoard;

				g.Expect("two different final scoring tiles", true, board.FinalScoring1.Id != board.FinalScoring2.Id);
			}
			ExpectSomeDiffer(games, g => $"{g.Game.BoardState.ScoringBoard.FinalScoring1.Id},{g.Game.BoardState.ScoringBoard.FinalScoring2.Id}");
		}

		[Theory]
		[Trait("Rule", "SETUP-14")]
		[InlineData(2)]
		[InlineData(3)]
		[InlineData(4)]
		public void PlayersPlusThreeRoundBoostersAreDrawn(int players)
		{
			// RB p.5: as many round boosters as players plus three, drawn at random
			var games = CreateGames(players);
			foreach (var g in games)
			{
				var boosters = g.Game.BoardState.RoundBoosters.AvailableRoundBooster;

				g.Expect("different round boosters", players + 3, boosters.Select(b => b.Id).Distinct().Count());
				g.Expect("round boosters taken before the setup", 0, boosters.Count(b => b.IsTaken));
			}
			ExpectSomeDiffer(games, g => string.Join(",", g.Game.BoardState.RoundBoosters.AvailableRoundBooster.Select(b => b.Id).OrderBy(b => b)));
		}

		[Fact]
		[Trait("Rule", "SETUP-14")]
		public void ARoundBoosterLeftOutOfTheGameCannotBeChosen()
		{
			// RB p.5: the round boosters not drawn go back to the box. Hex ids are the 2-player first-game board's
			var g = RuleGame.Start(Race.Terrans, Race.Taklons);
			g.Play(Race.Terrans, new PlaceInitialStructureAction { TargetHexId = "1-7" });
			g.Play(Race.Taklons, new PlaceInitialStructureAction { TargetHexId = "1-6" });
			g.Play(Race.Taklons, new PlaceInitialStructureAction { TargetHexId = "2-11" });
			g.Play(Race.Terrans, new PlaceInitialStructureAction { TargetHexId = "3-16" });
			var drawn = g.Game.BoardState.RoundBoosters.AvailableRoundBooster.Select(b => b.Id).ToList();
			var leftOut = Enum.GetValues<RoundBoosterType>().First(b => !drawn.Contains(b));

			g.Refuses(Race.Taklons, new SelectStartingRoundBoosterAction { Booster = leftOut }, "not available");
		}

		private static GameOptions Options()
		{
			return new GameOptions { GameName = "Tiles", FactionSelectionMode = RaceSelectionMode.Random };
		}

		private static RuleGame[] CreateGames(int players)
		{
			return Enumerable.Range(0, Games).Select(_ => RuleGame.Create(players, Options())).ToArray();
		}

		private static void ExpectSomeDiffer(RuleGame[] games, Func<RuleGame, string> draw)
		{
			games[0].Expect($"different draws in {games.Length} created games", true, games.Select(draw).Distinct().Count() > 1);
		}
	}
}
