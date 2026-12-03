using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using GaiaProject.Engine.Commands;
using GaiaProject.Engine.DataAccess;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic;
using GaiaProject.Engine.Logic.Automa;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Setup;
using Xunit;

namespace Engine.Test.Logic.Automa
{
	// Building a board may write to the console, which MapServiceTests leaves redirected to a finished test: run alone, with the console silenced
	[CollectionDefinition(Name, DisableParallelization = true)]
	public class SoloCreationCollection
	{
		public const string Name = "Solo creation";
	}

	[Collection(SoloCreationCollection.Name)]
	public class SoloCreationTests : IDisposable
	{
		private readonly TextWriter _console = Console.Out;

		public SoloCreationTests()
		{
			Console.SetOut(TextWriter.Null);
		}

		public void Dispose()
		{
			Console.SetOut(_console);
		}

		private static Task<GaiaProjectGame> Create(SoloStore store, Race? faction, AutomaDifficulty difficulty, RaceSelectionMode mode = RaceSelectionMode.TurnOrder)
			=> store.Manager.CreateGame(SoloStore.Solo(faction, difficulty, mode), SoloStore.PersonId);

		[Fact]
		public async Task CreatesASoloGame()
		{
			var command = SoloStore.Solo(Race.Taklons, AutomaDifficulty.Ultoma);
			command.Options.Auction = true;
			var game = await new SoloStore().Manager.CreateGame(command, SoloStore.PersonId);

			Assert.Equal(2, game.Players.Count);
			var person = game.Players.Single(p => p.Id == SoloStore.PersonId);
			var automa = game.Players.Single(p => p.IsAutoma);
			Assert.Equal((1, 2), (person.InitialOrder, automa.InitialOrder));
			Assert.Equal(("Automa", "Automa", Race.Taklons), (automa.Id, automa.Username, automa.RaceId));
			Assert.False(game.Options.Auction);
			Assert.Equal((10, 2), (automa.State.Points, automa.State.CurrentRoundTurnOrder));
			Assert.All(automa.State.ResearchAdvancements, a => Assert.Equal(0, a.Steps));
			Assert.Equal(new[] { 0, 0, 0, 0, 0, 0, 0 }, new[] { automa.State.Resources.Credits, automa.State.Resources.Ores, automa.State.Resources.Knowledge, automa.State.Resources.Qic, automa.State.Resources.Power.Bowl1, automa.State.Resources.Power.Bowl2, automa.State.Resources.Power.Bowl3 });
			Assert.Equal(new[] { 9, 10, 11, 12, 13, 14 }, automa.Automa.Decks.Select(d => d.Cards.Count));
			Assert.Null(person.Automa);
			Assert.Equal(MapShape.Standard2P, game.BoardState.Map.Shape);
			Assert.Equal(SetupSubPhase.SelectRaces, game.Setup.SubPhase);
			Assert.Equal(SoloStore.PersonId, game.ActivePlayerId);
		}

		[Fact]
		public async Task TheAutomaPlacesNearestTheCentreSectorsMiddleOnBothMaps()
		{
			var basic = await Create(new SoloStore(), Race.Terrans, AutomaDifficulty.Automa);
			var baseCentre = AutomaSetup.CentreHex(basic.BoardState.Map);
			Assert.Equal((12, 7), (baseCentre.Row, baseCentre.Column));

			var lostFleet = await LostFleetSolo(new SoloStore(), Race.Terrans);
			var centre = AutomaSetup.CentreHex(lostFleet.BoardState.Map);
			Assert.Equal((13, 7, 9, 0), (centre.Row, centre.Column, centre.Index, centre.SectorNumber));

			for (var i = 0; i < 20; i++)
			{
				var store = new SoloStore();
				var game = await LostFleetSolo(store, Race.Geodens, RaceSelectionMode.Random);
				// The person places its starting mines until the Automa has placed its own (an Ivits person lets it place first)
				for (var mines = 0; mines < 3 && game.Setup.SubPhase == SetupSubPhase.InitialPlacement; mines++)
				{
					var person = game.GetPlayer(SoloStore.PersonId);
					if (!person.Actions.PossibleActions.Contains(ActionType.PlaceInitialStructure))
					{
						break;
					}
					var native = TerraformationUtils.GetRaceNativePlanetType(person.RaceId!.Value);
					var hex = game.BoardState.Map.Hexes.First(h => h.PlanetType == native && !h.Buildings.Any());
					var result = await store.Manager.HandleAction(game.Id, new PlaceInitialStructureAction { PlayerId = SoloStore.PersonId, PlayerUsername = "Solo", TargetHexId = hex.Id });
					Assert.True(result.Handled, result.ErrorMessage);
					game = await store.Stored(game.Id);
				}
				Assert.True(game.GetPlayer(PlayerInGame.AutomaId).State.Buildings.Mines >= 2, "the Automa placed no starting mines");
			}
		}

