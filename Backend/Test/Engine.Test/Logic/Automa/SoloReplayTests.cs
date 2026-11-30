using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using GaiaProject.Engine.DataAccess;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model;
using Xunit;

namespace Engine.Test.Logic.Automa
{
	[Collection(SoloCreationCollection.Name)]
	public class SoloReplayTests : IDisposable
	{
		private readonly TextWriter _console = Console.Out;
		private readonly SoloStore _store = new SoloStore();

		public SoloReplayTests()
		{
			Console.SetOut(TextWriter.Null);
		}

		public void Dispose()
		{
			Console.SetOut(_console);
		}

		[Fact]
		public async Task RollbackGivesTheStateItHadThere()
		{
			var (id, person) = await PlayToRoundThree();
			var final = await _store.Stored(id);

			var rolledBackTo = RollbackPoints(person, final);
			Assert.NotEmpty(rolledBackTo);
			foreach (var k in rolledBackTo)
			{
				var rolledBack = await _store.Manager.GetGameAtAction(id, LastActionId(person.Requests[k].After));
				Assert.Equal(Normalized(person.Requests[k].After), Normalized(rolledBack));
			}
		}

		[Fact]
		public async Task PlayingOnFromARollbackGivesTheSameAutomaTurns()
		{
			var (id, person) = await PlayToRoundThree();
			var first = await _store.Stored(id);
			var points = RollbackPoints(person, first);

			foreach (var k in new[] { points[points.Count / 4], points[points.Count / 2], points[3 * points.Count / 4] })
			{
				await _store.Manager.GetGameAtAction(id, LastActionId(person.Requests[k].After), persist: true);
				foreach (var (sent, _) in person.Requests.Skip(k + 1))
				{
					var again = sent.Clone();
					again.Id = 0;
					var result = await _store.Manager.HandleAction(id, again);
					Assert.True(result.Handled, result.ErrorMessage);
				}

				var replayed = await _store.Stored(id);
				Assert.Equal(first.Actions.Select(a => (a.Id, a.Type, a.PlayerId)), replayed.Actions.Select(a => (a.Id, a.Type, a.PlayerId)));
				Assert.Equal(Normalized(first), Normalized(replayed));
			}
		}

		[Fact]
		public async Task RollbackToAnAutomaActionEndsOnThePersonsTurn()
		{
			var (id, person) = await PlayToRoundThree();
			// A request the Automa answered with several actions in a row: the person passing the round
			var (sent, after) = person.Requests.First(r => r.After.Actions.Count(a => a.Id > r.Sent.Id && a.Type == ActionType.AutomaTurn) >= 2);
			var automaTurn = after.Actions.First(a => a.Id > sent.Id && a.Type == ActionType.AutomaTurn);

			var rolledBack = await _store.Manager.GetGameAtAction(id, automaTurn.Id);

			Assert.Equal(SoloStore.PersonId, rolledBack.ActivePlayerId);
			Assert.Equal(Normalized(after), Normalized(rolledBack));
		}

		// A Geodens Automa game played by a person who builds next to it, until round 3 begins
		private async Task<(string Id, ScriptedPerson Person)> PlayToRoundThree()
		{
			var game = await _store.Manager.CreateGame(SoloStore.Solo(Race.Geodens, AutomaDifficulty.Automa), SoloStore.PersonId);
			var person = new ScriptedPerson(_store, game.Id, Race.Terrans, buildNextToTheAutoma: true);
			await person.PlayUntil(g => g.CurrentPhaseId == GamePhase.Rounds && g.Rounds.CurrentRound == 3);
			return (game.Id, person);
		}

		private static int LastActionId(GaiaProjectGame game) => game.Actions.Max(a => a.Id);

		// The requests a rollback can return to: the stored action after them is not one that a rollback plays along
		private static List<int> RollbackPoints(ScriptedPerson person, GaiaProjectGame final) =>
			Enumerable.Range(0, person.Requests.Count)
				.Where(k =>
				{
					var next = final.Actions.FirstOrDefault(a => a.Id == LastActionId(person.Requests[k].After) + 1);
					return next?.Type is not (ActionType.PassTurn or ActionType.Conversions);
				})
				.ToList();

		// The stored document, without what differs for reasons that are not the Automa's: the setup line that a
		// rebuilt game never has, and the time each line was logged
		private static string Normalized(GaiaProjectGame game)
		{
			var copy = GameDocumentSerializer.FromJson<GaiaProjectGame>(GameDocumentSerializer.ToJson(game));
			copy.GameLogs = copy.GameLogs.SkipWhile(l => l.ActionId == null).ToList();
			ClearTimestamps(copy.GameLogs);
			return GameDocumentSerializer.ToJson(copy);
		}

		private static void ClearTimestamps(IEnumerable<GameLog> logs)
		{
			foreach (var log in logs)
			{
				log.Timestamp = default;
				ClearTimestamps(log.SubLogs ?? new List<GameLog>());
			}
		}
	}
}
