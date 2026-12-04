using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Automa;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using Rules.Test.Scenario;
using Xunit;
using static Rules.Test.Scenario.RuleSteps;

namespace Rules.Test.LostFleet
{
	/// <summary>
	/// The four new round boosters (LF p.14, Appendix III; LF art Boards/RoundBoosters), on the board of TileSteps: the Terrans
	/// first, the Xenos second. A booster's income is measured as RoundBoosterIncomeTests measures it: two games that differ only
	/// in the booster the Terrans take when they pass round 1, the new one or TerraformActionGainCredits (2 credits, RB p.23).
	/// The VP for passing are what the Terrans gain when they return the booster they took in the setup.
	/// </summary>
	public class NewRoundBoosterTests
	{
		private const string Transdim = "1-10";
		private const string Asteroids = "I2-0";

		[Theory]
		[Trait("Rule", "LF-TILE-01")]
		[Trait("Rule", "LF-TILE-02")]
		[Trait("Rule", "LF-TILE-03")]
		[Trait("Rule", "LF-TILE-04")]
		[InlineData(RoundBoosterType.PassPointsPerGaiaformerGainOre, 1, 0, 0)]
		[InlineData(RoundBoosterType.PassPointsPerPlanetTypeGainOre, 1, 0, 0)]
		[InlineData(RoundBoosterType.PassPointsPerDeepSpaceSectorGainCredits, 0, 3, 0)]
		[InlineData(RoundBoosterType.GaiaProjectActionGainPower, 0, 0, 2)]
		public void ANewBoosterGivesItsIncome(RoundBoosterType booster, int ore, int credits, int powerCharged)
		{
			// LF p.14: "income (1 ore, 3 credits, or 2 power)", the lower half of each picture
			RuleGame NewGame() => TileSteps.StartWithBoosters(
				RoundBoosterType.GainPowerTokensGainOre, RoundBoosterType.GainOreGainKnowledge,
				booster, RoundBoosterType.TerraformActionGainCredits, RoundBoosterType.GainCreditsGainQic);
			var g = NewGame();
			var control = NewGame();

			var added = IncomeOfNextRound(g, Race.Terrans, booster)
				.Minus(IncomeOfNextRound(control, Race.Terrans, RoundBoosterType.TerraformActionGainCredits));

			g.Expect($"income of {booster} less TerraformActionGainCredits", new IncomeGained(ore, credits - 2, 0, 0, powerCharged), added);
		}

		[Fact]
		[Trait("Rule", "LF-TILE-01")]
		public void TheGaiaformerBoosterScoresThreeVpForEachGaiaformerOnTheBoardOrOnAPlanet()
		{
			// LF p.14: "3 victory points for each of your Gaiaformers, regardless of whether the Gaiaformer is on your Faction
			// board or is deployed". The Terrans start with 1 Gaiaformer (their Gaia Project level 1)
			var one = Holding(RoundBoosterType.PassPointsPerGaiaformerGainOre);
			one.Expect("Terrans' VP for passing with 1 Gaiaformer", 3, TileSteps.PassingVp(one));

			// Their three Gaiaformers, one of them sent to the Transdim planet 1-10 by a Gaia project
			var three = Holding(RoundBoosterType.PassPointsPerGaiaformerGainOre).Edit(Race.Terrans, state =>
			{
				state.Gaiaformers.ForEach(gf => (gf.Unlocked, gf.Available) = (true, true));
				SetPower(state, 4, 4, 0);
			});
			three.Play(Race.Terrans, new StartGaiaProjectAction { HexId = Transdim });
			three.Play(Race.Terrans, new PassTurnAction());
			var gaiaformers = three.Player(Race.Terrans).State.Gaiaformers;
			three.Expect("Terrans' Gaiaformers on 1-10", 1, gaiaformers.Count(gf => gf.OnHexId == Transdim));
			three.Expect("Terrans' Gaiaformers on the faction board", 2, gaiaformers.Count(gf => gf.Unlocked && gf.Available));
			three.Expect("Terrans' VP for passing with 3 Gaiaformers", 9, TileSteps.PassingVp(three));
		}

