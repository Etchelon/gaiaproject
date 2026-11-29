using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Players;
using Rules.Test.Federations;
using Rules.Test.Scenario;
using static Rules.Test.Scenario.RuleSteps;
using static Rules.Test.Scoring.ScoringSteps;
using Xunit;

namespace Rules.Test.Scoring
{
	/// <summary>
	/// The round scoring tiles (RB p.8, p.24), in the 2-player game. The board's tiles for rounds 1 to 6: 2 VP per
	/// terraforming step, 2 VP per research level, 2 VP per mine, 3 VP per trading station, 4 VP per trading station, 3 VP
	/// per mine on a Gaia planet; a tile the board does not deal is put on the current round. Hexes (RB p.4): the Desert planet
	/// 3-18 touches the Terrans' 3-16; the Oxide planet 4-4 touches the Titanium planet 4-0; the Volcanic planet 1-17 touches
	/// the Oxide planet 1-18; the Gaia planet 3-6 is 2 spaces from 3-16. Terra is 3 terraforming steps from Desert, 2 from
	/// Volcanic and 1 from Oxide (RB p.12).
	/// </summary>
	public class RoundScoringTests
	{
		[Fact]
		[Trait("Rule", "SCORE-ROUND-01")]
		public void ARoundTileScoresOnlyInItsOwnRound()
		{
			// RB p.8, p.24: each tile scores during its round only. A mine scores nothing in round 2 (research tile), 2 VP in
			// round 3 (mine tile) and nothing in round 4 (trading station tile)
			var g = Start().SkipToRound(2)
				.PlaceBuilding(Race.Terrans, "4-0", BuildingType.Mine)
				.PlaceBuilding(Race.Terrans, "1-18", BuildingType.Mine);
			g.Expect("Terrans VP for a mine in round 2", 0, MineVp(g, "3-18"));

			g.SkipToRound(3);
			ExpectRoundTile(g, RoundScoringTileType.PointsPerMine2);
			g.Expect("Terrans VP for a mine in round 3", 2, MineVp(g, "4-4"));

			g.SkipToRound(4);
			g.Expect("Terrans VP for a mine in round 4", 0, MineVp(g, "1-17"));
		}

		[Fact]
		[Trait("Rule", "SCORE-ROUND-02")]
		public void TheMineTileScoresTwoVpPerMine()
		{
			// RB p.24: 2 VP for each mine built during the round
			var g = Start().SkipToRound(3);

			ExpectRoundTile(g, RoundScoringTileType.PointsPerMine2);
			g.Expect("Terrans VP gained", 2, MineVp(g, "3-18"));
		}

		[Fact]
		[Trait("Rule", "SCORE-ROUND-03")]
		public void TheThreeVpTradingStationTileScoresEachUpgradeToATradingStation()
		{
			// RB p.24: 3 VP for each upgrade to a trading station during the round
			var g = Start().SkipToRound(4);

			ExpectRoundTile(g, RoundScoringTileType.PointsPerTradingStation3);
			g.Expect("Terrans VP gained", 3, UpgradeVp(g, "3-16", BuildingType.TradingStation));
		}

		[Fact]
		[Trait("Rule", "SCORE-ROUND-04")]
		public void TheFourVpTradingStationTileScoresEachUpgradeToATradingStation()
		{
			// RB p.24: 4 VP for each upgrade to a trading station during the round
			var g = Start().SkipToRound(5);

			ExpectRoundTile(g, RoundScoringTileType.PointsPerTradingStation4);
			g.Expect("Terrans VP gained", 4, UpgradeVp(g, "3-16", BuildingType.TradingStation));
		}

		[Fact]
		[Trait("Rule", "SCORE-ROUND-05")]
		public void TheBigBuildingTileScoresAnUpgradeToAPlanetaryInstitute()
		{
			// RB p.24: 5 VP for each upgrade to a planetary institute or an academy during the round
			var g = WithRoundTile(Start(), RoundScoringTileType.PointsPerBigBuilding5)
				.PlaceBuilding(Race.Terrans, "3-16", BuildingType.TradingStation);

			g.Expect("Terrans VP gained", 5, UpgradeVp(g, "3-16", BuildingType.PlanetaryInstitute));
		}

