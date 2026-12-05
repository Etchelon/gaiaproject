using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using GaiaProject.Engine.Commands;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Automa;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Board;
using GaiaProject.Engine.Model.Decisions;
using GaiaProject.Engine.Model.Players;
using Xunit;

namespace Engine.Test.Logic.Automa
{
	[Collection(SoloCreationCollection.Name)]
	public class SoloGameTests : IDisposable
	{
		private readonly TextWriter _console = Console.Out;
		private readonly SoloStore _store = new SoloStore();

		public SoloGameTests()
		{
			Console.SetOut(TextWriter.Null);
		}

		public void Dispose()
		{
			Console.SetOut(_console);
		}

		[Theory]
		[InlineData(Race.Terrans, AutomaDifficulty.Automalein, Race.Geodens)]
		[InlineData(Race.Geodens, AutomaDifficulty.Automa, Race.Terrans)]
		[InlineData(Race.HadschHallas, AutomaDifficulty.Automaechtig, Race.Gleens)]
		[InlineData(Race.Xenos, AutomaDifficulty.Ultoma, Race.Ambas)]
		[InlineData(Race.Itars, AutomaDifficulty.Alptrauma, Race.Bescods)]
		[InlineData(Race.Taklons, AutomaDifficulty.Automa, Race.Lantids)]
		[InlineData(Race.Firaks, AutomaDifficulty.Ultoma, Race.HadschHallas)]
		public async Task EachFactionPlaysAWholeGame(Race automa, AutomaDifficulty difficulty, Race person)
		{
			var id = await Create(automa, difficulty);

			var game = await new ScriptedPerson(_store, id, person).PlayToTheEnd();

			Assert.NotNull(game.Ended);
			Assert.Equal(6, game.Rounds.CurrentRound);
			Assert.All(game.Players, p => Assert.NotNull(p.Placement));
			Assert.Contains(game.GameLogs, l => l.Message == "Final Scoring");
		}

		[Theory]
		// Each of the Lost Fleet's final scoring tiles in both slots at least once, each level at least once
		[InlineData(Race.Terrans, AutomaDifficulty.Automalein, Race.Geodens, FinalScoringTileType.Asteroids, FinalScoringTileType.InstituteToAcademyDistance)]
		[InlineData(Race.Geodens, AutomaDifficulty.Automa, Race.Terrans, FinalScoringTileType.DeepSpaceSectors, FinalScoringTileType.InstituteToAcademyDistance)]
		[InlineData(Race.HadschHallas, AutomaDifficulty.Automaechtig, Race.Gleens, FinalScoringTileType.Asteroids, FinalScoringTileType.DeepSpaceSectors)]
		[InlineData(Race.Xenos, AutomaDifficulty.Ultoma, Race.Ambas, FinalScoringTileType.InstituteToAcademyDistance, FinalScoringTileType.Asteroids)]
		[InlineData(Race.Itars, AutomaDifficulty.Alptrauma, Race.Bescods, FinalScoringTileType.DeepSpaceSectors, FinalScoringTileType.Asteroids)]
		[InlineData(Race.Taklons, AutomaDifficulty.Automa, Race.Lantids, FinalScoringTileType.InstituteToAcademyDistance, FinalScoringTileType.DeepSpaceSectors)]
		[InlineData(Race.Firaks, AutomaDifficulty.Ultoma, Race.HadschHallas, FinalScoringTileType.Asteroids, FinalScoringTileType.InstituteToAcademyDistance)]
		public async Task EachFactionPlaysAWholeLostFleetGameWithTheNewFinalTiles(Race automa, AutomaDifficulty difficulty, Race person, FinalScoringTileType top, FinalScoringTileType bottom)
		{
			var command = SoloStore.Solo(automa, difficulty);
			command.Options.Expansion = Expansion.LostFleet;
			command.Setup = new DictatedSetup { FinalScoringTiles = new[] { top, bottom } };
			var created = await _store.Manager.CreateGame(command, SoloStore.PersonId);
			// LF p.12: the Automa's starting VP by level in a Lost Fleet game
			var startingVp = difficulty switch
			{
				AutomaDifficulty.Automalein => 0,
				AutomaDifficulty.Automa => 15,
				AutomaDifficulty.Automaechtig => 20,
				AutomaDifficulty.Ultoma => 25,
				AutomaDifficulty.Alptrauma => 10,
				_ => throw new ArgumentOutOfRangeException(nameof(difficulty), difficulty, "A level LF p.12 does not list")
			};
			Assert.Equal(startingVp, Automa(created).State.Points);
			Assert.Equal((top, bottom), (created.BoardState.ScoringBoard.FinalScoring1.Id, created.BoardState.ScoringBoard.FinalScoring2.Id));

			var game = await new ScriptedPerson(_store, created.Id, person).PlayToTheEnd();

			Assert.NotNull(game.Ended);
			Assert.Equal(6, game.Rounds.CurrentRound);
			Assert.All(game.Players, p => Assert.NotNull(p.Placement));
			Assert.Contains(game.GameLogs, l => l.Message == "Final Scoring");
			// Both new tiles were scored: each one's card holds a row for the person and one for the Automa
			foreach (var (slot, tile) in new[] { (1, top), (2, bottom) })
			{
				var card = Assert.Single(game.GameLogs, l => l.Message == $"Objective {slot}: {tile.ToDescription()}");
				Assert.All(game.Players, p => Assert.Contains(card.SubLogs, row => row.PlayerId == p.Id));
			}
			// The Automa pays no VP for anything, so it ends with at least its starting VP
			Assert.True(Automa(game).State.Points >= startingVp, $"The Automa ended with {Automa(game).State.Points} VP, below its starting {startingVp}");
		}

