using System.Collections.Generic;
using System.Linq;
using Engine.Test.Logic.ActionHandlers;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.FederationRules;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Board;
using GaiaProject.Engine.Model.Players;
using GaiaProject.Engine.Model.Rounds;

namespace Engine.Test.Logic.FederationRules
{
	/// <summary>
	/// A game on the 2-player introductory map (unrotated, so hex ids are fixed) with one player whose structures a test
	/// places. The map facts the tests use (RB p.4): 3-16 touches the planet 3-18 and the spaces 3-13 and 3-14; 3-14 touches
	/// 3-12 and 3-18; 3-13 touches 4-0, which touches 4-4; 3-10 touches 3-12 and is joined to 3-18 by the spaces 3-17 and 3-15.
	/// </summary>
	internal sealed class FederationScene
	{
		private const string OtherPlayerId = "Other";
		private readonly PlayerInGame _player;

		public GaiaProjectGame Game { get; }
		public string PlayerId => _player.Id;

		private FederationScene(Race race)
		{
			var board = new TestBoardProvider(new[] { "Player", OtherPlayerId }).Board;
			_player = NewPlayer("Player", 1, race);
			Game = new GaiaProjectGame
			{
				Id = "FederationScene",
				Name = "Federation scene",
				Players = new List<PlayerInGame> { _player },
				CurrentPhaseId = GamePhase.Rounds,
				BoardState = board,
				Rounds = new RoundsPhase { SubPhase = RoundSubPhase.Actions, CurrentRound = 1 },
			};
		}

		public static FederationScene For(Race race) => new FederationScene(race);

		/// <summary>A building on the hex, counted in the player's buildings; a Lost Planet also gives the hex its planet type.</summary>
		public FederationScene Build(string hexId, BuildingType type) => Place(_player, hexId, type);

		public FederationScene OtherPlayerBuilds(Race race, string hexId, BuildingType type)
		{
			var other = Game.Players.SingleOrDefault(p => p.Id == OtherPlayerId);
			if (other == null)
			{
				other = NewPlayer(OtherPlayerId, 2, race);
				Game.Players.Add(other);
			}
			return Place(other, hexId, type);
		}

		public FederationScene Power(int bowl1, int bowl2, int bowl3)
		{
			var power = _player.State.Resources.Power;
			power.Bowl1 = bowl1;
			power.Bowl2 = bowl2;
			power.Bowl3 = bowl3;
			return this;
		}

		public FederationScene Qic(int qic)
		{
			_player.State.Resources.Qic = qic;
			return this;
		}

		public FederationScene SatellitesBuilt(int count)
		{
			_player.State.Buildings.Satellites = count;
			return this;
		}

		/// <summary>A federation of hexes already built; a hex with no building of the player gets a satellite.</summary>
		public FederationScene ExistingFederation(params string[] hexIds)
		{
			foreach (var hexId in hexIds.Where(id => !HexOf(id).Buildings.Any(b => b.PlayerId == PlayerId)))
			{
				Place(_player, hexId, BuildingType.Satellite);
			}
			var hexes = hexIds.Select(HexOf).ToList();
			var federation = Federation.FromBuildings(PlayerId, _player.State.Federations.Count + 1, hexes);
			_player.State.Federations.Add(federation);
			return this;
		}

		public FederationScene Token(FederationTokenType type)
		{
			_player.State.FederationTokens.Add(FederationToken.FromBonus(type));
			return this;
		}

		public FederationScene Brainstone(PowerPools.BrainstoneLocation location)
		{
			_player.State.Resources.Power.Brainstone = location;
			return this;
		}

		public FederationFinder Finder() => new FederationFinder(Game, PlayerId);

		private Hex HexOf(string hexId) => Game.BoardState.Map.Hexes.Single(h => h.Id == hexId);

		private FederationScene Place(PlayerInGame owner, string hexId, BuildingType type)
		{
			var hex = HexOf(hexId);
			var buildings = owner.State.Buildings;
			if (type == BuildingType.LostPlanet)
			{
				hex.PlanetType = PlanetType.LostPlanet;
				buildings.HasLostPlanet = true;
			}
			hex.Buildings.Add(Building.Factory.Create(type, owner, hexId, hex.PlanetType));
			switch (type)
			{
				case BuildingType.Mine: ++buildings.Mines; break;
				case BuildingType.TradingStation: ++buildings.TradingStations; break;
				case BuildingType.ResearchLab: ++buildings.ResearchLabs; break;
				case BuildingType.PlanetaryInstitute: buildings.PlanetaryInstitute = true; break;
				case BuildingType.AcademyLeft: buildings.AcademyLeft = true; break;
				case BuildingType.AcademyRight: buildings.AcademyRight = true; break;
				case BuildingType.Satellite: ++buildings.Satellites; break;
				case BuildingType.IvitsSpaceStation: ++buildings.IvitsSpaceStations; break;
			}
			return this;
		}

		private static PlayerInGame NewPlayer(string id, int order, Race race) => new PlayerInGame
		{
			Id = id,
			Username = id,
			InitialOrder = order,
			RaceId = race,
			State = Factory.InitialPlayerState(race, order),
			Actions = new ActionState(),
		};
	}
}
