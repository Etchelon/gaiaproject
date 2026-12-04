using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using GaiaProject.Core.Logic;
using GaiaProject.Engine.Commands;
using GaiaProject.Engine.DataAccess;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic;
using GaiaProject.Engine.Logic.Board.Map;
using GaiaProject.Engine.Logic.Entities;
using GaiaProject.Engine.Logic.Entities.Effects.Costs;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Board;
using GaiaProject.Engine.Model.Players;
using GaiaProject.Server.Games.Views;
using Microsoft.Extensions.Logging.Abstractions;
using Server.Test.Fakes;
using Xunit;

namespace Server.Test
{
	/// <summary>
	/// The optimistic bound of the view: a cost some real sequence of conversions (the ConversionsActionHandler's) pays is
	/// never judged unpayable, and a few costs no sequence pays are. Then what the view offers for a mine on the Lost Fleet's
	/// new planets, in a 2-player Lost Fleet game on the browser robot's board (the rule tests' Boards.LostFleet): the
	/// Terrans, first, with their starting Gaiaformer, and the Xenos, in round 1.
	/// </summary>
	public class PayableColonizationTests
	{
		/// <summary>A mine 1 terraforming step away, the step given by the action: 1 ore and 2 credits.</summary>
		private static readonly ResourcesCost Mine = new(new Resources { Ores = 1, Credits = 2 });

		[Fact]
		public void TheBalTaksTurnAGaiaformerIntoQicAndThenOre()
		{
			// BalTaksGaiaformerToQic, then QicToOre
			var player = Player(Race.BalTaks, credits: 2);
			player.State.Gaiaformers.ForEach(gf => (gf.Unlocked, gf.Available) = (false, false));
			player.State.Gaiaformers[0].Unlocked = player.State.Gaiaformers[0].Available = true;

			Assert.True(PayableColonization.MightPay(player, Mine));
		}

		[Theory]
		[InlineData(true, true)]
		[InlineData(false, false)]
		public void TheHadschHallasBuyOreWithCreditsMadeFromKnowledgeOnlyWithTheirPlanetaryInstitute(bool institute, bool payable)
		{
			// KnowledgeToCredit x3, then HadschHallas3CreditsToOre, a conversion of the planetary institute (RB p.20)
			var player = Player(Race.HadschHallas, credits: 2, knowledge: 3);
			player.State.Buildings.PlanetaryInstitute = institute;

			Assert.Equal(payable, PayableColonization.MightPay(player, Mine));
		}

		[Theory]
		[InlineData(true, true)]
		[InlineData(false, false)]
		public void TheNevlasPayTwoPowerForAnOreOnlyWithTheirPlanetaryInstitute(bool institute, bool payable)
		{
			// With the institute an area III token is worth 2 power (RB p.21): 2 tokens make the ore. Without it, 3 power do
			var player = Player(Race.Nevlas, credits: 2, bowl3: 2);
			player.State.Buildings.PlanetaryInstitute = institute;

			Assert.Equal(payable, PayableColonization.MightPay(player, Mine));
		}

		[Theory]
		[InlineData(0, false)]
		[InlineData(1, true)]
		public void TheTaklonsBurnTheBrainstoneOnlyWithAnotherTokenInAreaII(int otherTokens, bool payable)
		{
			// The brainstone alone in area II cannot be burned; with a token beside it, one burn makes 3 power for the ore
			var player = Player(Race.Taklons, credits: 2, bowl2: otherTokens);
			player.State.Resources.Power.Brainstone = PowerPools.BrainstoneLocation.Bowl2;

			Assert.Equal(payable, PayableColonization.MightPay(player, Mine));
		}

		[Theory]
		[InlineData(false, false)]
		[InlineData(true, true)]
		public void TheGleensConvertPowerIntoQicOnlyWithTheirAcademy(bool academy, bool payable)
		{
			var player = Player(Race.Gleens, ores: 1, credits: 2, bowl3: 8);
			player.State.Buildings.AcademyRight = academy;

			Assert.Equal(payable, PayableColonization.MightPay(player, Mine + new ResourcesCost(new Resources { Qic = 1 })));
		}

		[Theory]
		[InlineData(7, true)]
		[InlineData(6, false)]
		public void ThePowerOfTheActionIsSpentBeforeTheConversions(int bowl3, bool payable)
		{
			// The 1-step action takes 3 power; a Q.I.C. for the range takes 4 more
			var player = Player(Race.Terrans, ores: 1, credits: 2, bowl3: bowl3);

			Assert.Equal(payable, PayableColonization.MightPay(player, Mine + new ResourcesCost(new Resources { Qic = 1 }), powerSpentFirst: 3));
		}

