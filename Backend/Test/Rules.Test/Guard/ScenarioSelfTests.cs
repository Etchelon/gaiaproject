using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using GaiaProject.Engine.Commands;
using GaiaProject.Engine.DataAccess;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using Rules.Test.Scenario;
using Xunit;

namespace Rules.Test.Guard
{
	/// <summary>
	/// Tests of the scenario helper itself: a rule test is only as good as the helper that sets it up and reads its
	/// result. Hex ids are of the 2-player introductory map, where the Terrans' default mines stand on 1-7 and 3-16.
	/// </summary>
	[Trait("Kind", "Helper")]
	public class ScenarioSelfTests
	{
		// A Swamp planet next to the Terra planet 4-15: a Terrans mine there puts 4-15 in range 1
		private const string SwampNextToTerra = "4-12";
		private const string Terra = "4-15";
		// A Terra planet at least 7 spaces from both default Terrans mines
		private const string FarTerra = "6outlined-7";

		[Fact]
		public void StartPutsTheGameInInitialPlacement()
		{
			var g = RuleGame.Start(Race.Terrans, Race.Taklons);
			Assert.Equal(GamePhase.Setup, g.Game.CurrentPhaseId);
			Assert.Equal(SetupSubPhase.InitialPlacement, g.Game.Setup.SubPhase);
		}

		[Fact]
		public void SkipSetupReachesRoundOneActions()
		{
			var g = RuleGame.Start(Race.Terrans, Race.Taklons).SkipSetupWithDefaults();
			Assert.Equal(GamePhase.Rounds, g.Game.CurrentPhaseId);
			Assert.Equal(1, g.Game.Rounds.CurrentRound);
			Assert.Equal(RoundSubPhase.Actions, g.Game.Rounds.SubPhase);
		}

		[Fact]
		public void RefusesFailsWhenTheEngineAcceptsTheMove()
		{
			var g = RuleGame.Start(Race.Terrans, Race.Taklons)
				.SkipSetupWithDefaults()
				.PlaceBuilding(Race.Terrans, SwampNextToTerra, BuildingType.Mine);

			var failure = Assert.Throws<RuleCheckException>(() => g.Refuses(Race.Terrans, new ColonizePlanetAction { TargetHexId = Terra }));
			Assert.Contains("the engine accepted the move", failure.Message);
		}

		[Fact]
		public void RefusesNamesTheActivePlayerWhenAskedForTheWrongOne()
		{
			var g = RuleGame.Start(Race.Terrans, Race.Taklons).SkipSetupWithDefaults();

			var failure = Assert.Throws<RuleCheckException>(() => g.Refuses(Race.Taklons, new ColonizePlanetAction { TargetHexId = FarTerra }));
			Assert.Contains("Taklons is not the active player (Terrans is)", failure.Message);
		}

