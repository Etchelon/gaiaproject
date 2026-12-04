using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Automa;
using GaiaProject.Engine.Logic.Board.Map;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Decisions;
using Xunit;

namespace Engine.Test.Logic.Automa
{
	/// <summary>
	/// Plays the person of a stored solo game, one action per request: it answers every decision, accepting the power
	/// it is offered, and otherwise passes (or, when asked to, first builds next to the Automa). After every request it
	/// checks what must hold whatever the Automa does, and fails the test on a broken rule.
	/// </summary>
	public class ScriptedPerson
	{
		private const int MaxRequestsUntil = 400;
		private const string Username = "Solo";

		private readonly SoloStore _store;
		private readonly string _gameId;
		private readonly Race _race;
		private readonly bool _buildNextToTheAutoma;
		private readonly List<(PlayerAction Sent, GaiaProjectGame After)> _requests = new();
		private int _sent;
		public ScriptedPerson(SoloStore store, string gameId, Race race, bool buildNextToTheAutoma = false)
		{
			_store = store;
			_gameId = gameId;
			_race = race;
			_buildNextToTheAutoma = buildNextToTheAutoma;
		}

		/// <summary>The requests the game accepted, in order, each with the stored game it left.</summary>
		public IReadOnlyList<(PlayerAction Sent, GaiaProjectGame After)> Requests => _requests;

		public Task<GaiaProjectGame> PlayToTheEnd(int maxRequests = 400) => Play(game => game.Ended != null, maxRequests);

		public Task<GaiaProjectGame> PlayUntil(Func<GaiaProjectGame, bool> stop) => Play(stop, MaxRequestsUntil);

		private async Task<GaiaProjectGame> Play(Func<GaiaProjectGame, bool> stop, int maxRequests)
		{
			var game = await _store.Stored(_gameId);
			while (!stop(game))
			{
				Assert.True(game.Ended == null, "The game ended before the point the test plays to.");
				Assert.True(_sent < maxRequests, $"The game did not get there in {maxRequests} requests.");
				game = await Move(game);
			}
			return game;
		}

		private async Task<GaiaProjectGame> Move(GaiaProjectGame game)
		{
			var person = game.GetPlayer(SoloStore.PersonId);
			if (person.Actions.PendingDecision != null)
			{
				return await Send(Answer(person.Actions.PendingDecision));
			}
			if (game.CurrentPhaseId == GamePhase.Setup)
			{
				return await Send(SetupAction(game, person));
			}
			Assert.True(person.Actions.PossibleActions.Count == 0 && !person.Actions.HasPerformedMainAction,
				$"The person was expected to take a main action, not {string.Join(", ", person.Actions.PossibleActions)}.");

			var target = _buildNextToTheAutoma ? HexNextToTheAutoma(game, person) : null;
			if (target != null)
			{
				var build = new ColonizePlanetAction { TargetHexId = target, AndPass = true };
				var (handled, after) = await TrySend(build);
				if (handled)
				{
					return after;
				}
			}
			return await Send(Pass(game));
		}

		private PlayerAction SetupAction(GaiaProjectGame game, PlayerInGame person)
		{
			var expected = person.Actions.PossibleActions.Single();
			switch (expected)
			{
				case ActionType.SelectRace:
					return new SelectRaceAction { Race = _race };
				case ActionType.PlaceInitialStructure:
					var startingType = StartingPlacement.StartingPlanetType(_race);
					var hex = game.BoardState.Map.Hexes.First(h => h.PlanetType == startingType && !h.Buildings.Any());
					return new PlaceInitialStructureAction { TargetHexId = hex.Id };
				case ActionType.SelectStartingRoundBooster:
					return new SelectStartingRoundBoosterAction { Booster = UntakenBooster(game) };
				default:
					Assert.Fail($"The scripted person does not take the setup action {expected}.");
					return null;
			}
		}