		[Fact]
		[Trait("Rule", "SCORE-ROUND-05")]
		public void TheSecondBigBuildingTileScoresTheSame()
		{
			// RB p.5, p.24: two of the ten round tiles give 5 VP for each upgrade to a planetary institute or an academy; the
			// second copy scores like the first
			var g = WithRoundTile(Start(), RoundScoringTileType.PointsPerBigBuilding5Bis)
				.PlaceBuilding(Race.Terrans, "3-16", BuildingType.TradingStation);

			g.Expect("Terrans VP gained", 5, UpgradeVp(g, "3-16", BuildingType.PlanetaryInstitute));
		}

		[Fact]
		[Trait("Rule", "SCORE-ROUND-05")]
		public void TheBigBuildingTileScoresAnUpgradeToAnAcademy()
		{
			// RB p.24: 5 VP for each upgrade to a planetary institute or an academy during the round
			var g = WithRoundTile(Start(), RoundScoringTileType.PointsPerBigBuilding5)
				.PlaceBuilding(Race.Terrans, "3-16", BuildingType.ResearchLab);

			g.Expect("Terrans VP gained", 5, UpgradeVp(g, "3-16", BuildingType.AcademyLeft));
		}

		[Fact]
		[Trait("Rule", "SCORE-ROUND-06")]
		public void TheThreeVpGaiaTileScoresEachMineOnAGaiaPlanet()
		{
			// RB p.24: 3 VP for each mine built on a Gaia planet during the round; RB p.11: a Gaia planet takes 1 Q.I.C., and 1
			// more Q.I.C. adds the 2 spaces of range 3-6 needs
			var g = Start().SkipToRound(6).Edit(Race.Terrans, state => state.Resources.Qic = 2);

			ExpectRoundTile(g, RoundScoringTileType.PointsPerGaiaPlanet3);
			g.Expect("Terrans VP gained", 3, MineVp(g, "3-6"));
		}

		[Fact]
		[Trait("Rule", "SCORE-ROUND-07")]
		public void TheFourVpGaiaTileScoresEachMineOnAGaiaPlanet()
		{
			// RB p.24: 4 VP for each mine built on a Gaia planet during the round
			var g = WithRoundTile(Start(), RoundScoringTileType.PointsPerGaiaPlanet4).Edit(Race.Terrans, state => state.Resources.Qic = 2);

			g.Expect("Terrans VP gained", 4, MineVp(g, "3-6"));
		}

		[Fact]
		[Trait("Rule", "SCORE-ROUND-08")]
		public void TheResearchTileScoresTwoVpPerLevel()
		{
			// RB p.8, p.24: 2 VP for each level advanced in a research area during the round; RB p.15: a level costs 4
			// knowledge
			var g = Start().SkipToRound(2).Edit(Race.Terrans, state => state.Resources.Knowledge = 4);
			ExpectRoundTile(g, RoundScoringTileType.PointsPerResearchStep2);
			var points = g.Player(Race.Terrans).State.Points;

			g.Play(Race.Terrans, new ResearchTechnologyAction { TrackId = ResearchTrackType.Economy });

			g.Expect("Terrans VP gained", 2, g.Player(Race.Terrans).State.Points - points);
		}

		[Fact]
		[Trait("Rule", "SCORE-ROUND-09")]
		public void TheFederationTileScoresAFederationTokenFromAFederation()
		{
			// RB p.24: 5 VP for each federation token gained during the round; RB p.2: the token of 7 VP and 2 ore. The
			// federation of FederationSteps: 7 + 5
			var g = FederationSteps.WithBaseStructures(WithRoundTile(Start(), RoundScoringTileType.PointsPerFederation5));
			var points = g.Player(Race.Terrans).State.Points;

			g.Play(Race.Terrans, FederationSteps.Base(FederationTokenType.Ores));

			g.Expect("Terrans VP gained", 12, g.Player(Race.Terrans).State.Points - points);
		}

