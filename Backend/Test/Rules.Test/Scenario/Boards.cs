using System;
using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Commands;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Board.Map;
using GaiaProject.Engine.Logic.Catalog;
using GaiaProject.Engine.Model.Board;
using FederationSupply = GaiaProject.Engine.Model.Board.Federations;

namespace Rules.Test.Scenario
{
	/// <summary>
	/// Fixed boards: the same tiles and the same map every time, so a rule test can name hexes and tiles. Only the
	/// introductory map for now (RB p.4, sectors unrotated); the catalogue grows when a test needs another board.
	/// </summary>
	public static class Boards
	{
		private const int NumberOfRounds = 6;
		private const int NumberOfFinalScoringTiles = 2;
		private const int NumberOfFreeStandardTechnologyTiles = 3;
		private const int NumberOfFederationTokensPerType = 3;

		/// <summary>The side of the adjusted Economy tile every Lost Fleet game of the rule tests is created with.</summary>
		public const EconomyTileSide LostFleetEconomyTile = EconomyTileSide.Power;

		/// <summary>The advanced tech tile on the scoring board extension of every Lost Fleet game of the rule tests.</summary>
		public const AdvancedTechnologyTileType LostFleetExtensionTile = AdvancedTechnologyTileType.Immediate2PointsPerMine;

		/// <summary>The artifacts on the Twilight of every 2-player Lost Fleet game of the rule tests, in the order of its places.</summary>
		public static readonly ArtifactType[] LostFleetArtifacts = { ArtifactType.Immediate3Credits3Ores, ArtifactType.AsteroidMine };

		// The tiles every Lost Fleet game of the rule tests is created with unless the test names others: base tiles only, so
		// that the expansion's new tiles, shuffled into the draws, never change what an earlier test measures; round 1 scores
		// no mine and no research step, and no booster gives VP for passing.

		/// <summary>The round scoring tiles of rounds 1 to 6.</summary>
		public static readonly RoundScoringTileType[] LostFleetRoundTiles =
		{
			RoundScoringTileType.PointsPerTradingStation3, RoundScoringTileType.PointsPerMine2, RoundScoringTileType.PointsPerTradingStation4,
			RoundScoringTileType.PointsPerGaiaPlanet3, RoundScoringTileType.PointsPerGaiaPlanet4, RoundScoringTileType.PointsPerBigBuilding5,
		};

		/// <summary>The first and the second final scoring tile.</summary>
		public static readonly FinalScoringTileType[] LostFleetFinalTiles = { FinalScoringTileType.BuildingsOnTheMap, FinalScoringTileType.Satellites };

		/// <summary>The five round boosters of a 2-player game, the Automa counted as a player in the solo game.</summary>
		public static readonly RoundBoosterType[] LostFleetBoosters =
		{
			RoundBoosterType.GainOreGainKnowledge, RoundBoosterType.GainPowerTokensGainOre, RoundBoosterType.GainCreditsGainQic,
			RoundBoosterType.TerraformActionGainCredits, RoundBoosterType.BoostRangeGainPower,
		};

		// The home-planet hexes of each planet type, in the order the default setup takes them: first the hexes where the
		// rulebook's first game places its factions for that player count (RB p.7), then one hex per sector in the map's
		// sector order, so that the other starting mines never stand next to each other.

		/// <summary>2-player introductory map; RB p.7 places the Hadsch Hallas (Oxide) and the Xenos (Desert).</summary>
		private static readonly Dictionary<PlanetType, string[]> StartingHexes2P = new()
		{
			[PlanetType.Terra] = new[] { "1-7", "3-16", "6outlined-7", "4-15" },
			[PlanetType.Swamp] = new[] { "1-6", "2-11", "4-12", "7outlined-12" },
			[PlanetType.Desert] = new[] { "1-8", "2-10", "3-18", "6outlined-15" },
			[PlanetType.Oxide] = new[] { "1-18", "4-4", "5outlined-10", "2-16" },
			[PlanetType.Titanium] = new[] { "2-0", "3-10", "4-0", "7outlined-18" },
			[PlanetType.Volcanic] = new[] { "1-17", "5outlined-16", "2-1", "4-11" },
			[PlanetType.Ice] = new[] { "5outlined-0", "2-7", "3-12", "4-8" },
			// The starting planets of the new factions (LF p.13): these hexes exist only on Boards.LostFleet(1 or 2), and only a
			// Lost Fleet game has the new factions
			[PlanetType.Asteroids] = new[] { "I2-0", "I6-0" },
			[PlanetType.Protoplanet] = new[] { "I4-0" },
		};

