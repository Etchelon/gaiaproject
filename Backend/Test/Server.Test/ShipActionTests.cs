using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using GaiaProject.Common.Reflection;
using GaiaProject.Core.Logic;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic;
using GaiaProject.Engine.Logic.ActionHandlers.Rounds;
using GaiaProject.Engine.Logic.Board.Map;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Board;
using GaiaProject.Engine.Model.Players;
using Microsoft.Extensions.Logging.Abstractions;
using Newtonsoft.Json.Linq;
using Server.Test.Fakes;
using Xunit;

namespace Server.Test
{
	/// <summary>
	/// The spaceships' action spaces through the routes (LF p.10, p.13, p.14): the spaces the view offers (those the engine
	/// accepts, with their cost and the power to burn), the posted action read and played, the move each space leaves owed
	/// with the hexes the engine accepts for it, and nothing new in a base game or without a shuttle. The Lost Fleet game is
	/// created as ExploreSpaceshipTests creates it (the robot's setup lost-fleet-2p.json: the Twilight, the T F Mars and the
	/// Eclipse), then arranged in storage.
	/// </summary>
	public class ShipActionTests : IAsyncLifetime
	{
		private const string Games = "api/GaiaProject";

		private readonly Recording users = Recording.Load("opening-2p");
		private SnapshotServer server = null!;
		private string gameId = null!;
		/// <summary>The first player of round 1, who owes the turn's action.</summary>
		private string active = null!;
		private string other = null!;

		public async Task InitializeAsync()
		{
			server = new SnapshotServer(new InMemoryGameData(), UserData());
			var (creator, invited) = GamesTests.CreatorAndOther(users);
			var setup = File.ReadAllText(Path.Combine(DictatedSetupTests.RepositoryRoot(), "scripts", "fixtures", "setups", "lost-fleet-2p.json")).Trim();
			var command = $$$"""{"playerIds":["{{{invited}}}"],"options":{"factionSelectionMode":0,"turnOrderSelectionMode":0,"auction":false,"rotateSectorsInSetup":false,"mapShape":1,"startingVPs":10,"gameName":"ships","expansion":1},"setup":{{{setup}}}}""";
			using var created = await server.Send(HttpMethod.Post, $"{Games}/CreateGame", creator, command);
			var body = await created.Content.ReadAsStringAsync();
			Assert.True(created.StatusCode == HttpStatusCode.OK, $"CreateGame: {(int)created.StatusCode} {body}");
			gameId = (string)JsonContract.Parse(body)["id"]!;

			var manager = Manager(server.GameData);
			for (var game = await server.GameData.GetGame(gameId); game.CurrentPhaseId == GamePhase.Setup; game = await server.GameData.GetGame(gameId))
			{
				var player = game.ActivePlayer;
				PlayerAction action = player.Actions.PossibleActions.Contains(ActionType.PlaceInitialStructure)
					? new PlaceInitialStructureAction
					{
						TargetHexId = new MapService(game.BoardState.Map).GetColonizableHexesOfType(StartingPlacement.StartingPlanetType(player.RaceId!.Value)).First().Id,
					}
					: new SelectStartingRoundBoosterAction { Booster = game.BoardState.RoundBoosters.AvailableRoundBooster.First(b => !b.IsTaken).Id };
				action.PlayerId = player.Id;
				var result = await manager.HandleAction(gameId, action);
				Assert.True(result.Handled, result.ErrorMessage);
			}
			var started = await server.GameData.GetGame(gameId);
			Assert.Equal(GamePhase.Rounds, started.CurrentPhaseId);
			Assert.Equal(new[] { Spaceship.Twilight, Spaceship.TFMars, Spaceship.Eclipse }, started.BoardState.LostFleet!.Ships.Select(s => s.Id).OrderBy(s => s));
			active = started.ActivePlayer.Id;
			other = started.Players.Single(p => p.Id != active).Id;
		}

		public Task DisposeAsync()
		{
			server.Dispose();
			return Task.CompletedTask;
		}