		[Fact]
		public async Task ThePersonBuildsNextToTheAutoma()
		{
			// Whether the two meet depends on the board: about one game in five has the person build next to the Automa and
			// the Automa build next to the person. New games are played, each one to its end, until one does both.
			const int maxGames = 100;
			for (var i = 0; i < maxGames; i++)
			{
				var id = await Create(Race.Taklons);
				// Itars decide even on 1 power: other races with only mines are charged it for free
				var person = new ScriptedPerson(_store, id, Race.Itars, buildNextToTheAutoma: true);

				var game = await person.PlayToTheEnd();

				Assert.NotNull(game.Ended);
				var built = person.Requests.Any(r => r.Sent is ColonizePlanetAction);
				var charged = person.Requests.Any(r => r.Sent is ChargePowerAction);
				if (built && charged)
				{
					return;
				}
			}
			Assert.Fail($"In {maxGames} games the person never both built next to the Automa and was charged power by its build.");
		}

		[Fact]
		public async Task APersonPlayingIvits()
		{
			var id = await Create(Race.Geodens);

			var game = await new ScriptedPerson(_store, id, Race.Ivits).PlayToTheEnd();

			Assert.NotNull(game.Ended);
		}

		[Fact]
		public async Task ALeechAfterAnAutomaBuildPlaysNoSecondAutomaTurn()
		{
			var id = await RoundOne(Race.Geodens, Race.Taklons);
			Hex planetE = null;
			Hex planetF = null;
			_store.Mutate(id, game =>
			{
				planetE = OnlyPlanetInReach(game);
				var institute = game.BoardState.Map.Hexes.First(h => h.Buildings.Count == 0 && AutomaSelection.Distance(h, planetE) == 2);
				SoloGames.Build(game, SoloStore.PersonId, institute.Row, institute.Column, BuildingType.PlanetaryInstitute);
				var state = Person(game).State;
				// All power in bowl 3: nothing to charge before the token, so the Taklons choose how to charge
				state.Resources.Power.Bowl1 = 0;
				state.Resources.Power.Bowl2 = 0;
				state.Resources.Power.Bowl3 = 5;
				state.Resources.Power.Brainstone = PowerPools.BrainstoneLocation.Bowl3;
				planetF = PlanetToColonize(game, PlanetType.Swamp, planetE);
				// Support card 4: range 2; action card 8: Build a mine
				StartDeck(game, 4, 8);
			});

			var colonize = new ColonizePlanetAction { PlayerId = SoloStore.PersonId, PlayerUsername = "Solo", TargetHexId = planetF.Id, AndPass = true };
			var game = await Act(id, colonize);

			Assert.Single(ActionsAfter(game, colonize), a => a.Type == ActionType.AutomaTurn);
			Assert.Contains(HexWithId(game, planetE.Id).Buildings, b => b.PlayerId == PlayerInGame.AutomaId && b.Type == BuildingType.Mine);
			Assert.Equal(SoloStore.PersonId, game.ActivePlayerId);
			Assert.IsType<TaklonsLeechDecision>(Person(game).Actions.PendingDecision);

			var leech = new TaklonsLeechAction { PlayerId = SoloStore.PersonId, PlayerUsername = "Solo", Accepted = true, ChargeFirstThenToken = true };
			game = await Act(id, leech);

			Assert.Empty(ActionsAfter(game, leech));
			Assert.Equal(SoloStore.PersonId, game.CurrentPlayerId);
		}

