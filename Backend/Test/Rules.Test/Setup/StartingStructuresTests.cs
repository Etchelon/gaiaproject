using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using Rules.Test.Scenario;
using Xunit;

namespace Rules.Test.Setup
{
	/// <summary>
	/// Placing the first structures, choosing the first round booster and the neutral player (RB p.7, p.19). Hex ids are of
	/// the first-game boards; each mine goes on a planet of the faction's home type.
	/// </summary>
	public class StartingStructuresTests
	{
		[Fact]
		[Trait("Rule", "SETUP-26")]
		public void FirstMinesArePlacedInTurnOrder()
		{
			// RB p.19: starting from the first player, in turn order, each player places one mine on a home planet
			var g = RuleGame.Start(Race.Terrans, Race.Taklons, Race.Geodens);

			g.Expect("first to place", Race.Terrans, g.ActiveRace);
			g.Play(Race.Terrans, Mine("1-7"));
			g.Expect("second to place", Race.Taklons, g.ActiveRace);
			g.Play(Race.Taklons, Mine("1-6"));
			g.Expect("third to place", Race.Geodens, g.ActiveRace);
		}

		[Fact]
		[Trait("Rule", "SETUP-26")]
		public void AStartingMineCannotGoOnAnEmptySpace()
		{
			// RB p.19: a starting mine goes on a planet of the home type. The empty space 1-4, next to 1-7, is refused
			var g = RuleGame.Start(Race.Terrans, Race.Taklons);

			g.Refuses(Race.Terrans, Mine("1-4"), "empty space");
		}

		[Fact]
		[Trait("Rule", "SETUP-27")]
		public void SecondMinesArePlacedInReverseTurnOrderOnAnotherPlanet()
		{
			// RB p.19: then, from the last player in reverse turn order, each player places a second mine on a different
			// home planet
			var g = RuleGame.Start(Race.Terrans, Race.Taklons, Race.Geodens);
			g.Play(Race.Terrans, Mine("1-7"));
			g.Play(Race.Taklons, Mine("1-6"));
			g.Play(Race.Geodens, Mine("1-17"));

			g.Expect("first to place a second mine", Race.Geodens, g.ActiveRace);
			g.Refuses(Race.Geodens, Mine("1-17"));
			g.Play(Race.Geodens, Mine("2-1"));
			g.Expect("second to place a second mine", Race.Taklons, g.ActiveRace);
			g.Play(Race.Taklons, Mine("6-6"));
			g.Expect("third to place a second mine", Race.Terrans, g.ActiveRace);
			g.Play(Race.Terrans, Mine("3-16"));
			g.Expect("Terrans mines", 2, g.Player(Race.Terrans).State.Buildings.Mines);
		}

		[Fact]
		[Trait("Rule", "SETUP-28")]
		public void StartingMinesCostNothingAndComeFromTheFactionBoard()
		{
			// RB p.19: starting mines are placed for free, taken from the faction board like built mines
			var g = RuleGame.Start(Race.Terrans, Race.Taklons);
			var before = g.Player(Race.Terrans).State.Resources;

			g.Play(Race.Terrans, Mine("1-7"));

			var after = g.Player(Race.Terrans).State;
			g.Expect("Terrans ore spent", 0, before.Ores - after.Resources.Ores);
			g.Expect("Terrans credits spent", 0, before.Credits - after.Resources.Credits);
			g.Expect("Terrans knowledge spent", 0, before.Knowledge - after.Resources.Knowledge);
			g.Expect("Terrans Q.I.C. spent", 0, before.Qic - after.Resources.Qic);
			g.Expect("Terrans mines off the faction board", 1, after.Buildings.Mines);
			g.Expect("structure on 1-7", BuildingType.Mine, g.Hex("1-7").Buildings.Single().Type);
		}

		[Fact]
		[Trait("Rule", "SETUP-29")]
		public void StartingMinesGiveNoPowerOffer()
		{
			// RB p.19: players do not charge power for the mines their opponents place during setup. 4-12 touches 4-15
			var g = RuleGame.Start(Race.Terrans, Race.Taklons);
			g.Play(Race.Terrans, Mine("4-15"));
			var power = g.Player(Race.Terrans).State.Resources.Power;

			g.Play(Race.Taklons, Mine("4-12"));

			var terrans = g.Player(Race.Terrans);
			g.Expect("Terrans decision after the Taklons' mine", null, terrans.Actions.PendingDecision?.Type);
			g.Expect("Terrans tokens in area I", power.Bowl1, terrans.State.Resources.Power.Bowl1);
			g.Expect("Terrans tokens in area II", power.Bowl2, terrans.State.Resources.Power.Bowl2);
			g.Expect("Terrans tokens in area III", power.Bowl3, terrans.State.Resources.Power.Bowl3);
		}

		[Fact]
		[Trait("Rule", "SETUP-31")]
		public void FirstRoundBoostersAreChosenInReverseTurnOrder()
		{
			// RB p.7: starting with the last player, counterclockwise, each player chooses a round booster
			var g = PlaceStartingMines3P();
			var boosters = g.Game.BoardState.RoundBoosters.AvailableRoundBooster.Select(b => b.Id).ToList();

			g.Expect("first to choose a booster", Race.Geodens, g.ActiveRace);
			g.Play(Race.Geodens, new SelectStartingRoundBoosterAction { Booster = boosters[0] });
			g.Expect("second to choose a booster", Race.Taklons, g.ActiveRace);
			g.Play(Race.Taklons, new SelectStartingRoundBoosterAction { Booster = boosters[1] });
			g.Expect("third to choose a booster", Race.Terrans, g.ActiveRace);
			g.Play(Race.Terrans, new SelectStartingRoundBoosterAction { Booster = boosters[2] });

			g.Expect("phase after the last booster", GamePhase.Rounds, g.Game.CurrentPhaseId);
			g.Expect("Geodens booster", boosters[0], g.Player(Race.Geodens).State.RoundBooster.Id);
		}