		[Fact]
		public void TheBalTaksGaiaformerIsNotCountedTwiceForAnAsteroid()
		{
			// Asteroids in reach of 1 Q.I.C. cost only that Q.I.C. (LF p.10); the Gaiaformer to retire cannot also become it
			var cost = new ResourcesCost(new Resources { Qic = 1 });
			var player = Player(Race.BalTaks);
			player.State.Gaiaformers.ForEach(gf => (gf.Unlocked, gf.Available) = (false, false));
			player.State.Gaiaformers[0].Unlocked = player.State.Gaiaformers[0].Available = true;

			Assert.False(PayableColonization.MightPay(player, cost, retiresAGaiaformer: true));

			player.State.Gaiaformers[1].Unlocked = player.State.Gaiaformers[1].Available = true;
			Assert.True(PayableColonization.MightPay(player, cost, retiresAGaiaformer: true));
		}

		[Fact]
		public async Task AnAsteroidIsOfferedOnlyWithAnAvailableGaiaformer()
		{
			var (data, gameId) = await LostFleetGame();
			await Arrange(data, gameId, state => state.Resources.Qic = 5);
			var game = await data.GetGame(gameId);
			var offered = OfferedForAMine(game);
			Assert.NotEmpty(offered.Intersect(HexesOf(game, PlanetType.Asteroids)));

			// Retired the way a mine on asteroids retires it: no longer available either
			game = await data.GetGame(gameId);
			var terrans = game.GetPlayer("P1");
			terrans.State = GaiaformingUtils.RetireGaiaformer(terrans);
			await data.SaveGame(game);
			game = await data.GetGame(gameId);
			var withoutGaiaformer = OfferedForAMine(game);

			Assert.Empty(withoutGaiaformer.Intersect(HexesOf(game, PlanetType.Asteroids)));
			Assert.Equal(offered.Intersect(HexesOf(game, PlanetType.Protoplanet)), withoutGaiaformer.Intersect(HexesOf(game, PlanetType.Protoplanet)));
		}

		[Fact]
		public async Task AProtoplanetIsOfferedLikeAnyPlanet()
		{
			// The plain offer is not filtered by cost: with no ore and no credits every protoplanet in reach is offered
			var (data, gameId) = await LostFleetGame();
			await Arrange(data, gameId, state => (state.Resources.Qic, state.Resources.Ores, state.Resources.Credits) = (5, 0, 0));
			var game = await data.GetGame(gameId);
			var inReach = new MapService(game.BoardState.Map).GetHexesColonizableBy(game.CurrentPlayer).Select(o => o.hex.Id)
				.Intersect(HexesOf(game, PlanetType.Protoplanet))
				.ToList();

			Assert.NotEmpty(inReach);
			Assert.Equal(inReach.Order(), OfferedForAMine(game).Intersect(HexesOf(game, PlanetType.Protoplanet)).Order());
		}

		[Fact]
		public async Task AnOfferedNewPlanetIsAcceptedWhenTheResourcesAreThere()
		{
			var (data, gameId) = await LostFleetGame();
			await Arrange(data, gameId, state => (state.Resources.Qic, state.Resources.Ores, state.Resources.Credits) = (5, 15, 30));
			var game = await data.GetGame(gameId);
			var newPlanets = HexesOf(game, PlanetType.Asteroids).Concat(HexesOf(game, PlanetType.Protoplanet)).ToList();
			var offered = OfferedForAMine(game).Intersect(newPlanets).ToList();
			Assert.Contains(offered, HexesOf(game, PlanetType.Asteroids).Contains);
			Assert.Contains(offered, HexesOf(game, PlanetType.Protoplanet).Contains);

			foreach (var hexId in offered)
			{
				var result = await PlayOnACopy(data, gameId, new ColonizePlanetAction { TargetHexId = hexId });
				Assert.True(result.Handled, $"The mine on {hexId} was refused: {result.ErrorMessage}");
			}

			// Without a Gaiaformer no asteroid in reach is offered, and a mine on one is refused
			var reachedAsteroids = offered.Intersect(HexesOf(game, PlanetType.Asteroids)).ToList();
			await Arrange(data, gameId, state => state.Gaiaformers.ForEach(gf => (gf.Unlocked, gf.Available) = (false, false)));
			Assert.Empty(OfferedForAMine(await data.GetGame(gameId)).Intersect(reachedAsteroids));
			var refused = await PlayOnACopy(data, gameId, new ColonizePlanetAction { TargetHexId = reachedAsteroids[0] });
			Assert.False(refused.Handled);
			Assert.Contains("available Gaiaformer", refused.ErrorMessage);
		}

