using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.DataAccess;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.ActionHandlers.Rounds;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Board;
using GaiaProject.Engine.Model.Players;
using Rules.Test.Scenario;
using Xunit;
using static Rules.Test.Scenario.RuleSteps;

namespace Rules.Test.LostFleet
{
	/// <summary>
	/// Examining an artifact of the Twilight (LF p.9). Game(a, b) is a 2-player Lost Fleet game on the board of
	/// Boards.LostFleet in round 1, the Terrans playing first against the Xenos, with the artifacts a and b on the Twilight
	/// (I1-0) in that order and round tiles of which round 1 scores no mine and no research step; the Terrans' starting
	/// mines stand on 1-7 and 3-16, they have an Exploration Shuttle on the Twilight (put there by editing the stored game)
	/// and power 4, 4, 0. The filler artifact of a test that needs only one is Immediate3PointsPerScienceLevel, which gives
	/// nothing to the Terrans at Science level 0.
	/// </summary>
	public class ExamineArtifactTests
	{
		private const ArtifactType Filler = ArtifactType.Immediate3PointsPerScienceLevel;
		private const ArtifactType Other = ArtifactType.Immediate3PointsPerAreaAtLevel3;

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
		[Trait("Rule", "LF-SHIP-57")]
		public void AShuttleOnTheTwilightLetsThePlayerExamine()
		{
			// LF p.9: "If you explored the Twilight, you can examine the artifacts you found there"
			var g = Game(Filler, Other);
			g.Play(Race.Terrans, Examine(Filler));
			g.Expect("Terrans' artifacts", "Immediate3PointsPerScienceLevel", Artifacts(g, Race.Terrans));

			// A shuttle on another ship is not enough
			var elsewhere = WithShuttle(Start(Filler, Other).Edit(Race.Terrans, state => SetPower(state, 4, 4, 0)), Race.Terrans, Spaceship.Eclipse);
			var refusal = elsewhere.Refuses(Race.Terrans, Examine(Filler), "Exploration Shuttle on the Twilight");
			elsewhere.Expect("refused without an exception", true, refusal.Clean);
			ExpectPower(elsewhere, Race.Terrans, 4, 4, 0);
			elsewhere.Expect("the Twilight's artifacts", "Immediate3PointsPerScienceLevel,Immediate3PointsPerAreaAtLevel3", Places(elsewhere));
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-57")]
		public void ExaminingIsTheActionOfTheTurn()
		{
			// LF p.9: "12) Action: Examine an Artifact" is one of the actions of a turn. 12 tokens, so that a second examination
			// and a power action of 4 could be paid
			var g = Game(Filler, Other).Edit(Race.Terrans, state => SetPower(state, 4, 4, 4));
			g.Play(Race.Terrans, Examine(Filler));
			g.Expect("Terrans decision", PendingDecisionType.PerformConversionOrPassTurn, Decision(g));
			ExpectPower(g, Race.Terrans, 0, 2, 4);
			var second = g.Refuses(Race.Terrans, Examine(Other), "already taken this turn's action");
			g.Expect("refused without an exception", true, second.Clean);
			var power = g.Refuses(Race.Terrans, new PowerAction { ActionId = PowerActionType.Gain7Credits }, "already taken this turn's action");
			g.Expect("refused without an exception", true, power.Clean);
			g.Play(Race.Terrans, new PassTurnAction());
			g.Expect("active player after the turn", Race.Xenos, g.ActiveRace);

			// The Twilight's knowledge action owes a mine, a Gaia project or an exploration: no examination in between
			var owed = Game(Filler, Other).Edit(Race.Terrans, state => state.Resources.Knowledge = 1);
			owed.Play(Race.Terrans, new ShipActionAction { Ship = Spaceship.Twilight, Space = 3 });
			var moves = Moves(owed, Race.Terrans);
			owed.Expect("moves the Terrans are left with", "ColonizePlanet,StartGaiaProject,ExploreSpaceship", moves);
			var refusal = owed.Refuses(Race.Terrans, Examine(Filler), "Your action is not over");
			owed.Expect("refused without an exception", true, refusal.Clean);
			owed.Expect("moves the Terrans are left with after the refusal", moves, Moves(owed, Race.Terrans));
		}

		[Theory]
		[Trait("Rule", "LF-SHIP-58")]
		[InlineData(4, 4, 0, 0, 2, 0)]
		[InlineData(2, 2, 2, 0, 0, 0)]
		[InlineData(0, 3, 5, 0, 0, 2)]
		[InlineData(7, 0, 0, 1, 0, 0)]
		public void SixPowerTokensAreDiscarded(int i, int ii, int iii, int leftI, int leftII, int leftIII)
		{
			// LF p.9: "Discard 6 power from any combination of Areas I, II, and III. Return these tokens to the supply"; the
			// author's call 1: area I first, then II, then III
			var g = Game(Filler, Other).Edit(Race.Terrans, state => SetPower(state, i, ii, iii, 2));
			var before = g.Player(Race.Terrans).State.Clone();
			g.Play(Race.Terrans, Examine(Filler));
			var after = g.Player(Race.Terrans).State;
			ExpectPower(g, Race.Terrans, leftI, leftII, leftIII);
			g.Expect("Terrans' tokens in the Gaia area", 2, after.Resources.Power.GaiaArea);
			g.Expect("Terrans' ore", before.Resources.Ores, after.Resources.Ores);
			g.Expect("Terrans' credits", before.Resources.Credits, after.Resources.Credits);
			g.Expect("Terrans' knowledge", before.Resources.Knowledge, after.Resources.Knowledge);
			g.Expect("Terrans' Q.I.C.", before.Resources.Qic, after.Resources.Qic);
			g.Expect("Terrans' VP", before.Points, after.Points);
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-58")]
		public void FewerThanSixTokensInTheThreeAreasAreNotEnough()
		{
			// LF p.9: 6 power from "Areas I, II, and III"
			var five = Game(Filler, Other).Edit(Race.Terrans, state => SetPower(state, 1, 1, 3));
			var refusal = five.Refuses(Race.Terrans, Examine(Filler), "6 power tokens");
			five.Expect("refused without an exception", true, refusal.Clean);
			ExpectPower(five, Race.Terrans, 1, 1, 3);
			five.Expect("the Twilight's artifacts", "Immediate3PointsPerScienceLevel,Immediate3PointsPerAreaAtLevel3", Places(five));

			// The author's call 2: tokens in the Gaia area cannot be discarded
			var gaia = Game(Filler, Other).Edit(Race.Terrans, state => SetPower(state, 0, 0, 5, 3));
			var gaiaRefusal = gaia.Refuses(Race.Terrans, Examine(Filler), "6 power tokens");
			gaia.Expect("refused without an exception", true, gaiaRefusal.Clean);
			ExpectPower(gaia, Race.Terrans, 0, 0, 5);
			gaia.Expect("Terrans' tokens in the Gaia area", 3, gaia.Player(Race.Terrans).State.Resources.Power.GaiaArea);
			gaia.Expect("the Twilight's artifacts", "Immediate3PointsPerScienceLevel,Immediate3PointsPerAreaAtLevel3", Places(gaia));
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-58")]
		public void TheCostIsTokensNotPower()
		{
			// The author's call 2: the Nevlas' tokens in area III count 1 each, also with their planetary institute
			var g = NevlasWithTheirInstitute().Edit(Race.Nevlas, state => SetPower(state, 0, 0, 3));
			g.Expect("Nevlas' institute", true, g.Player(Race.Nevlas).State.Buildings.PlanetaryInstitute);
			var refusal = g.Refuses(Race.Nevlas, Examine(Filler), "6 power tokens");
			g.Expect("refused without an exception", true, refusal.Clean);

			var six = NevlasWithTheirInstitute().Edit(Race.Nevlas, state => SetPower(state, 0, 0, 6));
			six.Play(Race.Nevlas, Examine(Filler));
			ExpectPower(six, Race.Nevlas, 0, 0, 0);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void TheTaklonsBrainstoneGoesLast()
		{
			// The author's call 1: the brainstone counts as a token and is discarded last, leaving the game
			var g = TaklonsOnTheTwilight(3, 2);
			g.Play(Race.Taklons, Examine(Filler));
			ExpectPower(g, Race.Taklons, 0, 0, 0);
			g.Expect("Taklons' brainstone", PowerPools.BrainstoneLocation.Removed, g.Player(Race.Taklons).State.Resources.Power.Brainstone);

			var six = TaklonsOnTheTwilight(4, 2);
			six.Play(Race.Taklons, Examine(Filler));
			ExpectPower(six, Race.Taklons, 0, 0, 0);
			six.Expect("Taklons' brainstone", PowerPools.BrainstoneLocation.Bowl1, six.Player(Race.Taklons).State.Resources.Power.Brainstone);
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-59")]
		public void AnArtifactTakenIsGoneAndTheOtherKeepsItsPlace()
		{
			// LF p.9: "gain 1 artifact from the spaceship"; the author's call 8: its place stays empty
			var g = WithShuttle(Game(Filler, Other).Edit(Race.Xenos, state => SetPower(state, 6, 0, 0)), Race.Xenos, Spaceship.Twilight);
			g.Play(Race.Terrans, Examine(Other));
			g.Expect("the Twilight's artifacts", "Immediate3PointsPerScienceLevel,null", Places(g));
			g.Expect("Terrans' artifacts", "Immediate3PointsPerAreaAtLevel3", Artifacts(g, Race.Terrans));
			g.Expect("Xenos' artifacts", null, g.Player(Race.Xenos).State.Artifacts);
			g.Play(Race.Terrans, new PassTurnAction());

			var refusal = g.Refuses(Race.Xenos, Examine(Other), "not on the Twilight");
			g.Expect("refused without an exception", true, refusal.Clean);
			g.Play(Race.Xenos, Examine(Filler));
			g.Expect("the Twilight's artifacts", "null,null", Places(g));
			g.Expect("Xenos' artifacts", "Immediate3PointsPerScienceLevel", Artifacts(g, Race.Xenos));
			g.Expect("artifacts offered to the Terrans", "", Offered(g, Race.Terrans));
			g.Expect("artifacts offered to the Xenos", "", Offered(g, Race.Xenos));
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-59")]
		public void APlayerMayTakeSeveralEachWithItsOwnAction()
		{
			// The spec's standing call: a player may take several artifacts, in separate actions
			var g = Game(Filler, Other).Edit(Race.Terrans, state => SetPower(state, 6, 6, 0));
			g.Play(Race.Terrans, Examine(Other));
			g.Play(Race.Terrans, new PassTurnAction());
			PassUntilTurnOf(g, Race.Terrans);
			g.Play(Race.Terrans, Examine(Filler));
			g.Expect("Terrans' artifacts, in the order taken", "Immediate3PointsPerAreaAtLevel3,Immediate3PointsPerScienceLevel", Artifacts(g, Race.Terrans));
			g.Expect("the Twilight's artifacts", "null,null", Places(g));
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void AMoveIsDescribedAlsoWithANumberThatNamesNoArtifact()
		{
			Assert.Equal("examines the artifact 3 Credits 3 Ores", Examine(ArtifactType.Immediate3Credits3Ores).ToString());
			Assert.Equal("examines the artifact 99", Examine((ArtifactType)99).ToString());
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void AnArtifactThatLiesNowhereIsRefused()
		{
			var g = Game(Filler, Other);
			g.Expect("refused without an exception", true, g.Refuses(Race.Terrans, Examine((ArtifactType)99), "not on the Twilight").Clean);
			g.Expect("refused without an exception", true, g.Refuses(Race.Terrans, Examine(ArtifactType.Immediate5Credits2Ores), "not on the Twilight").Clean);

			// A Lost Fleet game stored before the artifacts: its Twilight has none
			var stored = Game(Filler, Other).EditGame(game => LostFleetRules.Ship(game, Spaceship.Twilight).Artifacts = null);
			stored.Expect("refused without an exception", true, stored.Refuses(Race.Terrans, Examine(Filler), "not on the Twilight").Clean);

			var baseGame = RuleGame.Start(Race.Terrans, Race.Xenos).SkipSetupWithDefaults();
			baseGame.Expect("refused without an exception", true, baseGame.Refuses(Race.Terrans, Examine(Filler), "not part of this game").Clean);

			// LF p.11: the solo game has no Twilight
			var solo = RuleGame.StartLostFleetSolo(Race.Terrans, Race.Itars).SkipSetupWithDefaults();
			solo.Expect("refused without an exception", true, solo.Refuses(Race.Terrans, Examine(Filler), "not part of this game").Clean);

			var setup = RuleGame.StartLostFleet(s => s.Artifacts = new[] { Filler, Other }, Race.Terrans, Race.Xenos);
			setup.Expect("refused without an exception", true, setup.Refuses(setup.ActiveRace, Examine(Filler), "during the rounds").Clean);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void WhatIsOfferedIsWhatIsAccepted()
		{
			var fed = ArtifactType.RescoreFederationToken;
			var credits = ArtifactType.Immediate3Credits3Ores;
			// The author's call 3: no federation token, no federation artifact
			Offers(() => Game(credits, fed), "Immediate3Credits3Ores");
			Offers(() => Game(credits, fed).Edit(Race.Terrans, WithAToken), "Immediate3Credits3Ores,RescoreFederationToken");
			Offers(() => Game(credits, fed).Edit(Race.Terrans, state => SetPower(state, 1, 1, 3)), "");

			var g = Game(credits, fed);
			g.Expect("artifacts offered to the Xenos, without a shuttle", "", Offered(g, Race.Xenos));
			var setup = RuleGame.StartLostFleet(s => s.Artifacts = new[] { credits, fed }, Race.Terrans, Race.Xenos);
			setup.Expect("artifacts offered during the setup", "", Offered(setup, Race.Terrans));
			var baseGame = RuleGame.Start(Race.Terrans, Race.Xenos).SkipSetupWithDefaults();
			baseGame.Expect("artifacts offered in a base game", "", Offered(baseGame, Race.Terrans));
			var solo = RuleGame.StartLostFleetSolo(Race.Terrans, Race.Itars).SkipSetupWithDefaults();
			solo.Expect("artifacts offered in the solo game", "", Offered(solo, Race.Terrans));
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void TakingAnArtifactIsRecordedAndABaseGameWritesNothingNew()
		{
			var g = Game(Filler, Other);
			g.Play(Race.Terrans, Examine(Other));
			var examination = g.Game.Actions.Last().Id;
			var log = g.Game.GameLogs.Single(l => l.ActionId == examination);
			var events = (log.Events ?? new List<MoveEvent>())
				.Concat((log.SubLogs ?? new List<GameLog>()).SelectMany(s => s.Events ?? new List<MoveEvent>()))
				.Where(e => e.Kind == MoveEventKind.ArtifactTaken)
				.Select(e => $"{e.PlayerId} {e.Artifact}")
				.ToList();
			g.Expect("the artifact events of the examination", $"{g.Player(Race.Terrans).Id} Immediate3PointsPerAreaAtLevel3", string.Join("; ", events));

			// A base game after a mine and the end of a turn
			var baseGame = RuleGame.Start(Race.Terrans, Race.Xenos).SkipSetupWithDefaults().PlaceBuilding(Race.Terrans, "4-12", BuildingType.Mine);
			baseGame.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = "4-15" });
			baseGame.Play(Race.Terrans, new PassTurnAction());
			Assert.DoesNotContain("Artifact", GameDocumentSerializer.ToJson(baseGame.Game));
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void ARollbackReplaysTheExamination()
		{
			// A rollback rebuilds the game from its stored start and replays the stored moves without validating them, and
			// nothing EditGame arranged is in that start: legal moves only. The Terrans reach the Twilight (I1-0, 2 spaces from
			// 1-7) with their starting Q.I.C.
			var g = RuleGame.StartLostFleet(s =>
				{
					s.Artifacts = new[] { ArtifactType.Immediate3Credits3Ores, Filler };
					s.RoundScoringTiles = Tiles;
				},
				Race.Terrans,
				Race.Xenos)
				.SkipSetupWithDefaults();
			var setupPower = PowerOf(g.Game, g.Player(Race.Terrans).Id);
			g.Play(Race.Terrans, new ExploreSpaceshipAction { Ship = Spaceship.Twilight });
			var exploration = g.Game.Actions.Last().Id;
			g.Play(Race.Terrans, new PassTurnAction());
			g.Play(Race.Xenos, Pass(FreeBooster(g)));
			g.Play(Race.Terrans, Examine(ArtifactType.Immediate3Credits3Ores));
			var examination = g.Game.Actions.Last().Id;
			g.Play(Race.Terrans, new PassTurnAction());
			// GameManager.GetGameAtAction also replays the PassTurn that follows the action asked for: the summary is taken after it
			var after = Summary(g.Game);

			g.Expect("the game rolled back to the examination", after, Summary(g.GameAtAction(examination)));
			var before = g.GameAtAction(exploration);
			var terrans = before.Players.Single(p => p.RaceId == Race.Terrans);
			g.Expect("the Twilight's artifacts at the exploration", "Immediate3Credits3Ores,Immediate3PointsPerScienceLevel", Places(before));
			g.Expect("Terrans' artifacts at the exploration", null, terrans.State.Artifacts);
			g.Expect("Terrans' power at the exploration", setupPower, PowerOf(before, terrans.Id));
		}

		/// <summary>Game(a, b) before the Terrans' shuttle and power are arranged.</summary>
		private static RuleGame Start(ArtifactType a, ArtifactType b)
		{
			return RuleGame.StartLostFleet(s =>
				{
					s.Artifacts = new[] { a, b };
					s.RoundScoringTiles = Tiles;
				},
				Race.Terrans,
				Race.Xenos)
				.SkipSetupWithDefaults();
		}

		private static RuleGame Game(ArtifactType a, ArtifactType b)
		{
			return WithShuttle(Start(a, b).Edit(Race.Terrans, state => SetPower(state, 4, 4, 0)), Race.Terrans, Spaceship.Twilight);
		}

		/// <summary>The Nevlas first, against the Terrans, with their planetary institute and a shuttle on the Twilight.</summary>
		private static RuleGame NevlasWithTheirInstitute()
		{
			var g = RuleGame.StartLostFleet(s =>
				{
					s.Artifacts = new[] { Filler, Other };
					s.RoundScoringTiles = Tiles;
				},
				Race.Nevlas,
				Race.Terrans)
				.SkipSetupWithDefaults();
			var nevlas = g.Player(Race.Nevlas).Id;
			var mine = g.Game.BoardState.Map.Hexes.First(h => h.Buildings.Any(b => b.PlayerId == nevlas && b.Type == BuildingType.Mine)).Id;
			g.PlaceBuilding(Race.Nevlas, mine, BuildingType.PlanetaryInstitute);
			return WithShuttle(g, Race.Nevlas, Spaceship.Twilight);
		}

		/// <summary>The Taklons first, against the Terrans, with a shuttle on the Twilight, power i, ii, 0 and the brainstone in area I.</summary>
		private static RuleGame TaklonsOnTheTwilight(int i, int ii)
		{
			var g = RuleGame.StartLostFleet(s =>
				{
					s.Artifacts = new[] { Filler, Other };
					s.RoundScoringTiles = Tiles;
				},
				Race.Taklons,
				Race.Terrans)
				.SkipSetupWithDefaults()
				.Edit(Race.Taklons, state =>
				{
					SetPower(state, i, ii, 0);
					state.Resources.Power.Brainstone = PowerPools.BrainstoneLocation.Bowl1;
				});
			return WithShuttle(g, Race.Taklons, Spaceship.Twilight);
		}

		/// <summary>
		/// The artifacts ExaminableArtifacts offers the Terrans in the game made, and each of them, posted on a fresh game made
		/// the same way, is accepted.
		/// </summary>
		private static void Offers(System.Func<RuleGame> make, string expected)
		{
			var g = make();
			var offered = ExamineArtifactActionHandler.ExaminableArtifacts(g.Game, g.Player(Race.Terrans));
			g.Expect("artifacts offered to the Terrans", expected, string.Join(",", offered));
			foreach (var artifact in offered)
			{
				make().Play(Race.Terrans, Examine(artifact));
			}
		}

		private static void WithAToken(PlayerState state) => state.FederationTokens.Add(FederationToken.FromBonus(FederationTokenType.Credits));

		/// <summary>Puts the race's shuttle on the ship's lowest free space. No rule runs.</summary>
		private static RuleGame WithShuttle(RuleGame g, Race race, Spaceship ship)
		{
			var playerId = g.Player(race).Id;
			return g.EditGame(game =>
			{
				var state = game.BoardState.LostFleet.Ships.Single(s => s.Id == ship);
				state.Shuttles.Add(new ShuttleOnShip { PlayerId = playerId, Space = LostFleetRules.LowestFreeSpace(state) });
			});
		}

		private static ExamineArtifactAction Examine(ArtifactType artifact) => new() { Artifact = artifact };

		private static PendingDecisionType? Decision(RuleGame g) => g.Game.ActivePlayer?.Actions.PendingDecision?.Type;

		private static string Moves(RuleGame g, Race race) => string.Join(",", g.Player(race).Actions.PossibleActions);

		/// <summary>The Twilight's artifact places in order, "null" for an empty one.</summary>
		private static string? Places(RuleGame g) => Places(g.Game);

		private static string? Places(GaiaProjectGame game)
		{
			var places = LostFleetRules.Ship(game, Spaceship.Twilight).Artifacts;
			return places == null ? null : string.Join(",", places.Select(a => a?.ToString() ?? "null"));
		}

		private static string? Artifacts(RuleGame g, Race race)
		{
			var artifacts = g.Player(race).State.Artifacts;
			return artifacts == null ? null : string.Join(",", artifacts);
		}

		private static string Offered(RuleGame g, Race race) => string.Join(",", ExamineArtifactActionHandler.ExaminableArtifacts(g.Game, g.Player(race)));

		private static string PowerOf(GaiaProjectGame game, string playerId)
		{
			var power = game.Players.Single(p => p.Id == playerId).State.Resources.Power;
			return $"{power.Bowl1}/{power.Bowl2}/{power.Bowl3}/{power.GaiaArea}";
		}

		/// <summary>The Terrans' resources, power areas, VP and artifacts, and the Twilight's shuttles and artifacts.</summary>
		private static string Summary(GaiaProjectGame game)
		{
			var terrans = game.Players.Single(p => p.RaceId == Race.Terrans);
			var r = terrans.State.Resources;
			var artifacts = terrans.State.Artifacts == null ? "none" : string.Join(",", terrans.State.Artifacts);
			var twilight = LostFleetRules.Ship(game, Spaceship.Twilight);
			var shuttles = string.Join(",", twilight.Shuttles.Select(s => $"{s.PlayerId}:{s.Space}"));
			return $"{terrans.State.Points} VP, {r.Credits}c {r.Ores}o {r.Knowledge}k {r.Qic}q, power {PowerOf(game, terrans.Id)}, artifacts {artifacts}; "
				+ $"Twilight shuttles {shuttles}, artifacts {Places(game)}";
		}
	}
}
