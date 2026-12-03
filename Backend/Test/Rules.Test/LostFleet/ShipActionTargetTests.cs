using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.DataAccess;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Board;
using GaiaProject.Engine.Model.Decisions;
using GaiaProject.Engine.Model.Players;
using Rules.Test.Scenario;
using Xunit;
using static Rules.Test.Scenario.RuleSteps;

namespace Rules.Test.LostFleet
{
	/// <summary>
	/// The spaceship actions whose effect needs a move to follow: the free upgrades of the Twilight and the Rebellion, the
	/// Twilight's +3 range, the T F Mars' free terraforming step and Gaia planet at once, and the Eclipse's mine on asteroids
	/// (LF p.13, p.14). The 2-player games are on the board of
	/// Boards.LostFleet in round 1, the Terrans playing first: the Twilight on I1-0, the T F Mars on I3-0, the Eclipse on
	/// I5-0, 4 spaces from the Terrans' 1-7; the Terrans' starting mines stand on 1-7 and 3-16, the Xenos' on 1-8, 2-10 and
	/// 3-18, next to 3-16. The Ice planet 4-8 is 4 spaces from both Terrans planets; the Titanium planet 4-0 is next to 3-16
	/// and to the Oxide planet 4-4; the asteroids on I2-0 are next to 3-16, those on 12b-1 3 spaces from it; the Transdim planet
	/// 1-10 is next to 1-7, the Transdim planet 2-17 2 spaces from the Terrans' planets. The solo games (the Rebellion in place of the
	/// Twilight) are of the Terrans against an Itars Automa, whose mines stand on 4-8 and 5outlined-0, 4 spaces from the
	/// Terrans' planets; the Volcanic planet 4-11 is next to 4-8. A shuttle is put on a ship by editing the stored game.
	/// </summary>
	public class ShipActionTargetTests
	{
		[Fact]
		[Trait("Rule", "LF-SHIP-24")]
		public void TheTwilightUpgradesATradingStationToAResearchLabForFree()
		{
			// LF p.13, LF art Boards/Ships/Twilight.webp: 3 power and 2 ore, then a trading station becomes a research lab at no
			// further cost (RB p.13: otherwise 5 credits and 3 ore)
			var g = Start()
				.PlaceBuilding(Race.Terrans, "3-16", BuildingType.TradingStation)
				.Edit(Race.Terrans, state =>
				{
					SetPower(state, 0, 0, 3);
					state.Resources.Ores = 2;
					state.Resources.Credits = 0;
				});
			WithShuttle(g, Race.Terrans, Spaceship.Twilight);
			g.Play(Race.Terrans, Use(Spaceship.Twilight, 2));
			ExpectPower(g, Race.Terrans, 3, 0, 0);
			g.Expect("Terrans' ore after paying", 0, g.Player(Race.Terrans).State.Resources.Ores);

			// The author's call 5: the Twilight gives the research lab only: a planetary institute in its place, or the upgrade
			// of a mine, is refused
			var institute = g.Refuses(Race.Terrans, UpgradeTo("3-16", BuildingType.PlanetaryInstitute), "upgrades a trading station to a research lab");
			g.Expect("refused without an exception", true, institute.Clean);
			var mine = g.Refuses(Race.Terrans, UpgradeTo("1-7", BuildingType.TradingStation), "upgrades a trading station to a research lab");
			g.Expect("refused without an exception", true, mine.Clean);

			var before = g.Player(Race.Terrans).State.Resources.Clone();
			g.Play(Race.Terrans, UpgradeTo("3-16", BuildingType.ResearchLab));
			var after = g.Player(Race.Terrans).State.Resources;
			g.Expect("structure on 3-16", BuildingType.ResearchLab, g.Hex("3-16").Buildings.Single().Type);
			g.Expect("Terrans' credits spent by the upgrade", 0, before.Credits - after.Credits);
			g.Expect("Terrans' ore spent by the upgrade", 0, before.Ores - after.Ores);

			// RB p.13: the research lab gives a tech tile at once, as any research lab
			g.Expect("Terrans' decision", PendingDecisionType.ChooseTechnologyTile, g.Player(Race.Terrans).Actions.PendingDecision?.Type);
			var tile = ChooseTileBelow(g, Race.Terrans, ResearchTrackType.Terraformation);
			g.Expect("Terrans' tech tiles", tile.ToString(), string.Join(",", g.Player(Race.Terrans).State.StandardTechnologyTiles.Select(t => t.Id)));
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-25")]
		public void TheTwilightGivesThreeMoreRange()
		{
			// LF p.14: 1 knowledge, then +3 range for the action that follows, as the base special action "+3 range". The Ice
			// planet 4-8 is 4 spaces away, out of the Terrans' range of 1 without Q.I.C.
			var g = OnTheTwilight();
			g.Play(Race.Terrans, Use(Spaceship.Twilight, 3));
			g.Expect("Terrans' knowledge after paying", 0, g.Player(Race.Terrans).State.Resources.Knowledge);
			g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = "4-8" });
			g.Expect("structure on 4-8", BuildingType.Mine, g.Hex("4-8").Buildings.Single().Type);
			g.Expect("Terrans' Q.I.C.", 0, g.Player(Race.Terrans).State.Resources.Qic);
			g.Expect("Terrans' range after the mine", 1, g.Player(Race.Terrans).State.NavigationRange);

