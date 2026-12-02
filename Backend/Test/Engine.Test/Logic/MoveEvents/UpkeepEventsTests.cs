using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Engine.Test.Logic.Automa;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Board;
using GaiaProject.Engine.Model.Players;
using Xunit;

namespace Engine.Test.Logic.MoveEvents
{
	[Collection(SoloCreationCollection.Name)]
	public class UpkeepEventsTests : IDisposable
	{
		private readonly TextWriter _console = Console.Out;
		private readonly SoloStore _store = new SoloStore();

		public UpkeepEventsTests()
		{
			Console.SetOut(TextWriter.Null);
		}

		public void Dispose()
		{
			Console.SetOut(_console);
		}

		[Fact]
		public async Task IncomeIsRecordedOnTheIncomePhase()
		{
			var id = await Create(Race.Geodens);

			var game = await new ScriptedPerson(_store, id, Race.Terrans).PlayUntil(g => g.Rounds?.CurrentRound == 2);

			var income = game.GameLogs.Last(l => l.Message == "Income Phase");
			Assert.Contains(income.Events, e => e.Kind == MoveEventKind.ResourceChanged && e.PlayerId == SoloStore.PersonId);
			Assert.DoesNotContain(income.Events, e => e.PlayerId == PlayerInGame.AutomaId);
		}

		[Fact]
		public async Task TheGaiaPhaseTurnsPlanetsAndReturnsPower()
		{
			var id = await RoundOne(Race.Geodens, Race.Ambas);
			Hex transdim = null;
			_store.Mutate(id, game =>
			{
				var person = game.GetPlayer(SoloStore.PersonId);
				transdim = game.BoardState.Map.Hexes.First(h => h.PlanetType == null && h.Buildings.Count == 0);
				transdim.PlanetType = PlanetType.Transdim;
				transdim.WasGaiaformed = false;
				transdim.Buildings.Add(Building.Factory.Create(BuildingType.Gaiaformer, person, transdim.Id, PlanetType.Transdim));
				person.State.Resources.Power.GaiaArea = 2;
			});

			var game = await new ScriptedPerson(_store, id, Race.Ambas).PlayUntil(g => g.Rounds.CurrentRound == 2);

			var gaia = game.GameLogs.Last(l => l.Message == "Gaia Phase");
			Assert.Contains(gaia.Events, e => e.Kind == MoveEventKind.PlanetTurnedGaia && e.HexId == transdim.Id);
			Assert.Contains(gaia.Events, e => e.Kind == MoveEventKind.PowerMoved
				&& e.Amount == 2
				&& e.From == PowerPools.BrainstoneLocation.GaiaArea
				&& e.To == PowerPools.BrainstoneLocation.Bowl1
				&& e.PlayerId == SoloStore.PersonId);
		}

		[Fact]
		public async Task TheEndOfARoundIsRecordedOnTheMoveThatEndedIt()
		{
			var id = await Create(Race.Geodens);

			var game = await new ScriptedPerson(_store, id, Race.Terrans).PlayUntil(g => g.Rounds?.CurrentRound == 2);

			var income = game.GameLogs.FindLastIndex(l => l.Message == "Income Phase");
			var move = game.GameLogs.Take(income).Last(l => l.ActionId.HasValue);
			Assert.Contains(move.Events, e => e.Kind == MoveEventKind.ActionSpacesReset);
		}

		[Fact]
		public async Task FinalScoringIsRecordedOnTheFinalScoring()
		{
			var id = await Create(Race.Geodens);

			var game = await new ScriptedPerson(_store, id, Race.Terrans).PlayToTheEnd();

			// Each step's card carries its own events: the cards follow the title
			var title = game.GameLogs.FindIndex(l => l.Message == "Final Scoring");
			var points = game.GameLogs.Skip(title + 1)
				.SelectMany(card => card.Events ?? new List<MoveEvent>())
				.Where(e => e.Kind == MoveEventKind.ResourceChanged && e.Resource == MoveResource.Points)
				.ToList();
			Assert.Contains(points, e => e.PlayerId == SoloStore.PersonId);
			Assert.Contains(points, e => e.PlayerId == PlayerInGame.AutomaId);
			Assert.All(points, e => Assert.False(string.IsNullOrEmpty(e.Source)));
		}

