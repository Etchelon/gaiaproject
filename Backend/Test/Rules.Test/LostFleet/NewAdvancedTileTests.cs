using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Players;
using Rules.Test.Scenario;
using Rules.Test.Scoring;
using Rules.Test.Technology;
using Xunit;
using static Rules.Test.Scenario.RuleSteps;

namespace Rules.Test.LostFleet
{
	/// <summary>
	/// The six new advanced tech tiles (LF p.15, Appendix V; LF art Boards/TechTiles), on the board of TileSteps: the Terrans
	/// first, their mines on 1-7 and 3-16, round 1 scoring trading stations. A tile of immediate VP is taken for real
	/// (TileSteps.TakeAdvancedTile); a tile that works afterwards is given by the shortcut TechSteps.GiveAdvancedTile, covering
	/// the standard tile TechSteps.Covered.
	/// </summary>
	public class NewAdvancedTileTests
	{
		[Fact]
		[Trait("Rule", "LF-TILE-17")]
		public void SixVpForEachInstituteAndAcademy()
		{
			// LF p.15 and LF art ADVpiaV: 6 VP for each planetary institute and academy. The institute and one academy: 12
			var two = TileSteps.Start()
				.PlaceBuilding(Race.Terrans, "3-16", BuildingType.PlanetaryInstitute)
				.PlaceBuilding(Race.Terrans, "4-15", BuildingType.AcademyLeft);
			two.Expect("VP for the institute and an academy", 12, TileSteps.TakeAdvancedTile(two, AdvancedTechnologyTileType.Immediate6PointsPerBigBuilding));

			// With the other academy too: 18
			var three = TileSteps.Start()
				.PlaceBuilding(Race.Terrans, "3-16", BuildingType.PlanetaryInstitute)
				.PlaceBuilding(Race.Terrans, "4-15", BuildingType.AcademyLeft)
				.PlaceBuilding(Race.Terrans, "3-12", BuildingType.AcademyRight);
			three.Expect("VP for the institute and two academies", 18, TileSteps.TakeAdvancedTile(three, AdvancedTechnologyTileType.Immediate6PointsPerBigBuilding));

			// With neither, only the mine on 3-16 and the research lab of the helper on 1-7: nothing, and the tile is theirs
			var none = TileSteps.Start();
			none.Expect("VP without an institute or an academy", 0, TileSteps.TakeAdvancedTile(none, AdvancedTechnologyTileType.Immediate6PointsPerBigBuilding));
			none.Expect("the tile taken", true,
				none.Player(Race.Terrans).State.AdvancedTechnologyTiles.Any(t => t.Id == AdvancedTechnologyTileType.Immediate6PointsPerBigBuilding));
		}

		[Fact]
		[Trait("Rule", "LF-TILE-17")]
		public void TheAcademyThatGainsTheTileCountsForIt()
		{
			// LF p.15 and LF art ADVpiaV: 6 VP for each planetary institute and academy. An academy gives its tech tile at once
			// (RB p.13): the research lab on 1-7 upgraded to an academy for real, the Terrans' one big building, then this tile
			// taken: 6
			var g = TileSteps.Start();
			g.Expect("VP for the academy just built", 6,
				TileSteps.TakeAdvancedTile(g, AdvancedTechnologyTileType.Immediate6PointsPerBigBuilding, BuildingType.AcademyLeft));
			g.Expect("structure on 1-7", BuildingType.AcademyLeft, g.Hex("1-7").Buildings.Single().Type);
		}

		[Fact]
		[Trait("Rule", "LF-TILE-18")]
		public void FourVpForEachDeepSpaceSectorColonized()
		{
			// LF p.15 and LF art ADVdspV: 4 VP for each deep space sector with a colonized planet. Two planets of deep space tile
			// 11 are one sector, deep space tile 12 another; the interspace tile of I2-0 is no sector: 2 sectors
			var g = TileSteps.Start()
				.PlaceBuilding(Race.Terrans, "11a-0", BuildingType.Mine)
				.PlaceBuilding(Race.Terrans, "11a-1", BuildingType.Mine)
				.PlaceBuilding(Race.Terrans, "12b-1", BuildingType.Mine)
				.PlaceBuilding(Race.Terrans, "I2-0", BuildingType.Mine);

			g.Expect("VP for 2 deep space sectors", 8, TileSteps.TakeAdvancedTile(g, AdvancedTechnologyTileType.Immediate4PointsPerDeepSpaceSector));
		}

