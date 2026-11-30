using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using Rules.Test.Scenario;
using static Rules.Test.Scenario.RuleSteps;
using Xunit;

namespace Rules.Test.Turns
{
	/// <summary>
	/// The six rounds, their four phases and the turns of the action phase (RB p.10, p.16-17, p.19). A 3-player game on the
	/// 3-player introductory map, the Terrans first, the Taklons second, the Geodens third. A plain turn here is one
	/// research step in Artificial Intelligence, a main action every race can take, and then the end of the turn.
	/// </summary>
	public class RoundStructureTests
	{
		[Fact]
		[Trait("Rule", "TURN-01")]
		public void TheGameEndsWhenTheSixthRoundEnds()
		{
			// RB p.10: the game lasts six rounds
			var g = Start().SkipToRound(5);

			PassInTurnOrder(g);

			g.Expect("round after round 5", 6, g.Game.Rounds.CurrentRound);
			g.Expect("game ended after round 5", false, g.Game.Ended.HasValue);

			PassInTurnOrder(g);

			g.Expect("game ended after round 6", true, g.Game.Ended.HasValue);
			g.Expect("last round played", 6, g.Game.Rounds.CurrentRound);
		}

		[Fact]
		[Trait("Rule", "TURN-02")]
		public void IncomeComesBeforeTheGaiaPhaseAndBothBeforeTheActions()
		{
			// RB p.10: each round runs income, Gaia, actions, clean-up. The Geodens take the booster that charges 2 power
			// (RB p.23 booster 5) and have 3 tokens in the Gaia area and none in areas I and II. Income first: the charge
			// finds areas I and II empty and is lost (RB p.9), then the Gaia phase moves the 3 tokens to area I. In the other
			// order the 3 tokens would reach area I first and the charge would move 2 of them on to area II
			var g = Start()
				.Edit(Race.Geodens, state =>
				{
					state.Resources.Power.Bowl1 = 0;
					state.Resources.Power.Bowl2 = 0;
					state.Resources.Power.Bowl3 = 5;
					state.Resources.Power.GaiaArea = 3;
				});
			g.Play(Race.Terrans, Pass(RoundBoosterType.PassPointsPerMineGainOre));
			g.Play(Race.Taklons, Pass(RoundBoosterType.TerraformActionGainCredits));
			g.Play(Race.Geodens, Pass(RoundBoosterType.BoostRangeGainPower));
			g.SkipToRound(2);

			var power = g.Player(Race.Geodens).State.Resources.Power;
			g.Expect("Geodens tokens in the Gaia area", 0, power.GaiaArea);
			g.Expect("Geodens tokens in area I", 3, power.Bowl1);
			g.Expect("Geodens tokens in area II", 0, power.Bowl2);
			g.Expect("Geodens tokens in area III", 5, power.Bowl3);
			g.Expect("phase after income and Gaia", RoundSubPhase.Actions, g.Game.Rounds.SubPhase);
		}

		[Fact]
		[Trait("Rule", "TURN-03")]
		public void FirstPlayerTakesTheFirstTurnThenTheOthersInTurnOrder()
		{
			// RB p.10: the action phase starts with the first player and goes on in turn order
			var g = Start();

			g.Expect("first to act", Race.Terrans, g.ActiveRace);
			TakeTurn(g, Race.Terrans);
			g.Expect("second to act", Race.Taklons, g.ActiveRace);
			TakeTurn(g, Race.Taklons);
			g.Expect("third to act", Race.Geodens, g.ActiveRace);
			TakeTurn(g, Race.Geodens);
			g.Expect("fourth to act", Race.Terrans, g.ActiveRace);
		}

		[Fact]
		[Trait("Rule", "TURN-03")]
		public void InALiveGameOnlyTheActivePlayerMovesAndThePlayerAfterItFollows()
		{
			// RB p.10: players take turns one after the other. A 2-player game played in the app up to its 15th action
			// (snapshot walk-2p-bescods-gleens, taken with pnpm rules:snapshot): the Bescods act next, the Gleens wait
			var g = RuleGame.FromSnapshot("walk-2p-bescods-gleens");
			var booster = FreeBooster(g);
			g.Expect("active player of the live game", Race.Bescods, g.ActiveRace);

			g.RefusesOutOfTurn(Race.Gleens, Pass(booster));
			g.Play(Race.Bescods, Pass(booster));

			g.Expect("active player after the Bescods passed", Race.Gleens, g.ActiveRace);
		}

