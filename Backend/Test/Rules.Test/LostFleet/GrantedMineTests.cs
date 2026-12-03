using System;
using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.DataAccess;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Board.Map;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Board;
using GaiaProject.Engine.Model.Decisions;
using GaiaProject.Engine.Model.Players;
using Rules.Test.Races;
using Rules.Test.Scenario;
using Rules.Test.Technology;
using Xunit;
using static Rules.Test.Scenario.RuleSteps;

namespace Rules.Test.LostFleet
{
	/// <summary>
	/// The mine that the T F Mars' tech tile gives (LF p.15: "a 'Build a Mine' action with up to 2 free terraforming steps
	/// and without paying the cost for that mine"), built once the tile's action is otherwise over, or given up by ending
	/// the turn (the author's call 1). The 2-player games are on the board of Boards.LostFleet in round 1, the Terrans
	/// (range 1, 1 Q.I.C.) playing first: their starting mines stand on 1-7 and 3-16, the Xenos' on 1-8, 2-10 and 3-18. The
	/// Terrans take 1 step to an Ice or Oxide planet, 2 to a Titanium or Volcanic one, 3 to a Desert or Swamp one, at 3 ore a
	/// step (RB p.11 and their faction board). The Titanium planet 4-0 and the asteroids I2-0 are next to 3-16; the Oxide
	/// planet 4-4 is next to 4-0; the Swamp planet 1-6, the Volcanic planet 1-17, the Ice planet 3-12 and the Gaia planet 3-6
	/// are 2 spaces from the Terrans' planets (1 Q.I.C.); the Titanium planet 3-10 is 3 spaces away (1 Q.I.C.); the Terra
	/// planet 4-15 is 5 spaces away (2 Q.I.C.); the space 3-17 is empty, 2 spaces from 3-16. A shuttle is put on a ship by
	/// editing the stored game.
	/// </summary>
	public class GrantedMineTests
	{
		private const StandardTechnologyTileType MineTile = StandardTechnologyTileType.ImmediateMineWith2Steps;

		/// <summary>A Titanium planet next to the Terrans' 3-16: 2 steps.</summary>
		private const string Titanium = "4-0";
		/// <summary>An Oxide planet next to 4-0, 2 spaces from 3-16: 1 step.</summary>
		private const string Oxide = "4-4";
		/// <summary>A Swamp planet 2 spaces from the Terrans' planets: 3 steps.</summary>
		private const string Swamp = "1-6";
		/// <summary>A Titanium planet 3 spaces from the Terrans' planets.</summary>
		private const string FarTitanium = "3-10";
		/// <summary>A Terra planet 5 spaces from the Terrans' planets.</summary>
		private const string Terra = "4-15";
		/// <summary>An Ice planet 2 spaces from the Terrans' 3-16.</summary>
		private const string Ice = "3-12";
		/// <summary>A printed Gaia planet 2 spaces from the Terrans' 3-16.</summary>
		private const string GaiaPlanet = "3-6";
		/// <summary>Asteroids next to the Terrans' 3-16.</summary>
		private const string Asteroids = "I2-0";
		/// <summary>An empty space 2 spaces from the Terrans' 3-16.</summary>
		private const string EmptySpace = "3-17";