		[Fact]
		public void PlayReportsAFailureWithTheEngineMessage()
		{
			var g = RuleGame.Start(Race.Terrans, Race.Taklons).SkipSetupWithDefaults();

			var failure = Assert.Throws<RuleCheckException>(() => g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = FarTerra }));
			Assert.Contains("out of range", failure.Message);
		}

		[Fact]
		public void SnapshotRoundTripsAndLoadsReorderedTypeKeys()
		{
			var g = RuleGame.Start(Race.Terrans, Race.Taklons).SkipSetupWithDefaults();
			var path = Path.Combine(Path.GetTempPath(), $"rules-test-{Guid.NewGuid():N}.json");
			try
			{
				g.SaveSnapshot(path);
				var loaded = GameDocumentSerializer.FromJson<GaiaProjectGame>(File.ReadAllText(path));
				Assert.Equal(GameDocumentSerializer.ToJson(g.Game), GameDocumentSerializer.ToJson(loaded));
			}
			finally
			{
				File.Delete(path);
			}

			// As Postgres jsonb stores it: the discriminator is not the first key of its object
			var raw = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Snapshots", "self-test-reordered.json"));
			Assert.Contains("\"$type\"", raw);
			Assert.DoesNotMatch(new Regex("\\{\\s*\"\\$type\""), raw);
			var reordered = RuleGame.FromSnapshot("self-test-reordered");
			Assert.Equal(GamePhase.Rounds, reordered.Game.CurrentPhaseId);
			Assert.IsType<PlaceInitialStructureAction>(reordered.Game.Actions.First());
		}

		public static TheoryData<Race[]> SameColourPairsAnd3And4PlayerGames => new()
		{
			new[] { Race.Terrans, Race.Lantids },
			new[] { Race.Taklons, Race.Ambas },
			// Three players: with the Xenos' third mine they need five Desert planets, the 2-player map has four
			new[] { Race.Gleens, Race.Xenos, Race.Terrans },
			// The Ivits first: the engine skips them in the first round of placements
			new[] { Race.Ivits, Race.HadschHallas },
			new[] { Race.Bescods, Race.Firaks },
			new[] { Race.Geodens, Race.BalTaks },
			new[] { Race.Nevlas, Race.Itars },
			new[] { Race.Terrans, Race.Taklons, Race.Geodens },
			new[] { Race.Terrans, Race.HadschHallas, Race.Xenos, Race.Taklons },
			// With the two games above, every home planet type on the 3- and on the 4-player defaults
			new[] { Race.Bescods, Race.Itars, Race.HadschHallas },
			new[] { Race.Firaks, Race.Nevlas, Race.BalTaks, Race.Lantids },
		};

		[Theory]
		[MemberData(nameof(SameColourPairsAnd3And4PlayerGames))]
		public void SkipSetupWithDefaultsWorksForAnySeating(Race[] races)
		{
			var g = RuleGame.Start(races).SkipSetupWithDefaults();
			Assert.Equal(GamePhase.Rounds, g.Game.CurrentPhaseId);
			Assert.Equal(1, g.Game.Rounds.CurrentRound);
			Assert.Equal(RoundSubPhase.Actions, g.Game.Rounds.SubPhase);
		}

		// RB p.7: where the first game places each faction's mines, by player count
		public static TheoryData<Race[], Race, string[]> FirstGamePlacements => new()
		{
			{ new[] { Race.HadschHallas, Race.Xenos }, Race.HadschHallas, new[] { "1-18", "4-4" } },
			{ new[] { Race.HadschHallas, Race.Xenos }, Race.Xenos, new[] { "1-8", "2-10", "3-18" } },
			{ new[] { Race.Terrans, Race.Taklons, Race.Geodens }, Race.Terrans, new[] { "1-7", "3-16" } },
			{ new[] { Race.Terrans, Race.Taklons, Race.Geodens }, Race.Taklons, new[] { "1-6", "6-6" } },
			{ new[] { Race.Terrans, Race.Taklons, Race.Geodens }, Race.Geodens, new[] { "1-17", "2-1" } },
			{ new[] { Race.Terrans, Race.HadschHallas, Race.Xenos, Race.Taklons }, Race.Terrans, new[] { "10-13", "3-16" } },
			{ new[] { Race.Terrans, Race.HadschHallas, Race.Xenos, Race.Taklons }, Race.HadschHallas, new[] { "1-18", "2-16" } },
			{ new[] { Race.Terrans, Race.HadschHallas, Race.Xenos, Race.Taklons }, Race.Xenos, new[] { "1-8", "3-18", "5-18" } },
			{ new[] { Race.Terrans, Race.HadschHallas, Race.Xenos, Race.Taklons }, Race.Taklons, new[] { "2-11", "6-6" } },
		};

		[Theory]
		[MemberData(nameof(FirstGamePlacements))]
		public void SkipSetupWithDefaultsPlacesTheFirstGameFactionsWhereTheRulebookDoes(Race[] races, Race race, string[] hexIds)
		{
			var g = RuleGame.Start(races).SkipSetupWithDefaults();
			var placed = g.Game.BoardState.Map.Hexes
				.Where(h => h.Buildings.Any(b => b.RaceId == race))
				.Select(h => h.Id)
				.OrderBy(id => id, StringComparer.Ordinal);
			Assert.Equal(hexIds.OrderBy(id => id, StringComparer.Ordinal), placed);
		}

		// RB p.4: the first-game boards, every sector tile as printed. The app never creates one (SETUP-03 and SETUP-04 are
		// not implemented), but the rule tests name hexes of these boards
		[Theory]
		[InlineData(2, "1 5outlined / 2 3 6outlined / 4 7outlined", "1:0 2:0 3:0 4:0 5outlined:0 6outlined:0 7outlined:0")]
		[InlineData(3, "10 1 5 / 9 2 3 6 / 8 4 7", "1:0 2:0 3:0 4:0 5:0 6:0 7:0 8:0 9:0 10:0")]
		[InlineData(4, "10 1 5 / 9 2 3 6 / 8 4 7", "1:0 2:0 3:0 4:0 5:0 6:0 7:0 8:0 9:0 10:0")]
		public void IntroductoryBoardsHaveTheRulebookLayout(int players, string layout, string rotations)
		{
			var map = Boards.Introductory(players).Map;
			Assert.Equal(layout, BoardShape.Layout(map));
			Assert.Equal(rotations, BoardShape.Rotations(map));
		}

		// RB p.7: the planets of the first-game mines are of each faction's home type, which pins the sectors' orientation
		[Theory]
		[MemberData(nameof(FirstGamePlacements))]
		public void FirstGameMinesStandOnHomePlanetsOfTheIntroductoryBoard(Race[] races, Race race, string[] hexIds)
		{
			var map = Boards.Introductory(races.Length).Map;
			foreach (var hexId in hexIds)
			{
				Assert.Equal<PlanetType?>(FactionBoards.HomePlanet(race), map.Hexes.Single(h => h.Id == hexId).PlanetType);
			}
		}

		[Fact]
		public void SkipToRoundReachesTheActionPhaseOfThatRound()
		{
			var g = RuleGame.Start(Race.Terrans, Race.Taklons).SkipSetupWithDefaults().SkipToRound(3);
			Assert.Equal(3, g.Game.Rounds.CurrentRound);
			Assert.Equal(RoundSubPhase.Actions, g.Game.Rounds.SubPhase);
		}

		[Fact]
		public void SkipToGameEndEndsTheGame()
		{
			var g = RuleGame.Start(Race.Terrans, Race.Taklons).SkipSetupWithDefaults().SkipToGameEnd();
			Assert.True(g.Game.Ended.HasValue);
		}

		[Fact]
		public void StartLostFleetGivesAKnownBoardInTheInitialPlacement()
		{
			var g = RuleGame.StartLostFleet(Race.Terrans, Race.Xenos);

			Assert.Equal(Expansion.LostFleet, g.Game.Options.Expansion);
			Assert.Equal(MapShape.LostFleet2P, g.Game.BoardState.Map.Shape);
			Assert.Equal(SetupSubPhase.InitialPlacement, g.Game.Setup.SubPhase);
			Assert.Equal(Race.Terrans, g.ActiveRace);
			var again = RuleGame.StartLostFleet(Race.Terrans, Race.Xenos);
			Assert.Equal(GameDocumentSerializer.ToJson(g.Game.BoardState.Map), GameDocumentSerializer.ToJson(again.Game.BoardState.Map));
		}

		[Fact]
		public void StartLostFleetSoloGivesTheKnownSoloBoardWithTheAutomaSecond()
		{
			var g = RuleGame.StartLostFleetSolo(Race.Xenos, Race.Terrans);

			Assert.Equal(Expansion.LostFleet, g.Game.Options.Expansion);
			Assert.Equal(MapShape.LostFleet1P, g.Game.BoardState.Map.Shape);
			Assert.Equal(SetupSubPhase.InitialPlacement, g.Game.Setup.SubPhase);
			Assert.Equal(Race.Xenos, g.ActiveRace);
			var automa = g.Game.Players.Single(p => p.IsAutoma);
			Assert.Equal((Race.Terrans, 2, AutomaDifficulty.Automa), (automa.RaceId!.Value, automa.InitialOrder, g.Game.Options.Automa!.Difficulty));
			Assert.Equal(1, g.Player(Race.Xenos).InitialOrder);
			var again = RuleGame.StartLostFleetSolo(Race.Xenos, Race.Terrans);
			Assert.Equal(GameDocumentSerializer.ToJson(g.Game.BoardState.Map), GameDocumentSerializer.ToJson(again.Game.BoardState.Map));
		}

		[Fact]
		public void AKnownLostFleetBoardCanSkipItsSetup()
		{
			var g = RuleGame.StartLostFleet(Race.Terrans, Race.Xenos).SkipSetupWithDefaults();

			Assert.Equal(GamePhase.Rounds, g.Game.CurrentPhaseId);
			Assert.Equal(1, g.Game.Rounds.CurrentRound);
			Assert.Equal(RoundSubPhase.Actions, g.Game.Rounds.SubPhase);
			Assert.Equal(2, g.Player(Race.Terrans).State.Buildings.Mines);
			// The Xenos place a third mine after the others' two
			Assert.Equal(3, g.Player(Race.Xenos).State.Buildings.Mines);
		}

		// The holes of the 3- and 4-player boards, H1 first, copied from the tables of the slice 9a plan ("The boards, in the
		// app's coordinates"), not read from the engine's map data
		private static readonly (int Row, int Column)[] ThreePlayerHoles = { (12, 9), (8, 11), (18, 13), (17, 10), (21, 8), (20, 5), (15, 4), (11, 6) };
		private static readonly (int Row, int Column)[] FourPlayerHoles = { (8, 11), (9, 14), (14, 15), (18, 13), (17, 10), (21, 8), (20, 5), (15, 4), (11, 6), (12, 9) };

		private static int Distance((int Row, int Column) a, (int Row, int Column) b)
		{
			var dr = Math.Abs(a.Row - b.Row);
			var dc = Math.Abs(a.Column - b.Column);
			return Math.Max(dc, (dr + dc) / 2);
		}

		[Theory]
		[Trait("Kind", "Other")]
		[InlineData(3)]
		[InlineData(4)]
		public void TheLostFleetBoardsOfTheRuleTestsAreLegalForThreeAndFourSeats(int players)
		{
			var map = Boards.LostFleet(players);
			var command = new CreateGameCommand
			{
				PlayerIds = Enumerable.Range(2, players - 1).Select(RuleGame.SeatId).ToArray(),
				Options = new GameOptions { GameName = "Lost Fleet", Expansion = Expansion.LostFleet, FactionSelectionMode = RaceSelectionMode.Random },
				Setup = new DictatedSetup
				{
					Map = map,
					Ships = Boards.LostFleetShips(players),
					Artifacts = Boards.LostFleetArtifactsFor(players),
					RoundBoosters = Boards.LostFleetBoostersFor(players),
				},
			};

			Assert.Null(DictatedSetupValidator.Validate(command));
			Assert.Equal(players == 3 ? 9 : 10, map.Sectors.Length);
			Assert.Equal(8, map.DeepSpace.Length);
			Assert.Equal(players == 3 ? 8 : 10, map.Interspace.Length);
			// "A spaceship tile should not be within 3 spaces of another" (LF p.4-5)
			var holes = players == 3 ? ThreePlayerHoles : FourPlayerHoles;
			var ships = holes.Where((_, h) => Enum.IsDefined(typeof(Spaceship), map.Interspace[h])).ToList();
			Assert.Equal(4, ships.Count);
			Assert.All(ships.SelectMany((a, i) => ships.Skip(i + 1).Select(b => Distance(a, b))), distance => Assert.True(distance >= 4, $"two ships {distance} spaces apart"));
			// ... and the engine lays it on the board of that many seats
			Assert.Equal(players == 3 ? MapShape.LostFleet3P : MapShape.LostFleet4P, RandomBoards.Board(players, command.Options, command.Setup).Map.Shape);
		}

		[Fact]
		public void CreateForPlayersInvitesTheOthers()
		{
			var players = RuleGame.Create(3, new GameOptions { GameName = "Created" }).Game.Players;
			Assert.Equal(new[] { "P1", "P2", "P3" }, players.Select(p => p.Id).OrderBy(id => id, StringComparer.Ordinal));
		}

		[Fact]
		public void RefusesOutOfTurnRequiresAnInactivePlayer()
		{
			var g = RuleGame.Start(Race.Terrans, Race.Taklons).SkipSetupWithDefaults();
			var freeBooster = g.Game.BoardState.RoundBoosters.AvailableRoundBooster.First(b => !b.IsTaken).Id;

			Assert.Throws<RuleCheckException>(() => g.RefusesOutOfTurn(Race.Terrans, new PassAction { SelectedRoundBooster = freeBooster }));
			var refusal = g.RefusesOutOfTurn(Race.Taklons, new PassAction { SelectedRoundBooster = freeBooster });
			Assert.True(refusal.Clean);
		}

		[Fact]
		public void StartWithoutRacesHonoursTheOptions()
		{
			var byTurnOrder = RuleGame.StartWithoutRaces(2, new GameOptions { FactionSelectionMode = RaceSelectionMode.TurnOrder });
			Assert.Equal(SetupSubPhase.SelectRaces, byTurnOrder.Game.Setup.SubPhase);
			Assert.All(byTurnOrder.Game.Players, p => Assert.Null(p.RaceId));

			var auction = RuleGame.StartWithoutRaces(2, new GameOptions { FactionSelectionMode = RaceSelectionMode.Random, Auction = true });
			Assert.Equal(SetupSubPhase.Auction, auction.Game.Setup.SubPhase);
			Assert.All(auction.Game.Players, p => Assert.Null(p.State));
		}

		[Fact]
		public void CreateGoesThroughTheEngine()
		{
			var command = new CreateGameCommand
			{
				PlayerIds = new[] { "P2" },
				Options = new GameOptions
				{
					GameName = "Created",
					TurnOrderSelectionMode = TurnOrderSelectionMode.Random,
					FactionSelectionMode = RaceSelectionMode.Random,
				},
			};

			var players = RuleGame.Create(command, "P1").Game.Players;
			Assert.Equal(2, players.Count);
			Assert.All(players, p => Assert.NotNull(p.RaceId));
			Assert.Equal(2, players.Select(p => p.RaceId).Distinct().Count());
			Assert.Equal(new[] { 1, 2 }, players.Select(p => p.TurnOrder).OrderBy(o => o));
		}

		[Fact]
		public void PlayAsPlaysTheMoveOfAPlayerWithoutARace()
		{
			var g = RuleGame.StartWithoutRaces(2, new GameOptions { FactionSelectionMode = RaceSelectionMode.TurnOrder });

			g.PlayAs("P1", new SelectRaceAction { Race = Race.Terrans });

			Assert.Equal(Race.Terrans, g.PlayerById("P1").RaceId);
			var failure = Assert.Throws<RuleCheckException>(() => g.PlayAs("P1", new SelectRaceAction { Race = Race.Taklons }));
			Assert.Contains("P1 is not the active player (P2 is)", failure.Message);
		}

		[Fact]
		public void RefusesAsAndRefusesOutOfTurnAsCheckWhoseTurnItIs()
		{
			var g = RuleGame.StartWithoutRaces(2, new GameOptions { FactionSelectionMode = RaceSelectionMode.TurnOrder });
			var move = new SelectRaceAction { Race = Race.Terrans };

			Assert.Throws<RuleCheckException>(() => g.RefusesAs("P2", move));
			Assert.Throws<RuleCheckException>(() => g.RefusesOutOfTurnAs("P1", move));
			Assert.True(g.RefusesOutOfTurnAs("P2", move).Clean);
			var accepted = Assert.Throws<RuleCheckException>(() => g.RefusesAs("P1", move));
			Assert.Contains("the engine accepted the move", accepted.Message);
		}

		[Theory]
		[InlineData(new[] { Race.Terrans, Race.Taklons })]
		[InlineData(new[] { Race.Terrans, Race.HadschHallas, Race.Xenos, Race.Taklons })]
		public void TheBoardIsTheSameEveryTime(Race[] races)
		{
			var first = RuleGame.Start(races).Game.BoardState;
			var second = RuleGame.Start(races).Game.BoardState;
			Assert.Equal(GameDocumentSerializer.ToJson(first), GameDocumentSerializer.ToJson(second));
		}
	}
}
