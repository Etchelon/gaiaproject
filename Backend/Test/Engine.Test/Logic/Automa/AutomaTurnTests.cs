using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Engine.Test.Logic.ActionHandlers;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic;
using GaiaProject.Engine.Logic.ActionHandlers.Rounds;
using GaiaProject.Engine.Logic.Automa;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using Xunit;

namespace Engine.Test.Logic.Automa
{
	[Collection(SoloCreationCollection.Name)]
	public class AutomaTurnTests : IDisposable
	{
		private readonly TextWriter _console = Console.Out;

		public AutomaTurnTests()
		{
			Console.SetOut(TextWriter.Null);
		}

		public void Dispose()
		{
			Console.SetOut(_console);
		}

		[Fact]
		public void TheFailureMessageNamesTheCardsOfTheFailingTurn()
		{
			var game = SoloGames.Rounds(Race.Geodens, Race.Terrans);
			SoloGames.Deck(game, 1, 4, 8, 6, 9, 12, 14);
			Automa(game).Automa.Drawn = 2;

			// The turn that fails draws card 6 as its action card, with card 8 as its support card
			var message = new AutomaTurnException(game, new InvalidOperationException()).Message;

			Assert.Contains("action card 6, support card 8", message);
		}

		[Fact]
		public void TheFailureMessageSaysLastDrawnWhenThePassIsTheFailingTurn()
		{
			var game = SoloGames.Rounds(Race.Geodens, Race.Terrans);
			SoloGames.Deck(game, 1, 4, 8);
			Automa(game).Automa.Drawn = 2;

			var message = new AutomaTurnException(game, new InvalidOperationException()).Message;

			Assert.Contains("passing", message);
			Assert.Contains("last drawn", message);
		}

		private static PlayerInGame Automa(GaiaProjectGame game) => game.GetPlayer(PlayerInGame.AutomaId);

		private static PlayerInGame Person(GaiaProjectGame game) => game.GetPlayer(SoloGames.PersonId);

		private static RoundBoosterType[] BoosterRow(GaiaProjectGame game) =>
			game.BoardState.RoundBoosters.AvailableRoundBooster.Select(b => b.Id).ToArray();

		// A solo game where the Automa is the current player.
		private static GaiaProjectGame AutomaToPlay(Race faction, AutomaDifficulty difficulty = AutomaDifficulty.Automa, int round = 1)
		{
			var game = SoloGames.Rounds(faction, faction == Race.Terrans ? Race.Gleens : Race.Terrans, difficulty, round);
			Person(game).Actions.TurnPassed();
			Automa(game).Actions.MustTakeMainAction();
			return game;
		}

		// A Geodens Automa with a mine on its home planet at (12, 7).
		private static GaiaProjectGame GeodensWithAMine()
		{
			var game = AutomaToPlay(Race.Geodens);
			SoloGames.Planet(game, 12, 7, PlanetType.Volcanic);
			SoloGames.Build(game, PlayerInGame.AutomaId, 12, 7, BuildingType.Mine);
			return game;
		}

		// The Automa's deck of the round is the cards given, all of them drawn.
		private static GaiaProjectGame WithEmptyDeck(GaiaProjectGame game, params int[] cards)
		{
			SoloGames.Deck(game, game.Rounds.CurrentRound, cards);
			Automa(game).Automa.Drawn = cards.Length;
			return game;
		}

		private static GaiaProjectGame Play(GaiaProjectGame game)
		{
			var action = new AutomaTurnAction { Id = 1, PlayerId = PlayerInGame.AutomaId };
			var effects = new AutomaTurnActionHandler().Handle(game, action);
			return new ActionEffectsApplier().ApplyActionEffects(action, game, effects);
		}

		private static string Log(GaiaProjectGame game, int actionId) => game.GameLogs.Last(l => l.ActionId == actionId).Message;

		[Fact]
		public void ACardTurnBuildsAndScores()
		{
			var game = GeodensWithAMine();
			SoloGames.Planet(game, 10, 9, PlanetType.Terra);
			// Card 8 (Build a mine, 3 VP) with support card 4 (range 2)
			SoloGames.Deck(game, 1, 4, 8, 1, 2);

			var newState = Play(game);

			var automa = Automa(newState);
			Assert.Equal(2, automa.State.Buildings.Mines);
			// 10 at the start, 3 from the card, 2 from the Geodens' first Terra planet
			Assert.Equal(13 + 2, automa.State.Points);
			Assert.Equal(2, automa.Automa.Drawn);
			Assert.StartsWith("plays card 8 with support card 4: ", Log(newState, 1));
			Assert.Equal(SoloGames.PersonId, newState.CurrentPlayerId);
		}