		/// <summary>3-4 player introductory map, 3 players; RB p.7 places the Terrans, the Taklons (Swamp) and the Geodens (Volcanic).</summary>
		private static readonly Dictionary<PlanetType, string[]> StartingHexes3P = new()
		{
			[PlanetType.Terra] = new[] { "1-7", "3-16", "10-13", "6-7", "8-0", "4-15" },
			[PlanetType.Swamp] = new[] { "1-6", "6-6", "9-13", "2-11", "4-12", "7-2" },
			[PlanetType.Desert] = new[] { "10-6", "1-8", "5-18", "2-10", "3-18", "6-15" },
			[PlanetType.Oxide] = new[] { "10-16", "1-18", "5-10", "2-16", "4-4", "7-4" },
			[PlanetType.Titanium] = new[] { "9-11", "2-0", "3-10", "8-12", "4-0", "7-18" },
			[PlanetType.Volcanic] = new[] { "1-17", "2-1", "5-16", "9-1", "8-11", "4-11" },
			[PlanetType.Ice] = new[] { "5-0", "9-5", "2-7", "3-12", "8-4", "4-8" },
		};

		/// <summary>3-4 player introductory map, 4 players; RB p.7 places the Terrans, the Hadsch Hallas, the Xenos and the Taklons.</summary>
		private static readonly Dictionary<PlanetType, string[]> StartingHexes4P = new()
		{
			[PlanetType.Terra] = new[] { "10-13", "3-16", "1-7", "6-7", "8-0", "4-15" },
			[PlanetType.Swamp] = new[] { "2-11", "6-6", "1-6", "9-13", "4-12", "7-2" },
			[PlanetType.Desert] = new[] { "1-8", "5-18", "3-18", "10-6", "2-10", "6-15" },
			[PlanetType.Oxide] = new[] { "1-18", "2-16", "10-16", "5-10", "4-4", "7-4" },
			[PlanetType.Titanium] = new[] { "9-11", "2-0", "3-10", "8-12", "4-0", "7-18" },
			[PlanetType.Volcanic] = new[] { "1-17", "5-16", "9-1", "2-1", "8-11", "4-11" },
			[PlanetType.Ice] = new[] { "5-0", "9-5", "2-7", "3-12", "8-4", "4-8" },
		};

		public static MapShape IntroductoryShape(int players)
		{
			return players <= 2 ? MapShape.IntroductoryGame2P : MapShape.IntroductoryGame34P;
		}

		/// <summary>
		/// The introductory map (RB p.4) with tiles chosen in a fixed order where the rulebook draws them at random: the first
		/// scoring tiles, research tiles, round boosters (players + 3) and federation tokens of each enumeration.
		/// Final-scoring counts start at 0. Players are "P1".."Pn".
		/// </summary>
		public static BoardState Introductory(int players)
		{
			var playerIds = Enumerable.Range(1, players).Select(RuleGame.SeatId).ToArray();
			var board = new BoardState
			{
				Map = new MapService(players, IntroductoryShape(players)).Map,
				ScoringBoard = ScoringBoard(playerIds),
				ResearchBoard = ResearchBoard(players),
				RoundBoosters = new RoundBoosters
				{
					AvailableRoundBooster = GameCatalog.InPlay<RoundBoosterType>(Expansion.None)
						.Take(players + 3)
						.Select(booster => new RoundBoosters.RoundBoosterTile { Id = booster, PlayerId = null })
						.ToArray(),
				},
			};
			board.Federations = Federations(board.ResearchBoard);
			return board;
		}

