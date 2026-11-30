using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Actions;
using Rules.Test.Scenario;
using static Rules.Test.Gaia.GaiaSteps;
using static Rules.Test.Scenario.RuleSteps;
using Xunit;

namespace Rules.Test.Gaia
{
	/// <summary>
	/// The cost of a Gaia project (RB p.12, p.22; FAQ errata to page 12): power tokens moved from areas I, II and III to the
	/// Gaia area, as many as the level of the Gaia Project area says. See GaiaSteps for the game.
	/// </summary>
	public class GaiaProjectCostTests
	{
		[Fact]
		[Trait("Rule", "ACT-GAIA-05")]
		public void AtLevelOneAGaiaProjectMovesSixTokens()
		{
			// RB p.22: level 1, six tokens to the Gaia area
			var g = Start();

			ExpectTokensMoved(g, "1-10", 6);
		}

		[Fact]
		[Trait("Rule", "ACT-GAIA-05")]
		public void AtLevelOneAGaiaProjectIsRefusedWithFewerThanSixTokens()
		{
			// RB p.22 and the FAQ errata to page 12: six tokens must be moved; the Terrans have five in areas I, II and III, then
			// four
			var g = Start().Edit(Race.Terrans, state => SetPower(state, 2, 2, 1));
			g.Refuses(Race.Terrans, new StartGaiaProjectAction { HexId = "1-10" }, "power tokens");
			g.Edit(Race.Terrans, state => SetPower(state, 2, 1, 1));

			g.Refuses(Race.Terrans, new StartGaiaProjectAction { HexId = "1-10" }, "power tokens");
		}

		[Fact]
		[Trait("Rule", "ACT-GAIA-06")]
		public void AtLevelTwoAGaiaProjectMovesSixTokens()
		{
			// RB p.22: level 2, six tokens to the Gaia area
			var g = ResearchGaiaProjectTo(Start(), 2);

			ExpectTokensMoved(g, "1-10", 6);
		}

		[Fact]
		[Trait("Rule", "ACT-GAIA-07")]
		public void AtLevelThreeAGaiaProjectMovesFourTokens()
		{
			// RB p.22: level 3, four tokens to the Gaia area
			var g = ResearchGaiaProjectTo(Start(), 3);

			ExpectTokensMoved(g, "1-10", 4);
		}

		[Theory]
		[Trait("Rule", "ACT-GAIA-08")]
		[InlineData(4)]
		[InlineData(5)]
		public void AtLevelFourOrFiveAGaiaProjectMovesThreeTokens(int level)
		{
			// RB p.22: levels 4 and 5, three tokens to the Gaia area
			var g = ResearchGaiaProjectTo(Start(), level);

			ExpectTokensMoved(g, "1-10", 3);
		}

		[Theory]
		[Trait("Rule", "ACT-GAIA-09")]
		[InlineData(2, 2, 2)]
		[InlineData(0, 6, 0)]
		[InlineData(0, 0, 6)]
		[InlineData(1, 2, 3)]
		public void TheTokensComeFromAnyMixOfAreasAndAreMovedNotSpent(int bowl1, int bowl2, int bowl3)
		{
			// FAQ errata to page 12: the six tokens of level 1 are moved from areas I, II or III to the Gaia area. With six
			// tokens in all, wherever they are, the project starts and all six end in the Gaia area
			var g = Start().Edit(Race.Terrans, state => SetPower(state, bowl1, bowl2, bowl3));

			g.Play(Race.Terrans, new StartGaiaProjectAction { HexId = "1-10" });

			g.Expect("Terrans tokens in the Gaia area", 6, TokensInTheGaiaArea(g));
			g.Expect("Terrans tokens in areas I to III", 0, TokensInTheCycle(g));
		}

		[Fact]
		[Trait("Rule", "ACT-GAIA-10")]
		public void EveryGaiaformerCostsTheSame()
		{
			// RB p.12, FAQ errata to page 12: the cost is the same for every Gaiaformer, whenever gained. At level 3 the
			// Terrans have the Gaiaformer they started with and the one of level 3: each project moves 4 tokens. The second
			// goes on 3-0 with one Q.I.C. for range
			var g = ResearchGaiaProjectTo(Start(), 3).Edit(Race.Terrans, state =>
			{
				SetPower(state, 8, 0, 0);
				state.Resources.Qic = 1;
			});

			ExpectTokensMoved(g, "1-10", 4);
			g.Play(Race.Terrans, new PassTurnAction());
			ExpectTokensMoved(g, "3-0", 4);
		}

		private static void ExpectTokensMoved(RuleGame g, string hexId, int tokens)
		{
			var cycle = TokensInTheCycle(g);
			var gaiaArea = TokensInTheGaiaArea(g);

			g.Play(Race.Terrans, new StartGaiaProjectAction { HexId = hexId });

			g.Expect($"Terrans tokens moved to the Gaia area by the project on {hexId}", tokens, TokensInTheGaiaArea(g) - gaiaArea);
			g.Expect($"Terrans tokens taken from areas I to III by the project on {hexId}", tokens, cycle - TokensInTheCycle(g));
		}
	}
}