		[Fact]
		[Trait("Rule", "LF-SHIP-44")]
		public void TheTileGivesAMineWithTwoFreeStepsAndNoCost()
		{
			// LF p.15: up to 2 free terraforming steps and no cost for the mine itself. A Titanium planet takes 2 steps
			var g = AtTheMine(Start());
			g.Expect("moves the Terrans are left with", "ColonizePlanet,PassTurn", Moves(g));
			g.Edit(Race.Terrans, state => Purse(state, ore: 0, credits: 0));
			var before = g.Player(Race.Terrans).State.Resources.Clone();
			g.Play(Race.Terrans, Mine(Titanium));
			g.Expect("structure on 4-0", BuildingType.Mine, g.Hex(Titanium).Buildings.Single().Type);
			ExpectSpent(g, before, ore: 0, credits: 0, qic: 0);

			// "Up to": a Terra planet takes no step, and is accepted too; it lies 5 spaces away, so it takes 2 Q.I.C. (RB p.11)
			var terra = AtTheMine(Start()).Edit(Race.Terrans, state =>
			{
				Purse(state, ore: 0, credits: 0);
				state.Resources.Qic = 2;
			});
			var terraBefore = terra.Player(Race.Terrans).State.Resources.Clone();
			terra.Play(Race.Terrans, Mine(Terra));
			terra.Expect("structure on 4-15", BuildingType.Mine, terra.Hex(Terra).Buildings.Single().Type);
			ExpectSpent(terra, terraBefore, ore: 0, credits: 0, qic: 2);

			// LF p.15: "You may spend additional ore to get a third terraforming step". A Swamp planet takes 3 steps: the third
			// is paid at 3 ore; it lies 2 spaces away, so it takes 1 Q.I.C.
			var swamp = AtTheMine(Start()).Edit(Race.Terrans, state =>
			{
				Purse(state, ore: 2, credits: 0);
				state.Resources.Qic = 1;
			});
			swamp.Expect("refused without an exception", true, swamp.Refuses(Race.Terrans, Mine(Swamp), "You do not have the required 3 ores").Clean);
			swamp.Edit(Race.Terrans, state => state.Resources.Ores = 3);
			var swampBefore = swamp.Player(Race.Terrans).State.Resources.Clone();
			swamp.Play(Race.Terrans, Mine(Swamp));
			swamp.Expect("structure on 1-6", BuildingType.Mine, swamp.Hex(Swamp).Buildings.Single().Type);
			ExpectSpent(swamp, swampBefore, ore: 3, credits: 0, qic: 1);

			// LF p.15: "you may spend Q.I.C.s to increase the range", as for any mine: 1 Q.I.C. for a planet 3 spaces away
			var far = AtTheMine(Start()).Edit(Race.Terrans, state =>
			{
				Purse(state, ore: 0, credits: 0);
				state.Resources.Qic = 1;
			});
			var farBefore = far.Player(Race.Terrans).State.Resources.Clone();
			far.Play(Race.Terrans, Mine(FarTitanium));
			far.Expect("structure on 3-10", BuildingType.Mine, far.Hex(FarTitanium).Buildings.Single().Type);
			ExpectSpent(far, farBefore, ore: 0, credits: 0, qic: 1);
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-44")]
		public void TheMineComesAfterTheResearchStepAndOnlyOnce()
		{
			// LF p.10: the tile's research step comes with the tile; the author's call 1: the mine is the last thing of the action
			var g = WithShuttle(Start(), Race.Terrans, Spaceship.TFMars);
			UpgradeToResearchLab(g, Race.Terrans, "3-16");
			g.Play(Race.Terrans, TechSteps.Standard(MineTile));
			g.Expect("Terrans decision after the tile", PendingDecisionType.FreeTechnologyStep, g.Player(Race.Terrans).Actions.PendingDecision?.Type);
			g.Expect("Terrans' owed mine after the tile", GrantedMine.TwoFreeSteps, g.Player(Race.Terrans).State.OwedMine);
			g.Expect("Terrans' temporary steps after the tile", null, g.Player(Race.Terrans).State.TempTerraformationSteps);

			g.Play(Race.Terrans, new ResearchTechnologyAction { TrackId = ResearchTrackType.Economy });
			ExpectDue(g);

			g.Play(Race.Terrans, Mine(Titanium));
			AnswerOffers(g);
			g.Expect("Terrans' owed mine after the mine", null, g.Player(Race.Terrans).State.OwedMine);
			g.Expect("Terrans' temporary steps after the mine", null, g.Player(Race.Terrans).State.TempTerraformationSteps);
			g.Expect("Terrans decision after the mine", PendingDecisionType.PerformConversionOrPassTurn, g.Player(Race.Terrans).Actions.PendingDecision?.Type);
			g.Expect("moves the Terrans are left with after the mine", "", Moves(g));
			g.Play(Race.Terrans, new PassTurnAction());
			g.Play(Race.Xenos, Pass(FreeBooster(g)));

			// Next turn an ordinary mine pays its terraforming and its cost (RB p.11): 1 step to Oxide, 3 ore; 1 ore and 2 credits
			var before = g.Player(Race.Terrans).State.Resources.Clone();
			g.Play(Race.Terrans, Mine(Oxide));
			ExpectSpent(g, before, ore: 4, credits: 2, qic: 0);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void TheMineMayBeGivenUp()
		{
			// The author's call 1: an action received can be left unused; ending the turn gives it up
			var g = AtTheMine(Start());
			g.Play(Race.Terrans, new PassTurnAction());
			g.Expect("active player after giving up the mine", Race.Xenos, g.ActiveRace);
			g.Expect("Terrans' owed mine", null, g.Player(Race.Terrans).State.OwedMine);
			g.Expect("Terrans' temporary steps", null, g.Player(Race.Terrans).State.TempTerraformationSteps);
			g.Expect("Terrans' tech tiles", MineTile.ToString(), string.Join(",", g.Player(Race.Terrans).State.StandardTechnologyTiles.Select(t => t.Id)));

			// Their next mine costs its usual price (RB p.11): 2 steps to Titanium, 6 ore; 1 ore and 2 credits
			g.Play(Race.Xenos, Pass(FreeBooster(g)));
			var before = g.Player(Race.Terrans).State.Resources.Clone();
			g.Play(Race.Terrans, Mine(Titanium));
			ExpectSpent(g, before, ore: 7, credits: 2, qic: 0);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void EndingTheTurnWhileTheResearchStepIsPendingGivesUpTheMine()
		{
			// The inherited gap of the turn check lets the end of the turn, or a pass for the round, through while the tile's
			// research step is pending. The author's call 1: ending the turn gives the mine up, so it never comes in a later
			// turn or round, where the next mine costs its usual price (RB p.11: 2 steps to Titanium, 6 ore; 1 ore and 2 credits)
			var g = AtTheTile(Start());
			g.Play(Race.Terrans, new PassTurnAction());
			g.Expect("active player after the turn", Race.Xenos, g.ActiveRace);
			g.Expect("Terrans' owed mine after the turn", null, g.Player(Race.Terrans).State.OwedMine);
			g.Play(Race.Xenos, Pass(FreeBooster(g)));
			var before = g.Player(Race.Terrans).State.Resources.Clone();
			g.Play(Race.Terrans, Mine(Titanium));
			ExpectSpent(g, before, ore: 7, credits: 2, qic: 0);
			g.Expect("Terrans decision after the mine", PendingDecisionType.PerformConversionOrPassTurn, g.Player(Race.Terrans).Actions.PendingDecision?.Type);
			g.Expect("Terrans' owed mine after the mine", null, g.Player(Race.Terrans).State.OwedMine);

			var round = AtTheTile(Start());
			round.Play(Race.Terrans, Pass(FreeBooster(round)));
			round.Expect("Terrans' owed mine after the pass", null, round.Player(Race.Terrans).State.OwedMine);
			round.Play(Race.Xenos, Pass(FreeBooster(round)));
			round.SkipToRound(2);
			PassUntilTurnOf(round, Race.Terrans);
			var roundBefore = round.Player(Race.Terrans).State.Resources.Clone();
			round.Play(Race.Terrans, Mine(Titanium));
			ExpectSpent(round, roundBefore, ore: 7, credits: 2, qic: 0);
			round.Expect("Terrans decision after the mine of round 2", PendingDecisionType.PerformConversionOrPassTurn, round.Player(Race.Terrans).Actions.PendingDecision?.Type);
			round.Expect("Terrans' owed mine in round 2", null, round.Player(Race.Terrans).State.OwedMine);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void AMineAndPassWhileTheResearchStepIsPendingGivesUpTheMine()
		{
			// The inherited gap of the turn check lets an ordinary mine through while the tile's research step is pending; posted
			// "and pass", it ends the turn on its own way. The author's call 1: ending the turn gives the given mine up, so it
			// does not become due, free, in the player's next turn, where a mine costs its usual price (RB p.11: 1 step to
			// Oxide, 3 ore; 1 ore and 2 credits)
			var g = AtTheTile(Start());
			g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = Titanium, AndPass = true });
			AnswerOffers(g);
			g.Expect("active player after the mine", Race.Xenos, g.ActiveRace);
			g.Expect("Terrans' owed mine after the turn", null, g.Player(Race.Terrans).State.OwedMine);
			g.Expect("the mine given up is written in the log", true, g.Game.GameLogs.SelectMany(l => l.SubLogs ?? new List<GameLog>()).Any(l => l.Message == "gives up the mine"));
			g.Play(Race.Xenos, Pass(FreeBooster(g)));

			g.Expect("active player on the next turn", Race.Terrans, g.ActiveRace);
			g.Expect("Terrans' owed mine on their next turn", null, g.Player(Race.Terrans).State.OwedMine);
			g.Edit(Race.Terrans, state => Purse(state, ore: 4, credits: 2));
			var before = g.Player(Race.Terrans).State.Resources.Clone();
			g.Play(Race.Terrans, Mine(Oxide));
			ExpectSpent(g, before, ore: 4, credits: 2, qic: 0);
			g.Expect("moves the Terrans are left with after the mine", "", Moves(g));
			g.Expect("Terrans decision after the mine", PendingDecisionType.PerformConversionOrPassTurn, g.Player(Race.Terrans).Actions.PendingDecision?.Type);
			g.Expect("Terrans' owed mine after the mine", null, g.Player(Race.Terrans).State.OwedMine);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void WhileTheMineIsDueOnlyItAndFreeActionsAreAccepted()
		{
			var g = AtTheMine(Start()).Edit(Race.Terrans, state => SetPower(state, 0, 0, 7));
			foreach (var move in new PlayerAction[]
			{
				new PowerAction { ActionId = PowerActionType.Gain2Knowledge },
				UpgradeTo("1-7", BuildingType.TradingStation),
				Pass(FreeBooster(g)),
			})
			{
				var refusal = g.Refuses(Race.Terrans, move, "build it or end your turn");
				g.Expect("refused without an exception", true, refusal.Clean);
			}

			// RB p.16: conversions are free actions, also while the mine is due
			var before = g.Player(Race.Terrans).State.Resources.Clone();
			g.Play(Race.Terrans, new ConversionsAction { Conversions = new List<Conversion> { Conversion.OreToCredit } });
			var after = g.Player(Race.Terrans).State.Resources;
			g.Expect("Terrans' ore converted", 1, before.Ores - after.Ores);
			g.Expect("Terrans' credits from the conversion", 1, after.Credits - before.Credits);
			ExpectDue(g);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void ASecondActionWhileTheResearchStepIsPendingDoesNotSkipTheMine()
		{
			// The inherited gap of the turn check: while the tile's research step is pending, another main action is accepted.
			// The step is lost to it, as before this part; the mine is not: it is due once that action is over
			var g = AtTheTile(Start()).Edit(Race.Terrans, state => SetPower(state, 0, 0, 4));
			g.Play(Race.Terrans, new PowerAction { ActionId = PowerActionType.Gain2Knowledge });
			ExpectDue(g);
			g.Edit(Race.Terrans, state => Purse(state, ore: 0, credits: 0));
			var gBefore = g.Player(Race.Terrans).State.Resources.Clone();
			g.Play(Race.Terrans, Mine(Titanium));
			ExpectSpent(g, gBefore, ore: 0, credits: 0, qic: 0);

			// A mine posted while the step is pending is an ordinary one, at its usual price (2 steps to Titanium, 6 ore; 1 ore
			// and 2 credits); the given mine is due after it, free and with its 2 steps (1 to Oxide)
			var h = AtTheTile(Start());
			var before = h.Player(Race.Terrans).State.Resources.Clone();
			h.Play(Race.Terrans, Mine(Titanium));
			ExpectSpent(h, before, ore: 7, credits: 2, qic: 0);
			AnswerOffers(h);
			ExpectDue(h);
			var dueBefore = h.Player(Race.Terrans).State.Resources.Clone();
			h.Play(Race.Terrans, Mine(Oxide));
			ExpectSpent(h, dueBefore, ore: 0, credits: 0, qic: 0);
			h.Expect("Terrans' owed mine after both mines", null, h.Player(Race.Terrans).State.OwedMine);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void TheMineOfATerraformingPieceCannotGoOnAsteroidsOrAGaiaPlanet()
		{
			// The author's call 2: the free steps are temporary steps, and a mine after free terraforming steps goes neither on
			// asteroids nor on a Gaia planet (owner ruling 2026-12-03), even with the Gaiaformer or the Q.I.C. they would take
			var g = AtTheMine(Start()).Edit(Race.Terrans, state => state.Resources.Qic = 1);
			g.Expect("Terrans have an available Gaiaformer", true, GaiaformingUtils.HasAvailableGaiaformer(g.Player(Race.Terrans).State));
			g.Expect("refused without an exception", true, g.Refuses(Race.Terrans, Mine(Asteroids), "Asteroids take no terraforming").Clean);
			g.Expect("planet on 3-6", PlanetType.Gaia, g.Hex(GaiaPlanet).ActualPlanetType);
			g.Expect("refused without an exception", true, g.Refuses(Race.Terrans, Mine(GaiaPlanet), "A Gaia planet takes no terraforming").Clean);
			ExpectDue(g);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void APlayerWithNoMineLeftTakesTheTileAndGivesUpItsMine()
		{
			// RB p.11: a player with all 8 mines built builds no more; the author's call 1: the tile is taken all the same
			var g = WithShuttle(Start(), Race.Terrans, Spaceship.TFMars);
			UpgradeToResearchLab(g, Race.Terrans, "3-16");
			g.Edit(Race.Terrans, state => state.Buildings.Mines = 8);
			g.Play(Race.Terrans, TechSteps.Standard(MineTile));
			g.Play(Race.Terrans, new ResearchTechnologyAction { TrackId = ResearchTrackType.Economy });
			foreach (var hexId in new[] { Titanium, Ice, Terra })
			{
				g.Expect("refused without an exception", true, g.Refuses(Race.Terrans, Mine(hexId), "no mines left").Clean);
			}
			g.Play(Race.Terrans, new PassTurnAction());
			g.Expect("active player after the turn", Race.Xenos, g.ActiveRace);
			g.Expect("Terrans' owed mine", null, g.Player(Race.Terrans).State.OwedMine);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void TheLostPlanetDoesNotSwallowTheMine()
		{
			// RB p.22: level 5 of Navigation places the Lost Planet, which clears the temporary effects; the mine comes after it
			var g = AtNavigationFiveByTheTile();
			g.Play(Race.Terrans, new PlaceLostPlanetAction { HexId = EmptySpace });
			AnswerOffers(g);
			ExpectDue(g);

			// The Lost Planet placed "and pass": the turn does not pass while a mine is owed, and the mine is due all the same
			var pass = AtNavigationFiveByTheTile();
			pass.Play(Race.Terrans, new PlaceLostPlanetAction { HexId = EmptySpace, AndPass = true });
			AnswerOffers(pass);
			pass.Expect("active player after the Lost Planet", Race.Terrans, pass.ActiveRace);
			ExpectDue(pass);
			pass.Play(Race.Terrans, Mine(Titanium));
			pass.Expect("Terrans' owed mine after the mine", null, pass.Player(Race.Terrans).State.OwedMine);

			var givenUp = AtNavigationFiveByTheTile();
			givenUp.Play(Race.Terrans, new PlaceLostPlanetAction { HexId = EmptySpace, AndPass = true });
			AnswerOffers(givenUp);
			givenUp.Play(Race.Terrans, new PassTurnAction());
			givenUp.Expect("Terrans' owed mine after giving it up", null, givenUp.Player(Race.Terrans).State.OwedMine);

			// A base game: the Lost Planet placed "and pass" ends the turn as before. The Taklons have passed the round, so the
			// next turn is the Terrans' own, a new one with no decision left
			var baseGame = Research.ResearchSteps.Start();
			Research.ResearchSteps.StepTo(baseGame, ResearchTrackType.Navigation, 5);
			baseGame.Play(Race.Terrans, new PlaceLostPlanetAction { HexId = EmptySpace, AndPass = true });
			AnswerOffers(baseGame);
			var actions = baseGame.Player(Race.Terrans).Actions;
			baseGame.Expect("Terrans decision after the Lost Planet and pass", null, actions.PendingDecision?.Type);
			baseGame.Expect("Terrans' action of the new turn taken", false, actions.HasPerformedMainAction);
			baseGame.Expect("Terrans' owed mine", null, baseGame.Player(Race.Terrans).State.OwedMine);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void TheItarsCannotTakeTheMineTileInTheGaiaPhase()
		{
			// The author's call 4: the tile the Itars' institute buys in the Gaia phase (RB p.21) cannot be the mine tile, whose
			// mine is built in an action
			var g = WithShuttle(RuleGame.StartLostFleet(Race.Itars, Race.Terrans).SkipSetupWithDefaults(), Race.Itars, Spaceship.TFMars)
				.PlaceBuilding(Race.Itars, "5outlined-0", BuildingType.PlanetaryInstitute)
				.Edit(Race.Itars, state => SetPower(state, 0, 0, 0, 4));
			g.Play(Race.Itars, Pass(FreeBooster(g)));
			g.Play(Race.Terrans, Pass(FreeBooster(g)));
			RaceSteps.PlayToGaiaPhaseDecision<ItarsBurnPowerForTechnologyTileDecision>(g, Race.Itars);
			g.Play(Race.Itars, new ItarsBurnPowerForTechnologyTileAction { Accepted = true });

			var refusal = g.Refuses(Race.Itars, TechSteps.Standard(MineTile), "Gaia phase");
			g.Expect("refused without an exception", true, refusal.Clean);
			var tile = ChooseTileBelow(g, Race.Itars, ResearchTrackType.Economy);
			g.Expect("Itars' tech tiles", tile.ToString(), string.Join(",", g.Player(Race.Itars).State.StandardTechnologyTiles.Select(t => t.Id)));
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void ARollbackReplaysTheTileItsStepAndItsMine()
		{
			// A rollback replays the stored moves from the game's stored start, which holds nothing a shortcut arranged: every
			// move here is legal from the start. The Rebellion holds the mine tile on this board; the Hadsch Hallas Automa
			// takes no power or Q.I.C. action, so it never explores a ship nor covers its spaces
			var ships = Boards.LostFleetShips(1);
			ships.Single(s => s.Ship == Spaceship.Rebellion).TechTile = MineTile;
			ships.Single(s => s.Ship == Spaceship.TFMars).TechTile = StandardTechnologyTileType.Immediate1Ore3Knowledge;
			var g = RuleGame.StartLostFleetSolo(Race.Terrans, Race.HadschHallas, ships: ships).SkipSetupWithDefaults();

			// LF p.9: the Rebellion on I1-0 is 2 spaces from 1-7, in reach with the Terrans' Q.I.C.; a shuttle costs 5 VP
			g.Play(Race.Terrans, new ExploreSpaceshipAction { Ship = Spaceship.Rebellion });
			EndTurn(g);
			g.Play(Race.Terrans, UpgradeTo("3-16", BuildingType.TradingStation));
			EndTurn(g);
			g.Play(Race.Terrans, UpgradeTo("3-16", BuildingType.ResearchLab));
			g.Play(Race.Terrans, TechSteps.Standard(MineTile));
			var tileId = g.Game.Actions.Last().Id;
			var mines = g.Player(Race.Terrans).State.Buildings.Mines;
			// Navigation level 1 gives back the Q.I.C. the exploration took (RB p.14)
			g.Play(Race.Terrans, new ResearchTechnologyAction { TrackId = ResearchTrackType.Navigation });
			var mineId = BuildTheGivenMine(g);
			g.Play(Race.Terrans, new PassTurnAction());
			var expected = Summary(g.Game);

			// GameManager.GetGameAtAction also replays the stored action that follows the one asked for when it is the end of
			// the turn, and then plays the Automa: the game at the mine is the game after that end and the Automa's turn
			g.Expect("the game rolled back to the mine", expected, Summary(g.GameAtAction(mineId)));

			// The research step follows the tile's choice, and no end of the turn: the mine is owed and not built yet
			var atTile = g.GameAtAction(tileId);
			var terrans = atTile.Players.Single(p => p.RaceId == Race.Terrans);
			g.Expect("Terrans' owed mine at the tile", GrantedMine.TwoFreeSteps, terrans.State.OwedMine);
			g.Expect("Terrans decision at the tile", PendingDecisionType.FreeTechnologyStep, terrans.Actions.PendingDecision?.Type);
			g.Expect("Terrans' mines at the tile", mines, terrans.State.Buildings.Mines);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void ABaseGameWritesNoOwedMine()
		{
			// RB p.11: 3 ore a terraforming step (2 to Titanium for the Terrans), then the mine's 1 ore and 2 credits
			var g = RuleGame.Start(Race.Terrans, Race.Xenos).SkipSetupWithDefaults()
				.Edit(Race.Terrans, state => Purse(state, ore: 7, credits: 2));
			g.Play(Race.Terrans, Mine(Titanium));
			g.Expect("Terrans' ore left", 0, g.Player(Race.Terrans).State.Resources.Ores);
			g.Expect("Terrans' credits left", 0, g.Player(Race.Terrans).State.Resources.Credits);
			g.Expect("structure on 4-0", BuildingType.Mine, g.Hex(Titanium).Buildings.Single().Type);
			AnswerOffers(g);
			g.Play(Race.Terrans, new PassTurnAction());
			g.Expect("active player after the turn", Race.Xenos, g.ActiveRace);
			g.Expect("the stored game names no owed mine", false, GameDocumentSerializer.ToJson(g.Game).Contains("OwedMine"));
		}

		private static RuleGame Start() => RuleGame.StartLostFleet(Race.Terrans, Race.Xenos).SkipSetupWithDefaults();

		/// <summary>The Terrans, with a shuttle on the T F Mars, upgrade 3-16 to a research lab and take the mine tile.</summary>
		private static RuleGame AtTheTile(RuleGame g)
		{
			WithShuttle(g, Race.Terrans, Spaceship.TFMars);
			UpgradeToResearchLab(g, Race.Terrans, "3-16");
			g.Play(Race.Terrans, TechSteps.Standard(MineTile));
			return g;
		}

		/// <summary>AtTheTile, then the tile's research step in Economy: the mine is due.</summary>
		private static RuleGame AtTheMine(RuleGame g)
		{
			AtTheTile(g).Play(Race.Terrans, new ResearchTechnologyAction { TrackId = ResearchTrackType.Economy });
			return g;
		}

		/// <summary>
		/// The Terrans research Navigation to level 4 (the Xenos pass the round on the way), are given a federation token for
		/// level 5 (RB p.15), take the mine tile, and take its research step to level 5: the Lost Planet is to be placed.
		/// </summary>
		private static RuleGame AtNavigationFiveByTheTile()
		{
			var g = ResearchTo(Start(), Race.Terrans, ResearchTrackType.Navigation, 0, 4);
			g.Edit(Race.Terrans, state => state.FederationTokens.Add(FederationToken.FromBonus(FederationTokenType.Credits)));
			AtTheTile(g).Play(Race.Terrans, new ResearchTechnologyAction { TrackId = ResearchTrackType.Navigation });
			g.Expect("Terrans level in Navigation", 5, ResearchLevel(g, Race.Terrans, ResearchTrackType.Navigation));
			g.Expect("Terrans decision after the step", PendingDecisionType.PlaceLostPlanet, g.Player(Race.Terrans).Actions.PendingDecision?.Type);
			g.Expect("Terrans' owed mine before the Lost Planet", GrantedMine.TwoFreeSteps, g.Player(Race.Terrans).State.OwedMine);
			return g;
		}

		/// <summary>The given mine is the move the Terrans are left with, with its 2 free steps.</summary>
		private static void ExpectDue(RuleGame g)
		{
			var terrans = g.Player(Race.Terrans);
			g.Expect("moves the Terrans are left with", "ColonizePlanet,PassTurn", Moves(g));
			g.Expect("Terrans' owed mine", GrantedMine.TwoFreeSteps, terrans.State.OwedMine);
			g.Expect("Terrans' temporary steps", 2, terrans.State.TempTerraformationSteps);
			g.Expect("Terrans decision", null, terrans.Actions.PendingDecision?.Type);
		}

		private static string Moves(RuleGame g) => string.Join(",", g.Player(Race.Terrans).Actions.PossibleActions);

		private static void Purse(PlayerState state, int ore, int credits)
		{
			state.Resources.Ores = ore;
			state.Resources.Credits = credits;
		}

		private static void ExpectSpent(RuleGame g, PlayerResources before, int ore, int credits, int qic)
		{
			var after = g.Player(Race.Terrans).State.Resources;
			g.Expect("Terrans' ore spent", ore, before.Ores - after.Ores);
			g.Expect("Terrans' credits spent", credits, before.Credits - after.Credits);
			g.Expect("Terrans' Q.I.C. spent", qic, before.Qic - after.Qic);
		}

		/// <summary>
		/// The Terrans build the given mine on the first hex, in hex id order, of those they can colonize that the engine
		/// accepts; returns the mine's action id.
		/// </summary>
		private static int BuildTheGivenMine(RuleGame g)
		{
			// RB p.11: no mine on a Transdim planet, which the engine refuses with an exception (Construction/MineTests,
			// listed in LATER.md): those are left out, so that an exception on any other planet still fails the test
			var candidates = new MapService(g.Game.BoardState.Map).GetHexesColonizableBy(g.Player(Race.Terrans))
				.Where(o => o.hex.PlanetType != PlanetType.Transdim)
				.Select(o => o.hex.Id)
				.OrderBy(id => id, StringComparer.Ordinal)
				.ToList();
			foreach (var hexId in candidates)
			{
				try
				{
					g.Play(Race.Terrans, Mine(hexId));
					return g.Game.Actions.Last().Id;
				}
				catch (RuleCheckException ex) when (ex.Message.Contains("the engine refused it"))
				{
					// Not this planet: the engine says why, and the next one is tried
				}
			}
			throw new InvalidOperationException("no planet for the given mine");
		}

		/// <summary>The Terrans end the turn; the Automa plays, and its power offers are accepted.</summary>
		private static void EndTurn(RuleGame g)
		{
			g.Play(Race.Terrans, new PassTurnAction());
			AnswerOffers(g);
		}

		/// <summary>The Terrans' tiles, research levels, resources, owed mine and temporary steps; every structure on the map; the Rebellion's stack; the Automa's VP.</summary>
		private static string Summary(GaiaProjectGame game)
		{
			var terrans = game.Players.Single(p => p.RaceId == Race.Terrans);
			var s = terrans.State;
			var r = s.Resources;
			var structures = string.Join(" ", game.BoardState.Map.Hexes
				.SelectMany(h => h.Buildings.Select(b => $"{h.Id}:{b.PlayerId}:{b.Type}"))
				.OrderBy(x => x, StringComparer.Ordinal));
			var rebellion = game.BoardState.LostFleet.Ships.Single(x => x.Id == Spaceship.Rebellion).TechTiles;
			var automa = game.Players.Single(p => p.IsAutoma);
			return $"tiles {string.Join(",", s.StandardTechnologyTiles.Select(t => t.Id))}; "
				+ $"levels {string.Join(",", s.ResearchAdvancements.Select(a => $"{a.Track}{a.Steps}"))}; "
				+ $"{s.Points} VP, {r.Credits}c {r.Ores}o {r.Knowledge}k {r.Qic}q, power {r.Power.Bowl1}/{r.Power.Bowl2}/{r.Power.Bowl3}; "
				+ $"owed {s.OwedMine?.ToString() ?? "none"}, steps {s.TempTerraformationSteps?.ToString() ?? "none"}; "
				+ $"{structures}; Rebellion {rebellion.Remaining}/{rebellion.Total}; Automa {automa.State?.Points} VP";
		}

		/// <summary>
		/// The race's structure on the hex becomes a trading station (shortcut), then is upgraded to a research lab with 3 ore
		/// and 5 credits given (RB p.13); the power offers this makes are accepted. The race then chooses a tech tile.
		/// </summary>
		private static void UpgradeToResearchLab(RuleGame g, Race race, string hexId)
		{
			g.PlaceBuilding(race, hexId, BuildingType.TradingStation).Edit(race, state =>
			{
				state.Resources.Ores += 3;
				state.Resources.Credits += 5;
			});
			g.Play(race, UpgradeTo(hexId, BuildingType.ResearchLab));
			AnswerOffers(g);
			g.Expect($"{race} decision after the upgrade", PendingDecisionType.ChooseTechnologyTile, g.Player(race).Actions.PendingDecision?.Type);
		}

		/// <summary>The active player accepts the power offers that wait for them, one after the other.</summary>
		private static void AnswerOffers(RuleGame g)
		{
			while (g.Game.ActivePlayer?.Actions.PendingDecision is ChargePowerDecision)
			{
				g.Play(g.ActiveRace, new ChargePowerAction { Accepted = true });
			}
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

		private static ColonizePlanetAction Mine(string hexId) => new() { TargetHexId = hexId };
	}
}
