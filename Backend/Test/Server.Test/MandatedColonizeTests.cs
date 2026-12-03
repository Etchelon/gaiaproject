using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using GaiaProject.Engine.DataAccess;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Players;
using Newtonsoft.Json.Linq;
using Server.Test.Fakes;
using Xunit;

namespace Server.Test
{
	/// <summary>
	/// The moves offered around a mine that an action calls for (a terraforming power action, booster 4's action): the colonize
	/// move comes with the conversions, and the planets, power actions and booster offered are those the player could pay for
	/// after every conversion. The position is the recorded game full-2p-b after line 20: the Nevlas (terraforming at 3 ore a
	/// step) take their turn in round 1, and the only planet in their range is the Desert 3-0, 3 steps away: with 1 step from
	/// the action, the mine costs 7 ore and 2 credits.
	/// </summary>
	public class MandatedColonizeTests : IAsyncLifetime
	{
		private const string RecordingName = "full-2p-b";
		private const string Desert = "3-0";
		private const int Gain1TerraformingStep = (int)PowerActionType.Gain1TerraformingStep;

		/// <summary>Replayed once for all the cases.</summary>
		private static readonly Lazy<Task<string>> AfterLine20 = new(() => DocumentAfter(Recording.Load(RecordingName), "line 20"));

		private readonly Recording recording = Recording.Load(RecordingName);
		private SnapshotServer server = null!;
		private string nevlas = null!;
		private string route = null!;

		public async Task InitializeAsync()
		{
			var gameData = new InMemoryGameData();
			gameData.Add(recording.GameId, await AfterLine20.Value, (string)recording.Created["initialStateDocument"]!);
			server = new SnapshotServer(gameData, new InMemoryUserData((JArray)recording.Created["players"]!));
			nevlas = recording.Players[1];
			route = $"api/GaiaProject/Game/{recording.GameId}";
			var game = await server.GameData.GetGame(recording.GameId);
			Assert.Equal((Race.Nevlas, nevlas), (game.CurrentPlayer.RaceId!.Value, game.CurrentPlayer.Id));
		}

		public Task DisposeAsync()
		{
			server.Dispose();
			return Task.CompletedTask;
		}

		[Fact]
		public async Task AfterTheTerraformingActionTheConversionsAreOfferedAndPayForTheMine()
		{
			// 6 ore, 2 credits and 6 power in area III: the action takes 3 power, and 3 power make the seventh ore
			await SetResources(ores: 6, credits: 2, bowl3: 6);
			Assert.Contains(Gain1TerraformingStep, await OfferedPowerActions());

			await Play($$"""{"Type":17,"Id":{{Gain1TerraformingStep}}}""", handled: true);

			var active = await ActivePlayer();
			Assert.EndsWith("should colonize a planet", (string)active["reason"]!);
			var actions = (JArray)active["availableActions"]!;
			Assert.Equal(new[] { (int)ActionType.ColonizePlanet, (int)ActionType.Conversions }, actions.Select(a => (int)a["type"]!));
			Assert.Equal(new[] { Desert }, actions[0]["interactionState"]!["clickableHexes"]!.Select(h => (string)h["id"]!));

			await Play($$"""{"Type":6,"HexId":"{{Desert}}","AndPass":false}""", handled: false);
			await Play($$"""{"Type":5,"Conversions":[{{(int)Conversion.PowerToOre}}]}""", handled: true);
			Assert.Equal((int)ActionType.ColonizePlanet, (int)(await ActivePlayer())["availableActions"]![0]!["type"]!);
			await Play($$"""{"Type":6,"HexId":"{{Desert}}","AndPass":false}""", handled: true);

			var game = await server.GameData.GetGame(recording.GameId);
			Assert.Equal(nevlas, game.BoardState.Map.Hexes.Single(h => h.Id == Desert).Buildings.Single().PlayerId);
		}

		[Fact]
		public async Task TheTerraformingActionIsNotOfferedWhenNoPlanetCouldBePaidForAfterItsPowerAndEveryConversion()
		{
			// 4 ore and 4 power: the 1 power left after the action makes no ore (3 short of 7 on the Desert) and no Q.I.C. (2
			// power for the Nevlas) to reach a farther planet
			await SetResources(ores: 4, credits: 2, bowl3: 4);

			Assert.DoesNotContain(Gain1TerraformingStep, await OfferedPowerActions());
		}

