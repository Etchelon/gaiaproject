using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Automa;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Setup;
using Xunit;

namespace Engine.Test.Logic.Automa
{
	[Collection(SoloCreationCollection.Name)]
	public class SoloSetupFlowTests : IDisposable
	{
		private readonly TextWriter _console = Console.Out;

		public SoloSetupFlowTests()
		{
			Console.SetOut(TextWriter.Null);
		}

		public void Dispose()
		{
			Console.SetOut(_console);
		}

		private static async Task<string> Create(SoloStore store, Race automaFaction)
		{
			var game = await store.Manager.CreateGame(SoloStore.Solo(automaFaction, AutomaDifficulty.Automa), SoloStore.PersonId);
			return game.Id;
		}

		private static async Task<GaiaProjectGame> Act(SoloStore store, string id, PlayerAction action)
		{
			var result = await store.Manager.HandleAction(id, action);
			Assert.True(result.Handled, result.ErrorMessage);
			return await store.Stored(id);
		}

		private static SelectRaceAction SelectRace(Race race) =>
			new SelectRaceAction { PlayerId = SoloStore.PersonId, PlayerUsername = "Solo", Race = race };

		// The person's starting mine: the first empty hex of its native type
		private static PlaceInitialStructureAction PlaceMine(GaiaProjectGame game)
		{
			var native = TerraformationUtils.GetRaceNativePlanetType(game.GetPlayer(SoloStore.PersonId).RaceId!.Value);
			var hex = game.BoardState.Map.Hexes.First(h => h.PlanetType == native && !h.Buildings.Any());
			return new PlaceInitialStructureAction { PlayerId = SoloStore.PersonId, PlayerUsername = "Solo", TargetHexId = hex.Id };
		}

		private static SelectStartingRoundBoosterAction TakeBooster(GaiaProjectGame game)
		{
			var booster = game.BoardState.RoundBoosters.AvailableRoundBooster.First(b => !b.IsTaken);
			return new SelectStartingRoundBoosterAction { PlayerId = SoloStore.PersonId, PlayerUsername = "Solo", Booster = booster.Id };
		}

		private static PlayerInGame Automa(GaiaProjectGame game) => game.GetPlayer(PlayerInGame.AutomaId);

		[Fact]
		public async Task TheAutomaPlacesAfterThePersonsFirstMine()
		{
			var store = new SoloStore();
			var id = await Create(store, Race.Geodens);
			var game = await Act(store, id, SelectRace(Race.Terrans));
			game = await Act(store, id, PlaceMine(game));

			Assert.Equal(2, Automa(game).State.Buildings.Mines);
			Assert.Equal(SoloStore.PersonId, game.ActivePlayerId);
			Assert.Equal(new[] { ActionType.AutomaSetup, ActionType.AutomaSetup }, game.Actions.TakeLast(2).Select(a => a.Type));
			Assert.All(game.Actions.TakeLast(2), a => Assert.Equal((PlayerInGame.AutomaId, PlayerInGame.AutomaId), (a.PlayerId, a.PlayerUsername)));
		}

		[Fact]
		public async Task TheAutomaPicksItsBoosterFirstThenThePersonThenRoundOne()
		{
			var store = new SoloStore();
			var id = await Create(store, Race.Geodens);
			var game = await Act(store, id, SelectRace(Race.Terrans));
			game = await Act(store, id, PlaceMine(game));
			game = await Act(store, id, PlaceMine(game));

			Assert.NotNull(Automa(game).State.RoundBooster);
			Assert.Equal(SoloStore.PersonId, game.ActivePlayerId);
			Assert.Equal(SetupSubPhase.SelectRoundBoosters, game.Setup.SubPhase);

			game = await Act(store, id, TakeBooster(game));
			Assert.Equal(GamePhase.Rounds, game.CurrentPhaseId);
			Assert.Equal(1, game.Rounds.CurrentRound);
			Assert.Equal(SoloStore.PersonId, game.CurrentPlayerId);
		}

		[Fact]
		public async Task AXenosAutomaPlacesThreeMines()
		{
			var store = new SoloStore();
			var id = await Create(store, Race.Xenos);
			var game = await Act(store, id, SelectRace(Race.Terrans));
			game = await Act(store, id, PlaceMine(game));
			Assert.Equal(2, Automa(game).State.Buildings.Mines);
			Assert.Null(Automa(game).State.RoundBooster);

			game = await Act(store, id, PlaceMine(game));
			Assert.Equal(3, Automa(game).State.Buildings.Mines);
			// Its third mine, then its booster
			var automaMoves = game.Actions.TakeLast(2)
				.Select(a => game.GameLogs.First(l => l.ActionId == a.Id && l.PlayerId == PlayerInGame.AutomaId).Message)
				.ToList();
			Assert.StartsWith("places a starting mine", automaMoves[0]);
			Assert.StartsWith("takes the round booster", automaMoves[1]);
			Assert.Equal(SetupSubPhase.SelectRoundBoosters, game.Setup.SubPhase);
			Assert.Equal(SoloStore.PersonId, game.ActivePlayerId);
		}

