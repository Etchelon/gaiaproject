using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Engine.Test.Logic.ActionHandlers;
using Engine.Test.Logic.FederationRules;
using GaiaProject.Engine.DataAccess.Abstractions;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic;
using GaiaProject.Engine.Logic.Abstractions;
using GaiaProject.Engine.Logic.ActionHandlers.Rounds;
using GaiaProject.Engine.Logic.Board.Map;
using GaiaProject.Engine.Logic.Entities.Effects;
using GaiaProject.Engine.Logic.Entities.Effects.Costs;
using GaiaProject.Engine.Logic.Entities.Effects.Gains;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Board;
using GaiaProject.Engine.Model.Players;
using Xunit;

namespace Engine.Test.Logic.MoveEvents
{
	public class PlayerActionEventsTests : IClassFixture<TestGameDataProvider>
	{
		private const string Ambas = "Player1";
		private const string Terrans = "Player2";
		private readonly IProvideGameData _gameDataProvider;
		private readonly ActionEffectsApplier _applier = new ActionEffectsApplier();

		public PlayerActionEventsTests(TestGameDataProvider gameDataProvider)
		{
			_gameDataProvider = gameDataProvider;
		}

		/// <summary>The shared game is one instance: every test changes its own copy</summary>
		private async Task<GaiaProjectGame> RoundsGame() => (await _gameDataProvider.GetGame("ROUNDS_GAME")).Clone();

		private GaiaProjectGame Apply(IHandleAction handler, GaiaProjectGame game, PlayerAction action, bool validate = true)
		{
			handler.ToggleActionValidation(validate);
			return _applier.ApplyActionEffects(action, game, handler.Handle(game, action));
		}

		private static List<MoveEvent> EventsOf(GaiaProjectGame state, int actionId) => state.GameLogs.Single(l => l.ActionId == actionId).Events;

		private static int Sum(IEnumerable<MoveEvent> events, MoveResource resource) => events
			.Where(e => e.Kind == MoveEventKind.ResourceChanged && e.Resource == resource)
			.Sum(e => e.Amount!.Value);

		private static int IndexOf(List<MoveEvent> events, MoveEventKind kind) => events.FindIndex(e => e.Kind == kind);

		private static Hex AmbasDesertHex(GaiaProjectGame game) => game.BoardState.Map.Hexes.First(h => h.SectorId == "1" && h.PlanetType == PlanetType.Desert);

		private static Hex EmptySpaceNextTo(GaiaProjectGame game, Hex hex) => new MapService(game.BoardState.Map)
			.GetAdjacentHexes(hex.Id)
			.First(h => h.PlanetType == null && !h.Buildings.Any());

		private static FederationScene SceneWithCurrentPlayer(FederationScene scene)
		{
			scene.Game.GetPlayer(scene.PlayerId).Actions.MustTakeMainAction();
			return scene;
		}

		private async Task<GaiaProjectGame> AmbasMine()
		{
			var game = await RoundsGame();
			var action = new ColonizePlanetAction { Id = 1, PlayerId = Ambas, TargetHexId = AmbasDesertHex(game).Id };
			return Apply(new ColonizePlanetActionHandler(), game, action);
		}

		[Fact]
		public async Task AMineRecordsItsCostsThenTheBuilding()
		{
			var state = await AmbasMine();

			var events = EventsOf(state, 1);
			Assert.Equal(-4, Sum(events, MoveResource.Ores));
			Assert.Equal(-2, Sum(events, MoveResource.Credits));
			var placed = Assert.Single(events, e => e.Kind == MoveEventKind.BuildingPlaced);
			Assert.Equal((AmbasDesertHex(state).Id, BuildingType.Mine, Ambas), (placed.HexId, placed.Building!.Value, placed.PlayerId));
			Assert.True(events.FindLastIndex(e => e.Kind == MoveEventKind.ResourceChanged) < events.IndexOf(placed));
		}

