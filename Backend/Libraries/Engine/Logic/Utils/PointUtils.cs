using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Automa;
using GaiaProject.Engine.Logic.Entities.Effects.Gains;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Board;

namespace GaiaProject.Engine.Logic.Utils
{
	public static class PointUtils
	{
		public const string GhostPlayer = "GhostPlayer";

		/// <summary>
		/// The VP for building a structure. Called before the structure's effects are applied: the player's state is still what
		/// it was before it (their planet types, their sectors).
		/// </summary>
		/// <param name="onSharedPlanet">A Lantids mine on an opponent's planet: it counts for no effect about Gaia planets (RB p.20, FAQ)</param>
		/// <param name="sectorId">The sector of the space a mine is built on; null for a mine that belongs to no sector (an artifact's, LF p.15)</param>
		public static List<PointsGain> GetPointsForBuildingStructure(BuildingType type, string playerId, PlanetType? planetType, GaiaProjectGame game, bool onSharedPlanet = false, string sectorId = null)
		{
			Debug.Assert(type != BuildingType.Mine || planetType != null, nameof(planetType) + " != null");
			return (type switch
			{
				var t when
					t == BuildingType.PlanetaryInstitute
					|| t == BuildingType.AcademyLeft
					|| t == BuildingType.AcademyRight
					=> new List<PointsGain> { GetPointsForBigBuilding(game) },
				BuildingType.Mine => GetPointsForBuildingMine(playerId, planetType.Value, game, onSharedPlanet, sectorId),
				BuildingType.TradingStation => GetPointsForBuildingTradingStation(playerId, game),
				BuildingType.ResearchLab => new List<PointsGain> { GetPointsForResearchLab(game) },
				_ => new List<PointsGain>()
			}).Where(g => g != null).ToList();
		}

		private static List<PointsGain> GetPointsForBuildingMine(string playerId, PlanetType planetType, GaiaProjectGame game, bool onSharedPlanet, string sectorId)
		{
			var ret = new List<PointsGain>();
			// Check if player has advanced tile with points per mine
			var player = game.GetPlayer(playerId);
			var hasAdvancedTile = player.State.AdvancedTechnologyTiles.Any(tt => tt.Id == AdvancedTechnologyTileType.Passive3PointsPerMine);
			if (hasAdvancedTile)
			{
				ret.Add(new PointsGain(3, "Advanced tile"));
			}
			// Now check if it was a Gaia planet or not
			// Assume that we calculate points after a successful build,
			// therefore a Transdim planet must have been Gaiaformed.
			var currentRound = game.Rounds.CurrentRound;
			var currentRoundTile = game.BoardState.ScoringBoard.ScoringTiles.Single(st => st.RoundNumber == currentRound);
			if (currentRoundTile.Id == RoundScoringTileType.PointsPerMine2)
			{
				ret.Add(new PointsGain(2, "Scoring tile"));
			}
			// LF p.14: a planet type or a sector "that you had not colonized on a previous turn". The Lantids' mine beside another
			// player's adds no planet type (the author's call 6)
			if (currentRoundTile.Id == RoundScoringTileType.PointsPerNewPlanetType3 && !onSharedPlanet && !player.State.KnownPlanetTypes.Contains(planetType))
			{
				ret.Add(new PointsGain(3, "Scoring tile"));
			}
			if (currentRoundTile.Id == RoundScoringTileType.PointsPerNewSector3 && sectorId != null && LostFleetRules.IsANewSectorFor(game, player, sectorId))
			{
				ret.Add(new PointsGain(3, "Scoring tile"));
			}

			var isGaiaPlanet = !onSharedPlanet && (planetType == PlanetType.Gaia || planetType == PlanetType.Transdim);
			if (isGaiaPlanet)
			{
				var hasBaseTile = player.State.StandardTechnologyTiles.Any(tt => tt.Id == StandardTechnologyTileType.Passive3PointsPerGaiaPlanet && !tt.CoveredByAdvancedTile);
				if (hasBaseTile)
				{
					ret.Add(new PointsGain(3, $"Standard tile"));
				}
				ret.Add(currentRoundTile.Id switch
				{
					RoundScoringTileType.PointsPerGaiaPlanet4 => new PointsGain(4, "Scoring tile"),
					RoundScoringTileType.PointsPerGaiaPlanet3 => new PointsGain(3, "Scoring tile"),
					_ => null
				});
				if (player.RaceId == Race.Gleens)
				{
					ret.Add(new PointsGain(2, "Gleens's ability"));
				}
			}
			return ret;
		}