			// LF p.9: the range also serves to explore a spaceship: the Eclipse, 4 spaces from 1-7
			var explore = OnTheTwilight();
			explore.Play(Race.Terrans, Use(Spaceship.Twilight, 3));
			explore.Play(Race.Terrans, new ExploreSpaceshipAction { Ship = Spaceship.Eclipse });
			var eclipse = explore.Game.BoardState.LostFleet.Ships.Single(s => s.Id == Spaceship.Eclipse);
			explore.Expect("Terrans' shuttle on the Eclipse", true, eclipse.Shuttles.Any(s => s.PlayerId == explore.Player(Race.Terrans).Id));
			explore.Expect("Terrans' range after the exploration", 1, explore.Player(Race.Terrans).State.NavigationRange);
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-26")]
		public void TheRebellionUpgradesAMineToATradingStationForFree()
		{
			// LF p.13, LF art Boards/Ships/Rebellion.webp: 3 power and 1 ore, then a mine becomes a trading station at no
			// further cost (RB p.13: otherwise 6 credits and 2 ore, or 3 credits and 2 ore beside another player). RB p.18: the
			// round's tile of 3 VP for a trading station scores it
			var g = OnTheRebellion().EditGame(game =>
				game.BoardState.ScoringBoard.ScoringTiles.Single(t => t.RoundNumber == 1).Id = RoundScoringTileType.PointsPerTradingStation3);
			g.Play(Race.Terrans, Use(Spaceship.Rebellion, 2));
			ExpectPower(g, Race.Terrans, 3, 0, 0);
			g.Expect("Terrans' ore after paying", 0, g.Player(Race.Terrans).State.Resources.Ores);
			var points = g.Player(Race.Terrans).State.Points;
			// The upgrade the ship gives is the only one allowed
			var other = g.Refuses(Race.Terrans, UpgradeTo("1-7", BuildingType.PlanetaryInstitute), "upgrades a mine to a trading station");
			g.Expect("refused without an exception", true, other.Clean);
			g.Play(Race.Terrans, UpgradeTo("1-7", BuildingType.TradingStation));
			g.Expect("structure on 1-7", BuildingType.TradingStation, g.Hex("1-7").Buildings.Single().Type);
			g.Expect("Terrans' credits", 0, g.Player(Race.Terrans).State.Resources.Credits);
			g.Expect("Terrans' ore", 0, g.Player(Race.Terrans).State.Resources.Ores);
			g.Expect("Terrans' VP of the round's tile", 3, g.Player(Race.Terrans).State.Points - points);

			// Beside the Automa's mine on 4-8 the upgrade costs nothing either
			var beside = OnTheRebellion().PlaceBuilding(Race.Terrans, "4-11", BuildingType.Mine);
			beside.Expect("the Automa's mine on 4-8", true, beside.Hex("4-8").Buildings.Any(b => b.PlayerId == PlayerInGame.AutomaId));
			beside.Play(Race.Terrans, Use(Spaceship.Rebellion, 2));
			beside.Play(Race.Terrans, UpgradeTo("4-11", BuildingType.TradingStation));
			beside.Expect("structure on 4-11", BuildingType.TradingStation, beside.Hex("4-11").Buildings.Single().Type);
			beside.Expect("Terrans' credits", 0, beside.Player(Race.Terrans).State.Resources.Credits);
			beside.Expect("Terrans' ore", 0, beside.Player(Race.Terrans).State.Resources.Ores);

			// RB p.17: the neighbour's power offer arrives as usual. The Automa is never offered power, so the Rebellion's board
			// stands in for the Twilight's in a 2-player game: the trading station on 3-16 charges the Xenos 1 power, the value of
			// their mine on 3-18, which is free and needs no decision
			var offer = Start()
				.EditGame(game => LostFleetRules.Ship(game, Spaceship.Twilight).Id = Spaceship.Rebellion)
				.Edit(Race.Terrans, state =>
				{
					SetPower(state, 0, 0, 3);
					state.Resources.Ores = 1;
					state.Resources.Credits = 0;
				})
				.Edit(Race.Xenos, state => SetPower(state, 2, 4, 0));
			WithShuttle(offer, Race.Terrans, Spaceship.Rebellion);
			offer.Play(Race.Terrans, Use(Spaceship.Rebellion, 2));
			offer.Play(Race.Terrans, UpgradeTo("3-16", BuildingType.TradingStation));
			offer.Expect("Terrans' credits", 0, offer.Player(Race.Terrans).State.Resources.Credits);
			ExpectPower(offer, Race.Xenos, 1, 5, 0);
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-27")]
		public void TheTFMarsGivesAFreeTerraformingStep()
		{
			// LF p.14: 3 credits, then a mine with 1 free terraforming step, as the base power action. The Oxide planet 4-4,
			// 1 step from Terra and next to the Terrans' mine on 4-0, then costs the mine's 1 ore and 2 credits only (RB p.11)
			var g = OnTheTFMars();
			var start = g.Player(Race.Terrans).State.Resources.Clone();
			g.Play(Race.Terrans, Use(Spaceship.TFMars, 3));
			g.Expect("Terrans' credits spent by the ship", 3, start.Credits - g.Player(Race.Terrans).State.Resources.Credits);

			// The author's call 2: asteroids take no terraforming, so the mine cannot go on the asteroids I2-0
			var asteroids = g.Refuses(Race.Terrans, new ColonizePlanetAction { TargetHexId = "I2-0" }, "Asteroids take no terraforming");
			g.Expect("refused without an exception", true, asteroids.Clean);

			var before = g.Player(Race.Terrans).State.Resources.Clone();
			g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = "4-4" });
			var after = g.Player(Race.Terrans).State.Resources;
			g.Expect("structure on 4-4", BuildingType.Mine, g.Hex("4-4").Buildings.Single().Type);
			g.Expect("Terrans' ore spent by the mine", 1, before.Ores - after.Ores);
			g.Expect("Terrans' credits spent by the mine", 2, before.Credits - after.Credits);
			g.Expect("Terrans' free steps left", null, g.Player(Race.Terrans).State.TempTerraformationSteps);