		[Fact]
		public async Task AnUpgradeRecordsTheOldAndTheNewBuilding()
		{
			var game = await AmbasMine();
			var action = new UpgradeExistingStructureAction
			{
				Id = 2,
				PlayerId = Ambas,
				TargetHexId = AmbasDesertHex(game).Id,
				TargetBuildingType = BuildingType.TradingStation,
			};

			var state = Apply(new UpgradeExistingStructureActionHandler(), game, action, validate: false);

			var events = EventsOf(state, 2);
			var upgraded = Assert.Single(events, e => e.Kind == MoveEventKind.BuildingUpgraded);
			Assert.Equal((BuildingType.Mine, BuildingType.TradingStation), (upgraded.FromBuilding!.Value, upgraded.Building!.Value));
			Assert.DoesNotContain(events, e => e.Kind == MoveEventKind.BuildingPlaced);
		}

		[Fact]
		public async Task AResearchRecordsTheStepAndTheKnowledge()
		{
			var game = await RoundsGame();
			var ambas = game.GetPlayer(Ambas);
			ambas.State.Resources.Knowledge = 10;
			var fromLevel = ambas.State.ResearchAdvancements.Single(a => a.Track == ResearchTrackType.Economy).Steps;
			var action = new ResearchTechnologyAction { Id = 1, PlayerId = Ambas, TrackId = ResearchTrackType.Economy };

			var state = Apply(new ResearchTechnologyActionHandler(), game, action);

			var events = EventsOf(state, 1);
			var step = Assert.Single(events, e => e.Kind == MoveEventKind.ResearchStep);
			Assert.Equal((ResearchTrackType.Economy, fromLevel, fromLevel + 1), (step.Track!.Value, step.FromLevel!.Value, step.ToLevel!.Value));
			Assert.Equal(-4, Sum(events, MoveResource.Knowledge));
		}

		[Fact]
		public async Task APowerActionRecordsTheSpaceAndThePowerSpent()
		{
			var game = await RoundsGame();
			var ambas = game.GetPlayer(Ambas);
			ambas.State.Resources.Power.Bowl3 = 7;
			ambas.State.Resources.Knowledge = 5;
			var action = new PowerAction { Id = 1, PlayerId = Ambas, ActionId = PowerActionType.Gain3Knowledge };

			var state = Apply(new PowerActionHandler(), game, action);

			var events = EventsOf(state, 1);
			var space = Assert.Single(events, e => e.Kind == MoveEventKind.ActionSpaceUsed);
			Assert.Equal((ActionSpaceKind.Power, (int)PowerActionType.Gain3Knowledge), (space.Space!.Value, space.SpaceId!.Value));
			var spent = Assert.Single(events, e => e.Kind == MoveEventKind.PowerMoved);
			Assert.Equal((7, PowerPools.BrainstoneLocation.Bowl3, PowerPools.BrainstoneLocation.Bowl1), (spent.Amount!.Value, spent.From!.Value, spent.To!.Value));
			Assert.Equal(3, Sum(events, MoveResource.Knowledge));
		}

		[Fact]
		public void AFederationRecordsTheFederationThenTheToken()
		{
			var scene = FederationScene.For(Race.Terrans)
				.Build("3-16", BuildingType.PlanetaryInstitute)
				.Build("3-18", BuildingType.TradingStation)
				.Build("3-12", BuildingType.TradingStation)
				.Power(0, 0, 5);
			var action = new FormFederationAction
			{
				Id = 1,
				PlayerId = scene.PlayerId,
				SelectedBuildings = new List<string> { "3-16", "3-12" },
				SelectedSatellites = new List<string> { "3-14" },
				SelectedFederationToken = FederationTokenType.Credits,
			};

			var state = Apply(new FormFederationActionHandler(), scene.Game, action);

			var events = EventsOf(state, 1);
			var formed = Assert.Single(events, e => e.Kind == MoveEventKind.FederationFormed);
			Assert.Equal(new[] { "3-12", "3-16", "3-18" }, formed.HexIds.OrderBy(h => h));
			Assert.Equal(new[] { "3-14" }, formed.SatelliteHexIds);
			var token = Assert.Single(events, e => e.Kind == MoveEventKind.FederationTokenTaken);
			Assert.Equal(FederationTokenType.Credits, token.Token);
			Assert.True(events.IndexOf(formed) < events.IndexOf(token));
			Assert.DoesNotContain(events, e => e.Kind == MoveEventKind.BuildingPlaced);
		}