		private static List<PointsGain> GetPointsForBuildingTradingStation(string playerId, GaiaProjectGame game)
		{
			var ret = new List<PointsGain>();
			// Check if player has advanced tile with points per mine
			var player = game.GetPlayer(playerId);
			var hasAdvancedTile = player.State.AdvancedTechnologyTiles.Any(tt => tt.Id == AdvancedTechnologyTileType.Passive3PointsPerTradingStation);
			if (hasAdvancedTile)
			{
				ret.Add(new PointsGain(3, "Advanced tile"));
			}
			var currentRound = game.Rounds.CurrentRound;
			var currentRoundTile = game.BoardState.ScoringBoard.ScoringTiles.Single(st => st.RoundNumber == currentRound);
			ret.Add(currentRoundTile.Id switch
			{
				RoundScoringTileType.PointsPerTradingStation4 => new PointsGain(4, "Scoring tile"),
				RoundScoringTileType.PointsPerTradingStation3 => new PointsGain(3, "Scoring tile"),
				_ => null
			});
			return ret;
		}

		/// <summary>LF p.14: "Each time you build one of your Research Labs, gain an additional 4 victory points."</summary>
		private static PointsGain GetPointsForResearchLab(GaiaProjectGame game)
		{
			var currentRoundTile = game.BoardState.ScoringBoard.ScoringTiles.Single(st => st.RoundNumber == game.Rounds.CurrentRound);
			return currentRoundTile.Id == RoundScoringTileType.PointsPerResearchLab4 ? new PointsGain(4, "Scoring tile") : null;
		}

		private static PointsGain GetPointsForBigBuilding(GaiaProjectGame game)
		{
			// Check if player has advanced tile with points per mine
			var currentRound = game.Rounds.CurrentRound;
			var currentRoundTile = game.BoardState.ScoringBoard.ScoringTiles.Single(st => st.RoundNumber == currentRound);
			return currentRoundTile.Id switch
			{
				RoundScoringTileType.PointsPerBigBuilding5 => new PointsGain(5, "Scoring tile"),
				RoundScoringTileType.PointsPerBigBuilding5Bis => new PointsGain(5, "Scoring tile"),
				_ => null
			};
		}

		/// <summary>
		/// What nSteps terraforming steps score for the player now: 2 VP each under the round's tile (RB p.24), then 2 VP each with
		/// the advanced tile (LF art ADVter). The round tile's gain keeps its source "Scoring tile"; the advanced tile's has
		/// "Advanced tile".
		/// </summary>
		public static List<PointsGain> GetPointsForTerraformingSteps(string playerId, int nSteps, GaiaProjectGame game)
		{
			var ret = new List<PointsGain>();
			if (nSteps <= 0)
			{
				return ret;
			}
			var currentRoundTile = game.BoardState.ScoringBoard.ScoringTiles.Single(st => st.RoundNumber == game.Rounds.CurrentRound);
			if (currentRoundTile.Id == RoundScoringTileType.PointsPerTerraformingStep2)
			{
				ret.Add(new PointsGain(nSteps * 2, "Scoring tile"));
			}
			var player = game.GetPlayer(playerId);
			if (player.State.AdvancedTechnologyTiles.Any(tt => tt.Id == AdvancedTechnologyTileType.Passive2PointsPerTerraformingStep))
			{
				ret.Add(new PointsGain(nSteps * 2, "Advanced tile"));
			}
			return ret;
		}

		public static PointsGain GetPointsForLastGaiaformationStep(string playerId, GaiaProjectGame game)
		{
			var map = game.BoardState.Map;
			var player = game.Players.First(p => p.Id == playerId);
			return new PointsGain(4 + player.State.GaiaPlanets, "Gaiaformation technology level 5");
		}

		public static List<PointsGain> GetPointsUponPassing(string playerId, GaiaProjectGame game)
		{
			var ret = new List<PointsGain>();
			var player = game.GetPlayer(playerId);
			var booster = player.State.RoundBooster.Id;
			var fromBooster = GetPointsForBooster(booster, playerId, game);
			if (fromBooster > 0)
			{
				ret.Add(new PointsGain(fromBooster, "Round booster"));
			}

			var fromAdvancedTiles = player.State.AdvancedTechnologyTiles
				.Select(t => t.Id switch
				{
					AdvancedTechnologyTileType.Pass1PointsPerPlanetType => new PointsGain(player.State.KnownPlanetTypes.Count, "Advanced tile"),
					AdvancedTechnologyTileType.Pass3PointsPerFederation => new PointsGain(player.State.FederationTokens.Count * 3, "Advanced tile"),
					AdvancedTechnologyTileType.Pass3PointsPerResearchLab => new PointsGain(player.State.Buildings.ResearchLabs * 3, "Advanced tile"),
					AdvancedTechnologyTileType.Pass2PointsPerAsteroid => new PointsGain(LostFleetRules.AsteroidsColonizedBy(game, player) * 2, "Advanced tile"),
					AdvancedTechnologyTileType.Pass2PointsPerDeepSpaceSector => new PointsGain(LostFleetRules.DeepSpaceSectorsColonizedBy(game, playerId) * 2, "Advanced tile"),
					_ => null
				})
				.ToList();
			ret.AddRange(fromAdvancedTiles.Where(gain => (gain?.Points ?? 0) > 0));

			return ret;
		}

