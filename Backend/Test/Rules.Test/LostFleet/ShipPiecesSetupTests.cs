using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Commands;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Catalog;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Board;
using Rules.Test.Scenario;
using Xunit;

namespace Rules.Test.LostFleet
{
	/// <summary>The new standard tech tiles and federation tokens on the spaceships at setup (LF p.2, p.3, p.6, p.11).</summary>
	public class ShipPiecesSetupTests
	{
		private const int Games = 20;

		// LF p.2: 4 of each of the 3 new standard tech tiles
		private static readonly StandardTechnologyTileType[] NewTiles =
		{
			StandardTechnologyTileType.Immediate1Ore3Knowledge,
			StandardTechnologyTileType.ImmediateMineWith2Steps,
			StandardTechnologyTileType.PassiveRange1,
		};

		// LF p.6: the 8 new federation tokens
		private static readonly FederationTokenType[] NewTokens = Enumerable.Range(43, 8).Select(n => (FederationTokenType)n).ToArray();

		private static List<RuleGame> TwoPlayerGames() =>
			Enumerable.Range(0, Games).Select(_ => RuleGame.Create(2, new GameOptions { GameName = "Ship pieces", Expansion = Expansion.LostFleet })).ToList();

		private static List<RuleGame> GamesOf(int players) =>
			Enumerable.Range(0, Games).Select(_ => RuleGame.Create(players, new GameOptions { GameName = "Ship pieces", Expansion = Expansion.LostFleet })).ToList();

		private static List<RuleGame> SoloGames() =>
			Enumerable.Range(0, Games)
				.Select(_ => RuleGame.Create(1, new GameOptions { GameName = "Ship pieces", Expansion = Expansion.LostFleet, Automa = new AutomaOptions() }))
				.ToList();