		[Fact]
		public async Task AChargeRecordsThePowerAndTheVpPaid()
		{
			var game = await RoundsGame();
			game.LogAction(new ColonizePlanetAction { Id = 1, PlayerId = Ambas, TargetHexId = AmbasDesertHex(game).Id });
			var chargeAction = new ChargePowerAction { Id = 2, PlayerId = Terrans, SpawnedFromActionId = 1, Accepted = true };
			game.LogAction(chargeAction);

			new PowerGain(3, 2) { PlayerId = Terrans, ActionId = 2 }.ApplyTo(game, chargeAction);

			var charge = game.GameLogs.Single(l => l.ActionId == 1).SubLogs.Single(l => l.IsDecision);
			var charged = Assert.Single(charge.Events, e => e.Kind == MoveEventKind.PowerCharged);
			Assert.Equal((3, 2), (charged.Amount!.Value, charged.VpPaid!.Value));
			Assert.DoesNotContain(charge.Events, e => e.Kind == MoveEventKind.ResourceChanged && e.Resource == MoveResource.Points);
		}

		[Fact]
		public async Task ABurnRecordsPowerMovedToBowl3()
		{
			var game = await RoundsGame();
			game.GetPlayer(Ambas).State.Resources.Power.Bowl2 = 4;
			var action = new ConversionsAction { Id = 1, PlayerId = Ambas, Conversions = new List<Conversion> { Conversion.BurnPower } };

			var state = Apply(new ConversionsActionHandler(), game, action);

			var moves = EventsOf(state, 1).Where(e => e.Kind == MoveEventKind.PowerMoved).ToList();
			Assert.Equal(new[]
			{
				(1, PowerPools.BrainstoneLocation.Bowl2, PowerPools.BrainstoneLocation.Bowl3, "burn"),
				(1, PowerPools.BrainstoneLocation.Bowl2, PowerPools.BrainstoneLocation.Removed, "burn"),
			}, moves.Select(e => (e.Amount!.Value, e.From!.Value, e.To!.Value, e.Source)));
		}

		[Fact]
		public void ABurnWithTheBrainstoneInBowl2MovesOneTokenFewer()
		{
			var scene = SceneWithCurrentPlayer(FederationScene.For(Race.Taklons).Power(0, 3, 0).Brainstone(PowerPools.BrainstoneLocation.Bowl2));
			var action = new ConversionsAction { Id = 1, PlayerId = scene.PlayerId, Conversions = new List<Conversion> { Conversion.BurnPower, Conversion.BurnPower } };

			var state = Apply(new ConversionsActionHandler(), scene.Game, action);

			var events = EventsOf(state, 1);
			Assert.Equal(new[]
			{
				(1, PowerPools.BrainstoneLocation.Bowl2, PowerPools.BrainstoneLocation.Bowl3),
				(2, PowerPools.BrainstoneLocation.Bowl2, PowerPools.BrainstoneLocation.Removed),
			}, events.Where(e => e.Kind == MoveEventKind.PowerMoved).Select(e => (e.Amount!.Value, e.From!.Value, e.To!.Value)));
			var brainstone = Assert.Single(events, e => e.Kind == MoveEventKind.BrainstoneMoved);
			Assert.Equal((PowerPools.BrainstoneLocation.Bowl2, PowerPools.BrainstoneLocation.Bowl3), (brainstone.From!.Value, brainstone.To!.Value));
			var power = state.GetPlayer(scene.PlayerId).State.Resources.Power;
			Assert.Equal((0, 1), (power.Bowl2, power.Bowl3));
		}

		[Fact]
		public void TheItarsBurnIntoTheGaiaArea()
		{
			var scene = SceneWithCurrentPlayer(FederationScene.For(Race.Itars).Power(0, 4, 0));
			var action = new ConversionsAction { Id = 1, PlayerId = scene.PlayerId, Conversions = new List<Conversion> { Conversion.BurnPower } };

			var state = Apply(new ConversionsActionHandler(), scene.Game, action);

			var burned = Assert.Single(EventsOf(state, 1), e => e.Kind == MoveEventKind.PowerMoved && e.To != PowerPools.BrainstoneLocation.Bowl3);
			Assert.Equal((1, PowerPools.BrainstoneLocation.GaiaArea), (burned.Amount!.Value, burned.To!.Value));
		}