		[Fact]
		[Trait("Rule", "LF-TILE-19")]
		public void PassingScoresTwoVpForEachDeepSpaceSectorColonized()
		{
			// LF art ADVdspP: when passing, 2 VP for each deep space sector with a colonized planet. Deep space tiles 11, 12, 13
			var g = Given(AdvancedTechnologyTileType.Pass2PointsPerDeepSpaceSector)
				.PlaceBuilding(Race.Terrans, "11a-1", BuildingType.Mine)
				.PlaceBuilding(Race.Terrans, "12b-1", BuildingType.Mine)
				.PlaceBuilding(Race.Terrans, "13a-1", BuildingType.Mine);

			g.Expect("VP for passing with 3 deep space sectors", 6, TileSteps.PassingVp(g));
		}

		[Fact]
		[Trait("Rule", "LF-TILE-16")]
		public void PassingScoresTwoVpForEachAsteroidColonized()
		{
			// LF p.15: "When you pass, you gain 2 victory points for each asteroid that you have colonized". Two asteroids; a
			// protoplanet is no asteroid
			var g = WithAsteroidsAndAProtoplanet();

			g.Expect("VP for passing with 2 asteroids", 4, TileSteps.PassingVp(g));
		}

		[Fact]
		[Trait("Rule", "LF-TILE-16")]
		public void TheAsteroidArtifactCountsForTheAsteroidTile()
		{
			// LF p.15: the asteroid artifact "counts for all purposes as a mine on an asteroid": 3 asteroids
			var g = WithAsteroidsAndAProtoplanet().Edit(Race.Terrans, state => state.Artifacts = new() { ArtifactType.AsteroidMine });

			g.Expect("VP for passing with 2 asteroids and the artifact", 6, TileSteps.PassingVp(g));
		}

		[Fact]
		[Trait("Rule", "LF-TILE-20")]
		public void AQicActionScoresFourVp()
		{
			// LF art ADVact: 4 VP for a Q.I.C. action. The T F Mars' space 1 costs 2 Q.I.C. and scores 2 VP and 1 VP per standard
			// tile (LF p.13): the Terrans own one, the tile covered. 3 of the space and 4 of the tile
			var g = Given(AdvancedTechnologyTileType.Passive4PointsPerQicAction).Edit(Race.Terrans, state => state.Resources.Qic = 2);
			TileSteps.WithShuttle(g, Race.Terrans, Spaceship.TFMars);

			var vp = VpOf(g, new ShipActionAction { Ship = Spaceship.TFMars, Space = 1 });

			g.Expect("VP for the T F Mars' Q.I.C. space", 7, vp);
		}

		[Fact]
		[Trait("Rule", "LF-TILE-20")]
		public void OnlyAQicActionScoresTheTile()
		{
			// The author's call 7: a space paid with power and knowledge is no Q.I.C. action. The Eclipse's space 2: nothing of
			// the tile
			var power = Given(AdvancedTechnologyTileType.Passive4PointsPerQicAction).Edit(Race.Terrans, state =>
			{
				SetPower(state, 0, 0, 3);
				state.Resources.Knowledge = 2;
			});
			TileSteps.WithShuttle(power, Race.Terrans, Spaceship.Eclipse);
			power.Expect("VP for the Eclipse's power space", 0, VpOf(power, new ShipActionAction { Ship = Spaceship.Eclipse, Space = 2 }));

			// Q.I.C. paid for range are no Q.I.C. action: the asteroids 12b-1, 3 spaces from 3-16, reached with 1 Q.I.C.
			var range = Given(AdvancedTechnologyTileType.Passive4PointsPerQicAction).Edit(Race.Terrans, state => state.Resources.Qic = 1);
			range.Expect("VP for a mine reached with a Q.I.C.", 0, VpOf(range, new ColonizePlanetAction { TargetHexId = "12b-1" }));
			range.Expect("Terrans' Q.I.C. left", 0, range.Player(Race.Terrans).State.Resources.Qic);
		}