		[Fact]
		public async Task TheSpacesAPlayerCanUseAreOfferedWithTheirCostAndAcceptedWhenPosted()
		{
			await Arrange(server.GameData, (game, player) =>
			{
				MakeRich(player);
				// 1 knowledge: the Eclipse's 3 power and 2 knowledge cannot be paid
				player.State.Resources.Knowledge = 1;
				PutAShuttle(game, Spaceship.TFMars, active);
				PutAShuttle(game, Spaceship.Eclipse, active);
				// Covered by an action token this round
				Ship(game, Spaceship.Eclipse).UsedActions.Add(1);
				// Only the other player has a shuttle on the Twilight
				PutAShuttle(game, Spaceship.Twilight, other);
			});

			var offered = OfferedSpaces(await ActivePlayer(server));
			Assert.Equal(
				new[]
				{
					(Spaceship.TFMars, 1, "2 Q.I.C."),
					(Spaceship.TFMars, 2, "2 power"),
					(Spaceship.TFMars, 3, "3 credits"),
					(Spaceship.Eclipse, 3, "6 credits"),
				},
				offered.Select(o => (o.Ship, o.Space, o.Cost)));
			Assert.All(offered, o => Assert.Null(o.PowerToBurn));

			// The covered space is shown; a ship with no space covered shows none
			var ships = (JArray)(await View(server))["boardState"]!["ships"]!;
			Assert.Equal(new[] { 1 }, ShownShip(ships, Spaceship.Eclipse)["usedActions"]!.Select(s => (int)s));
			Assert.False(((JObject)ShownShip(ships, Spaceship.TFMars)).ContainsKey("usedActions"));

			foreach (var (ship, space, _, _) in offered)
			{
				using var onACopy = new SnapshotServer(server.GameData, UserData());

				await Play(onACopy, ShipAction(ship, space), handled: true);

				var shown = ShownShip((JArray)(await View(onACopy))["boardState"]!["ships"]!, ship);
				var expected = ship == Spaceship.Eclipse ? new[] { 1, space } : new[] { space };
				Assert.Equal(expected, shown["usedActions"]!.Select(s => (int)s).OrderBy(s => s));
			}
		}