			// The author's call 1: with all 8 mines built there is no mine to follow, and nothing is paid
			var noMine = OnTheTFMars().Edit(Race.Terrans, state => state.Buildings.Mines = 8);
			var refusal = noMine.Refuses(Race.Terrans, Use(Spaceship.TFMars, 3), "no mine left to build");
			noMine.Expect("refused without an exception", true, refusal.Clean);
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-32")]
		public void TheMineAfterTheTFMarsStepCannotGoOnAGaiaPlanet()
		{
			// LF p.14: the T F Mars' step is as the base power action; owner ruling 2026-12-03: the mine that follows cannot be
			// on a Gaia planet, which takes no terraforming. The Gaia planet 3-6 is 2 spaces from the Terrans' 3-16: their 2
			// Q.I.C. pay the range and the planet
			var g = OnTheTFMars().Edit(Race.Terrans, state =>
				(state.Resources.Qic, state.Resources.Ores, state.Resources.Credits) = (2, 15, 15));
			g.Expect("planet on 3-6", PlanetType.Gaia, g.Hex(GaiaPlanet).ActualPlanetType);
			g.Play(Race.Terrans, Use(Spaceship.TFMars, 3));

			var printed = g.Refuses(Race.Terrans, new ColonizePlanetAction { TargetHexId = GaiaPlanet }, "A Gaia planet takes no terraforming");
			g.Expect("refused without an exception", true, printed.Clean);
			// The author's call 2, confirmed by the same ruling: nor on asteroids
			g.Refuses(Race.Terrans, new ColonizePlanetAction { TargetHexId = Asteroids }, "Asteroids take no terraforming");

			// A Transdim planet turned Gaia by the T F Mars' own Gaia project, the Terrans' Gaiaformer on it (RB p.10: a Gaia
			// planet for every rule): the step of the same ship, in their next turn, cannot end there either
			var turned = OnTheTFMarsForAGaiaProject(Start()).Edit(Race.Terrans, state =>
				(state.Resources.Ores, state.Resources.Credits) = (15, 15));
			turned.Play(Race.Terrans, Use(Spaceship.TFMars, 2));
			turned.Play(Race.Terrans, new StartGaiaProjectAction { HexId = Transdim });
			turned.Play(Race.Terrans, new PassTurnAction());
			turned.Play(Race.Xenos, Pass(FreeBooster(turned)));
			turned.Play(Race.Terrans, Use(Spaceship.TFMars, 3));

			var transdim = turned.Refuses(Race.Terrans, new ColonizePlanetAction { TargetHexId = Transdim }, "A Gaia planet takes no terraforming");
			turned.Expect("refused without an exception", true, transdim.Clean);
			turned.Expect("structure on 1-10", BuildingType.Gaiaformer, turned.Hex(Transdim).Buildings.Single().Type);
		}