		[Fact]
		public async Task PassingRecordsTheBoosterSwapThenThePass()
		{
			var game = await RoundsGame();
			var boosters = game.BoardState.RoundBoosters.AvailableRoundBooster;
			var old = boosters[0];
			old.PlayerId = Ambas;
			game.GetPlayer(Ambas).State.RoundBooster = new RoundBooster { Id = old.Id };
			var taken = boosters.First(b => b.PlayerId == null).Id;
			var action = new PassAction { Id = 1, PlayerId = Ambas, SelectedRoundBooster = taken };

			var state = Apply(new PassActionHandler(), game, action);

			var events = EventsOf(state, 1);
			var returned = Assert.Single(events, e => e.Kind == MoveEventKind.RoundBoosterReturned);
			var took = Assert.Single(events, e => e.Kind == MoveEventKind.RoundBoosterTaken);
			Assert.Equal((old.Id, taken), (returned.Booster!.Value, took.Booster!.Value));
			var passed = IndexOf(events, MoveEventKind.Passed);
			Assert.True(events.IndexOf(returned) < events.IndexOf(took) && events.IndexOf(took) < passed);
		}

		[Fact]
		public async Task AnAmbasSwapRecordsBothHexes()
		{
			var game = await RoundsGame();
			var ambas = game.GetPlayer(Ambas);
			var piHex = game.BoardState.Map.Hexes.First(h => h.SectorId == "7outlined" && h.PlanetType == PlanetType.Swamp);
			var mineHex = game.BoardState.Map.Hexes.First(h => h.SectorId == "1" && h.PlanetType == PlanetType.Swamp);
			piHex.Buildings = new List<Building> { Building.Factory.Create(BuildingType.PlanetaryInstitute, ambas, piHex.Id, piHex.PlanetType) };
			ambas.State.Buildings.Mines -= 1;
			ambas.State.Buildings.PlanetaryInstitute = true;
			var action = new AmbasSwapPlanetaryInstituteAndMineAction { Id = 1, PlayerId = Ambas, HexId = mineHex.Id };

			var state = Apply(new AmbasSwapPlanetaryInstituteAndMineActionHandler(), game, action);

			var swapped = Assert.Single(EventsOf(state, 1), e => e.Kind == MoveEventKind.BuildingsSwapped);
			Assert.Equal((piHex.Id, mineHex.Id), (swapped.HexId, swapped.OtherHexId));
		}

		[Fact]
		public async Task AQicActionRecordsTheSpace()
		{
			var game = await RoundsGame();
			game.GetPlayer(Ambas).State.Resources.Qic = 4;
			var action = new QicAction { Id = 1, PlayerId = Ambas, ActionId = QicActionType.GainPointsPerPlanetTypes };

			var state = Apply(new QicActionHandler(), game, action);

			var events = EventsOf(state, 1);
			var space = Assert.Single(events, e => e.Kind == MoveEventKind.ActionSpaceUsed);
			Assert.Equal((ActionSpaceKind.Qic, (int)QicActionType.GainPointsPerPlanetTypes), (space.Space!.Value, space.SpaceId!.Value));
			Assert.Equal(-2, Sum(events, MoveResource.Qic));
			Assert.Contains(events, e => e.Kind == MoveEventKind.ResourceChanged && e.Resource == MoveResource.Points);
		}

