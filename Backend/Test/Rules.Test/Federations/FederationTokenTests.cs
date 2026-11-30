using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Players;
using Rules.Test.Scenario;
using Rules.Test.Technology;
using Xunit;
using static Rules.Test.Federations.FederationSteps;
using static Rules.Test.Scenario.RuleSteps;

namespace Rules.Test.Federations
{
	/// <summary>
	/// Federation tokens: gaining them, their rewards, their green and gray sides (RB p.2, p.4, p.13-15, p.20). The federation
	/// formed is the one of 3-16, 3-18 and 3-12 with a satellite on 3-14, which discards one power token (RB p.14).
	/// </summary>
	public class FederationTokenTests
	{
		[Fact]
		[Trait("Rule", "FEDTOKEN-01")]
		public void FormingAFederationTakesTheChosenTokenGreenSideUp()
		{
			// RB p.14: forming a federation gains one token of the player's choice from the supply, green side up. The Terrans
			// choose 7 VP and 2 ore: they hold that token, green, and its pile holds one less
			var g = WithBaseStructures(Start());
			var pile = Supply(g, FederationTokenType.Ores);

			g.Play(Race.Terrans, Base(FederationTokenType.Ores));

			var token = g.Player(Race.Terrans).State.FederationTokens.Single();
			g.Expect("Terrans token", FederationTokenType.Ores, token.Type);
			g.Expect("Terrans token gray side up", false, token.UsedForTechOrAdvancedTile);
			g.Expect("tokens of 7 VP and 2 ore in the supply", pile - 1, Supply(g, FederationTokenType.Ores));
		}

		[Fact]
		[Trait("Rule", "FEDTOKEN-02")]
		public void TheTokensRewardsAreGainedAtOnce()
		{
			// RB p.14: the token's rewards are gained immediately. Right after forming, in the same turn, the Terrans have the 7 VP
			// and 6 credits of the token they chose
			var g = WithBaseStructures(Start());
			var before = g.Player(Race.Terrans).State.Clone();

			g.Play(Race.Terrans, Base(FederationTokenType.Credits));

			var after = g.Player(Race.Terrans).State;
			g.Expect("the Terrans' turn goes on", Race.Terrans, g.ActiveRace);
			g.Expect("Terrans VP gained", 7, after.Points - before.Points);
			g.Expect("Terrans credits gained", 6, after.Resources.Credits - before.Resources.Credits);
		}

		[Fact]
		[Trait("Rule", "FEDTOKEN-03")]
		public void ATokenNoLongerInTheSupplyCannotBeChosen()
		{
			// RB p.4: the tokens are stacked by type next to the board, and RB p.14 has them taken from that supply. With the pile of
			// 7 VP and 2 ore empty (an arrangement: all taken), that token is refused; the token of 8 VP and 1 Q.I.C. is taken
			var g = WithBaseStructures(Start())
				.EditGame(game => game.BoardState.Federations.Tokens.Single(p => p.Type == FederationTokenType.Ores).Remaining = 0);

			g.Refuses(Race.Terrans, Base(FederationTokenType.Ores), "no remaining tokens");
			g.Play(Race.Terrans, Base(FederationTokenType.Qic));

			g.Expect("Terrans token", FederationTokenType.Qic, g.Player(Race.Terrans).State.FederationTokens.Single().Type);
		}

		[Fact]
		[Trait("Rule", "FEDTOKEN-04")]
		public void TheTwelveVpTokenGivesTwelveVp()
		{
			// RB p.2, p.14: 12 VP and nothing else
			ExpectRewards(FederationTokenType.Points, new Rewards(12, 0, 0, 0, 0, 0));
		}

		[Fact]
		[Trait("Rule", "FEDTOKEN-05")]
		public void TheQicTokenGivesEightVpAndOneQic()
		{
			// RB p.2: 8 VP and 1 Q.I.C.
			ExpectRewards(FederationTokenType.Qic, new Rewards(8, 0, 0, 0, 1, 0));
		}