		[Fact]
		public async Task EachFollowUpMoveIsOfferedAndEveryOfferedHexIsAccepted()
		{
			var buildings = default((string Mine, string TradingStation, string OneStepPlanet));
			await Arrange(server.GameData, (game, player) =>
			{
				MakeRich(player);
				buildings = ArrangeBuildings(game, player);
			});
			var cases = new (Spaceship Ship, int Space, ActionType[] Owed)[]
			{
				(Spaceship.Twilight, 3, new[] { ActionType.ColonizePlanet, ActionType.StartGaiaProject, ActionType.ExploreSpaceship }),
				(Spaceship.TFMars, 3, new[] { ActionType.ColonizePlanet }),
				(Spaceship.Twilight, 2, new[] { ActionType.UpgradeExistingStructure }),
				(Spaceship.Rebellion, 2, new[] { ActionType.UpgradeExistingStructure }),
				(Spaceship.TFMars, 2, new[] { ActionType.StartGaiaProject }),
				(Spaceship.Eclipse, 3, new[] { ActionType.ColonizePlanet }),
			};

			foreach (var (ship, space, owed) in cases)
			{
				using var onACopy = new SnapshotServer(server.GameData, UserData());
				await Arrange(onACopy.GameData, (game, _) =>
				{
					// The Rebellion is only on the solo board: the Twilight's board stands in for it
					if (ship == Spaceship.Rebellion)
					{
						Ship(game, Spaceship.Twilight).Id = Spaceship.Rebellion;
					}
					PutAShuttle(game, ship, active);
					// Only the 2 power tokens the T F Mars takes: its Gaia project moves no token to the Gaia area (LF p.14)
					if (ship == Spaceship.TFMars && space == 2)
					{
						var power = game.GetPlayer(active).State.Resources.Power;
						(power.Bowl1, power.Bowl2, power.Bowl3) = (0, 0, 2);
					}
				});
				await Play(onACopy, ShipAction(ship, space), handled: true);

				var moves = Moves(await ActivePlayer(onACopy));
				Assert.Equal(owed.OrderBy(t => t), moves.Select(m => (ActionType)(int)m["type"]!).OrderBy(t => t));
				var game = await onACopy.GameData.GetGame(gameId);
				foreach (var move in moves)
				{
					var type = (ActionType)(int)move["type"]!;
					var interaction = move["interactionState"]!;
					var hexes = interaction["clickableHexes"]!.Select(h => (string)h["id"]!).ToList();
					Assert.True(hexes.Count > 0, $"{ship} {space}: {type} offers no hex");
					var upgradeTarget = (BuildingType?)(int?)interaction["upgradeTarget"];
					// Only the Eclipse's mine is told to be free and to need no Gaiaformer (LF p.14)
					var isTheEclipsesMine = ship == Spaceship.Eclipse && space == 3;
					Assert.Equal(isTheEclipsesMine, ((JObject)interaction).ContainsKey("freeAsteroidMine"));
					if (isTheEclipsesMine)
					{
						Assert.True((bool)interaction["freeAsteroidMine"]!);
					}
					switch ((ship, space, type))
					{
						case (Spaceship.Twilight, 2, _):
							Assert.Equal(new[] { buildings.TradingStation }, hexes);
							Assert.Equal(BuildingType.ResearchLab, upgradeTarget);
							break;
						case (Spaceship.Rebellion, 2, _):
							Assert.Contains(buildings.Mine, hexes);
							Assert.All(hexes, id => Assert.Equal(BuildingType.Mine, Hex(game, id).Buildings.Single(b => b.PlayerId == active).Type));
							Assert.Equal(BuildingType.TradingStation, upgradeTarget);
							break;
						case (Spaceship.TFMars, 2, _):
							Assert.All(hexes, id => Assert.Equal(PlanetType.Transdim, Hex(game, id).PlanetType));
							break;
						case (Spaceship.Eclipse, 3, _):
							Assert.All(hexes, id => Assert.Equal(PlanetType.Asteroids, Hex(game, id).PlanetType));
							break;
						case (Spaceship.TFMars, 3, _):
							// The free step goes to a mine that pays the rest: the planet one step away is offered
							Assert.Contains(buildings.OneStepPlanet, hexes);
							break;
					}

					foreach (var id in hexes)
					{
						PlayerAction action = type switch
						{
							ActionType.ColonizePlanet => new ColonizePlanetAction { TargetHexId = id },
							ActionType.StartGaiaProject => new StartGaiaProjectAction { HexId = id },
							ActionType.ExploreSpaceship => new ExploreSpaceshipAction { Ship = Hex(game, id).Spaceship!.Value },
							ActionType.UpgradeExistingStructure => new UpgradeExistingStructureAction { TargetHexId = id, TargetBuildingType = upgradeTarget!.Value },
							_ => throw new ArgumentOutOfRangeException(nameof(type), type, "not an owed move"),
						};
						await Accepted(onACopy.GameData, action, $"{ship} {space}");
					}
				}
			}
		}

		[Fact]
		public async Task NothingIsOfferedWithoutShipsOrWithoutAShuttle()
		{
			// The recorded base game full-2p-b after line 20: the Nevlas owe the turn's action
			var recording = Recording.Load("full-2p-b");
			var gameData = new InMemoryGameData();
			gameData.Add(recording.GameId, await MandatedColonizeTests.DocumentAfter(recording, "line 20"), (string)recording.Created["initialStateDocument"]!);
			using (var baseServer = new SnapshotServer(gameData, new InMemoryUserData((JArray)recording.Created["players"]!)))
			{
				var nevlas = recording.Players[1];
				using var response = await baseServer.Send(HttpMethod.Get, $"{Games}/Game/{recording.GameId}", nevlas);
				var body = await response.Content.ReadAsStringAsync();
				Assert.True(response.StatusCode == HttpStatusCode.OK, body);
				var activePlayer = JsonContract.Parse(body)["activePlayer"]!;
				Assert.Equal(nevlas, (string)activePlayer["id"]!);
				Assert.NotEmpty((JArray)activePlayer["availableActions"]!);
				Assert.Null(Offered(activePlayer, ActionType.ShipAction));
				Assert.DoesNotContain("clickableShipActions", body, StringComparison.Ordinal);
				Assert.DoesNotContain("usedActions", body, StringComparison.Ordinal);
				Assert.DoesNotContain("freeAsteroidMine", body, StringComparison.Ordinal);
			}

			// A Lost Fleet game, a player who could pay every space but has no shuttle on any ship
			await Arrange(server.GameData, (_, player) => MakeRich(player));
			using (var response = await server.Send(HttpMethod.Get, $"{Games}/Game/{gameId}", active))
			{
				var body = await response.Content.ReadAsStringAsync();
				Assert.True(response.StatusCode == HttpStatusCode.OK, body);
				var activePlayer = JsonContract.Parse(body)["activePlayer"]!;
				Assert.Equal(active, (string)activePlayer["id"]!);
				Assert.Null(Offered(activePlayer, ActionType.ShipAction));
				Assert.DoesNotContain("clickableShipActions", body, StringComparison.Ordinal);
				Assert.DoesNotContain("usedActions", body, StringComparison.Ordinal);
			}
		}

