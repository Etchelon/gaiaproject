using System;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Board;
using GaiaProject.Engine.Model.Decisions;
using GaiaProject.Engine.Model.Players;
using Rules.Test.Scenario;
using Rules.Test.Technology;
using Xunit;
using static Rules.Test.Scenario.RuleSteps;

namespace Rules.Test.LostFleet
{
	/// <summary>
	/// Taking the advanced tech tile of the scoring board extension (LF p.5, p.10). The games are 2-player Lost Fleet games on
	/// the board of Boards.LostFleet in round 1, the Terrans first: their starting mines stand on 1-7 and 3-16, the Xenos' on
	/// 1-8, 2-10 and 3-18 (next to 3-16, and 1-8 next to 1-7). The extension shows its side of 25 VP and holds
	/// Boards.LostFleetExtensionTile, 2 VP per mine (RB p.24); every research level of the Terrans is below 4. A test gets
	/// ready with ReadyForATile: the race owns the standard tile TechSteps.Covered and a federation token green side up, then
	/// upgrades a trading station to a research lab in its own turn and stands before the choice of its tech tile with the
	/// VP the test names.
	/// </summary>
	public class ExtensionTileTests
	{
		private const AdvancedTechnologyTileType ExtensionTile = Boards.LostFleetExtensionTile;

		[Fact]
		[Trait("Rule", "LF-BOARD-05")]
		public void With25VpTheExtensionsTileIsTakenWithoutAnyResearchLevel()
		{
			// LF p.10: the extension's tile asks for at least 25 VP in place of level 4 or 5 of an area. The Terrans stand below
			// level 4 everywhere; after the upgrade on 3-16 they own 1 mine (on 1-7), so the tile's own effect gives 2 VP
			var g = ReadyForATile(Start(), Race.Terrans, "3-16", 25);

			g.Play(Race.Terrans, TechSteps.Advanced(ExtensionTile));

			var state = g.Player(Race.Terrans).State;
			g.Expect("Terrans advanced tiles", ExtensionTile.ToString(), string.Join(",", state.AdvancedTechnologyTiles.Select(t => t.Id)));
			g.Expect("the tile's covered tile", TechSteps.Covered, state.AdvancedTechnologyTiles.Single().CoveredTile);
			g.Expect("the extension's tile is available", false, g.Game.BoardState.LostFleet.Extension.IsAdvancedTileAvailable);
			// The 25 VP are a threshold, not a cost (the author's call 1): nothing is spent
			g.Expect("Terrans VP", 25 + 2, state.Points);
		}

		[Fact]
		[Trait("Rule", "LF-BOARD-05")]
		public void With24VpItIsRefused()
		{
			// LF p.10: at least 25 VP. With 24 the choice is refused and the tile stays; a standard tile is still the Terrans'
			var g = ReadyForATile(Start(), Race.Terrans, "3-16", 24);

			var refusal = g.Refuses(Race.Terrans, TechSteps.Advanced(ExtensionTile), "at least 25 VP");
			g.Expect("refused without an exception", true, refusal.Clean);
			g.Expect("the refusal", "You need at least 25 VP to take the advanced tile of the scoring board extension: you have 24.", refusal.Message);
			g.Expect("the extension's tile is available", true, g.Game.BoardState.LostFleet.Extension.IsAdvancedTileAvailable);

			var tile = ChooseTileBelow(g, Race.Terrans, ResearchTrackType.Terraformation);
			g.Expect("Terrans' new standard tile", true, g.Player(Race.Terrans).State.StandardTechnologyTiles.Any(t => t.Id == tile));
		}

		[Fact]
		[Trait("Rule", "LF-BOARD-06")]
		public void OnTheShuttlesSideThreeExploredSpaceshipsAreNeeded()
		{
			// LF p.10: on the side of 3 Exploration Shuttles, 3 different spaceships explored instead. No 2-player game is created
			// with that side: the side and the shuttles are an arranged state
			var g = WithShuttle(WithShuttle(OnTheShuttlesSide(Start()), Race.Terrans, Spaceship.Twilight), Race.Terrans, Spaceship.Eclipse);
			ReadyForATile(g, Race.Terrans, "3-16", 40);

			var refusal = g.Refuses(Race.Terrans, TechSteps.Advanced(ExtensionTile), "3 different spaceships");
			g.Expect("refused without an exception", true, refusal.Clean);
			g.Expect("the refusal", "You need an Exploration Shuttle on 3 different spaceships to take the advanced tile of the scoring board extension: you have 2.", refusal.Message);

			WithShuttle(g, Race.Terrans, Spaceship.TFMars);
			g.Play(Race.Terrans, TechSteps.Advanced(ExtensionTile));
			g.Expect("Terrans advanced tiles", ExtensionTile.ToString(), string.Join(",", g.Player(Race.Terrans).State.AdvancedTechnologyTiles.Select(t => t.Id)));

			// The VP play no part on that side
			var few = OnTheShuttlesSide(Start());
			foreach (var ship in new[] { Spaceship.Twilight, Spaceship.TFMars, Spaceship.Eclipse })
			{
				WithShuttle(few, Race.Terrans, ship);
			}
			ReadyForATile(few, Race.Terrans, "3-16", 10);
			few.Play(Race.Terrans, TechSteps.Advanced(ExtensionTile));
			few.Expect("Terrans advanced tiles with 10 VP", ExtensionTile.ToString(), string.Join(",", few.Player(Race.Terrans).State.AdvancedTechnologyTiles.Select(t => t.Id)));
		}

