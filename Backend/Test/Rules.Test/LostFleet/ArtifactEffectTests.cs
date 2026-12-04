using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Board;
using GaiaProject.Engine.Model.Players;
using Rules.Test.Scenario;
using Xunit;
using static Rules.Test.Scenario.RuleSteps;

namespace Rules.Test.LostFleet
{
	/// <summary>
	/// What the artifacts give (LF p.9, p.15; LF art Boards/Artifacts). Game(a, b) is a 2-player Lost Fleet game on the board
	/// of Boards.LostFleet in round 1, the Terrans playing first against the Xenos, with the artifacts a and b on the Twilight
	/// (I1-0) in that order and round tiles of which round 1 scores no mine and no research step; the Terrans' starting mines
	/// stand on 1-7 and 3-16, they have an Exploration Shuttle on the Twilight (put there by editing the stored game) and power
	/// 4, 4, 0, so that the 6 tokens leave 0, 2, 0. Each test checks the Terrans' resources and VP before and after: exactly
	/// the artifact's gain besides the 6 tokens. The filler artifact, Immediate3PointsPerScienceLevel, gives nothing at
	/// Science level 0.
	/// </summary>
	public class ArtifactEffectTests
	{
		private const ArtifactType Filler = ArtifactType.Immediate3PointsPerScienceLevel;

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
		[Trait("Rule", "LF-SHIP-60")]
		public void ThreeCreditsAndThreeOre()
		{
			// LF art Boards/Artifacts/3c3o.webp
			ExpectGain(Game(ArtifactType.Immediate3Credits3Ores), ArtifactType.Immediate3Credits3Ores, credits: 3, ore: 3);
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-61")]
		public void ThreeKnowledgeAndAQic()
		{
			// LF art Boards/Artifacts/3k1q.webp
			ExpectGain(Game(ArtifactType.Immediate3Knowledge1Qic), ArtifactType.Immediate3Knowledge1Qic, knowledge: 3, qic: 1);
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-62")]
		public void FiveCreditsAndTwoOre()
		{
			// LF art Boards/Artifacts/5c2o.webp
			ExpectGain(Game(ArtifactType.Immediate5Credits2Ores), ArtifactType.Immediate5Credits2Ores, credits: 5, ore: 2);
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-63")]
		public void ThreePointsForEachDeepSpaceSectorColonized()
		{
			// LF art Boards/Artifacts/deep.webp: 3 VP for each deep space sector tile with a planet of the player's (the author's
			// call 5). The board first, so that a change of it fails here
			const ArtifactType deep = ArtifactType.Immediate3PointsPerDeepSpaceSector;
			var g = Game(deep);
			ExpectHex(g, "11a-0", TileKind.DeepSpace, PlanetType.Protoplanet);
			ExpectHex(g, "11a-1", TileKind.DeepSpace, PlanetType.Asteroids);
			ExpectHex(g, "12b-1", TileKind.DeepSpace, PlanetType.Asteroids);
			ExpectHex(g, "13a-2", TileKind.DeepSpace, PlanetType.Transdim);
			ExpectHex(g, "I2-0", TileKind.Interspace, PlanetType.Asteroids);

			// Two tiles, not three planets
			g.PlaceBuilding(Race.Terrans, "11a-0", BuildingType.Mine)
				.PlaceBuilding(Race.Terrans, "11a-1", BuildingType.Mine)
				.PlaceBuilding(Race.Terrans, "12b-1", BuildingType.Mine);
			g.Expect("deep space sectors colonized by the Terrans", 2, LostFleetRules.DeepSpaceSectorsColonizedBy(g.Game, g.Player(Race.Terrans).Id));
			ExpectGain(g, deep, vp: 6);

			// An interspace tile is no deep space sector, a Gaiaformer colonizes nothing, and another player's mine is not the player's
			var none = Game(deep).PlaceBuilding(Race.Terrans, "I2-0", BuildingType.Mine).PlaceBuilding(Race.Xenos, "11a-0", BuildingType.Mine).EditGame(game =>
			{
				var terrans = game.Players.Single(p => p.RaceId == Race.Terrans);
				var hex = game.BoardState.Map.Hexes.Single(h => h.Id == "13a-2");
				hex.Buildings.Add(Building.Factory.Create(BuildingType.Gaiaformer, terrans, hex.Id, hex.PlanetType));
				var gaiaformer = terrans.State.Gaiaformers.First(gf => gf.Unlocked && gf.Available);
				gaiaformer.Available = false;
				gaiaformer.OnHexId = hex.Id;
			});
			none.Expect("deep space sectors colonized by the Terrans", 0, LostFleetRules.DeepSpaceSectorsColonizedBy(none.Game, none.Player(Race.Terrans).Id));
			ExpectGain(none, deep);
			none.Expect("Terrans' artifacts", "Immediate3PointsPerDeepSpaceSector", Artifacts(none));

			var baseGame = RuleGame.Start(Race.Terrans, Race.Xenos).SkipSetupWithDefaults();
			baseGame.Expect("deep space sectors in a base game", 0, LostFleetRules.DeepSpaceSectorsColonizedBy(baseGame.Game, baseGame.Player(Race.Terrans).Id));
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-64")]
		public void AFederationTokenIsScoredAgain()
		{
			// LF art Boards/Artifacts/fed.webp, as the Twilight's Q.I.C. action (LF p.13): the token of 7 VP and 6 credits (RB p.2)
			const ArtifactType fed = ArtifactType.RescoreFederationToken;
			var g = Game(fed).Edit(Race.Terrans, state => state.FederationTokens.Add(FederationToken.FromBonus(FederationTokenType.Credits)));
			ExpectGain(g, fed, vp: 7, credits: 6);
			g.Expect("Terrans' token still green side up", false, g.Player(Race.Terrans).State.FederationTokens.Single().UsedForTechOrAdvancedTile);
			g.Expect("Terrans decision", PendingDecisionType.PerformConversionOrPassTurn, Decision(g));

			// With tokens of two types the player chooses: the one of 7 VP and 2 ore
			var two = Game(fed).Edit(Race.Terrans, state =>
			{
				state.FederationTokens.Add(FederationToken.FromBonus(FederationTokenType.Credits));
				state.FederationTokens.Add(FederationToken.FromBonus(FederationTokenType.Ores));
			});
			var before = two.Player(Race.Terrans).State.Clone();
			two.Play(Race.Terrans, Examine(fed));
			two.Expect("Terrans decision", PendingDecisionType.SelectFederationTokenToScore, Decision(two));
			two.Play(Race.Terrans, new RescoreFederationTokenAction { Token = FederationTokenType.Ores });
			ExpectChange(two, before, vp: 7, ore: 2);

			// The author's call 3: without a token the artifact cannot be taken, and nothing is paid
			var none = Game(fed);
			var refusal = none.Refuses(Race.Terrans, Examine(fed), "no federation token");
			none.Expect("refused without an exception", true, refusal.Clean);
			ExpectPower(none, Race.Terrans, 4, 4, 0);
			none.Expect("the Twilight's artifacts", "RescoreFederationToken,Immediate3PointsPerScienceLevel", string.Join(",", ArtifactRules.OnTheTwilight(none.Game)));
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void TheFederationArtifactRepeatsAShipTokensMineOrTile()
		{
			// LF p.13: with all the token's immediate effects, as the Twilight's Q.I.C. action (slice 4d's tokens)
			const ArtifactType fed = ArtifactType.RescoreFederationToken;
			var steps = Game(fed).Edit(Race.Terrans, state => state.FederationTokens.Add(FederationToken.FromBonus(FederationTokenType.ShipMineWith3Steps)));
			steps.Play(Race.Terrans, Examine(fed));
			steps.Expect("moves the Terrans are left with", "ColonizePlanet,PassTurn", string.Join(",", steps.Player(Race.Terrans).Actions.PossibleActions));
			steps.Expect("Terrans' owed mine", GrantedMine.ThreeFreeSteps, steps.Player(Race.Terrans).State.OwedMine);
			steps.Expect("Terrans' temporary steps", 3, steps.Player(Race.Terrans).State.TempTerraformationSteps);

			var tile = Game(fed).Edit(Race.Terrans, state => state.FederationTokens.Add(FederationToken.FromBonus(FederationTokenType.ShipTechnologyTile)));
			tile.Play(Race.Terrans, Examine(fed));
			tile.Expect("Terrans decision", PendingDecisionType.ChooseTechnologyTile, Decision(tile));
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-65")]
		public void ThreePointsForEachLevelOfTheGaiaProjectArea()
		{
			// LF p.15: 3 VP for each level of "the corresponding Research Area"; the Terrans start at level 1
			const ArtifactType gaia = ArtifactType.Immediate3PointsPerGaiaformationLevel;
			ExpectGain(Game(gaia).Edit(Race.Terrans, state => Level(state, ResearchTrackType.Gaiaformation, 3)), gaia, vp: 9);
			ExpectGain(Game(gaia).Edit(Race.Terrans, state => Level(state, ResearchTrackType.Gaiaformation, 0)), gaia);
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-66")]
		public void ThreePointsForEachLevelOfScience()
		{
			// LF p.15: "if you have reached Science Level 5, you gain 15 victory points"
			const ArtifactType science = ArtifactType.Immediate3PointsPerScienceLevel;
			var g = RuleGameFor(science, ArtifactType.Immediate3Credits3Ores).Edit(Race.Terrans, state => Level(state, ResearchTrackType.Science, 5));
			ExpectGain(g, science, vp: 15);
			var two = RuleGameFor(science, ArtifactType.Immediate3Credits3Ores).Edit(Race.Terrans, state =>
			{
				state.ResearchAdvancements.ForEach(a => a.Steps = 5);
				Level(state, ResearchTrackType.Science, 2);
			});
			ExpectGain(two, science, vp: 6);
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-67")]
		public void ThreePointsAndOneForEachPlanetType()
		{
			// LF art Boards/Artifacts/planet.webp: 3 VP and 1 VP for each planet type colonized; the default setup gives the Terrans Terra
			const ArtifactType planet = ArtifactType.Immediate3PointsPlus1PerPlanetType;
			var g = Game(planet);
			g.Expect("Terrans' planet types", "Terra", string.Join(",", g.Player(Race.Terrans).State.KnownPlanetTypes));
			ExpectGain(g, planet, vp: 4);
			var four = Game(planet).Edit(Race.Terrans, state => state.KnownPlanetTypes = new() { PlanetType.Terra, PlanetType.Ice, PlanetType.Gaia, PlanetType.Asteroids });
			ExpectGain(four, planet, vp: 7);
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-68")]
		public void ThreePointsForEachAreaAtLevelThreeOrMore()
		{
			// LF p.15: "3 victory points for each Research Area in which you have reached at least Level 3"
			const ArtifactType track = ArtifactType.Immediate3PointsPerAreaAtLevel3;
			var g = Game(track).Edit(Race.Terrans, state =>
			{
				state.ResearchAdvancements.ForEach(a => a.Steps = 0);
				Level(state, ResearchTrackType.Terraformation, 3);
				Level(state, ResearchTrackType.Navigation, 4);
				Level(state, ResearchTrackType.Science, 5);
				Level(state, ResearchTrackType.Economy, 2);
			});
			ExpectGain(g, track, vp: 9);
			var two = Game(track).Edit(Race.Terrans, state => state.ResearchAdvancements.ForEach(a => a.Steps = 2));
			ExpectGain(two, track);
		}

		/// <summary>Game(artifact, the filler).</summary>
		private static RuleGame Game(ArtifactType artifact) => RuleGameFor(artifact, Filler);

		private static RuleGame RuleGameFor(ArtifactType a, ArtifactType b)
		{
			var g = RuleGame.StartLostFleet(s =>
				{
					s.Artifacts = new[] { a, b };
					s.RoundScoringTiles = Tiles;
				},
				Race.Terrans,
				Race.Xenos)
				.SkipSetupWithDefaults()
				.Edit(Race.Terrans, state => SetPower(state, 4, 4, 0));
			var playerId = g.Player(Race.Terrans).Id;
			return g.EditGame(game =>
			{
				var twilight = game.BoardState.LostFleet.Ships.Single(s => s.Id == Spaceship.Twilight);
				twilight.Shuttles.Add(new ShuttleOnShip { PlayerId = playerId, Space = LostFleetRules.LowestFreeSpace(twilight) });
			});
		}

		/// <summary>The Terrans examine the artifact, and gain exactly this besides discarding the 6 tokens (4, 4, 0 to 0, 2, 0).</summary>
		private static void ExpectGain(RuleGame g, ArtifactType artifact, int vp = 0, int credits = 0, int ore = 0, int knowledge = 0, int qic = 0)
		{
			var before = g.Player(Race.Terrans).State.Clone();
			g.Play(Race.Terrans, Examine(artifact));
			ExpectChange(g, before, vp, credits, ore, knowledge, qic);
			ExpectPower(g, Race.Terrans, 0, 2, 0);
			g.Expect("the artifact is the Terrans'", true, g.Player(Race.Terrans).State.Artifacts?.Contains(artifact) == true);
		}

		private static void ExpectChange(RuleGame g, PlayerState before, int vp = 0, int credits = 0, int ore = 0, int knowledge = 0, int qic = 0)
		{
			var after = g.Player(Race.Terrans).State;
			g.Expect("Terrans' VP gained", vp, after.Points - before.Points);
			g.Expect("Terrans' credits gained", credits, after.Resources.Credits - before.Resources.Credits);
			g.Expect("Terrans' ore gained", ore, after.Resources.Ores - before.Resources.Ores);
			g.Expect("Terrans' knowledge gained", knowledge, after.Resources.Knowledge - before.Resources.Knowledge);
			g.Expect("Terrans' Q.I.C. gained", qic, after.Resources.Qic - before.Resources.Qic);
		}

		private static void ExpectHex(RuleGame g, string hexId, TileKind kind, PlanetType planet)
		{
			var hex = g.Hex(hexId);
			g.Expect($"the tile of {hexId}", kind, hex.TileKind);
			g.Expect($"the planet of {hexId}", (PlanetType?)planet, hex.PlanetType);
		}

		private static void Level(PlayerState state, ResearchTrackType track, int steps)
		{
			state.ResearchAdvancements.Single(a => a.Track == track).Steps = steps;
		}

		private static ExamineArtifactAction Examine(ArtifactType artifact) => new() { Artifact = artifact };

		private static PendingDecisionType? Decision(RuleGame g) => g.Game.ActivePlayer?.Actions.PendingDecision?.Type;

		private static string? Artifacts(RuleGame g)
		{
			var artifacts = g.Player(Race.Terrans).State.Artifacts;
			return artifacts == null ? null : string.Join(",", artifacts);
		}
	}
}
