using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Board;
using Rules.Test.Scenario;
using Xunit;

namespace Rules.Test.LostFleet
{
	/// <summary>The spaceship boards in play and the Exploration Shuttles of every player (LF p.6, p.8, p.11).</summary>
	public class ShipsSetupTests
	{
		[Fact]
		[Trait("Rule", "LF-SHIP-01")]
		public void TheShipsOfTheMapAreInPlayWithFourEmptyShuttleSpaces()
		{
			// LF p.6: the game uses the spaceship boards of its spaceship tiles; LF p.11: the solo game has the Rebellion for the Twilight
			var twoPlayers = RuleGame.StartLostFleet(Race.Terrans, Race.Itars);
			var solo = RuleGame.StartLostFleetSolo(Race.Terrans, Race.Itars);

			twoPlayers.Expect("ships with 2 players", Names(new[] { Spaceship.Twilight, Spaceship.TFMars, Spaceship.Eclipse }), Names(ShipsOf(twoPlayers)));
			solo.Expect("ships of the solo game", Names(new[] { Spaceship.Rebellion, Spaceship.TFMars, Spaceship.Eclipse }), Names(ShipsOf(solo)));
			twoPlayers.Expect("shuttles on the ships with 2 players", 0, twoPlayers.Game.BoardState.LostFleet.Ships.Sum(s => s.Shuttles.Count));
			// LF p.11: the Automa has already explored one ship, the Eclipse in the rule tests
			solo.Expect("shuttles on the ships of the solo game", 1, solo.Game.BoardState.LostFleet.Ships.Sum(s => s.Shuttles.Count));
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-01")]
		public void ARandomGamesShipsAreThoseOfItsInterspaceHexes()
		{
			// Properties only: the board is drawn at random
			for (var i = 0; i < 10; i++)
			{
				var g = RuleGame.Create(2, new GameOptions { GameName = "Lost Fleet", Expansion = Expansion.LostFleet });
				var onTheMap = g.Game.BoardState.Map.Hexes.Where(h => h.Spaceship.HasValue).Select(h => h.Spaceship!.Value).OrderBy(s => s).ToArray();

				g.Expect("ships of a random game", Names(onTheMap), Names(ShipsOf(g)));
				g.Expect("number of ships", 3, onTheMap.Length);
			}
		}

		[Theory]
		[Trait("Rule", "LF-SHIP-01")]
		[InlineData(3)]
		[InlineData(4)]
		public void WithThreeOrFourPlayersAllFourSpaceshipsAreInPlay(int players)
		{
			// LF p.6: with 3 or 4 players "place all 4 spaceships near the gameboard". Properties only: the board is drawn at random
			var all = Names(new[] { Spaceship.Twilight, Spaceship.Rebellion, Spaceship.TFMars, Spaceship.Eclipse }.OrderBy(s => s).ToArray());
			for (var i = 0; i < 20; i++)
			{
				var g = RuleGame.Create(players, new GameOptions { GameName = "Lost Fleet", Expansion = Expansion.LostFleet });
				var onTheMap = g.Game.BoardState.Map.Hexes.Where(h => h.Spaceship.HasValue).Select(h => h.Spaceship!.Value).OrderBy(s => s).ToArray();

				g.Expect($"ships of a {players}-player game", all, Names(ShipsOf(g).OrderBy(s => s).ToArray()));
				g.Expect($"ships on the map of a {players}-player game", all, Names(onTheMap));
			}
		}

		[Theory]
		[Trait("Rule", "LF-SHIP-02")]
		[InlineData(3)]
		[InlineData(4)]
		public void WithThreeOrFourPlayersEachPlayerHasThreeShuttles(int players)
		{
			// LF p.8: 3 Exploration Shuttles each, 2 only in a 2-player game. Base factions: the Moweyds' shuttles are not dealt
			var races = new[] { Race.Terrans, Race.Itars, Race.Xenos, Race.Bescods }.Take(players).ToArray();
			var g = RuleGame.StartLostFleet(races);

			g.Expect("players", players, g.Game.Players.Count);
			foreach (var player in g.Game.Players)
			{
				g.Expect($"shuttles of {player.Id}", 3, LostFleetRules.Shuttles(g.Game, player));
				g.Expect($"shuttles left of {player.Id} before any move", 3, LostFleetRules.ShuttlesLeft(g.Game, player));
			}
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-02")]
		public void EveryoneHasTheirShuttles()
		{
			// LF p.8: 2 shuttles each with 2 players; LF p.11: the Automa has 3; the solo person has 2 (author's call: the 2-player setup)
			var twoPlayers = RuleGame.StartLostFleet(Race.Terrans, Race.Itars);
			var solo = RuleGame.StartLostFleetSolo(Race.Terrans, Race.Itars);
			var automa = solo.Game.Players.Single(p => p.IsAutoma);
			var person = solo.Game.Players.Single(p => !p.IsAutoma);

			foreach (var player in twoPlayers.Game.Players)
			{
				twoPlayers.Expect($"shuttles of {player.Id}", 2, LostFleetRules.Shuttles(twoPlayers.Game, player));
				twoPlayers.Expect($"shuttles left of {player.Id}", 2, LostFleetRules.ShuttlesLeft(twoPlayers.Game, player));
			}
			solo.Expect("shuttles of the person", 2, LostFleetRules.Shuttles(solo.Game, person));
			solo.Expect("shuttles of the Automa", 3, LostFleetRules.Shuttles(solo.Game, automa));
			solo.Expect("shuttles left of the Automa, one on the ship it has explored", 2, LostFleetRules.ShuttlesLeft(solo.Game, automa));
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void AShuttleOnAShipIsNoLongerLeft()
		{
			var g = RuleGame.StartLostFleet(Race.Terrans, Race.Itars);
			// No move sends a shuttle yet: the position is arranged in the stored game
			g.EditGame(game => LostFleetRules.Ship(game, Spaceship.Eclipse).Shuttles.Add(new ShuttleOnShip { PlayerId = "P1", Space = 1 }));
			var game = g.Game;

			g.Expect("shuttles left after one is sent", 1, LostFleetRules.ShuttlesLeft(game, game.Players.Single(p => p.Id == "P1")));
			g.Expect("shuttles left of the other player", 2, LostFleetRules.ShuttlesLeft(game, game.Players.Single(p => p.Id == "P2")));
			g.Expect("a ship that is not in play", null, LostFleetRules.Ship(game, Spaceship.Rebellion));
		}

		[Theory]
		[Trait("Kind", "Other")]
		[InlineData(1, 0)]
		[InlineData(2, 2)]
		[InlineData(3, 2)]
		[InlineData(4, 3)]
		public void ASpaceChargesThePowerPrintedOnIt(int space, int power)
		{
			// LF art Boards/Ships/*.webp: 0, 2, 2, 3 on every ship
			Assert.Equal(power, LostFleetRules.PowerOfSpace(space));
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void ABaseGameHasNoShipsAndNoShuttles()
		{
			var g = RuleGame.Start(Race.Terrans, Race.Itars);

			g.Expect("lost fleet state of a base game", null, g.Game.BoardState.LostFleet);
			g.Expect("ship of a base game", null, LostFleetRules.Ship(g.Game, Spaceship.Eclipse));
			foreach (var player in g.Game.Players)
			{
				g.Expect("shuttles of a base game", 0, LostFleetRules.Shuttles(g.Game, player));
				g.Expect("shuttles left of a base game", 0, LostFleetRules.ShuttlesLeft(g.Game, player));
			}
		}

		private static string Names(Spaceship[] ships) => string.Join(", ", ships);

		private static Spaceship[] ShipsOf(RuleGame g) => g.Game.BoardState.LostFleet.Ships.Select(s => s.Id).ToArray();
	}
}
