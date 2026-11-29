using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Board.Map;
using GaiaProject.Engine.Logic.Entities.Effects;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Setup;
using Xunit;

namespace Engine.Test.Logic.Automa
{
	[Collection(SoloCreationCollection.Name)]
	public class AutomaGuardTests : IDisposable
	{
		private readonly TextWriter _console = Console.Out;

		public AutomaGuardTests()
		{
			Console.SetOut(TextWriter.Null);
		}

		public void Dispose()
		{
			Console.SetOut(_console);
		}

		private static void AssertNoEffectForTheAutoma(GaiaProjectGame game)
		{
			var effects = PowerManagementUtils.GetChargePowerEffects(SoloGames.At(game, 10, 7), new MapService(game.BoardState.Map), new ColonizePlanetAction { Id = 1, PlayerId = SoloGames.PersonId }, game);
			Assert.DoesNotContain(effects, e => e.PlayerId == PlayerInGame.AutomaId || (e as PendingDecisionEffect)?.Decision.PlayerId == PlayerInGame.AutomaId);
		}

		[Fact]
		public void AnAutomaAtZeroVpIsNotHandedFreePower()
		{
			var game = SoloGames.Rounds(Race.Geodens, Race.Terrans);
			game.GetPlayer(PlayerInGame.AutomaId).State.Points = 0;
			SoloGames.Planet(game, 12, 7, PlanetType.Volcanic);
			SoloGames.Build(game, PlayerInGame.AutomaId, 12, 7, BuildingType.Mine);
			SoloGames.Planet(game, 10, 7, PlanetType.Terra);

			AssertNoEffectForTheAutoma(game);
		}

		[Fact]
		public void ATaklonsAutomaWithAnInstituteIsNeverAskedToLeech()
		{
			var game = SoloGames.Rounds(Race.Taklons, Race.Terrans);
			SoloGames.Planet(game, 12, 7, PlanetType.Swamp);
			SoloGames.Build(game, PlayerInGame.AutomaId, 12, 7, BuildingType.PlanetaryInstitute);
			SoloGames.Planet(game, 10, 7, PlanetType.Terra);

			AssertNoEffectForTheAutoma(game);
		}

		[Fact]
		public void BuildingsInAFederationCountsTheAutomasStructuresMinusOne()
		{
			var game = SoloGames.Rounds(Race.Geodens, Race.Terrans);
			Assert.Equal(FinalScoringTileType.BuildingsInAFederation, game.BoardState.ScoringBoard.FinalScoring1.Id);
			var buildings = game.GetPlayer(PlayerInGame.AutomaId).State.Buildings;
			buildings.Mines = 3;
			buildings.TradingStations = 1;
			buildings.PlanetaryInstitute = true;

			var (first, _) = PointUtils.ProcessFinalScorings(game);
			Assert.Equal(4, first.Single(p => p.PlayerId == PlayerInGame.AutomaId).Count);
		}

		[Fact]
		public void AnAutomaWithNoStructureCountsZero()
		{
			var game = SoloGames.Rounds(Race.Geodens, Race.Terrans);
			Assert.Equal(FinalScoringTileType.BuildingsInAFederation, game.BoardState.ScoringBoard.FinalScoring1.Id);

			var (first, _) = PointUtils.ProcessFinalScorings(game);
			Assert.Equal(0, first.Single(p => p.PlayerId == PlayerInGame.AutomaId).Count);
		}

		[Fact]
		public async Task SelectRaceRefusesTheAutomasColour()
		{
			var store = new SoloStore();
			var game = await store.Manager.CreateGame(SoloStore.Solo(Race.Taklons, AutomaDifficulty.Automa), SoloStore.PersonId);

			var result = await store.Manager.HandleAction(game.Id, new SelectRaceAction { PlayerId = SoloStore.PersonId, Race = Race.Ambas });

			Assert.False(result.Handled);
			Assert.Equal("This faction has the colour of the Automa.", result.ErrorMessage);
		}

		[Fact]
		public async Task SelectRaceHandsOnToThePersonsFirstMine()
		{
			var store = new SoloStore();
			var game = await store.Manager.CreateGame(SoloStore.Solo(Race.Taklons, AutomaDifficulty.Automa), SoloStore.PersonId);

			var result = await store.Manager.HandleAction(game.Id, new SelectRaceAction { PlayerId = SoloStore.PersonId, Race = Race.Terrans });

			Assert.True(result.Handled);
			var stored = await store.Stored(game.Id);
			Assert.Equal(SetupSubPhase.InitialPlacement, stored.Setup.SubPhase);
			Assert.Equal(SoloStore.PersonId, stored.ActivePlayerId);
		}

		[Fact]
		public async Task ThePersonRotatesTheSectors()
		{
			var store = new SoloStore();
			var game = await store.Manager.CreateGame(SoloStore.Solo(Race.Firaks, AutomaDifficulty.Automa, RaceSelectionMode.TurnOrder, rotateSectors: true), SoloStore.PersonId);

			var stored = await store.Stored(game.Id);
			Assert.Equal(SoloStore.PersonId, stored.ActivePlayerId);
			Assert.Equal(new[] { ActionType.AdjustSectors }, stored.GetPlayer(SoloStore.PersonId).Actions.PossibleActions);
		}
	}
}
