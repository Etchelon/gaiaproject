using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Automa;
using GaiaProject.Engine.Model.Actions;
using Rules.Test.Scenario;
using Rules.Test.Scoring;
using Xunit;
using static Rules.Test.Scenario.RuleSteps;

namespace Rules.Test.LostFleet
{
	/// <summary>
	/// The three new round scoring tiles (LF p.14, Appendix IV; LF art Boards/ScoringTiles), on the board of TileSteps: the
	/// Terrans first, their mines on 1-7 (sector 1) and 3-16 (sector 3). The tile is put on round 1 by ScoringSteps.WithRoundTile.
	/// A mine built for real is a ColonizePlanetAction with 20 ore and 10 credits given; each test measures the Terrans' VP
	/// before and after the one move.
	/// </summary>
	public class NewRoundTileTests
	{
		private const RoundScoringTileType LabTile = RoundScoringTileType.PointsPerResearchLab4;
		private const RoundScoringTileType SectorTile = RoundScoringTileType.PointsPerNewSector3;
		private const RoundScoringTileType TypeTile = RoundScoringTileType.PointsPerNewPlanetType3;

		[Fact]
		[Trait("Rule", "LF-TILE-06")]
		public void TheLabTileScoresFourVpForAnUpgradeToAResearchLab()
		{
			// LF p.14: "Each time you build one of your Research Labs, gain an additional 4 victory points"
			var g = WithTile(LabTile).PlaceBuilding(Race.Terrans, "1-7", BuildingType.TradingStation);
			ExpectGain(g, Resourced(g, UpgradeTo("1-7", BuildingType.ResearchLab)), 4, "an upgrade to a research lab");

			// A trading station is no research lab
			var station = WithTile(LabTile);
			ExpectGain(station, Resourced(station, UpgradeTo("3-16", BuildingType.TradingStation)), 0, "an upgrade to a trading station");
		}

		[Fact]
		[Trait("Rule", "LF-TILE-06")]
		public void TheLabOfASpaceshipsFreeUpgradeScoresToo()
		{
			// LF p.13: the Twilight's second space, 3 power and 2 ore, then a trading station becomes a research lab for free
			var g = WithTile(LabTile)
				.PlaceBuilding(Race.Terrans, "1-7", BuildingType.TradingStation)
				.Edit(Race.Terrans, state =>
				{
					SetPower(state, 0, 0, 3);
					state.Resources.Ores = 2;
				});
			TileSteps.WithShuttle(g, Race.Terrans, Spaceship.Twilight);
			g.Play(Race.Terrans, new ShipActionAction { Ship = Spaceship.Twilight, Space = 2 });

			ExpectGain(g, UpgradeTo("1-7", BuildingType.ResearchLab), 4, "the Twilight's upgrade to a research lab");
		}

		[Fact]
		[Trait("Rule", "LF-TILE-07")]
		public void TheSectorTileScoresAMineInANewSpaceSector()
		{
			// LF p.14: "Each time you build a mine in a Space sector ... that you had not colonized on a previous turn, gain an
			// additional 3 victory points". 4-0 is in sector 4, where the Terrans have nothing
			var g = WithTile(SectorTile);
			ExpectGain(g, Mine(g, "4-0"), 3, "a mine in sector 4");

			// Sector 4 already colonized by the mine on 4-4
			var colonized = WithTile(SectorTile).PlaceBuilding(Race.Terrans, "4-4", BuildingType.Mine);
			ExpectGain(colonized, Mine(colonized, "4-0"), 0, "a second mine in sector 4");
		}

		[Fact]
		[Trait("Rule", "LF-TILE-07")]
		public void TheSectorTileScoresAMineInANewDeepSpaceSector()
		{
			// LF p.14: "... / Deep Space sector that you had not colonized on a previous turn". The asteroids of deep space tile 12,
			// 3 spaces from 3-16: the Terrans' 1 Q.I.C. for range
			var g = WithTile(SectorTile);
			ExpectGain(g, Mine(g, "12b-1"), 3, "a mine on deep space tile 12");

			// Deep space tile 11 already colonized by the mine on its asteroids: the protoplanet scores its own 6 VP (LF p.10)
			// and nothing from the tile
			var colonized = WithTile(SectorTile).PlaceBuilding(Race.Terrans, "11a-1", BuildingType.Mine);
			ExpectGain(colonized, Mine(colonized, "11a-0"), 6, "a mine on the protoplanet of deep space tile 11, already colonized");
		}

		[Fact]
		[Trait("Rule", "LF-TILE-07")]
		public void AnInterspaceTileIsNoSector()
		{
			// LF p.14: "Interspace tiles do not count as sectors"
			var g = WithTile(SectorTile);
			ExpectGain(g, Mine(g, "I2-0"), 0, "a mine on the asteroids of an interspace tile");
		}

