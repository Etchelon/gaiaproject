using System;
using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Commands;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Automa;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Board;
using Rules.Test.Scenario;
using Xunit;
using static Rules.Test.Scenario.RuleSteps;

namespace Rules.Test.LostFleet
{
	/// <summary>
	/// The Automa's three spaceship tiles of the solo game (LF p.11, p.12). The person is P1 and Terrans, the Automa Itars,
	/// on the solo board of Boards.LostFleet (the Rebellion on I1-0, the T F Mars on I3-0, the Eclipse on I5-0); the
	/// Automa's shuttle is on the Eclipse unless a test names another ship.
	/// </summary>
	public class AutomaShipTilesTests
	{
		private const string NextToEclipse = "7outlined-18";

		[Fact]
		[Trait("Rule", "LF-SHIP-33")]
		public void TheTilesLieInTheirOrderWithOneActionSideUp()
		{
			// LF p.11: left to right Rebellion, Eclipse, T F Mars; the tile of the ship the Automa has explored lies action side up
			var g = RuleGame.StartLostFleetSolo(Race.Terrans, Race.Itars);
			var game = g.Game;
			var automa = game.Players.Single(p => p.IsAutoma);
			var person = game.Players.Single(p => !p.IsAutoma);

			g.Expect("the tiles", "Rebellion ship, Eclipse action [], TFMars ship", Tiles(game));
			g.Expect("the Automa's shuttles on ships", "Eclipse:1", AutomaShuttles(game));
			g.Expect("shuttles left of the Automa", 2, LostFleetRules.ShuttlesLeft(game, automa));
			g.Expect("shuttles left of the person", 2, LostFleetRules.ShuttlesLeft(game, person));

			var mars = RuleGame.StartLostFleetSolo(Race.Terrans, Race.Itars, Spaceship.TFMars);
			mars.Expect("the tiles with the Automa on the T F Mars", "Rebellion ship, Eclipse ship, TFMars action []", Tiles(mars.Game));
			mars.Expect("the Automa's shuttles on ships", "TFMars:1", AutomaShuttles(mars.Game));
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-33")]
		public void ARandomSoloGamePutsTheAutomaOnOneOfItsThreeShips()
		{
			// LF p.11: one tile, at random, starts action side up. Properties only: the board is drawn at random
			var drawn = new HashSet<Spaceship>();
			for (var i = 0; i < 60; i++)
			{
				var g = RuleGame.Create(1, SoloOptions());
				var game = g.Game;
				var inPlay = game.BoardState.LostFleet.Ships.Select(s => s.Id).ToList();
				var shuttles = game.BoardState.LostFleet.Ships
					.SelectMany(s => s.Shuttles.Where(sh => sh.PlayerId == PlayerInGame.AutomaId).Select(sh => (s.Id, sh.Space)))
					.ToList();
				var tiles = AutomaShipTiles.Of(game);

				g.Expect("shuttles of the Automa on ships", 1, shuttles.Count);
				g.Expect("space of the Automa's shuttle", 1, shuttles[0].Space);
				g.Expect("the Automa's ship is in play", true, inPlay.Contains(shuttles[0].Id));
				g.Expect("tiles action side up", 1, tiles.Count(t => t.ActionSide));
				g.Expect("the tile action side up is the Automa's ship", shuttles[0].Id, tiles.Single(t => t.ActionSide).Ship);
				g.Expect("order of the tiles", "Rebellion, Eclipse, TFMars", string.Join(", ", tiles.Select(t => t.Ship)));
				drawn.Add(shuttles[0].Id);
			}
			Assert.Equal(new[] { Spaceship.Rebellion, Spaceship.TFMars, Spaceship.Eclipse }.OrderBy(s => s), drawn.OrderBy(s => s));
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-06")]
		public void APersonArrivingAfterTheAutomaChargesThePowerOfSpaceTwo()
		{
			// Author's call 1: the Automa's shuttle stands on space 1 of the Eclipse, so the person lands on space 2 and charges
			// its 2 power (LF art Boards/Ships), after paying 5 VP (LF p.9)
			var g = Solo()
				.PlaceBuilding(Race.Terrans, NextToEclipse, BuildingType.Mine)
				.Edit(Race.Terrans, state =>
				{
					state.Points = 10;
					SetPower(state, 4, 0, 0);
				});

			g.Play(Race.Terrans, new ExploreSpaceshipAction { Ship = Spaceship.Eclipse });

			var terrans = g.Player(Race.Terrans).Id;
			g.Expect("the person's space on the Eclipse", 2, LostFleetRules.Ship(g.Game, Spaceship.Eclipse).Shuttles.Single(s => s.PlayerId == terrans).Space);
			g.Expect("Terrans' points", 5, g.Player(Race.Terrans).State.Points);
			ExpectPower(g, Race.Terrans, 2, 2, 0);
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-31")]
		public void AShipActionThePersonUsesIsMarkedOnTheAutomasTile()
		{
			// LF p.11: whenever the person uses an action on a spaceship, the space is marked on the Automa's tile
			var eclipse = Solo().Edit(Race.Terrans, state => state.Resources.Qic = 2);
			WithShuttle(eclipse, Race.Terrans, Spaceship.Eclipse, 2);
			eclipse.Play(Race.Terrans, Use(Spaceship.Eclipse, 1));
			eclipse.Expect("the tiles", "Rebellion ship, Eclipse action [1], TFMars ship", Tiles(eclipse.Game));

			// LF p.12: a tile spaceship side up shows no spaces; the marks arrive when the Automa explores the ship
			var rebellion = Solo().Edit(Race.Terrans, state => state.Resources.Knowledge = 2);
			WithShuttle(rebellion, Race.Terrans, Spaceship.Rebellion, 1);
			rebellion.Play(Race.Terrans, Use(Spaceship.Rebellion, 3));
			rebellion.Expect("the Rebellion's space is used", "3", string.Join(", ", LostFleetRules.Ship(rebellion.Game, Spaceship.Rebellion).UsedActions));
			rebellion.Expect("the tiles", "Rebellion ship, Eclipse action [], TFMars ship", Tiles(rebellion.Game));
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-34")]
		public void TheMarksLeaveAtTheEndOfTheRound()
		{
			// LF p.12: at the end of the round the power tokens are removed with the action tokens. The Automa's turns before
			// round 2 must not explore the Rebellion nor cover a space, which an Itars Automa's power / Q.I.C. action and faction
			// action can: its decks of rounds 1 and 2, shuffled at creation, are arranged to cards that upgrade or research
			var g = Solo().Edit(Race.Terrans, state => state.Resources.Qic = 2).EditGame(game =>
			{
				foreach (var deck in game.GetPlayer(PlayerInGame.AutomaId).Automa.Decks.Take(2))
				{
					deck.Cards = new List<int> { 1, 2, 10, 11, 3, 7, 15, 17 };
				}
			});
			WithShuttle(g, Race.Terrans, Spaceship.Eclipse, 2);
			g.Play(Race.Terrans, Use(Spaceship.Eclipse, 1));
			g.Expect("the tiles in round 1", "Rebellion ship, Eclipse action [1], TFMars ship", Tiles(g.Game));

			g.SkipToRound(2);

			g.Expect("the tiles in round 2", "Rebellion ship, Eclipse action [], TFMars ship", Tiles(g.Game));
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void OnlyASoloGameWithShipsAndNoQicActionHasTiles()
		{
			var baseSolo = RuleGame.Create(1, SoloOptions(Expansion.None));
			Assert.Empty(AutomaShipTiles.Of(baseSolo.Game));

			var twoPlayers = RuleGame.StartLostFleet(Race.Terrans, Race.Xenos);
			Assert.Empty(AutomaShipTiles.Of(twoPlayers.Game));
			twoPlayers.Expect("shuttles on the ships of a 2-player game at its start", 0, twoPlayers.Game.BoardState.LostFleet.Ships.Sum(s => s.Shuttles.Count));

			// Author's call 4: a game stored before this part, whose board still lists its three Q.I.C. actions, has no tile
			var withQicActions = RuleGame.StartLostFleetSolo(Race.Terrans, Race.Itars)
				.EditGame(game => game.BoardState.ResearchBoard.QicActions = Enum.GetValues<QicActionType>()
					.Select(type => new QicActionSpace { Type = type, IsAvailable = true }).ToArray());
			Assert.Empty(AutomaShipTiles.Of(withQicActions.Game));
			// and its Automa chooses as in the base game: the 7 power actions, then the 3 Q.I.C. actions; card 12 is 1 from the
			// right, the last Q.I.C. action
			withQicActions.Expect("card 12 on a board that lists its Q.I.C. actions", new PowerQicStep(null, QicActionType.GainPointsPerPlanetTypes),
				AutomaChoices.ChoosePowerQic(withQicActions.Game, AutomaCards.Get(12)));

			// A game stored before the ships has no LostFleet on its board
			var beforeShips = RuleGame.StartLostFleetSolo(Race.Terrans, Race.Itars).EditGame(game => game.BoardState.LostFleet = null);
			Assert.Empty(AutomaShipTiles.Of(beforeShips.Game));
		}

		private static RuleGame Solo() => RuleGame.StartLostFleetSolo(Race.Terrans, Race.Itars).SkipSetupWithDefaults();

		private static GameOptions SoloOptions(Expansion expansion = Expansion.LostFleet) => new()
		{
			GameName = "Solo",
			Expansion = expansion,
			FactionSelectionMode = RaceSelectionMode.Random,
			Automa = new AutomaOptions(),
		};

		/// <summary>Puts the race's shuttle on a shuttle space of the ship. No rule runs.</summary>
		private static void WithShuttle(RuleGame g, Race race, Spaceship ship, int space)
		{
			var playerId = g.Player(race).Id;
			g.EditGame(game => LostFleetRules.Ship(game, ship).Shuttles.Add(new ShuttleOnShip { PlayerId = playerId, Space = space }));
		}

		private static ShipActionAction Use(Spaceship ship, int space) => new() { Ship = ship, Space = space };

		/// <summary>"Rebellion ship, Eclipse action [1], TFMars ship": each tile's ship, side and marks, in the order of Of.</summary>
		private static string Tiles(GaiaProjectGame game)
		{
			return string.Join(", ", AutomaShipTiles.Of(game).Select(t => t.ActionSide ? $"{t.Ship} action [{string.Join(", ", t.Marked)}]" : $"{t.Ship} ship"));
		}

		private static string AutomaShuttles(GaiaProjectGame game)
		{
			return string.Join(", ", game.BoardState.LostFleet.Ships
				.SelectMany(s => s.Shuttles.Where(sh => sh.PlayerId == PlayerInGame.AutomaId).Select(sh => $"{s.Id}:{sh.Space}")));
		}
	}
}