		[Fact]
		[Trait("Rule", "LF-SHIP-38")]
		public void EveryShipWithAPlaceHoldsAStackOfFourOfOneNewTile()
		{
			// LF p.6, p.11: a different new tile on each of the 2 or 3 spots, the third kind back to the box with 2 players;
			// LF p.2: 4 of each kind; LF art Boards/Ships: the Twilight has no spot for one
			foreach (var (games, kinds) in new[] { (TwoPlayerGames(), 2), (SoloGames(), 3) })
			{
				foreach (var g in games)
				{
					var ships = g.Game.BoardState.LostFleet.Ships;
					foreach (var ship in ships)
					{
						if (ship.Id == Spaceship.Twilight)
						{
							g.Expect("tiles on the Twilight", null, ship.TechTiles);
							continue;
						}
						g.Expect($"a stack on the {ship.Id}", true, ship.TechTiles != null);
						g.Expect($"tiles of the stack on the {ship.Id}", (4, 4), (ship.TechTiles!.Total, ship.TechTiles.Remaining));
						g.Expect($"the stack on the {ship.Id} is a new tile", true, NewTiles.Contains(ship.TechTiles.Type));
					}
					var dealt = ships.Where(s => s.TechTiles != null).Select(s => s.TechTiles.Type).ToList();
					g.Expect("kinds dealt", kinds, dealt.Count);
					g.Expect("different kinds dealt", kinds, dealt.Distinct().Count());
				}
				var onTheMars = games.Select(g => g.Game.BoardState.LostFleet.Ships.Single(s => s.Id == Spaceship.TFMars).TechTiles.Type).Distinct().Count();
				games[0].Expect("kinds seen on the T F Mars across the games, dealt at random", true, onTheMars >= 2);
			}
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-39")]
		public void EveryShipHoldsOneOfTheEightNewTokensAllDifferent()
		{
			// LF p.6, p.11: one of the new tokens on each ship in play, at random; the 8 are 8 different tokens
			var games = TwoPlayerGames().Concat(SoloGames()).ToList();
			foreach (var g in games)
			{
				var tokens = g.Game.BoardState.LostFleet.Ships.Select(s => s.FederationToken).ToList();
				g.Expect("ships", 3, tokens.Count);
				g.Expect("every token is a new one", true, tokens.All(t => t.HasValue && NewTokens.Contains(t.Value)));
				g.Expect("different tokens", 3, tokens.Distinct().Count());
			}
			var seen = games.SelectMany(g => g.Game.BoardState.LostFleet.Ships.Select(s => s.FederationToken)).Distinct().Count();
			games[0].Expect("tokens seen across the games, dealt at random", true, seen >= 6);
		}

		[Theory]
		[Trait("Rule", "LF-SHIP-38")]
		[InlineData(3)]
		[InlineData(4)]
		public void WithThreeOrFourPlayersTheThreeShipsWithAPlaceHoldTheThreeKinds(int players)
		{
			// LF p.6: the three new tiles go onto the 3 spots of the Rebellion, the T F Mars and the Eclipse, so with all four
			// ships every kind is dealt; LF p.2: 4 of each kind; LF art Boards/Ships: the Twilight has no spot for one
			var games = GamesOf(players);
			foreach (var g in games)
			{
				var ships = g.Game.BoardState.LostFleet.Ships;
				g.Expect("tiles on the Twilight", null, ships.Single(s => s.Id == Spaceship.Twilight).TechTiles);
				foreach (var id in new[] { Spaceship.Rebellion, Spaceship.TFMars, Spaceship.Eclipse })
				{
					var stack = ships.Single(s => s.Id == id).TechTiles;
					g.Expect($"a stack on the {id}", true, stack != null);
					g.Expect($"tiles of the stack on the {id}", (4, 4), (stack!.Total, stack.Remaining));
				}
				var dealt = ships.Where(s => s.TechTiles != null).Select(s => s.TechTiles.Type).OrderBy(t => t).ToList();
				g.Expect("kinds dealt", string.Join(",", NewTiles.OrderBy(t => t)), string.Join(",", dealt));
			}
			var onTheRebellion = games.Select(g => g.Game.BoardState.LostFleet.Ships.Single(s => s.Id == Spaceship.Rebellion).TechTiles.Type).Distinct().Count();
			games[0].Expect("kinds seen on the Rebellion across the games, dealt at random", true, onTheRebellion >= 2);
		}

		[Theory]
		[Trait("Rule", "LF-SHIP-39")]
		[InlineData(3)]
		[InlineData(4)]
		public void WithThreeOrFourPlayersEachOfTheFourShipsHoldsADifferentToken(int players)
		{
			// LF p.6: "Take 4 of the new Federation tokens and distribute them on the 4 spaceships at random"
			var games = GamesOf(players);
			foreach (var g in games)
			{
				var tokens = g.Game.BoardState.LostFleet.Ships.Select(s => s.FederationToken).ToList();
				g.Expect("ships", 4, tokens.Count);
				g.Expect("every token is a new one", true, tokens.All(t => t.HasValue && NewTokens.Contains(t.Value)));
				g.Expect("different tokens", 4, tokens.Distinct().Count());
			}
			var seen = games.SelectMany(g => g.Game.BoardState.LostFleet.Ships.Select(s => s.FederationToken)).Distinct().Count();
			games[0].Expect("tokens seen across the games, dealt at random", true, seen >= 6);
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-40")]
		public void TheNewPiecesNeverMixWithTheBaseOnes()
		{
			// LF p.3: the new tiles are not mixed with the base ones; the supply's tokens stay the base ones (the spec)
			var baseGames = Enumerable.Range(0, Games).Select(_ => RuleGame.Create(2, new GameOptions { GameName = "Base" })).ToList();
			foreach (var g in TwoPlayerGames().Concat(SoloGames()).Concat(baseGames))
			{
				var research = g.Game.BoardState.ResearchBoard;
				var tiles = research.Tracks.Select(t => t.StandardTiles.Type).Concat(research.FreeStandardTiles.Select(t => t.Type)).ToList();
				g.Expect("standard tiles of the research board", 9, tiles.Count);
				g.Expect("the research board holds base tiles only", true, tiles.All(t => (int)t is >= 0 and <= 8));
				var supply = g.Game.BoardState.Federations.Tokens.Select(t => t.Type).ToList();
				g.Expect("piles of the supply", 6, supply.Count);
				g.Expect("the supply holds base tokens only", true, supply.All(t => (int)t is >= 0 and <= 5));
				var terraforming = research.Tracks.Single(t => t.Id == ResearchTrackType.Terraformation).Federation;
				g.Expect("the terraforming area's token is a base token", true, (int)terraforming is >= 0 and <= 5);
			}
			foreach (var g in baseGames)
			{
				g.Expect("ships of a base game", null, g.Game.BoardState.LostFleet);
			}

			Assert.Equal(NewTiles, GameCatalog.OnShips<StandardTechnologyTileType>(Expansion.LostFleet));
			Assert.Equal(NewTokens, GameCatalog.OnShips<FederationTokenType>(Expansion.LostFleet));
			Assert.Empty(GameCatalog.OnShips<StandardTechnologyTileType>(Expansion.None));
			Assert.Empty(GameCatalog.OnShips<FederationTokenType>(Expansion.None));
			foreach (var expansion in new[] { Expansion.None, Expansion.LostFleet })
			{
				Assert.Equal(9, GameCatalog.InPlay<StandardTechnologyTileType>(expansion).Count);
				Assert.Equal(7, GameCatalog.InPlay<FederationTokenType>(expansion).Count);
			}
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void TheRuleTestsBoardsHoldTheirPieces()
		{
			var twoPlayers = RuleGame.StartLostFleet(Race.Terrans, Race.Xenos);
			var solo = RuleGame.StartLostFleetSolo(Race.Terrans, Race.Itars);

			ExpectPieces(twoPlayers, Spaceship.Twilight, null, FederationTokenType.ShipTechnologyTile);
			ExpectPieces(twoPlayers, Spaceship.TFMars, StandardTechnologyTileType.ImmediateMineWith2Steps, FederationTokenType.ShipMineWith3Steps);
			ExpectPieces(twoPlayers, Spaceship.Eclipse, StandardTechnologyTileType.PassiveRange1, FederationTokenType.ShipMineAnyRange);
			ExpectPieces(solo, Spaceship.Rebellion, StandardTechnologyTileType.Immediate1Ore3Knowledge, FederationTokenType.ShipPowerTokens);
			ExpectPieces(solo, Spaceship.TFMars, StandardTechnologyTileType.ImmediateMineWith2Steps, FederationTokenType.ShipMineWith3Steps);
			ExpectPieces(solo, Spaceship.Eclipse, StandardTechnologyTileType.PassiveRange1, FederationTokenType.ShipMineAnyRange);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void DictatedPiecesAreOnTheirShips()
		{
			var ships = new[]
			{
				new DictatedShip { Ship = Spaceship.Twilight, FederationToken = FederationTokenType.ShipPoints },
				new DictatedShip { Ship = Spaceship.TFMars, TechTile = StandardTechnologyTileType.PassiveRange1, FederationToken = FederationTokenType.ShipCredits },
				new DictatedShip { Ship = Spaceship.Eclipse, TechTile = StandardTechnologyTileType.Immediate1Ore3Knowledge, FederationToken = FederationTokenType.ShipKnowledge },
			};
			var command = new CreateGameCommand
			{
				PlayerIds = new[] { RuleGame.SeatId(2) },
				Options = new GameOptions { GameName = "Ship pieces", Expansion = Expansion.LostFleet },
				Setup = new DictatedSetup { Ships = ships },
			};

			var g = RuleGame.Create(command, RuleGame.SeatId(1));

			g.Expect("ships", 3, g.Game.BoardState.LostFleet.Ships.Count);
			ExpectPieces(g, Spaceship.Twilight, null, FederationTokenType.ShipPoints);
			ExpectPieces(g, Spaceship.TFMars, StandardTechnologyTileType.PassiveRange1, FederationTokenType.ShipCredits);
			ExpectPieces(g, Spaceship.Eclipse, StandardTechnologyTileType.Immediate1Ore3Knowledge, FederationTokenType.ShipKnowledge);
		}

		/// <summary>The ship's stack (4 of 4, or none) and its token.</summary>
		private static void ExpectPieces(RuleGame g, Spaceship id, StandardTechnologyTileType? tile, FederationTokenType token)
		{
			var ship = g.Game.BoardState.LostFleet.Ships.Single(s => s.Id == id);
			g.Expect($"tile on the {id}", tile, ship.TechTiles?.Type);
			if (tile.HasValue)
			{
				g.Expect($"tiles of the stack on the {id}", (4, 4), (ship.TechTiles!.Total, ship.TechTiles.Remaining));
			}
			g.Expect($"token on the {id}", token, ship.FederationToken);
		}
	}
}