		private static PlayerAction Answer(PendingDecision decision)
		{
			switch (decision)
			{
				case ChargePowerDecision:
					return new ChargePowerAction { Accepted = true };
				case TaklonsLeechDecision:
					return new TaklonsLeechAction { Accepted = true, ChargeFirstThenToken = true };
				case SortIncomesDecision sort:
					var count = sort.PowerIncomes.Count + sort.PowerTokenIncomes.Count;
					return new SortIncomesAction { SortedIncomes = Enumerable.Range(0, count).ToList() };
				case ChooseTinkeringTileDecision choose:
					return new ChooseTinkeringTileAction { Tile = choose.Tiles.First() };
				default:
					Assert.Fail($"The scripted person does not answer the decision {decision.Type}.");
					return null;
			}
		}

		private static PassAction Pass(GaiaProjectGame game) => new()
		{
			SelectedRoundBooster = game.Rounds.CurrentRound < GaiaProjectGame.LastRound ? UntakenBooster(game) : null
		};

		private static RoundBoosterType UntakenBooster(GaiaProjectGame game) =>
			game.BoardState.RoundBoosters.AvailableRoundBooster.First(b => !b.IsTaken).Id;

		// The first hex the person can colonize without Q.I.C. within 2 of an Automa building. Transdim planets are left out:
		// a mine on one needs a gaiaformer, and the Engine fails on such a request instead of refusing it.
		private static string HexNextToTheAutoma(GaiaProjectGame game, PlayerInGame person)
		{
			var automaHexes = game.BoardState.Map.Hexes
				.Where(h => h.Buildings.Any(b => b.PlayerId == PlayerInGame.AutomaId))
				.ToList();
			return new MapService(game.BoardState.Map)
				.GetHexesColonizableBy(person)
				.Where(o => o.requiredQics == 0 && o.hex.PlanetType != PlanetType.Transdim)
				.Select(o => o.hex)
				.FirstOrDefault(h => automaHexes.Any(a => AutomaSelection.Distance(a, h) <= 2))
				?.Id;
		}

		private async Task<GaiaProjectGame> Send(PlayerAction action)
		{
			var (handled, after) = await TrySend(action);
			Assert.True(handled, $"The person's {action.Type} was refused.");
			return after;
		}

		private async Task<(bool Handled, GaiaProjectGame After)> TrySend(PlayerAction action)
		{
			action.PlayerId = SoloStore.PersonId;
			action.PlayerUsername = Username;
			++_sent;
			var result = await _store.Manager.HandleAction(_gameId, action);
			var after = await _store.Stored(_gameId);
			CheckInvariants(after);
			if (result.Handled)
			{
				_requests.Add((action, after));
			}
			return (result.Handled, after);
		}

		private static void CheckInvariants(GaiaProjectGame game)
		{
			if (game.Ended == null)
			{
				Assert.Equal(SoloStore.PersonId, game.ActivePlayerId);
			}

			var automa = game.GetPlayer(PlayerInGame.AutomaId);
			var resources = automa.State.Resources;
			var power = resources.Power;
			Assert.Equal((0, 0, 0, 0), (resources.Credits, resources.Ores, resources.Knowledge, resources.Qic));
			Assert.Equal((0, 0, 0, 0), (power.Bowl1, power.Bowl2, power.Bowl3, power.GaiaArea));
			Assert.Empty(automa.State.StandardTechnologyTiles);
			Assert.Empty(automa.State.AdvancedTechnologyTiles);
			Assert.Empty(automa.State.Federations);
			Assert.Empty(automa.State.FederationTokens);
			Assert.Null(automa.Actions.PendingDecision);

			var automaLines = game.GameLogs.SelectMany(WithSubLogs).Where(l => l.PlayerId == PlayerInGame.AutomaId).ToList();
			Assert.DoesNotContain(automaLines, l => l.Message?.Contains("leftover resources") == true);
			// An income or Gaia phase that reached the Automa would log its gains with no action id
			var beforeFinalScoring = game.GameLogs
				.TakeWhile(l => !(l.IsSystem && l.Message == "Final Scoring"))
				.SelectMany(WithSubLogs);
			Assert.DoesNotContain(beforeFinalScoring, l => l.PlayerId == PlayerInGame.AutomaId && l.ActionId == null);
		}

		private static IEnumerable<GameLog> WithSubLogs(GameLog log) =>
			new[] { log }.Concat(log.SubLogs ?? Enumerable.Empty<GameLog>());
	}
}