		[Fact]
		[Trait("Rule", "SETUP-32")]
		public void BoostersNobodyChoseStayAvailableInRoundOne()
		{
			// RB p.7: the round boosters not chosen stay next to the board for the first round: a player who passes in
			// round 1 can take one
			var g = RuleGame.Start(Race.Terrans, Race.Taklons);
			g.Play(Race.Terrans, Mine("1-7"));
			g.Play(Race.Taklons, Mine("1-6"));
			g.Play(Race.Taklons, Mine("2-11"));
			g.Play(Race.Terrans, Mine("3-16"));
			var boosters = g.Game.BoardState.RoundBoosters.AvailableRoundBooster.Select(b => b.Id).ToList();
			g.Play(Race.Taklons, new SelectStartingRoundBoosterAction { Booster = boosters[0] });
			g.Play(Race.Terrans, new SelectStartingRoundBoosterAction { Booster = boosters[1] });
			g.SkipToRound(1);

			var unchosen = g.Game.BoardState.RoundBoosters.AvailableRoundBooster.Where(b => !b.IsTaken).Select(b => b.Id).ToList();
			g.Expect("round boosters nobody chose", string.Join(",", boosters.Skip(2)), string.Join(",", unchosen));
			g.Play(Race.Terrans, new PassAction { SelectedRoundBooster = boosters[4] });
			g.Expect("Terrans booster after passing", boosters[4], g.Player(Race.Terrans).State.RoundBooster.Id);
		}

		[Fact]
		[Trait("Rule", "SETUP-33")]
		public void TwoPlayerGameHasANeutralPlayerOnSpaceEightOfTheSatellitesTrack()
		{
			// RB p.7: with 2 players a neutral satellite sits on each final scoring track at the space printed on the tile,
			// space 8 for the satellites tile; RB p.18: 18, 12 and 6 VP for the first three ranks, tied ranks share them.
			// The Taklons build no satellite. Terrans with 7 satellites rank behind the neutral player (12 VP), with 8 tie
			// with it for first and second (15 VP), with 9 rank first (18 VP): each satellite more is 3 VP more
			var races = new[] { Race.Terrans, Race.Taklons };
			var vp7 = TerransFinalVp(races, satellites: 7);
			var vp8 = TerransFinalVp(races, satellites: 8);
			var vp9 = TerransFinalVp(races, satellites: 9);

			Assert.Equal(3, vp8 - vp7);
			Assert.Equal(3, vp9 - vp8);
		}

		[Fact]
		[Trait("Rule", "SETUP-35")]
		[Trait("Status", "KnownBug")]
		public void ThreePlayerGameHasNoNeutralPlayer()
		{
			// RB p.7: the neutral player is added only with 1 or 2 players; RB p.18: the first rank scores 18 VP. With 3
			// players and no other satellites the Terrans rank first with 7, 8 or 9 satellites alike
			var races = new[] { Race.Terrans, Race.Taklons, Race.Geodens };
			var vp7 = TerransFinalVp(races, satellites: 7);
			var vp8 = TerransFinalVp(races, satellites: 8);
			var vp9 = TerransFinalVp(races, satellites: 9);

			Assert.Equal(0, vp8 - vp7);
			Assert.Equal(0, vp9 - vp8);
		}

		private static int TerransFinalVp(Race[] races, int satellites)
		{
			var g = RuleGame.Start(races)
				// Nobody colonizes a Gaia planet: the second track scores the same in every game
				.EditGame(game =>
				{
					game.BoardState.ScoringBoard.FinalScoring1.Id = FinalScoringTileType.Satellites;
					game.BoardState.ScoringBoard.FinalScoring2.Id = FinalScoringTileType.GaiaPlanets;
				})
				.SkipSetupWithDefaults()
				.SkipToRound(GaiaProjectGame.LastRound)
				.Edit(Race.Terrans, state => state.Buildings.Satellites = satellites)
				.SkipToGameEnd();
			return g.Player(Race.Terrans).State.Points;
		}

		[Fact]
		[Trait("Rule", "SETUP-31")]
		public void ARoundBoosterAlreadyChosenCannotBeChosenAgain()
		{
			// RB p.7: each player chooses one of the boosters; the Geodens' choice is no longer there for the Taklons
			var g = PlaceStartingMines3P();
			var first = g.Game.BoardState.RoundBoosters.AvailableRoundBooster.First().Id;
			g.Play(Race.Geodens, new SelectStartingRoundBoosterAction { Booster = first });

			g.Refuses(Race.Taklons, new SelectStartingRoundBoosterAction { Booster = first }, "already taken");
		}

		private static RuleGame PlaceStartingMines3P()
		{
			var g = RuleGame.Start(Race.Terrans, Race.Taklons, Race.Geodens);
			g.Play(Race.Terrans, Mine("1-7"));
			g.Play(Race.Taklons, Mine("1-6"));
			g.Play(Race.Geodens, Mine("1-17"));
			g.Play(Race.Geodens, Mine("2-1"));
			g.Play(Race.Taklons, Mine("6-6"));
			g.Play(Race.Terrans, Mine("3-16"));
			return g;
		}

		private static PlaceInitialStructureAction Mine(string hexId) => new() { TargetHexId = hexId };
	}
}
