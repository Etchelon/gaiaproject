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
	/// Power actions (RB p.15, p.23). The game of ResearchSteps; the Terrans hold 12 power tokens in area III, so that every
	/// power action is paid from area III without burning. Planets for the terraforming actions: the Titanium planet 4-0 and
	/// the Oxide planet 4-4 are next to each other; the Desert planet 3-18 is next to 3-16; the Ice planet 3-12 is next to the
	/// Titanium planet 3-10. For the Terrans (RB p.12) Oxide and Ice need 1 step, Titanium 2, Desert 3, at 3 ore each at level
	/// 0 (RB p.22).
	/// </summary>
	public class PowerActionTests
	{
		[Fact]
		[Trait("Rule", "ACT-POWERQIC-01")]
		public void APowerActionTakenIsRefusedToEveryoneForTheRestOfTheRound()
		{
			// RB p.15, p.23: each power action once per round, whoever took it. The Terrans take 2 ore for 4 power; the Taklons,
			// with power to pay, are refused it; in round 2 it is free again
			var g = Start().Edit(Race.Taklons, state => SetPower(state, 0, 0, 8));
			g.Play(Race.Terrans, new PowerAction { ActionId = PowerActionType.Gain2Ores });
			g.Play(Race.Terrans, new PassTurnAction());

			g.Refuses(Race.Taklons, new PowerAction { ActionId = PowerActionType.Gain2Ores }, "not available");
			g.Play(Race.Taklons, Pass(FreeBooster(g)));
			g.Play(Race.Terrans, Pass(FreeBooster(g)));
			g.SkipToRound(2);
			var first = g.ActiveRace;
			g.Edit(first, state => SetPower(state, 0, 0, 8));
			var ore = g.Player(first).State.Resources.Ores;
			g.Play(first, new PowerAction { ActionId = PowerActionType.Gain2Ores });

			g.Expect($"{first} ore gained in round 2", 2, g.Player(first).State.Resources.Ores - ore);
		}

		[Fact]
		[Trait("Rule", "ACT-POWERQIC-02")]
		public void APowerActionIsPaidWithPowerFromAreaThree()
		{
			// RB p.15: a power action spends its power; RB p.9: spent power goes from area III to area I. Areas 0/0/8, 4 power
			// for 2 ore: 4/0/4
			var g = Start().Edit(Race.Terrans, state => SetPower(state, 0, 0, 8));

			g.Play(Race.Terrans, new PowerAction { ActionId = PowerActionType.Gain2Ores });

			ExpectPower(g, Race.Terrans, 4, 0, 4);
		}

		[Fact]
		[Trait("Rule", "ACT-POWERQIC-03")]
		public void SevenPowerGainThreeKnowledge()
		{
			// RB p.23: 7 power, 3 knowledge
			var g = Start().Edit(Race.Terrans, LowResources);
			var before = g.Player(Race.Terrans).State.Resources.Clone();

			g.Play(Race.Terrans, new PowerAction { ActionId = PowerActionType.Gain3Knowledge });

			var after = g.Player(Race.Terrans).State.Resources;
			g.Expect("Terrans power spent from area III", 7, before.Power.Bowl3 - after.Power.Bowl3);
			g.Expect("Terrans knowledge gained", 3, after.Knowledge - before.Knowledge);
		}

		[Fact]
		[Trait("Rule", "ACT-POWERQIC-05")]
		public void FourPowerGainTwoOre()
		{
			// RB p.23: 4 power, 2 ore
			var g = Start().Edit(Race.Terrans, LowResources);
			var before = g.Player(Race.Terrans).State.Resources.Clone();

			g.Play(Race.Terrans, new PowerAction { ActionId = PowerActionType.Gain2Ores });

			var after = g.Player(Race.Terrans).State.Resources;
			g.Expect("Terrans power spent from area III", 4, before.Power.Bowl3 - after.Power.Bowl3);
			g.Expect("Terrans ore gained", 2, after.Ores - before.Ores);
		}

		[Fact]
		[Trait("Rule", "ACT-POWERQIC-06")]
		public void FourPowerGainSevenCredits()
		{
			// RB p.23: 4 power, 7 credits
			var g = Start().Edit(Race.Terrans, LowResources);
			var before = g.Player(Race.Terrans).State.Resources.Clone();

			g.Play(Race.Terrans, new PowerAction { ActionId = PowerActionType.Gain7Credits });

			var after = g.Player(Race.Terrans).State.Resources;
			g.Expect("Terrans power spent from area III", 4, before.Power.Bowl3 - after.Power.Bowl3);
			g.Expect("Terrans credits gained", 7, after.Credits - before.Credits);
		}

		[Fact]
		[Trait("Rule", "ACT-POWERQIC-07")]
		public void FourPowerGainTwoKnowledge()
		{
			// RB p.23: 4 power, 2 knowledge
			var g = Start().Edit(Race.Terrans, LowResources);
			var before = g.Player(Race.Terrans).State.Resources.Clone();

			g.Play(Race.Terrans, new PowerAction { ActionId = PowerActionType.Gain2Knowledge });

			var after = g.Player(Race.Terrans).State.Resources;
			g.Expect("Terrans power spent from area III", 4, before.Power.Bowl3 - after.Power.Bowl3);
			g.Expect("Terrans knowledge gained", 2, after.Knowledge - before.Knowledge);
		}

		[Fact]
		[Trait("Rule", "ACT-POWERQIC-09")]
		public void ThreePowerGainTwoPowerTokens()
		{
			// RB p.23: 3 power, 2 power tokens
			var g = Start().Edit(Race.Terrans, LowResources);
			var before = g.Player(Race.Terrans).State.Resources.Clone();

			g.Play(Race.Terrans, new PowerAction { ActionId = PowerActionType.Gain2PowerTokens });

			var after = g.Player(Race.Terrans).State.Resources;
			g.Expect("Terrans power spent from area III", 3, before.Power.Bowl3 - after.Power.Bowl3);
			g.Expect("Terrans power tokens gained", 2, (after.Power.Bowl1 + after.Power.Bowl2 + after.Power.Bowl3) - (before.Power.Bowl1 + before.Power.Bowl2 + before.Power.Bowl3));
		}

		[Fact]
		[Trait("Rule", "ACT-POWERQIC-04")]
		public void FivePowerBuildAMineWithTwoFreeTerraformingSteps()
		{
			// RB p.23: 5 power, a mine with 2 free terraforming steps. The Titanium planet 4-0 needs 2 steps: only the mine's 1
			// ore and 2 credits are paid (RB p.11)
			var g = Start().PlaceBuilding(Race.Terrans, "4-4", BuildingType.Mine);
			var before = g.Player(Race.Terrans).State.Resources.Clone();

			g.Play(Race.Terrans, new PowerAction { ActionId = PowerActionType.Gain2TerraformingSteps });
			g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = "4-0" });

			var after = g.Player(Race.Terrans).State.Resources;
			g.Expect("Terrans power spent from area III", 5, before.Power.Bowl3 - after.Power.Bowl3);
			g.Expect("Terrans ore spent", 1, before.Ores - after.Ores);
			g.Expect("Terrans credits spent", 2, before.Credits - after.Credits);
			g.Expect("structure on 4-0", BuildingType.Mine, g.Hex("4-0").Buildings.Single().Type);
		}

		[Fact]
		[Trait("Rule", "ACT-POWERQIC-08")]
		public void ThreePowerBuildAMineWithOneFreeTerraformingStep()
		{
			// RB p.23: 3 power, a mine with 1 free terraforming step. The Oxide planet 4-4 needs 1 step: only the mine's 1 ore
			// and 2 credits are paid (RB p.11)
			var g = Start().PlaceBuilding(Race.Terrans, "4-0", BuildingType.Mine);
			var before = g.Player(Race.Terrans).State.Resources.Clone();

			g.Play(Race.Terrans, new PowerAction { ActionId = PowerActionType.Gain1TerraformingStep });
			g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = "4-4" });

			var after = g.Player(Race.Terrans).State.Resources;
			g.Expect("Terrans power spent from area III", 3, before.Power.Bowl3 - after.Power.Bowl3);
			g.Expect("Terrans ore spent", 1, before.Ores - after.Ores);
			g.Expect("Terrans credits spent", 2, before.Credits - after.Credits);
			g.Expect("structure on 4-4", BuildingType.Mine, g.Hex("4-4").Buildings.Single().Type);
		}

		[Fact]
		[Trait("Rule", "ACT-POWERQIC-10")]
		public void TheMineOfATerraformingActionFollowsTheMineRules()
		{
			// RB p.23: the action is a Build a Mine action. Range: the Ice planet 3-12, 2 spaces away with no Q.I.C., is refused
			// (RB p.11). Cost: with 1 credit the mine's 2 credits cannot be paid (RB p.11). With 15 credits the Desert planet
			// 3-18 is built: 1 of its 3 steps paid, 3 ore, and the mine's 1 ore and 2 credits
			var g = Start().Edit(Race.Terrans, state => state.Resources.Credits = 1);
			g.Play(Race.Terrans, new PowerAction { ActionId = PowerActionType.Gain2TerraformingSteps });
			g.Refuses(Race.Terrans, new ColonizePlanetAction { TargetHexId = "3-12" }, "range");
			g.Refuses(Race.Terrans, new ColonizePlanetAction { TargetHexId = "3-18" }, "credits");
			g.Edit(Race.Terrans, state => state.Resources.Credits = 15);
			var before = g.Player(Race.Terrans).State.Resources.Clone();

			g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = "3-18" });

			var after = g.Player(Race.Terrans).State.Resources;
			g.Expect("Terrans ore spent", 4, before.Ores - after.Ores);
			g.Expect("Terrans credits spent", 2, before.Credits - after.Credits);
		}

		[Fact]
		[Trait("Rule", "ACT-POWERQIC-11")]
		public void AFreeStepThePlanetDoesNotNeedIsLost()
		{
			// RB p.23: the second free step is lost when the planet needs one. The Terrans build on the Oxide planet 4-4 with 2
			// free steps; their next mine, on the Ice planet 3-12, pays its 1 step in full: 3 ore and the mine's 1
			var g = Start()
				.PlaceBuilding(Race.Terrans, "4-0", BuildingType.Mine)
				.PlaceBuilding(Race.Terrans, "3-10", BuildingType.Mine);
			g.Play(Race.Terrans, new PowerAction { ActionId = PowerActionType.Gain2TerraformingSteps });
			g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = "4-4" });
			g.Play(Race.Terrans, new PassTurnAction());
			g.Play(Race.Taklons, Pass(FreeBooster(g)));
			var before = g.Player(Race.Terrans).State.Resources.Clone();

			g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = "3-12" });

			g.Expect("Terrans ore spent on the next mine", 4, before.Ores - g.Player(Race.Terrans).State.Resources.Ores);
		}

		[Fact]
		[Trait("Rule", "ACT-POWERQIC-12")]
		public void StepsBeyondTheFreeOnesArePaidInOreInTheSameAction()
		{
			// RB p.23: further steps are paid in ore. The Desert planet 3-18 needs 3 steps: 1 free, 2 at 3 ore, and the mine's 1
			var g = Start();
			var before = g.Player(Race.Terrans).State.Resources.Clone();

			g.Play(Race.Terrans, new PowerAction { ActionId = PowerActionType.Gain1TerraformingStep });
			g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = "3-18" });

			g.Expect("Terrans ore spent", 7, before.Ores - g.Player(Race.Terrans).State.Resources.Ores);
		}

		[Fact]
		[Trait("Rule", "ACT-POWERQIC-13")]
		[Trait("Status", "KnownBug")]
		public void ATerraformingActionCannotBeCombinedWithAnotherAction()
		{
			// RB p.23: the terraforming action is a mine and nothing else. Having taken it, the Terrans cannot take the Q.I.C.
			// action of 2 Q.I.C. instead, though they could pay it
			var g = Start().Edit(Race.Terrans, state => state.Resources.Qic = 2);
			g.Play(Race.Terrans, new PowerAction { ActionId = PowerActionType.Gain1TerraformingStep });

			g.Refuses(Race.Terrans, new QicAction { ActionId = QicActionType.GainPointsPerPlanetTypes }, "mine");
		}

		[Fact]
		[Trait("Rule", "ACT-POWERQIC-21")]
		public void APowerActionShortOfPowerInAreaIIIEndsAsBurningFirstWould()
		{
			// RB p.16: burning, a free action before the action, discards a token of area II to move another to area III; RB p.23:
			// 2 ore cost 4 power. With 2 tokens in area III and 4 in area II, two burns make 4 in area III: the action leaves no
			// token in areas II and III and 4 in area I (RB p.9), and gives 2 ore
			var g = ResearchSteps.Start().Edit(Race.Terrans, state => SetPower(state, 0, 4, 2));
			var ore = g.Player(Race.Terrans).State.Resources.Ores;

			g.Play(Race.Terrans, new PowerAction { ActionId = PowerActionType.Gain2Ores });

			g.Expect("Terrans ore gained", 2, g.Player(Race.Terrans).State.Resources.Ores - ore);
			ExpectPower(g, Race.Terrans, 4, 0, 0);
		}

		[Fact]
		[Trait("Rule", "ACT-POWERQIC-21")]
		[Trait("Rule", "RACE-TAKLONS-04")]
		public void TheTaklonsBurnTheBrainstoneToAreaIIIForAPowerAction()
		{
			// RB p.16 and RB p.20: the brainstone counts as one token of area II for burning, and spent from area III it is 3
			// power. With the brainstone and 1 token in area II and 1 token in area III, one burn (the token discarded, the
			// brainstone moved up) makes 4: the action of 2 ore (RB p.23) leaves the brainstone and 1 token in area I
			var g = RuleGame.Start(Race.Taklons, Race.Geodens).SkipSetupWithDefaults().Edit(Race.Taklons, state =>
			{
				SetPower(state, 0, 1, 1);
				state.Resources.Power.Brainstone = PowerPools.BrainstoneLocation.Bowl2;
			});
			var ore = g.Player(Race.Taklons).State.Resources.Ores;

			g.Play(Race.Taklons, new PowerAction { ActionId = PowerActionType.Gain2Ores });

			g.Expect("Taklons ore gained", 2, g.Player(Race.Taklons).State.Resources.Ores - ore);
			g.Expect("Taklons brainstone", PowerPools.BrainstoneLocation.Bowl1, g.Player(Race.Taklons).State.Resources.Power.Brainstone);
			ExpectPower(g, Race.Taklons, 1, 0, 0);
		}

		[Fact]
		[Trait("Rule", "ACT-POWERQIC-21")]
		[Trait("Rule", "RACE-TAKLONS-04")]
		public void TheTaklonsBurnTwiceWithTheBrainstoneForAPowerAction()
		{
			// RB p.16, p.20: with the brainstone and 4 tokens in area II and nothing in area III, two burns (2 tokens discarded,
			// the brainstone and 1 token moved up) make 3 + 1 = 4 in area III; the action of 2 ore (RB p.23) spends them to area I
			// and leaves 1 token in area II
			var g = RuleGame.Start(Race.Taklons, Race.Geodens).SkipSetupWithDefaults().Edit(Race.Taklons, state =>
			{
				SetPower(state, 0, 4, 0);
				state.Resources.Power.Brainstone = PowerPools.BrainstoneLocation.Bowl2;
			});
			var ore = g.Player(Race.Taklons).State.Resources.Ores;

			g.Play(Race.Taklons, new PowerAction { ActionId = PowerActionType.Gain2Ores });

			g.Expect("Taklons ore gained", 2, g.Player(Race.Taklons).State.Resources.Ores - ore);
			g.Expect("Taklons brainstone", PowerPools.BrainstoneLocation.Bowl1, g.Player(Race.Taklons).State.Resources.Power.Brainstone);
			ExpectPower(g, Race.Taklons, 1, 1, 0);
		}

		/// <summary>Few resources, so that no gain meets a resource limit (RB p.10).</summary>
		private static void LowResources(PlayerState state)
		{
			state.Resources.Ores = 5;
			state.Resources.Credits = 5;
			state.Resources.Knowledge = 0;
		}

		/// <summary>The game of ResearchSteps; the Terrans have 12 tokens in area III and resources for any mine.</summary>
		private static RuleGame Start()
		{
			return ResearchSteps.Start().Edit(Race.Terrans, state =>
			{
				SetPower(state, 0, 0, 12);
				state.Resources.Ores = 15;
				state.Resources.Credits = 15;
				state.Resources.Qic = 0;
			});
		}
	}
}
