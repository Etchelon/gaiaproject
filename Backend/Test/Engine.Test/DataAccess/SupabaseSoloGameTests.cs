using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using GaiaProject.Engine.DataAccess;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Automa;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Players;
using Xunit;

namespace Engine.Test.DataAccess
{
	[Trait("Category", "LocalSupabase")]
	public class SupabaseSoloGameTests : IClassFixture<LocalSupabaseFixture>
	{
		private readonly LocalSupabaseFixture _fixture;

		public SupabaseSoloGameTests(LocalSupabaseFixture fixture)
		{
			_fixture = fixture;
		}

		[Fact]
		public async Task PlayerIdsHoldPeopleOnly()
		{
			var profile = (await _fixture.CreateUserWithProfile("solo")).ToString();
			var game = new GaiaProjectGame
			{
				Name = $"Solo game {Guid.NewGuid():N}",
				CreatedBy = profile,
				Created = DateTime.UtcNow,
				CurrentPhaseId = GamePhase.Setup,
				Players = new List<PlayerInGame>
				{
					new PlayerInGame { Id = profile, Username = profile, InitialOrder = 1, Actions = new ActionState() },
					new PlayerInGame
					{
						Id = PlayerInGame.AutomaId,
						Username = PlayerInGame.AutomaId,
						InitialOrder = 2,
						RaceId = Race.Firaks,
						State = Factory.InitialAutomaState(Race.Firaks, AutomaDifficulty.Automa, Expansion.None),
						Automa = AutomaDecks.Deal(AutomaDifficulty.Automa, new Random(1)),
						Actions = new ActionState()
					}
				},
				Options = new GameOptions { GameName = "Solo", Automa = new AutomaOptions { Faction = Race.Firaks } },
				GameLogs = new List<GameLog>()
			};

			var id = await new SupabaseGameDataProvider(_fixture.Client).CreateGame(game);

			var playerIds = await _fixture.Rest.GetFromJsonAsync<JsonElement>($"games?id=eq.{id}&select=player_ids");
			Assert.Equal($"[{{\"player_ids\":[\"{profile}\"]}}]", playerIds.GetRawText().Replace(" ", ""));
			var stored = await new SupabaseGameDataProvider(_fixture.Client).GetGame(id);
			Assert.Equal(new[] { profile, PlayerInGame.AutomaId }, stored.Players.Select(p => p.Id));
		}
	}
}