		/// <summary>
		/// A Lost Fleet map, the same every time, for a game created with a dictated setup (2 players, or 1 for the solo
		/// set of interspace tiles). Every sector lies unrotated, so the hex ids of DefaultStartingHexes hold the planets
		/// they hold on the introductory map. In the app's coordinates (rows down, columns across; a digit is a space of
		/// that sector, 1 in the centre, 5 to 7 the outlined ones; a to f the deep space tiles in the notches N1 to N6;
		/// T, M and E the Twilight, the TF Mars and the Eclipse, the Rebellion taking the Twilight's place in the solo set; * asteroids,
		/// o a protoplanet):
		/// <code>
		///                   2
		///             f   2   2
		///           f   2   2   2
		///         7   f   2   2   a
		///       7   7   2   2   2   a
		///     7   7   7   2   2   a
		///       7   7   2   2   2   3
		///     7   7   7   2   2   3   3
		///       7   7   *   2   3   3   3
		///     7   7   7   1   T   3   3
		///   e   7   7   1   1   3   3   3
		///     e   7   1   1   1   3   3
		///   e   6   E   1   1   3   3   3
		///     6   6   1   1   1   3   3
		///   6   6   6   1   1   *   3   b
		///     6   6   1   1   1   4   b
		///   6   6   6   1   1   4   4   b
		///     6   6   o   1   4   4   4
		///   6   6   6   5   M   4   4
		///     6   6   5   5   4   4   4
		///       6   5   5   5   4   4
		///         d   5   5   4   4   4
		///       d   5   5   5   4   4
		///         d   5   5   c   4
		///           5   5   5   c
		///             5   5   c
		///               5
		/// </code>
		/// The deep space tiles, N1 to N6: 11a in turn 0, 12b in turn 1, 13a in turn 2, 14b in turn 0, 15a in turn 1, 16b
		/// in turn 2.
		/// </summary>
		public static DictatedMap LostFleet(int players)
		{
			if (players is not (1 or 2))
			{
				throw new ArgumentException("The Lost Fleet has boards for the solo game and for 2 players", nameof(players));
			}
			return new DictatedMap
			{
				Sectors = new[] { "1", "2", "3", "4", "5outlined", "6outlined", "7outlined" },
				SectorRotations = new int[7],
				DeepSpace = new[] { "11a", "12b", "13a", "14b", "15a", "16b" },
				DeepSpaceTurns = new[] { 0, 1, 2, 0, 1, 2 },
				// Ships on H1, H3 and H5, the other tiles between them (LF p.4)
				Interspace = new[] { players == 1 ? "Rebellion" : "Twilight", "Asteroids", "TFMars", "Protoplanet", "Eclipse", "Asteroids" },
			};
		}

		/// <summary>The pieces on the ships of the rule tests' Lost Fleet boards (2 players, or 1 for the solo board).</summary>
		public static DictatedShip[] LostFleetShips(int players)
		{
			if (players is not (1 or 2))
			{
				throw new ArgumentException("The Lost Fleet has boards for the solo game and for 2 players", nameof(players));
			}
			// The Rebellion of the solo board takes the Twilight's place, and with it a stack of the third kind of tile
			var first = players == 1
				? new DictatedShip { Ship = Spaceship.Rebellion, TechTile = StandardTechnologyTileType.Immediate1Ore3Knowledge, FederationToken = FederationTokenType.ShipPowerTokens }
				: new DictatedShip { Ship = Spaceship.Twilight, FederationToken = FederationTokenType.ShipTechnologyTile };
			return new[]
			{
				first,
				new DictatedShip { Ship = Spaceship.TFMars, TechTile = StandardTechnologyTileType.ImmediateMineWith2Steps, FederationToken = FederationTokenType.ShipMineWith3Steps },
				new DictatedShip { Ship = Spaceship.Eclipse, TechTile = StandardTechnologyTileType.PassiveRange1, FederationToken = FederationTokenType.ShipMineAnyRange },
			};
		}

