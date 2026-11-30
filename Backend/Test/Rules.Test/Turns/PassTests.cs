using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Board;
using GaiaProject.Engine.Model.Players;
using Rules.Test.Scenario;
using static Rules.Test.Scenario.RuleSteps;
using Xunit;

namespace Rules.Test.Turns
{
	/// <summary>
	/// Passing (RB p.16, p.23-24). A 2-player game on the 2-player introductory map, the Terrans first, the Geodens second.
	/// After the setup the Geodens hold the booster of 1 ore and 1 knowledge and the Terrans the booster of 2 power tokens
	/// and 1 ore; the boosters of 2 credits and 1 Q.I.C., of 2 credits and a terraforming step and the one that charges 2
	/// power are free.
	/// </summary>
	public class PassTests
	{
		[Fact]
		[Trait("Rule", "ACT-PASS-01")]
		public void AfterPassingThePlayerTakesNoMoreTurnsThatRound()
		{
			// RB p.16: after passing a player takes no more turns for the rest of the round
			var g = Start();

			g.Play(Race.Terrans, Pass(RoundBoosterType.GainCreditsGainQic));

			g.Expect("next to act", Race.Geodens, g.ActiveRace);
			TakeTurn(g, Race.Geodens);
			g.Expect("next to act after the Geodens' turn", Race.Geodens, g.ActiveRace);
			TakeTurn(g, Race.Geodens);
			g.Expect("next to act after another turn", Race.Geodens, g.ActiveRace);
		}

		[Fact]
		[Trait("Rule", "ACT-PASS-02")]
		public void APlayerCanTakeTheBoosterAnotherPlayerReturnedThisRound()
		{
			// RB p.16: on passing a player takes one of the available boosters, including one returned this round
			var g = Start();
			TakeTurn(g, Race.Terrans);
			g.Play(Race.Geodens, Pass(RoundBoosterType.GainCreditsGainQic));

			g.Play(Race.Terrans, Pass(RoundBoosterType.GainOreGainKnowledge));

			g.Expect("Terrans booster", RoundBoosterType.GainOreGainKnowledge, g.Player(Race.Terrans).State.RoundBooster.Id);
			g.Expect("holder of the booster on the board", g.Player(Race.Terrans).Id, Tile(g, RoundBoosterType.GainOreGainKnowledge).PlayerId);
		}

		[Fact]
		[Trait("Rule", "ACT-PASS-03")]
		public void ThePassingPlayerReturnsTheBoosterHeldForThePlayersWhoPassLater()
		{
			// RB p.16: after taking a new booster, the player returns the one held
			var g = Start();

			g.Play(Race.Terrans, Pass(RoundBoosterType.GainCreditsGainQic));

			g.Expect("returned booster taken", false, Tile(g, RoundBoosterType.GainPowerTokensGainOre).IsTaken);
			g.Play(Race.Geodens, Pass(RoundBoosterType.GainPowerTokensGainOre));
			g.Expect("Geodens booster", RoundBoosterType.GainPowerTokensGainOre, g.Player(Race.Geodens).State.RoundBooster.Id);
		}

		[Fact]
		[Trait("Rule", "ACT-PASS-04")]
		public void APlayerCannotTakeBackTheBoosterTheyReturn()
		{
			// RB p.16: a player cannot keep the booster held, so it is never the one taken
			var g = Start();

			g.Refuses(Race.Terrans, Pass(RoundBoosterType.GainPowerTokensGainOre));
		}

		[Fact]
		[Trait("Rule", "ACT-PASS-05")]
		public void InTheLastRoundPassingTakesNoNewBooster()
		{
			// RB p.16: in the final round no new booster is taken
			var g = Start().SkipToRound(GaiaProjectGame.LastRound);
			var race = g.ActiveRace;
			var free = g.Game.BoardState.RoundBoosters.AvailableRoundBooster.Where(b => !b.IsTaken).Select(b => b.Id).ToList();

			g.Play(race, new PassAction());

			var player = g.Player(race);
			g.Expect($"{race} passed", true, player.Actions.HasPassed);
			g.Expect($"{race} holds a booster that was free", false, player.State.RoundBooster != null && free.Contains(player.State.RoundBooster.Id));
			g.Expect($"boosters free before the pass now held by {race}", "",
				string.Join(",", g.Game.BoardState.RoundBoosters.AvailableRoundBooster.Where(b => free.Contains(b.Id) && b.PlayerId == player.Id).Select(b => b.Id)));
		}

		[Fact]
		[Trait("Rule", "ACT-PASS-06")]
		public void TheBoosterReturnedScoresItsPassEffect()
		{
			// RB p.16: a booster's pass effect triggers in the round it is returned; RB p.23 booster 6: 1 VP per mine on the
			// board. The Terrans have their 2 starting mines
			var g = StartWithMineBooster(RoundBoosterType.PassPointsPerMineGainOre);
			var vp = g.Player(Race.Terrans).State.Points;

			g.Play(Race.Terrans, Pass(RoundBoosterType.GainCreditsGainQic));

			g.Expect("Terrans VP for passing", 2, g.Player(Race.Terrans).State.Points - vp);
		}

