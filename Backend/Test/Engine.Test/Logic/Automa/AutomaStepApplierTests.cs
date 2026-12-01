using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Automa;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using Xunit;

namespace Engine.Test.Logic.Automa
{
	public class AutomaStepApplierTests
	{
		private readonly GaiaProjectGame _game;

		private PlayerInGame Automa => _game.GetPlayer(PlayerInGame.AutomaId);

		// A Geodens Automa (home Volcanic) with a mine at (12, 7), against Terrans.
		public AutomaStepApplierTests()
		{
			_game = SoloGames.Rounds(Race.Geodens, Race.Terrans);
			SoloGames.Planet(_game, 12, 7, PlanetType.Volcanic);
			SoloGames.Build(_game, PlayerInGame.AutomaId, 12, 7, BuildingType.Mine);
		}

		private string Hex(int row, int column) => SoloGames.At(_game, row, column).Id;

		[Fact]
		public void AMineOnTransdimBecomesGaia()
		{
			SoloGames.Planet(_game, 10, 9, PlanetType.Transdim);

			AutomaStepApplier.Apply(_game, new BuildMineStep(Hex(10, 9)), actionId: 1);

			var hex = SoloGames.At(_game, 10, 9);
			Assert.True(hex.WasGaiaformed);
			Assert.Equal(BuildingType.Mine, hex.Buildings.Single(b => b.PlayerId == PlayerInGame.AutomaId).Type);
			Assert.Equal((2, 1, 1), (Automa.State.Buildings.Mines, Automa.State.GaiaPlanets, Automa.State.Buildings.Satellites));
			Assert.Contains(PlanetType.Gaia, Automa.State.KnownPlanetTypes);
			Assert.Contains(hex.SectorId, Automa.State.ColonizedSectors);
		}

		[Fact]
		public void AMineNextToTheAutomaNeedsNoSatellite()
		{
			SoloGames.Planet(_game, 10, 7, PlanetType.Desert);

			AutomaStepApplier.Apply(_game, new BuildMineStep(Hex(10, 7)), actionId: 1);

			Assert.Equal((2, 0, 0), (Automa.State.Buildings.Mines, Automa.State.GaiaPlanets, Automa.State.Buildings.Satellites));
			Assert.Contains(PlanetType.Desert, Automa.State.KnownPlanetTypes);
		}

		[Fact]
		public void AFiraksDowngradeSwapsALabForAStation()
		{
			SoloGames.Build(_game, PlayerInGame.AutomaId, 10, 7, BuildingType.ResearchLab);

			AutomaStepApplier.Apply(_game, new UpgradeStep(Hex(10, 7), BuildingType.ResearchLab, BuildingType.TradingStation), actionId: 1);

			Assert.Equal((0, 1, 1), (Automa.State.Buildings.ResearchLabs, Automa.State.Buildings.TradingStations, Automa.State.Buildings.Mines));
			Assert.Equal(BuildingType.TradingStation, SoloGames.At(_game, 10, 7).Buildings.Single().Type);
		}

		[Fact]
		public void APowerSpaceBecomesUnavailable()
		{
			AutomaStepApplier.Apply(_game, new PowerQicStep(PowerActionType.Gain3Knowledge, null), actionId: 1);

			var board = _game.BoardState.ResearchBoard;
			Assert.False(board.PowerActions.Single(a => a.Type == PowerActionType.Gain3Knowledge).IsAvailable);
			Assert.All(board.PowerActions.Where(a => a.Type != PowerActionType.Gain3Knowledge), a => Assert.True(a.IsAvailable));
			Assert.All(board.QicActions, a => Assert.True(a.IsAvailable));

			AutomaStepApplier.Apply(_game, new PowerQicStep(null, QicActionType.GainTechnologyTile), actionId: 1);
			Assert.False(board.QicActions.Single(a => a.Type == QicActionType.GainTechnologyTile).IsAvailable);
			Assert.All(board.QicActions.Where(a => a.Type != QicActionType.GainTechnologyTile), a => Assert.True(a.IsAvailable));
		}