		[Fact]
		[Trait("Rule", "LF-TILE-07")]
		public void TheLostPlanetIsAMineInTheSectorOfItsSpace()
		{
			// The author's call 5: the Lost Planet is a mine built in the sector of its space. 12b-0 is on deep space tile 12,
			// where the Terrans have nothing; their research steps score nothing in this round
			var g = WithTile(SectorTile);
			var before = Points(g);
			ScoringSteps.TerransTakeTheLostPlanet(g, "12b-0");
			g.Expect($"Terrans' VP after the Lost Planet on deep space tile 12, from {before}", before + 3, Points(g));

			// 3-14 is in sector 3, colonized by the mine on 3-16
			var colonized = WithTile(SectorTile);
			before = Points(colonized);
			ScoringSteps.TerransTakeTheLostPlanet(colonized, "3-14");
			colonized.Expect($"Terrans' VP after the Lost Planet in sector 3, from {before}", before, Points(colonized));
		}

		[Fact]
		[Trait("Rule", "LF-TILE-07")]
		public void TheSectorTileScoresOnlyInItsRound()
		{
			// A round scoring tile scores during its own round only: here the sector tile is round 2's
			var tiles = (RoundScoringTileType[])Boards.LostFleetRoundTiles.Clone();
			tiles[1] = SectorTile;
			var g = TileSteps.Start(s => s.RoundScoringTiles = tiles);
			ScoringSteps.ExpectRoundTile(g, RoundScoringTileType.PointsPerTradingStation3);
			ExpectGain(g, Mine(g, "4-0"), 0, "a mine in sector 4 in round 1");
		}

		[Fact]
		[Trait("Rule", "LF-TILE-08")]
		public void ThePlanetTypeTileScoresAMineOnANewType()
		{
			// LF p.14: "Each time you build a mine on a planet type that you had not colonized on a previous turn, gain an
			// additional 3 victory points". Titanium is new to the Terrans
			var g = WithTile(TypeTile);
			ExpectGain(g, Mine(g, "4-0"), 3, "a mine on Titanium");

			// Asteroids are a planet type (LF p.3)
			var asteroids = WithTile(TypeTile);
			ExpectGain(asteroids, Mine(asteroids, "I2-0"), 3, "a mine on asteroids");

			// Titanium already colonized on 3-10
			var known = WithTile(TypeTile).PlaceBuilding(Race.Terrans, "3-10", BuildingType.Mine);
			ExpectGain(known, Mine(known, "4-0"), 0, "a second mine on Titanium");
		}