		private static int GetPointsForBooster(RoundBoosterType booster, string playerId, GaiaProjectGame game)
		{
			var player = game.Players.First(p => p.Id == playerId);
			var playerBuildings = player.State.Buildings;
			return booster switch
			{
				RoundBoosterType.PassPointsPerMineGainOre => playerBuildings.Mines + (playerBuildings.HasLostPlanet ? 1 : 0) + ArtifactRules.Mines(player.State),
				RoundBoosterType.PassPointsPerTradingStationsGainOre => (2 * playerBuildings.TradingStations),
				RoundBoosterType.PassPointsPerResearchLabsGainKnowledge => (3 * playerBuildings.ResearchLabs),
				RoundBoosterType.PassPointsPerBigBuildingsGainPower => (
					4 * (0 + (playerBuildings.PlanetaryInstitute ? 1 : 0) + (playerBuildings.AcademyLeft ? 1 : 0) +
						 (playerBuildings.AcademyRight ? 1 : 0))),
				RoundBoosterType.PassPointsPerGaiaPlanetsGainCredits => player.State.GaiaPlanets,
				RoundBoosterType.PassPointsPerGaiaformerGainOre => 3 * GaiaformingUtils.GaiaformersOf(player.State),
				// The asteroid artifact added its type when it was taken
				RoundBoosterType.PassPointsPerPlanetTypeGainOre => player.State.KnownPlanetTypes.Count,
				RoundBoosterType.PassPointsPerDeepSpaceSectorGainCredits => 2 * LostFleetRules.DeepSpaceSectorsColonizedBy(game, playerId),
				_ => 0
			};
		}

		public static List<PointsGain> GetPointsForResearchStep(string playerId, GaiaProjectGame game)
		{
			var ret = new List<PointsGain>();

			var roundNumber = game.Rounds.CurrentRound;
			var roundTile = game.BoardState.ScoringBoard.ScoringTiles.Single(st => st.RoundNumber == roundNumber);
			var currentRoundGivesPoints = roundTile.Id == RoundScoringTileType.PointsPerResearchStep2;
			if (currentRoundGivesPoints)
			{
				ret.Add(new PointsGain(2, "Scoring Tile"));
			}

			var player = game.GetPlayer(playerId);
			var hasAdvancedTile = player.State.AdvancedTechnologyTiles.Any(at =>
				at.Id == AdvancedTechnologyTileType.Passive2PointsPerResearchStep);
			if (hasAdvancedTile)
			{
				ret.Add(new PointsGain(2, "Advanced Tile"));
			}

			return ret;
		}

		public static (List<FinalScoringState.PlayerState> finalScoring1, List<FinalScoringState.PlayerState> finalScoring2) ProcessFinalScorings(GaiaProjectGame game)
		{
			var firstScoringPlayers = ProcessFinalScoring(game, game.BoardState.ScoringBoard.FinalScoring1);
			var secondScoringPlayers = ProcessFinalScoring(game, game.BoardState.ScoringBoard.FinalScoring2);
			return (firstScoringPlayers, secondScoringPlayers);
		}

		/// <summary>
		/// The neutral player's count on a final tile, printed in its corner (RB p.7; LF art Boards/FinalScoring). The revised
		/// tile for planet types of a Lost Fleet game prints 6 (LF p.3), the base game's 5.
		/// </summary>
		private static int GetGhostPlayerCount(FinalScoringTileType tile, GaiaProjectGame game)
		{
			return tile switch
			{
				FinalScoringTileType.BuildingsInAFederation => 10,
				FinalScoringTileType.BuildingsOnTheMap => 11,
				FinalScoringTileType.GaiaPlanets => 4,
				FinalScoringTileType.KnownPlanetTypes => game.Options?.Expansion == Expansion.LostFleet ? 6 : 5,
				FinalScoringTileType.Satellites => 8,
				FinalScoringTileType.Sectors => 6,
				FinalScoringTileType.Asteroids => 3,
				FinalScoringTileType.DeepSpaceSectors => 3,
				FinalScoringTileType.InstituteToAcademyDistance => 8,
				_ => throw new ArgumentOutOfRangeException("Final Scoring type")
			};
		}

