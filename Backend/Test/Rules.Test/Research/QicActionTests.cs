using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Players;
using Rules.Test.Scenario;
using static Rules.Test.Scenario.RuleSteps;
using Xunit;

namespace Rules.Test.Research
{
	/// <summary>
	/// Q.I.C. actions (RB p.15, p.23). The game of ResearchSteps. Planets: the Ice planet 3-12 and the Oxide planet 4-4; the
	/// Gaia planet 3-6; the Transdim planet 1-10 next to the Terrans' 1-7.
	/// </summary>
	public class QicActionTests
	{
		[Fact]
		[Trait("Rule", "ACT-POWERQIC-01")]
		public void AQicActionTakenIsRefusedToEveryoneForTheRestOfTheRound()
		{
			// RB p.15, p.23: each Q.I.C. action once per round, whoever took it
			var g = ResearchSteps.Start()
				.Edit(Race.Terrans, state => state.Resources.Qic = 2)
				.Edit(Race.Taklons, state => state.Resources.Qic = 2);
			g.Play(Race.Terrans, new QicAction { ActionId = QicActionType.GainPointsPerPlanetTypes });
			g.Play(Race.Terrans, new PassTurnAction());

			g.Refuses(Race.Taklons, new QicAction { ActionId = QicActionType.GainPointsPerPlanetTypes }, "not available");
		}

		[Fact]
		[Trait("Rule", "ACT-POWERQIC-02")]
		public void AQicActionIsPaidInQic()
		{
			// RB p.15: a Q.I.C. action spends its Q.I.C.; the one for planet types costs 2 (RB p.23)
			var g = ResearchSteps.Start().Edit(Race.Terrans, state => state.Resources.Qic = 3);

			g.Play(Race.Terrans, new QicAction { ActionId = QicActionType.GainPointsPerPlanetTypes });

			g.Expect("Terrans Q.I.C. left", 1, g.Player(Race.Terrans).State.Resources.Qic);
		}

		[Fact]
		[Trait("Rule", "ACT-POWERQIC-14")]
		public void FourQicGainATechTileByTheNormalRules()
		{
			// RB p.23: 4 Q.I.C., a tech tile by the rules of RB p.13: the standard tile below Navigation, with its step there
			var g = ResearchSteps.Start().Edit(Race.Terrans, state => state.Resources.Qic = 4);

			g.Play(Race.Terrans, new QicAction { ActionId = QicActionType.GainTechnologyTile });
			g.Expect("Terrans Q.I.C. after the action", 0, g.Player(Race.Terrans).State.Resources.Qic);
			var tile = ChooseTileBelow(g, Race.Terrans, ResearchTrackType.Navigation);

			g.Expect("Terrans tech tiles", tile.ToString(), string.Join(",", g.Player(Race.Terrans).State.StandardTechnologyTiles.Select(t => t.Id)));
			g.Expect("Terrans level in Navigation", 1, ResearchLevel(g, Race.Terrans, ResearchTrackType.Navigation));
		}

		[Fact]
		[Trait("Rule", "ACT-POWERQIC-15")]
		public void ThreeQicScoreAFederationTokenAgain()
		{
			// RB p.23: 3 Q.I.C., the VP and resources of one's own federation token once more: 7 VP and 6 credits (RB p.2)
			var g = WithToken(usedForTile: false);
			var before = g.Player(Race.Terrans).State.Clone();

			g.Play(Race.Terrans, new QicAction { ActionId = QicActionType.RescoreFederationBonus });

			var after = g.Player(Race.Terrans).State;
			g.Expect("Terrans Q.I.C. spent", 3, before.Resources.Qic - after.Resources.Qic);
			g.Expect("Terrans VP gained", 7, after.Points - before.Points);
			g.Expect("Terrans credits gained", 6, after.Resources.Credits - before.Resources.Credits);
		}