		[Fact]
		public async Task ThePowerToBurnIsTold()
		{
			// 2 tokens in area III and 2 in area II: the Eclipse's 3 power need 1 burnt first; its 2 Q.I.C. need none
			await Arrange(server.GameData, (game, player) =>
			{
				MakePoor(player);
				player.State.Resources.Qic = 2;
				player.State.Resources.Knowledge = 2;
				player.State.Resources.Power.Bowl1 = 0;
				player.State.Resources.Power.Bowl2 = 2;
				player.State.Resources.Power.Bowl3 = 2;
				PutAShuttle(game, Spaceship.Eclipse, active);
			});

			var activePlayer = await ActivePlayer(server);
			var offered = Offered(activePlayer, ActionType.ShipAction)!["interactionState"]!["clickableShipActions"]!
				.Select(s => (JObject)s)
				.ToList();
			Assert.Equal(new[] { 1, 2 }, offered.Select(s => (int)s["space"]!));
			Assert.False(offered[0].ContainsKey("powerToBurn"));
			Assert.Equal(1, (int)offered[1]["powerToBurn"]!);
			Assert.Equal("3 power and 2 knowledge", (string)offered[1]["cost"]!);
			// As the power actions of 3 power tell it
			var threePowerActions = Offered(activePlayer, ActionType.Power)!["interactionState"]!["clickablePowerActions"]!
				.Where(pa => ((PowerActionType)(int)pa["type"]!).GetAttributeOfType<ActionCostAttribute>().Cost == 3)
				.ToList();
			Assert.NotEmpty(threePowerActions);
			Assert.All(threePowerActions, pa => Assert.Equal(1, (int)pa["powerToBurn"]!));

			await Play(server, ShipAction(Spaceship.Eclipse, 2), handled: true);
			var power = (await server.GameData.GetGame(gameId)).GetPlayer(active).State.Resources.Power;
			Assert.Equal((3, 0, 0), (power.Bowl1, power.Bowl2, power.Bowl3));
		}

		[Fact]
		public async Task EveryOfferedSpaceLeavesItsOwedMoveATarget()
		{
			var buildings = default((string Mine, string TradingStation, string OneStepPlanet));
			await Arrange(server.GameData, (game, player) =>
			{
				buildings = ArrangeBuildings(game, player);
				// Both shuttles of a 2-player game and a third: no ship is left to explore
				PutAShuttle(game, Spaceship.Twilight, active);
				PutAShuttle(game, Spaceship.TFMars, active);
				PutAShuttle(game, Spaceship.Eclipse, active);
			});
			var arrangements = new (string Name, Action<GaiaProjectGame, PlayerInGame> Arrange, bool Step, bool Range)[]
			{
				("rich", (_, _) => { }, true, true),
				// The 3 credits leave 2 and the ore of the mine on the planet one step away
				("5 credits and 1 ore", (_, p) => (p.State.Resources.Credits, p.State.Resources.Ores) = (5, 1), true, false),
				// The 3 credits leave 1, and nothing converts into the mine's second credit
				("4 credits and 1 ore", (_, p) => (p.State.Resources.Credits, p.State.Resources.Ores) = (4, 1), false, false),
				// The planet one step away, in range already, is paid with what is left after the knowledge
				("1 knowledge, 4 ore and 2 credits", (_, p) => (p.State.Resources.Knowledge, p.State.Resources.Ores, p.State.Resources.Credits) = (1, 4, 2), false, true),
				// Nothing to pay a mine with, no Gaiaformer and no shuttle left: the range reaches nothing usable
				("1 knowledge", (_, p) => p.State.Resources.Knowledge = 1, false, false),
				// A Gaiaformer and the 6 tokens of its Gaia project (RB p.22), but the Transdim planets left need Q.I.C. for their
				// range, which nothing the player holds converts into (RB p.16: only power makes Q.I.C.)
				("a Gaiaformer, 6 tokens, 2 ore and 1 knowledge", ArrangeATransdimPlanetOutOfRealReach, false, false),
			};

			foreach (var (name, arrange, step, range) in arrangements)
			{
				using var arranged = new SnapshotServer(server.GameData, UserData());
				await Arrange(arranged.GameData, (_, player) =>
				{
					if (name == "rich")
					{
						MakeRich(player);
					}
					else
					{
						MakePoor(player);
					}
				});
				await Arrange(arranged.GameData, arrange);

				var offered = OfferedSpaces(await ActivePlayer(arranged)).Select(o => (o.Ship, o.Space)).ToList();
				Assert.True(step == offered.Contains((Spaceship.TFMars, 3)), $"{name}: the T F Mars' step offered {!step}");
				Assert.True(range == offered.Contains((Spaceship.Twilight, 3)), $"{name}: the Twilight's range offered {!range}");

				foreach (var (ship, space) in offered)
				{
					using var onACopy = new SnapshotServer(arranged.GameData, UserData());
					await Play(onACopy, ShipAction(ship, space), handled: true);

					var game = await onACopy.GameData.GetGame(gameId);
					if (game.PendingDecisions.Any() || !game.GetPlayer(active).Actions.PossibleActions.Any())
					{
						continue;
					}
					var targets = Moves(await ActivePlayer(onACopy)).Sum(m => m["interactionState"]!["clickableHexes"]!.Count());
					Assert.True(targets > 0, $"{name}: the {ship}'s space {space} leaves a move with no target");
				}
			}
		}

