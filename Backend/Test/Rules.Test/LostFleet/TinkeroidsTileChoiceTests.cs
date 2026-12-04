using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Decisions;
using GaiaProject.Engine.Model.Players;
using Rules.Test.Scenario;
using Xunit;
using static Rules.Test.Races.RaceSteps;
using static Rules.Test.Scenario.RuleSteps;

namespace Rules.Test.LostFleet
{
	/// <summary>
	/// The Tinkeroids' tinkering tiles and the choice that opens each round. LF p.13, "Appendix I: New Factions": "The
	/// Tinkeroids have 6 different Tinkering tiles to use: 3 of the tiles are to be used in rounds 1-3, and the rest in rounds
	/// 4-6. At the start of each round choose 1 Tinkering tile that corresponds to that round. Place it on your Faction board.
	/// At the end of the round, remove that tile from play (each tile is only used once)." LF p.2: the box holds "6 Tinkering
	/// tiles (for the Tinkeroids faction)". LF art Races/Tinkering: the dots lit above each tile name its rounds, "1 2 3" on
	/// 1terra, 4pw and q, "4 5 6" on 3terra, 3k and 2q.
	///
	/// The author's calls: the choice comes after the round's income and Gaia phase, just before the actions (call 1); the
	/// last tile of a group is placed for the Tinkeroids, with no choice (call 2); a Tinkeroids state without tiles, stored
	/// before them, plays without them (call 3).
	///
	/// The games: Boards.LostFleet(2), the Tinkeroids first with their institute on I2-0, the Terrans second on 1-7 and 3-16,
	/// with the terraforming row R of TerraformingBoardTests.
	/// </summary>
	public class TinkeroidsTileChoiceTests
	{
		/// <summary>The row the tests dictate: the seven standard types in the order of PlanetType.</summary>
		private static readonly PlanetType[] R =
		{
			PlanetType.Terra, PlanetType.Swamp, PlanetType.Desert, PlanetType.Oxide, PlanetType.Titanium, PlanetType.Volcanic, PlanetType.Ice,
		};

		/// <summary>LF art Races/Tinkering: 1terra, 4pw and q, with the dots "1 2 3" lit.</summary>
		private static readonly TinkeringTileType[] RoundsOneToThree =
		{
			TinkeringTileType.MineWithOneFreeStep, TinkeringTileType.ChargeFourPower, TinkeringTileType.OneQic,
		};

		/// <summary>LF art Races/Tinkering: 3terra, 3k and 2q, with the dots "4 5 6" lit.</summary>
		private static readonly TinkeringTileType[] RoundsFourToSix =
		{
			TinkeringTileType.MineWithThreeFreeSteps, TinkeringTileType.ThreeKnowledge, TinkeringTileType.TwoQic,
		};