		[Fact]
		[Trait("Rule", "ACT-POWERQIC-16")]
		public void ScoringATokenAgainNeitherFlipsItBackNorGivesANewOne()
		{
			// RB p.23: the token stays gray side up and no token is gained
			var g = WithToken(usedForTile: true);

			g.Play(Race.Terrans, new QicAction { ActionId = QicActionType.RescoreFederationBonus });

			var tokens = g.Player(Race.Terrans).State.FederationTokens;
			g.Expect("Terrans federation tokens", 1, tokens.Count);
			g.Expect("Terrans token gray side up", true, tokens.Single().UsedForTechOrAdvancedTile);
		}

		[Fact]
		[Trait("Rule", "ACT-POWERQIC-17")]
		public void ScoringATokenAgainIsNotGainingAToken()
		{
			// RB p.23: no new token is gained, so the round scoring tile of 5 VP for a federation token (RB p.24) does not pay:
			// the token's 7 VP only. The tile is put on round 1 for this test
			var g = WithToken(usedForTile: false).EditGame(game =>
				game.BoardState.ScoringBoard.ScoringTiles.Single(t => t.RoundNumber == 1).Id = RoundScoringTileType.PointsPerFederation5);
			var points = g.Player(Race.Terrans).State.Points;

			g.Play(Race.Terrans, new QicAction { ActionId = QicActionType.RescoreFederationBonus });

			g.Expect("Terrans VP gained", 7, g.Player(Race.Terrans).State.Points - points);
		}

		[Fact]
		[Trait("Rule", "ACT-POWERQIC-18")]
		public void ScoringATokenAgainIsRefusedWithNoToken()
		{
			// RB p.23: without a federation token the action cannot be taken
			var g = ResearchSteps.Start().Edit(Race.Terrans, state => state.Resources.Qic = 3);

			g.Refuses(Race.Terrans, new QicAction { ActionId = QicActionType.RescoreFederationBonus }, "do not have any federation");
		}

		[Fact]
		[Trait("Rule", "ACT-POWERQIC-19")]
		public void TwoQicGainThreeVpAndOnePerPlanetType()
		{
			// RB p.23: 2 Q.I.C., 3 VP and 1 per planet type colonized. Terra, Ice (3-12) and Oxide (4-4): 3 + 3
			var g = ResearchSteps.Start()
				.PlaceBuilding(Race.Terrans, "3-12", BuildingType.Mine)
				.PlaceBuilding(Race.Terrans, "4-4", BuildingType.Mine)
				.Edit(Race.Terrans, state => state.Resources.Qic = 2);
			var points = g.Player(Race.Terrans).State.Points;

			g.Play(Race.Terrans, new QicAction { ActionId = QicActionType.GainPointsPerPlanetTypes });

			g.Expect("Terrans VP gained", 6, g.Player(Race.Terrans).State.Points - points);
		}

		[Fact]
		[Trait("Rule", "ACT-POWERQIC-20")]
		public void AGaiaPlanetIsATypeOfItsOwnAndAGaiaformerOnATransdimPlanetCountsForNothing()
		{
			// RB p.23: Gaia planets are a type of their own; a Gaiaformer on a Transdim planet counts for nothing. The Terrans
			// have a mine on the Gaia planet 3-6 and start a Gaia project on 1-10 (RB p.12): Terra and Gaia, 3 + 2
			var g = ResearchSteps.Start().PlaceBuilding(Race.Terrans, "3-6", BuildingType.Mine);
			g.Play(Race.Terrans, new StartGaiaProjectAction { HexId = "1-10" });
			g.Play(Race.Terrans, new PassTurnAction());
			g.Play(Race.Taklons, Pass(FreeBooster(g)));
			g.Edit(Race.Terrans, state => state.Resources.Qic = 2);
			var points = g.Player(Race.Terrans).State.Points;

			g.Play(Race.Terrans, new QicAction { ActionId = QicActionType.GainPointsPerPlanetTypes });

			g.Expect("Terrans VP gained", 5, g.Player(Race.Terrans).State.Points - points);
		}

