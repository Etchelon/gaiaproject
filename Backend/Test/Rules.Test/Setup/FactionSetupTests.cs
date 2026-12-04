using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Players;
using Rules.Test.Scenario;
using Xunit;

namespace Rules.Test.Setup
{
	/// <summary>
	/// Choosing a faction and what it starts with (RB p.6, p.19). The factions are chosen by playing, with free choice in
	/// turn order, so the starting state is the one the choice makes. The Terrans are the rulebook's example of a starting
	/// faction board; the Taklons the example of one with no starting research level.
	/// </summary>
	public class FactionSetupTests
	{
		[Fact]
		[Trait("Rule", "SETUP-15")]
		public void FactionsAreChosenOneAtATimeInTurnOrder()
		{
			// RB p.6, p.19: the first player chooses first, then each other player in turn order
			var g = FreeChoice(3);

			g.RefusesOutOfTurnAs("P2", new SelectRaceAction { Race = Race.Taklons });
			g.RefusesOutOfTurnAs("P3", new SelectRaceAction { Race = Race.Geodens });
			g.PlayAs("P1", new SelectRaceAction { Race = Race.Terrans });
			g.RefusesOutOfTurnAs("P3", new SelectRaceAction { Race = Race.Geodens });
			g.PlayAs("P2", new SelectRaceAction { Race = Race.Taklons });
			g.PlayAs("P3", new SelectRaceAction { Race = Race.Geodens });

			g.Expect("races in turn order", "Terrans,Taklons,Geodens", string.Join(",", g.Game.Players.OrderBy(p => p.TurnOrder).Select(p => p.RaceId)));
			g.Expect("setup step after the last choice", SetupSubPhase.InitialPlacement, g.Game.Setup.SubPhase);
		}

		[Fact]
		[Trait("Rule", "SETUP-16")]
		public void AFactionAlreadyInTheGameCannotBeChosenAgain()
		{
			// RB p.6: each player chooses one of the remaining factions
			var g = FreeChoice(2);
			g.PlayAs("P1", new SelectRaceAction { Race = Race.Terrans });

			g.RefusesAs("P2", new SelectRaceAction { Race = Race.Terrans });
		}

		[Fact]
		[Trait("Rule", "SETUP-16")]
		public void TheOtherFactionOfAChosenFactionBoardCannotBeChosen()
		{
			// RB p.2: seven double-sided faction boards; RB p.19: a player takes a board and plays either faction on it,
			// so the other faction of that board is out of the game. The Terrans and the Lantids share the blue board
			// (both have Terra as home planet type, RB p.20)
			var g = FreeChoice(2);
			g.PlayAs("P1", new SelectRaceAction { Race = Race.Terrans });

			g.RefusesAs("P2", new SelectRaceAction { Race = Race.Lantids });
		}

		[Fact]
		[Trait("Rule", "SETUP-17")]
		public void EveryPlayerStartsWithTenVictoryPoints()
		{
			// RB p.6: the VP marker starts on space 10
			var g = FreeChoice(2);
			g.PlayAs("P1", new SelectRaceAction { Race = Race.Terrans });
			g.PlayAs("P2", new SelectRaceAction { Race = Race.Taklons });

			g.Expect("Terrans VP", 10, g.Player(Race.Terrans).State.Points);
			g.Expect("Taklons VP", 10, g.Player(Race.Taklons).State.Points);
		}

		[Fact]
		[Trait("Rule", "SETUP-17")]
		public void EveryPlayerOfACreatedGameStartsWithTenVictoryPoints()
		{
			// RB p.6: the VP marker starts on space 10, whichever faction a player is dealt
			var g = RuleGame.Create(4, new GameOptions { GameName = "Ten VP", FactionSelectionMode = RaceSelectionMode.Random });

			foreach (var player in g.Game.Players)
			{
				g.Expect($"{player.RaceId} VP", 10, player.State.Points);
			}
		}

		[Fact]
		[Trait("Rule", "SETUP-18")]
		public void APlayerStartsAtLevelZeroOfEveryResearchArea()
		{
			// RB p.6: a player token on level 0 of each research area; the Taklons' board shows no level 1
			var (g, state) = ChooseFirst(Race.Taklons);

			foreach (var advancement in state.ResearchAdvancements)
			{
				g.Expect($"Taklons level in {advancement.Track}", 0, advancement.Steps);
			}
			g.Expect("research areas", 6, state.ResearchAdvancements.Count);
		}

		[Fact]
		[Trait("Rule", "SETUP-19")]
		[Trait("Rule", "RACE-TERRANS-03")]
		public void AFactionBoardShowingLevelOneStartsOneLevelUp()
		{
			// RB p.6: the Terrans' board shows level 1 of Gaia Project, so they start there and at level 0 elsewhere
			var (g, state) = ChooseFirst(Race.Terrans);

			foreach (var advancement in state.ResearchAdvancements)
			{
				g.Expect($"Terrans level in {advancement.Track}", advancement.Track == ResearchTrackType.Gaiaformation ? 1 : 0, advancement.Steps);
			}
		}

		[Fact]
		[Trait("Rule", "SETUP-20")]
		[Trait("Rule", "RACE-TERRANS-03")]
		public void AStartingLevelWithAOneTimeBonusGivesItAtSetup()
		{
			// RB p.6: level 1 of Gaia Project gives a Gaiaformer, so the Terrans start with one
			var (g, state) = ChooseFirst(Race.Terrans);

			g.Expect("Terrans Gaiaformers available", 1, state.Gaiaformers.Count(gf => gf.Available));
		}