		[Fact]
		public void BuildingNextToThePersonWaitsForTheirAnswer()
		{
			var game = GeodensWithAMine();
			// Distance 2 from the Automa's mine: the person is offered the power value of its own trading station, 2
			SoloGames.Build(game, SoloGames.PersonId, 10, 9, BuildingType.TradingStation);
			Person(game).State.Resources.Power.Bowl1 = 4;
			// Card 1 upgrades the mine at (12, 7) to a trading station
			SoloGames.Deck(game, 1, 4, 1);

			var newState = Play(game);

			Assert.Equal(SoloGames.PersonId, newState.ActivePlayerId);
			Assert.Equal(PlayerInGame.AutomaId, newState.CurrentPlayerId);
			Assert.True(Automa(newState).Actions.AutoPassAfterPendingDecisions);

			var answer = new ChargePowerAction { Id = 2, PlayerId = SoloGames.PersonId, Accepted = true };
			var effects = new ChargePowerActionHandler().Handle(newState, answer);
			var answered = new ActionEffectsApplier().ApplyActionEffects(answer, newState, effects);

			Assert.Equal(SoloGames.PersonId, answered.CurrentPlayerId);
			Assert.Empty(answered.PendingDecisions);
		}

		[Fact]
		public void AfterThePersonPassedTheAutomaKeepsPlaying()
		{
			var game = GeodensWithAMine();
			Person(game).Actions.RoundPassed();
			SoloGames.Planet(game, 10, 9, PlanetType.Terra);
			SoloGames.Deck(game, 1, 4, 8, 1, 2);

			var newState = Play(game);

			Assert.Equal(2, Automa(newState).State.Buildings.Mines);
			Assert.Equal(PlayerInGame.AutomaId, newState.CurrentPlayerId);
		}

		[Fact]
		public void PassingOnAnEmptyDeck()
		{
			// Round 1's tile is PointsPerTerraformingStep2: 4 VP. The previous action card, 7, is the support card: third untaken booster.
			var game = WithEmptyDeck(AutomaToPlay(Race.Geodens), 1, 4, 8, 7);
			var oldBooster = Automa(game).State.RoundBooster.Id;
			var expectedBooster = game.BoardState.RoundBoosters.AvailableRoundBooster.Where(b => !b.IsTaken).ElementAt(2).Id;

			var newState = Play(game);

			var automa = Automa(newState);
			Assert.Equal(10 + 4, automa.State.Points);
			Assert.True(automa.HasPassed);
			Assert.Equal(1, automa.State.NextRoundTurnOrder);
			Assert.Equal(0, automa.Automa.Drawn);
			Assert.Equal(oldBooster, newState.BoardState.RoundBoosters.AvailableRoundBooster.Last().Id);
			Assert.Equal(expectedBooster, automa.State.RoundBooster.Id);
			Assert.Equal(PlayerInGame.AutomaId, newState.BoardState.RoundBoosters.AvailableRoundBooster.Single(b => b.Id == expectedBooster).PlayerId);
			Assert.Equal("passes (no card left)", Log(newState, 1));
			Assert.Equal(SoloGames.PersonId, newState.CurrentPlayerId);
		}

		[Fact]
		public void PassingOnABottomCardWithTheMark()
		{
			var game = AutomaToPlay(Race.Geodens);
			SoloGames.Deck(game, 1, 4, 8, 1, 2, 7, 5, 13);
			Automa(game).Automa.Drawn = 5;

			var newState = Play(game);

			var automa = Automa(newState);
			// The round tile's VP only: card 5's VP are not scored
			Assert.Equal(10 + 4, automa.State.Points);
			Assert.True(automa.HasPassed);
			Assert.Equal(0, automa.Automa.Drawn);
			Assert.Equal("passes (card 5 carries the pass mark)", Log(newState, 1));
		}

		[Fact]
		public void AlptraumaPassVpAreOneMore()
		{
			var game = WithEmptyDeck(AutomaToPlay(Race.Geodens, AutomaDifficulty.Alptrauma), 1, 4, 8, 7);
			var points = Automa(game).State.Points;

			var newState = Play(game);

			Assert.Equal(points + 5, Automa(newState).State.Points);
		}

		[Fact]
		public void RoundSixPassTakesNoBooster()
		{
			// Round 6's tile is PointsPerGaiaPlanet3: 2 VP
			var game = WithEmptyDeck(AutomaToPlay(Race.Geodens, round: 6), 1, 4, 8, 7);
			var points = Automa(game).State.Points;
			var booster = Automa(game).State.RoundBooster.Id;
			var row = BoosterRow(game);

			var newState = Play(game);

			var automa = Automa(newState);
			Assert.Equal(points + 2, automa.State.Points);
			Assert.True(automa.HasPassed);
			Assert.Equal(booster, automa.State.RoundBooster.Id);
			Assert.Equal(row, BoosterRow(newState));
			Assert.Equal(SoloGames.PersonId, newState.CurrentPlayerId);
		}