		[Fact]
		[Trait("Rule", "ACT-POWERQIC-20")]
		public void AGaiaformerOnAGaiaPlanetCountsForNothing()
		{
			// RB p.23: a Gaiaformer on a Gaia planet counts for nothing. The Gaia project on 1-10 of round 1 is a Gaia planet
			// holding the Terrans' Gaiaformer in round 2 (RB p.10): Terra only, 3 + 1
			var g = ResearchSteps.Start();
			g.Play(Race.Terrans, new StartGaiaProjectAction { HexId = "1-10" });
			g.Play(Race.Terrans, new PassTurnAction());
			g.Play(Race.Taklons, Pass(FreeBooster(g)));
			g.Play(Race.Terrans, Pass(FreeBooster(g)));
			PassUntilTurnOf(g.SkipToRound(2), Race.Terrans);
			g.Edit(Race.Terrans, state => state.Resources.Qic = 2);
			var points = g.Player(Race.Terrans).State.Points;

			g.Play(Race.Terrans, new QicAction { ActionId = QicActionType.GainPointsPerPlanetTypes });

			g.Expect("1-10 a Gaia planet", PlanetType.Gaia, g.Hex("1-10").ActualPlanetType);
			g.Expect("Terrans VP gained", 4, g.Player(Race.Terrans).State.Points - points);
		}

		[Fact]
		[Trait("Rule", "ACT-POWERQIC-15")]
		public void WithTokensOfTwoTypesThePlayerChoosesWhichToScoreAgain()
		{
			// RB p.23: the rewards of one of the player's own tokens. The Terrans own the token of 7 VP and 6 credits and the one
			// of 6 VP and 2 knowledge (RB p.2); they choose the second
			var g = WithToken(usedForTile: true).Edit(Race.Terrans, state => state.FederationTokens.Add(FederationToken.FromBonus(FederationTokenType.Knowledge)));
			var before = g.Player(Race.Terrans).State.Clone();
			g.Play(Race.Terrans, new QicAction { ActionId = QicActionType.RescoreFederationBonus });

			g.Play(Race.Terrans, new RescoreFederationTokenAction { Token = FederationTokenType.Knowledge });

			var after = g.Player(Race.Terrans).State;
			g.Expect("Terrans Q.I.C. spent", 3, before.Resources.Qic - after.Resources.Qic);
			g.Expect("Terrans VP gained", 6, after.Points - before.Points);
			g.Expect("Terrans knowledge gained", 2, after.Resources.Knowledge - before.Resources.Knowledge);
			g.Expect("Terrans credits gained", 0, after.Resources.Credits - before.Resources.Credits);
		}

		[Fact]
		[Trait("Rule", "ACT-POWERQIC-15")]
		public void ATokenThePlayerDoesNotOwnCannotBeScoredAgain()
		{
			// RB p.23: only one of the player's own tokens. With the 7 VP and 6 credits token and the 6 VP and 2 knowledge one,
			// the Terrans cannot choose the token of 7 VP and 2 ore
			var g = WithToken(usedForTile: true).Edit(Race.Terrans, state => state.FederationTokens.Add(FederationToken.FromBonus(FederationTokenType.Knowledge)));
			g.Play(Race.Terrans, new QicAction { ActionId = QicActionType.RescoreFederationBonus });

			g.Refuses(Race.Terrans, new RescoreFederationTokenAction { Token = FederationTokenType.Ores }, "don't have");
		}

		[Fact]
		[Trait("Rule", "ACT-POWERQIC-02")]
		public void AQicActionIsRefusedWithoutTheQicToPayIt()
		{
			// RB p.15, p.23: the tech tile action costs 4 Q.I.C.; the Terrans have 3
			var g = ResearchSteps.Start().Edit(Race.Terrans, state => state.Resources.Qic = 3);

			g.Refuses(Race.Terrans, new QicAction { ActionId = QicActionType.GainTechnologyTile }, "qic");
		}

		/// <summary>The game of ResearchSteps; the Terrans own the federation token of 7 VP and 6 credits and hold 3 Q.I.C.</summary>
		private static RuleGame WithToken(bool usedForTile)
		{
			return ResearchSteps.Start().Edit(Race.Terrans, state =>
			{
				state.FederationTokens.Add(new FederationToken { Type = FederationTokenType.Credits, UsedForTechOrAdvancedTile = usedForTile });
				state.Resources.Qic = 3;
			});
		}
	}
}
