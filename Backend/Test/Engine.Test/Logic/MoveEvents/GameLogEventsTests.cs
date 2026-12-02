using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Entities.Effects.Gains;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using Xunit;

namespace Engine.Test.Logic.MoveEvents
{
	public class GameLogEventsTests
	{
		private const string Ambas = "Ambas";
		private const string Terrans = "Terrans";

		private static GaiaProjectGame NewGame() => new GaiaProjectGame
		{
			Players = new List<PlayerInGame>
			{
				new PlayerInGame { Id = Ambas, Username = Ambas, RaceId = Race.Ambas },
				new PlayerInGame { Id = Terrans, Username = Terrans, RaceId = Race.Terrans },
			},
		};

		private static ColonizePlanetAction Move(int id) => new ColonizePlanetAction { Id = id, PlayerId = Ambas, TargetHexId = "1-1" };

		private static ChargePowerAction Charge(int id, int spawnedFrom) => new ChargePowerAction
		{
			Id = id,
			PlayerId = Terrans,
			SpawnedFromActionId = spawnedFrom,
			Accepted = true,
		};

		private static MoveEvent AnEvent() => new MoveEvent { Kind = MoveEventKind.PowerCharged, PlayerId = Terrans, Amount = 2 };

		[Fact]
		public void AnEventOfAMoveGoesOnItsTopLevelLog()
		{
			var game = NewGame();
			game.LogAction(Move(1));
			var evt = AnEvent();

			game.RecordEvent(1, evt);

			Assert.Equal(new[] { evt }, game.GameLogs.Single(l => l.ActionId == 1).Events);
		}

		[Fact]
		public void AnEventOfADecisionGoesOnItsSubLog()
		{
			var game = NewGame();
			game.LogAction(Move(1));
			game.LogAction(Charge(2, 1));
			var evt = AnEvent();

			game.RecordEvent(2, evt);

			var move = game.GameLogs.Single(l => l.ActionId == 1);
			Assert.Equal(new[] { evt }, move.SubLogs.Single(l => l.ActionId == 2).Events);
			Assert.Null(move.Events);
		}

		[Fact]
		public void AnEventWithoutAnActionGoesOnTheLastImportantSystemLog()
		{
			var game = NewGame();
			game.LogSystemMessage("Income Phase", true);
			game.LogSystemMessage("x");
			var evt = AnEvent();

			game.RecordEvent(null, evt);

			Assert.Equal(new[] { evt }, game.GameLogs.Single(l => l.Message == "Income Phase").Events);
			Assert.Null(game.GameLogs.Single(l => l.Message == "x").Events);
		}

		[Fact]
		public void AnEventOfAnUnloggedActionGoesOnTheLastMove()
		{
			var game = NewGame();
			game.LogAction(Move(1));
			var evt = AnEvent();

			game.RecordEvent(7, evt);

			Assert.Equal(new[] { evt }, game.GameLogs.Single(l => l.ActionId == 1).Events);
		}

		[Fact]
		public void AnEventWithNoLogIsDropped()
		{
			var game = NewGame();

			game.RecordEvent(1, AnEvent());

			Assert.Empty(game.GameLogs);
		}

		[Fact]
		public void ADecisionsGainIsFiledUnderTheMoveThatSpawnedIt()
		{
			var game = NewGame();
			game.LogAction(Move(1));
			game.LogAction(Charge(2, 1));

			game.LogEffect(new PowerGain(2) { PlayerId = Terrans, ActionId = 2 }, "gains 2 power");

			var move = Assert.Single(game.GameLogs);
			Assert.Equal("gains 2 power", move.SubLogs.Last().Message);
		}

		[Fact]
		public void ADecisionsLogIsMarkedAsADecision()
		{
			var game = NewGame();

			game.LogAction(new ChargePowerAction { Id = 2, PlayerId = Terrans, Accepted = true });
			game.LogAction(new PassAction { Id = 3, PlayerId = Ambas, SelectedRoundBooster = RoundBoosterType.BoostRangeGainPower });

			Assert.True(game.GameLogs.Single(l => l.ActionId == 2).IsDecision);
			Assert.False(game.GameLogs.Single(l => l.ActionId == 3).IsDecision);
		}

		[Fact]
		public void LatestActionIdIncludesSubLogs()
		{
			var game = NewGame();
			Assert.Null(game.LatestActionId);

			game.LogAction(Move(1));
			game.LogAction(Charge(2, 1));

			Assert.Equal(2, game.LatestActionId);
		}
	}
}