		[Fact]
		[Trait("Rule", "ACT-PASS-06")]
		public void TheBoosterReturnedScoresItsPassEffectInTheLastRoundToo()
		{
			// RB p.16: in the final round no booster is taken, but the one returned still triggers; RB p.23 booster 6: 1 VP
			// per mine. Whoever plays first in round 6 holds it, with the 2 starting mines
			var g = StartWithMineBooster(RoundBoosterType.GainCreditsGainQic).SkipToRound(GaiaProjectGame.LastRound);
			var race = g.ActiveRace;
			HoldBooster(g, race, RoundBoosterType.PassPointsPerMineGainOre);
			var vp = g.Player(race).State.Points;

			g.Play(race, new PassAction());

			g.Expect($"{race} VP for passing", 2, g.Player(race).State.Points - vp);
		}

		[Fact]
		[Trait("Rule", "ACT-PASS-07")]
		public void TheAdvancedTilePassEffectScoresEachTimeThePlayerPasses()
		{
			// RB p.16: tech tiles with a pass effect trigger every time the player passes; RB p.24: 1 VP per planet type
			// colonized. The Terrans have Terra and, with a mine on the Swamp planet 4-12, Swamp: 2 VP a pass
			var g = Start()
				.EditGame(game => game.BoardState.ResearchBoard.Tracks[0].AdvancedTileType = AdvancedTechnologyTileType.Pass1PointsPerPlanetType)
				.GiveTechnologyTile(Race.Terrans, (int)StandardTechnologyTileType.Immediate7Points, advanced: false)
				.GiveTechnologyTile(Race.Terrans, (int)AdvancedTechnologyTileType.Pass1PointsPerPlanetType, advanced: true, StandardTechnologyTileType.Immediate7Points)
				.PlaceBuilding(Race.Terrans, "4-12", BuildingType.Mine);
			var vp = g.Player(Race.Terrans).State.Points;
			g.Play(Race.Terrans, Pass(RoundBoosterType.GainCreditsGainQic));
			g.Expect("Terrans VP for passing in round 1", 2, g.Player(Race.Terrans).State.Points - vp);
			g.Play(Race.Geodens, Pass(RoundBoosterType.TerraformActionGainCredits));
			g.SkipToRound(2);
			if (g.ActiveRace != Race.Terrans)
			{
				g.Play(g.ActiveRace, Pass(RoundBoosterType.GainPowerTokensGainOre));
			}
			vp = g.Player(Race.Terrans).State.Points;

			g.Play(Race.Terrans, Pass(RoundBoosterType.GainOreGainKnowledge));

			g.Expect("Terrans VP for passing in round 2", 2, g.Player(Race.Terrans).State.Points - vp);
		}

		[Fact]
		[Trait("Rule", "ACT-PASS-02")]
		public void BeforeRoundSixAPassMustTakeABooster()
		{
			// RB p.16: passing, the player takes one of the available boosters; only round 6 takes none
			var g = Start();

			g.Refuses(Race.Terrans, new PassAction(), "round booster");
		}

		private static RuleGame Start()
		{
			var g = RuleGame.Start(Race.Terrans, Race.Geodens).SkipSetupWithDefaults();
			g.Edit(Race.Geodens, state => state.Resources.Knowledge = 15);
			return g;
		}

		/// <summary>The 2-player game with the booster of 1 VP per mine in the place of the one that charges 2 power.</summary>
		private static RuleGame StartWithMineBooster(RoundBoosterType terransBooster)
		{
			return RuleGame.Start(Race.Terrans, Race.Geodens)
				.EditGame(game => game.BoardState.RoundBoosters.AvailableRoundBooster
					.Single(b => b.Id == RoundBoosterType.BoostRangeGainPower).Id = RoundBoosterType.PassPointsPerMineGainOre)
				.SkipSetup(
					new Dictionary<Race, string[]> { [Race.Terrans] = new[] { "1-7", "3-16" }, [Race.Geodens] = new[] { "1-17", "5outlined-16" } },
					new Dictionary<Race, RoundBoosterType> { [Race.Terrans] = terransBooster, [Race.Geodens] = RoundBoosterType.GainOreGainKnowledge });
		}

		/// <summary>Swaps boosters so that the race holds the one given, as the board and the player states record it.</summary>
		private static void HoldBooster(RuleGame g, Race race, RoundBoosterType booster)
		{
			g.EditGame(game =>
			{
				var player = game.Players.Single(p => p.RaceId == race);
				var tiles = game.BoardState.RoundBoosters.AvailableRoundBooster;
				var wanted = tiles.Single(t => t.Id == booster);
				var held = tiles.Single(t => t.Id == player.State.RoundBooster.Id);
				var other = game.Players.SingleOrDefault(p => p.Id == wanted.PlayerId);
				if (other != null)
				{
					other.State.RoundBooster = new RoundBooster { Id = held.Id };
				}
				held.PlayerId = other?.Id;
				wanted.PlayerId = player.Id;
				player.State.RoundBooster = new RoundBooster { Id = booster };
			});
		}

		private static void TakeTurn(RuleGame g, Race race)
		{
			g.Play(race, new ResearchTechnologyAction { TrackId = ResearchTrackType.ArtificialIntelligence });
			g.Play(race, new PassTurnAction());
		}

		private static RoundBoosters.RoundBoosterTile Tile(RuleGame g, RoundBoosterType booster)
		{
			return g.Game.BoardState.RoundBoosters.AvailableRoundBooster.Single(b => b.Id == booster);
		}
	}
}
