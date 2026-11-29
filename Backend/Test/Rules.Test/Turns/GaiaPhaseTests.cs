using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using Rules.Test.Scenario;
using Xunit;

namespace Rules.Test.Turns
{
	/// <summary>
	/// Phase II, Gaia (RB p.10, p.12). A 2-player game on the 2-player introductory map. The Terrans start their Gaia project
	/// on the Transdim planet 1-10, next to their starting mine on 1-7: they start at level 1 of the Gaia Project area with
	/// one Gaiaformer (RB p.6), so the project costs 6 power (RB p.12, FAQ errata to page 12).
	/// </summary>
	public class GaiaPhaseTests
	{
		private const string Transdim = "1-10";

		[Fact]
		[Trait("Rule", "GAIAPHASE-01")]
		public void TokensInTheGaiaAreaMoveToAreaI()
		{
			// RB p.10: in the Gaia phase the tokens of the Gaia area move to area I (the Terrans' exception aside). The Hadsch
			// Hallas have 3 tokens there and none in areas I and II, so no power charge of their income can move a token
			var g = RuleGame.Start(Race.HadschHallas, Race.Terrans).SkipSetupWithDefaults()
				.Edit(Race.HadschHallas, state =>
				{
					state.Resources.Power.Bowl1 = 0;
					state.Resources.Power.Bowl2 = 0;
					state.Resources.Power.Bowl3 = 4;
					state.Resources.Power.GaiaArea = 3;
				});
			g.Play(Race.HadschHallas, Pass(RoundBoosterType.GainCreditsGainQic));
			g.Play(Race.Terrans, Pass(RoundBoosterType.TerraformActionGainCredits));

			g.SkipToRound(2);

			var power = g.Player(Race.HadschHallas).State.Resources.Power;
			g.Expect("Hadsch Hallas tokens in the Gaia area", 0, power.GaiaArea);
			g.Expect("Hadsch Hallas tokens in area I", 3, power.Bowl1);
			g.Expect("Hadsch Hallas tokens in area II", 0, power.Bowl2);
			g.Expect("Hadsch Hallas tokens in area III", 4, power.Bowl3);
		}

		[Fact]
		[Trait("Rule", "GAIAPHASE-02")]
		public void AGaiaformerOnATransdimPlanetTurnsItIntoAGaiaPlanet()
		{
			// RB p.10: in the Gaia phase the Transdim planet with a Gaiaformer becomes a Gaia planet
			var g = WithGaiaProject();
			g.Expect("planet in round 1", PlanetType.Transdim, g.Hex(Transdim).ActualPlanetType);

			PassToRound2(g);

			g.Expect("planet after the Gaia phase", PlanetType.Gaia, g.Hex(Transdim).ActualPlanetType);
		}

		[Fact]
		[Trait("Rule", "GAIAPHASE-03")]
		public void TheGaiaformerStaysUntilItsOwnerBuildsAMineThere()
		{
			// RB p.10, p.12: the Gaiaformer stays on the Gaia planet until its owner builds a mine there, then returns to the
			// faction board
			var g = WithGaiaProject();
			PassToRound2(g);
			g.Expect("structure on the planet after the Gaia phase", BuildingType.Gaiaformer, g.Hex(Transdim).Buildings.Single().Type);
			g.Expect("Terrans Gaiaformers free after the Gaia phase", 0, g.Player(Race.Terrans).State.Gaiaformers.Count(gf => gf.Unlocked && gf.Available));

			BuildMineOnTheGaiaPlanet(g);

			g.Expect("structure on the planet after the mine", BuildingType.Mine, g.Hex(Transdim).Buildings.Single().Type);
			g.Expect("Terrans Gaiaformers free after the mine", 1, g.Player(Race.Terrans).State.Gaiaformers.Count(gf => gf.Unlocked && gf.Available));
		}

		[Fact]
		[Trait("Rule", "GAIAPHASE-04")]
		public void AGaiaPlanetMadeByAGaiaProjectScoresLikeAPrintedOne()
		{
			// RB p.10: from the Gaia phase on the planet counts as a Gaia planet; RB p.24: the round tile gives 3 VP for a mine
			// built on a Gaia planet. Round 2 has that tile
			var g = WithGaiaProject()
				.EditGame(game => game.BoardState.ScoringBoard.ScoringTiles.Single(t => t.RoundNumber == 2).Id = RoundScoringTileType.PointsPerGaiaPlanet3);
			PassToRound2(g);
			var vp = g.Player(Race.Terrans).State.Points;

			BuildMineOnTheGaiaPlanet(g);

			g.Expect("Terrans VP for the mine", 3, g.Player(Race.Terrans).State.Points - vp);
		}

		[Fact]
		[Trait("Rule", "GAIAPHASE-05")]
		public void AGaiaProjectStartedInTheLastRoundIsNeverCompleted()
		{
			// RB p.12: Gaia projects complete in the next round's Gaia phase, so one started in round 6 never does
			var g = RuleGame.Start(Race.Terrans, Race.HadschHallas).SkipSetupWithDefaults().SkipToRound(GaiaProjectGame.LastRound);
			if (g.ActiveRace != Race.Terrans)
			{
				g.Play(g.ActiveRace, new PassAction());
			}
			g.Play(Race.Terrans, new StartGaiaProjectAction { HexId = Transdim });
			g.Play(Race.Terrans, new PassTurnAction());

			while (!g.Game.Ended.HasValue)
			{
				g.Play(g.ActiveRace, new PassAction());
			}

			g.Expect("planet at the end of the game", PlanetType.Transdim, g.Hex(Transdim).ActualPlanetType);
		}

		/// <summary>Round 1 of Terrans and Hadsch Hallas, the Terrans having started their Gaia project on 1-10.</summary>
		private static RuleGame WithGaiaProject()
		{
			var g = RuleGame.Start(Race.Terrans, Race.HadschHallas).SkipSetupWithDefaults();
			g.Play(Race.Terrans, new StartGaiaProjectAction { HexId = Transdim });
			g.Play(Race.Terrans, new PassTurnAction());
			return g;
		}

		/// <summary>The Hadsch Hallas pass first, so they play first in round 2 and pass again.</summary>
		private static void PassToRound2(RuleGame g)
		{
			g.Play(Race.HadschHallas, Pass(RoundBoosterType.GainCreditsGainQic));
			g.Play(Race.Terrans, Pass(RoundBoosterType.TerraformActionGainCredits));
			g.SkipToRound(2);
		}

		private static void BuildMineOnTheGaiaPlanet(RuleGame g)
		{
			g.Play(Race.HadschHallas, Pass(RoundBoosterType.GainOreGainKnowledge));
			g.Edit(Race.Terrans, state =>
			{
				state.Resources.Ores = 10;
				state.Resources.Credits = 20;
				state.Resources.Qic = 1;
			});
			g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = Transdim });
		}

		private static PassAction Pass(RoundBoosterType booster) => new() { SelectedRoundBooster = booster };
	}
}