		/// <summary>
		/// What a player has of what the final tile counts. Every count of the Lost Fleet's tiles reads the board, so that the
		/// Automa is counted as a person is; the asteroids' count also reads the player's artifacts (LF p.15: the asteroid
		/// artifact "counts for all purposes as a mine on an asteroid").
		/// </summary>
		public static int CountElements(FinalScoringTileType type, PlayerInGame player, GaiaProjectGame game)
		{
			return type switch
			{
				FinalScoringTileType.BuildingsInAFederation => player.IsAutoma
					? Math.Max(0, AutomaRules.StructuresOnPlanets(player.State) - 1)
					: player.State.Federations.Select(fed => fed.NumBuildings).Sum(),
				FinalScoringTileType.BuildingsOnTheMap =>
					player.State.Buildings.Mines +
					player.State.Buildings.TradingStations +
					player.State.Buildings.ResearchLabs +
					(player.State.Buildings.PlanetaryInstitute ? 1 : 0) +
					(player.State.Buildings.AcademyLeft ? 1 : 0) +
					(player.State.Buildings.AcademyRight ? 1 : 0) +
					(player.State.Buildings.HasLostPlanet ? 1 : 0) +
					ArtifactRules.Mines(player.State),
				FinalScoringTileType.GaiaPlanets => player.State.GaiaPlanets,
				FinalScoringTileType.KnownPlanetTypes => player.State.KnownPlanetTypes.Count,
				FinalScoringTileType.Satellites => player.State.Buildings.Satellites + player.State.Buildings.IvitsSpaceStations,
				FinalScoringTileType.Sectors => player.State.ColonizedSectors.Count,
				FinalScoringTileType.Asteroids => LostFleetRules.AsteroidsColonizedBy(game, player),
				FinalScoringTileType.DeepSpaceSectors => LostFleetRules.DeepSpaceSectorsColonizedBy(game, player.Id),
				FinalScoringTileType.InstituteToAcademyDistance => LostFleetRules.InstituteToAcademyDistance(game, player.Id),
				_ => throw new ArgumentOutOfRangeException("Final scoring type")
			};
		}

		/// <summary>
		/// 18, 12, 6 and 0 VP by count, tied entries sharing the VP of their ranks (RB p.18), in the order of the ranks. An entry
		/// that scores nothing on the tile (the distance tile with a count of 0, LF p.15) gets 0 VP whatever its rank.
		/// </summary>
		public static List<FinalScoringState.PlayerState> Rank(FinalScoringTileType type, IReadOnlyList<(string PlayerId, int Count)> counts)
		{
			var sorted = counts.OrderByDescending(o => o.Count).ToList();
			var points = new List<int> { 18, 12, 6, 0 };
			var ranked = new List<FinalScoringState.PlayerState>();
			foreach (var entry in sorted)
			{
				if (ranked.Any(p => p.PlayerId == entry.PlayerId))
				{
					continue;
				}
				var tied = sorted.Where(p => p.Count == entry.Count).ToList();
				var pointsForEach = (int)Math.Floor((double)points.GetRange(0, tied.Count).Sum() / tied.Count);
				ranked.AddRange(tied.Select(tp => new FinalScoringState.PlayerState
				{
					PlayerId = tp.PlayerId,
					Count = tp.Count,
					Points = ScoresNothing(type, tp.Count) ? 0 : pointsForEach
				}));
				points = points.GetRange(tied.Count, points.Count - tied.Count);
			}
			return ranked;
		}

		// LF p.15: "You do not score any points if you have not built these structures"; the ranks' VP are not passed on
		private static bool ScoresNothing(FinalScoringTileType type, int count)
		{
			return type == FinalScoringTileType.InstituteToAcademyDistance && count == 0;
		}

		/// <summary>The end of the game's ranking: the players and, with fewer than 3, the neutral player (RB p.7).</summary>
		private static List<FinalScoringState.PlayerState> ProcessFinalScoring(GaiaProjectGame game, FinalScoringState finalScoring)
		{
			var scoringType = finalScoring.Id;
			var counts = game.Players
				.Select(p => (p.Id, p.State != null ? CountElements(scoringType, p, game) : 0))
				.ToList();
			if (game.Players.Count < 3)
			{
				counts.Add((GhostPlayer, GetGhostPlayerCount(scoringType, game)));
			}
			return Rank(scoringType, counts);
		}

		/// <summary>
		/// The place of each count, in the order given: tied counts share a place and the next place skips (1st, 1st, 3rd)
		/// </summary>
		public static List<int> PlacesByCount(IReadOnlyList<int> counts)
		{
			return counts.Select(c => 1 + counts.Count(other => other > c)).ToList();
		}

		public static void CalculatePlayersPlacement(IEnumerable<PlayerInGame> players_)
		{
			var position = 1;
			players_
				.GroupBy(p => p.State.Points)
				.OrderByDescending(g => g.Key)
				.ToList()
				.ForEach(g =>
				{
					g.ToList().ForEach(p => p.Placement = position);
					position += g.Count();
				});
		}
	}
}