		[Fact]
		[Trait("Rule", "TURN-04")]
		[Trait("Status", "KnownBug")]
		public void ASecondActionInTheSameTurnIsRefused()
		{
			// RB p.10: a turn is a single action; RB p.16: only free actions may follow it
			var g = Start();
			g.Play(Race.Terrans, Research);

			g.Refuses(Race.Terrans, Research);
		}

		[Fact]
		[Trait("Rule", "TURN-05")]
		public void FreeActionsAloneDoNotEndTheTurn()
		{
			// RB p.16: free actions come before or after the turn's action; the turn still needs its action or a pass
			var g = Start();

			g.Play(Race.Terrans, new ConversionsAction { Conversions = new List<Conversion> { Conversion.OreToCredit } });

			g.Expect("active after a free action", Race.Terrans, g.ActiveRace);
			g.Play(Race.Terrans, Research);
			g.Play(Race.Terrans, new PassTurnAction());
			g.Expect("active after the action", Race.Taklons, g.ActiveRace);
		}

		[Fact]
		[Trait("Rule", "TURN-06")]
		public void TheSameActionCanBeTakenInSeveralTurnsButPassingOnlyOnce()
		{
			// RB p.10: most actions can be taken in several turns of a round; passing happens once
			var g = Start();
			var before = AiLevel(g, Race.Terrans);

			TakeTurn(g, Race.Terrans);
			TakeTurn(g, Race.Taklons);
			TakeTurn(g, Race.Geodens);
			TakeTurn(g, Race.Terrans);

			g.Expect("Terrans' research steps in Artificial Intelligence", 2, AiLevel(g, Race.Terrans) - before);
			g.Play(Race.Taklons, Pass(FreeBooster(g)));
			g.RefusesOutOfTurn(Race.Taklons, Pass(FreeBooster(g)));
		}

		[Fact]
		[Trait("Rule", "TURN-07")]
		public void APlayerWhoPassedTakesNoMoreTurnsThatRound()
		{
			// RB p.10, p.16: turns go round until all have passed; a player who passed is skipped
			var g = Start();

			g.Play(Race.Terrans, Pass(FreeBooster(g)));
			TakeTurn(g, Race.Taklons);
			TakeTurn(g, Race.Geodens);

			g.Expect("next to act", Race.Taklons, g.ActiveRace);
			TakeTurn(g, Race.Taklons);
			g.Expect("next to act after that", Race.Geodens, g.ActiveRace);
		}

		[Fact]
		[Trait("Rule", "TURN-08")]
		public void TheActionPhaseEndsWhenTheLastPlayerPasses()
		{
			// RB p.10: the action phase ends when all players have passed
			var g = Start();
			g.Play(Race.Terrans, Pass(FreeBooster(g)));
			g.Play(Race.Taklons, Pass(FreeBooster(g)));
			g.Expect("round while a player has not passed", 1, g.Game.Rounds.CurrentRound);

			g.Play(Race.Geodens, Pass(FreeBooster(g)));

			g.Expect("round after the last pass", 2, g.Game.Rounds.CurrentRound);
		}

		[Fact]
		[Trait("Rule", "TURN-09")]
		public void TheFirstToPassIsTheFirstPlayerOfTheNextRound()
		{
			// RB p.16: the first player to pass takes the first player marker
			var g = Start();
			TakeTurn(g, Race.Terrans);
			g.Play(Race.Taklons, Pass(FreeBooster(g)));
			g.Play(Race.Geodens, Pass(FreeBooster(g)));
			g.Play(Race.Terrans, Pass(FreeBooster(g)));

			g.SkipToRound(2);

			g.Expect("first to act in round 2", Race.Taklons, g.ActiveRace);
		}

		[Fact]
		[Trait("Rule", "TURN-10")]
		public void TheNextRoundIsPlayedInTheOrderThePlayersPassed()
		{
			// RB p.19 variable turn order: each player's place in the next round is the order of passing. The Taklons pass
			// first, the Terrans second, the Geodens last: clockwise from the Taklons would be Taklons, Geodens, Terrans
			var g = Start();
			TakeTurn(g, Race.Terrans);
			g.Play(Race.Taklons, Pass(FreeBooster(g)));
			TakeTurn(g, Race.Geodens);
			g.Play(Race.Terrans, Pass(FreeBooster(g)));
			g.Play(Race.Geodens, Pass(FreeBooster(g)));
			g.SkipToRound(2);
			EnoughKnowledge(g);

			g.Expect("first in round 2", Race.Taklons, g.ActiveRace);
			TakeTurn(g, Race.Taklons);
			g.Expect("second in round 2", Race.Terrans, g.ActiveRace);
			TakeTurn(g, Race.Terrans);
			g.Expect("third in round 2", Race.Geodens, g.ActiveRace);
		}

