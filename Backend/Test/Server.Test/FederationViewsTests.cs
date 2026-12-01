using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using GaiaProject.Engine.DataAccess;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Board.Map;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Board;
using GaiaProject.Engine.Model.Players;
using Newtonsoft.Json.Linq;
using Server.Test.Fakes;
using Xunit;

namespace Server.Test
{
	/// <summary>
	/// What the game view offers of the "form a federation" action, and the CheckFederation route, on opening-2p at its
	/// last line with the active player's buildings replaced by three structures that make one federation with a satellite.
	/// </summary>
	public class FederationViewsTests
	{
		private const string Games = "api/GaiaProject";

		/// <summary>The structures and the space of the prepared game.</summary>
		private sealed record Spot(string PlanetaryInstitute, string TradingStation, string FarTradingStation, string Space);

		[Fact]
		public async Task FormFederationCarriesItsInfo()
		{
			var (recording, game, spot, activeId) = await Prepare();
			using var server = ServerOn(recording, game);

			var info = FormFederationInfo(await ViewAs(server, recording, activeId));

			Assert.NotNull(info);
			Assert.Equal(7, (int)info!["RequiredPower"]!);
			Assert.Equal(4, (int)info["MaxSatellites"]!);
			Assert.False((bool)info["MoreSuggestionsExist"]!);
			Assert.True((bool)info["SearchComplete"]!);
			var suggestion = Assert.Single(info["Suggestions"]!);
			Assert.Equal(new[] { spot.PlanetaryInstitute, spot.TradingStation, spot.FarTradingStation }.Order(StringComparer.Ordinal), suggestion["Buildings"]!.Select(b => (string)b!));
			// Any of the spaces between the structures will do: one is proposed
			var satellite = Assert.Single(suggestion["Satellites"]!);
			Assert.Contains((string)satellite!, info["SatelliteHexes"]!.Select(h => (string)h!));
			Assert.Equal(7, (int)suggestion["PowerValue"]!);
			Assert.Equal(2, info["Groups"]!.Count());
			Assert.Contains(spot.Space, info["SatelliteHexes"]!.Select(h => (string)h!));
		}

		[Fact]
		public async Task FormFederationIsNotOfferedWithoutATokenInTheSupply()
		{
			var (recording, game, _, activeId) = await Prepare();
			game.BoardState.Federations.Tokens.ForEach(pile => pile.Remaining = 0);
			using var server = ServerOn(recording, game);

			Assert.Null(FormFederationInfo(await ViewAs(server, recording, activeId)));
		}

		[Fact]
		public async Task ALegalSelectionIsValid()
		{
			var (recording, game, spot, activeId) = await Prepare();
			using var server = ServerOn(recording, game);
			var body = new { selectedBuildings = new[] { spot.PlanetaryInstitute, spot.TradingStation, spot.FarTradingStation }, selectedSatellites = new[] { spot.Space } };

			using var response = await server.Send(HttpMethod.Post, $"{Games}/CheckFederation/{recording.GameId}", activeId, body);

			response.EnsureSuccessStatusCode();
			var answer = JObject.Parse(await response.Content.ReadAsStringAsync());
			Assert.True((bool)answer["valid"]!, answer.ToString());
		}

		[Fact]
		public async Task APostedSuggestionFormsTheFederation()
		{
			var (recording, game, _, activeId) = await Prepare();
			var token = game.BoardState.Federations.Tokens.First(pile => pile.Remaining > 0).Type;
			using var server = ServerOn(recording, game);
			var suggestion = FormFederationInfo(await ViewAs(server, recording, activeId))!["Suggestions"]!.First();
			var buildings = suggestion["Buildings"]!.Select(b => (string)b!).ToArray();
			var satellites = suggestion["Satellites"]!.Select(s => (string)s!).ToArray();
			// As the website posts it: PascalCase keys
			var body = new { Type = (int)ActionType.FormFederation, SelectedBuildings = buildings, SelectedSatellites = satellites, SelectedFederationToken = (int)token };

			using var response = await server.Send(HttpMethod.Post, $"{Games}/Action/{recording.GameId}", activeId, body);

			response.EnsureSuccessStatusCode();
			var answer = JObject.Parse(await response.Content.ReadAsStringAsync());
			Assert.True((bool)answer["handled"]!, answer.ToString());
			var view = await ViewAs(server, recording, activeId);
			var player = view["players"]!.Single(pl => (string)pl["id"]! == activeId);
			Assert.Single(player["state"]!["federationTokens"]!, t => (int)t["id"]! == (int)token);
			var hexes = view["boardState"]!["map"]!["sectors"]!.SelectMany(s => s["hexes"]!).ToDictionary(h => (string)h["id"]!);
			foreach (var satellite in satellites)
			{
				Assert.Contains(hexes[satellite]["satellites"]!, b => (string)b["username"]! == (string)player["username"]!);
			}
		}

