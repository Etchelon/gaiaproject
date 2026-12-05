using System.Collections.Generic;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Players;

namespace GaiaProject.Engine.Logic.Automa
{
	public static class AutomaRules
	{
		private const int LateRound = 4;

		// VP the Automa gets when it passes: (rounds 1 to 3, rounds 4 to 6), printed at the top of each round scoring tile.
		public static int PassVp(RoundScoringTileType tile, int round)
		{
			var (early, late) = tile switch
			{
				RoundScoringTileType.PointsPerTerraformingStep2 => (4, 6),
				RoundScoringTileType.PointsPerResearchStep2 => (2, 4),
				RoundScoringTileType.PointsPerMine2 => (4, 6),
				RoundScoringTileType.PointsPerTradingStation3 => (3, 6),
				RoundScoringTileType.PointsPerTradingStation4 => (3, 6),
				RoundScoringTileType.PointsPerGaiaPlanet3 => (2, 2),
				RoundScoringTileType.PointsPerGaiaPlanet4 => (2, 2),
				RoundScoringTileType.PointsPerBigBuilding5 => (0, 5),
				RoundScoringTileType.PointsPerBigBuilding5Bis => (0, 5),
				RoundScoringTileType.PointsPerFederation5 => (0, 5),
				RoundScoringTileType.PointsPerResearchLab4 => (4, 8),
				RoundScoringTileType.PointsPerNewSector3 => (3, 6),
				RoundScoringTileType.PointsPerNewPlanetType3 => (4, 6),
				_ => (0, 0)
			};
			return round >= LateRound ? late : early;
		}

		public static IReadOnlyList<int> StartingCards(AutomaDifficulty d) => d switch
		{
			AutomaDifficulty.Automalein => new[] { 1, 4, 5, 7, 13 },
			AutomaDifficulty.Automa => new[] { 1, 2, 4, 5, 7, 13 },
			AutomaDifficulty.Automaechtig => new[] { 1, 2, 4, 5, 7, 9, 13 },
			_ => new[] { 1, 2, 4, 5, 7, 9, 13, 15 }
		};

		public static IReadOnlyList<int> RemovedCards(AutomaDifficulty d) =>
			d == AutomaDifficulty.Automalein ? new[] { 2 } : new int[0];

		// LF p.12: in a Lost Fleet game the levels' starting VP; Automalein and Alptrauma keep the base game's (Automa spec §1)
		public static int StartingVp(AutomaDifficulty d, Expansion expansion) => (expansion, d) switch
		{
			(_, AutomaDifficulty.Automalein) => 0,
			(Expansion.LostFleet, AutomaDifficulty.Automa) => 15,
			(Expansion.LostFleet, AutomaDifficulty.Automaechtig) => 20,
			(Expansion.LostFleet, AutomaDifficulty.Ultoma) => 25,
			_ => 10
		};

		public static int WithDifficulty(int vp, AutomaDifficulty d) =>
			d == AutomaDifficulty.Alptrauma && vp > 0 ? vp + 1 : vp;

		public static int StructuresOnPlanets(PlayerState state) =>
			state.Buildings.Mines +
			state.Buildings.TradingStations +
			state.Buildings.ResearchLabs +
			(state.Buildings.PlanetaryInstitute ? 1 : 0) +
			(state.Buildings.AcademyLeft ? 1 : 0) +
			(state.Buildings.AcademyRight ? 1 : 0);
	}
}
