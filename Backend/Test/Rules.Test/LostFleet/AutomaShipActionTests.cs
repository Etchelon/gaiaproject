using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Commands;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Automa;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Board;
using GaiaProject.Engine.Model.Decisions;
using Rules.Test.Scenario;
using Xunit;
using static Rules.Test.Scenario.RuleSteps;

namespace Rules.Test.LostFleet
{
	/// <summary>
	/// The Automa's "power / Q.I.C. action" with its spaceship tiles (LF p.11, p.12). The games are solo games of the Terrans
	/// (P1) against an Itars Automa on the solo board of Boards.LostFleet (the Rebellion on I1-0, the T F Mars on I3-0, the
	/// Eclipse on I5-0), in round 1; the Automa's first shuttle stands on space 1 of the ship each test names. "N from the
	/// right" is a support card whose Count is N and whose CountDirection is Left: card 12 is 1, card 9 is 2, card 14 is 3,
	/// card 4 is 4 and card 5 is 5; card 16 is "3 from the left" and card 3 too.
	/// </summary>
	public class AutomaShipActionTests
	{
		[Fact]
		[Trait("Rule", "LF-SHIP-35")]
		public void TheTilesCountAfterThePowerActions()
		{
			// LF p.11's picture: the T F Mars' tile action side up, nothing covered. Left to right: the 7 power actions, the
			// Rebellion, the Eclipse, the T F Mars' spaces 1, 2 and 3
			var g = Solo(Spaceship.TFMars);
			g.Expect("card 4, 4 from the right", new ExploreShipStep(Spaceship.Eclipse), Choose(g, 4));
			g.Expect("card 5, 5 from the right", new ExploreShipStep(Spaceship.Rebellion), Choose(g, 5));
			g.Expect("card 12, 1 from the right", new ShipSpaceStep(Spaceship.TFMars, 3, 2), Choose(g, 12));
			g.Expect("card 14, 3 from the right", new ShipSpaceStep(Spaceship.TFMars, 1, null), Choose(g, 14));
			g.Expect("card 16, 3 from the left", new PowerQicStep(PowerActionType.Gain2Ores, null), Choose(g, 16));
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-35")]
		public void OnlyUncoveredSpacesOfAnActionSideCount()
		{
			// LF p.12's picture: the Rebellion spaceship side up, the Eclipse action side up with nothing covered, the T F Mars'
			// three spaces covered. Left to right: the 7 power actions, the Rebellion, the Eclipse's spaces 1, 2 and 3
			var g = Solo(Spaceship.TFMars).EditGame(game =>
			{
				var eclipse = LostFleetRules.Ship(game, Spaceship.Eclipse);
				eclipse.Shuttles.Add(new ShuttleOnShip { PlayerId = PlayerInGame.AutomaId, Space = LostFleetRules.LowestFreeSpace(eclipse) });
				LostFleetRules.Ship(game, Spaceship.TFMars).UsedActions.AddRange(new[] { 1, 2, 3 });
			});
			g.Expect("the tiles", "Rebellion ship, Eclipse action [], TFMars action [1, 2, 3]", Tiles(g.Game));
			g.Expect("card 14, 3 from the right: the Eclipse's Q.I.C. action", new ShipSpaceStep(Spaceship.Eclipse, 1, null), Choose(g, 14));
			g.Expect("card 4, 4 from the right", new ExploreShipStep(Spaceship.Rebellion), Choose(g, 4));

			// LF p.11: a space the person used is marked on the tile, so it is no option either
			g.Edit(Race.Terrans, state => state.Resources.Credits = 6);
			WithShuttle(g, Race.Terrans, Spaceship.Eclipse);
			g.Play(Race.Terrans, Use(Spaceship.Eclipse, 3));
			g.Expect("card 12, 1 from the right", new ShipSpaceStep(Spaceship.Eclipse, 2, 1), Choose(g, 12));
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-14")]
		public void TheAutomaExploresForFree()
		{
			// LF p.11: the Automa explores at no cost; the author's call 2: on the lowest free space, with no range (no planet of
			// the Automa is moved near the Rebellion) and no power charged
			var g = Solo();
			var before = AutomaGains(g.Game);
			g.EditGame(game => AutomaStepApplier.Apply(game, new ExploreShipStep(Spaceship.Rebellion), actionId: 1));
			g.Expect("the Automa's shuttles on ships", "Rebellion:1, Eclipse:1", AutomaShuttles(g.Game));
			g.Expect("the Automa's VP, resources, power and research", before, AutomaGains(g.Game));
			g.Expect("shuttles left of the Automa", 1, LostFleetRules.ShuttlesLeft(g.Game, g.Game.GetPlayer(PlayerInGame.AutomaId)));

			// After the person, on space 2 of the Rebellion, still gaining nothing for it
			var second = Solo();
			WithShuttle(second, Race.Terrans, Spaceship.Rebellion);
			var beforeSecond = AutomaGains(second.Game);
			second.EditGame(game => AutomaStepApplier.Apply(game, new ExploreShipStep(Spaceship.Rebellion), actionId: 1));
			second.Expect("the Automa's shuttles on ships", "Rebellion:2, Eclipse:1", AutomaShuttles(second.Game));
			second.Expect("the Automa's VP, resources, power and research", beforeSecond, AutomaGains(second.Game));
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-36")]
		public void TheTileIsTurnedAndShowsWhatWasUsedThisRound()
		{
			// LF p.12: the tile is turned to its action side and the spaces of the ship already used this round are covered at once
			var g = Solo(Spaceship.TFMars).Edit(Race.Terrans, state => state.Resources.Knowledge = 2);
			WithShuttle(g, Race.Terrans, Spaceship.Rebellion);
			g.Play(Race.Terrans, Use(Spaceship.Rebellion, 3));
			g.Expect("the tiles before", "Rebellion ship, Eclipse ship, TFMars action []", Tiles(g.Game));

			g.EditGame(game => AutomaStepApplier.Apply(game, new ExploreShipStep(Spaceship.Rebellion), actionId: 1));

			g.Expect("the tiles after", "Rebellion action [3], Eclipse ship, TFMars action []", Tiles(g.Game));
			// Left to right: the 7 power actions, the Rebellion's spaces 1 and 2, the Eclipse, the T F Mars' spaces 1, 2 and 3
			g.Expect("card 5, 5 from the right", new ShipSpaceStep(Spaceship.Rebellion, 2, 1), Choose(g, 5));
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-37")]
		public void ASpaceTheAutomaTakesIsCoveredWithItsFreeLeftNeighbour()
		{
			// LF p.12: the space and the empty one directly to its left are covered, the ship's spaces with them; no benefit
			var g = Solo().Edit(Race.Terrans, state =>
			{
				SetPower(state, 0, 0, 3);
				state.Resources.Knowledge = 2;
				state.Resources.Credits = 6;
				state.Resources.Qic = 2;
			});
			WithShuttle(g, Race.Terrans, Spaceship.Eclipse);
			var before = AutomaGains(g.Game);

			g.EditGame(game => AutomaStepApplier.Apply(game, new ShipSpaceStep(Spaceship.Eclipse, 3, 2), actionId: 1));

			g.Expect("Eclipse spaces used", "2, 3", UsedOn(g.Game, Spaceship.Eclipse));
			foreach (var space in new[] { 2, 3 })
			{
				var refusal = g.Refuses(Race.Terrans, Use(Spaceship.Eclipse, space), "already used this round");
				g.Expect($"space {space} refused without an exception", true, refusal.Clean);
			}
			g.Play(Race.Terrans, Use(Spaceship.Eclipse, 1));
			g.Expect("Eclipse spaces used", "1, 2, 3", UsedOn(g.Game, Spaceship.Eclipse));
			g.Expect("the Automa's VP, resources, power and research", before, AutomaGains(g.Game));

			// Nothing used: the space 1 has no space to its left
			var free = Solo();
			free.Expect("card 4, the Eclipse's space 1", new ShipSpaceStep(Spaceship.Eclipse, 1, null), Choose(free, 4));

			// The space 2 used: the space 3 covers nothing more, never the space 1 (the author's call 3). Left to right: the 7
			// power actions, the Rebellion, the Eclipse's spaces 1 and 3, the T F Mars
			var used = Solo().EditGame(game => LostFleetRules.Ship(game, Spaceship.Eclipse).UsedActions.Add(2));
			used.Expect("card 9, the Eclipse's space 3", new ShipSpaceStep(Spaceship.Eclipse, 3, null), Choose(used, 9));
			used.Expect("card 14, the Eclipse's space 1", new ShipSpaceStep(Spaceship.Eclipse, 1, null), Choose(used, 14));
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void AWholeAutomaTurnExploresThroughATile()
		{
			// The round's deck starts with card 4 then card 12: the first turn's action card is the second card (12, power /
			// Q.I.C., 3 VP), its support card the first (4, "4 from the right"). With the person's power action taken the
			// options are 6 power actions, the Rebellion, the Eclipse, the T F Mars' spaces 1, 2 and 3: the Eclipse
			var g = Solo(Spaceship.TFMars).Edit(Race.Terrans, state => SetPower(state, 0, 0, 3));
			g.EditGame(game =>
			{
				var automa = game.GetPlayer(PlayerInGame.AutomaId).Automa;
				var deck = automa.Decks[0];
				deck.Cards = new[] { 4, 12 }.Concat(deck.Cards.Where(c => c != 4 && c != 12)).ToList();
				automa.Drawn = 0;
			});
			var before = AutomaGains(g.Game);
			var points = g.Game.GetPlayer(PlayerInGame.AutomaId).State.Points;

			g.Play(Race.Terrans, new PowerAction { ActionId = PowerActionType.Gain2PowerTokens });
			g.Play(Race.Terrans, new PassTurnAction());

			var game = g.Game;
			g.Expect("the Automa's shuttles on ships", "TFMars:1, Eclipse:1", AutomaShuttles(game));
			g.Expect("the Automa's VP", points + 3, game.GetPlayer(PlayerInGame.AutomaId).State.Points);
			g.Expect("the Automa's resources, power and research", Without(before, "VP"), Without(AutomaGains(game), "VP"));
			g.Expect("ship spaces used", "", string.Join(", ", game.BoardState.LostFleet.Ships.SelectMany(s => s.UsedActions)));
			g.Expect("the log of the Automa's turn", "plays card 12 with support card 4: explores the Eclipse", game.GameLogs.Last(l => l.Message.Contains("plays card")).Message);
			g.Expect("the active player", Race.Terrans, g.ActiveRace);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void TheAutomasShipStepsRecordTheirMoveEvents()
		{
			// With an action id the steps record what the log of the turn shows: the shuttle on the ship's hex, then the spaces
			// covered with the one chosen first
			var g = Solo().Edit(Race.Terrans, state => SetPower(state, 0, 0, 3));
			g.Play(Race.Terrans, new PowerAction { ActionId = PowerActionType.Gain2PowerTokens });
			var actionId = g.Game.Actions.Last().Id;
			var eventsBefore = ShipEvents(g.Game).Count();
			var rebellionHex = g.Game.BoardState.Map.Hexes.Single(h => h.Spaceship == Spaceship.Rebellion).Id;

			g.EditGame(game =>
			{
				AutomaStepApplier.Apply(game, new ExploreShipStep(Spaceship.Rebellion), actionId);
				AutomaStepApplier.Apply(game, new ShipSpaceStep(Spaceship.Eclipse, 3, 2), actionId);
			});

			g.Expect("the events recorded", $"ShuttlePlaced {rebellionHex}; ActionSpaceUsed Ship 33; ActionSpaceUsed Ship 32", string.Join("; ", ShipEvents(g.Game).Skip(eventsBefore)));
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void TheXenosAutomaTakesItsSecondOptionOnTheBoardTheFirstLeft()
		{
			// The Xenos take a second power / Q.I.C. action: after the Eclipse is explored "4 from the right" is its space 3
			var g = RuleGame.StartLostFleetSolo(Race.Terrans, Race.Xenos, Spaceship.TFMars).SkipSetupWithDefaults();
			var game = g.Game;

			var plan = AutomaPlanner.PlanCardTurn(game, AutomaCards.Get(12), AutomaCards.Get(4));

			Assert.Equal(new AutomaStep[] { new ExploreShipStep(Spaceship.Eclipse), new ShipSpaceStep(Spaceship.Eclipse, 3, 2) }, plan.Steps);
			g.Expect("the summary", "explores the Eclipse, then takes the credit action of the Eclipse and covers its power action", plan.Summary);
			g.Expect("the Automa's shuttles in the game planned on", "TFMars:1", AutomaShuttles(game));
			g.Expect("Eclipse spaces used in the game planned on", "", UsedOn(game, Spaceship.Eclipse));
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void WithEverythingCoveredTheAutomaDoesNothing()
		{
			// Every power action taken, the Automa on all three ships and every space covered: no option, and no exception
			var g = Solo().EditGame(game =>
			{
				foreach (var action in game.BoardState.ResearchBoard.PowerActions)
				{
					action.IsAvailable = false;
				}
				foreach (var ship in game.BoardState.LostFleet.Ships)
				{
					if (ship.Shuttles.All(s => s.PlayerId != PlayerInGame.AutomaId))
					{
						ship.Shuttles.Add(new ShuttleOnShip { PlayerId = PlayerInGame.AutomaId, Space = LostFleetRules.LowestFreeSpace(ship) });
					}
					ship.UsedActions.AddRange(new[] { 1, 2, 3 });
				}
			});
			foreach (var card in AutomaCards.All)
			{
				Assert.Null(AutomaChoices.ChoosePowerQic(g.Game, card));
			}

			var plan = AutomaPlanner.PlanCardTurn(g.Game, AutomaCards.Get(12), AutomaCards.Get(5));
			Assert.Empty(plan.Steps);
			g.Expect("the summary", "no power or Q.I.C. action left", plan.Summary);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void ARollbackReplaysAnAutomaTurnWithItsTile()
		{
			// A rollback rebuilds the game from its stored start and replays the stored moves: what EditGame arranges is not in
			// that start, so this test arranges nothing and plays legal moves only. The Automa's deck is shuffled at creation,
			// so fresh games are played until the Automa's first turn takes a tile option (about one game in six)
			for (var attempt = 0; attempt < 100; attempt++)
			{
				var g = RuleGame.StartLostFleetSolo(Race.Terrans, Race.Itars).SkipSetupWithDefaults();
				// The Terrans reach the Rebellion from 1-7 with their starting Q.I.C., for 5 of their 10 VP
				g.Play(Race.Terrans, Explore(Spaceship.Rebellion));
				g.Play(Race.Terrans, new PassTurnAction());
				var game = g.Game;
				var automaShuttles = game.BoardState.LostFleet.Ships.Sum(s => s.Shuttles.Count(sh => sh.PlayerId == PlayerInGame.AutomaId));
				var tookATileOption = automaShuttles > 1 || game.BoardState.LostFleet.Ships.Any(s => s.UsedActions.Count > 0);
				if (!tookATileOption)
				{
					continue;
				}

				var passId = game.Actions.Last(a => a.PlayerId == g.Player(Race.Terrans).Id).Id;
				var after = RollbackSummary(game);
				// One more move of the Terrans, which the rollback undoes
				if (g.Game.ActivePlayer?.Actions.PendingDecision is ChargePowerDecision)
				{
					AnswerOffers(g);
				}
				else
				{
					g.Play(Race.Terrans, Pass(FreeBooster(g)));
				}

				// A rollback to a move that ended the turn plays the Automa's turn again from the stored deck, its tile option included
				g.Expect("the game rolled back to the Terrans' end of turn", after, RollbackSummary(g.GameAtAction(passId)));
				return;
			}
			Assert.Fail("the Automa took no tile option in 100 games");
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void ABaseSoloGameChoosesAsBefore()
		{
			// A base solo game counts the research board's ten spaces: the 7 power actions, then the 4, 3 and 2 Q.I.C. actions
			var g = RuleGame.Create(1, new GameOptions
			{
				GameName = "Solo",
				Expansion = Expansion.None,
				FactionSelectionMode = RaceSelectionMode.Random,
				Automa = new AutomaOptions(),
			});
			g.Expect("card 5, 5 from the right", new PowerQicStep(PowerActionType.Gain1TerraformingStep, null), Choose(g, 5));
			g.Expect("card 3, 3 from the left", new PowerQicStep(PowerActionType.Gain2Ores, null), Choose(g, 3));
		}

		[Theory]
		[Trait("Kind", "Other")]
		[InlineData(Spaceship.Rebellion, 1, "Rebellion", "Q.I.C.")]
		[InlineData(Spaceship.Rebellion, 3, "Rebellion", "knowledge")]
		[InlineData(Spaceship.TFMars, 2, "T F Mars", "power")]
		[InlineData(Spaceship.TFMars, 3, "T F Mars", "credit")]
		[InlineData(Spaceship.Twilight, 3, "Twilight", "knowledge")]
		public void TheLogNamesTheShipAndWhatItsSpaceIsPaidWith(Spaceship ship, int space, string name, string kind)
		{
			// LF art Boards/Ships: the cost printed above each space names its action
			Assert.Equal((name, kind), (LostFleetRules.Name(ship), ShipActions.Kind(ship, space)));
		}

		private static RuleGame Solo(Spaceship automaShip = Spaceship.Eclipse) =>
			RuleGame.StartLostFleetSolo(Race.Terrans, Race.Itars, automaShip).SkipSetupWithDefaults();

		private static AutomaStep Choose(RuleGame g, int card) => AutomaChoices.ChoosePowerQic(g.Game, AutomaCards.Get(card));

		/// <summary>Puts the race's shuttle on the ship's lowest free space. No rule runs.</summary>
		private static void WithShuttle(RuleGame g, Race race, Spaceship ship)
		{
			var playerId = g.Player(race).Id;
			g.EditGame(game =>
			{
				var state = LostFleetRules.Ship(game, ship);
				state.Shuttles.Add(new ShuttleOnShip { PlayerId = playerId, Space = LostFleetRules.LowestFreeSpace(state) });
			});
		}

		/// <summary>The active player accepts the power offers that wait for them, one after the other.</summary>
		private static void AnswerOffers(RuleGame g)
		{
			while (g.Game.ActivePlayer?.Actions.PendingDecision is ChargePowerDecision)
			{
				g.Play(g.ActiveRace, new ChargePowerAction { Accepted = true });
			}
		}

		private static ShipActionAction Use(Spaceship ship, int space) => new() { Ship = ship, Space = space };

		private static ExploreSpaceshipAction Explore(Spaceship ship) => new() { Ship = ship };

		/// <summary>The ship's used spaces, in order of number.</summary>
		private static string UsedOn(GaiaProjectGame game, Spaceship ship) => string.Join(", ", LostFleetRules.Ship(game, ship).UsedActions.OrderBy(space => space));

		/// <summary>"Rebellion ship, Eclipse action [1], TFMars ship": each tile's ship, side and marks, in the order of Of.</summary>
		private static string Tiles(GaiaProjectGame game)
		{
			return string.Join(", ", AutomaShipTiles.Of(game).Select(t => t.ActionSide ? $"{t.Ship} action [{string.Join(", ", t.Marked)}]" : $"{t.Ship} ship"));
		}

		/// <summary>"Rebellion:1, Eclipse:1": the Automa's shuttles, ship and space, in the order of the board's ships.</summary>
		private static string AutomaShuttles(GaiaProjectGame game)
		{
			return string.Join(", ", game.BoardState.LostFleet.Ships
				.SelectMany(s => s.Shuttles.Where(sh => sh.PlayerId == PlayerInGame.AutomaId).Select(sh => $"{s.Id}:{sh.Space}")));
		}

		/// <summary>What the Automa could gain, one part per line: its VP, resources, power areas and research levels.</summary>
		private static string AutomaGains(GaiaProjectGame game)
		{
			var state = game.GetPlayer(PlayerInGame.AutomaId).State;
			var r = state.Resources;
			return string.Join("\n", new[]
			{
				$"VP {state.Points}",
				$"resources {r.Credits}c {r.Ores}o {r.Knowledge}k {r.Qic}q",
				$"power {r.Power.Bowl1}/{r.Power.Bowl2}/{r.Power.Bowl3}/{r.Power.GaiaArea}",
				$"research {string.Join("", state.ResearchAdvancements.Select(a => a.Steps))}",
			});
		}

		/// <summary>The shuttle and ship-space events of the log, in order, as "ShuttlePlaced R1-0" and "ActionSpaceUsed Ship 33" (the ship's number and the space).</summary>
		private static IEnumerable<string> ShipEvents(GaiaProjectGame game)
		{
			return game.GameLogs
				.SelectMany(log => (log.Events ?? new List<MoveEvent>()).Concat((log.SubLogs ?? new List<GameLog>()).SelectMany(sub => sub.Events ?? new List<MoveEvent>())))
				.Where(e => e.Kind == MoveEventKind.ShuttlePlaced || (e.Kind == MoveEventKind.ActionSpaceUsed && e.Space == ActionSpaceKind.Ship))
				.Select(e => e.Kind == MoveEventKind.ShuttlePlaced ? $"{e.Kind} {e.HexId}" : $"{e.Kind} {e.Space} {e.SpaceId}");
		}

		private static string Without(string gains, string part) =>
			string.Join("\n", gains.Split('\n').Where(line => !line.StartsWith(part)));

		/// <summary>Every ship's shuttles and used spaces, the power actions still free, and the Automa's VP.</summary>
		private static string RollbackSummary(GaiaProjectGame game)
		{
			var ships = game.BoardState.LostFleet.Ships.Select(s =>
				$"{s.Id} shuttles [{string.Join(", ", s.Shuttles.Select(sh => $"{sh.PlayerId}:{sh.Space}"))}] used [{string.Join(", ", s.UsedActions)}]");
			var free = game.BoardState.ResearchBoard.PowerActions.Where(a => a.IsAvailable).Select(a => a.Type.ToString());
			var automaVp = game.GetPlayer(PlayerInGame.AutomaId).State.Points;
			return $"{string.Join("; ", ships)}; power actions free {string.Join(", ", free)}; Automa {automaVp} VP";
		}
	}
}