		[Fact]
		[Trait("Rule", "LF-BOARD-07")]
		public void ItFlipsAFederationTokenAndCoversAStandardTile()
		{
			// LF p.10: the second and third conditions remain: a federation token flipped, a standard tile covered; RB p.13: then a
			// research step in an area of the player's choice, for no knowledge
			var g = ReadyForATile(Start(), Race.Terrans, "3-16", 25);
			g.Play(Race.Terrans, TechSteps.Advanced(ExtensionTile));

			var state = g.Player(Race.Terrans).State;
			g.Expect("Terrans token gray side up", true, state.FederationTokens.Single().UsedForTechOrAdvancedTile);
			g.Expect("standard tile covered", true, state.StandardTechnologyTiles.Single(t => t.Id == TechSteps.Covered).CoveredByAdvancedTile);
			var decision = g.Player(Race.Terrans).Actions.PendingDecision as FreeTechnologyStepDecision;
			g.Expect("Terrans decision is the free research step", true, decision != null);
			g.Expect("areas the step is restricted to", null, decision!.ResearchableTechnologies);

			var knowledge = state.Resources.Knowledge;
			var level = ResearchLevel(g, Race.Terrans, ResearchTrackType.Navigation);
			g.Play(Race.Terrans, new ResearchTechnologyAction { TrackId = ResearchTrackType.Navigation });
			g.Expect("Terrans level in Navigation", level + 1, ResearchLevel(g, Race.Terrans, ResearchTrackType.Navigation));
			g.Expect("Terrans knowledge spent", 0, knowledge - g.Player(Race.Terrans).State.Resources.Knowledge);

			// With the only token gray side up: refused as the base game refuses it (TILE-ADV-03), by the throw of the cost
			var gray = ReadyForATile(Start(), Race.Terrans, "3-16", 25)
				.Edit(Race.Terrans, s => s.FederationTokens.Single().UsedForTechOrAdvancedTile = true);
			gray.Refuses(Race.Terrans, TechSteps.Advanced(ExtensionTile), "no matching element");

			// With no standard tile to cover (TILE-ADV-04)
			var bare = ReadyForATile(Start(), Race.Terrans, "3-16", 25)
				.Edit(Race.Terrans, s => s.StandardTechnologyTiles.Clear());
			var refusal = bare.Refuses(Race.Terrans, TechSteps.Advanced(ExtensionTile), "do not have tile");
			bare.Expect("refused without an exception", true, refusal.Clean);
		}

		[Fact]
		[Trait("Rule", "LF-BOARD-08")]
		public void OnceTakenItIsGone()
		{
			// RB p.13: advanced tiles are not refilled. The Terrans take the extension's tile; the Xenos, meeting its conditions
			// in their turn, are refused it
			var g = ReadyForATile(Start(), Race.Terrans, "3-16", 25);
			g.Play(Race.Terrans, TechSteps.Advanced(ExtensionTile));
			g.Play(Race.Terrans, new ResearchTechnologyAction { TrackId = ResearchTrackType.Navigation });
			g.Play(Race.Terrans, new PassTurnAction());

			ReadyForATile(g, Race.Xenos, "1-8", 25);

			var refusal = g.Refuses(Race.Xenos, TechSteps.Advanced(ExtensionTile), "not available");
			g.Expect("refused without an exception", true, refusal.Clean);
		}