		[Fact]
		[Trait("Rule", "FEDTOKEN-06")]
		public void ThePowerTokenTokenGivesEightVpAndTwoPowerTokens()
		{
			// RB p.2: 8 VP and 2 power tokens
			ExpectRewards(FederationTokenType.PowerTokens, new Rewards(8, 0, 0, 0, 0, 2));
		}

		[Fact]
		[Trait("Rule", "FEDTOKEN-07")]
		public void TheOreTokenGivesSevenVpAndTwoOre()
		{
			// RB p.2: 7 VP and 2 ore
			ExpectRewards(FederationTokenType.Ores, new Rewards(7, 2, 0, 0, 0, 0));
		}

		[Fact]
		[Trait("Rule", "FEDTOKEN-08")]
		public void TheCreditTokenGivesSevenVpAndSixCredits()
		{
			// RB p.2: 7 VP and 6 credits
			ExpectRewards(FederationTokenType.Credits, new Rewards(7, 0, 6, 0, 0, 0));
		}

		[Fact]
		[Trait("Rule", "FEDTOKEN-09")]
		public void TheKnowledgeTokenGivesSixVpAndTwoKnowledge()
		{
			// RB p.2, p.8, p.14: 6 VP and 2 knowledge
			ExpectRewards(FederationTokenType.Knowledge, new Rewards(6, 0, 0, 2, 0, 0));
		}

		[Fact]
		[Trait("Rule", "FEDTOKEN-10")]
		[Trait("Rule", "RACE-GLEENS-07")]
		public void TheGleensTokenGivesOneOreOneKnowledgeAndTwoCredits()
		{
			// RB p.20: the Gleens gain their token, with its rewards, on upgrading to their planetary institute; RB p.2, p.4: it
			// shows 1 ore, 1 knowledge and 2 credits. The upgrade costs 6 credits and 4 ore (RB p.13): ore -4 + 1, credits
			// -6 + 2, knowledge +1
			var g = RuleGame.Start(Race.Gleens, Race.Terrans).SkipSetupWithDefaults()
				.PlaceBuilding(Race.Gleens, "1-8", BuildingType.TradingStation)
				.Edit(Race.Gleens, state =>
				{
					state.Resources.Ores = 10;
					state.Resources.Credits = 10;
				});
			var before = g.Player(Race.Gleens).State.Resources.Clone();

			g.Play(Race.Gleens, UpgradeTo("1-8", BuildingType.PlanetaryInstitute));

			var after = g.Player(Race.Gleens).State;
			g.Expect("Gleens token", FederationTokenType.Gleens, after.FederationTokens.Single().Type);
			g.Expect("Gleens ore", -3, after.Resources.Ores - before.Ores);
			g.Expect("Gleens credits", -4, after.Resources.Credits - before.Credits);
			g.Expect("Gleens knowledge", 1, after.Resources.Knowledge - before.Knowledge);
		}

		[Fact]
		[Trait("Rule", "FEDTOKEN-11")]
		public void TheTwelveVpTokenPaysForNeitherAnAdvancedTileNorLevelFive()
		{
			// RB p.4, p.14: the 12 VP token is gray on both sides. Holding only that token, the Terrans at level 4 of Science with 4
			// knowledge are refused level 5 (RB p.15), and at level 4 of Terraforming the advanced tile above it (RB p.13). The
			// engine refuses the tile with a plain exception (LATER.md)
			var g = WithBaseStructures(Start());
			g.Play(Race.Terrans, Base(FederationTokenType.Points));
			EndTurn(g);
			g.Edit(Race.Terrans, state =>
			{
				state.ResearchAdvancements.Single(a => a.Track == ResearchTrackType.Science).Steps = 4;
				state.Resources.Knowledge = 4;
			});

			g.Refuses(Race.Terrans, new ResearchTechnologyAction { TrackId = ResearchTrackType.Science }, "no federation tokens");
			var tile = ReadyForAdvancedTile(g);
			g.Refuses(Race.Terrans, TechSteps.Advanced(tile));
		}