		[Fact]
		public async Task AGaiaProjectRecordsTheGaiaformerAndThePower()
		{
			var game = await RoundsGame();
			var terrans = game.GetPlayer(Terrans);
			terrans.State.Resources.Power.Bowl1 = 6;
			var mapService = new MapService(game.BoardState.Map);
			var transdim = game.BoardState.Map.Hexes
				.Where(h => h.Buildings.Any(b => b.PlayerId == Terrans))
				.SelectMany(h => mapService.GetAdjacentHexes(h.Id))
				.First(h => h.PlanetType == PlanetType.Transdim && !h.Buildings.Any());
			var action = new StartGaiaProjectAction { Id = 1, PlayerId = Terrans, HexId = transdim.Id };
			var handler = new StartGaiaProjectActionHandler();
			var cost = handler.Handle(game, action).OfType<PowerTokensCost>().Single();

			var state = Apply(handler, game, action);

			var events = EventsOf(state, 1);
			var placed = Assert.Single(events, e => e.Kind == MoveEventKind.GaiaformerPlaced);
			Assert.Equal(transdim.Id, placed.HexId);
			var toGaiaArea = events.Where(e => e.Kind == MoveEventKind.PowerMoved && e.To == PowerPools.BrainstoneLocation.GaiaArea).Sum(e => e.Amount!.Value);
			Assert.Equal(cost.Bowl1 + cost.Bowl2 + cost.Bowl3, toGaiaArea);
			Assert.True(toGaiaArea > 0);
		}

		[Fact]
		public void ASpaceStationRecordsItAndThePlanetaryInstitute()
		{
			var scene = SceneWithCurrentPlayer(FederationScene.For(Race.Ivits).Build("3-16", BuildingType.PlanetaryInstitute));
			var action = new IvitsPlaceSpaceStationAction { Id = 1, PlayerId = scene.PlayerId, HexId = "3-14" };

			var state = Apply(new IvitsPlaceSpaceStationActionHandler(), scene.Game, action);

			var events = EventsOf(state, 1);
			Assert.Equal("3-14", Assert.Single(events, e => e.Kind == MoveEventKind.SpaceStationPlaced).HexId);
			Assert.Equal(ActionSpaceKind.PlanetaryInstitute, Assert.Single(events, e => e.Kind == MoveEventKind.ActionSpaceUsed).Space);
		}

		[Fact]
		public void ASpaceStationNextToTheFederationExpandsItByTheNewHexesOnly()
		{
			var scene = SceneWithCurrentPlayer(FederationScene.For(Race.Ivits)
				.Build("3-16", BuildingType.PlanetaryInstitute)
				.ExistingFederation("3-16")
				.Build("3-12", BuildingType.Mine));
			var action = new IvitsPlaceSpaceStationAction { Id = 1, PlayerId = scene.PlayerId, HexId = "3-14" };

			var state = Apply(new IvitsPlaceSpaceStationActionHandler(), scene.Game, action);

			var expanded = Assert.Single(EventsOf(state, 1), e => e.Kind == MoveEventKind.FederationExpanded);
			Assert.Equal(new[] { "3-12" }, expanded.HexIds);
			Assert.Equal(new[] { "3-14" }, expanded.SatelliteHexIds);
		}

		[Fact]
		public void AFiraksDowngradeIsAnUpgradeFromTheLab()
		{
			var scene = SceneWithCurrentPlayer(FederationScene.For(Race.Firaks)
				.Build("3-16", BuildingType.PlanetaryInstitute)
				.Build("3-18", BuildingType.ResearchLab));
			var action = new FiraksDowngradeResearchLabAction { Id = 1, PlayerId = scene.PlayerId, HexId = "3-18" };

			var state = Apply(new FiraksDowngradeResearchLabActionHandler(), scene.Game, action);

			var upgraded = Assert.Single(EventsOf(state, 1), e => e.Kind == MoveEventKind.BuildingUpgraded);
			Assert.Equal(("3-18", BuildingType.ResearchLab, BuildingType.TradingStation), (upgraded.HexId, upgraded.FromBuilding!.Value, upgraded.Building!.Value));
		}

		[Fact]
		public async Task ATileChoiceRecordsTheTile()
		{
			var game = await RoundsGame();
			var tile = game.BoardState.ResearchBoard.Tracks.First().StandardTiles.Type;
			var action = new ChooseTechnologyTileAction { Id = 1, PlayerId = Ambas, TileId = (int)tile, Advanced = false };

			var state = Apply(new ChooseTechnologyTileActionHandler(), game, action, validate: false);

			var taken = Assert.Single(EventsOf(state, 1), e => e.Kind == MoveEventKind.TechnologyTileTaken);
			Assert.Equal(((int)tile, false), (taken.Tile!.Value, taken.Advanced!.Value));
		}