		[Fact]
		public async Task TheForcedUpgradeNamesItsTargetBuilding()
		{
			var buildings = default((string Mine, string TradingStation, string OneStepPlanet));
			await Arrange(server.GameData, (game, player) =>
			{
				MakeRich(player);
				buildings = ArrangeBuildings(game, player);
				PutAShuttle(game, Spaceship.Twilight, active);
			});

			await Play(server, ShipAction(Spaceship.Twilight, 2), handled: true);

			var activePlayer = await ActivePlayer(server);
			var upgrade = Moves(activePlayer).Single();
			Assert.Equal((int)ActionType.UpgradeExistingStructure, (int)upgrade["type"]!);
			Assert.Equal(new[] { buildings.TradingStation }, upgrade["interactionState"]!["clickableHexes"]!.Select(h => (string)h["id"]!));
			Assert.Equal((int)BuildingType.ResearchLab, (int)upgrade["interactionState"]!["upgradeTarget"]!);

			// An ordinary upgrade of a base game: the recorded game full-2p-b after line 20
			var recording = Recording.Load("full-2p-b");
			var gameData = new InMemoryGameData();
			gameData.Add(recording.GameId, await MandatedColonizeTests.DocumentAfter(recording, "line 20"), (string)recording.Created["initialStateDocument"]!);
			using var baseServer = new SnapshotServer(gameData, new InMemoryUserData((JArray)recording.Created["players"]!));
			using var response = await baseServer.Send(HttpMethod.Get, $"{Games}/Game/{recording.GameId}", recording.Players[1]);
			var body = await response.Content.ReadAsStringAsync();
			Assert.True(response.StatusCode == HttpStatusCode.OK, body);
			var baseUpgrade = Offered(JsonContract.Parse(body)["activePlayer"]!, ActionType.UpgradeExistingStructure)!;
			Assert.NotEmpty((JArray)baseUpgrade["interactionState"]!["clickableHexes"]!);
			Assert.False(((JObject)baseUpgrade["interactionState"]!).ContainsKey("upgradeTarget"));
			Assert.DoesNotContain("upgradeTarget", body, StringComparison.Ordinal);
		}

		private InMemoryUserData UserData() => new((JArray)users.Created["players"]!);

		private static GameManager Manager(InMemoryGameData data) =>
			new(NullLogger<GameManager>.Instance, data, new UserManager(new InMemoryUserData()));