		[Fact]
		public async Task APersonPlayingIvitsLetsTheAutomaPlaceFirst()
		{
			var store = new SoloStore();
			var id = await Create(store, Race.Geodens);
			var game = await Act(store, id, SelectRace(Race.Ivits));

			Assert.Equal(2, Automa(game).State.Buildings.Mines);
			Assert.Equal(SoloStore.PersonId, game.ActivePlayerId);
			Assert.Equal(new[] { ActionType.PlaceInitialStructure }, game.GetPlayer(SoloStore.PersonId).Actions.PossibleActions);
		}

		[Fact]
		public async Task APersonDealtIvitsAtCreation()
		{
			var store = new SoloStore();
			GaiaProjectGame game = null;
			// A Xenos Automa would place a third mine: dealt again until it plays another faction
			for (var i = 0; i < 300; i++)
			{
				game = await store.Manager.CreateGame(SoloStore.Solo(null, AutomaDifficulty.Automa, RaceSelectionMode.Random), SoloStore.PersonId);
				if (game.GetPlayer(SoloStore.PersonId).RaceId == Race.Ivits && Automa(game).RaceId != Race.Xenos)
				{
					break;
				}
			}
			Assert.Equal(Race.Ivits, game.GetPlayer(SoloStore.PersonId).RaceId);
			Assert.NotEqual(Race.Xenos, Automa(game).RaceId);

			var stored = await store.Stored(game.Id);
			foreach (var state in new[] { game, stored })
			{
				Assert.Equal(2, Automa(state).State.Buildings.Mines);
				Assert.Equal(SoloStore.PersonId, state.ActivePlayerId);
				Assert.Equal(new[] { ActionType.AutomaSetup, ActionType.AutomaSetup }, state.Actions.Select(a => a.Type));
			}

			// The initial state is the one before the loop: rolling back replays the Automa's two actions on it
			var initial = await store.InitialState(game.Id);
			Assert.Equal(0, initial.Players.Single(p => p.IsAutoma).State.Buildings.Mines);
			var rolledBack = await store.Manager.GetGameAtAction(game.Id, 0);
			Assert.Equal(2, Automa(rolledBack).State.Buildings.Mines);
			Assert.Equal(SoloStore.PersonId, rolledBack.ActivePlayerId);
		}

		[Fact]
		public async Task RefusedPersonMovePlaysNoAutomaTurn()
		{
			var store = new SoloStore();
			var id = await Create(store, Race.Geodens);
			var game = await Act(store, id, SelectRace(Race.Terrans));
			var native = TerraformationUtils.GetRaceNativePlanetType(Race.Terrans);
			var wrongHex = game.BoardState.Map.Hexes.First(h => h.PlanetType.HasValue && h.PlanetType != native);
			var before = store.StoredJson(id);

			var result = await store.Manager.HandleAction(id, new PlaceInitialStructureAction { PlayerId = SoloStore.PersonId, PlayerUsername = "Solo", TargetHexId = wrongHex.Id });

			Assert.False(result.Handled);
			Assert.Equal(before, store.StoredJson(id));
		}

		[Fact]
		public async Task AnAutomaFailureFailsTheWholeRequest()
		{
			var store = new SoloStore();
			var id = await Create(store, Race.Geodens);
			store.Mutate(id, game => game.BoardState.Map.Hexes
				.Where(h => h.PlanetType == PlanetType.Volcanic)
				.ToList()
				.ForEach(h => h.PlanetType = null));
			var before = store.StoredJson(id);

			var ex = await Assert.ThrowsAsync<AutomaTurnException>(() => store.Manager.HandleAction(id, SelectRace(Race.Ivits)));

			Assert.Contains(id, ex.Message);
			Assert.IsType<InvalidOperationException>(ex.InnerException);
			Assert.Equal(before, store.StoredJson(id));
		}

		[Fact]
		public async Task APersonCannotPostTheAutomasAction()
		{
			var store = new SoloStore();
			var id = await Create(store, Race.Geodens);
			var game = await Act(store, id, SelectRace(Race.Terrans));
			var before = store.StoredJson(id);

			var result = await store.Manager.HandleAction(id, new AutomaSetupAction { PlayerId = SoloStore.PersonId, PlayerUsername = "Solo" });

			Assert.False(result.Handled);
			Assert.Equal(before, store.StoredJson(id));
		}
	}
}
