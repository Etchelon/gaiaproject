using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Commands;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.ActionHandlers.Rounds;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Board;
using GaiaProject.Engine.Model.Players;
using Rules.Test.Scenario;
using Xunit;
using static Rules.Test.Scenario.RuleSteps;

namespace Rules.Test.LostFleet
{
	/// <summary>
	/// Exploring a Lost Fleet spaceship (LF p.9). The games are on the board of Boards.LostFleet in round 1, the first race
	/// named playing first; the Terrans' starting mines stand on 1-7 and 3-16, the Xenos' on 1-8, 2-10 and 3-18. The ships:
	/// the Eclipse on I5-0, next to the Xenos' 1-8 and to 7outlined-18 (where a mine is placed to bring it in range of
	/// range 1), 3 spaces from 6outlined-15 and 4 from the Terrans' 1-7; the Twilight on I1-0, 2 spaces from the Terrans'
	/// 1-7 and 3 from the Xenos' 2-10; the T F Mars on I3-0, 3 spaces from 1-7 and next to the Ice planet 4-8, itself 4
	/// spaces from both Terrans planets. The Rebellion is not on the 2-player board.
	/// </summary>
	public class ExploreSpaceshipTests
	{
		private const string NextToEclipse = "7outlined-18";
		private const string ThreeFromEclipse = "6outlined-15";
		private const string NextToTFMars = "4-8";