		/// <summary>Plenty of every resource, 10 power tokens in area III and 4 in area I, and an available Gaiaformer.</summary>
		private static void MakeRich(PlayerInGame player)
		{
			var resources = player.State.Resources;
			(resources.Qic, resources.Ores, resources.Credits, resources.Knowledge) = (2, 10, 20, 10);
			(resources.Power.Bowl1, resources.Power.Bowl2, resources.Power.Bowl3) = (4, 0, 10);
			var gaiaformer = player.State.Gaiaformers.OrderBy(gf => gf.Id).First();
			gaiaformer.Unlocked = true;
			gaiaformer.Available = true;
		}

		/// <summary>Nothing to spend or convert (the power tokens all in area I) and no Gaiaformer.</summary>
		private static void MakePoor(PlayerInGame player)
		{
			var resources = player.State.Resources;
			(resources.Qic, resources.Ores, resources.Credits, resources.Knowledge) = (0, 0, 0, 0);
			(resources.Power.Bowl1, resources.Power.Bowl2, resources.Power.Bowl3) = (4, 0, 0);
			foreach (var gaiaformer in player.State.Gaiaformers)
			{
				gaiaformer.Unlocked = false;
				gaiaformer.Available = false;
			}
		}

		/// <summary>
		/// A poor player with an available Gaiaformer, 6 power tokens in area I, 2 ore and 1 knowledge: the Twilight's +3 range
		/// gives no mine they can pay for. Every free Transdim planet and asteroids that range reaches without Q.I.C. are taken
		/// by the other player's mines, and a free Transdim planet is left that 2 more Q.I.C. (the most their ore and
		/// knowledge could count for) would reach: no real conversion pays its Q.I.C.
		/// </summary>
		private static void ArrangeATransdimPlanetOutOfRealReach(GaiaProjectGame game, PlayerInGame player)
		{
			var resources = player.State.Resources;
			(resources.Ores, resources.Knowledge) = (2, 1);
			(resources.Power.Bowl1, resources.Power.Bowl2, resources.Power.Bowl3) = (6, 0, 0);
			var gaiaformer = player.State.Gaiaformers.OrderBy(gf => gf.Id).First();
			gaiaformer.Unlocked = true;
			gaiaformer.Available = true;

			var boosted = player.Clone();
			boosted.State.RangeBoost = (boosted.State.RangeBoost ?? 0) + 3;
			var other = game.Players.Single(p => p.Id != player.Id);
			foreach (var (hex, _) in new MapService(game.BoardState.Map).GetHexesReachableBy(boosted)
				.Where(o => o.hex.PlanetType is PlanetType.Transdim or PlanetType.Asteroids && !o.hex.Buildings.Any()))
			{
				hex.Buildings.Add(Building.Factory.Create(BuildingType.Mine, other, hex.Id, hex.PlanetType));
			}
			Assert.Empty(GaiaformingUtils.TransdimPlanetsInReach(game, boosted));
			var phantom = boosted.Clone();
			phantom.State.Resources.Qic += 2;
			Assert.NotEmpty(GaiaformingUtils.TransdimPlanetsInReach(game, phantom));
		}

		/// <summary>
		/// A mine of the player beside a free planet one terraforming step from their home type (in range with no Q.I.C.: with
		/// one free step, its mine costs 1 ore and 2 credits), and a trading station of theirs on a free planet near the mine.
		/// </summary>
		private static (string Mine, string TradingStation, string OneStepPlanet) ArrangeBuildings(GaiaProjectGame game, PlayerInGame player)
		{
			var mapService = new MapService(game.BoardState.Map);
			static bool IsFreeOrdinaryPlanet(Hex h) => h.PlanetType is { } type && type <= PlanetType.Ice && !h.Buildings.Any();
			var placement = game.BoardState.Map.Hexes
				.Where(IsFreeOrdinaryPlanet)
				.Where(h =>
				{
					TerraformationUtils.GetActualTerraformationCost(player, h.PlanetType!.Value, out var steps);
					return steps == 1;
				})
				.SelectMany(planet => mapService.FindHexesWithinDistance(planet, 1).Where(IsFreeOrdinaryPlanet).Select(mine => (planet, mine)))
				.SelectMany(o => mapService.FindHexesWithinDistance(o.mine, 2).Where(IsFreeOrdinaryPlanet).Where(h => h.Id != o.planet.Id)
					.Select(station => (o.planet, o.mine, station)))
				.First();
			placement.mine.Buildings.Add(Building.Factory.Create(BuildingType.Mine, player, placement.mine.Id, placement.mine.PlanetType));
			placement.station.Buildings.Add(Building.Factory.Create(BuildingType.TradingStation, player, placement.station.Id, placement.station.PlanetType));
			player.State.Buildings.Mines++;
			player.State.Buildings.TradingStations++;
			return (placement.mine.Id, placement.station.Id, placement.planet.Id);
		}

