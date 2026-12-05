using System;
using System.Linq;
using Engine.Test.Logic.ActionHandlers;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Automa;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Board;
using GaiaProject.Engine.Model.Players;
using GaiaProject.Engine.Model.Rounds;

namespace Engine.Test.Logic.Automa
{
	/// <summary>
	/// Hand-made solo games in the rounds phase, on the fixed two-player map with every planet removed,
	/// so that a test places exactly the planets and buildings it reads.
	/// </summary>
	public static class SoloGames
	{
		public const string PersonId = "Person";

		public static GaiaProjectGame Rounds(Race automaFaction, Race personRace, AutomaDifficulty difficulty = AutomaDifficulty.Automa, int round = 1)
		{
			var person = new PlayerInGame
			{
				Id = PersonId,
				Username = PersonId,
				InitialOrder = 1,
				RaceId = personRace,
				State = Factory.InitialPlayerState(personRace, 1),
				Actions = new ActionState()
			};
			person.Actions.MustTakeMainAction();
			var automa = new PlayerInGame
			{
				Id = PlayerInGame.AutomaId,
				Username = PlayerInGame.AutomaId,
				InitialOrder = 2,
				RaceId = automaFaction,
				State = Factory.InitialAutomaState(automaFaction, difficulty, Expansion.None),
				Automa = AutomaDecks.Deal(difficulty, new Random(1)),
				Actions = new ActionState()
			};

			var board = new TestBoardProvider(new[] { PersonId, PlayerInGame.AutomaId }).Board;
			board.Map.Hexes.ForEach(h => h.PlanetType = null);
			var game = new GaiaProjectGame
			{
				Id = "SoloGame",
				Name = "Solo",
				Players = new[] { person, automa }.ToList(),
				CurrentPhaseId = GamePhase.Rounds,
				Options = new GameOptions { Automa = new AutomaOptions { Faction = automaFaction, Difficulty = difficulty } },
				BoardState = board,
				Rounds = new RoundsPhase { SubPhase = RoundSubPhase.Actions, CurrentRound = round }
			};
			HoldBooster(game, person, 0);
			HoldBooster(game, automa, 1);
			return game;
		}

		public static Hex At(GaiaProjectGame game, int row, int column) =>
			game.BoardState.Map.Hexes.Single(h => h.Row == row && h.Column == column);

		public static Hex Planet(GaiaProjectGame game, int row, int column, PlanetType type)
		{
			var hex = At(game, row, column);
			hex.PlanetType = type;
			return hex;
		}

		public static void Build(GaiaProjectGame game, string playerId, int row, int column, BuildingType type)
		{
			var owner = game.GetPlayer(playerId);
			var hex = At(game, row, column);
			hex.PlanetType ??= TerraformationUtils.GetRaceNativePlanetType(owner.RaceId!.Value);
			var isNewPlanet = hex.Buildings.All(b => b.PlayerId != playerId);
			hex.Buildings.Add(Building.Factory.Create(type, owner, hex.Id, hex.PlanetType));

			var state = owner.State;
			var buildings = state.Buildings;
			switch (type)
			{
				case BuildingType.Mine: ++buildings.Mines; break;
				case BuildingType.TradingStation: ++buildings.TradingStations; break;
				case BuildingType.ResearchLab: ++buildings.ResearchLabs; break;
				case BuildingType.PlanetaryInstitute: buildings.PlanetaryInstitute = true; break;
				case BuildingType.AcademyLeft: buildings.AcademyLeft = true; break;
				case BuildingType.AcademyRight: buildings.AcademyRight = true; break;
				default: throw new ArgumentOutOfRangeException(nameof(type), type, "Only structures on planets are built here.");
			}
			if (!state.ColonizedSectors.Contains(hex.SectorId))
			{
				state.ColonizedSectors.Add(hex.SectorId);
			}
			var planetType = hex.PlanetType == PlanetType.Transdim ? PlanetType.Gaia : hex.PlanetType.Value;
			if (isNewPlanet && planetType == PlanetType.Gaia)
			{
				++state.GaiaPlanets;
			}
			if (!state.KnownPlanetTypes.Contains(planetType))
			{
				state.KnownPlanetTypes.Add(planetType);
			}
		}

		public static void Deck(GaiaProjectGame game, int round, params int[] cards)
		{
			game.GetPlayer(PlayerInGame.AutomaId).Automa.Decks[round - 1].Cards = cards.ToList();
		}

		private static void HoldBooster(GaiaProjectGame game, PlayerInGame player, int position)
		{
			var booster = game.BoardState.RoundBoosters.AvailableRoundBooster[position];
			booster.PlayerId = player.Id;
			player.State.RoundBooster = new RoundBooster { Id = booster.Id, Used = false };
		}
	}
}