		[Fact]
		[Trait("Rule", "LF-SHIP-03")]
		public void AShipInRangeIsExploredAndQicExtendTheRange()
		{
			// LF p.9: the ship's space must be in range of one of the player's planets; Q.I.C. and range bonuses count as for
			// a mine. With a mine next to the Eclipse, the Terrans' range of 1 reaches it
			var next = Start().PlaceBuilding(Race.Terrans, NextToEclipse, BuildingType.Mine).Edit(Race.Terrans, state => state.Resources.Qic = 0);
			next.Play(Race.Terrans, Explore(Spaceship.Eclipse));
			next.Expect("shuttles on the Eclipse", $"{next.Player(Race.Terrans).Id}:1", ShuttlesOn(next, Spaceship.Eclipse));

			// From 3 spaces the Eclipse needs 1 Q.I.C. (RB p.11: +2 range each)
			var far = Start().PlaceBuilding(Race.Terrans, ThreeFromEclipse, BuildingType.Mine).Edit(Race.Terrans, state => state.Resources.Qic = 0);
			var refusal = far.Refuses(Race.Terrans, Explore(Spaceship.Eclipse), "out of range");
			far.Expect("refused without an exception", true, refusal.Clean);
			far.Edit(Race.Terrans, state => state.Resources.Qic = 1);
			far.Play(Race.Terrans, Explore(Spaceship.Eclipse));
			far.Expect("shuttles on the Eclipse", $"{far.Player(Race.Terrans).Id}:1", ShuttlesOn(far, Spaceship.Eclipse));
			far.Expect("Terrans' Q.I.C. after the range", 0, far.Player(Race.Terrans).State.Resources.Qic);

			// RB p.23: the booster's +3 range brings the Eclipse, 4 spaces from 1-7, in range without Q.I.C.; the bonus is
			// used up by the action, as by a mine
			var boosted = WithTheRangeBooster(RuleGame.StartLostFleet(Race.Terrans, Race.Xenos)).Edit(Race.Terrans, state => state.Resources.Qic = 0);
			boosted.Play(Race.Terrans, new UseRoundBoosterAction());
			var notThisMove = boosted.Refuses(Race.Terrans, Pass(FreeBooster(boosted)), "explore the spaceship");
			boosted.Expect("refused without an exception", true, notThisMove.Clean);
			boosted.Play(Race.Terrans, Explore(Spaceship.Eclipse));
			boosted.Expect("shuttles on the Eclipse", $"{boosted.Player(Race.Terrans).Id}:1", ShuttlesOn(boosted, Spaceship.Eclipse));
			boosted.Expect("Terrans' Q.I.C.", 0, boosted.Player(Race.Terrans).State.Resources.Qic);
			boosted.Expect("Terrans' range after the action", 1, boosted.Player(Race.Terrans).State.NavigationRange);
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-04")]
		public void RangeIsNeverMeasuredFromASpaceship()
		{
			// LF p.9: after exploring the T F Mars, the Ice planet 4-8 next to it is still 4 spaces from every Terrans planet
			var g = Start().Edit(Race.Terrans, state => state.Resources.Qic = 1);
			g.Play(Race.Terrans, Explore(Spaceship.TFMars));
			g.Play(Race.Terrans, new PassTurnAction());
			g.Play(Race.Xenos, Pass(FreeBooster(g)));
			g.Edit(Race.Terrans, state =>
			{
				state.Resources.Qic = 0;
				state.Resources.Ores = 15;
				state.Resources.Credits = 30;
			});

			var refusal = g.Refuses(Race.Terrans, new ColonizePlanetAction { TargetHexId = NextToTFMars }, "range");
			g.Expect("refused without an exception", true, refusal.Clean);
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-05")]
		public void AShuttleLeftAndNoneOnThatShip()
		{
			// LF p.9: never two shuttles of a player on a ship; LF p.8: 2 shuttles each with 2 players
			var g = Start()
				.PlaceBuilding(Race.Terrans, NextToEclipse, BuildingType.Mine)
				.Edit(Race.Terrans, state =>
				{
					state.Points = 20;
					state.Resources.Qic = 1;
				});
			g.Play(Race.Terrans, Explore(Spaceship.Eclipse));
			g.Play(Race.Terrans, new PassTurnAction());
			g.Play(Race.Xenos, Pass(FreeBooster(g)));

			var twice = g.Refuses(Race.Terrans, Explore(Spaceship.Eclipse), "already have");
			g.Expect("refused without an exception", true, twice.Clean);

			g.Play(Race.Terrans, Explore(Spaceship.Twilight));
			g.Play(Race.Terrans, new PassTurnAction());
			var none = g.Refuses(Race.Terrans, Explore(Spaceship.TFMars), "no Exploration Shuttle left");
			g.Expect("refused without an exception", true, none.Clean);
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-06")]
		public void TheLowestFreeSpaceAndItsPower()
		{
			// LF p.9; LF art Boards/Ships: the first shuttle on space 1 charges nothing; space 2 charges 2
			var g = Start()
				.PlaceBuilding(Race.Terrans, NextToEclipse, BuildingType.Mine)
				.Edit(Race.Terrans, state => SetPower(state, 4, 0, 0))
				.Edit(Race.Xenos, state => SetPower(state, 4, 0, 0));
			g.Play(Race.Terrans, Explore(Spaceship.Eclipse));
			g.Expect("shuttles on the Eclipse", $"{g.Player(Race.Terrans).Id}:1", ShuttlesOn(g, Spaceship.Eclipse));
			ExpectPower(g, Race.Terrans, 4, 0, 0);
			g.Play(Race.Terrans, new PassTurnAction());

			g.Play(Race.Xenos, Explore(Spaceship.Eclipse));
			g.Expect("shuttles on the Eclipse", $"{g.Player(Race.Terrans).Id}:1, {g.Player(Race.Xenos).Id}:2", ShuttlesOn(g, Spaceship.Eclipse));
			ExpectPower(g, Race.Xenos, 2, 2, 0);

			// Spaces 3 and 4, behind shuttles of other players arranged on the Twilight
			ExpectTheLandingSpace(new[] { "X1", "X2" }, 3, (2, 2, 0));
			ExpectTheLandingSpace(new[] { "X1", "X2", "X3" }, 4, (1, 3, 0));
		}

		[Theory]
		[Trait("Rule", "LF-SHIP-07")]
		[InlineData(Race.Terrans)]
		[InlineData(Race.Xenos)]
		[InlineData(Race.Ivits)]
		[InlineData(Race.Lantids)]
		[InlineData(Race.Ambas)]
		[InlineData(Race.Gleens)]
		[InlineData(Race.HadschHallas)]
		[InlineData(Race.Bescods)]
		[InlineData(Race.Firaks)]
		[InlineData(Race.Geodens)]
		// LF art Races/Exploration: the four new boards ask 5 VP
		[InlineData(Race.Darkanians)]
		[InlineData(Race.Tinkeroids)]
		[InlineData(Race.Moweyds)]
		[InlineData(Race.SpaceGiants)]
		public void DeployingAShuttleCostsFiveVictoryPoints(Race race)
		{
			// LF p.9: 5 VP; the author's call: points cannot go below 0, so 4 VP are not enough
			var g = NextToTheEclipse(race).Edit(race, state => state.Points = 10);
			g.Play(race, Explore(Spaceship.Eclipse));
			g.Expect($"{race} points", 5, g.Player(race).State.Points);

			var short4 = NextToTheEclipse(race).Edit(race, state => state.Points = 4);
			var refusal = short4.Refuses(race, Explore(Spaceship.Eclipse), "5 VP");
			short4.Expect("refused without an exception", true, refusal.Clean);
			short4.Edit(race, state => state.Points = 5);
			short4.Play(race, Explore(Spaceship.Eclipse));
			short4.Expect($"{race} points", 0, short4.Player(race).State.Points);
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-08")]
		public void TheBalTaksPaySeven()
		{
			// LF p.9: the Bal T'aks' Exploration board asks 7 VP
			var g = NextToTheEclipse(Race.BalTaks).Edit(Race.BalTaks, state => state.Points = 10);
			g.Play(Race.BalTaks, Explore(Spaceship.Eclipse));
			g.Expect("Bal T'aks' points", 3, g.Player(Race.BalTaks).State.Points);

			var short6 = NextToTheEclipse(Race.BalTaks).Edit(Race.BalTaks, state => state.Points = 6);
			var refusal = short6.Refuses(Race.BalTaks, Explore(Spaceship.Eclipse), "7 VP");
			short6.Expect("refused without an exception", true, refusal.Clean);
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-09")]
		public void TheTaklonsAlsoMoveTheirBrainstoneToTheGaiaArea()
		{
			// LF p.9: 5 VP and the brainstone to the Gaia area; the author's call: only from one of the three power areas
			foreach (var area in new[] { PowerPools.BrainstoneLocation.Bowl1, PowerPools.BrainstoneLocation.Bowl2, PowerPools.BrainstoneLocation.Bowl3 })
			{
				var g = NextToTheEclipse(Race.Taklons).Edit(Race.Taklons, state =>
				{
					state.Points = 10;
					state.Resources.Power.Brainstone = area;
				});
				g.Play(Race.Taklons, Explore(Spaceship.Eclipse));
				g.Expect($"brainstone from {area}", PowerPools.BrainstoneLocation.GaiaArea, g.Player(Race.Taklons).State.Resources.Power.Brainstone);
				g.Expect($"Taklons' points, brainstone from {area}", 5, g.Player(Race.Taklons).State.Points);
			}

			var inGaia = NextToTheEclipse(Race.Taklons).Edit(Race.Taklons, state => state.Resources.Power.Brainstone = PowerPools.BrainstoneLocation.GaiaArea);
			var refusal = inGaia.Refuses(Race.Taklons, Explore(Spaceship.Eclipse), "brainstone");
			inGaia.Expect("refused without an exception", true, refusal.Clean);
		}

		[Theory]
		[Trait("Rule", "LF-SHIP-10")]
		[InlineData(Race.Nevlas)]
		[InlineData(Race.Itars)]
		public void TheNevlasAndTheItarsAlsoDiscardAPowerToken(Race race)
		{
			// LF p.9: 5 VP and 1 power token discarded; the author's call: from area I when it has one
			var g = NextToTheEclipse(race).Edit(race, state =>
			{
				state.Points = 10;
				SetPower(state, 2, 3, 1);
			});
			g.Play(race, Explore(Spaceship.Eclipse));
			ExpectPower(g, race, 1, 3, 1);
			g.Expect($"{race} points", 5, g.Player(race).State.Points);

			// The author's call 1: from area II when area I is empty, from area III when only area III has tokens
			var fromII = NextToTheEclipse(race).Edit(race, state => SetPower(state, 0, 3, 1));
			fromII.Play(race, Explore(Spaceship.Eclipse));
			ExpectPower(fromII, race, 0, 2, 1);
			var fromIII = NextToTheEclipse(race).Edit(race, state => SetPower(state, 0, 0, 2));
			fromIII.Play(race, Explore(Spaceship.Eclipse));
			ExpectPower(fromIII, race, 0, 0, 1);

			var noToken = NextToTheEclipse(race).Edit(race, state => SetPower(state, 0, 0, 0, gaiaArea: 3));
			var refusal = noToken.Refuses(race, Explore(Spaceship.Eclipse), "power token");
			noToken.Expect("refused without an exception", true, refusal.Clean);
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-11")]
		public void ExploringIsTheTurnsAction()
		{
			// LF p.9, RB p.10: one action a turn; then free actions and ending the turn
			var g = NextToTheEclipse(Race.Terrans).Edit(Race.Terrans, state =>
			{
				state.Resources.Ores = 15;
				state.Resources.Credits = 30;
			});
			g.Play(Race.Terrans, Explore(Spaceship.Eclipse));

			var refusal = g.Refuses(Race.Terrans, new ColonizePlanetAction { TargetHexId = "6outlined-2" }, "already taken");
			g.Expect("refused without an exception", true, refusal.Clean);
			g.Play(Race.Terrans, new PassTurnAction());
			g.Expect("active race after the turn", Race.Xenos, g.ActiveRace);
		}

		[Theory]
		[Trait("Kind", "Other")]
		[InlineData(Race.Terrans, "5 VP")]
		[InlineData(Race.BalTaks, "7 VP")]
		[InlineData(Race.Taklons, "5 VP and the brainstone to the Gaia area")]
		[InlineData(Race.Nevlas, "5 VP and 1 power token")]
		[InlineData(Race.Itars, "5 VP and 1 power token")]
		[InlineData(Race.Lantids, "5 VP")]
		[InlineData(Race.Ambas, "5 VP")]
		[InlineData(Race.Gleens, "5 VP")]
		[InlineData(Race.HadschHallas, "5 VP")]
		[InlineData(Race.Bescods, "5 VP")]
		[InlineData(Race.Firaks, "5 VP")]
		[InlineData(Race.Geodens, "5 VP")]
		[InlineData(Race.Xenos, "5 VP")]
		[InlineData(Race.Ivits, "5 VP")]
		public void TheCostOfAnExplorationBoardInWords(Race race, string words)
		{
			Assert.Equal(words, LostFleetRules.Describe(LostFleetRules.ExplorationCost(race)));
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void ExploringIsRefusedInABaseGame()
		{
			var g = RuleGame.Start(Race.Terrans, Race.Xenos).SkipSetupWithDefaults();

			var refusal = g.Refuses(Race.Terrans, Explore(Spaceship.Eclipse), "not part of this game");
			g.Expect("refused without an exception", true, refusal.Clean);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void ExploringIsRefusedOutsideTheRounds()
		{
			// In the initial placement of the setup: refused, and Refuses makes sure the stored game is unchanged
			var placing = RuleGame.StartLostFleet(Race.Terrans, Race.Xenos);
			var inPlacement = placing.Refuses(Race.Terrans, Explore(Spaceship.Eclipse), "during the rounds");
			placing.Expect("refused without an exception", true, inPlacement.Clean);

			// Before the factions are chosen the player has no faction (and no state) to work anything out from
			var command = new CreateGameCommand
			{
				PlayerIds = new[] { RuleGame.SeatId(2) },
				Options = new GameOptions
				{
					GameName = "Rule test",
					Expansion = Expansion.LostFleet,
					TurnOrderSelectionMode = TurnOrderSelectionMode.Assigned,
					FactionSelectionMode = RaceSelectionMode.TurnOrder,
					Auction = false,
					RotateSectorsInSetup = false,
					StartingVPs = 10,
				},
				Setup = new DictatedSetup { Map = Boards.LostFleet(2) },
			};
			var choosing = RuleGame.Create(command, RuleGame.SeatId(1));
			choosing.Expect("the first player has no faction yet", null, choosing.Game.ActivePlayer.RaceId);
			var beforeFactions = choosing.RefusesAs(choosing.Game.ActivePlayerId, Explore(Spaceship.Eclipse), "during the rounds");
			choosing.Expect("refused without an exception", true, beforeFactions.Clean);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void AFullShipIsNeitherOfferedNorExplored()
		{
			// Four shuttles of made-up players fill the Eclipse's four spaces
			var g = NextToTheEclipse(Race.Terrans).EditGame(game =>
			{
				var eclipse = game.BoardState.LostFleet.Ships.Single(s => s.Id == Spaceship.Eclipse);
				eclipse.Shuttles.AddRange(new[] { "X1", "X2", "X3", "X4" }.Select((id, k) => new ShuttleOnShip { PlayerId = id, Space = k + 1 }));
			});

			var refusal = g.Refuses(Race.Terrans, Explore(Spaceship.Eclipse), "no free shuttle space");
			g.Expect("refused without an exception", true, refusal.Clean);
			var offered = ExploreSpaceshipActionHandler.ExplorableShips(g.Game, g.Player(Race.Terrans));
			Assert.DoesNotContain(offered, o => o.hex.Spaceship == Spaceship.Eclipse);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void TheRebellionIsNotInATwoPlayerGame()
		{
			var g = Start();

			var refusal = g.Refuses(Race.Terrans, Explore(Spaceship.Rebellion), "not part of this game");
			g.Expect("refused without an exception", true, refusal.Clean);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void ABaseGamesRangeBoosterLeavesTheSameMovesAsBefore()
		{
			// A base game's stored possible moves must not change; a game with ships also offers the exploration
			var baseGame = WithTheRangeBooster(RuleGame.Start(Race.Terrans, Race.Xenos));
			baseGame.Play(Race.Terrans, new UseRoundBoosterAction());
			baseGame.Expect("moves after the booster in a base game", "ColonizePlanet, StartGaiaProject", Moves(baseGame, Race.Terrans));

			var lostFleet = WithTheRangeBooster(RuleGame.StartLostFleet(Race.Terrans, Race.Xenos));
			lostFleet.Play(Race.Terrans, new UseRoundBoosterAction());
			lostFleet.Expect("moves after the booster in a Lost Fleet game", "ColonizePlanet, StartGaiaProject, ExploreSpaceship", Moves(lostFleet, Race.Terrans));
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void TheShipsTheViewsOfferAreThoseAPostedExplorationIsAllowed()
		{
			// The views list the ships by the handler's own Validate: with the Terrans' range the Twilight, 2 spaces from
			// 1-7, is offered with the Q.I.C. its range needs, and a ship out of reach or one already holding their shuttle is not.
			// 1 Q.I.C., whatever booster the defaults hand out: with 2 the Eclipse, 4 spaces away, would be in reach too
			var g = Start().Edit(Race.Terrans, state => state.Resources.Qic = 1);
			var terrans = g.Player(Race.Terrans);
			var offered = ExploreSpaceshipActionHandler.ExplorableShips(g.Game, terrans);
			Assert.Contains(offered, o => o.hex.Spaceship == Spaceship.Twilight);
			Assert.DoesNotContain(offered, o => o.hex.Spaceship == Spaceship.Eclipse);

			g.Play(Race.Terrans, Explore(Spaceship.Twilight));
			Assert.DoesNotContain(ExploreSpaceshipActionHandler.ExplorableShips(g.Game, terrans), o => o.hex.Spaceship == Spaceship.Twilight);

			// A base game has no ships: nothing is offered
			var baseGame = RuleGame.Start(Race.Terrans, Race.Xenos).SkipSetupWithDefaults();
			Assert.Empty(ExploreSpaceshipActionHandler.ExplorableShips(baseGame.Game, baseGame.Player(Race.Terrans)));
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void ASpaceBeyondTheFourOfAShipHasNoPower()
		{
			Assert.Throws<System.ArgumentOutOfRangeException>(() => LostFleetRules.PowerOfSpace(5));
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void ARollbackReplaysAnExploration()
		{
			// The rollback replays the stored moves from the game's start without validating them, so no arranged position:
			// the Terrans reach the Twilight from 1-7 and the Xenos from 2-10, each with their starting Q.I.C.
			var g = Start();
			g.Play(Race.Terrans, Explore(Spaceship.Twilight));
			g.Play(Race.Terrans, new PassTurnAction());
			g.Play(Race.Xenos, Explore(Spaceship.Twilight));
			var explorationId = g.Game.Actions.Last().Id;
			g.Play(Race.Xenos, new PassTurnAction());
			var after = Summary(g.Game);
			g.Play(Race.Terrans, Pass(FreeBooster(g)));

			var rolledBack = g.GameAtAction(explorationId);
			g.Expect("the game rolled back to the exploration", after, Summary(rolledBack));
		}

		private static RuleGame Start() => RuleGame.StartLostFleet(Race.Terrans, Race.Xenos).SkipSetupWithDefaults();

		/// <summary>
		/// The race first, against the Terrans or the Xenos, with a mine next to the Eclipse. The Terrans and the Lantids play
		/// against the Xenos: two factions of one colour cannot share a game.
		/// </summary>
		private static RuleGame NextToTheEclipse(Race race)
		{
			var other = race is Race.Terrans or Race.Lantids ? Race.Xenos : Race.Terrans;
			return RuleGame.StartLostFleet(race, other).SkipSetupWithDefaults().PlaceBuilding(race, NextToEclipse, BuildingType.Mine);
		}

		/// <summary>The Terrans (1-7, 3-16) take booster 5, whose action gives +3 range; the Xenos (1-8, 2-10, 3-18) another.</summary>
		private static RuleGame WithTheRangeBooster(RuleGame g)
		{
			return g
				.EditGame(game => game.BoardState.RoundBoosters.AvailableRoundBooster = new[]
					{
						RoundBoosterType.BoostRangeGainPower, RoundBoosterType.GainOreGainKnowledge, RoundBoosterType.GainCreditsGainQic,
						RoundBoosterType.GainPowerTokensGainOre, RoundBoosterType.TerraformActionGainCredits,
					}
					.Select(id => new RoundBoosters.RoundBoosterTile { Id = id })
					.ToArray())
				.SkipSetup(
					new Dictionary<Race, string[]>
					{
						[Race.Terrans] = new[] { "1-7", "3-16" },
						[Race.Xenos] = new[] { "1-8", "2-10", "3-18" },
					},
					new Dictionary<Race, RoundBoosterType>
					{
						[Race.Terrans] = RoundBoosterType.BoostRangeGainPower,
						[Race.Xenos] = RoundBoosterType.GainOreGainKnowledge,
					});
		}

		/// <summary>The Terrans explore the Twilight behind shuttles of made-up players, with 4 tokens in area I.</summary>
		private static void ExpectTheLandingSpace(string[] before, int space, (int Bowl1, int Bowl2, int Bowl3) power)
		{
			var g = Start()
				.EditGame(game =>
				{
					var twilight = game.BoardState.LostFleet.Ships.Single(s => s.Id == Spaceship.Twilight);
					twilight.Shuttles.AddRange(before.Select((id, k) => new ShuttleOnShip { PlayerId = id, Space = k + 1 }));
				})
				.Edit(Race.Terrans, state =>
				{
					state.Resources.Qic = 1;
					SetPower(state, 4, 0, 0);
				});
			g.Play(Race.Terrans, Explore(Spaceship.Twilight));

			var terrans = g.Player(Race.Terrans).Id;
			g.Expect($"Terrans' space behind {before.Length}", space, g.Game.BoardState.LostFleet.Ships.Single(s => s.Id == Spaceship.Twilight).Shuttles.Single(s => s.PlayerId == terrans).Space);
			ExpectPower(g, Race.Terrans, power.Bowl1, power.Bowl2, power.Bowl3);
		}

		private static ExploreSpaceshipAction Explore(Spaceship ship) => new() { Ship = ship };

		private static string ShuttlesOn(RuleGame g, Spaceship ship)
		{
			return string.Join(", ", g.Game.BoardState.LostFleet.Ships.Single(s => s.Id == ship).Shuttles.Select(s => $"{s.PlayerId}:{s.Space}"));
		}

		private static string Moves(RuleGame g, Race race) => string.Join(", ", g.Player(race).Actions.PossibleActions);

		/// <summary>The shuttles on every ship, and each player's points, Q.I.C. and power areas.</summary>
		private static string Summary(GaiaProjectGame game)
		{
			var ships = game.BoardState.LostFleet.Ships.Select(s => $"{s.Id} [{string.Join(", ", s.Shuttles.Select(sh => $"{sh.PlayerId}:{sh.Space}"))}]");
			var players = game.Players.Select(p =>
			{
				var r = p.State.Resources;
				return $"{p.Id} {p.State.Points} VP, {r.Qic} Q.I.C., power {r.Power.Bowl1}/{r.Power.Bowl2}/{r.Power.Bowl3}/{r.Power.GaiaArea}";
			});
			return string.Join("; ", ships.Concat(players));
		}
	}
}