		[Fact]
		public void TwoPowerStepsInOneTurnDoNotThrow()
		{
			var game = AutomaToPlay(Race.Itars);
			var points = Automa(game).State.Points;
			// Card 9 is the faction action: the Itars take two Power/Q.I.C. actions
			SoloGames.Deck(game, 1, 3, 9);

			var newState = Play(game);

			var board = newState.BoardState.ResearchBoard;
			Assert.Equal(2, board.PowerActions.Count(a => !a.IsAvailable) + board.QicActions.Count(a => !a.IsAvailable));
			Assert.Equal(points + 4, Automa(newState).State.Points);
		}

		[Fact]
		public void APersonsReturnedBoosterGoesToTheEndInASoloGame()
		{
			var game = SoloGames.Rounds(Race.Geodens, Race.Terrans);
			var oldBooster = Person(game).State.RoundBooster.Id;
			var newBooster = game.BoardState.RoundBoosters.AvailableRoundBooster.First(b => !b.IsTaken).Id;
			var pass = new PassAction { Id = 1, PlayerId = SoloGames.PersonId, SelectedRoundBooster = newBooster };

			var effects = new PassActionHandler().Handle(game, pass);
			var newState = new ActionEffectsApplier().ApplyActionEffects(pass, game, effects);

			Assert.Equal(oldBooster, newState.BoardState.RoundBoosters.AvailableRoundBooster.Last().Id);
			Assert.Null(newState.BoardState.RoundBoosters.AvailableRoundBooster.Last().PlayerId);
			Assert.Equal(newBooster, Person(newState).State.RoundBooster.Id);
		}

		[Fact]
		public async Task BoosterOrderIsUnchangedBetweenPeople()
		{
			var game = await new TestGameDataProvider().GetGame("ROUNDS_GAME");
			var row = BoosterRow(game);
			var pass = new PassAction { Id = 1, PlayerId = "Player1", SelectedRoundBooster = row[2] };

			var effects = new PassActionHandler().Handle(game, pass);
			var newState = new ActionEffectsApplier().ApplyActionEffects(pass, game, effects);

			Assert.Equal(row[2], newState.GetPlayer("Player1").State.RoundBooster.Id);
			Assert.Equal(row, BoosterRow(newState));
		}

		[Fact]
		public async Task ThePersonsPassPlaysTheAutomaToTheEndOfTheRound()
		{
			var store = new SoloStore();
			var game = await store.Manager.CreateGame(SoloStore.Solo(Race.Geodens, AutomaDifficulty.Automa), SoloStore.PersonId);
			var id = game.Id;
			game = await Act(store, id, new SelectRaceAction { PlayerId = SoloStore.PersonId, PlayerUsername = "Solo", Race = Race.Terrans });
			game = await Act(store, id, PlaceMine(game));
			game = await Act(store, id, PlaceMine(game));
			game = await Act(store, id, new SelectStartingRoundBoosterAction { PlayerId = SoloStore.PersonId, PlayerUsername = "Solo", Booster = Untaken(game) });
			Assert.Equal(1, game.Rounds.CurrentRound);
			Assert.Equal(SoloStore.PersonId, game.CurrentPlayerId);
			var actionsBefore = game.Actions.Count;

			game = await Act(store, id, new PassAction { PlayerId = SoloStore.PersonId, PlayerUsername = "Solo", SelectedRoundBooster = Untaken(game) });

			Assert.Equal(2, game.Rounds.CurrentRound);
			// First to pass, first to play
			Assert.Equal(SoloStore.PersonId, game.CurrentPlayerId);
			var played = game.Actions.Skip(actionsBefore).ToList();
			Assert.Equal(ActionType.Pass, played[0].Type);
			// The Automa's card turns, then its pass
			Assert.True(played.Count > 2);
			Assert.All(played.Skip(1), a => Assert.Equal((ActionType.AutomaTurn, PlayerInGame.AutomaId), (a.Type, a.PlayerId)));
		}

		private static async Task<GaiaProjectGame> Act(SoloStore store, string id, PlayerAction action)
		{
			var result = await store.Manager.HandleAction(id, action);
			Assert.True(result.Handled, result.ErrorMessage);
			return await store.Stored(id);
		}

		// The person's starting mine: the first empty hex of its native type
		private static PlaceInitialStructureAction PlaceMine(GaiaProjectGame game)
		{
			var native = TerraformationUtils.GetRaceNativePlanetType(game.GetPlayer(SoloStore.PersonId).RaceId!.Value);
			var hex = game.BoardState.Map.Hexes.First(h => h.PlanetType == native && !h.Buildings.Any());
			return new PlaceInitialStructureAction { PlayerId = SoloStore.PersonId, PlayerUsername = "Solo", TargetHexId = hex.Id };
		}

		private static RoundBoosterType Untaken(GaiaProjectGame game) =>
			game.BoardState.RoundBoosters.AvailableRoundBooster.First(b => !b.IsTaken).Id;
	}
}