		[Fact]
		public async Task TheColonizeMoveOffersOnlyThePlanetsThatCouldBePaidForAfterEveryConversion()
		{
			// The mine is called for (as after the action), with 1 step: 6 ore and 3 power make the 7 ore; 4 ore and no power do not
			await MustColonizeWithOneStep(ores: 6, bowl3: 3);
			Assert.Equal(new[] { Desert }, (await ColonizeMove())["interactionState"]!["clickableHexes"]!.Select(h => (string)h["id"]!));

			await MustColonizeWithOneStep(ores: 4, bowl3: 0);
			Assert.Empty((JArray)(await ColonizeMove())["interactionState"]!["clickableHexes"]!);
		}

		[Theory]
		[InlineData(7, true)]
		[InlineData(4, false)]
		public async Task BoosterFoursActionIsOfferedOnlyWhenAPlanetCouldBePaidFor(int ores, bool offered)
		{
			// Booster 4's step leaves 2 steps on the Desert: 7 ore and 2 credits, with no power to convert
			await SetResources(ores: ores, credits: 2, bowl3: 0, booster: RoundBoosterType.TerraformActionGainCredits);

			var types = ((JArray)(await ActivePlayer())["availableActions"]!).Select(a => (int)a["type"]!);
			Assert.Equal(offered, types.Contains((int)ActionType.UseRoundBooster));
		}

		/// <summary>The Nevlas' resources, power tokens in area III only, no knowledge or Q.I.C. to convert.</summary>
		private async Task SetResources(int ores, int credits, int bowl3, RoundBoosterType? booster = null)
		{
			var game = await server.GameData.GetGame(recording.GameId);
			var state = game.GetPlayer(nevlas).State;
			state.Resources.Ores = ores;
			state.Resources.Credits = credits;
			state.Resources.Knowledge = 0;
			state.Resources.Qic = 0;
			state.Resources.Power.Bowl1 = 0;
			state.Resources.Power.Bowl2 = 0;
			state.Resources.Power.Bowl3 = bowl3;
			if (booster.HasValue)
			{
				state.RoundBooster = new RoundBooster { Id = booster.Value, Used = false };
			}
			await server.GameData.SaveGame(game);
		}

		/// <summary>The Nevlas must build the mine of a 1-step action, with 2 credits and the ore and power given.</summary>
		private async Task MustColonizeWithOneStep(int ores, int bowl3)
		{
			await SetResources(ores, 2, bowl3);
			var game = await server.GameData.GetGame(recording.GameId);
			var player = game.GetPlayer(nevlas);
			player.State.TempTerraformationSteps = 1;
			player.Actions.MustTakeAction(ActionType.ColonizePlanet);
			await server.GameData.SaveGame(game);
		}

		private async Task<JToken> ColonizeMove()
		{
			return ((JArray)(await ActivePlayer())["availableActions"]!).Single(a => (int)a["type"]! == (int)ActionType.ColonizePlanet);
		}

		private async Task<int[]> OfferedPowerActions()
		{
			var power = ((JArray)(await ActivePlayer())["availableActions"]!).Single(a => (int)a["type"]! == (int)ActionType.Power);
			return power["interactionState"]!["clickablePowerActions"]!.Select(pa => (int)pa["type"]!).ToArray();
		}

		/// <summary>The game view's active player, as the Nevlas see it.</summary>
		private async Task<JToken> ActivePlayer()
		{
			using var response = await server.Send(HttpMethod.Get, route, nevlas);
			var body = await response.Content.ReadAsStringAsync();
			Assert.True(response.StatusCode == HttpStatusCode.OK, $"{route}: {(int)response.StatusCode} {body}");
			var active = JsonContract.Parse(body)["activePlayer"]!;
			Assert.Equal(nevlas, (string)active["id"]!);
			return active;
		}

		private async Task Play(string action, bool handled)
		{
			using var response = await server.Send(HttpMethod.Post, $"api/GaiaProject/Action/{recording.GameId}", nevlas, action);
			var body = await response.Content.ReadAsStringAsync();
			Assert.True(response.StatusCode == HttpStatusCode.OK && (bool)JsonContract.Parse(body)["handled"]! == handled,
				$"{action}: {(int)response.StatusCode} {body}, expected handled {handled}");
		}

		/// <summary>The game document once the recording's line ending with the label is played.</summary>
		internal static async Task<string> DocumentAfter(Recording recording, string label)
		{
			string? document = null;
			await SnapshotServer.Replay(recording, async (server, _, where) =>
			{
				if (where.EndsWith(label, StringComparison.Ordinal))
				{
					document = GameDocumentSerializer.ToJson(await server.GameData.GetGame(recording.GameId));
				}
			});
			return document ?? throw new InvalidOperationException($"{recording.Name} has no {label}");
		}
	}
}