		[Fact]
		public async Task AChargeAfterThePersonPassedGivesTheTurnBackToTheAutoma()
		{
			var id = await RoundOne(Race.Geodens, Race.Terrans);
			Hex planetE = null;
			_store.Mutate(id, game =>
			{
				planetE = OnlyPlanetInReach(game);
				var station = game.BoardState.Map.Hexes.First(h => h.Buildings.Count == 0 && AutomaSelection.Distance(h, planetE) == 2);
				SoloGames.Build(game, SoloStore.PersonId, station.Row, station.Column, BuildingType.TradingStation);
				// Power to charge even after the next round's income
				Person(game).State.Resources.Power.Bowl1 = 4;
				Person(game).State.Resources.Power.Bowl2 = 0;
				// Support card 4: range 2; action card 8: Build a mine. Nothing after them: the Automa's next turn passes.
				SoloGames.Deck(game, 1, 4, 8);
				Automa(game).Automa.Drawn = 0;
			});

			var pass = new PassAction { PlayerId = SoloStore.PersonId, PlayerUsername = "Solo", SelectedRoundBooster = UntakenBooster(await _store.Stored(id)) };
			var game = await Act(id, pass);

			Assert.Single(ActionsAfter(game, pass), a => a.Type == ActionType.AutomaTurn);
			Assert.Contains(HexWithId(game, planetE.Id).Buildings, b => b.PlayerId == PlayerInGame.AutomaId && b.Type == BuildingType.Mine);
			Assert.True(Person(game).HasPassed);
			Assert.Equal(PlayerInGame.AutomaId, game.CurrentPlayerId);
			Assert.Equal(SoloStore.PersonId, game.ActivePlayerId);
			Assert.IsType<ChargePowerDecision>(Person(game).Actions.PendingDecision);

			var charge = new ChargePowerAction { PlayerId = SoloStore.PersonId, PlayerUsername = "Solo", Accepted = true };
			game = await Act(id, charge);

			// The Automa, the only player still in the round, plays on: its pass ends the round
			var automaTurns = ActionsAfter(game, charge);
			Assert.NotEmpty(automaTurns);
			Assert.All(automaTurns, a => Assert.Equal((ActionType.AutomaTurn, PlayerInGame.AutomaId), (a.Type, a.PlayerId)));
			Assert.Null(game.Ended);
			Assert.Equal(2, game.Rounds.CurrentRound);
			Assert.Equal(SoloStore.PersonId, game.ActivePlayerId);
		}

		[Fact]
		public async Task TheAutomaOpensARoundAndTheGamePlaysOn()
		{
			var id = await RoundOne(Race.Geodens, Race.Terrans);
			Hex planet = null;
			_store.Mutate(id, game =>
			{
				planet = PlanetToColonize(game, PlanetType.Terra);
				// Every card of round 1 is drawn: the Automa's next turn passes
				var automa = Automa(game).Automa;
				automa.Drawn = automa.Decks[0].Cards.Count;
			});

			// The person ends the turn without passing the round: the Automa passes before the person does
			var colonize = new ColonizePlanetAction { PlayerId = SoloStore.PersonId, PlayerUsername = "Solo", TargetHexId = planet.Id, AndPass = true };
			var game = await Act(id, colonize);

			Assert.Single(ActionsAfter(game, colonize), a => a.Type == ActionType.AutomaTurn);
			Assert.True(Automa(game).HasPassed);
			Assert.False(Person(game).HasPassed);
			Assert.Equal(1, game.Rounds.CurrentRound);
			Assert.Equal(SoloStore.PersonId, game.ActivePlayerId);

			var pass = new PassAction { PlayerId = SoloStore.PersonId, PlayerUsername = "Solo", SelectedRoundBooster = UntakenBooster(game) };
			game = await Act(id, pass);

			// Round 2 opens with the Automa, who passed first: the loop plays its card turn, the person is active again
			Assert.Equal(2, game.Rounds.CurrentRound);
			var automaTurns = ActionsAfter(game, pass);
			Assert.Single(automaTurns);
			Assert.Equal((ActionType.AutomaTurn, PlayerInGame.AutomaId), (automaTurns[0].Type, automaTurns[0].PlayerId));
			Assert.Contains(game.GameLogs, l => l.Message.Contains("plays card"));
			Assert.Equal(2, Automa(game).Automa.Drawn);
			Assert.Equal(SoloStore.PersonId, game.ActivePlayerId);
			Assert.Null(game.Ended);

			game = await new ScriptedPerson(_store, id, Race.Terrans).PlayToTheEnd();

			Assert.NotNull(game.Ended);
			Assert.Equal(6, game.Rounds.CurrentRound);
			Assert.All(game.Players, p => Assert.NotNull(p.Placement));
		}