		/// <summary>
		/// The Ivits' "federation - outside" line with the lost planet inside the federation and a trading station outside:
		/// the outside part is counted on the map, as the federation's total is. (Counted from the player's building
		/// tallies it came out one short, the lost planet being in no tally: a lone mine outside showed as 0.)
		/// </summary>
		[Fact]
		public async Task TheIvitsLineCountsTheLostPlanetInsideTheirFederation()
		{
			var (recording, game, spot, activeId) = await Prepare();
			var ivits = game.ActivePlayer;
			ivits.RaceId = Race.Ivits;
			game.BoardState.Map.Hexes.Single(h => h.Id == spot.Space).PlanetType = PlanetType.LostPlanet;
			Place(game, ivits, spot.Space, BuildingType.LostPlanet);
			ivits.State.Buildings.HasLostPlanet = true;
			var inside = new[] { spot.PlanetaryInstitute, spot.TradingStation, spot.Space };
			ivits.State.Federations.Add(Federation.FromBuildings(ivits.Id, 1, game.BoardState.Map.Hexes.Where(h => inside.Contains(h.Id)).ToList()));
			using var server = ServerOn(recording, game);

			var view = await ViewAs(server, recording, activeId);

			var player = view["players"]!.Single(pl => (string)pl["id"]! == activeId);
			// Inside: planetary institute 3, trading station 2, lost planet 1. Outside: the far trading station, 2
			Assert.Equal("6 - 2", (string)player["state"]!["additionalInfo"]!);
		}

		/// <summary>The view's FormFederation action as the active player sees it, its additionalData parsed; null when it is not offered.</summary>
		private static JObject? FormFederationInfo(JObject view)
		{
			var action = view.Descendants().OfType<JProperty>()
				.Where(p => p.Name == "availableActions")
				.SelectMany(p => p.Value.Children<JObject>())
				.SingleOrDefault(a => (int)a["type"]! == (int)ActionType.FormFederation);
			return action == null ? null : JObject.Parse((string)action["additionalData"]!);
		}

		private static async Task<JObject> ViewAs(SnapshotServer server, Recording recording, string userId)
		{
			using var response = await server.Send(HttpMethod.Get, $"{Games}/Game/{recording.GameId}", userId);
			response.EnsureSuccessStatusCode();
			return JObject.Parse(await response.Content.ReadAsStringAsync());
		}

		private static SnapshotServer ServerOn(Recording recording, GaiaProjectGame game)
		{
			var gameData = new InMemoryGameData();
			gameData.Add(recording.GameId, GameDocumentSerializer.ToJson(game), GameDocumentSerializer.ToJson(new InitialGaiaProjectGameState
			{
				Id = GameIds.New(),
				GameId = game.Id,
				Players = game.Players,
				BoardState = game.BoardState,
				Setup = game.Setup,
			}));
			return new SnapshotServer(gameData, new InMemoryUserData((JArray)recording.Created["players"]!));
		}

		/// <summary>
		/// opening-2p at its last line, the active player's buildings and federations replaced by a planetary institute
		/// and a trading station next to each other and a trading station one space from both, power tokens 4/0/0.
		/// </summary>
		private static async Task<(Recording recording, GaiaProjectGame game, Spot spot, string activeId)> Prepare()
		{
			var recording = Recording.Load("opening-2p");
			var storage = new InMemoryGameData();
			await SnapshotServer.Replay(recording, (server, index, _) =>
			{
				if (index == recording.Lines.Count - 1)
				{
					storage.CopyFrom(server.GameData);
				}
				return Task.CompletedTask;
			});
			var game = await storage.GetGame(recording.GameId);
			var active = game.ActivePlayer;
			Assert.NotNull(active);

			foreach (var hex in game.BoardState.Map.Hexes)
			{
				hex.Buildings.RemoveAll(b => b.PlayerId == active.Id);
			}
			var buildings = active.State.Buildings;
			buildings.Mines = 0;
			buildings.TradingStations = 1 + 1;
			buildings.PlanetaryInstitute = true;
			buildings.Satellites = 0;
			active.State.Federations.Clear();
			var power = active.State.Resources.Power;
			power.Bowl1 = 4;
			power.Bowl2 = 0;
			power.Bowl3 = 0;

			var spot = FindSpot(game);
			Place(game, active, spot.PlanetaryInstitute, BuildingType.PlanetaryInstitute);
			Place(game, active, spot.TradingStation, BuildingType.TradingStation);
			Place(game, active, spot.FarTradingStation, BuildingType.TradingStation);
			return (recording, game, spot, active.Id);
		}

		private static void Place(GaiaProjectGame game, PlayerInGame owner, string hexId, BuildingType type)
		{
			var hex = game.BoardState.Map.Hexes.Single(h => h.Id == hexId);
			hex.Buildings.Add(Building.Factory.Create(type, owner, hexId, hex.PlanetType));
		}

		/// <summary>Two free planets side by side and a third one space away from both: 3 + 2 + 2 power with one satellite between.</summary>
		private static Spot FindSpot(GaiaProjectGame game)
		{
			var map = new MapService(game.BoardState.Map);
			var free = game.BoardState.Map.Hexes.Where(h => h.PlanetType != null && h.PlanetType != PlanetType.LostPlanet && h.Buildings.Count == 0).ToList();
			var neighbours = game.BoardState.Map.Hexes.ToDictionary(h => h.Id, h => map.GetAdjacentHexes(h).Select(a => a.Id).ToHashSet());
			foreach (var x in free)
			foreach (var y in free.Where(y => neighbours[x.Id].Contains(y.Id)))
			foreach (var space in game.BoardState.Map.Hexes.Where(s => s.PlanetType == null && neighbours[s.Id].Contains(x.Id) && neighbours[s.Id].Contains(y.Id)))
			foreach (var z in free.Where(z => neighbours[space.Id].Contains(z.Id) && !neighbours[x.Id].Contains(z.Id) && !neighbours[y.Id].Contains(z.Id)))
			{
				return new Spot(x.Id, y.Id, z.Id, space.Id);
			}
			throw new InvalidOperationException("The map has no such three planets");
		}
	}
}
