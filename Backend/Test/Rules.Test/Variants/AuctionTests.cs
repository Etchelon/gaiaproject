using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using Rules.Test.Scenario;
using Xunit;

namespace Rules.Test.Variants
{
	/// <summary>
	/// The auction of races (game option; README). Where the races are drawn at random, the tests set which ones were drawn,
	/// so that the moves can name them; the order of the drawn races is their turn order.
	/// </summary>
	public class AuctionTests
	{
		[Fact]
		[Trait("Rule", "VAR-06")]
		public void EachRaceGoesToThePlayerWithTheHighestBid()
		{
			// Game option: players bid VP for the races and the highest bid takes the race; an outbid player bids again
			var g = RandomAuction(Race.Terrans, Race.Taklons);

			g.PlayAs("P1", new BidForRaceAction { Race = Race.Terrans, Points = 1 });
			g.PlayAs("P2", new BidForRaceAction { Race = Race.Terrans, Points = 2 });
			g.Expect("player bidding after being outbid", "P1", g.Game.ActivePlayerId);
			g.PlayAs("P1", new BidForRaceAction { Race = Race.Taklons, Points = 0 });

			g.Expect("race of P2, the highest bidder for the Terrans", Race.Terrans, g.PlayerById("P2").RaceId);
			g.Expect("race of P1", Race.Taklons, g.PlayerById("P1").RaceId);
			g.Expect("setup step after the auction", SetupSubPhase.InitialPlacement, g.Game.Setup.SubPhase);
		}

		[Fact]
		[Trait("Rule", "VAR-06")]
		[Trait("Status", "KnownBug")]
		public void ABidNotHigherThanTheCurrentOneCannotTakeTheRace()
		{
			// Game option: a race goes to the highest bid, so a lower bid cannot take it from the current bidder
			var g = RandomAuction(Race.Terrans, Race.Taklons);
			g.PlayAs("P1", new BidForRaceAction { Race = Race.Terrans, Points = 3 });

			g.RefusesAs("P2", new BidForRaceAction { Race = Race.Terrans, Points = 1 });
		}

		[Fact]
		[Trait("Rule", "VAR-07")]
		public void RacesForTheAuctionCanBeDrawnAtRandom()
		{
			// README: the races up for auction are drawn at random, one per player, from different faction boards (RB p.2)
			var g = RuleGame.StartWithoutRaces(3, new GameOptions { GameName = "Auction", FactionSelectionMode = RaceSelectionMode.Random, Auction = true });
			var races = g.Game.Setup.AuctionState.AvailableRaces;

			g.Expect("setup step", SetupSubPhase.Auction, g.Game.Setup.SubPhase);
			g.Expect("races up for auction", 3, races.Count);
			g.Expect("faction boards up for auction", 3, races.Select(FactionBoards.HomePlanet).Distinct().Count());
			g.Expect("first to bid", "P1", g.Game.ActivePlayerId);
		}

		[Fact]
		[Trait("Rule", "VAR-07")]
		public void RacesForTheAuctionCanBeChosenByThePlayers()
		{
			// README: the races up for auction are chosen by the players, in turn order, before anyone bids
			var g = RuleGame.StartWithoutRaces(2, new GameOptions { GameName = "Auction", FactionSelectionMode = RaceSelectionMode.TurnOrder, Auction = true });

			g.PlayAs("P1", new SelectRaceAction { Race = Race.Nevlas });
			g.PlayAs("P2", new SelectRaceAction { Race = Race.Firaks });

			g.Expect("races up for auction", "Nevlas,Firaks", string.Join(",", g.Game.Setup.AuctionState.AvailableRaces));
			g.Expect("players with a race before the auction", 0, g.Game.Players.Count(p => p.RaceId.HasValue));
			g.Expect("setup step", SetupSubPhase.Auction, g.Game.Setup.SubPhase);
			g.Expect("first to bid", "P1", g.Game.ActivePlayerId);
		}

		[Fact]
		[Trait("Rule", "VAR-08")]
		public void TheWinningBidIsTakenOffThePlayersVictoryPoints()
		{
			// Game option: the VP bid for a race are paid. Two games with the same moves but the Terrans' price: the one
			// who paid 5 more ends with 5 VP less, the other player's VP are the same
			var free = FinalVp(terransBid: 0);
			var paid = FinalVp(terransBid: 5);

			Assert.Equal(5, free.Terrans - paid.Terrans);
			Assert.Equal(free.Taklons, paid.Taklons);
		}

		[Fact]
		[Trait("Rule", "VAR-09")]
		public void TheWinnerOfARacePlaysInThatRacesPlaceInTheTurnOrder()
		{
			// Game option: the races up for auction are in turn order, and whoever wins a race plays in its place. P2 wins
			// the Terrans, first in the order, and P1 the Taklons
			var g = RandomAuction(Race.Terrans, Race.Taklons);
			g.PlayAs("P1", new BidForRaceAction { Race = Race.Taklons, Points = 2 });
			g.PlayAs("P2", new BidForRaceAction { Race = Race.Terrans, Points = 0 });

			g.Expect("turn order of P2 (Terrans)", 1, g.PlayerById("P2").TurnOrder);
			g.Expect("turn order of P1 (Taklons)", 2, g.PlayerById("P1").TurnOrder);
			g.Expect("first to place a mine", Race.Terrans, g.ActiveRace);
			g.SkipSetupWithDefaults();
			g.Expect("first player of round 1", Race.Terrans, g.ActiveRace);
		}

		[Fact]
		[Trait("Rule", "VAR-07")]
		public void OnlyTheRacesUpForAuctionCanBeBidFor()
		{
			// README: the bids are for the races put up for auction. The Terrans and the Taklons are; the Nevlas are not
			var g = RandomAuction(Race.Terrans, Race.Taklons);

			g.RefusesAs("P1", new BidForRaceAction { Race = Race.Nevlas, Points = 0 }, "not in game");
		}

		private static RuleGame RandomAuction(params Race[] drawn)
		{
			return RuleGame.StartWithoutRaces(drawn.Length, new GameOptions { GameName = "Auction", FactionSelectionMode = RaceSelectionMode.Random, Auction = true })
				.EditGame(game => game.Setup.AuctionState.AvailableRaces = new List<Race>(drawn));
		}

		private static (int Terrans, int Taklons) FinalVp(int terransBid)
		{
			var g = RandomAuction(Race.Terrans, Race.Taklons);
			g.PlayAs("P1", new BidForRaceAction { Race = Race.Terrans, Points = terransBid });
			g.PlayAs("P2", new BidForRaceAction { Race = Race.Taklons, Points = 0 });
			g.SkipSetupWithDefaults().SkipToGameEnd();
			return (g.Player(Race.Terrans).State.Points, g.Player(Race.Taklons).State.Points);
		}
	}
}