		private static ShipState Ship(GaiaProjectGame game, Spaceship ship) => game.BoardState.LostFleet!.Ships.Single(s => s.Id == ship);

		private static void PutAShuttle(GaiaProjectGame game, Spaceship ship, string playerId)
		{
			var state = Ship(game, ship);
			state.Shuttles.Add(new ShuttleOnShip { PlayerId = playerId, Space = LostFleetRules.LowestFreeSpace(state) });
		}

		private static Hex Hex(GaiaProjectGame game, string id) => game.BoardState.Map.Hexes.Single(h => h.Id == id);

		/// <summary>Changes the stored game and the stored state of the active player.</summary>
		private async Task Arrange(InMemoryGameData data, Action<GaiaProjectGame, PlayerInGame> change)
		{
			var game = await data.GetGame(gameId);
			change(game, game.GetPlayer(active));
			await data.SaveGame(game);
		}

		/// <summary>The engine accepts the move, played on a copy of the stored game.</summary>
		private async Task Accepted(InMemoryGameData data, PlayerAction action, string context)
		{
			var copy = new InMemoryGameData();
			copy.CopyFrom(data);
			action.PlayerId = active;
			var result = await Manager(copy).HandleAction(gameId, action);
			Assert.True(result.Handled, $"{context}: {action.Type} {action}: {result.ErrorMessage}");
		}

		private static string ShipAction(Spaceship ship, int space) =>
			$$"""{"Type":{{(int)ActionType.ShipAction}},"Ship":{{(int)ship}},"Space":{{space}}}""";

		private static JToken? Offered(JToken activePlayer, ActionType type) =>
			((JArray)activePlayer["availableActions"]!).SingleOrDefault(a => (int)a["type"]! == (int)type);

		/// <summary>The moves offered, but the conversions.</summary>
		private static List<JToken> Moves(JToken activePlayer) =>
			((JArray)activePlayer["availableActions"]!).Where(a => (int)a["type"]! != (int)ActionType.Conversions).ToList();

		private static List<(Spaceship Ship, int Space, string Cost, int? PowerToBurn)> OfferedSpaces(JToken activePlayer)
		{
			var offer = Offered(activePlayer, ActionType.ShipAction);
			if (offer == null)
			{
				return new();
			}
			Assert.Equal("Spaceship action", (string)offer["description"]!);
			return offer["interactionState"]!["clickableShipActions"]!
				.Select(s => ((Spaceship)(int)s["ship"]!, (int)s["space"]!, (string)s["cost"]!, (int?)s["powerToBurn"]))
				.ToList();
		}

		private static JToken ShownShip(JArray ships, Spaceship ship) => ships.Single(s => (int)s["id"]! == (int)ship);

		/// <summary>The game view, as the active player sees it.</summary>
		private async Task<JToken> View(SnapshotServer on)
		{
			using var response = await on.Send(HttpMethod.Get, $"{Games}/Game/{gameId}", active);
			var body = await response.Content.ReadAsStringAsync();
			Assert.True(response.StatusCode == HttpStatusCode.OK, $"Game: {(int)response.StatusCode} {body}");
			return JsonContract.Parse(body);
		}

		private async Task<JToken> ActivePlayer(SnapshotServer on)
		{
			var activePlayer = (await View(on))["activePlayer"]!;
			Assert.Equal(active, (string)activePlayer["id"]!);
			return activePlayer;
		}

		private async Task Play(SnapshotServer on, string action, bool handled)
		{
			using var response = await on.Send(HttpMethod.Post, $"{Games}/Action/{gameId}", active, action);
			var body = await response.Content.ReadAsStringAsync();
			Assert.True(response.StatusCode == HttpStatusCode.OK && (bool)JsonContract.Parse(body)["handled"]! == handled,
				$"{action}: {(int)response.StatusCode} {body}, expected handled {handled}");
		}
	}
}