		[Fact]
		public async Task AMineAfterFreeTerraformingStepsIsNeverOnAsteroids()
		{
			// The author's call: asteroids take no terraforming, so a mine that follows free steps cannot go there, as it cannot
			// go on a Gaia planet
			var (data, gameId) = await LostFleetGame();
			await Arrange(data, gameId, state => (state.Resources.Qic, state.Resources.Ores, state.Resources.Credits) = (5, 15, 30));
			var reachedAsteroids = OfferedForAMine(await data.GetGame(gameId)).Intersect(HexesOf(await data.GetGame(gameId), PlanetType.Asteroids)).ToList();
			Assert.NotEmpty(reachedAsteroids);
			var game = await data.GetGame(gameId);
			game.CurrentPlayer.State.TempTerraformationSteps = 1;
			game.CurrentPlayer.Actions.MustTakeAction(ActionType.ColonizePlanet);
			await data.SaveGame(game);

			var mandated = OfferedForAMine(await data.GetGame(gameId));
			Assert.Contains(mandated, HexesOf(game, PlanetType.Protoplanet).Contains);
			Assert.Empty(mandated.Intersect(HexesOf(game, PlanetType.Asteroids)));
			var refused = await PlayOnACopy(data, gameId, new ColonizePlanetAction { TargetHexId = reachedAsteroids[0] });
			Assert.False(refused.Handled);
			Assert.Contains("terraforming", refused.ErrorMessage);
		}

		[Fact]
		public async Task AMineAfterFreeTerraformingStepsIsNeverOnAGaiaPlanet()
		{
			// Owner ruling 2026-12-03: a Gaia planet takes no terraforming, so the mine after free steps (the power actions,
			// booster 4, the T F Mars' credit action) cannot go there, printed or turned Gaia. A Transdim planet in reach is
			// turned Gaia under a Gaiaformer of the Terrans, so both kinds are in their plain offer
			var (data, gameId) = await LostFleetGame();
			var game = await data.GetGame(gameId);
			var terrans = game.GetPlayer("P1");
			var resources = terrans.State.Resources;
			(resources.Qic, resources.Ores, resources.Credits) = (5, 15, 30);
			(resources.Power.Bowl1, resources.Power.Bowl2, resources.Power.Bowl3) = (0, 0, 12);
			terrans.State.RoundBooster = new RoundBooster { Id = RoundBoosterType.TerraformActionGainCredits, Used = false };
			var tfMars = game.BoardState.LostFleet!.Ships.Single(s => s.Id == Spaceship.TFMars);
			tfMars.Shuttles.Add(new ShuttleOnShip { PlayerId = "P1", Space = LostFleetRules.LowestFreeSpace(tfMars) });
			var turned = new MapService(game.BoardState.Map).GetHexesReachableBy(terrans).Select(o => o.hex)
				.First(h => h.PlanetType == PlanetType.Transdim && !h.Buildings.Any());
			turned.WasGaiaformed = true;
			turned.Buildings.Add(Building.Factory.Create(BuildingType.Gaiaformer, terrans, turned.Id, turned.PlanetType));
			terrans.State = GaiaformingUtils.SendGaiaformerToHex(terrans, turned.Id);
			await data.SaveGame(game);

			game = await data.GetGame(gameId);
			var gaiaPlanets = OfferedForAMine(game)
				.Where(id => game.BoardState.Map.Hexes.Single(h => h.Id == id).ActualPlanetType == PlanetType.Gaia)
				.ToList();
			Assert.Contains(turned.Id, gaiaPlanets);
			Assert.Contains(gaiaPlanets, HexesOf(game, PlanetType.Gaia).Contains);

			var sources = new (string Name, PlayerAction Action)[]
			{
				("the 3-power action", new PowerAction { ActionId = PowerActionType.Gain1TerraformingStep }),
				("the 5-power action", new PowerAction { ActionId = PowerActionType.Gain2TerraformingSteps }),
				("booster 4", new UseRoundBoosterAction()),
				("the T F Mars' step", new ShipActionAction { Ship = Spaceship.TFMars, Space = 3 }),
			};
			foreach (var (name, action) in sources)
			{
				var afterSource = new InMemoryGameData();
				afterSource.CopyFrom(data);
				action.PlayerId = "P1";
				var played = await Manager(afterSource).HandleAction(gameId, action);
				Assert.True(played.Handled, $"{name}: {played.ErrorMessage}");

				var offered = OfferedForAMine(await afterSource.GetGame(gameId));
				Assert.NotEmpty(offered);
				Assert.Empty(offered.Intersect(gaiaPlanets));
				foreach (var hexId in offered)
				{
					var result = await PlayOnACopy(afterSource, gameId, new ColonizePlanetAction { TargetHexId = hexId });
					Assert.True(result.Handled, $"{name}: the mine on {hexId} was refused: {result.ErrorMessage}");
				}
				foreach (var hexId in gaiaPlanets)
				{
					var refused = await PlayOnACopy(afterSource, gameId, new ColonizePlanetAction { TargetHexId = hexId });
					Assert.False(refused.Handled, $"{name}: the mine on the Gaia planet {hexId} was accepted");
					Assert.Contains("A Gaia planet takes no terraforming", refused.ErrorMessage);
				}
			}
		}