		[Fact]
		public async Task UsingATileABoosterOrTheAcademyRecordsTheSpace()
		{
			var tileGame = await RoundsGame();
			tileGame.GetPlayer(Ambas).State.StandardTechnologyTiles.Add(new StandardTechnologyTile { Id = StandardTechnologyTileType.ActionGain4Power });
			var tileAction = new UseTechnologyTileAction { Id = 1, PlayerId = Ambas, TileId = (int)StandardTechnologyTileType.ActionGain4Power };
			var boosterGame = await RoundsGame();
			boosterGame.GetPlayer(Ambas).State.RoundBooster = new RoundBooster { Id = RoundBoosterType.BoostRangeGainPower };
			var boosterAction = new UseRoundBoosterAction { Id = 1, PlayerId = Ambas };
			var academyGame = await RoundsGame();
			academyGame.GetPlayer(Ambas).State.Buildings.AcademyRight = true;
			var academyAction = new UseRightAcademyAction { Id = 1, PlayerId = Ambas };

			var tileState = Apply(new UseTechnologyTileActionHandler(), tileGame, tileAction, validate: false);
			var boosterState = Apply(new UseRoundBoosterActionHandler(), boosterGame, boosterAction, validate: false);
			var academyState = Apply(new UseRightAcademyActionHandler(), academyGame, academyAction, validate: false);

			ActionSpaceKind SpaceOf(GaiaProjectGame state) => Assert.Single(EventsOf(state, 1), e => e.Kind == MoveEventKind.ActionSpaceUsed).Space!.Value;
			Assert.Equal(ActionSpaceKind.StandardTile, SpaceOf(tileState));
			Assert.Equal(ActionSpaceKind.RoundBooster, SpaceOf(boosterState));
			Assert.Equal(ActionSpaceKind.RightAcademy, SpaceOf(academyState));
		}

		[Fact]
		public async Task PlacingTheLostPlanetRecordsIt()
		{
			var game = await RoundsGame();
			var mineHex = game.BoardState.Map.Hexes.First(h => h.SectorId == "1" && h.PlanetType == PlanetType.Swamp);
			var space = EmptySpaceNextTo(game, mineHex);
			var action = new PlaceLostPlanetAction { Id = 1, PlayerId = Ambas, HexId = space.Id };

			var state = Apply(new PlaceLostPlanetActionHandler(), game, action, validate: false);

			Assert.Equal(space.Id, Assert.Single(EventsOf(state, 1), e => e.Kind == MoveEventKind.LostPlanetPlaced).HexId);
		}

		[Fact]
		public async Task RescoringRecordsTheToken()
		{
			var game = await RoundsGame();
			var ambas = game.GetPlayer(Ambas);
			ambas.State.Resources.Credits = 10;
			ambas.State.FederationTokens.Add(FederationToken.FromBonus(FederationTokenType.Credits));
			var action = new RescoreFederationTokenAction { Id = 1, PlayerId = Ambas, Token = FederationTokenType.Credits };

			var state = Apply(new RescoreFederationTokenActionHandler(), game, action);

			var events = EventsOf(state, 1);
			var rescored = Assert.Single(events, e => e.Kind == MoveEventKind.FederationTokenRescored);
			Assert.Equal(FederationTokenType.Credits, rescored.Token);
			var credits = events.FindIndex(e => e.Kind == MoveEventKind.ResourceChanged && e.Resource == MoveResource.Credits);
			Assert.InRange(credits, 0, events.IndexOf(rescored) - 1);
		}

		[Fact]
		public async Task AnEffectForAnotherPlayerIsFiledOnTheMove()
		{
			var game = await RoundsGame();
			var action = new ColonizePlanetAction { Id = 1, PlayerId = Ambas, TargetHexId = AmbasDesertHex(game).Id };

			var state = _applier.ApplyActionEffects(action, game, new List<Effect> { new PowerGain(1) { PlayerId = Terrans } });

			var charged = Assert.Single(EventsOf(state, 1), e => e.Kind == MoveEventKind.PowerCharged);
			Assert.Equal(Terrans, charged.PlayerId);
		}
	}
}