		[Fact]
		public void ResearchTakesTheTileOrAdvances()
		{
			var navigation = Automa.State.ResearchAdvancements.Single(a => a.Track == ResearchTrackType.Navigation);
			var economy = Automa.State.ResearchAdvancements.Single(a => a.Track == ResearchTrackType.Economy);
			navigation.Steps = 4;
			var track = _game.BoardState.ResearchBoard.Tracks.Single(t => t.Id == ResearchTrackType.Navigation);

			AutomaStepApplier.Apply(_game, new ResearchStep(ResearchTrackType.Navigation, true), actionId: 1);
			Assert.False(track.IsAdvancedTileAvailable);
			Assert.Equal(4, navigation.Steps);

			AutomaStepApplier.Apply(_game, new ResearchStep(ResearchTrackType.Economy, false), actionId: 1);
			Assert.Equal(1, economy.Steps);
		}

		[Fact]
		public void TheWalletStaysEmpty()
		{
			SoloGames.Planet(_game, 10, 9, PlanetType.Transdim);
			SoloGames.Planet(_game, 10, 7, PlanetType.Desert);
			SoloGames.Build(_game, PlayerInGame.AutomaId, 14, 7, BuildingType.ResearchLab);
			Automa.State.ResearchAdvancements.Single(a => a.Track == ResearchTrackType.Navigation).Steps = 4;

			AutomaStepApplier.Apply(_game, new BuildMineStep(Hex(10, 9)), actionId: 1);
			AutomaStepApplier.Apply(_game, new BuildMineStep(Hex(10, 7)), actionId: 1);
			AutomaStepApplier.Apply(_game, new UpgradeStep(Hex(14, 7), BuildingType.ResearchLab, BuildingType.TradingStation), actionId: 1);
			AutomaStepApplier.Apply(_game, new UpgradeStep(Hex(12, 7), BuildingType.Mine, BuildingType.TradingStation), actionId: 1);
			AutomaStepApplier.Apply(_game, new PowerQicStep(PowerActionType.Gain3Knowledge, null), actionId: 1);
			AutomaStepApplier.Apply(_game, new PowerQicStep(null, QicActionType.GainTechnologyTile), actionId: 1);
			AutomaStepApplier.Apply(_game, new ResearchStep(ResearchTrackType.Navigation, true), actionId: 1);
			AutomaStepApplier.Apply(_game, new ResearchStep(ResearchTrackType.Economy, false), actionId: 1);

			var state = Automa.State;
			var wallet = state.Resources;
			Assert.Equal((0, 0, 0, 0), (wallet.Credits, wallet.Ores, wallet.Knowledge, wallet.Qic));
			Assert.Equal((0, 0, 0), (wallet.Power.Bowl1, wallet.Power.Bowl2, wallet.Power.Bowl3));
			Assert.Empty(state.StandardTechnologyTiles);
			Assert.Empty(state.AdvancedTechnologyTiles);
			Assert.Empty(state.FederationTokens);
		}

		[Fact]
		public void AMineStepRecordsTheBuilding()
		{
			SoloGames.Planet(_game, 10, 7, PlanetType.Desert);
			LogTurn();

			AutomaStepApplier.Apply(_game, new BuildMineStep(Hex(10, 7)), 1);

			var evt = Assert.Single(EventsOfTheTurn());
			Assert.Equal((MoveEventKind.BuildingPlaced, Hex(10, 7), BuildingType.Mine, PlayerInGame.AutomaId), (evt.Kind, evt.HexId, evt.Building, evt.PlayerId));
		}

