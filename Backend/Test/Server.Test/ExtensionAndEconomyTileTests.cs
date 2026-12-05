using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using GaiaProject.Core.Logic;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic;
using GaiaProject.Engine.Logic.Board.Map;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Decisions;
using GaiaProject.Engine.Model.Players;
using Microsoft.Extensions.Logging.Abstractions;
using Newtonsoft.Json.Linq;
using Server.Test.Fakes;
using Xunit;

namespace Server.Test
{
	/// <summary>
	/// The scoring board extension and the adjusted Economy tile through the routes (LF p.5, p.6, p.10): what the board's view
	/// shows, the extension's advanced tile offered in a tile choice to a player who meets its condition (and accepted when
	/// posted), the VP of the Economy tile's VP side in the income, and nothing new in a game without the pieces. The Lost
	/// Fleet game is created as ExploreSpaceshipTests creates it, from the robot's setup lost-fleet-2p.json, which names the
	/// Economy tile's power side (0) and the extension's tile 3 (Immediate2PointsPerMine). It is then arranged in storage.
	/// </summary>
	public class ExtensionAndEconomyTileTests : IAsyncLifetime
	{
		private const string Games = "api/GaiaProject";
		private const AdvancedTechnologyTileType ExtensionTile = AdvancedTechnologyTileType.Immediate2PointsPerMine;
		private const StandardTechnologyTileType Covered = StandardTechnologyTileType.Immediate7Points;

		private readonly Recording users = Recording.Load("opening-2p");
		private SnapshotServer server = null!;
		private string gameId = null!;
		/// <summary>The first player of round 1, who owes the turn's action.</summary>
		private string active = null!;

		public async Task InitializeAsync()
		{
			server = new SnapshotServer(new InMemoryGameData(), UserData());
			var (creator, invited) = GamesTests.CreatorAndOther(users);
			var setup = File.ReadAllText(Path.Combine(DictatedSetupTests.RepositoryRoot(), "scripts", "fixtures", "setups", "lost-fleet-2p.json")).Trim();
			var command = $$$"""{"playerIds":["{{{invited}}}"],"options":{"factionSelectionMode":0,"turnOrderSelectionMode":0,"auction":false,"rotateSectorsInSetup":false,"mapShape":1,"startingVPs":10,"gameName":"extension","expansion":1},"setup":{{{setup}}}}""";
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
			active = started.ActivePlayer.Id;
		}

		public Task DisposeAsync()
		{
			server.Dispose();
			return Task.CompletedTask;
		}

		[Fact]
		public async Task TheBoardShowsTheExtensionAndTheEconomyTile()
		{
			var board = (await View(server))["boardState"]!;
			var extension = (JObject)board["extension"]!;
			Assert.Equal((int)ExtensionSide.VictoryPoints, (int)extension["side"]!);
			Assert.Equal((int)ExtensionTile, (int)extension["advancedTile"]!);
			Assert.Equal((int)EconomyTileSide.Power, (int)board["researchBoard"]!["economyTile"]!);

			// A tile taken leaves the extension, whose side stays
			await Arrange((game, _) => game.BoardState.LostFleet!.Extension.IsAdvancedTileAvailable = false);
			extension = (JObject)(await View(server))["boardState"]!["extension"]!;
			Assert.False(extension.ContainsKey("advancedTile"));
			Assert.Equal((int)ExtensionSide.VictoryPoints, (int)extension["side"]!);
		}

		/// <summary>
		/// A game of 3 seats created with a setup that names the extension's side of 3 Exploration Shuttles (LF p.5) shows that
		/// side. opening-2p has two players: the third is a copy of its second one under a new id.
		/// </summary>
		[Fact]
		public async Task ADictatedThreeSeatGameShowsTheShuttlesSide()
		{
			var (creator, invited) = GamesTests.CreatorAndOther(users);
			var profiles = (JArray)users.Created["players"]!.DeepClone();
			var third = (JObject)profiles.Single(p => (string)p["id"]! == invited).DeepClone();
			third["id"] = "00000000-0000-4000-8000-000000000003";
			third["username"] = "seat3";
			profiles.Add(third);
			using var threeSeats = new SnapshotServer(new InMemoryGameData(), new InMemoryUserData(profiles));
			var command = $$$"""{"playerIds":["{{{invited}}}","{{{third["id"]}}}"],"options":{"factionSelectionMode":0,"turnOrderSelectionMode":0,"auction":false,"rotateSectorsInSetup":false,"mapShape":1,"startingVPs":10,"gameName":"extension","expansion":1},"setup":{"extensionSide":1}}""";
			// The side is drawn at random with 3 seats, so one game would catch a dropped dictation only half the time
			for (var i = 0; i < DictatedGames; i++)
			{
				using var created = await threeSeats.Send(HttpMethod.Post, $"{Games}/CreateGame", creator, command);
				var body = await created.Content.ReadAsStringAsync();
				Assert.True(created.StatusCode == HttpStatusCode.OK, $"CreateGame: {(int)created.StatusCode} {body}");
				var id = (string)JsonContract.Parse(body)["id"]!;

				using var response = await threeSeats.Send(HttpMethod.Get, $"{Games}/Game/{id}", creator);
				var view = await response.Content.ReadAsStringAsync();
				Assert.True(response.StatusCode == HttpStatusCode.OK, $"Game: {(int)response.StatusCode} {view}");
				var game = JsonContract.Parse(view);
				Assert.Equal(3, ((JArray)game["players"]!).Count);
				Assert.True((int)ExtensionSide.Shuttles == (int)game["boardState"]!["extension"]!["side"]!, $"game {i + 1}: the side {game["boardState"]!["extension"]!["side"]}, not the dictated Shuttles side");
			}
		}