		[Fact]
		[Trait("Rule", "LF-TILE-01")]
		public void AGaiaformerUsedForAsteroidsScoresNothing()
		{
			// LF p.14: "You do not receive any victory points for Gaiaformers that you have used for colonizing asteroids"; the
			// Gaiaformer of a mine on asteroids is used up (LF p.10)
			var one = Holding(RoundBoosterType.PassPointsPerGaiaformerGainOre);
			one.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = Asteroids });
			one.Play(Race.Terrans, new PassTurnAction());
			one.Expect("Terrans' VP for passing, their only Gaiaformer used up", 0, TileSteps.PassingVp(one));

			var three = Holding(RoundBoosterType.PassPointsPerGaiaformerGainOre)
				.Edit(Race.Terrans, state => state.Gaiaformers.ForEach(gf => (gf.Unlocked, gf.Available) = (true, true)));
			three.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = Asteroids });
			three.Play(Race.Terrans, new PassTurnAction());
			three.Expect("Terrans' VP for passing, 1 of 3 Gaiaformers used up", 6, TileSteps.PassingVp(three));
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void AGaiaformerNotGainedYetIsNotCounted()
		{
			// The author's call 1: a Gaiaformer not yet gained by research is not "yours". The Xenos start at Gaia Project level 0
			var g = TileSteps.StartWithBoosters(
				RoundBoosterType.GainPowerTokensGainOre, RoundBoosterType.PassPointsPerGaiaformerGainOre,
				RoundBoosterType.GainCreditsGainQic, RoundBoosterType.TerraformActionGainCredits, RoundBoosterType.BoostRangeGainPower);
			g.Expect("Gaiaformers of the Xenos", 0, GaiaformingUtils.GaiaformersOf(g.Player(Race.Xenos).State));
			g.Expect("Gaiaformers of the Terrans", 1, GaiaformingUtils.GaiaformersOf(g.Player(Race.Terrans).State));

			g.Play(Race.Terrans, Pass(FreeBooster(g)));
			var points = g.Player(Race.Xenos).State.Points;
			g.Play(Race.Xenos, Pass(FreeBooster(g)));

			g.Expect("Xenos' VP for passing", 0, g.Player(Race.Xenos).State.Points - points);
		}

		[Fact]
		[Trait("Rule", "LF-TILE-02")]
		public void ThePlanetTypeBoosterScoresOneVpForEachPlanetType()
		{
			// LF p.14: "1 victory point for each planet type that you have colonized". After the setup: Terra
			var start = Holding(RoundBoosterType.PassPointsPerPlanetTypeGainOre);
			start.Expect("Terrans' VP for passing with 1 planet type", 1, TileSteps.PassingVp(start));

			// Titanium, asteroids and a protoplanet are three more types (LF p.10)
			var four = Holding(RoundBoosterType.PassPointsPerPlanetTypeGainOre)
				.PlaceBuilding(Race.Terrans, "4-0", BuildingType.Mine)
				.PlaceBuilding(Race.Terrans, Asteroids, BuildingType.Mine)
				.PlaceBuilding(Race.Terrans, "I4-0", BuildingType.Mine);
			four.Expect("Terrans' VP for passing with 4 planet types", 4, TileSteps.PassingVp(four));

			// LF p.15: the asteroid artifact "counts for all purposes as a mine on an asteroid"
			var artifact = WithTheAsteroidArtifact(Holding(RoundBoosterType.PassPointsPerPlanetTypeGainOre));
			artifact.Expect("mines on asteroids", 0, artifact.Game.BoardState.Map.Hexes.Count(h => h.PlanetType == PlanetType.Asteroids && h.Buildings.Any()));
			artifact.Expect("Terrans' VP for passing with Terra and the asteroid artifact", 2, TileSteps.PassingVp(artifact));
		}

		[Fact]
		[Trait("Rule", "LF-TILE-03")]
		public void TheDeepSpaceBoosterScoresTwoVpForEachDeepSpaceSectorColonized()
		{
			// LF p.14: "2 victory points for each Deep Space sector in which you have colonized at least one planet". Two planets
			// of deep space tile 11, one of tile 12, and the asteroids of an interspace tile, which is no sector (LF p.14)
			var g = Holding(RoundBoosterType.PassPointsPerDeepSpaceSectorGainCredits)
				.PlaceBuilding(Race.Terrans, "11a-0", BuildingType.Mine)
				.PlaceBuilding(Race.Terrans, "11a-1", BuildingType.Mine)
				.PlaceBuilding(Race.Terrans, "12b-1", BuildingType.Mine)
				.PlaceBuilding(Race.Terrans, Asteroids, BuildingType.Mine);
			g.Expect("Terrans' VP for passing with 2 deep space sectors", 4, TileSteps.PassingVp(g));

			var none = Holding(RoundBoosterType.PassPointsPerDeepSpaceSectorGainCredits);
			none.Expect("Terrans' VP for passing with no deep space sector", 0, TileSteps.PassingVp(none));

			// An artifact's mine stands on no space, so it is in no sector (LF p.15)
			var artifact = WithTheAsteroidArtifact(Holding(RoundBoosterType.PassPointsPerDeepSpaceSectorGainCredits));
			artifact.Expect("Terrans' VP for passing with the asteroid artifact", 0, TileSteps.PassingVp(artifact));
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void TheAutomaHoldsANewBoosterAndGainsNothing()
		{
			// The Automa holds a new booster as any other and gains nothing from it: its pass scores the round tile's numbers
			// only (the plan's call 11)
			var boosters = new[]
			{
				RoundBoosterType.PassPointsPerGaiaformerGainOre, RoundBoosterType.PassPointsPerPlanetTypeGainOre,
				RoundBoosterType.PassPointsPerDeepSpaceSectorGainCredits, RoundBoosterType.GaiaProjectActionGainPower,
				RoundBoosterType.GainOreGainKnowledge,
			};
			var g = RuleGame.StartLostFleetSolo(s => s.RoundBoosters = boosters, Race.Terrans, Race.HadschHallas)
				.SkipSetupWithDefaults()
				.SkipToRound(3);

			g.Expect("round", 3, g.Game.Rounds.CurrentRound);
			var automa = g.Game.GetPlayer(PlayerInGame.AutomaId);
			g.Expect("the Automa holds one of the game's boosters", true, boosters.Contains(automa.State.RoundBooster.Id));

			var passes = g.Game.GameLogs
				.Where(l => l.PlayerId == PlayerInGame.AutomaId && l.Message.StartsWith("passes"))
				.Take(2)
				.ToList();
			g.Expect("the Automa's passes of rounds 1 and 2", 2, passes.Count);
			for (var round = 1; round <= 2; round++)
			{
				var tile = Boards.LostFleetRoundTiles[round - 1];
				var expected = AutomaRules.WithDifficulty(AutomaRules.PassVp(tile, round), AutomaDifficulty.Automa);
				g.Expect($"VP of the Automa's pass in round {round}", expected, PointsIn(passes[round - 1]));
			}
			// The numbers printed on those tiles: 3 for PointsPerTradingStation3 in round 1, 4 for PointsPerMine2 in round 2
			g.Expect("VP of the Automa's pass in round 1", 3, PointsIn(passes[0]));
			g.Expect("VP of the Automa's pass in round 2", 4, PointsIn(passes[1]));
		}

		/// <summary>TileSteps' game in which the Terrans took the booster in the setup, the four others free.</summary>
		private static RuleGame Holding(RoundBoosterType booster)
		{
			return TileSteps.StartWithBoosters(
				booster, RoundBoosterType.GainOreGainKnowledge,
				RoundBoosterType.GainCreditsGainQic, RoundBoosterType.TerraformActionGainCredits, RoundBoosterType.BoostRangeGainPower);
		}

		/// <summary>The Terrans examine the asteroid artifact for real (LF p.9) from a shuttle on the Twilight, and end the turn.</summary>
		private static RuleGame WithTheAsteroidArtifact(RuleGame g)
		{
			g = TileSteps.WithShuttle(g.Edit(Race.Terrans, state => SetPower(state, 4, 4, 0)), Race.Terrans, Spaceship.Twilight);
			g.Play(Race.Terrans, new ExamineArtifactAction { Artifact = ArtifactType.AsteroidMine });
			g.Play(Race.Terrans, new PassTurnAction());
			g.Expect("Terrans' planet types", "Terra,Asteroids", string.Join(",", g.Player(Race.Terrans).State.KnownPlanetTypes));
			return g;
		}

		/// <summary>The VP a move's log says its player gained ("gains 3VP (round scoring tile)").</summary>
		private static int PointsIn(GameLog log)
		{
			return (log.SubLogs ?? new List<GameLog>())
				.Select(l => Regex.Match(l.Message, @"^gains (\d+)VP"))
				.Where(m => m.Success)
				.Sum(m => int.Parse(m.Groups[1].Value));
		}
	}
}