		[Fact]
		public void AnUpgradeStepRecordsFromAndTo()
		{
			SoloGames.Build(_game, PlayerInGame.AutomaId, 10, 7, BuildingType.ResearchLab);
			LogTurn();

			AutomaStepApplier.Apply(_game, new UpgradeStep(Hex(10, 7), BuildingType.ResearchLab, BuildingType.TradingStation), 1);

			var evt = Assert.Single(EventsOfTheTurn());
			Assert.Equal((MoveEventKind.BuildingUpgraded, Hex(10, 7), BuildingType.ResearchLab, BuildingType.TradingStation, PlayerInGame.AutomaId),
				(evt.Kind, evt.HexId, evt.FromBuilding, evt.Building, evt.PlayerId));
		}

		[Fact]
		public void APowerStepRecordsTheSpace()
		{
			LogTurn();

			AutomaStepApplier.Apply(_game, new PowerQicStep(PowerActionType.Gain3Knowledge, null), 1);
			AutomaStepApplier.Apply(_game, new PowerQicStep(null, QicActionType.GainTechnologyTile), 1);

			var events = EventsOfTheTurn();
			Assert.Equal(2, events.Count);
			Assert.Equal((MoveEventKind.ActionSpaceUsed, ActionSpaceKind.Power, (int)PowerActionType.Gain3Knowledge, PlayerInGame.AutomaId),
				(events[0].Kind, events[0].Space, events[0].SpaceId, events[0].PlayerId));
			Assert.Equal((MoveEventKind.ActionSpaceUsed, ActionSpaceKind.Qic, (int)QicActionType.GainTechnologyTile, PlayerInGame.AutomaId),
				(events[1].Kind, events[1].Space, events[1].SpaceId, events[1].PlayerId));
		}

		[Fact]
		public void AResearchStepRecordsTheLevels()
		{
			var economy = Automa.State.ResearchAdvancements.Single(a => a.Track == ResearchTrackType.Economy);
			economy.Steps = 2;
			LogTurn();

			AutomaStepApplier.Apply(_game, new ResearchStep(ResearchTrackType.Economy, false), 1);

			var evt = Assert.Single(EventsOfTheTurn());
			Assert.Equal((MoveEventKind.ResearchStep, ResearchTrackType.Economy, 2, 3, PlayerInGame.AutomaId),
				(evt.Kind, evt.Track, evt.FromLevel, evt.ToLevel, evt.PlayerId));
		}

		[Fact]
		public void TakingTheAdvancedTileRecordsIt()
		{
			Automa.State.ResearchAdvancements.Single(a => a.Track == ResearchTrackType.Navigation).Steps = 4;
			var track = _game.BoardState.ResearchBoard.Tracks.Single(t => t.Id == ResearchTrackType.Navigation);
			LogTurn();

			AutomaStepApplier.Apply(_game, new ResearchStep(ResearchTrackType.Navigation, true), 1);

			var evt = Assert.Single(EventsOfTheTurn());
			Assert.Equal((MoveEventKind.TechnologyTileTaken, true, (int)track.AdvancedTileType, PlayerInGame.AutomaId),
				(evt.Kind, evt.Advanced, evt.Tile, evt.PlayerId));
		}

		[Fact]
		public void ThePlannersCopyRecordsNothing()
		{
			SoloGames.Planet(_game, 10, 7, PlanetType.Desert);
			_game.LogSystemMessage("Action Phase", true);
			LogTurn();

			AutomaStepApplier.Apply(_game, new BuildMineStep(Hex(10, 7)));
			AutomaStepApplier.Apply(_game, new PowerQicStep(PowerActionType.Gain3Knowledge, null));
			AutomaStepApplier.Apply(_game, new ResearchStep(ResearchTrackType.Economy, false));

			Assert.All(_game.GameLogs, l => Assert.Null(l.Events));
		}

		private void LogTurn() =>
			_game.LogAction(new AutomaTurnAction { Id = 1, PlayerId = PlayerInGame.AutomaId, PlayerUsername = PlayerInGame.AutomaId });

		private List<MoveEvent> EventsOfTheTurn() => _game.GameLogs.Single(l => l.ActionId == 1).Events ?? new List<MoveEvent>();
	}
}