		[Fact]
		[Trait("Rule", "TURN-11")]
		public void PowerQicAndSpecialActionsTakenInARoundCanBeTakenAgainInTheNext()
		{
			// RB p.17: at clean-up the action tokens leave the power, Q.I.C. and special action spaces. The Terrans take the
			// power action for 7 credits (4 power, RB p.23), the Taklons the Q.I.C. action for VP per planet type (2 Q.I.C.),
			// the Geodens the special action of their tech tile; each takes it again in round 2
			var g = Start()
				.GiveTechnologyTile(Race.Geodens, (int)StandardTechnologyTileType.ActionGain4Power, advanced: false);
			TakeSpaceActions(g);
			g.Play(Race.Terrans, Pass(RoundBoosterType.PassPointsPerMineGainOre));
			g.Play(Race.Taklons, Pass(RoundBoosterType.TerraformActionGainCredits));
			g.Play(Race.Geodens, Pass(RoundBoosterType.BoostRangeGainPower));
			g.SkipToRound(2);

			var board = g.Game.BoardState.ResearchBoard;
			g.Expect("power action space free in round 2", true, board.PowerActions.Single(a => a.Type == PowerActionType.Gain7Credits).IsAvailable);
			g.Expect("Q.I.C. action space free in round 2", true, board.QicActions.Single(a => a.Type == QicActionType.GainPointsPerPlanetTypes).IsAvailable);
			TakeSpaceActions(g);
		}

		[Fact]
		[Trait("Rule", "TURN-12")]
		public void TheBoosterTakenAtPassingIsHeldAndPaysIncomeInTheNextRound()
		{
			// RB p.16-17: the booster taken at passing is the one held in the next round. The Terrans start with the booster
			// of 2 credits and a terraforming step, and pass for the booster of 2 credits and 1 Q.I.C. (RB p.23 boosters 4
			// and 2): round 2's income brings them 1 Q.I.C., which nothing else of theirs gives
			var g = RuleGame.Start(Race.Terrans, Race.Taklons, Race.Geodens)
				.SkipSetup(StartingHexes3P, new Dictionary<Race, RoundBoosterType>
				{
					[Race.Terrans] = RoundBoosterType.TerraformActionGainCredits,
					[Race.Taklons] = RoundBoosterType.GainOreGainKnowledge,
					[Race.Geodens] = RoundBoosterType.GainPowerTokensGainOre,
				});
			g.Play(Race.Terrans, Pass(RoundBoosterType.GainCreditsGainQic));
			var qic = g.Player(Race.Terrans).State.Resources.Qic;
			g.Play(Race.Taklons, Pass(RoundBoosterType.BoostRangeGainPower));
			g.Play(Race.Geodens, Pass(RoundBoosterType.PassPointsPerMineGainOre));

			g.SkipToRound(2);

			var terrans = g.Player(Race.Terrans).State;
			g.Expect("Terrans booster in round 2", RoundBoosterType.GainCreditsGainQic, terrans.RoundBooster.Id);
			g.Expect("Terrans Q.I.C. gained by round 2's income", 1, terrans.Resources.Qic - qic);
		}

		[Fact]
		[Trait("Rule", "TURN-13")]
		public void TheRoundScoringTileScoresOnlyInItsOwnRound()
		{
			// RB p.17: at clean-up the round's scoring tile is removed; RB p.24: the research tile gives 2 VP per step.
			// Round 1 scores research steps, round 2 terraforming steps: a research step scores 2 VP in round 1 and none in 2
			var g = Start()
				.EditGame(game =>
				{
					var tiles = game.BoardState.ScoringBoard.ScoringTiles;
					tiles.Single(t => t.RoundNumber == 1).Id = RoundScoringTileType.PointsPerResearchStep2;
					tiles.Single(t => t.RoundNumber == 2).Id = RoundScoringTileType.PointsPerTerraformingStep2;
				});
			var vp = g.Player(Race.Terrans).State.Points;
			TakeTurn(g, Race.Terrans);
			g.Expect("Terrans VP for a research step in round 1", 2, g.Player(Race.Terrans).State.Points - vp);
			g.Play(Race.Taklons, Pass(FreeBooster(g)));
			g.Play(Race.Geodens, Pass(FreeBooster(g)));
			g.Play(Race.Terrans, Pass(FreeBooster(g)));
			g.SkipToRound(2);
			EnoughKnowledge(g);
			g.Play(Race.Taklons, Pass(FreeBooster(g)));
			g.Play(Race.Geodens, Pass(FreeBooster(g)));
			vp = g.Player(Race.Terrans).State.Points;

			g.Play(Race.Terrans, Research);

			g.Expect("Terrans VP for a research step in round 2", 0, g.Player(Race.Terrans).State.Points - vp);
		}