		[Fact]
		[Trait("Rule", "FEDTOKEN-12")]
		public void AGreenTokenFlipsToGrayToPayForAnAdvancedTile()
		{
			// RB p.13: an advanced tile takes flipping a green token to its gray side. The token of 7 VP and 2 ore the Terrans took
			// forming their federation flips when they take the advanced tile above Terraforming; they keep it
			var g = WithAdvancedTileTaken();

			var token = g.Player(Race.Terrans).State.FederationTokens.Single();
			g.Expect("Terrans token", FederationTokenType.Ores, token.Type);
			g.Expect("Terrans token gray side up", true, token.UsedForTechOrAdvancedTile);
		}

		[Fact]
		[Trait("Rule", "FEDTOKEN-13")]
		public void AGrayTokenCannotPayForLevelFive()
		{
			// RB p.13, p.15: only a green token pays for an advanced tile or level 5. Their token flipped by the advanced tile, the
			// Terrans at level 4 of Science with 4 knowledge are refused level 5
			var g = WithAdvancedTileTaken();
			EndTurn(g);
			g.Edit(Race.Terrans, state =>
			{
				state.ResearchAdvancements.Single(a => a.Track == ResearchTrackType.Science).Steps = 4;
				state.Resources.Knowledge = 4;
			});

			g.Refuses(Race.Terrans, new ResearchTechnologyAction { TrackId = ResearchTrackType.Science }, "no federation tokens");
		}

		/// <summary>VP and resources a federation gave: power tokens counted in all areas of the power cycle.</summary>
		private record Rewards(int Vp, int Ore, int Credits, int Knowledge, int Qic, int PowerTokens);

		/// <summary>
		/// The federation formed with the token gives these rewards: what it changes, less the power token its satellite discards.
		/// </summary>
		private static void ExpectRewards(FederationTokenType token, Rewards expected)
		{
			var g = WithBaseStructures(Start());
			var before = g.Player(Race.Terrans).State.Clone();

			g.Play(Race.Terrans, Base(token));

			var after = g.Player(Race.Terrans).State;
			const int satelliteToken = 1;
			var rewards = new Rewards(
				after.Points - before.Points,
				after.Resources.Ores - before.Resources.Ores,
				after.Resources.Credits - before.Resources.Credits,
				after.Resources.Knowledge - before.Resources.Knowledge,
				after.Resources.Qic - before.Resources.Qic,
				Tokens(after) - Tokens(before) + satelliteToken);
			g.Expect($"rewards of the {token} token", expected, rewards);
		}

		private static int Tokens(PlayerState state)
		{
			var power = state.Resources.Power;
			return power.Bowl1 + power.Bowl2 + power.Bowl3 + power.GaiaArea;
		}

		/// <summary>
		/// The Terrans formed the federation with the token of 7 VP and 2 ore and ended their turn, the Taklons passed; then the
		/// Terrans take the advanced tile above Terraforming with the Q.I.C. action.
		/// </summary>
		private static RuleGame WithAdvancedTileTaken()
		{
			var g = WithBaseStructures(Start());
			g.Play(Race.Terrans, Base(FederationTokenType.Ores));
			EndTurn(g);
			var tile = ReadyForAdvancedTile(g);
			g.Play(Race.Terrans, TechSteps.Advanced(tile));
			return g;
		}

		/// <summary>
		/// The Terrans meet the advanced tile's other conditions (RB p.13) by shortcuts: level 4 of Terraforming and the
		/// uncovered standard tile TechSteps.Covered; then they play the Q.I.C. action that gains a tech tile, with 4 Q.I.C.
		/// given. Returns the advanced tile above Terraforming.
		/// </summary>
		private static AdvancedTechnologyTileType ReadyForAdvancedTile(RuleGame g)
		{
			g.GiveTechnologyTile(Race.Terrans, (int)TechSteps.Covered, advanced: false)
				.Edit(Race.Terrans, state =>
				{
					state.ResearchAdvancements.Single(a => a.Track == ResearchTrackType.Terraformation).Steps = 4;
					state.Resources.Qic = 4;
				});
			g.Play(Race.Terrans, new QicAction { ActionId = QicActionType.GainTechnologyTile });
			return g.Game.BoardState.ResearchBoard.Tracks.Single(t => t.Id == ResearchTrackType.Terraformation).AdvancedTileType;
		}
	}
}
