using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using GaiaProject.Core.Logic;
using GaiaProject.Engine.DataAccess;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic;
using GaiaProject.Engine.Logic.ActionHandlers.Rounds;
using GaiaProject.Engine.Logic.Board.Map;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using Microsoft.Extensions.Logging.Abstractions;
using Newtonsoft.Json.Linq;
using Server.Test.Fakes;
using Xunit;

namespace Server.Test
{
	/// <summary>
	/// The special action of the new booster GaiaProjectActionGainPower through the routes (LF p.14): the booster offered when
	/// its Gaia project can start, the owed Gaia project offered with the planets the engine accepts, and a refused post when
	/// none can start. The 2-player game is created as ShipActionTests creates it (the robot's setup lost-fleet-2p.json), its
	/// round boosters named: the setup gives the first to the last player and GaiaProjectActionGainPower to the first player of
	/// round 1, who owes the turn's action. Positions are arranged in storage.
	/// </summary>
	public class GaiaBoosterTests : IAsyncLifetime
	{
		private const string Games = "api/GaiaProject";

		private readonly Recording users = Recording.Load("opening-2p");
		private SnapshotServer server = null!;
		private string gameId = null!;
		/// <summary>The first player of round 1, who holds the booster and owes the turn's action.</summary>
		private string active = null!;

		public async Task InitializeAsync()
		{
			server = new SnapshotServer(new InMemoryGameData(), UserData());
			var (creator, invited) = GamesTests.CreatorAndOther(users);
			var setup = JsonNode.Parse(File.ReadAllText(Path.Combine(DictatedSetupTests.RepositoryRoot(), "scripts", "fixtures", "setups", "lost-fleet-2p.json")))!.AsObject();
			setup["roundBoosters"] = new JsonArray(
				(int)RoundBoosterType.GainOreGainKnowledge, (int)RoundBoosterType.GaiaProjectActionGainPower,
				(int)RoundBoosterType.GainPowerTokensGainOre, (int)RoundBoosterType.GainCreditsGainQic,
				(int)RoundBoosterType.TerraformActionGainCredits);
			var command = $$$"""{"playerIds":["{{{invited}}}"],"options":{"factionSelectionMode":0,"turnOrderSelectionMode":0,"auction":false,"rotateSectorsInSetup":false,"mapShape":1,"startingVPs":10,"gameName":"gaia booster","expansion":1},"setup":{{{setup.ToJsonString()}}}}""";
			using var created = await server.Send(HttpMethod.Post, $"{Games}/CreateGame", creator, command);
			var body = await created.Content.ReadAsStringAsync();
			Assert.True(created.StatusCode == HttpStatusCode.OK, $"CreateGame: {(int)created.StatusCode} {body}");
			gameId = (string)JsonContract.Parse(body)["id"]!;

			var manager = new GameManager(NullLogger<GameManager>.Instance, server.GameData, new UserManager(new InMemoryUserData()));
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
			active = started.ActivePlayer.Id;
			Assert.Equal(RoundBoosterType.GaiaProjectActionGainPower, started.ActivePlayer.State.RoundBooster.Id);
		}

		public Task DisposeAsync()
		{
			server.Dispose();
			return Task.CompletedTask;
		}

		[Fact]
		public async Task TheBoostersGaiaProjectIsOfferedAndEveryOfferedPlanetIsAccepted()
		{
			// One Gaiaformer and 2 Q.I.C.: some Transdim planet is in reach wherever the setup put the player's mines
			await Arrange(server.GameData, (game, player) =>
			{
				var gaiaformer = player.State.Gaiaformers.OrderBy(gf => gf.Id).First();
				(gaiaformer.Unlocked, gaiaformer.Available) = (true, true);
				player.State.Resources.Qic = 2;
				Assert.NotEmpty(GaiaformingUtils.TransdimPlanetsInReach(game, player));
			});
			Assert.NotNull(Offered(await ActivePlayer(server), ActionType.UseRoundBooster));

			await Play(server, UseRoundBooster, handled: true);

			var moves = Moves(await ActivePlayer(server));
			Assert.Equal(new[] { (int)ActionType.StartGaiaProject }, moves.Select(m => (int)m["type"]!));
			var offered = moves.Single()["interactionState"]!["clickableHexes"]!
				.Select(h => ((string)h["id"]!, (int?)h["requiredQics"] ?? 0))
				.OrderBy(o => o.Item1)
				.ToList();
			var game = await server.GameData.GetGame(gameId);
			var inReach = GaiaformingUtils.TransdimPlanetsInReach(game, game.GetPlayer(active))
				.Select(o => (o.hex.Id, o.requiredQics))
				.OrderBy(o => o.Item1)
				.ToList();
			Assert.NotEmpty(offered);
			Assert.Equal(inReach, offered);

			foreach (var (hexId, _) in offered)
			{
				using var onACopy = new SnapshotServer(server.GameData, UserData());
				await Play(onACopy, $$"""{"Type":{{(int)ActionType.StartGaiaProject}},"HexId":"{{hexId}}"}""", handled: true);

				var shown = (await View(onACopy))["boardState"]!["map"]!["sectors"]!.SelectMany(s => s["hexes"]!).Single(h => (string)h["id"]! == hexId);
				Assert.True((bool)shown["wasGaiaformed"]!, $"{hexId} is not a Gaia planet after the Gaia project");
			}
		}

		[Fact]
		public async Task WithoutAnAvailableGaiaformerTheBoosterIsNotOfferedAndAPostIsRefused()
		{
			await Arrange(server.GameData, (_, player) =>
			{
				foreach (var gaiaformer in player.State.Gaiaformers)
				{
					gaiaformer.Available = false;
				}
				player.State.Resources.Qic = 2;
			});
			var activePlayer = await ActivePlayer(server);
			Assert.NotEmpty((JArray)activePlayer["availableActions"]!);
			Assert.Null(Offered(activePlayer, ActionType.UseRoundBooster));

			var before = GameDocumentSerializer.ToJson(await server.GameData.GetGame(gameId));
			using var response = await server.Send(HttpMethod.Post, $"{Games}/Action/{gameId}", active, UseRoundBooster);
			var body = await response.Content.ReadAsStringAsync();
			Assert.True(response.StatusCode == HttpStatusCode.OK, body);
			var answer = JsonContract.Parse(body);
			Assert.False((bool)answer["handled"]!);
			Assert.Contains("cannot start a Gaia project", (string)answer["errorMessage"]!);
			Assert.Equal(before, GameDocumentSerializer.ToJson(await server.GameData.GetGame(gameId)));
		}

		private static readonly string UseRoundBooster = $$"""{"Type":{{(int)ActionType.UseRoundBooster}}}""";

		private InMemoryUserData UserData() => new((JArray)users.Created["players"]!);

		/// <summary>Changes the stored game and the stored state of the active player.</summary>
		private async Task Arrange(InMemoryGameData data, Action<GaiaProjectGame, PlayerInGame> change)
		{
			var game = await data.GetGame(gameId);
			change(game, game.GetPlayer(active));
			await data.SaveGame(game);
		}

		private static JToken? Offered(JToken activePlayer, ActionType type) =>
			((JArray)activePlayer["availableActions"]!).SingleOrDefault(a => (int)a["type"]! == (int)type);

		/// <summary>The moves offered, but the conversions.</summary>
		private static JToken[] Moves(JToken activePlayer) =>
			((JArray)activePlayer["availableActions"]!).Where(a => (int)a["type"]! != (int)ActionType.Conversions).ToArray();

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
