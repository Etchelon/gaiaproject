using System;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Catalog;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Board;
using Rules.Test.Scenario;
using Xunit;
using static Rules.Test.Scenario.RuleSteps;

namespace Rules.Test.LostFleet
{
	/// <summary>
	/// The Q.I.C. actions of the research board in a Lost Fleet game (LF p.10): covered, so a new game has none. The 2-player
	/// games are the Terrans against the Xenos, in round 1 once the setup is skipped.
	/// </summary>
	public class CoveredQicActionsTests
	{
		[Fact]
		[Trait("Rule", "LF-SHIP-30")]
		public void ALostFleetGameHasNoQicActionOnItsResearchBoard()
		{
			// LF p.10: the Q.I.C. actions are covered; the power actions stay
			var twoPlayers = RuleGame.StartLostFleet(Race.Terrans, Race.Xenos);
			var solo = RuleGame.StartLostFleetSolo(Race.Terrans, Race.Itars);
			foreach (var g in new[] { twoPlayers, solo })
			{
				var board = g.Game.BoardState.ResearchBoard;
				g.Expect("Q.I.C. actions of a Lost Fleet board", 0, board.QicActions.Length);
				g.Expect("power actions of a Lost Fleet board", 7, board.PowerActions.Length);
			}

			var baseGame = RuleGame.Start(Race.Terrans, Race.Xenos);
			baseGame.Expect("Q.I.C. actions of a base board", 3, baseGame.Game.BoardState.ResearchBoard.QicActions.Length);
			Assert.Empty(GameCatalog.InPlay<QicActionType>(Expansion.LostFleet));
			Assert.Equal(3, GameCatalog.InPlay<QicActionType>(Expansion.None).Count);
		}

		[Theory]
		[Trait("Rule", "LF-SHIP-30")]
		[InlineData(QicActionType.GainTechnologyTile)]
		[InlineData(QicActionType.RescoreFederationBonus)]
		[InlineData(QicActionType.GainPointsPerPlanetTypes)]
		public void APostedQicActionIsRefusedInALostFleetGame(QicActionType action)
		{
			// LF p.10: covered, thus cannot be used; the refusal is a message, not an exception
			var g = RuleGame.StartLostFleet(Race.Terrans, Race.Xenos).SkipSetupWithDefaults()
				.Edit(Race.Terrans, state => state.Resources.Qic = 4);
			var points = g.Player(Race.Terrans).State.Points;

			var refusal = g.Refuses(Race.Terrans, new QicAction { ActionId = action }, "no such Q.I.C. action");

			g.Expect("refused without an exception", true, refusal.Clean);
			g.Expect("Terrans' Q.I.C.", 4, g.Player(Race.Terrans).State.Resources.Qic);
			g.Expect("Terrans' VP", points, g.Player(Race.Terrans).State.Points);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void AnUnknownQicActionIsRefusedInABaseGame()
		{
			// Before this, the lookup of the space threw for an id the board does not have
			var g = RuleGame.Start(Race.Terrans, Race.Xenos).SkipSetupWithDefaults();

			var refusal = g.Refuses(Race.Terrans, new QicAction { ActionId = (QicActionType)99 }, "no such Q.I.C. action");

			g.Expect("refused without an exception", true, refusal.Clean);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void ABoardThatStillListsItsQicActionsKeepsThem()
		{
			// Author's call 4: a game created before this part has the three spaces on its stored board and plays on with them
			var g = RuleGame.StartLostFleet(Race.Terrans, Race.Xenos).SkipSetupWithDefaults()
				.EditGame(game => game.BoardState.ResearchBoard.QicActions = Enum.GetValues<QicActionType>()
					.Select(type => new QicActionSpace { Type = type, IsAvailable = true }).ToArray())
				.Edit(Race.Terrans, state => state.Resources.Qic = 2);
			var terrans = g.Player(Race.Terrans).State;
			var points = terrans.Points;
			var types = terrans.KnownPlanetTypes.Count;

			g.Play(Race.Terrans, new QicAction { ActionId = QicActionType.GainPointsPerPlanetTypes });

			g.Expect("Terrans' VP gained", 3 + types, g.Player(Race.Terrans).State.Points - points);
			g.Play(Race.Terrans, new PassTurnAction());
			g.Edit(Race.Xenos, state => state.Resources.Qic = 2);
			g.Refuses(Race.Xenos, new QicAction { ActionId = QicActionType.GainPointsPerPlanetTypes }, "not available");
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void ARoundEndsOnABoardWithoutQicActions()
		{
			var g = RuleGame.StartLostFleet(Race.Terrans, Race.Xenos).SkipSetupWithDefaults();
			var action = PowerActionType.Gain7Credits;
			g.Edit(Race.Terrans, state => SetPower(state, 0, 0, 4));
			g.Play(Race.Terrans, new PowerAction { ActionId = action });
			g.Expect("space taken", false, g.Game.BoardState.ResearchBoard.PowerActions.Single(a => a.Type == action).IsAvailable);

			g.SkipToRound(2);

			g.Expect("space free again", true, g.Game.BoardState.ResearchBoard.PowerActions.Single(a => a.Type == action).IsAvailable);
		}
	}
}