		private const int DictatedGames = 20;

		[Fact]
		public async Task TheExtensionsTileIsOfferedWith25VpAndAcceptedWhenPosted()
		{
			// LF p.10: 24 VP are not enough; nor are 25 without a token green side up or a standard tile to cover. On copies of
			// the stored game. 24 VP: not offered, and the post is refused
			var poor = Copy();
			await Arrange(poor, (_, player) => ReadyForATile(player, points: 24));
			using (var onACopy = new SnapshotServer(poor, UserData()))
			{
				Assert.Empty(ClickableAdvancedTiles(await ActivePlayer(onACopy)));
				var answer = await Post(onACopy, ChooseTheExtensionsTile);
				Assert.False((bool)answer["handled"]!);
				Assert.Contains("at least 25 VP", (string)answer["errorMessage"]!);
			}

			// 25 VP and the token gray side up
			var gray = Copy();
			await Arrange(gray, (_, player) =>
			{
				ReadyForATile(player, points: 25);
				player.State.FederationTokens.Single().UsedForTechOrAdvancedTile = true;
			});
			using (var onACopy = new SnapshotServer(gray, UserData()))
			{
				Assert.Empty(ClickableAdvancedTiles(await ActivePlayer(onACopy)));
			}

			// 25 VP and no standard tile to cover
			var bare = Copy();
			await Arrange(bare, (_, player) =>
			{
				ReadyForATile(player, points: 25);
				player.State.StandardTechnologyTiles.Clear();
			});
			using (var onACopy = new SnapshotServer(bare, UserData()))
			{
				Assert.Empty(ClickableAdvancedTiles(await ActivePlayer(onACopy)));
			}

			// 25 VP: offered and accepted. LF p.10: at least 25 VP in place of level 4 or 5 of an area; a federation token to
			// flip and a standard tile to cover
			await Arrange((_, player) => ReadyForATile(player, points: 25));
			Assert.Equal(new[] { (int)ExtensionTile }, ClickableAdvancedTiles(await ActivePlayer(server)));

			await Play(server, ChooseTheExtensionsTile, handled: true);

			var view = await View(server);
			Assert.False(((JObject)view["boardState"]!["extension"]!).ContainsKey("advancedTile"));
			var tile = PlayerState(view, active)["technologyTiles"]!.Single(t => (int)t["id"]! == (int)Covered);
			Assert.Equal((int)ExtensionTile, (int)tile["coveredByAdvancedTile"]!);
			// RB p.13: then a research step in an area of the player's choice
			var decision = view["activePlayer"]!["pendingDecision"]!;
			Assert.Equal((int)PendingDecisionType.FreeTechnologyStep, (int)decision["type"]!);
			Assert.NotEmpty(decision["interactionState"]!["clickableResearchTracks"]!);
		}

		[Fact]
		public async Task TheVpOfTheEconomyTileAreInTheIncome()
		{
			// LF art Overlays/EconomyVP.webp: level 3 of the Economy area earns 1 VP on that side
			await Arrange((game, player) =>
			{
				game.BoardState.LostFleet!.EconomyTile = EconomyTileSide.VictoryPoints;
				player.State.ResearchAdvancements.Single(adv => adv.Track == ResearchTrackType.Economy).Steps = 2;
				player.State.Resources.Knowledge = 4;
			});
			Assert.False(Income(await View(server), active).ContainsKey("points"));

			// As research-technology.workflow.ts posts it
			await Play(server, $$"""{"Type":{{(int)ActionType.ResearchTechnology}},"Track":{{(int)ResearchTrackType.Economy}}}""", handled: true);

			Assert.Equal(1, (int)Income(await View(server), active)["points"]!);
		}