		[Fact]
		public async Task TheLeftoverPowerBurnedAtTheEndIsRecorded()
		{
			var id = await Create(Race.Geodens);
			var person = new ScriptedPerson(_store, id, Race.Terrans);
			await person.PlayUntil(g => g.Rounds?.CurrentRound == 6);
			_store.Mutate(id, game =>
			{
				var power = game.GetPlayer(SoloStore.PersonId).State.Resources.Power;
				power.Bowl2 += 5;
			});

			var game = await person.PlayToTheEnd();

			var scoring = game.GameLogs.Single(l => l.Message == "Remaining resources");
			var burns = scoring.Events.Where(e => e.Kind == MoveEventKind.PowerMoved && e.PlayerId == SoloStore.PersonId && e.Source == "burn").ToList();
			var toBowl3 = Assert.Single(burns, e => e.To == PowerPools.BrainstoneLocation.Bowl3);
			var removed = Assert.Single(burns, e => e.To == PowerPools.BrainstoneLocation.Removed);
			Assert.Equal(PowerPools.BrainstoneLocation.Bowl2, toBowl3.From);
			Assert.True(toBowl3.Amount >= 1);
			Assert.Equal(toBowl3.Amount, removed.Amount);
			Assert.DoesNotContain(scoring.Events, e => e.Kind == MoveEventKind.PowerMoved && e.PlayerId == PlayerInGame.AutomaId);
		}

		[Theory]
		[InlineData(Race.Terrans, AutomaDifficulty.Automalein, Race.Geodens)]
		[InlineData(Race.Taklons, AutomaDifficulty.Automa, Race.Lantids)]
		public async Task EveryMoveOfAWholeSoloGameRecordsEvents(Race automa, AutomaDifficulty difficulty, Race personRace)
		{
			var id = await Create(automa, difficulty);
			var person = new ScriptedPerson(_store, id, personRace);

			var game = await person.PlayToTheEnd();

			// The catch-all for the decision handlers not tested one by one: an auction bid and a declined charge change nothing on screen
			var withoutEvents = person.Requests
				.Select(r => r.Sent)
				.Where(a => a is BidForRaceAction || a is ChargePowerAction { Accepted: false })
				.Select(a => a.Id)
				.ToHashSet();
			// A move's gain and cost sub-logs carry its id but no events: only decisions are checked among the sub-logs
			var logs = game.GameLogs
				.Where(l => l.ActionId.HasValue)
				.Concat(game.GameLogs.SelectMany(l => l.SubLogs ?? new List<GameLog>()).Where(sl => sl.IsDecision))
				.Where(l => !withoutEvents.Contains(l.ActionId!.Value))
				.ToList();
			Assert.NotEmpty(logs);
			Assert.All(logs, l => Assert.True(l.Events?.Count > 0, $"Action {l.ActionId} ({l.Message}) recorded no event."));
		}

		private async Task<string> Create(Race automa, AutomaDifficulty difficulty = AutomaDifficulty.Automa)
		{
			var game = await _store.Manager.CreateGame(SoloStore.Solo(automa, difficulty), SoloStore.PersonId);
			return game.Id;
		}

		// A game played to the start of round 1, the person current
		private async Task<string> RoundOne(Race automa, Race person)
		{
			var id = await Create(automa);
			var game = await new ScriptedPerson(_store, id, person).PlayUntil(g => g.CurrentPhaseId == GamePhase.Rounds);
			Assert.Equal((1, SoloStore.PersonId), (game.Rounds.CurrentRound, game.CurrentPlayerId));
			return id;
		}
	}
}