		/// <summary>A race's starting state with the resources given and nothing else: no Q.I.C., power only where given.</summary>
		private static PlayerInGame Player(Race race, int ores = 0, int credits = 0, int knowledge = 0, int bowl2 = 0, int bowl3 = 0)
		{
			var state = Factory.InitialPlayerState(race, 1);
			state.Resources.Ores = ores;
			state.Resources.Credits = credits;
			state.Resources.Knowledge = knowledge;
			state.Resources.Qic = 0;
			state.Resources.Power.Bowl1 = 0;
			state.Resources.Power.Bowl2 = bowl2;
			state.Resources.Power.Bowl3 = bowl3;
			state.Resources.Power.Brainstone = null;
			return new PlayerInGame { Id = "P1", RaceId = race, State = state };
		}

		/// <summary>
		/// A 2-player Lost Fleet game on the robot's board, created and set up through GameManager: the Terrans (P1) and the
		/// Xenos (P2) place their starting mines on the first planets of their home type and take the first free boosters.
		/// </summary>
		private static async Task<(InMemoryGameData data, string gameId)> LostFleetGame()
		{
			var path = Path.Combine(DictatedSetupTests.RepositoryRoot(), "scripts", "fixtures", "setups", "lost-fleet-2p.json");
			var setup = JsonSerializer.Deserialize<DictatedSetup>(File.ReadAllText(path), new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
			setup.Factions = new[] { Race.Terrans, Race.Xenos };
			var data = new InMemoryGameData();
			var manager = Manager(data);
			var created = await manager.CreateGame(new CreateGameCommand
			{
				PlayerIds = new[] { "P2" },
				Options = new GameOptions
				{
					GameName = "New planets",
					Expansion = Expansion.LostFleet,
					TurnOrderSelectionMode = TurnOrderSelectionMode.Assigned,
					FactionSelectionMode = RaceSelectionMode.Random,
					Auction = false,
					RotateSectorsInSetup = false,
					StartingVPs = 10,
				},
				Setup = setup,
			}, "P1");
			for (var game = await data.GetGame(created.Id); game.CurrentPhaseId == GamePhase.Setup; game = await data.GetGame(created.Id))
			{
				var player = game.ActivePlayer;
				PlayerAction action = player.Actions.PossibleActions.Contains(ActionType.PlaceInitialStructure)
					? new PlaceInitialStructureAction
					{
						TargetHexId = new MapService(game.BoardState.Map).GetColonizableHexesOfType(StartingPlacement.StartingPlanetType(player.RaceId!.Value)).First().Id,
					}
					: new SelectStartingRoundBoosterAction { Booster = game.BoardState.RoundBoosters.AvailableRoundBooster.First(b => !b.IsTaken).Id };
				action.PlayerId = player.Id;
				var result = await manager.HandleAction(created.Id, action);
				Assert.True(result.Handled, result.ErrorMessage);
			}
			var started = await data.GetGame(created.Id);
			Assert.Equal((GamePhase.Rounds, "P1", Race.Terrans), (started.CurrentPhaseId, started.ActivePlayer.Id, started.ActivePlayer.RaceId!.Value));
			return (data, created.Id);
		}

		private static GameManager Manager(InMemoryGameData data) =>
			new(NullLogger<GameManager>.Instance, data, new UserManager(new InMemoryUserData()));

		/// <summary>Changes the stored state of the Terrans, the active player.</summary>
		private static async Task Arrange(InMemoryGameData data, string gameId, System.Action<PlayerState> change)
		{
			var game = await data.GetGame(gameId);
			change(game.GetPlayer("P1").State);
			await data.SaveGame(game);
		}

		/// <summary>The hexes the view offers the Terrans for a mine.</summary>
		private static List<string> OfferedForAMine(GaiaProjectGame game)
		{
			var colonize = new ActivePlayerResolver().Resolve(game, "P1")!.AvailableActions.SingleOrDefault(a => a.Type == ActionType.ColonizePlanet);
			return colonize?.InteractionState.ClickableHexes.Select(h => h.Id).ToList() ?? new List<string>();
		}

		private static List<string> HexesOf(GaiaProjectGame game, PlanetType type) =>
			game.BoardState.Map.Hexes.Where(h => h.PlanetType == type).Select(h => h.Id).ToList();

		/// <summary>Plays the Terrans' move on a copy of the stored game, which stays as it was.</summary>
		private static async Task<HandleActionResult> PlayOnACopy(InMemoryGameData data, string gameId, PlayerAction action)
		{
			var copy = new InMemoryGameData();
			copy.CopyFrom(data);
			action.PlayerId = "P1";
			return await Manager(copy).HandleAction(gameId, action);
		}
	}
}