		[Fact]
		[Trait("Rule", "SETUP-21")]
		public void AStartingLevelOfEconomyGivesNoResourcesAtSetup()
		{
			// RB p.6: the level 1 bonuses of Economy and Science are income, not gained at setup. The Hadsch Hallas' board shows
			// level 1 of Economy, whose income is 2 credits and 1 power charged (RB p.22), and 15 credits and 2 power tokens in
			// area I and 4 in area II: they start with exactly those
			var (g, state) = ChooseFirst(Race.HadschHallas);

			g.Expect("Hadsch Hallas level in Economy", 1, state.ResearchAdvancements.Single(a => a.Track == ResearchTrackType.Economy).Steps);
			g.Expect("Hadsch Hallas credits", 15, state.Resources.Credits);
			g.Expect("Hadsch Hallas tokens in area I", 2, state.Resources.Power.Bowl1);
			g.Expect("Hadsch Hallas tokens in area II", 4, state.Resources.Power.Bowl2);
			g.Expect("Hadsch Hallas tokens in area III", 0, state.Resources.Power.Bowl3);
		}

		[Fact]
		[Trait("Rule", "SETUP-22")]
		[Trait("Rule", "RACE-TERRANS-01")]
		public void APlayerStartsWithTheOreKnowledgeAndCreditsOfTheFactionBoard()
		{
			// RB p.6: the Terrans start with 4 ore, 3 knowledge and 15 credits
			var (g, state) = ChooseFirst(Race.Terrans);

			g.Expect("Terrans ore", 4, state.Resources.Ores);
			g.Expect("Terrans knowledge", 3, state.Resources.Knowledge);
			g.Expect("Terrans credits", 15, state.Resources.Credits);
		}

		[Fact]
		[Trait("Rule", "SETUP-23")]
		public void APlayerStartsWithTheQicShownBelowTheFactionName()
		{
			// RB p.6: the Terrans' faction board pictured there shows one Q.I.C. below the name
			var (g, state) = ChooseFirst(Race.Terrans);

			g.Expect("Terrans Q.I.C.", 1, state.Resources.Qic);
		}

		[Fact]
		[Trait("Rule", "SETUP-24")]
		[Trait("Rule", "RACE-TERRANS-02")]
		public void APlayerStartsWithThePowerTokensShownInEachArea()
		{
			// RB p.6: the Terrans place 4 power tokens in area I and 4 in area II
			var (g, state) = ChooseFirst(Race.Terrans);

			g.Expect("Terrans tokens in area I", 4, state.Resources.Power.Bowl1);
			g.Expect("Terrans tokens in area II", 4, state.Resources.Power.Bowl2);
			g.Expect("Terrans tokens in area III", 0, state.Resources.Power.Bowl3);
			g.Expect("Terrans tokens in the Gaia area", 0, state.Resources.Power.GaiaArea);
		}

		[Fact]
		[Trait("Rule", "SETUP-25")]
		public void GaiaformersStartSetAside()
		{
			// RB p.6: the three Gaiaformers go next to the faction board, and only a level 1 bonus puts one on it;
			// the Taklons start at level 0 everywhere
			var (g, state) = ChooseFirst(Race.Taklons);

			g.Expect("Taklons Gaiaformers", 3, state.Gaiaformers.Count);
			g.Expect("Taklons Gaiaformers available", 0, state.Gaiaformers.Count(gf => gf.Available || gf.Unlocked));
		}

		[Fact]
		[Trait("Rule", "SETUP-34")]
		public void ThePlayerWhoChoseTheFirstFactionStartsRoundOne()
		{
			// RB p.4: the first player takes the first player marker; RB p.6: the first player chooses a faction first
			var g = FreeChoice(2);
			g.PlayAs("P1", new SelectRaceAction { Race = Race.Taklons });
			g.PlayAs("P2", new SelectRaceAction { Race = Race.Terrans });

			g.SkipSetupWithDefaults();

			g.Expect("first player of round 1", Race.Taklons, g.ActiveRace);
		}

		[Fact]
		[Trait("Rule", "SETUP-16")]
		public void AFactionPickedForTheAuctionCannotBePickedAgain()
		{
			// RB p.6: one faction per player; in an auction the picks wait in the auction, their players have no faction yet
			var g = AuctionPicks();
			g.PlayAs("P1", new SelectRaceAction { Race = Race.Terrans });

			var refusal = g.RefusesAs("P2", new SelectRaceAction { Race = Race.Terrans }, "already picked this race");

			g.Expect("refused without an exception", true, refusal.Clean);
		}

		[Fact]
		[Trait("Rule", "SETUP-16")]
		public void TheOtherFactionOfAnAuctionedBoardCannotBePicked()
		{
			// RB p.19, RB p.20: the Terrans and the Lantids share the blue board
			var g = AuctionPicks();
			g.PlayAs("P1", new SelectRaceAction { Race = Race.Terrans });

			var refusal = g.RefusesAs("P2", new SelectRaceAction { Race = Race.Lantids }, "other faction of this faction board");

			g.Expect("refused without an exception", true, refusal.Clean);
		}

		private static RuleGame AuctionPicks()
		{
			return RuleGame.StartWithoutRaces(2, new GameOptions { GameName = "Auction", FactionSelectionMode = RaceSelectionMode.TurnOrder, Auction = true });
		}

		private static RuleGame FreeChoice(int players)
		{
			return RuleGame.StartWithoutRaces(players, new GameOptions { GameName = "Factions", FactionSelectionMode = RaceSelectionMode.TurnOrder });
		}

		private static (RuleGame Game, PlayerState State) ChooseFirst(Race race)
		{
			var g = FreeChoice(2);
			g.PlayAs("P1", new SelectRaceAction { Race = race });
			return (g, g.Player(race).State);
		}
	}
}