		[Fact]
		[Trait("Rule", "SCORE-ROUND-09")]
		public void TheFederationTileScoresAFederationTokenFromTheTerraformingArea()
		{
			// RB p.24: however the token is gained. RB p.22: reaching level 5 of Terraforming gives the token lying there, here
			// the token of 6 VP and 2 knowledge (RB p.2); RB p.15: level 5 takes a green token, which the Terrans are given:
			// 6 + 5
			var g = ResearchTo(WithRoundTile(Start(), RoundScoringTileType.PointsPerFederation5), Race.Terrans, ResearchTrackType.Terraformation, 0, 4);
			var onLevelFive = g.Game.BoardState.ResearchBoard.Tracks.Single(t => t.Id == ResearchTrackType.Terraformation).Federation;
			g.Expect("token on level 5 of Terraforming", FederationTokenType.Knowledge, onLevelFive);
			g.Edit(Race.Terrans, state =>
			{
				state.FederationTokens.Add(FederationToken.FromBonus(FederationTokenType.Credits));
				state.Resources.Knowledge = 4;
			});
			var tokens = g.Player(Race.Terrans).State.FederationTokens.Count;
			var points = g.Player(Race.Terrans).State.Points;

			g.Play(Race.Terrans, new ResearchTechnologyAction { TrackId = ResearchTrackType.Terraformation });

			g.Expect("Terrans federation tokens gained", 1, g.Player(Race.Terrans).State.FederationTokens.Count - tokens);
			g.Expect("Terrans VP gained", 11, g.Player(Race.Terrans).State.Points - points);
		}

		[Fact]
		[Trait("Rule", "SCORE-ROUND-10")]
		public void TheTerraformingTileScoresTwoVpPerStep()
		{
			// RB p.24: 2 VP for each terraforming step taken during the round. The Desert planet 3-18 takes 3 steps: 6 VP
			var g = Start();

			ExpectRoundTile(g, RoundScoringTileType.PointsPerTerraformingStep2);
			g.Expect("Terrans VP gained", 6, MineVp(g, "3-18"));
		}

		[Fact]
		[Trait("Rule", "SCORE-ROUND-10")]
		public void TheTerraformingTileScoresAFreeStep()
		{
			// RB p.24: however the steps are taken. Booster 4's action gives 1 free step (RB p.23), all the Oxide planet 4-4
			// needs: 2 VP
			var g = StartWithBoosters(
					RoundBoosterType.TerraformActionGainCredits, RoundBoosterType.GainOreGainKnowledge,
					RoundBoosterType.GainCreditsGainQic, RoundBoosterType.GainPowerTokensGainOre, RoundBoosterType.BoostRangeGainPower)
				.PlaceBuilding(Race.Terrans, "4-0", BuildingType.Mine);
			ExpectRoundTile(g, RoundScoringTileType.PointsPerTerraformingStep2);
			g.Play(Race.Terrans, new UseRoundBoosterAction());

			g.Expect("Terrans VP gained", 2, MineVp(g, "4-4"));
		}

		/// <summary>The VP the Terrans gain building a mine on the hex, with resources for any mine; first the others pass until the Terrans' turn.</summary>
		private static int MineVp(RuleGame g, string hexId)
		{
			PassUntilTurnOf(g, Race.Terrans);
			g.Edit(Race.Terrans, Plenty);
			var points = g.Player(Race.Terrans).State.Points;
			g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = hexId });
			return g.Player(Race.Terrans).State.Points - points;
		}

		/// <summary>The VP the Terrans gain upgrading the structure on the hex, with resources for any upgrade.</summary>
		private static int UpgradeVp(RuleGame g, string hexId, BuildingType type)
		{
			PassUntilTurnOf(g, Race.Terrans);
			g.Edit(Race.Terrans, Plenty);
			var points = g.Player(Race.Terrans).State.Points;
			g.Play(Race.Terrans, UpgradeTo(hexId, type));
			return g.Player(Race.Terrans).State.Points - points;
		}

		private static void Plenty(PlayerState state)
		{
			state.Resources.Ores = 15;
			state.Resources.Credits = 20;
		}
	}
}