		[Fact]
		[Trait("Rule", "TURN-14")]
		public void AfterTheSixthActionPhaseTheGameEndsWithoutAClean_up()
		{
			// RB p.17: round 6 has no clean-up, scoring follows; RB p.18: the game ends with the final scoring. The power
			// action the Terrans take in round 6 keeps its action token
			var g = Start().SkipToRound(GaiaProjectGame.LastRound);
			while (g.ActiveRace != Race.Terrans)
			{
				g.Play(g.ActiveRace, new PassAction());
			}
			g.Edit(Race.Terrans, state => state.Resources.Power.Bowl3 = 4);
			g.Play(Race.Terrans, new PowerAction { ActionId = PowerActionType.Gain7Credits });
			g.Play(Race.Terrans, new PassTurnAction());

			PassInTurnOrder(g);

			g.Expect("game ended", true, g.Game.Ended.HasValue);
			g.Expect("round when the game ended", 6, g.Game.Rounds.CurrentRound);
			g.Expect("power action space after the game", false,
				g.Game.BoardState.ResearchBoard.PowerActions.Single(a => a.Type == PowerActionType.Gain7Credits).IsAvailable);
		}

		private static readonly Dictionary<Race, string[]> StartingHexes3P = new()
		{
			[Race.Terrans] = new[] { "1-7", "3-16" },
			[Race.Taklons] = new[] { "1-6", "6-6" },
			[Race.Geodens] = new[] { "1-17", "2-1" },
		};

		private static ResearchTechnologyAction Research => new() { TrackId = ResearchTrackType.ArtificialIntelligence };

		/// <summary>The 3-player game in round 1's action phase, every race with knowledge for a few research steps.</summary>
		private static RuleGame Start()
		{
			var g = RuleGame.Start(Race.Terrans, Race.Taklons, Race.Geodens).SkipSetupWithDefaults();
			EnoughKnowledge(g);
			return g;
		}

		private static void EnoughKnowledge(RuleGame g)
		{
			foreach (var race in new[] { Race.Terrans, Race.Taklons, Race.Geodens })
			{
				g.Edit(race, state => state.Resources.Knowledge = 15);
			}
		}

		private static void TakeTurn(RuleGame g, Race race)
		{
			g.Play(race, Research);
			g.Play(race, new PassTurnAction());
		}

		private static void TakeSpaceActions(RuleGame g)
		{
			g.Edit(Race.Terrans, state => state.Resources.Power.Bowl3 = 4);
			g.Play(Race.Terrans, new PowerAction { ActionId = PowerActionType.Gain7Credits });
			g.Play(Race.Terrans, new PassTurnAction());
			g.Edit(Race.Taklons, state => state.Resources.Qic = 2);
			g.Play(Race.Taklons, new QicAction { ActionId = QicActionType.GainPointsPerPlanetTypes });
			g.Play(Race.Taklons, new PassTurnAction());
			g.Play(Race.Geodens, new UseTechnologyTileAction { TileId = (int)StandardTechnologyTileType.ActionGain4Power });
			g.Play(Race.Geodens, new PassTurnAction());
		}

		private static int AiLevel(RuleGame g, Race race)
		{
			return g.Player(race).State.ResearchAdvancements.Single(a => a.Track == ResearchTrackType.ArtificialIntelligence).Steps;
		}

		private static void PassInTurnOrder(RuleGame g)
		{
			var round = g.Game.Rounds.CurrentRound;
			while (!g.Game.Ended.HasValue && g.Game.Rounds.CurrentRound == round)
			{
				g.Play(g.ActiveRace, round == GaiaProjectGame.LastRound ? new PassAction() : Pass(FreeBooster(g)));
			}
		}
	}
}