		[Fact]
		public async Task TheAutomaPlaysARoundOnTheLostFleetMap()
		{
			// 20 random Lost Fleet maps, each Automa faction at least twice, the person's faction dealt at random: the person
			// places on the first hexes of its home type, takes the first booster and passes every turn until round 2
			for (var i = 0; i < 20; i++)
			{
				var store = new SoloStore();
				var automaFaction = AutomaFactions.All[i % AutomaFactions.All.Count].Race;
				var game = await LostFleetSolo(store, automaFaction, RaceSelectionMode.Random);
				var personFaction = game.GetPlayer(SoloStore.PersonId).RaceId!.Value;

				game = await new ScriptedPerson(store, game.Id, personFaction)
					.PlayUntil(g => g.CurrentPhaseId == GamePhase.Rounds && g.Rounds.CurrentRound == 2);

				var onNewPlanets = game.BoardState.Map.Hexes
					.Where(h => h.PlanetType is PlanetType.Asteroids or PlanetType.Protoplanet)
					.Where(h => h.Buildings.Any(b => b.PlayerId == PlayerInGame.AutomaId))
					.Select(h => h.Id);
				Assert.Empty(onNewPlanets);
			}
		}

		private static Task<GaiaProjectGame> LostFleetSolo(SoloStore store, Race automaFaction, RaceSelectionMode mode = RaceSelectionMode.TurnOrder)
		{
			var command = SoloStore.Solo(automaFaction, AutomaDifficulty.Automa, mode);
			command.Options.Expansion = Expansion.LostFleet;
			return store.Manager.CreateGame(command, SoloStore.PersonId);
		}

		[Fact]
		public async Task FactionSetupLevelOnly()
		{
			var game = await Create(new SoloStore(), Race.HadschHallas, AutomaDifficulty.Automalein);
			var automa = game.Players.Single(p => p.IsAutoma);
			Assert.Equal(0, automa.State.Points);
			Assert.All(automa.State.ResearchAdvancements, a => Assert.Equal(a.Track == ResearchTrackType.Economy ? 1 : 0, a.Steps));
		}

		[Fact]
		public async Task FederationPilesHoldOneTokenFewer()
		{
			var solo = await Create(new SoloStore(), Race.Terrans, AutomaDifficulty.Automa);
			Assert.Equal(new[] { 1, 2, 2, 2, 2, 2 }.Take(solo.BoardState.Federations.Tokens.Count), solo.BoardState.Federations.Tokens.Select(t => t.InitialQuantity));
			Assert.All(solo.BoardState.Federations.Tokens, t => Assert.Equal(t.InitialQuantity, t.Remaining));

			var command = SoloStore.Solo(null, AutomaDifficulty.Automa);
			command.Options.Automa = null;
			command.PlayerIds = new[] { "22222222-2222-4222-8222-222222222222" };
			var two = await new SoloStore().Manager.CreateGame(command, SoloStore.PersonId);
			Assert.Equal(new[] { 2, 3, 3, 3, 3, 3 }.Take(two.BoardState.Federations.Tokens.Count), two.BoardState.Federations.Tokens.Select(t => t.InitialQuantity));
		}

		[Fact]
		public async Task RandomFactionIsOneOfTheSeven()
		{
			for (var i = 0; i < 30; i++)
			{
				var game = await Create(new SoloStore(), null, AutomaDifficulty.Automa);
				Assert.True(AutomaFactions.Plays(game.Players.Single(p => p.IsAutoma).RaceId.Value));
			}
		}

		[Fact]
		public async Task RandomModeDealsThePersonAnotherColour()
		{
			for (var i = 0; i < 50; i++)
			{
				var game = await Create(new SoloStore(), null, AutomaDifficulty.Automa, RaceSelectionMode.Random);
				var person = game.Players.Single(p => !p.IsAutoma);
				var automa = game.Players.Single(p => p.IsAutoma);
				Assert.True(person.RaceId.HasValue);
				Assert.NotEqual(RaceUtils.GetColor(automa.RaceId.Value), RaceUtils.GetColor(person.RaceId.Value));
			}
		}

