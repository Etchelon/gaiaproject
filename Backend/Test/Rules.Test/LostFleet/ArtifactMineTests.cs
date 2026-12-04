using System;
using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Catalog;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Board;
using GaiaProject.Engine.Model.Players;
using Rules.Test.Scenario;
using Rules.Test.Technology;
using Xunit;
using static Rules.Test.Scenario.RuleSteps;

namespace Rules.Test.LostFleet
{
	/// <summary>
	/// The two artifacts that count as a mine (LF p.15). Game(a, b) is a 2-player Lost Fleet game on the board of
	/// Boards.LostFleet in round 1, the Terrans playing first against the Xenos, with the artifacts a and b on the Twilight
	/// (I1-0) in that order and the round tiles Tiles, of which round 1 scores no mine and no research step, unless the test
	/// names others; the Terrans' starting mines stand on 1-7 and 3-16 (2 mines, 1 planet type: Terra), the Xenos' on 1-8,
	/// 2-10 and 3-18; the Terrans have an Exploration Shuttle on the Twilight (put there by editing the stored game) and power
	/// 4, 4, 0. The filler artifact, Immediate3PointsPerScienceLevel, gives nothing at Science level 0.
	/// </summary>
	public class ArtifactMineTests
	{
		private const ArtifactType Filler = ArtifactType.Immediate3PointsPerScienceLevel;
		private const AdvancedTechnologyTileType ExtensionTile = Boards.LostFleetExtensionTile;

		private static readonly RoundScoringTileType[] Tiles =
		{
			RoundScoringTileType.PointsPerTradingStation3,
			RoundScoringTileType.PointsPerMine2,
			RoundScoringTileType.PointsPerTradingStation4,
			RoundScoringTileType.PointsPerGaiaPlanet3,
			RoundScoringTileType.PointsPerGaiaPlanet4,
			RoundScoringTileType.PointsPerBigBuilding5,
		};