		[Fact]
		[Trait("Rule", "LF-FACTION-21")]
		public void TheTinkeroidsStartWithTheirSixTiles()
		{
			// LF p.2, p.13: six tiles, none on the board before the first round
			var g = RuleGame.StartLostFleet(s => s.TerraformingRow = R, Race.Tinkeroids, Race.Terrans);

			var tinkeroids = g.Player(Race.Tinkeroids).State;
			g.Expect("Tinkeroids' tiles", Names(RoundsOneToThree.Concat(RoundsFourToSix)), Names(tinkeroids.TinkeringTiles));
			g.Expect("Tinkeroids' current tile", null, tinkeroids.CurrentTinkeringTile);
			g.Expect("the Terrans hold tinkering tiles", false, g.Player(Race.Terrans).State.TinkeringTiles != null);
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-21")]
		public void TheFirstRoundAsksForATileOfRoundsOneToThree()
		{
			var g = AtTheFirstChoice();

			var game = g.Game;
			g.Expect("round of the choice", 1, game.Rounds.CurrentRound);
			g.Expect("the player choosing", Race.Tinkeroids, g.ActiveRace);
			g.Expect("the round's step", RoundSubPhase.TinkeringTileChoice, game.Rounds.SubPhase);
			g.Expect("the decision's round", 1, Decision(g).Round);
			g.Expect("tiles offered in round 1", Names(RoundsOneToThree), Names(Decision(g).Tiles));

			g.Play(Race.Tinkeroids, Choose(TinkeringTileType.ChargeFourPower));

			var tinkeroids = g.Player(Race.Tinkeroids);
			g.Expect("Tinkeroids' current tile", TinkeringTileType.ChargeFourPower, tinkeroids.State.CurrentTinkeringTile);
			g.Expect("Tinkeroids' tiles left",
				Names(new[] { TinkeringTileType.MineWithOneFreeStep, TinkeringTileType.OneQic }.Concat(RoundsFourToSix)),
				Names(tinkeroids.State.TinkeringTiles));
			g.Expect("the round's step after the choice", RoundSubPhase.Actions, g.Game.Rounds.SubPhase);
			g.Expect("the first to act, first in turn order", Race.Tinkeroids, g.ActiveRace);
			g.Expect("Tinkeroids' turn", true, tinkeroids.Actions.IsCurrentPlayer);
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-21")]
		public void TheChoiceComesAfterIncomeAndTheGaiaPhase()
		{
			// Call 1. The income comes first: the Tinkeroids' institute gives 4 power and 1 power token (LF art), which they
			// sort first, and the booster of the terraforming action gives 2 credits (RB p.5; NewFactionPlayTests'
			// ANewFactionsIncomeIsItsBoards)
			var g = AtTheFirstChoice();
			g.Play(Race.Tinkeroids, Choose(TinkeringTileType.OneQic));
			g.Play(Race.Tinkeroids, Pass(RoundBoosterType.TerraformActionGainCredits));
			var credits = g.Player(Race.Tinkeroids).State.Resources.Credits;
			g.Play(Race.Terrans, Pass(FreeBooster(g)));

			g.SkipToDecision(PendingDecisionType.SortIncomes, 2);
			g.Expect("Tinkeroids' decision of round 2's income", PendingDecisionType.SortIncomes, g.Player(Race.Tinkeroids).Actions.PendingDecision.Type);
			SortTheIncomes(g, Race.Tinkeroids);

			g.Expect("the choice once the incomes are sorted", 2, Decision(g).Round);
			g.Expect("Tinkeroids' credits at the choice", credits + 2, g.Player(Race.Tinkeroids).State.Resources.Credits);

			// The Gaia phase comes before it too: the Terrans with their institute decide what their power returning from the
			// Gaia area gives (RB p.20), and only then do the Tinkeroids choose
			var t = AtTheFirstChoice();
			t.Play(Race.Tinkeroids, Choose(TinkeringTileType.OneQic));
			t.Edit(Race.Terrans, state =>
			{
				state.Buildings.PlanetaryInstitute = true;
				state.Resources.Power.GaiaArea = 2;
			});
			t.Play(Race.Tinkeroids, Pass(FreeBooster(t)));
			t.Play(Race.Terrans, Pass(FreeBooster(t)));
			SortTheIncomes(t, Race.Tinkeroids);

			t.Expect("the Terrans decide in the Gaia phase", Race.Terrans, t.ActiveRace);
			t.Expect("Terrans' decision", PendingDecisionType.TerransDecideIncome, t.Player(Race.Terrans).Actions.PendingDecision.Type);
			t.Expect("Tinkeroids' decision while the Terrans decide", null, t.Player(Race.Tinkeroids).Actions.PendingDecision?.Type);
			t.Play(Race.Terrans, new TerransDecideIncomeAction());

			t.Expect("the choice once the Terrans decided", 2, Decision(t).Round);
			t.Expect("the player choosing", Race.Tinkeroids, t.ActiveRace);
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-21")]
		public void TheTilesLeftOfTheGroupAreOffered()
		{
			// LF p.13: each tile is used once
			var g = AtTheFirstChoice();
			g.Play(Race.Tinkeroids, Choose(TinkeringTileType.OneQic));
			BothPass(g);

			g.SkipToDecision(PendingDecisionType.ChooseTinkeringTile, 2);

			g.Expect("tiles offered in round 2",
				Names(new[] { TinkeringTileType.MineWithOneFreeStep, TinkeringTileType.ChargeFourPower }),
				Names(Decision(g).Tiles));
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-21")]
		public void TheLastTileOfAGroupIsPlacedForThem()
		{
			// Call 2: in rounds 3 and 6 one tile of the group is left, and it is placed with no choice
			var g = AtTheFirstChoice();
			g.Play(Race.Tinkeroids, Choose(TinkeringTileType.OneQic));
			BothPass(g);
			g.SkipToDecision(PendingDecisionType.ChooseTinkeringTile, 2);
			g.Play(Race.Tinkeroids, Choose(TinkeringTileType.MineWithOneFreeStep));
			BothPass(g);

			g.SkipToRound(3);

			var tinkeroids = g.Player(Race.Tinkeroids).State;
			g.Expect("choices stored by round 3", 2, Choices(g));
			g.Expect("Tinkeroids' tile of round 3", TinkeringTileType.ChargeFourPower, tinkeroids.CurrentTinkeringTile);
			g.Expect("Tinkeroids' tiles left in round 3", Names(RoundsFourToSix), Names(tinkeroids.TinkeringTiles));
			g.Expect("the log of round 3's tile", true, LogsTheLastTile(g, "rounds 1-3"));

			// Rounds 4 and 5 take the first tile offered (SkipToRound): 3terra, then 3k; 2q is left for round 6
			g.SkipToRound(6);

			tinkeroids = g.Player(Race.Tinkeroids).State;
			g.Expect("choices stored by round 6", 4, Choices(g));
			g.Expect("Tinkeroids' tile of round 6", TinkeringTileType.TwoQic, tinkeroids.CurrentTinkeringTile);
			g.Expect("Tinkeroids' tiles left in round 6", Names(new TinkeringTileType[0]), Names(tinkeroids.TinkeringTiles));
			g.Expect("the log of round 6's tile", true, LogsTheLastTile(g, "rounds 4-6"));
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-21")]
		public void RoundsFourToSixOfferTheOtherThree()
		{
			var g = AtTheFirstChoice();

			g.SkipToDecision(PendingDecisionType.ChooseTinkeringTile, 4);

			g.Expect("tiles offered in round 4", Names(RoundsFourToSix), Names(Decision(g).Tiles));
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-21")]
		public void TheTileLeavesAtTheEndOfItsRound()
		{
			// LF p.13: "At the end of the round, remove that tile from play", also a tile not used
			var g = AtTheFirstChoice();
			g.Play(Race.Tinkeroids, Choose(TinkeringTileType.ChargeFourPower));
			BothPass(g);

			g.SkipToDecision(PendingDecisionType.ChooseTinkeringTile, 2);

			g.Expect("Tinkeroids' current tile at round 2's choice", null, g.Player(Race.Tinkeroids).State.CurrentTinkeringTile);

			g.SkipToGameEnd();

			var tinkeroids = g.Player(Race.Tinkeroids).State;
			g.Expect("Tinkeroids' current tile at the game's end", null, tinkeroids.CurrentTinkeringTile);
			g.Expect("Tinkeroids' tiles left at the game's end", Names(new TinkeringTileType[0]), Names(tinkeroids.TinkeringTiles));
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-21")]
		public void OnlyATileOfTheRoundCanBeChosen()
		{
			var g = AtTheFirstChoice();

			// 3terra's dots are "4 5 6" (LF art)
			Clean(g, g.Refuses(Race.Tinkeroids, Choose(TinkeringTileType.MineWithThreeFreeSteps), "not one you can choose in this round"));
			var outOfTurn = g.RefusesOutOfTurn(Race.Terrans, Choose(TinkeringTileType.OneQic));
			g.Expect("the Terrans' choice refused because", true, outOfTurn.Message.Contains("not the active player"));
			Clean(g, outOfTurn);

			g.Play(Race.Tinkeroids, Choose(TinkeringTileType.OneQic));
			Clean(g, g.Refuses(Race.Tinkeroids, Choose(TinkeringTileType.ChargeFourPower), "You are not choosing a tinkering tile"));

			// LF p.13: each tile is used once
			BothPass(g);
			g.SkipToDecision(PendingDecisionType.ChooseTinkeringTile, 2);
			Clean(g, g.Refuses(Race.Tinkeroids, Choose(TinkeringTileType.OneQic), "not one you can choose"));
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-21")]
		public void NothingElseWhileChoosing()
		{
			// The choice opens the round (LF p.13): no move of the Tinkeroids comes before it. Oxide takes 1 step with R: 3 ore
			// and the mine's 1 ore and 2 credits (RB p.11), given with room to spare
			var g = AtTheFirstChoice();
			var target = NewFactionPlayTests.ColonizableFrom(g, Race.Tinkeroids, PlanetType.Oxide);
			g.Edit(Race.Tinkeroids, state => (state.Resources.Ores, state.Resources.Credits) = (10, 10));

			Clean(g, g.Refuses(Race.Tinkeroids, MineOn(target), "first choose your tinkering tile"));
			Clean(g, g.Refuses(Race.Tinkeroids, new ConversionsAction { Conversions = new List<Conversion> { Conversion.OreToCredit } }, "first choose your tinkering tile"));

			g.Play(Race.Tinkeroids, Choose(TinkeringTileType.OneQic));
			g.Play(Race.Tinkeroids, MineOn(target));

			g.Expect($"structure on {target} once the tile is chosen", BuildingType.Mine, g.Hex(target).Buildings.Single().Type);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void AStateWithoutTilesGetsNoChoice()
		{
			// Call 3: a Tinkeroids state stored before the tiles has none, and plays its rounds without them. Their institute
			// still asks them to sort its power and power token (LF art)
			var g = AtTheFirstChoice();
			g.Play(Race.Tinkeroids, Choose(TinkeringTileType.OneQic));
			g.Edit(Race.Tinkeroids, state =>
			{
				state.TinkeringTiles = null;
				state.CurrentTinkeringTile = null;
			});
			BothPass(g);

			g.Expect("Tinkeroids' decision of round 2's income", PendingDecisionType.SortIncomes, g.Player(Race.Tinkeroids).Actions.PendingDecision.Type);
			SortTheIncomes(g, Race.Tinkeroids);

			var game = g.Game;
			g.Expect("round", 2, game.Rounds.CurrentRound);
			g.Expect("the round's step after the incomes", RoundSubPhase.Actions, game.Rounds.SubPhase);
			g.Expect("tinkering choices pending", 0, game.PendingDecisions.Count(d => d is ChooseTinkeringTileDecision));
			g.Expect("Tinkeroids hold tinkering tiles", false, g.Player(Race.Tinkeroids).State.TinkeringTiles != null);
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-21")]
		public void TheAutomaWaitsForTheChoice()
		{
			// Call 1: in a solo game the Automa waits for the choice as for any decision
			var g = SoloGameAtTheFirstChoice();

			var game = g.Game;
			g.Expect("the player choosing", Race.Tinkeroids, g.ActiveRace);
			g.Expect("the round's step", RoundSubPhase.TinkeringTileChoice, game.Rounds.SubPhase);
			var lastSetupMove = game.Actions.Last(a => a.Type is ActionType.PlaceInitialStructure or ActionType.SelectStartingRoundBooster or ActionType.AutomaSetup).Id;
			g.Expect("the Automa's moves since the setup", 0, game.Actions.Count(a => a.Id > lastSetupMove && a.PlayerId == PlayerInGame.AutomaId));

			// Whoever is first in round 1, the Automa's turn, if it comes first, is played at once: the person acts next
			g.Play(Race.Tinkeroids, Choose(TinkeringTileType.MineWithOneFreeStep));

			g.Expect("the round's step after the choice", RoundSubPhase.Actions, g.Game.Rounds.SubPhase);
			g.Expect("the player to act", Race.Tinkeroids, g.ActiveRace);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void ARollbackReplaysTheChoice()
		{
			// A rollback replays the stored moves from the game's start without validation: the choices come back with them
			var g = AtTheFirstChoice();
			g.Play(Race.Tinkeroids, Choose(TinkeringTileType.OneQic));
			var first = g.Game.Actions.Last().Id;
			g.Play(Race.Tinkeroids, Pass(FreeBooster(g)));
			g.Play(Race.Terrans, Pass(FreeBooster(g)));
			g.SkipToDecision(PendingDecisionType.ChooseTinkeringTile, 2);
			g.Play(Race.Tinkeroids, Choose(TinkeringTileType.ChargeFourPower));
			var second = g.Game.Actions.Last().Id;
			var live = g.Player(Race.Tinkeroids).State;

			var atSecond = TinkeroidsIn(g.GameAtAction(second)).State;
			g.Expect("current tile at round 2's choice", TinkeringTileType.ChargeFourPower, atSecond.CurrentTinkeringTile);
			g.Expect("tiles left at round 2's choice",
				Names(new[] { TinkeringTileType.MineWithOneFreeStep }.Concat(RoundsFourToSix)),
				Names(atSecond.TinkeringTiles));
			g.Expect("current tile, replayed and live", live.CurrentTinkeringTile, atSecond.CurrentTinkeringTile);
			g.Expect("tiles left, replayed and live", Names(live.TinkeringTiles), Names(atSecond.TinkeringTiles));

			var atFirst = TinkeroidsIn(g.GameAtAction(first)).State;
			g.Expect("current tile at round 1's choice", TinkeringTileType.OneQic, atFirst.CurrentTinkeringTile);
			g.Expect("tiles left at round 1's choice",
				Names(new[] { TinkeringTileType.MineWithOneFreeStep, TinkeringTileType.ChargeFourPower }.Concat(RoundsFourToSix)),
				Names(atFirst.TinkeringTiles));
		}

		private static RuleGame AtTheFirstChoice()
		{
			return RuleGame.StartLostFleet(s => s.TerraformingRow = R, Race.Tinkeroids, Race.Terrans)
				.SkipSetupWithDefaultsUntil(PendingDecisionType.ChooseTinkeringTile);
		}

		/// <summary>
		/// A solo game against the Geodens' Automa, at the Tinkeroids' first choice. The Automa placed its two mines when the
		/// game was created; the Tinkeroids place their institute on the first free asteroid of the solo map and take the first
		/// free booster, the Automa playing its own setup moves in between.
		/// </summary>
		private static RuleGame SoloGameAtTheFirstChoice()
		{
			var g = RuleGame.StartLostFleetSolo(Race.Tinkeroids, Race.Geodens);
			for (var played = 0; g.Game.CurrentPhaseId == GamePhase.Setup; played++)
			{
				Assert.True(played < 10, $"the solo setup did not end after {played} moves of the person");
				var game = g.Game;
				var person = game.Players.Single(p => !p.IsAutoma);
				var possible = person.Actions.PossibleActions;
				if (possible.Contains(ActionType.PlaceInitialStructure))
				{
					var type = StartingPlacement.StartingPlanetType(Race.Tinkeroids);
					var hex = game.BoardState.Map.Hexes.First(h => h.PlanetType == type && !h.Buildings.Any());
					g.PlayAs(person.Id, new PlaceInitialStructureAction { TargetHexId = hex.Id });
				}
				else if (possible.Contains(ActionType.SelectStartingRoundBooster))
				{
					g.PlayAs(person.Id, new SelectStartingRoundBoosterAction { Booster = FreeBooster(g) });
				}
				else
				{
					Assert.Fail($"the solo setup asks the person for {string.Join(", ", possible)}");
				}
			}
			return g.SkipToDecision(PendingDecisionType.ChooseTinkeringTile, 1);
		}

		private static ChooseTinkeringTileAction Choose(TinkeringTileType tile) => new() { Tile = tile };

		private static ChooseTinkeringTileDecision Decision(RuleGame g)
		{
			return Assert.IsType<ChooseTinkeringTileDecision>(g.Player(Race.Tinkeroids).Actions.PendingDecision);
		}

		/// <summary>Answers the race's decision on its incomes in the order listed, as SkipToRound does.</summary>
		private static void SortTheIncomes(RuleGame g, Race race)
		{
			var sort = (SortIncomesDecision)g.Player(race).Actions.PendingDecision;
			g.Play(race, new SortIncomesAction { SortedIncomes = Enumerable.Range(0, sort.PowerIncomes.Count + sort.PowerTokenIncomes.Count).ToList() });
		}

		/// <summary>Every player passes with a free booster, in the round's turn order, until the round ends.</summary>
		private static void BothPass(RuleGame g)
		{
			var round = g.Game.Rounds.CurrentRound;
			while (g.Game.Rounds.CurrentRound == round)
			{
				g.Play(g.ActiveRace, Pass(FreeBooster(g)));
			}
		}

		private static int Choices(RuleGame g) => g.Game.Actions.OfType<ChooseTinkeringTileAction>().Count();

		private static bool LogsTheLastTile(RuleGame g, string group)
		{
			var tinkeroids = g.Player(Race.Tinkeroids).Id;
			return g.Game.GameLogs.Any(l => l.PlayerId == tinkeroids
				&& l.Message.Contains("places the tinkering tile")
				&& l.Message.Contains(group));
		}

		private static PlayerInGame TinkeroidsIn(GaiaProjectGame game) => game.Players.Single(p => p.RaceId == Race.Tinkeroids);

		private static string Names(IEnumerable<TinkeringTileType>? tiles) => tiles == null ? "none" : string.Join(", ", tiles);

		private static void Clean(RuleGame g, Refusal refusal) => g.Expect("refused without an exception", true, refusal.Clean);
	}
}