		[Fact]
		[Trait("Rule", "LF-TILE-08")]
		public void TheLostPlanetIsAPlanetType()
		{
			// The author's call 6: the Lost Planet is a planet type
			var g = WithTile(TypeTile);
			var before = Points(g);
			ScoringSteps.TerransTakeTheLostPlanet(g, "3-14");
			g.Expect($"Terrans' VP after the Lost Planet, from {before}", before + 3, Points(g));
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void TheLantidsSharedMineIsNoNewType()
		{
			// The author's call 6: the Lantids' mine beside another player's adds no planet type. The Lantids on 1-7 and 3-16,
			// the Xenos' mine on the Desert planet 3-18, next to 3-16
			var g = ScoringSteps.WithRoundTile(RuleGame.StartLostFleet(Race.Lantids, Race.Xenos).SkipSetupWithDefaults(), TypeTile);
			var action = new ColonizePlanetAction { TargetHexId = "3-18" };
			g.Edit(Race.Lantids, state =>
			{
				state.Resources.Ores += 20;
				state.Resources.Credits += 10;
			});
			var before = g.Player(Race.Lantids).State.Points;
			g.Play(Race.Lantids, action);
			g.Expect("Lantids' structures on 3-18", 2, g.Hex("3-18").Buildings.Count);
			g.Expect($"Lantids' VP after their mine beside the Xenos', from {before}", before, g.Player(Race.Lantids).State.Points);
		}

		[Fact]
		[Trait("Rule", "LF-TILE-07")]
		public void TheLantidsSharedMineCountsForTheSectorTile()
		{
			// LF p.14: 3 VP for a mine in a space sector not colonized before; the author's call 5: the Lantids' mine beside
			// another player's counts as it does for the base game's sectors. The Lantids on 1-7 and 3-16, a Xenos mine put on
			// 4-0, in sector 4, next to 3-16: the Lantids' mine beside it is in a sector new to them
			var g = WithLantids().PlaceBuilding(Race.Xenos, "4-0", BuildingType.Mine);
			ExpectLantidsGain(g, "4-0", 3, "their mine beside the Xenos' in sector 4");

			// Beside the Xenos' mine on 3-18, in sector 3, which the Lantids' 3-16 colonized: nothing
			var colonized = WithLantids();
			ExpectLantidsGain(colonized, "3-18", 0, "their mine beside the Xenos' in sector 3");
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void AMineNewInBothWaysScoresTheTileOnce()
		{
			// Under the sector tile, 4-0 is in a new sector and on a new type: the tile scores its sector only
			var g = WithTile(SectorTile);
			ExpectGain(g, Mine(g, "4-0"), 3, "a mine on Titanium in sector 4");
		}

		[Theory]
		[Trait("Rule", "LF-TILE-09")]
		[InlineData(RoundScoringTileType.PointsPerResearchLab4, 4, 8)]
		[InlineData(RoundScoringTileType.PointsPerNewSector3, 3, 6)]
		[InlineData(RoundScoringTileType.PointsPerNewPlanetType3, 4, 6)]
		public void TheAutomaScoresThePrintedVpOfANewRoundTile(RoundScoringTileType tile, int early, int late)
		{
			// LF art Boards/ScoringTiles: the two numbers at the top of each picture, for rounds 1 to 3 and 4 to 6
			foreach (var round in new[] { 1, 2, 3 })
			{
				Assert.Equal(early, AutomaRules.PassVp(tile, round));
			}
			foreach (var round in new[] { 4, 5, 6 })
			{
				Assert.Equal(late, AutomaRules.PassVp(tile, round));
			}
		}

		[Fact]
		[Trait("Rule", "LF-TILE-10")]
		public void AnArtifactsMineScoresTheTypeTileAndNoSector()
		{
			// LF p.15: the asteroid artifact is 7 VP and "counts for all purposes as a mine on an asteroid", "as if you are
			// currently building a mine", and it is "not allocated to a particular sector"
			var g = WithTheArtifacts(TypeTile);
			ExpectGain(g, Examine(ArtifactType.AsteroidMine), 7 + 3, "the asteroid artifact under the type tile");

			var sector = WithTheArtifacts(SectorTile);
			ExpectGain(sector, Examine(ArtifactType.AsteroidMine), 7, "the asteroid artifact under the sector tile");

			// Asteroids already colonized on I2-0
			var known = WithTheArtifacts(TypeTile).PlaceBuilding(Race.Terrans, "I2-0", BuildingType.Mine);
			ExpectGain(known, Examine(ArtifactType.AsteroidMine), 7, "the asteroid artifact, asteroids already colonized");
		}

		/// <summary>TileSteps' game with the tile on round 1.</summary>
		private static RuleGame WithTile(RoundScoringTileType tile)
		{
			return ScoringSteps.WithRoundTile(TileSteps.Start(), tile);
		}

		/// <summary>The game of WithTile with the asteroid and the protoplanet artifacts on the Twilight, a Terrans' shuttle on it and power 4, 4, 0.</summary>
		private static RuleGame WithTheArtifacts(RoundScoringTileType tile)
		{
			var g = ScoringSteps.WithRoundTile(
				TileSteps.Start(s => s.Artifacts = new[] { ArtifactType.AsteroidMine, ArtifactType.ProtoplanetMine }),
				tile);
			g.Edit(Race.Terrans, state => SetPower(state, 4, 4, 0));
			return TileSteps.WithShuttle(g, Race.Terrans, Spaceship.Twilight);
		}

		/// <summary>A mine built for real: the Terrans are given 20 ore and 10 credits for it.</summary>
		private static ColonizePlanetAction Mine(RuleGame g, string hexId)
		{
			return Resourced(g, new ColonizePlanetAction { TargetHexId = hexId });
		}

		/// <summary>The action, the Terrans given 20 ore and 10 credits to pay for it.</summary>
		private static T Resourced<T>(RuleGame g, T action) where T : PlayerAction
		{
			g.Edit(Race.Terrans, state =>
			{
				state.Resources.Ores += 20;
				state.Resources.Credits += 10;
			});
			return action;
		}

		/// <summary>The Lantids (first) and the Xenos on the board of TileSteps, the setup played with its defaults, the sector tile on round 1.</summary>
		private static RuleGame WithLantids()
		{
			return ScoringSteps.WithRoundTile(RuleGame.StartLostFleet(Race.Lantids, Race.Xenos).SkipSetupWithDefaults(), SectorTile);
		}

		/// <summary>The Lantids build a mine on hexId with 20 ore and 10 credits given: beside the Xenos', and their VP are vp more.</summary>
		private static void ExpectLantidsGain(RuleGame g, string hexId, int vp, string what)
		{
			g.Edit(Race.Lantids, state =>
			{
				state.Resources.Ores += 20;
				state.Resources.Credits += 10;
			});
			var before = g.Player(Race.Lantids).State.Points;
			g.Play(Race.Lantids, new ColonizePlanetAction { TargetHexId = hexId });
			g.Expect($"structures on {hexId}", 2, g.Hex(hexId).Buildings.Count);
			g.Expect($"Lantids' VP after {what}, from {before}", before + vp, g.Player(Race.Lantids).State.Points);
		}

		private static ExamineArtifactAction Examine(ArtifactType artifact) => new() { Artifact = artifact };

		private static int Points(RuleGame g) => g.Player(Race.Terrans).State.Points;

		/// <summary>The Terrans play the action: their VP after it are their VP before it and vp more.</summary>
		private static void ExpectGain(RuleGame g, PlayerAction action, int vp, string what)
		{
			var before = Points(g);
			g.Play(Race.Terrans, action);
			g.Expect($"Terrans' VP after {what}, from {before}", before + vp, Points(g));
		}
	}
}