		[Fact]
		[Trait("Rule", "LF-TILE-21")]
		public void EachTerraformingStepScoresTwoVp()
		{
			// LF art ADVter: 2 VP for each terraforming step. The Titanium planet 4-0 is 2 steps from Terra (RB p.12): 4
			var titanium = Given(AdvancedTechnologyTileType.Passive2PointsPerTerraformingStep).Edit(Race.Terrans, Rich);
			titanium.Expect("VP for 2 steps", 4, VpOf(titanium, new ColonizePlanetAction { TargetHexId = "4-0" }));

			// A protoplanet takes 3 steps (LF p.10): 6 of the tile and 6 of the protoplanet
			var protoplanet = Given(AdvancedTechnologyTileType.Passive2PointsPerTerraformingStep)
				.PlaceBuilding(Race.Terrans, "5outlined-0", BuildingType.Mine)
				.Edit(Race.Terrans, Rich);
			protoplanet.Expect("VP for the protoplanet's 3 steps", 12, VpOf(protoplanet, new ColonizePlanetAction { TargetHexId = "I4-0" }));

			// Asteroids take no step
			var asteroids = Given(AdvancedTechnologyTileType.Passive2PointsPerTerraformingStep).Edit(Race.Terrans, Rich);
			asteroids.Expect("VP for asteroids", 0, VpOf(asteroids, new ColonizePlanetAction { TargetHexId = "I2-0" }));
		}

		[Fact]
		[Trait("Rule", "LF-TILE-21")]
		public void FreeStepsScoreToo()
		{
			// LF art ADVter, the author's call 8: a free step is a step. With 1 free step, 1 step of 3 ore is left to pay on 4-0,
			// then the mine's 1 ore and 2 credits; both steps score
			var g = Given(AdvancedTechnologyTileType.Passive2PointsPerTerraformingStep).Edit(Race.Terrans, state =>
			{
				state.TempTerraformationSteps = 1;
				state.Resources.Ores = 4;
				state.Resources.Credits = 2;
			});

			g.Expect("VP for 2 steps, 1 of them free", 4, VpOf(g, new ColonizePlanetAction { TargetHexId = "4-0" }));
			g.Expect("Terrans' ore left", 0, g.Player(Race.Terrans).State.Resources.Ores);
			g.Expect("Terrans' credits left", 0, g.Player(Race.Terrans).State.Resources.Credits);
		}

		[Fact]
		[Trait("Rule", "LF-TILE-21")]
		public void TheTileAndTheRoundTileForTerraformingBothScore()
		{
			// LF art ADVter: 2 VP for each terraforming step; the base round tile does the same in its round (RB p.24). Both on the
			// mine on 4-0, 2 steps from Terra (RB p.12): 4 of each, the round tile's first
			var g = ScoringSteps.WithRoundTile(Given(AdvancedTechnologyTileType.Passive2PointsPerTerraformingStep),
					RoundScoringTileType.PointsPerTerraformingStep2)
				.Edit(Race.Terrans, Rich);

			g.Expect("VP for 2 steps under both tiles", 8, VpOf(g, new ColonizePlanetAction { TargetHexId = "4-0" }));
			var mine = g.Game.Actions.Last(a => a is ColonizePlanetAction).Id;
			var log = g.Game.GameLogs.Single(l => l.ActionId == mine);
			var tileGains = new[] { log }.Concat(log.SubLogs ?? new List<GameLog>())
				.SelectMany(l => Regex.Matches(l.Message, @"\d+VP \((Scoring tile|Advanced tile)\)"))
				.Select(m => m.Value);
			g.Expect("the tiles' gains in the log", "4VP (Scoring tile), 4VP (Advanced tile)", string.Join(", ", tileGains));
		}

		private static RuleGame Given(AdvancedTechnologyTileType tile) => TechSteps.GiveAdvancedTile(TileSteps.Start(), Race.Terrans, tile);

		/// <summary>The asteroid tile given, mines on the asteroids I2-0 and 12b-1 and on the protoplanet I4-0.</summary>
		private static RuleGame WithAsteroidsAndAProtoplanet()
		{
			return Given(AdvancedTechnologyTileType.Pass2PointsPerAsteroid)
				.PlaceBuilding(Race.Terrans, "I2-0", BuildingType.Mine)
				.PlaceBuilding(Race.Terrans, "12b-1", BuildingType.Mine)
				.PlaceBuilding(Race.Terrans, "I4-0", BuildingType.Mine);
		}

		private static void Rich(PlayerState state)
		{
			state.Resources.Ores = 20;
			state.Resources.Credits = 10;
		}

		/// <summary>The VP the Terrans gain by playing the move.</summary>
		private static int VpOf(RuleGame g, PlayerAction action)
		{
			var points = g.Player(Race.Terrans).State.Points;
			g.Play(Race.Terrans, action);
			return g.Player(Race.Terrans).State.Points - points;
		}
	}
}