		/// <summary>The starting hexes of a planet type, in the order the default setup takes them.</summary>
		public static IReadOnlyList<string> DefaultStartingHexes(int players, PlanetType type)
		{
			var hexes = players switch
			{
				<= 2 => StartingHexes2P,
				3 => StartingHexes3P,
				_ => StartingHexes4P,
			};
			return hexes.TryGetValue(type, out var ids)
				? ids
				: throw new ArgumentException($"{type} is no faction's starting planet type on the {players}-player board", nameof(type));
		}

		private static ScoringBoard ScoringBoard(string[] playerIds)
		{
			var finalScoringTiles = GameCatalog.InPlay<FinalScoringTileType>(Expansion.None).Take(NumberOfFinalScoringTiles).ToArray();
			FinalScoringState FinalScoring(FinalScoringTileType tile) => new()
			{
				Id = tile,
				Players = playerIds.Select(id => new FinalScoringState.PlayerState { PlayerId = id, Count = 0 }).ToList(),
			};
			return new ScoringBoard
			{
				ScoringTiles = GameCatalog.InPlay<RoundScoringTileType>(Expansion.None)
					.Take(NumberOfRounds)
					.Select((tile, i) => new ScoringTile { Id = tile, RoundNumber = i + 1 })
					.ToArray(),
				FinalScoring1 = FinalScoring(finalScoringTiles[0]),
				FinalScoring2 = FinalScoring(finalScoringTiles[1]),
			};
		}

		private static ResearchBoard ResearchBoard(int players)
		{
			// The catalog's base members: the tiles of the Lost Fleet's ships never lie on the research board
			var standardTiles = GameCatalog.InPlay<StandardTechnologyTileType>(Expansion.None);
			var advancedTiles = GameCatalog.InPlay<AdvancedTechnologyTileType>(Expansion.None);
			var tracks = Enum.GetValues<ResearchTrackType>().Select((track, n) => new ResearchTrack
			{
				Id = track,
				AdvancedTileType = advancedTiles[n],
				IsAdvancedTileAvailable = true,
				StandardTiles = new TechnologyTilePile { Type = standardTiles[n], Total = players, Remaining = players },
				IsLostPlanetAvailable = track == ResearchTrackType.Navigation,
			}).ToArray();
			return new ResearchBoard
			{
				Tracks = tracks,
				FreeStandardTiles = standardTiles
					.Skip(tracks.Length)
					.Take(NumberOfFreeStandardTechnologyTiles)
					.Select(tile => new TechnologyTilePile { Type = tile, Total = players, Remaining = players })
					.ToArray(),
				PowerActions = Enum.GetValues<PowerActionType>().Select(type => new PowerActionSpace { Type = type, IsAvailable = true }).ToArray(),
				QicActions = Enum.GetValues<QicActionType>().Select(type => new QicActionSpace { Type = type, IsAvailable = true }).ToArray(),
			};
		}

		/// <summary>The first token goes on level 5 of the terraforming track, so its pile holds one less (RB p.4).</summary>
		private static FederationSupply Federations(ResearchBoard researchBoard)
		{
			// The catalog's base members: the tokens of the Lost Fleet's ships never lie in the supply
			var tokens = GameCatalog.InPlay<FederationTokenType>(Expansion.None).Where(t => t != FederationTokenType.Gleens).ToArray();
			var terraforming = researchBoard.Tracks.Single(t => t.Id == ResearchTrackType.Terraformation);
			terraforming.Federation = tokens[0];
			terraforming.IsFederationTokenAvailable = true;
			return new FederationSupply
			{
				Tokens = tokens.Select((token, i) =>
				{
					var quantity = NumberOfFederationTokensPerType - (i == 0 ? 1 : 0);
					return new FederationSupply.FederationTokenPile { Type = token, InitialQuantity = quantity, Remaining = quantity };
				}).ToList(),
			};
		}
	}
}