		[Fact]
		public async Task ADictatedFactionIsThePersonsAndTheAutomaTakesAnotherColour()
		{
			for (var i = 0; i < 40; i++)
			{
				var command = SoloStore.Solo(null, AutomaDifficulty.Automa, RaceSelectionMode.Random);
				command.Setup = new DictatedSetup { Factions = new[] { Race.Terrans } };
				var game = await new SoloStore().Manager.CreateGame(command, SoloStore.PersonId);

				Assert.Equal(Race.Terrans, game.Players.Single(p => !p.IsAutoma).RaceId);
				Assert.NotEqual(RaceUtils.GetColor(Race.Terrans), RaceUtils.GetColor(game.Players.Single(p => p.IsAutoma).RaceId.Value));
			}
		}

		[Fact]
		public async Task ADictatedFactionOfTheAutomasColourIsRefused()
		{
			var command = SoloStore.Solo(Race.Terrans, AutomaDifficulty.Automa, RaceSelectionMode.Random);
			command.Setup = new DictatedSetup { Factions = new[] { Race.Lantids } };
			var ex = await Assert.ThrowsAnyAsync<Exception>(() => new SoloStore().Manager.CreateGame(command, SoloStore.PersonId));
			Assert.Contains("the colour of the Automa", ex.Message);
		}

		[Fact]
		public async Task RefusesTheAutomaWithOtherPlayers()
		{
			var command = SoloStore.Solo(null, AutomaDifficulty.Automa);
			command.PlayerIds = new[] { "22222222-2222-4222-8222-222222222222" };
			var ex = await Assert.ThrowsAnyAsync<Exception>(() => new SoloStore().Manager.CreateGame(command, SoloStore.PersonId));
			Assert.Contains("The Automa only plays solo games.", ex.Message);
		}

		[Fact]
		public async Task RefusesNoPlayerAndNoAutoma()
		{
			var command = SoloStore.Solo(null, AutomaDifficulty.Automa);
			command.Options.Automa = null;
			var ex = await Assert.ThrowsAnyAsync<Exception>(() => new SoloStore().Manager.CreateGame(command, SoloStore.PersonId));
			Assert.Contains("A game needs at least one other player, or the Automa.", ex.Message);
			Assert.DoesNotContain("not yet supported", ex.Message);
		}

		[Fact]
		public async Task RefusesAFactionOutsideTheSeven()
		{
			var ex = await Assert.ThrowsAnyAsync<Exception>(() => Create(new SoloStore(), Race.Lantids, AutomaDifficulty.Automa));
			Assert.Contains("The Automa can only play Terrans, Geodens, Hadsch Hallas, Xenos, Itars, Taklons or Firaks.", ex.Message);
		}

		[Fact]
		public async Task RefusesAnUnknownDifficulty()
		{
			var ex = await Assert.ThrowsAnyAsync<Exception>(() => Create(new SoloStore(), null, (AutomaDifficulty)7));
			Assert.Contains("Unknown Automa difficulty.", ex.Message);
		}

		[Fact]
		public async Task GamesBetweenPeopleAreUnchanged()
		{
			var store = new SoloStore();
			var command = SoloStore.Solo(null, AutomaDifficulty.Automa);
			command.Options.Automa = null;
			command.PlayerIds = new[] { "22222222-2222-4222-8222-222222222222" };
			var game = await store.Manager.CreateGame(command, SoloStore.PersonId);

			Assert.DoesNotContain(game.Players, p => p.IsAutoma);
			Assert.Null(game.Options.Automa);
			Assert.All(game.Players, p => Assert.Null(p.Automa));
			Assert.DoesNotContain("Automa", store.StoredJson(game.Id));
		}

		[Fact]
		public async Task TheAutomaSurvivesTheStore()
		{
			var store = new SoloStore();
			var game = await Create(store, Race.Firaks, AutomaDifficulty.Automaechtig);

			Assert.Equal(GameDocumentSerializer.ToJson(game), GameDocumentSerializer.ToJson(await store.Stored(game.Id)));
			var initial = await store.InitialState(game.Id);
			var decks = initial.Players.Single(p => p.IsAutoma).Automa.Decks;
			Assert.Equal(game.Players.Single(p => p.IsAutoma).Automa.Decks.Select(d => d.Cards), decks.Select(d => d.Cards));
		}
	}
}