		[Fact]
		public async Task NothingNewWithoutThePieces()
		{
			foreach (var name in new[] { "opening-2p", "opening-solo-lost-fleet" })
			{
				var recording = Recording.Load(name);
				await SnapshotServer.Replay(recording, async (on, index, _) =>
				{
					if (index != recording.Lines.Count - 1)
					{
						return;
					}
					foreach (var viewer in recording.Players)
					{
						using var response = await on.Send(HttpMethod.Get, $"{Games}/Game/{recording.GameId}", viewer);
						var body = await response.Content.ReadAsStringAsync();
						Assert.True(response.StatusCode == HttpStatusCode.OK, $"{name}: {body}");
						AssertNoPieces(JsonContract.Parse(body), name);
					}
				});
			}

			// This class's game as a game set up before the pieces
			await Arrange((game, _) => (game.BoardState.LostFleet!.Extension, game.BoardState.LostFleet.EconomyTile) = (null, null));
			AssertNoPieces(await View(server), "the game without the pieces");

			// No research level of 4 or 5: with 25 VP, a green token and a standard tile, no advanced tile is offered
			await Arrange((_, player) => ReadyForATile(player, points: 25));
			Assert.Empty(ClickableAdvancedTiles(await ActivePlayer(server)));
		}

		private static void AssertNoPieces(JToken view, string context)
		{
			var board = (JObject)view["boardState"]!;
			Assert.False(board.ContainsKey("extension"), $"{context}: extension");
			Assert.False(((JObject)board["researchBoard"]!).ContainsKey("economyTile"), $"{context}: economyTile");
			foreach (var player in (JArray)view["players"]!)
			{
				if (player["state"] is JObject { } state && state["income"] is JObject income)
				{
					Assert.False(income.ContainsKey("points"), $"{context}: points in the income of {player["id"]}");
				}
			}
		}

		private InMemoryUserData UserData() => new((JArray)users.Created["players"]!);

		private static GameManager Manager(InMemoryGameData data) =>
			new(NullLogger<GameManager>.Instance, data, new UserManager(new InMemoryUserData()));

		private InMemoryGameData Copy()
		{
			var copy = new InMemoryGameData();
			copy.CopyFrom(server.GameData);
			return copy;
		}

		/// <summary>
		/// The player owns the standard tile Covered and a federation token green side up, has the VP given and no research
		/// level of 4 or 5, and must choose a tech tile, as after an upgrade to a research lab.
		/// </summary>
		private static void ReadyForATile(PlayerInGame player, int points)
		{
			var state = player.State;
			Assert.All(state.ResearchAdvancements, adv => Assert.True(adv.Steps < 4, $"{adv.Track} at level {adv.Steps}"));
			state.Points = points;
			state.StandardTechnologyTiles.Add(new StandardTechnologyTile { Id = Covered });
			state.FederationTokens.Add(FederationToken.FromBonus(FederationTokenType.Credits));
			player.Actions.HasPerformedMainAction = true;
			player.Actions.MustTakeDecision(new ChooseTechnologyTileDecision().ForPlayer(player.Id));
		}

		private static string ChooseTheExtensionsTile =>
			$$"""{"Type":{{(int)ActionType.ChooseTechnologyTile}},"TileId":{{(int)ExtensionTile}},"Advanced":true,"CoveredTileId":{{(int)Covered}}}""";

		private Task Arrange(Action<GaiaProjectGame, PlayerInGame> change) => Arrange(server.GameData, change);

		/// <summary>Changes the stored game and the stored state of the active player.</summary>
		private async Task Arrange(InMemoryGameData data, Action<GaiaProjectGame, PlayerInGame> change)
		{
			var game = await data.GetGame(gameId);
			change(game, game.GetPlayer(active));
			await data.SaveGame(game);
		}

		private static List<int> ClickableAdvancedTiles(JToken activePlayer)
		{
			var decision = activePlayer["pendingDecision"]!;
			Assert.Equal((int)PendingDecisionType.ChooseTechnologyTile, (int)decision["type"]!);
			return decision["interactionState"]!["clickableAdvancedTiles"]!.Select(t => (int)t).ToList();
		}

		private static JToken PlayerState(JToken view, string playerId) =>
			((JArray)view["players"]!).Single(p => (string)p["id"]! == playerId)["state"]!;

		private static JObject Income(JToken view, string playerId) => (JObject)PlayerState(view, playerId)["income"]!;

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

		/// <summary>The engine's answer to the active player's post.</summary>
		private async Task<JToken> Post(SnapshotServer on, string action)
		{
			using var response = await on.Send(HttpMethod.Post, $"{Games}/Action/{gameId}", active, action);
			var body = await response.Content.ReadAsStringAsync();
			Assert.True(response.StatusCode == HttpStatusCode.OK, $"{action}: {(int)response.StatusCode} {body}");
			return JsonContract.Parse(body);
		}

		private async Task Play(SnapshotServer on, string action, bool handled)
		{
			var answer = await Post(on, action);
			Assert.True((bool)answer["handled"]! == handled, $"{action}: {answer}, expected handled {handled}");
		}
	}
}
