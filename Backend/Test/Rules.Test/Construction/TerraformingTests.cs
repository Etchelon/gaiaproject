using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Players;
using Rules.Test.Scenario;
using static Rules.Test.Scenario.RuleSteps;
using Xunit;

namespace Rules.Test.Construction
{
	/// <summary>
	/// Terraforming for a mine (RB p.12, p.22). A 2-player game on the 2-player introductory map, the Terrans first: their
	/// starting mines stand on 1-7 and 3-16, and the Desert planet 3-18 is next to 3-16. The Terrans' planet types by
	/// terraforming steps (RB p.12, the wheel the faction board shows): Oxide and Ice 1, Titanium and Volcanic 2, Desert and
	/// Swamp 3. A mine costs 1 ore and 2 credits on top of the steps (RB p.11).
	/// </summary>
	public class TerraformingTests
	{
		private const string Desert = "3-18";

		[Theory]
		[Trait("Rule", "ACT-MINE-15")]
		[InlineData("4-0", "4-4", 1)] // Oxide
		[InlineData("3-10", "3-12", 1)] // Ice
		[InlineData("3-12", "3-10", 2)] // Titanium
		[InlineData("4-8", "4-11", 2)] // Volcanic
		[InlineData(null, Desert, 3)] // Desert
		[InlineData("4-15", "4-12", 3)] // Swamp
		public void EachPlanetTypeNeedsTheStepsOfItsDistanceOnTheWheel(string? neighbourMine, string target, int steps)
		{
			// RB p.12: 1, 2 or 3 steps by the planet type; RB p.22: 3 ore per step at level 0. A Terrans mine on the
			// neighbouring planet puts the target in range 1
			var g = Start();
			if (neighbourMine != null)
			{
				g.PlaceBuilding(Race.Terrans, neighbourMine, BuildingType.Mine);
			}
			var before = g.Player(Race.Terrans).State.Resources;

			g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = target });

			g.Expect($"Terrans ore spent for {target}", steps * 3 + 1, before.Ores - g.Player(Race.Terrans).State.Resources.Ores);
		}

		[Fact]
		[Trait("Rule", "ACT-MINE-16")]
		public void AtTerraformingLevelOneEachStepCostsThreeOre()
		{
			// RB p.22: level 1 of terraforming, 3 ore per step. The 3 steps to the Desert planet and the mine: 3 x 3 + 1
			var g = ResearchTerraformingTo(1);
			var before = g.Player(Race.Terrans).State.Resources;

			g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = Desert });

			g.Expect("Terrans ore spent", 10, before.Ores - g.Player(Race.Terrans).State.Resources.Ores);
		}

		[Fact]
		[Trait("Rule", "ACT-MINE-17")]
		public void AtTerraformingLevelTwoEachStepCostsTwoOre()
		{
			// RB p.12, p.22: level 2 of terraforming, 2 ore per step. 3 x 2 + 1
			var g = ResearchTerraformingTo(2);
			var before = g.Player(Race.Terrans).State.Resources;

			g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = Desert });

			g.Expect("Terrans ore spent", 7, before.Ores - g.Player(Race.Terrans).State.Resources.Ores);
		}

		[Theory]
		[Trait("Rule", "ACT-MINE-18")]
		[InlineData(3)]
		[InlineData(4)]
		[InlineData(5)]
		public void AtTerraformingLevelThreeOrMoreEachStepCostsOneOre(int level)
		{
			// RB p.12, p.22: from level 3 of terraforming, 1 ore per step. 3 x 1 + 1
			var g = ResearchTerraformingTo(level);
			var before = g.Player(Race.Terrans).State.Resources;

			g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = Desert });

			g.Expect("Terrans ore spent", 4, before.Ores - g.Player(Race.Terrans).State.Resources.Ores);
		}

		[Theory]
		[Trait("Rule", "ACT-MINE-20")]
		[InlineData(PowerActionType.Gain1TerraformingStep, 2)]
		[InlineData(PowerActionType.Gain2TerraformingSteps, 1)]
		public void FreeTerraformingStepsLeaveOnlyTheRemainingStepsToPayInOre(PowerActionType action, int stepsPaid)
		{
			// RB p.12: free steps from an action are not paid, further steps are paid in ore; RB p.23: the power actions for
			// 1 and 2 steps. The Desert planet needs 3 steps at 3 ore each (level 0), and the mine 1 ore
			var g = Start().Edit(Race.Terrans, state => SetPower(state, 0, 0, 8));
			var before = g.Player(Race.Terrans).State.Resources;

			g.Play(Race.Terrans, new PowerAction { ActionId = action });
			g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = Desert });

			g.Expect("Terrans ore spent", stepsPaid * 3 + 1, before.Ores - g.Player(Race.Terrans).State.Resources.Ores);
		}

		private static RuleGame Start()
		{
			return RuleGame.Start(Race.Terrans, Race.Taklons)
				.SkipSetupWithDefaults()
				.Edit(Race.Terrans, state =>
				{
					state.Resources.Ores = 15;
					state.Resources.Credits = 15;
					state.Resources.Qic = 0;
				});
		}

		/// <summary>
		/// The Terrans research terraforming from level 0 to the level, one step a turn at 4 knowledge each (RB p.15); the
		/// Taklons pass after the first turn, so the Terrans play on. Level 5 needs a federation token on its green side
		/// (RB p.15), which they are given.
		/// </summary>
		private static RuleGame ResearchTerraformingTo(int level)
		{
			var g = Start();
			if (level == 5)
			{
				g.Edit(Race.Terrans, state => state.FederationTokens.Add(FederationToken.FromBonus(FederationTokenType.Credits)));
			}
			for (var step = 1; step <= level; step++)
			{
				g.Edit(Race.Terrans, state => state.Resources.Knowledge = 4);
				g.Play(Race.Terrans, new ResearchTechnologyAction { TrackId = ResearchTrackType.Terraformation });
				g.Play(Race.Terrans, new PassTurnAction());
				if (step == 1)
				{
					g.Play(Race.Taklons, Pass(FreeBooster(g)));
				}
			}
			return g;
		}
	}
}