		[Fact]
		[Trait("Rule", "LF-BOARD-09")]
		public void TheSixTilesOfTheResearchBoardStillNeedTheirLevel()
		{
			// LF p.10: only the extension's tile replaces the research level; the six of the research board still need level 4
			// or 5 of their area, whatever the VP
			var g = ReadyForATile(Start(), Race.Terrans, "3-16", 25);
			var aboveTerraforming = AboveTerraforming(g);

			var refusal = g.Refuses(Race.Terrans, TechSteps.Advanced(aboveTerraforming), "level");
			g.Expect("refused without an exception", true, refusal.Clean);

			// Each game draws its own six around the extension's tile: the tile is read from this game's board
			var atLevel = ReadyForATile(Start(), Race.Terrans, "3-16", 0)
				.Edit(Race.Terrans, s => s.ResearchAdvancements.Single(a => a.Track == ResearchTrackType.Terraformation).Steps = 4);
			var itsTile = AboveTerraforming(atLevel);
			atLevel.Play(Race.Terrans, TechSteps.Advanced(itsTile));
			atLevel.Expect("Terrans advanced tiles", itsTile.ToString(), string.Join(",", atLevel.Player(Race.Terrans).State.AdvancedTechnologyTiles.Select(t => t.Id)));
			atLevel.Expect("the extension's tile is available", true, atLevel.Game.BoardState.LostFleet.Extension.IsAdvancedTileAvailable);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void ATileThatLiesNowhereIsRefused()
		{
			// A game stored before the extension was laid has none: its tile is offered nowhere
			var stored = ReadyForATile(Start(), Race.Terrans, "3-16", 25)
				.EditGame(game => game.BoardState.LostFleet.Extension = null);
			ExpectNotAvailable(stored, TechSteps.Advanced(ExtensionTile));

			// A number that is no tile
			var unknown = ReadyForATile(Start(), Race.Terrans, "3-16", 25);
			ExpectNotAvailable(unknown, TechSteps.Advanced((AdvancedTechnologyTileType)99));

			// A base game: a tile above none of its areas
			var baseGame = TechSteps.Start()
				.GiveTechnologyTile(Race.Terrans, (int)TechSteps.Covered, advanced: false)
				.Edit(Race.Terrans, s =>
				{
					s.FederationTokens.Add(FederationToken.FromBonus(FederationTokenType.Credits));
					s.Resources.Qic = 4;
					s.Points = 25;
				});
			baseGame.Play(Race.Terrans, new QicAction { ActionId = QicActionType.GainTechnologyTile });
			var onTheBoard = baseGame.Game.BoardState.ResearchBoard.Tracks.Select(t => t.AdvancedTileType).ToList();
			var elsewhere = Enum.GetValues<AdvancedTechnologyTileType>().First(t => !onTheBoard.Contains(t));
			ExpectNotAvailable(baseGame, TechSteps.Advanced(elsewhere));
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void ATileOfferedByAResearchAreaIsNeverTheExtensions()
		{
			// The same tile above Terraforming too (an arranged board): while that area offers it, it is the area's, with the
			// area's level; once the area's is taken, the one on the extension is offered with the extension's condition
			var g = ReadyForATile(Start(), Race.Terrans, "3-16", 25);
			g.Expect("the tile's area", ResearchTrackType.Terraformation, TechSteps.PutOnBoard(g, ExtensionTile));

			var refusal = g.Refuses(Race.Terrans, TechSteps.Advanced(ExtensionTile), "level");
			g.Expect("refused without an exception", true, refusal.Clean);
			g.Expect("the extension holding the tile", null, LostFleetRules.ExtensionHolding(g.Game, ExtensionTile));

			g.EditGame(game => game.BoardState.ResearchBoard.Tracks.Single(t => t.Id == ResearchTrackType.Terraformation).IsAdvancedTileAvailable = false);
			g.Expect("the extension holds the tile", true, LostFleetRules.ExtensionHolding(g.Game, ExtensionTile) != null);
			g.Play(Race.Terrans, TechSteps.Advanced(ExtensionTile));
			g.Expect("Terrans advanced tiles", ExtensionTile.ToString(), string.Join(",", g.Player(Race.Terrans).State.AdvancedTechnologyTiles.Select(t => t.Id)));
			g.Expect("the extension's tile is available", false, g.Game.BoardState.LostFleet.Extension.IsAdvancedTileAvailable);
		}

		private static RuleGame Start() => RuleGame.StartLostFleet(Race.Terrans, Race.Xenos).SkipSetupWithDefaults();

		/// <summary>
		/// The race gets the standard tile TechSteps.Covered and a federation token green side up, then, in its own turn,
		/// upgrades the trading station put on hexId (one of its starting mines) to a research lab with 3 ore and 5 credits
		/// given; the other player's power offer is answered. With the tile choice pending its VP are set to points. The
		/// tiles, the token, the trading station and the VP are shortcuts; the upgrade is played.
		/// </summary>
		private static RuleGame ReadyForATile(RuleGame g, Race race, string hexId, int points)
		{
			g.GiveTechnologyTile(race, (int)TechSteps.Covered, advanced: false)
				.Edit(race, state => state.FederationTokens.Add(FederationToken.FromBonus(FederationTokenType.Credits)))
				.PlaceBuilding(race, hexId, BuildingType.TradingStation)
				.Edit(race, state =>
				{
					state.Resources.Ores += 3;
					state.Resources.Credits += 5;
				});
			g.Play(race, UpgradeTo(hexId, BuildingType.ResearchLab));
			AnswerOffers(g);
			g.Expect($"{race} decision after the upgrade", PendingDecisionType.ChooseTechnologyTile, g.Player(race).Actions.PendingDecision?.Type);
			return g.Edit(race, state => state.Points = points);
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

		private static RuleGame OnTheShuttlesSide(RuleGame g) =>
			g.EditGame(game => game.BoardState.LostFleet.Extension.Side = ExtensionSide.Shuttles);

		private static AdvancedTechnologyTileType AboveTerraforming(RuleGame g) =>
			g.Game.BoardState.ResearchBoard.Tracks.Single(t => t.Id == ResearchTrackType.Terraformation).AdvancedTileType;

		/// <summary>The active race's choice is refused cleanly as a tile that is not available.</summary>
		private static void ExpectNotAvailable(RuleGame g, ChooseTechnologyTileAction choice)
		{
			var refusal = g.Refuses(g.ActiveRace, choice, "not available");
			g.Expect("refused without an exception", true, refusal.Clean);
		}
	}
}