		[Theory]
		[Trait("Kind", "Other")]
		[InlineData(Spaceship.Twilight, 2, "no trading station")]
		[InlineData(Spaceship.Rebellion, 2, "no mine to upgrade")]
		public void AnUpgradeSpaceWithNothingToUpgradeIsRefusedBeforeAnythingIsPaid(Spaceship ship, int space, string reason)
		{
			// The author's call 1: a player who can pay, with no building the space can upgrade or no building left to put in
			// its place. Refuses checks that the stored game, the resources and the space with it, is unchanged
			var arrangements = ship == Spaceship.Twilight
				? new[]
				{
					// No trading station on the map
					Start(),
					// A trading station, but the 3 research labs are built
					Start().PlaceBuilding(Race.Terrans, "3-16", BuildingType.TradingStation).Edit(Race.Terrans, state => state.Buildings.ResearchLabs = 3),
				}
				: new[]
				{
					// The 4 trading stations are built
					Solo().Edit(Race.Terrans, state => state.Buildings.TradingStations = 4),
					// RB p.20: the Lantids' only mine stands beside the Automa's, and such a mine cannot be upgraded
					LantidsBesideTheAutoma(),
				};
			foreach (var g in arrangements)
			{
				var race = g.ActiveRace;
				g.Edit(race, state =>
				{
					SetPower(state, 0, 0, 3);
					state.Resources.Ores = 2;
					state.Resources.Credits = 20;
				});
				WithShuttle(g, race, ship);
				var refusal = g.Refuses(race, Use(ship, space), reason);
				g.Expect("refused without an exception", true, refusal.Clean);
			}
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void TheMarkLeavesWithItsUpgradeAndNeverTouchesAnOrdinaryOne()
		{
			// The free upgrade of the Twilight on 3-16; then, next turn, an ordinary one on 1-7 costs its 5 credits and 3 ore
			var g = Start()
				.PlaceBuilding(Race.Terrans, "3-16", BuildingType.TradingStation)
				.PlaceBuilding(Race.Terrans, "1-7", BuildingType.TradingStation)
				.Edit(Race.Terrans, state =>
				{
					SetPower(state, 0, 0, 3);
					state.Resources.Ores = 5;
					state.Resources.Credits = 5;
				});
			WithShuttle(g, Race.Terrans, Spaceship.Twilight);
			g.Play(Race.Terrans, Use(Spaceship.Twilight, 2));
			g.Expect("Terrans' mark", ShipActionEffect.UpgradeTradingStationToResearchLab, g.Player(Race.Terrans).State.PendingShipEffect);
			g.Play(Race.Terrans, UpgradeTo("3-16", BuildingType.ResearchLab));
			g.Expect("Terrans' mark after the upgrade", null, g.Player(Race.Terrans).State.PendingShipEffect);
			ChooseTileBelow(g, Race.Terrans, ResearchTrackType.Terraformation);
			g.Play(Race.Terrans, new PassTurnAction());
			if (g.Player(Race.Xenos).Actions.PendingDecision is ChargePowerDecision)
			{
				g.Play(Race.Xenos, new ChargePowerAction { Accepted = false });
			}
			g.Play(Race.Xenos, Pass(FreeBooster(g)));

			var before = g.Player(Race.Terrans).State.Resources.Clone();
			g.Play(Race.Terrans, UpgradeTo("1-7", BuildingType.ResearchLab));
			var after = g.Player(Race.Terrans).State.Resources;
			g.Expect("Terrans' credits spent by the ordinary upgrade", 5, before.Credits - after.Credits);
			g.Expect("Terrans' ore spent by the ordinary upgrade", 3, before.Ores - after.Ores);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void WhileAFollowUpIsOwedOtherMovesAreRefused()
		{
			// After the Rebellion's power action only the upgrade, and free actions, are accepted
			var g = OnTheRebellion().Edit(Race.Terrans, state => state.Resources.Ores = 2);
			g.Play(Race.Terrans, Use(Spaceship.Rebellion, 2));

			var mine = g.Refuses(Race.Terrans, new ColonizePlanetAction { TargetHexId = "4-0" }, "make the upgrade");
			g.Expect("a mine refused without an exception", true, mine.Clean);
			var endTurn = g.Refuses(Race.Terrans, new PassTurnAction(), "make the upgrade");
			g.Expect("ending the turn refused without an exception", true, endTurn.Clean);
			var pass = g.Refuses(Race.Terrans, Pass(FreeBooster(g)), "make the upgrade");
			g.Expect("passing refused without an exception", true, pass.Clean);

			// RB p.16: free actions stay allowed
			g.Play(Race.Terrans, new ConversionsAction { Conversions = new() { Conversion.OreToCredit } });
			g.Play(Race.Terrans, UpgradeTo("1-7", BuildingType.TradingStation));
			g.Expect("Terrans' credits", 1, g.Player(Race.Terrans).State.Resources.Credits);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void ARollbackUndoesAShipActionAndItsFollowUp()
		{
			// The rollback replays the stored moves from the game's start without validating them, so no arranged position. The
			// Terrans upgrade 3-16 to a trading station; the Xenos' trading station on 3-18, next to it, offers them 2 power,
			// which lets them burn 3 tokens to area III; they reach the Twilight from 1-7 with their starting Q.I.C., and once
			// the Xenos have passed upgrade 3-16 to a research lab by the Twilight's power action
			var g = Start();
			g.Play(Race.Terrans, UpgradeTo("3-16", BuildingType.TradingStation));
			g.Play(Race.Terrans, new PassTurnAction());
			g.Play(Race.Xenos, UpgradeTo("3-18", BuildingType.TradingStation));
			AnswerOffers(g);
			g.Play(Race.Xenos, new PassTurnAction());
			AnswerOffers(g);
			g.Play(Race.Terrans, new ExploreSpaceshipAction { Ship = Spaceship.Twilight });
			g.Play(Race.Terrans, new PassTurnAction());
			g.Play(Race.Xenos, Pass(FreeBooster(g)));
			var beforeId = g.Game.Actions.Last().Id;
			var before = Summary(g.Game);

			g.Play(Race.Terrans, Use(Spaceship.Twilight, 2));
			g.Play(Race.Terrans, UpgradeTo("3-16", BuildingType.ResearchLab));
			var upgradeId = g.Game.Actions.Last().Id;
			var afterUpgrade = Summary(g.Game);
			AnswerOffers(g);
			ChooseTileBelow(g, Race.Terrans, ResearchTrackType.Terraformation);

			g.Expect("the game rolled back to before the ship action", before, Summary(g.GameAtAction(beforeId)));
			// The replay of the upgrade finds the mark and pays nothing, as the live move did
			g.Expect("the game rolled back to the free upgrade", afterUpgrade, Summary(g.GameAtAction(upgradeId)));
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void ABaseGamesUpgradeIsUntouched()
		{
			// RB p.13 (ACT-UPGRADE-01, ACT-UPGRADE-05, ACT-UPGRADE-13): in a base game, with no opponent within 2 spaces of
			// 3-16, a trading station costs 6 credits and 2 ore, a research lab 5 credits and 3 ore and gives a tech tile
			var g = RuleGame.Start(Race.Terrans, Race.Taklons).SkipSetupWithDefaults();
			var start = g.Player(Race.Terrans).State.Resources.Clone();
			g.Play(Race.Terrans, UpgradeTo("3-16", BuildingType.TradingStation));
			var station = g.Player(Race.Terrans).State.Resources.Clone();
			g.Expect("Terrans' credits spent on the trading station", 6, start.Credits - station.Credits);
			g.Expect("Terrans' ore spent on the trading station", 2, start.Ores - station.Ores);
			g.Play(Race.Terrans, new PassTurnAction());
			g.Play(Race.Taklons, Pass(FreeBooster(g)));

			g.Play(Race.Terrans, UpgradeTo("3-16", BuildingType.ResearchLab));
			var lab = g.Player(Race.Terrans).State.Resources;
			g.Expect("Terrans' credits spent on the research lab", 5, station.Credits - lab.Credits);
			g.Expect("Terrans' ore spent on the research lab", 3, station.Ores - lab.Ores);
			g.Expect("Terrans' decision", PendingDecisionType.ChooseTechnologyTile, g.Player(Race.Terrans).Actions.PendingDecision?.Type);
			g.Expect("the stored game names no ship effect", false, GameDocumentSerializer.ToJson(g.Game).Contains("PendingShipEffect"));
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-28")]
		public void TheTFMarsMakesAGaiaPlanetAtOnce()
		{
			// LF p.14, LF art Boards/Ships/TFMars.webp: 2 power, then a Gaia project that moves no power tokens to the Gaia area
			// and whose Transdim planet becomes a Gaia planet at once. The Terrans keep 2 tokens only, where a Gaia project at
			// level 1 moves 6 (RB p.22); the Transdim planet 1-10 is next to 1-7
			var g = OnTheTFMarsForAGaiaProject(Start());
			g.Play(Race.Terrans, Use(Spaceship.TFMars, 2));
			ExpectPower(g, Race.Terrans, 2, 0, 0);
			g.Expect("Terrans' mark", ShipActionEffect.InstantGaiaProject, g.Player(Race.Terrans).State.PendingShipEffect);
			var endTurn = g.Refuses(Race.Terrans, new PassTurnAction(), "start the Gaia project");
			g.Expect("ending the turn refused without an exception", true, endTurn.Clean);

			g.Play(Race.Terrans, new StartGaiaProjectAction { HexId = Transdim });
			ExpectPower(g, Race.Terrans, 2, 0, 0);
			g.Expect("Terrans' tokens in the Gaia area", 0, g.Player(Race.Terrans).State.Resources.Power.GaiaArea);
			// RB p.12: the Gaiaformer stands on the planet
			g.Expect("structure on 1-10", BuildingType.Gaiaformer, g.Hex(Transdim).Buildings.Single().Type);
			g.Expect("planet on 1-10", PlanetType.Gaia, g.Hex(Transdim).ActualPlanetType);
			g.Expect("planet turned Gaia on 1-10", 1, PlanetTurnedGaiaEvents(g.Game, Transdim));
			g.Expect("Terrans' mark after the Gaia project", null, g.Player(Race.Terrans).State.PendingShipEffect);

			// RB p.12: the mine on the Gaia planet of the player's own Gaiaformer costs the mine only, and frees the Gaiaformer
			g.Play(Race.Terrans, new PassTurnAction());
			g.Play(Race.Xenos, Pass(FreeBooster(g)));
			var before = g.Player(Race.Terrans).State.Resources.Clone();
			g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = Transdim });
			var after = g.Player(Race.Terrans).State;
			g.Expect("structure on 1-10 after the mine", BuildingType.Mine, g.Hex(Transdim).Buildings.Single().Type);
			g.Expect("Terrans' ore spent by the mine", 1, before.Ores - after.Resources.Ores);
			g.Expect("Terrans' credits spent by the mine", 2, before.Credits - after.Resources.Credits);
			g.Expect("Terrans' Q.I.C. spent by the mine", 0, before.Qic - after.Resources.Qic);
			g.Expect("Terrans' Gaiaformers available", 1, after.Gaiaformers.Count(gf => gf.Unlocked && gf.Available));

			// RB p.10: the Gaia phase turns the planets of the Gaia projects of the round before, and returns the tokens of the
			// Gaia area: this planet is turned already, and no token is there, so the Terrans (whose tokens would return to area
			// II, RB p.20), the Itars (who trade 4 of them for a tech tile, RB p.20) and the Bal T'aks (whose Gaiaformers there
			// return, RB p.21) gain nothing from it. Each has a mine on 1-7, next to 1-10, and a Gaiaformer
			foreach (var race in new[] { Race.Terrans, Race.Itars, Race.BalTaks })
			{
				var x = OnTheTFMarsForAGaiaProject(RuleGame.StartLostFleet(race, Race.Xenos).SkipSetupWithDefaults(), race);
				x.Play(race, Use(Spaceship.TFMars, 2));
				x.Play(race, new StartGaiaProjectAction { HexId = Transdim });
				x.Expect($"{race}' tokens in the Gaia area", 0, x.Player(race).State.Resources.Power.GaiaArea);
				x.Expect($"{race}' Gaiaformers in the Gaia area", 0, x.Player(race).State.Gaiaformers.Count(gf => gf.SpentInGaiaArea));
				var tiles = x.Player(race).State.StandardTechnologyTiles.Count;
				x.Play(race, new PassTurnAction());
				x.Play(Race.Xenos, Pass(FreeBooster(x)));
				x.Play(race, Pass(FreeBooster(x)));
				x.SkipToRound(2);
				x.Expect($"{race}' structure on 1-10 in round 2", BuildingType.Gaiaformer, x.Hex(Transdim).Buildings.Single().Type);
				x.Expect($"planet turned Gaia on 1-10 by round 2 ({race})", 1, PlanetTurnedGaiaEvents(x.Game, Transdim));
				x.Expect($"{race}' tokens in the Gaia area in round 2", 0, x.Player(race).State.Resources.Power.GaiaArea);
				x.Expect($"{race}' tech tiles in round 2", tiles, x.Player(race).State.StandardTechnologyTiles.Count);
			}

			// LF p.14: "You may still spend Q.I.C.s to increase your range". The Transdim planet 2-17, 2 spaces from the Terrans'
			// planets, is out of their range of 1 and takes 1 Q.I.C. (RB p.11: each Q.I.C. adds 2): refused without it
			var noQic = OnTheTFMarsForAGaiaProject(Start());
			noQic.Play(Race.Terrans, Use(Spaceship.TFMars, 2));
			var outOfRange = noQic.Refuses(Race.Terrans, new StartGaiaProjectAction { HexId = FarTransdim }, "not in range");
			noQic.Expect("refused without an exception", true, outOfRange.Clean);

			var far = OnTheTFMarsForAGaiaProject(Start()).Edit(Race.Terrans, state => state.Resources.Qic = 1);
			far.Play(Race.Terrans, Use(Spaceship.TFMars, 2));
			far.Play(Race.Terrans, new StartGaiaProjectAction { HexId = FarTransdim });
			far.Expect("structure on 2-17", BuildingType.Gaiaformer, far.Hex(FarTransdim).Buildings.Single().Type);
			far.Expect("planet on 2-17", PlanetType.Gaia, far.Hex(FarTransdim).ActualPlanetType);
			far.Expect("Terrans' Q.I.C. after the Gaia project", 0, far.Player(Race.Terrans).State.Resources.Qic);
			ExpectPower(far, Race.Terrans, 2, 0, 0);
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-17")]
		public void TheTaklonsPayTwoPowerWithTheBrainstone()
		{
			// The author's call 6: the Taklons pay the T F Mars' 2 power with the brainstone when their ordinary tokens in area
			// III are fewer than 2; the brainstone goes to area I and its third power is lost (RB p.20: it counts 3)
			var one = TaklonsOnTheTFMars(0, 0, 1, PowerPools.BrainstoneLocation.Bowl3);
			one.Play(Race.Taklons, Use(Spaceship.TFMars, 2));
			one.Expect("Taklons' brainstone", PowerPools.BrainstoneLocation.Bowl1, one.Player(Race.Taklons).State.Resources.Power.Brainstone);
			ExpectPower(one, Race.Taklons, 0, 0, 1);

			// With 2 ordinary tokens in area III those are spent, and the brainstone stays
			var two = TaklonsOnTheTFMars(0, 0, 2, PowerPools.BrainstoneLocation.Bowl3);
			two.Play(Race.Taklons, Use(Spaceship.TFMars, 2));
			two.Expect("Taklons' brainstone", PowerPools.BrainstoneLocation.Bowl3, two.Player(Race.Taklons).State.Resources.Power.Brainstone);
			ExpectPower(two, Race.Taklons, 2, 0, 0);

			// RB p.16, p.20: from area II a burn moves the brainstone up first, with one ordinary token of area II removed; it
			// then pays, as nothing else is in area III
			var burnt = TaklonsOnTheTFMars(0, 1, 0, PowerPools.BrainstoneLocation.Bowl2);
			burnt.Play(Race.Taklons, Use(Spaceship.TFMars, 2));
			burnt.Expect("Taklons' brainstone after a burn", PowerPools.BrainstoneLocation.Bowl1, burnt.Player(Race.Taklons).State.Resources.Power.Brainstone);
			ExpectPower(burnt, Race.Taklons, 0, 0, 0);

			// With 1 ordinary token already in area III the brainstone still pays after the burn, and that token stays
			var beside = TaklonsOnTheTFMars(0, 2, 1, PowerPools.BrainstoneLocation.Bowl2);
			beside.Play(Race.Taklons, Use(Spaceship.TFMars, 2));
			beside.Expect("Taklons' brainstone after a burn beside a token", PowerPools.BrainstoneLocation.Bowl1, beside.Player(Race.Taklons).State.Resources.Power.Brainstone);
			ExpectPower(beside, Race.Taklons, 0, 1, 1);
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-29")]
		public void TheEclipseBuildsOnAsteroidsWithoutAGaiaformer()
		{
			// LF p.14, LF art Boards/Ships/Eclipse.webp: 6 credits, then a mine on asteroids in range at no extra cost, which
			// needs no Gaiaformer and uses none (LF p.10: otherwise a mine on asteroids retires one). The asteroids I2-0 are next
			// to 3-16; the Terrans have no Gaiaformer unlocked
			var g = OnTheEclipse(Start().Edit(Race.Terrans, LockTheGaiaformers));
			g.Play(Race.Terrans, Use(Spaceship.Eclipse, 3));
			g.Expect("Terrans' credits after paying", 0, g.Player(Race.Terrans).State.Resources.Credits);
			g.Expect("Terrans' mark", ShipActionEffect.AsteroidMine, g.Player(Race.Terrans).State.PendingShipEffect);

			// Another planet in its place, the Titanium planet 4-0 next to 3-16, is refused
			var titanium = g.Refuses(Race.Terrans, new ColonizePlanetAction { TargetHexId = "4-0" }, "builds a mine on asteroids");
			g.Expect("refused without an exception", true, titanium.Clean);

			var before = g.Player(Race.Terrans).State.Resources.Clone();
			g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = Asteroids });
			var after = g.Player(Race.Terrans).State;
			g.Expect("structure on I2-0", BuildingType.Mine, g.Hex(Asteroids).Buildings.Single().Type);
			g.Expect("Terrans' ore spent by the mine", 0, before.Ores - after.Resources.Ores);
			g.Expect("Terrans' credits spent by the mine", 0, before.Credits - after.Resources.Credits);
			g.Expect("Terrans' Q.I.C. spent by the mine", 0, before.Qic - after.Resources.Qic);
			g.Expect("Terrans' retired Gaiaformers", 0, after.Gaiaformers.Count(gf => gf.Retired));
			g.Expect("Terrans' mark after the mine", null, after.PendingShipEffect);

			// With an available Gaiaformer, it stays available
			var with = OnTheEclipse(Start());
			with.Play(Race.Terrans, Use(Spaceship.Eclipse, 3));
			with.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = Asteroids });
			var withState = with.Player(Race.Terrans).State;
			with.Expect("Terrans' Gaiaformers available", 1, withState.Gaiaformers.Count(gf => gf.Unlocked && gf.Available));
			with.Expect("Terrans' retired Gaiaformers", 0, withState.Gaiaformers.Count(gf => gf.Retired));

			// LF p.14: Q.I.C. may extend the range; the asteroids on 12b-1, 3 spaces from 3-16, take 1 at range 1 (RB p.11)
			var far = OnTheEclipse(Start().Edit(Race.Terrans, state => state.Resources.Qic = 1));
			far.Play(Race.Terrans, Use(Spaceship.Eclipse, 3));
			far.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = FarAsteroids });
			far.Expect("structure on 12b-1", BuildingType.Mine, far.Hex(FarAsteroids).Buildings.Single().Type);
			far.Expect("Terrans' Q.I.C.", 0, far.Player(Race.Terrans).State.Resources.Qic);