		[Theory]
		// Itars: support card 5, then card 9, the faction action: two Power/Q.I.C. actions
		[InlineData(Race.Itars, 5, 9)]
		// Xenos: support card 3, then card 5, a Power/Q.I.C. action the Xenos take twice
		[InlineData(Race.Xenos, 3, 5)]
		public async Task ItarsAndXenosTakeTwoStepsOfOneKind(Race faction, int support, int action)
		{
			var id = await RoundOne(faction, Race.Terrans);
			Hex planet = null;
			_store.Mutate(id, game =>
			{
				planet = PlanetToColonize(game, PlanetType.Terra);
				StartDeck(game, support, action);
			});
			var before = TakenPowerSpaces(await _store.Stored(id));

			// A build that ends the person's turn without passing the round: the Automa plays one turn
			var colonize = new ColonizePlanetAction { PlayerId = SoloStore.PersonId, PlayerUsername = "Solo", TargetHexId = planet.Id, AndPass = true };
			var game = await Act(id, colonize);

			Assert.Single(ActionsAfter(game, colonize), a => a.Type == ActionType.AutomaTurn);
			Assert.Equal(before + 2, TakenPowerSpaces(game));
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

		private async Task<GaiaProjectGame> Act(string id, PlayerAction action)
		{
			var result = await _store.Manager.HandleAction(id, action);
			Assert.True(result.Handled, result.ErrorMessage);
			return await _store.Stored(id);
		}

		private static PlayerInGame Automa(GaiaProjectGame game) => game.GetPlayer(PlayerInGame.AutomaId);

		private static PlayerInGame Person(GaiaProjectGame game) => game.GetPlayer(SoloStore.PersonId);

		private static Hex HexWithId(GaiaProjectGame game, string id) => game.BoardState.Map.Hexes.Single(h => h.Id == id);

		// The actions stored after the one the person sent (whose id the request filled in)
		private static PlayerAction[] ActionsAfter(GaiaProjectGame game, PlayerAction sent) =>
			game.Actions.Where(a => a.Id > sent.Id).ToArray();

		private static RoundBoosterType UntakenBooster(GaiaProjectGame game) =>
			game.BoardState.RoundBoosters.AvailableRoundBooster.First(b => !b.IsTaken).Id;

		private static int TakenPowerSpaces(GaiaProjectGame game)
		{
			var board = game.BoardState.ResearchBoard;
			return board.PowerActions.Count(a => !a.IsAvailable) + board.QicActions.Count(a => !a.IsAvailable);
		}

		// Round 1's deck starts with the cards given, none drawn; the deck keeps its size
		private static void StartDeck(GaiaProjectGame game, params int[] cards)
		{
			var automa = Automa(game).Automa;
			var deck = automa.Decks[0].Cards;
			automa.Decks[0].Cards = cards.Concat(deck.Where(c => !cards.Contains(c))).Take(deck.Count).ToList();
			automa.Drawn = 0;
		}

		// An empty planet within 2 of an Automa mine, made the only empty planet within 2 of any Automa planet
		private static Hex OnlyPlanetInReach(GaiaProjectGame game)
		{
			var hexes = game.BoardState.Map.Hexes;
			var automaPlanets = hexes.Where(h => h.Buildings.Any(b => b.PlayerId == PlayerInGame.AutomaId)).ToList();
			bool InReach(Hex h) => h.PlanetType.HasValue && h.Buildings.Count == 0 && automaPlanets.Any(a => AutomaSelection.Distance(a, h) <= 2);
			var planet = hexes.First(h => InReach(h) && h.PlanetType is not (PlanetType.Gaia or PlanetType.Transdim));
			hexes.Where(h => h != planet && InReach(h)).ToList().ForEach(h => h.PlanetType = null);
			return planet;
		}

		// An empty planet of the type given that the person reaches with no Q.I.C., and the resources to build a mine on it
		private static Hex PlanetToColonize(GaiaProjectGame game, PlanetType type, Hex except = null)
		{
			var person = Person(game);
			var hexes = game.BoardState.Map.Hexes;
			var personPlanets = hexes.Where(h => h.Buildings.Any(b => b.PlayerId == SoloStore.PersonId)).ToList();
			var planet = hexes.First(h => h != except && h.Buildings.Count == 0
				&& personPlanets.Any(p => AutomaSelection.Distance(p, h) <= person.State.NavigationRange));
			planet.PlanetType = type;
			person.State.Resources.Credits = Math.Max(person.State.Resources.Credits, 2);
			person.State.Resources.Ores = Math.Max(person.State.Resources.Ores, 1);
			return planet;
		}
	}
}