		[Fact]
		[Trait("Rule", "LF-SHIP-69")]
		public void TheAsteroidArtifactGivesSevenPointsAndAsteroidsAsAPlanetType()
		{
			// LF p.15: "Immediately and only once receive 7 victory points", and it counts as colonizing asteroids. No mine is
			// built: the Gaiaformer a mine on asteroids uses up (LF p.10) is neither needed nor retired
			const ArtifactType asteroid = ArtifactType.AsteroidMine;
			var g = Game(asteroid, Filler).Edit(Race.Terrans, state => state.Gaiaformers.ForEach(gf => gf.Available = false));
			var before = g.Player(Race.Terrans).State.Clone();

			g.Play(Race.Terrans, Examine(asteroid));

			var after = g.Player(Race.Terrans).State;
			g.Expect("Terrans' VP gained", 7, after.Points - before.Points);
			g.Expect("Terrans' planet types", "Terra,Asteroids", string.Join(",", after.KnownPlanetTypes));
			g.Expect("mines of the Terrans' artifacts", 1, ArtifactRules.Mines(after));
			g.Expect("Terrans' Gaiaformers", Gaiaformers(before), Gaiaformers(after));
			ExpectPower(g, Race.Terrans, 0, 2, 0);
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-70")]
		public void TheProtoplanetArtifactGivesSevenPointsAndAProtoplanetAsAPlanetType()
		{
			// LF p.15: 7 VP, "neither do you receive 6 victory points for colonizing a protoplanet"
			const ArtifactType proto = ArtifactType.ProtoplanetMine;
			var g = Game(proto, Filler);
			var before = g.Player(Race.Terrans).State.Clone();

			g.Play(Race.Terrans, Examine(proto));

			var after = g.Player(Race.Terrans).State;
			g.Expect("Terrans' VP gained", 7, after.Points - before.Points);
			g.Expect("Terrans' planet types", "Terra,Protoplanet", string.Join(",", after.KnownPlanetTypes));
			g.Expect("mines of the Terrans' artifacts", 1, ArtifactRules.Mines(after));

			// Both, in two turns of the Terrans: two more planet types, two mines
			var both = Game(ArtifactType.AsteroidMine, proto).Edit(Race.Terrans, state => SetPower(state, 6, 6, 0));
			both.Play(Race.Terrans, Examine(ArtifactType.AsteroidMine));
			both.Play(Race.Terrans, new PassTurnAction());
			PassUntilTurnOf(both, Race.Terrans);
			both.Play(Race.Terrans, Examine(proto));
			var state = both.Player(Race.Terrans).State;
			both.Expect("Terrans' planet types", 3, state.KnownPlanetTypes.Count);
			both.Expect("mines of the Terrans' artifacts", 2, ArtifactRules.Mines(state));
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-71")]
		public void NoSectorNoMineOnTheMapAndNoMineOffTheFactionBoard()
		{
			// LF p.15: "This colonization is not allocated to a particular sector ... However, you do not actually place a mine on it"
			const ArtifactType proto = ArtifactType.ProtoplanetMine;
			var g = IncomeGame(proto);
			var before = g.Player(Race.Terrans).State.Clone();
			var structures = StructuresOnTheMap(g.Game);

			g.Play(Race.Terrans, Examine(proto));

			var after = g.Player(Race.Terrans).State;
			g.Expect("Terrans' VP gained, without a protoplanet's 6", 7, after.Points - before.Points);
			g.Expect("Terrans' colonized sectors", string.Join(",", before.ColonizedSectors), string.Join(",", after.ColonizedSectors));
			g.Expect("structures on the map", structures, StructuresOnTheMap(g.Game));
			g.Expect("Terrans' mines on the map", 2, after.Buildings.Mines);

			// No income: the next round's income is that of the same game in which the Terrans took the filler artifact
			g.Play(Race.Terrans, new PassTurnAction());
			var filler = IncomeGame(proto);
			filler.Play(Race.Terrans, Examine(Filler));
			filler.Play(Race.Terrans, new PassTurnAction());
			Assert.Equal(
				IncomeOfNextRound(filler, Race.Terrans, RoundBoosterType.TerraformActionGainCredits),
				IncomeOfNextRound(g, Race.Terrans, RoundBoosterType.TerraformActionGainCredits));

			// No mine leaves the faction board: a player with all 8 on the map takes it all the same
			var allBuilt = Game(proto, Filler).Edit(Race.Terrans, state => state.Buildings.Mines = 8);
			allBuilt.Play(Race.Terrans, Examine(proto));
			allBuilt.Expect("Terrans' mines on the map", 8, allBuilt.Player(Race.Terrans).State.Buildings.Mines);
			allBuilt.Expect("mines of the Terrans' artifacts", 1, ArtifactRules.Mines(allBuilt.Player(Race.Terrans).State));
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-72")]
		public void WhenTakenItScoresWhatBuildingAMineScores()
		{
			// LF p.15: "as if you are currently building a mine". The round's tile of 2 VP per mine (RB p.9)
			const ArtifactType asteroid = ArtifactType.AsteroidMine;
			var mineRound = Game(asteroid, Filler, new[]
			{
				RoundScoringTileType.PointsPerMine2,
				RoundScoringTileType.PointsPerTradingStation3,
				RoundScoringTileType.PointsPerTradingStation4,
				RoundScoringTileType.PointsPerGaiaPlanet3,
				RoundScoringTileType.PointsPerGaiaPlanet4,
				RoundScoringTileType.PointsPerBigBuilding5,
			});
			ExpectPoints(mineRound, asteroid, 7 + 2);

			// The advanced tile of 3 VP per mine built (RB p.24)
			var tile = TechSteps.GiveAdvancedTile(Game(asteroid, Filler), Race.Terrans, AdvancedTechnologyTileType.Passive3PointsPerMine);
			ExpectPoints(tile, asteroid, 7 + 3);

			// The Geodens with their planetary institute: 3 knowledge for a new planet type (RB p.17)
			var geodens = GeodensWithTheirInstitute();
			var before = geodens.Player(Race.Geodens).State.Clone();
			geodens.Play(Race.Geodens, Examine(asteroid));
			var after = geodens.Player(Race.Geodens).State;
			geodens.Expect("Geodens' VP gained", 7, after.Points - before.Points);
			geodens.Expect("Geodens' knowledge gained", 3, after.Resources.Knowledge - before.Resources.Knowledge);
			geodens.Expect("Geodens' planet types gained", 1, after.KnownPlanetTypes.Count - before.KnownPlanetTypes.Count);

			// Asteroids already known: no knowledge, no new planet type
			var known = GeodensWithTheirInstitute().Edit(Race.Geodens, state => state.KnownPlanetTypes.Add(PlanetType.Asteroids));
			before = known.Player(Race.Geodens).State.Clone();
			known.Play(Race.Geodens, Examine(asteroid));
			after = known.Player(Race.Geodens).State;
			known.Expect("Geodens' VP gained", 7, after.Points - before.Points);
			known.Expect("Geodens' knowledge gained", 0, after.Resources.Knowledge - before.Resources.Knowledge);
			known.Expect("Geodens' planet types gained", 0, after.KnownPlanetTypes.Count - before.KnownPlanetTypes.Count);
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-72")]
		public void ItIsCountedWhereverMinesAreCounted()
		{
			// LF p.15: "the artifact counts for all purposes as a mine". (a) The booster of 1 VP per mine on passing (RB p.23):
			// the Terrans hold it from the setup
			const ArtifactType asteroid = ArtifactType.AsteroidMine;
			var booster = RuleGame.StartLostFleet(s =>
				{
					s.Artifacts = new[] { asteroid, Filler };
					s.RoundScoringTiles = Tiles;
					s.RoundBoosters = new[]
					{
						RoundBoosterType.GainOreGainKnowledge,
						RoundBoosterType.GainPowerTokensGainOre,
						RoundBoosterType.GainCreditsGainQic,
						RoundBoosterType.TerraformActionGainCredits,
						RoundBoosterType.PassPointsPerMineGainOre,
					};
				},
				Race.Terrans,
				Race.Xenos)
				.SkipSetup(
					new Dictionary<Race, string[]>
					{
						[Race.Terrans] = new[] { "1-7", "3-16" },
						[Race.Xenos] = new[] { "1-8", "2-10", "3-18" },
					},
					new Dictionary<Race, RoundBoosterType>
					{
						[Race.Terrans] = RoundBoosterType.PassPointsPerMineGainOre,
						[Race.Xenos] = RoundBoosterType.GainOreGainKnowledge,
					});
			OnTheTwilight(booster);
			booster.Play(Race.Terrans, Examine(asteroid));
			booster.Play(Race.Terrans, new PassTurnAction());
			PassUntilTurnOf(booster, Race.Terrans);
			var points = booster.Player(Race.Terrans).State.Points;
			booster.Play(Race.Terrans, Pass(FreeBooster(booster)));
			booster.Expect("Terrans' VP on passing", 2 + 1, booster.Player(Race.Terrans).State.Points - points);

			// (b) The advanced tile of 2 VP per mine (RB p.24), the extension's, taken in a later turn: after the upgrade on 3-16
			// the Terrans have 1 mine on the map, and the artifact
			var extension = Game(asteroid, Filler);
			extension.Play(Race.Terrans, Examine(asteroid));
			extension.Play(Race.Terrans, new PassTurnAction());
			PassUntilTurnOf(extension, Race.Terrans);
			TechSteps.ReadyForATileAfterAnUpgrade(extension, Race.Terrans, "3-16", 25);
			extension.Play(Race.Terrans, TechSteps.Advanced(ExtensionTile));
			extension.Expect("Terrans' VP", 25 + 2 * (1 + 1), extension.Player(Race.Terrans).State.Points);

			// (c) The final scoring (RB p.26): the structures on the map, and the planet types
			var final = Game(asteroid, Filler, finalScoring: new[] { FinalScoringTileType.BuildingsOnTheMap, FinalScoringTileType.KnownPlanetTypes });
			final.Play(Race.Terrans, Examine(asteroid));
			final.SkipToGameEnd();
			var terrans = final.Player(Race.Terrans).Id;
			var scoring = final.Game.BoardState.ScoringBoard;
			final.Expect("the first final scoring tile", FinalScoringTileType.BuildingsOnTheMap, scoring.FinalScoring1.Id);
			final.Expect("Terrans' structures on the map", 3, scoring.FinalScoring1.Players.Single(p => p.PlayerId == terrans).Count);
			final.Expect("Terrans' planet types", 2, scoring.FinalScoring2.Players.Single(p => p.PlayerId == terrans).Count);
			// The count of the final scoring itself (RB p.26), besides the one the board shows during the game
			var (mostStructures, mostPlanetTypes) = PointUtils.ProcessFinalScorings(final.Game);
			final.Expect("Terrans' structures on the map in the final scoring", 3, mostStructures.Single(p => p.PlayerId == terrans).Count);
			final.Expect("Terrans' planet types in the final scoring", 2, mostPlanetTypes.Single(p => p.PlayerId == terrans).Count);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void APlayerWithoutArtifactsCountsNoArtifactMine()
		{
			var g = Game(ArtifactType.Immediate3Credits3Ores, Filler);
			g.Expect("Xenos' artifacts", null, g.Player(Race.Xenos).State.Artifacts);
			g.Expect("mines of the Xenos' artifacts", 0, ArtifactRules.Mines(g.Player(Race.Xenos).State));
			g.Play(Race.Terrans, Examine(ArtifactType.Immediate3Credits3Ores));
			g.Expect("mines of the Terrans' artifacts", 0, ArtifactRules.Mines(g.Player(Race.Terrans).State));

			var others = Enum.GetValues<ArtifactType>().Where(a => a != ArtifactType.AsteroidMine && a != ArtifactType.ProtoplanetMine).ToList();
			g.Expect("the other artifacts", 11, others.Count);
			foreach (var artifact in others)
			{
				g.Expect($"the planet of {artifact}", null, ArtifactRules.PlanetOf(artifact));
			}
		}

		private static RuleGame Game(ArtifactType a, ArtifactType b, RoundScoringTileType[]? tiles = null, FinalScoringTileType[]? finalScoring = null)
		{
			var g = RuleGame.StartLostFleet(s =>
				{
					s.Artifacts = new[] { a, b };
					s.RoundScoringTiles = tiles ?? Tiles;
					if (finalScoring != null)
					{
						s.FinalScoringTiles = finalScoring;
					}
				},
				Race.Terrans,
				Race.Xenos)
				.SkipSetupWithDefaults();
			return OnTheTwilight(g);
		}

		/// <summary>
		/// Game(artifact, the filler) with the round boosters of slice 4e's EconomyTileTests, among them the Terrans' booster of
		/// IncomeOfNextRound (the terraforming action: credits only, no VP on passing), so that two such games pass alike.
		/// </summary>
		private static RuleGame IncomeGame(ArtifactType artifact)
		{
			var g = RuleGame.StartLostFleet(s =>
				{
					s.Artifacts = new[] { artifact, Filler };
					s.RoundScoringTiles = Tiles;
					s.RoundBoosters = GameCatalog.InPlay<RoundBoosterType>(Expansion.None).Take(5).ToArray();
				},
				Race.Terrans,
				Race.Xenos)
				.SkipSetupWithDefaults();
			return OnTheTwilight(g);
		}

		/// <summary>The Geodens first, against the Terrans, with their planetary institute, a shuttle on the Twilight and power 4, 4, 0.</summary>
		private static RuleGame GeodensWithTheirInstitute()
		{
			var g = RuleGame.StartLostFleet(s =>
				{
					s.Artifacts = new[] { ArtifactType.AsteroidMine, Filler };
					s.RoundScoringTiles = Tiles;
				},
				Race.Geodens,
				Race.Terrans)
				.SkipSetupWithDefaults();
			var geodens = g.Player(Race.Geodens).Id;
			var mine = g.Game.BoardState.Map.Hexes.First(h => h.Buildings.Any(b => b.PlayerId == geodens && b.Type == BuildingType.Mine)).Id;
			g.PlaceBuilding(Race.Geodens, mine, BuildingType.PlanetaryInstitute).Edit(Race.Geodens, state => SetPower(state, 4, 4, 0));
			return WithShuttle(g, Race.Geodens);
		}

		/// <summary>The Terrans get power 4, 4, 0 and a shuttle on the Twilight. No rule runs.</summary>
		private static RuleGame OnTheTwilight(RuleGame g) => WithShuttle(g.Edit(Race.Terrans, state => SetPower(state, 4, 4, 0)), Race.Terrans);

		/// <summary>Puts the race's shuttle on the Twilight's lowest free space. No rule runs.</summary>
		private static RuleGame WithShuttle(RuleGame g, Race race)
		{
			var playerId = g.Player(race).Id;
			return g.EditGame(game =>
			{
				var twilight = LostFleetRules.Ship(game, Spaceship.Twilight);
				twilight.Shuttles.Add(new ShuttleOnShip { PlayerId = playerId, Space = LostFleetRules.LowestFreeSpace(twilight) });
			});
		}

		/// <summary>The Terrans examine the artifact and gain exactly these VP.</summary>
		private static void ExpectPoints(RuleGame g, ArtifactType artifact, int vp)
		{
			var before = g.Player(Race.Terrans).State.Points;
			g.Play(Race.Terrans, Examine(artifact));
			g.Expect("Terrans' VP gained", vp, g.Player(Race.Terrans).State.Points - before);
		}

		private static int StructuresOnTheMap(GaiaProjectGame game) => game.BoardState.Map.Hexes.Sum(h => h.Buildings.Count);

		private static string Gaiaformers(PlayerState state) =>
			string.Join(";", state.Gaiaformers.Select(gf => $"{gf.Id}:{gf.Unlocked}/{gf.Available}/{gf.Retired}/{gf.OnHexId}"));

		private static ExamineArtifactAction Examine(ArtifactType artifact) => new() { Artifact = artifact };
	}
}