			// The author's call 3: the Lantids' mine beside the Xenos' on I2-0 is free like any mine of this action
			var lantids = OnTheEclipse(RuleGame.StartLostFleet(Race.Lantids, Race.Xenos).SkipSetupWithDefaults()
				.PlaceBuilding(Race.Xenos, Asteroids, BuildingType.Mine), Race.Lantids);
			lantids.Play(Race.Lantids, Use(Spaceship.Eclipse, 3));
			var beforeLantids = lantids.Player(Race.Lantids).State.Clone();
			lantids.Play(Race.Lantids, new ColonizePlanetAction { TargetHexId = Asteroids });
			var afterLantids = lantids.Player(Race.Lantids).State;
			lantids.Expect("structures on I2-0", 2, lantids.Hex(Asteroids).Buildings.Count);
			lantids.Expect("Lantids' ore spent by the mine", 0, beforeLantids.Resources.Ores - afterLantids.Resources.Ores);
			lantids.Expect("Lantids' credits spent by the mine", 0, beforeLantids.Resources.Credits - afterLantids.Resources.Credits);
			lantids.Expect("Lantids' retired Gaiaformers", 0, afterLantids.Gaiaformers.Count(gf => gf.Retired));
		}

		[Theory]
		[Trait("Kind", "Other")]
		[InlineData(Spaceship.TFMars, 2)]
		[InlineData(Spaceship.Eclipse, 3)]
		public void ASpaceWithoutATargetIsRefusedBeforeAnythingIsPaid(Spaceship ship, int space)
		{
			// The author's call 1: a player who can pay, with no target for the move that would follow, is told why. Refuses
			// checks that the stored game, the resources and the space with it, is unchanged
			var arrangements = ship == Spaceship.TFMars
				? new[]
				{
					// No Gaiaformer unlocked, the Transdim planet 1-10 in range
					(Start().Edit(Race.Terrans, LockTheGaiaformers), "cannot start a Gaia project"),
					// RB p.12: a Gaiaformer, but 1-10 is a Gaia planet already (arranged) and no other Transdim planet is in range
					// without Q.I.C.
					(Start().EditGame(game => game.BoardState.Map.Hexes.Single(h => h.Id == Transdim).WasGaiaformed = true), "cannot start a Gaia project"),
				}
				: new[]
				{
					// The 8 mines are built, the asteroids I2-0 in range: no mine is left, as for the T F Mars' step
					(Start().Edit(Race.Terrans, state => state.Buildings.Mines = 8), "You have no mine left to build."),
					// The Xenos have a mine on I2-0, and no other asteroids are in range without Q.I.C.
					(Start().PlaceBuilding(Race.Xenos, Asteroids, BuildingType.Mine), "You have no asteroids in reach to build on."),
				};
			foreach (var (g, reason) in arrangements)
			{
				g.Edit(Race.Terrans, state =>
				{
					SetPower(state, 0, 0, 2);
					state.Resources.Credits = 6;
					state.Resources.Qic = 0;
				});
				WithShuttle(g, Race.Terrans, ship);
				var refusal = g.Refuses(Race.Terrans, Use(ship, space), reason);
				g.Expect("refused without an exception", true, refusal.Clean);
			}
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void TheMarkLeavesWithItsMoveAndNeverTouchesAnOrdinaryMove()
		{
			// The T F Mars' Gaia project on 1-10; then, next turn, an ordinary one on 2-17 (1 Q.I.C. for range) moves its 4 tokens:
			// the Terrans have 2 Gaiaformers, as at level 3 of the Gaia Project area (RB p.22)
			var g = OnTheTFMarsForAGaiaProject(Start()).Edit(Race.Terrans, state =>
			{
				SetPower(state, 4, 0, 2);
				state.Resources.Qic = 1;
				var second = state.Gaiaformers.First(gf => !gf.Unlocked);
				second.Unlocked = true;
				second.Available = true;
			});
			g.Play(Race.Terrans, Use(Spaceship.TFMars, 2));
			g.Play(Race.Terrans, new StartGaiaProjectAction { HexId = Transdim });
			g.Expect("Terrans' mark after the Gaia project", null, g.Player(Race.Terrans).State.PendingShipEffect);
			g.Play(Race.Terrans, new PassTurnAction());
			g.Play(Race.Xenos, Pass(FreeBooster(g)));
			g.Play(Race.Terrans, new StartGaiaProjectAction { HexId = "2-17" });
			g.Expect("Terrans' tokens in the Gaia area", 4, g.Player(Race.Terrans).State.Resources.Power.GaiaArea);
			ExpectPower(g, Race.Terrans, 2, 0, 0);
			g.Expect("planet on 2-17", PlanetType.Transdim, g.Hex("2-17").ActualPlanetType);

			// The Eclipse's mine on I2-0; then, next turn, an ordinary mine on the asteroids on 12b-1 (1 Q.I.C. for range)
			// retires a Gaiaformer (LF p.10)
			var h = OnTheEclipse(Start().Edit(Race.Terrans, state => state.Resources.Qic = 1));
			h.Play(Race.Terrans, Use(Spaceship.Eclipse, 3));
			h.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = Asteroids });
			h.Expect("Terrans' mark after the mine", null, h.Player(Race.Terrans).State.PendingShipEffect);
			h.Play(Race.Terrans, new PassTurnAction());
			h.Play(Race.Xenos, Pass(FreeBooster(h)));
			h.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = FarAsteroids });
			h.Expect("Terrans' retired Gaiaformers", 1, h.Player(Race.Terrans).State.Gaiaformers.Count(gf => gf.Retired));
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void ABaseGamesGaiaProjectAndMineAreUntouched()
		{
			// RB p.12, p.22 (ACT-GAIA-05, ACT-GAIA-11): in a base game a Gaia project at level 1 moves 6 tokens to the Gaia area
			// and leaves a Gaiaformer on the Transdim planet 1-10, which stays Transdim until the Gaia phase (GAIAPHASE-02).
			// RB p.11 (ACT-MINE-01): a mine on the Terra planet 4-15, next to a Terrans mine on 4-12, costs 1 ore and 2 credits
			var g = RuleGame.Start(Race.Terrans, Race.Taklons).SkipSetupWithDefaults()
				.PlaceBuilding(Race.Terrans, "4-12", BuildingType.Mine)
				.Edit(Race.Terrans, state => SetPower(state, 2, 4, 2));
			g.Play(Race.Terrans, new StartGaiaProjectAction { HexId = Transdim });
			g.Expect("Terrans' tokens in the Gaia area", 6, g.Player(Race.Terrans).State.Resources.Power.GaiaArea);
			g.Expect("structure on 1-10", BuildingType.Gaiaformer, g.Hex(Transdim).Buildings.Single().Type);
			g.Expect("planet on 1-10", PlanetType.Transdim, g.Hex(Transdim).ActualPlanetType);
			g.Expect("planet turned Gaia on 1-10", 0, PlanetTurnedGaiaEvents(g.Game, Transdim));
			g.Play(Race.Terrans, new PassTurnAction());
			g.Play(Race.Taklons, Pass(FreeBooster(g)));

			var before = g.Player(Race.Terrans).State.Resources.Clone();
			g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = "4-15" });
			var after = g.Player(Race.Terrans).State.Resources;
			g.Expect("Terrans' ore spent by the mine", 1, before.Ores - after.Ores);
			g.Expect("Terrans' credits spent by the mine", 2, before.Credits - after.Credits);
			g.Expect("the stored game names no ship effect", false, GameDocumentSerializer.ToJson(g.Game).Contains("PendingShipEffect"));
		}

		/// <summary>The active player accepts the power offers that wait for them, one after the other.</summary>
		private static void AnswerOffers(RuleGame g)
		{
			while (g.Game.ActivePlayer?.Actions.PendingDecision is ChargePowerDecision)
			{
				g.Play(g.ActiveRace, new ChargePowerAction { Accepted = true });
			}
		}

		private const string Transdim = "1-10";
		/// <summary>A Transdim planet 2 spaces from the Terrans' planets.</summary>
		private const string FarTransdim = "2-17";
		/// <summary>A printed Gaia planet 2 spaces from the Terrans' 3-16.</summary>
		private const string GaiaPlanet = "3-6";
		private const string Asteroids = "I2-0";
		private const string FarAsteroids = "12b-1";

		private static RuleGame Start() => RuleGame.StartLostFleet(Race.Terrans, Race.Xenos).SkipSetupWithDefaults();

		private static RuleGame Solo() => RuleGame.StartLostFleetSolo(Race.Terrans, Race.Itars).SkipSetupWithDefaults();

		/// <summary>The Terrans with a shuttle on the Twilight, 1 knowledge and no Q.I.C.</summary>
		private static RuleGame OnTheTwilight()
		{
			var g = Start().Edit(Race.Terrans, state =>
			{
				state.Resources.Knowledge = 1;
				state.Resources.Qic = 0;
			});
			return WithShuttle(g, Race.Terrans, Spaceship.Twilight);
		}

		/// <summary>The solo Terrans with a shuttle on the Rebellion, 3 power in area III, 1 ore and no credits.</summary>
		private static RuleGame OnTheRebellion()
		{
			var g = Solo().Edit(Race.Terrans, state =>
			{
				SetPower(state, 0, 0, 3);
				state.Resources.Ores = 1;
				state.Resources.Credits = 0;
			});
			return WithShuttle(g, Race.Terrans, Spaceship.Rebellion);
		}

		/// <summary>The Terrans with a shuttle on the T F Mars, a mine on 4-0 and no Q.I.C.</summary>
		private static RuleGame OnTheTFMars()
		{
			var g = Start()
				.PlaceBuilding(Race.Terrans, "4-0", BuildingType.Mine)
				.Edit(Race.Terrans, state => state.Resources.Qic = 0);
			return WithShuttle(g, Race.Terrans, Spaceship.TFMars);
		}

		/// <summary>
		/// The race with a shuttle on the T F Mars, a mine on 1-7 (next to the Transdim planet 1-10), an available Gaiaformer, 2
		/// power in area III, nothing else in its power areas, and no Q.I.C.
		/// </summary>
		private static RuleGame OnTheTFMarsForAGaiaProject(RuleGame g, Race race = Race.Terrans)
		{
			g.PlaceBuilding(race, "1-7", BuildingType.Mine).Edit(race, state =>
			{
				SetPower(state, 0, 0, 2);
				state.Resources.Qic = 0;
				if (!state.Gaiaformers.Any(gf => gf.Unlocked))
				{
					var first = state.Gaiaformers.OrderBy(gf => gf.Id).First();
					first.Unlocked = true;
					first.Available = true;
				}
			});
			return WithShuttle(g, race, Spaceship.TFMars);
		}

		/// <summary>The Taklons, against the Xenos, ready for the T F Mars' Gaia project, with these power areas.</summary>
		private static RuleGame TaklonsOnTheTFMars(int bowl1, int bowl2, int bowl3, PowerPools.BrainstoneLocation brainstone)
		{
			var g = OnTheTFMarsForAGaiaProject(RuleGame.StartLostFleet(Race.Taklons, Race.Xenos).SkipSetupWithDefaults(), Race.Taklons);
			return g.Edit(Race.Taklons, state =>
			{
				SetPower(state, bowl1, bowl2, bowl3);
				state.Resources.Power.Brainstone = brainstone;
			});
		}

		/// <summary>The race with a shuttle on the Eclipse, 6 credits and no ore.</summary>
		private static RuleGame OnTheEclipse(RuleGame g, Race race = Race.Terrans)
		{
			g.Edit(race, state =>
			{
				state.Resources.Credits = 6;
				state.Resources.Ores = 0;
			});
			return WithShuttle(g, race, Spaceship.Eclipse);
		}

		/// <summary>No Gaiaformer unlocked, as before level 1 of the Gaia Project area (RB p.22).</summary>
		private static void LockTheGaiaformers(PlayerState state)
		{
			foreach (var gaiaformer in state.Gaiaformers)
			{
				gaiaformer.Unlocked = false;
				gaiaformer.Available = false;
			}
		}

		/// <summary>The PlanetTurnedGaia events of the hex in the whole log, the Gaia phase's included.</summary>
		private static int PlanetTurnedGaiaEvents(GaiaProjectGame game, string hexId)
		{
			return game.GameLogs
				.SelectMany(log => (log.Events ?? new List<MoveEvent>()).Concat((log.SubLogs ?? new List<GameLog>()).SelectMany(sub => sub.Events ?? new List<MoveEvent>())))
				.Count(e => e.Kind == MoveEventKind.PlanetTurnedGaia && e.HexId == hexId);
		}

		/// <summary>The solo Lantids whose only structure is a mine on the Automa's planet 4-8.</summary>
		private static RuleGame LantidsBesideTheAutoma()
		{
			var g = RuleGame.StartLostFleetSolo(Race.Lantids, Race.Itars).SkipSetupWithDefaults();
			return g.EditGame(game =>
			{
				var lantids = game.Players.Single(p => p.RaceId == Race.Lantids);
				foreach (var hex in game.BoardState.Map.Hexes)
				{
					hex.Buildings.RemoveAll(b => b.PlayerId == lantids.Id);
				}
				var target = game.BoardState.Map.Hexes.Single(h => h.Id == "4-8");
				target.Buildings.Add(Building.Factory.Create(BuildingType.Mine, lantids, target.Id, target.PlanetType));
				lantids.State.Buildings.Mines = 1;
			});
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

		/// <summary>The used spaces of every ship, and each player's points, resources, power areas, structures and mark.</summary>
		private static string Summary(GaiaProjectGame game)
		{
			var ships = game.BoardState.LostFleet.Ships.Select(s => $"{s.Id} [{string.Join(", ", s.UsedActions)}]");
			var players = game.Players.Select(p =>
			{
				var r = p.State.Resources;
				var b = p.State.Buildings;
				var structures = string.Join(" ", game.BoardState.Map.Hexes
					.SelectMany(h => h.Buildings.Where(x => x.PlayerId == p.Id).Select(x => $"{h.Id}:{x.Type}"))
					.OrderBy(s => s));
				return $"{p.Id} {p.State.Points} VP, {r.Credits}c {r.Ores}o {r.Knowledge}k {r.Qic}q, power {r.Power.Bowl1}/{r.Power.Bowl2}/{r.Power.Bowl3}, "
					+ $"{b.Mines}m {b.TradingStations}ts {b.ResearchLabs}rl, {structures}, mark {p.State.PendingShipEffect?.ToString() ?? "none"}, "
					+ $"must {string.Join("/", p.Actions.PossibleActions)}";
			});
			return string.Join("; ", ships.Concat(players));
		}
	}
}
