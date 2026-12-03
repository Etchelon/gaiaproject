using System.Collections.Generic;
using System.Linq;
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
	/// The action spaces of the Lost Fleet's spaceships (LF p.10, p.13, p.14). The 2-player games are on the board of
	/// Boards.LostFleet in round 1, the Terrans playing first: the Twilight on I1-0, the T F Mars on I3-0, the Eclipse on I5-0;
	/// the Terrans' starting mines stand on 1-7 and 3-16, the Ice planet 4-8 is empty. The solo games (the Rebellion in place
	/// of the Twilight) are of the Terrans against an Itars Automa. A shuttle is put on a ship by editing the stored game (a
	/// ShuttleOnShip on the ship's lowest free space), so that a test does not have to explore first.
	/// </summary>
	public class ShipActionTests
	{
		[Fact]
		[Trait("Rule", "LF-SHIP-15")]
		public void AShuttleOnTheShipOpensItsActionSpaces()
		{
			// LF p.10: a player with a shuttle on the Eclipse may use its spaces
			var g = Start().Edit(Race.Terrans, state => state.Resources.Qic = 2);
			WithShuttle(g, Race.Terrans, Spaceship.Eclipse);
			g.Play(Race.Terrans, Use(Spaceship.Eclipse, 1));
			g.Expect("Eclipse spaces used", "1", UsedOn(g, Spaceship.Eclipse));

			// Without a shuttle there the space is refused, also with a shuttle on another ship
			var without = Start().Edit(Race.Terrans, state => state.Resources.Qic = 2);
			WithShuttle(without, Race.Terrans, Spaceship.Twilight);
			var refusal = without.Refuses(Race.Terrans, Use(Spaceship.Eclipse, 1), "Exploration Shuttle");
			without.Expect("refused without an exception", true, refusal.Clean);
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-15")]
		public void TheSpacesOfferedAreTheOnesAPostedActionIsAllowedToUse()
		{
			// The views offer what Validate accepts: only spaces of a ship the player has a shuttle on, that are not covered and
			// that the player can pay. The knowledge of the Eclipse's research space is there and its power is not, with no
			// token in area II to burn: set here, as the starting round booster is drawn at random and one brings power
			var g = Start().Edit(Race.Terrans, state =>
			{
				state.Resources.Qic = 2;
				state.Resources.Knowledge = 2;
				SetPower(state, 0, 0, 0);
			});
			var terrans = g.Player(Race.Terrans);
			g.Expect("no shuttle, nothing offered", 0, ShipActionHandler.UsableSpaces(g.Game, terrans).Count);

			WithShuttle(g, Race.Terrans, Spaceship.Eclipse);
			var offered = ShipActionHandler.UsableSpaces(g.Game, g.Player(Race.Terrans));
			g.Expect("the Eclipse's Q.I.C. space is offered", true, offered.Any(o => o.Space.Ship == Spaceship.Eclipse && o.Space.Space == 1));
			g.Expect("the Eclipse's research space needs power, with nothing to burn", false, offered.Any(o => o.Space.Ship == Spaceship.Eclipse && o.Space.Space == 2));
			g.Expect("no ship but the Eclipse", true, offered.All(o => o.Space.Ship == Spaceship.Eclipse));
			g.Expect("nothing to burn for a Q.I.C. cost", true, offered.Single(o => o.Space.Space == 1).PowerToBurn == null);

			g.Play(Race.Terrans, Use(Spaceship.Eclipse, 1));
			var after = ShipActionHandler.UsableSpaces(g.Game, g.Player(Race.Terrans));
			g.Expect("a covered space is no longer offered", false, after.Any(o => o.Space.Space == 1));
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-15")]
		public void NothingIsOfferedOutsideTheRoundsOrWithoutShips()
		{
			// Setup is not the rounds, and a game without the expansion has no ships
			var setup = RuleGame.StartLostFleet(Race.Terrans, Race.Xenos);
			setup.Expect("nothing offered during the setup", 0, ShipActionHandler.UsableSpaces(setup.Game, setup.Player(Race.Terrans)).Count);
			var plain = RuleGame.Start(Race.Terrans, Race.Xenos).SkipSetupWithDefaults();
			plain.Expect("nothing offered without ships", 0, ShipActionHandler.UsableSpaces(plain.Game, plain.Player(Race.Terrans)).Count);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void EachUpgradeEffectOwesItsOwnUpgradeAndNoOtherEffectOwesOne()
		{
			Assert.Equal((BuildingType.Mine, BuildingType.TradingStation), ShipActions.Upgrade(ShipActionEffect.UpgradeMineToTradingStation));
			Assert.Equal((BuildingType.TradingStation, BuildingType.ResearchLab), ShipActions.Upgrade(ShipActionEffect.UpgradeTradingStationToResearchLab));
			Assert.Null(ShipActions.Upgrade(ShipActionEffect.RangeBoost));
			Assert.Null(ShipActions.Upgrade(null));
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-16")]
		public void AUsedSpaceIsCoveredUntilTheEndOfTheRound()
		{
			// LF p.10: the token covers the space for everybody for the rest of the round; LF p.12: the tokens leave at the end
			// of the round
			var g = Start()
				.Edit(Race.Terrans, state => state.Resources.Qic = 2)
				.Edit(Race.Xenos, state =>
				{
					state.Resources.Qic = 2;
					state.Resources.Knowledge = 2;
					SetPower(state, 0, 0, 3);
				});
			WithShuttle(g, Race.Terrans, Spaceship.Eclipse);
			WithShuttle(g, Race.Xenos, Spaceship.Eclipse);
			g.Play(Race.Terrans, Use(Spaceship.Eclipse, 1));
			g.Play(Race.Terrans, new PassTurnAction());

			var refusal = g.Refuses(Race.Xenos, Use(Spaceship.Eclipse, 1), "already used this round");
			g.Expect("refused without an exception", true, refusal.Clean);
			g.Play(Race.Xenos, Use(Spaceship.Eclipse, 2));
			g.Play(Race.Xenos, new ResearchTechnologyAction { TrackId = ResearchTrackType.Economy });
			g.Play(Race.Xenos, new PassTurnAction());
			g.Expect("Eclipse spaces used", "1, 2", UsedOn(g, Spaceship.Eclipse));
			g.Expect("the move event of the Terrans' space", "Ship 31", SpaceEvents(g.Game).First());

			g.SkipToRound(2);
			g.Expect("Eclipse spaces used in round 2", "", UsedOn(g, Spaceship.Eclipse));
			var first = g.ActiveRace;
			g.Edit(first, state => state.Resources.Qic = 2);
			g.Play(first, Use(Spaceship.Eclipse, 1));
			g.Expect("Eclipse spaces used", "1", UsedOn(g, Spaceship.Eclipse));
		}

		[Theory]
		[Trait("Rule", "LF-SHIP-17")]
		[InlineData(Spaceship.Twilight, 1, 3, 0, 0, 0, 0)]
		[InlineData(Spaceship.Twilight, 2, 0, 3, 2, 0, 0)]
		[InlineData(Spaceship.Twilight, 3, 0, 0, 0, 1, 0)]
		[InlineData(Spaceship.Rebellion, 1, 3, 0, 0, 0, 0)]
		[InlineData(Spaceship.Rebellion, 2, 0, 3, 1, 0, 0)]
		[InlineData(Spaceship.Rebellion, 3, 0, 0, 0, 2, 0)]
		[InlineData(Spaceship.TFMars, 1, 2, 0, 0, 0, 0)]
		[InlineData(Spaceship.TFMars, 2, 0, 2, 0, 0, 0)]
		[InlineData(Spaceship.TFMars, 3, 0, 0, 0, 0, 3)]
		[InlineData(Spaceship.Eclipse, 1, 2, 0, 0, 0, 0)]
		[InlineData(Spaceship.Eclipse, 2, 0, 3, 0, 2, 0)]
		[InlineData(Spaceship.Eclipse, 3, 0, 0, 0, 0, 6)]
		public void EachSpaceHasTheCostPrintedAboveIt(Spaceship ship, int space, int qic, int power, int ore, int knowledge, int credits)
		{
			// LF art Boards/Ships: the cost printed above each space, numbered 1 to 3 from left to right
			var cost = ShipActions.Get(ship, space).Cost;
			Assert.Equal((qic, power, ore, knowledge, credits), (cost.Qic, cost.Power, cost.Ores, cost.Knowledge, cost.Credits));
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-17")]
		public void TheCostIsPaidAndPowerIsPaidAsForAPowerAction()
		{
			// LF p.10: the cost of the Eclipse's space 2 is 3 power and 2 knowledge; RB p.9: spent power goes from area III to
			// area I
			var g = EclipseSpaceTwo(Race.Terrans, state => SetPower(state, 0, 0, 3));
			g.Play(Race.Terrans, Use(Spaceship.Eclipse, 2));
			ExpectPower(g, Race.Terrans, 3, 0, 0);
			g.Expect("Terrans' knowledge", 0, g.Player(Race.Terrans).State.Resources.Knowledge);

			// 1 knowledge is not enough
			var short1 = EclipseSpaceTwo(Race.Terrans, state =>
			{
				SetPower(state, 0, 0, 3);
				state.Resources.Knowledge = 1;
			});
			var refusal = short1.Refuses(Race.Terrans, Use(Spaceship.Eclipse, 2), "cannot pay 3 power and 2 knowledge");
			short1.Expect("refused without an exception", true, refusal.Clean);

			// RB p.16: short of power in area III, a token of area II is burnt to bring another there, as for a power action
			var burning = EclipseSpaceTwo(Race.Terrans, state => SetPower(state, 0, 2, 2));
			burning.Play(Race.Terrans, Use(Spaceship.Eclipse, 2));
			ExpectPower(burning, Race.Terrans, 3, 0, 0);

			// The author's call 4: the Nevlas with their planetary institute pay 3 power with 2 tokens (RB p.20)
			var nevlas = EclipseSpaceTwo(Race.Nevlas, state =>
			{
				SetPower(state, 0, 0, 2);
				state.Buildings.PlanetaryInstitute = true;
			});
			nevlas.Play(Race.Nevlas, Use(Spaceship.Eclipse, 2));
			ExpectPower(nevlas, Race.Nevlas, 2, 0, 0);

			// The author's call 4: the Taklons' brainstone in area III counts 3 (RB p.20)
			var taklons = EclipseSpaceTwo(Race.Taklons, state =>
			{
				SetPower(state, 0, 0, 1);
				state.Resources.Power.Brainstone = PowerPools.BrainstoneLocation.Bowl3;
			});
			taklons.Play(Race.Taklons, Use(Spaceship.Eclipse, 2));
			taklons.Expect("Taklons' brainstone", PowerPools.BrainstoneLocation.Bowl1, taklons.Player(Race.Taklons).State.Resources.Power.Brainstone);
			ExpectPower(taklons, Race.Taklons, 0, 0, 1);
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-18")]
		public void TheTwilightScoresAFederationTokenAgain()
		{
			// LF p.13: 3 Q.I.C., the token of 7 VP and 6 credits (RB p.2) once more
			var g = OnTheTwilight(state => state.FederationTokens.Add(FederationToken.FromBonus(FederationTokenType.Credits)));
			var before = g.Player(Race.Terrans).State.Clone();
			g.Play(Race.Terrans, Use(Spaceship.Twilight, 1));
			var after = g.Player(Race.Terrans).State;
			g.Expect("Terrans' Q.I.C. spent", 3, before.Resources.Qic - after.Resources.Qic);
			g.Expect("Terrans' VP gained", 7, after.Points - before.Points);
			g.Expect("Terrans' credits gained", 6, after.Resources.Credits - before.Resources.Credits);
			g.Expect("Terrans' federation tokens", 1, after.FederationTokens.Count);

			// With tokens of two types the player chooses: the one of 6 VP and 2 knowledge
			var two = OnTheTwilight(state =>
			{
				state.FederationTokens.Add(FederationToken.FromBonus(FederationTokenType.Credits));
				state.FederationTokens.Add(FederationToken.FromBonus(FederationTokenType.Knowledge));
			});
			var beforeTwo = two.Player(Race.Terrans).State.Clone();
			two.Play(Race.Terrans, Use(Spaceship.Twilight, 1));
			two.Play(Race.Terrans, new RescoreFederationTokenAction { Token = FederationTokenType.Knowledge });
			var afterTwo = two.Player(Race.Terrans).State;
			two.Expect("Terrans' VP gained", 6, afterTwo.Points - beforeTwo.Points);
			two.Expect("Terrans' knowledge gained", 2, afterTwo.Resources.Knowledge - beforeTwo.Resources.Knowledge);
			two.Expect("Terrans' credits gained", 0, afterTwo.Resources.Credits - beforeTwo.Resources.Credits);

			// The author's call 1: without a token the space cannot be used, and nothing is paid
			var none = OnTheTwilight(_ => { });
			var refusal = none.Refuses(Race.Terrans, Use(Spaceship.Twilight, 1), "no federation token");
			none.Expect("refused without an exception", true, refusal.Clean);
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-19")]
		public void TheRebellionGivesATechTile()
		{
			// LF p.13: 3 Q.I.C., a tech tile as the base Q.I.C. action: the standard tile below Navigation, with its step there
			var g = Solo().Edit(Race.Terrans, state => state.Resources.Qic = 3);
			WithShuttle(g, Race.Terrans, Spaceship.Rebellion);
			g.Play(Race.Terrans, Use(Spaceship.Rebellion, 1));
			g.Expect("Terrans' Q.I.C. after the action", 0, g.Player(Race.Terrans).State.Resources.Qic);

			var tile = ChooseTileBelow(g, Race.Terrans, ResearchTrackType.Navigation);
			g.Expect("Terrans' tech tiles", tile.ToString(), string.Join(",", g.Player(Race.Terrans).State.StandardTechnologyTiles.Select(t => t.Id)));
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-20")]
		public void TheRebellionTurnsKnowledgeIntoCreditsAndAQic()
		{
			// LF art Boards/Ships/Rebellion.webp: 2 knowledge for 2 credits and 1 Q.I.C.
			var g = Solo().Edit(Race.Terrans, state =>
			{
				state.Resources.Knowledge = 2;
				state.Resources.Credits = 10;
				state.Resources.Qic = 0;
			});
			WithShuttle(g, Race.Terrans, Spaceship.Rebellion);
			g.Play(Race.Terrans, Use(Spaceship.Rebellion, 3));

			var resources = g.Player(Race.Terrans).State.Resources;
			g.Expect("Terrans' knowledge", 0, resources.Knowledge);
			g.Expect("Terrans' credits", 12, resources.Credits);
			g.Expect("Terrans' Q.I.C.", 1, resources.Qic);
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-21")]
		public void TheTFMarsScoresStandardTechTiles()
		{
			// LF p.13: 2 VP and 1 VP for each standard tech tile, covered or not; without tiles, 2 VP
			var none = OnTheTFMars(_ => { });
			var points = none.Player(Race.Terrans).State.Points;
			none.Play(Race.Terrans, Use(Spaceship.TFMars, 1));
			none.Expect("Terrans' VP gained without tiles", 2, none.Player(Race.Terrans).State.Points - points);

			// Two standard tiles, one of them covered by an advanced tile: 4 VP
			var two = OnTheTFMars(state =>
			{
				state.StandardTechnologyTiles.Add(new StandardTechnologyTile { Id = StandardTechnologyTileType.Immediate1Ore1Qic });
				state.StandardTechnologyTiles.Add(new StandardTechnologyTile { Id = StandardTechnologyTileType.Income4Coins, CoveredByAdvancedTile = true });
				state.AdvancedTechnologyTiles.Add(new AdvancedTechnologyTile { Id = AdvancedTechnologyTileType.Immediate2PointsPerMine, CoveredTile = StandardTechnologyTileType.Income4Coins });
			});
			points = two.Player(Race.Terrans).State.Points;
			two.Play(Race.Terrans, Use(Spaceship.TFMars, 1));
			two.Expect("Terrans' VP gained with two tiles", 4, two.Player(Race.Terrans).State.Points - points);
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-22")]
		public void TheEclipseScoresPlanetTypes()
		{
			// LF p.13: 2 VP and 1 VP for each planet type colonized: Terra and Ice (4-8), 4 VP
			var g = Start()
				.PlaceBuilding(Race.Terrans, "4-8", BuildingType.Mine)
				.Edit(Race.Terrans, state => state.Resources.Qic = 2);
			WithShuttle(g, Race.Terrans, Spaceship.Eclipse);
			g.Expect("Terrans' planet types", 2, g.Player(Race.Terrans).State.KnownPlanetTypes.Count);
			var points = g.Player(Race.Terrans).State.Points;

			g.Play(Race.Terrans, Use(Spaceship.Eclipse, 1));
			g.Expect("Terrans' VP gained", 4, g.Player(Race.Terrans).State.Points - points);
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-23")]
		public void TheEclipseAdvancesAResearchArea()
		{
			// LF p.14: 3 power and 2 knowledge, then 1 level in an area of the player's choice, with no further knowledge
			var g = EclipseSpaceTwo(Race.Terrans, state => SetPower(state, 0, 0, 3));
			g.Play(Race.Terrans, Use(Spaceship.Eclipse, 2));
			g.Expect("Terrans' knowledge after paying", 0, g.Player(Race.Terrans).State.Resources.Knowledge);
			g.Play(Race.Terrans, new ResearchTechnologyAction { TrackId = ResearchTrackType.Science });
			g.Expect("Terrans' level in Science", 1, ResearchLevel(g, Race.Terrans, ResearchTrackType.Science));
			g.Expect("Terrans' knowledge after the step", 0, g.Player(Race.Terrans).State.Resources.Knowledge);
			ExpectPower(g, Race.Terrans, 3, 0, 0);

			// The author's call 1, with the usual rules for level 5 (RB p.14): every area at level 4 and no federation token to
			// spend, no area can advance: refused, nothing paid
			var stuck = EclipseSpaceTwo(Race.Terrans, state =>
			{
				SetPower(state, 0, 0, 3);
				foreach (var advancement in state.ResearchAdvancements)
				{
					advancement.Steps = 4;
				}
			});
			var refusal = stuck.Refuses(Race.Terrans, Use(Spaceship.Eclipse, 2), "cannot advance in any research area");
			stuck.Expect("refused without an exception", true, refusal.Clean);
		}

		[Theory]
		[Trait("Kind", "Other")]
		[InlineData(3, 0, 0, 0, 0, "3 Q.I.C.")]
		[InlineData(0, 3, 2, 0, 0, "3 power and 2 ore")]
		[InlineData(0, 3, 0, 2, 0, "3 power and 2 knowledge")]
		[InlineData(0, 0, 0, 1, 0, "1 knowledge")]
		[InlineData(0, 0, 0, 0, 6, "6 credits")]
		public void TheCostOfASpaceInWords(int qic, int power, int ore, int knowledge, int credits, string words)
		{
			var cost = new GaiaProject.Engine.Logic.Entities.Resources { Qic = qic, Power = power, Ores = ore, Knowledge = knowledge, Credits = credits };
			Assert.Equal(words, ShipActions.Describe(cost));
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void TheTwelveSpacesAreThreeOnEachShip()
		{
			Assert.Equal(12, ShipActions.All.Count);
			foreach (var ship in new[] { Spaceship.Twilight, Spaceship.Rebellion, Spaceship.TFMars, Spaceship.Eclipse })
			{
				Assert.Equal(new[] { 1, 2, 3 }, ShipActions.All.Where(s => s.Ship == ship).Select(s => s.Space).OrderBy(s => s));
			}
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void AShipActionIsRefusedInABaseGameAndOutsideTheRounds()
		{
			var baseGame = RuleGame.Start(Race.Terrans, Race.Xenos).SkipSetupWithDefaults();
			var inBase = baseGame.Refuses(Race.Terrans, Use(Spaceship.Eclipse, 1), "not part of this game");
			baseGame.Expect("refused without an exception", true, inBase.Clean);

			// In the initial placement of the setup: refused, and Refuses makes sure the stored game is unchanged
			var placing = RuleGame.StartLostFleet(Race.Terrans, Race.Xenos);
			var inPlacement = placing.Refuses(Race.Terrans, Use(Spaceship.Eclipse, 1), "during the rounds");
			placing.Expect("refused without an exception", true, inPlacement.Clean);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void ASpaceOutsideOneToThreeIsRefused()
		{
			var g = Start().Edit(Race.Terrans, state => state.Resources.Qic = 3);
			WithShuttle(g, Race.Terrans, Spaceship.Eclipse);
			foreach (var space in new[] { 0, 4 })
			{
				var refusal = g.Refuses(Race.Terrans, Use(Spaceship.Eclipse, space), "no such action space");
				g.Expect($"space {space} refused without an exception", true, refusal.Clean);
			}
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void ARollbackReplaysAShipAction()
		{
			// The rollback replays the stored moves from the game's start without validating them, so no arranged position:
			// in the solo game the Terrans reach the Rebellion from 1-7 with their starting Q.I.C., and on their next turn pay
			// 2 of their starting 3 knowledge for its space 3. A rollback to an action followed by the end of the turn also
			// ends the turn and lets the Automa play its next turn from the stored deck, so the game to compare with is the one
			// after that turn; the Terrans' later pass is undone.
			// The Automa is the Hadsch Hallas, not the Itars of Solo(): its deck is shuffled at creation, and the Itars' faction
			// action takes two power / Q.I.C. actions, which can explore the Rebellion and cover its space 3 in the one turn
			// between the Terrans' two moves. The Hadsch Hallas take at most one such action a turn, so that turn can explore
			// the Rebellion but never cover a space of it
			var g = RuleGame.StartLostFleetSolo(Race.Terrans, Race.HadschHallas).SkipSetupWithDefaults();
			g.Play(Race.Terrans, Explore(Spaceship.Rebellion));
			g.Play(Race.Terrans, new PassTurnAction());
			g.Play(Race.Terrans, Use(Spaceship.Rebellion, 3));
			var shipActionId = g.Game.Actions.Last().Id;
			g.Play(Race.Terrans, new PassTurnAction());
			var after = Summary(g.Game);
			g.Play(Race.Terrans, Pass(FreeBooster(g)));

			var rolledBack = g.GameAtAction(shipActionId);
			g.Expect("the game rolled back to the ship action", after, Summary(rolledBack));
		}

		private static RuleGame Start() => RuleGame.StartLostFleet(Race.Terrans, Race.Xenos).SkipSetupWithDefaults();

		private static RuleGame Solo() => RuleGame.StartLostFleetSolo(Race.Terrans, Race.Itars).SkipSetupWithDefaults();

		/// <summary>The race first, against the Terrans or the Xenos, with a shuttle on the Eclipse and 2 knowledge.</summary>
		private static RuleGame EclipseSpaceTwo(Race race, System.Action<PlayerState> arrange)
		{
			var other = race == Race.Terrans ? Race.Xenos : Race.Terrans;
			var g = RuleGame.StartLostFleet(race, other).SkipSetupWithDefaults().Edit(race, state =>
			{
				state.Resources.Knowledge = 2;
				arrange(state);
			});
			return WithShuttle(g, race, Spaceship.Eclipse);
		}

		/// <summary>The Terrans with a shuttle on the Twilight and 3 Q.I.C.</summary>
		private static RuleGame OnTheTwilight(System.Action<PlayerState> arrange)
		{
			var g = Start().Edit(Race.Terrans, state =>
			{
				state.Resources.Qic = 3;
				arrange(state);
			});
			return WithShuttle(g, Race.Terrans, Spaceship.Twilight);
		}

		/// <summary>The Terrans with a shuttle on the T F Mars and 2 Q.I.C.</summary>
		private static RuleGame OnTheTFMars(System.Action<PlayerState> arrange)
		{
			var g = Start().Edit(Race.Terrans, state =>
			{
				state.Resources.Qic = 2;
				arrange(state);
			});
			return WithShuttle(g, Race.Terrans, Spaceship.TFMars);
		}

		/// <summary>Puts the race's shuttle on the ship's lowest free space. No rule runs.</summary>
		private static RuleGame WithShuttle(RuleGame g, Race race, Spaceship ship)
		{
			var playerId = g.Player(race).Id;
			return g.EditGame(game =>
			{
				var state = game.BoardState.LostFleet.Ships.Single(s => s.Id == ship);
				state.Shuttles.Add(new ShuttleOnShip { PlayerId = playerId, Space = LostFleetRules.LowestFreeSpace(state) });
			});
		}

		private static ShipActionAction Use(Spaceship ship, int space) => new() { Ship = ship, Space = space };

		private static ExploreSpaceshipAction Explore(Spaceship ship) => new() { Ship = ship };

		private static string UsedOn(RuleGame g, Spaceship ship)
		{
			return string.Join(", ", g.Game.BoardState.LostFleet.Ships.Single(s => s.Id == ship).UsedActions);
		}

		/// <summary>The ActionSpaceUsed events of ship spaces, as "Ship 31" (kind and id), in the order of the log.</summary>
		private static IEnumerable<string> SpaceEvents(GaiaProjectGame game)
		{
			return game.GameLogs
				.SelectMany(log => (log.Events ?? new List<MoveEvent>()).Concat((log.SubLogs ?? new List<GameLog>()).SelectMany(sub => sub.Events ?? new List<MoveEvent>())))
				.Where(e => e.Kind == MoveEventKind.ActionSpaceUsed && e.Space == ActionSpaceKind.Ship)
				.Select(e => $"{e.Space} {e.SpaceId}");
		}

		/// <summary>The used spaces of every ship, and each player's points, resources, power areas and research levels.</summary>
		private static string Summary(GaiaProjectGame game)
		{
			var ships = game.BoardState.LostFleet.Ships.Select(s => $"{s.Id} [{string.Join(", ", s.UsedActions)}]");
			var players = game.Players.Where(p => !p.IsAutoma).Select(p =>
			{
				var r = p.State.Resources;
				var levels = string.Join("", p.State.ResearchAdvancements.Select(a => a.Steps));
				return $"{p.Id} {p.State.Points} VP, {r.Credits}c {r.Ores}o {r.Knowledge}k {r.Qic}q, power {r.Power.Bowl1}/{r.Power.Bowl2}/{r.Power.Bowl3}/{r.Power.GaiaArea}, research {levels}";
			});
			return string.Join("; ", ships.Concat(players));
		}
	}
}
