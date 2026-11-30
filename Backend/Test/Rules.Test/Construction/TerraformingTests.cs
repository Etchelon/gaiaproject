using System;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Board;
using Rules.Test.Scenario;
using static Rules.Test.Scenario.RuleSteps;
using Xunit;

namespace Rules.Test.Construction
{
	/// <summary>
	/// Terraforming for a mine (RB p.12, p.22). A 2-player game on the 2-player introductory map. The terraforming wheel
	/// (RB p.12, the wheel every faction board shows) runs Terra, Oxide, Volcanic, Desert, Swamp, Titanium, Ice and back to
	/// Terra: a planet type needs 1, 2 or 3 steps by how far it is from the home type around the wheel, the shorter way
	/// (RB p.12: the Terrans need 2 steps for a Titanium or a Volcanic planet, the Geodens 2 for a Swamp planet). The Terrans
	/// start on 1-7 and 3-16, and the Desert planet 3-18 is next to 3-16. A mine costs 1 ore and 2 credits on top of the
	/// steps (RB p.11).
	/// </summary>
	public class TerraformingTests
	{
		private const string Desert = "3-18";

		[Theory]
		[Trait("Rule", "ACT-MINE-15")]
		// Terra home: the Terrans
		[InlineData(Race.Terrans, PlanetType.Oxide, 1)]
		[InlineData(Race.Terrans, PlanetType.Ice, 1)]
		[InlineData(Race.Terrans, PlanetType.Volcanic, 2)]
		[InlineData(Race.Terrans, PlanetType.Titanium, 2)]
		[InlineData(Race.Terrans, PlanetType.Desert, 3)]
		[InlineData(Race.Terrans, PlanetType.Swamp, 3)]
		// Oxide home: the Hadsch Hallas
		[InlineData(Race.HadschHallas, PlanetType.Volcanic, 1)]
		[InlineData(Race.HadschHallas, PlanetType.Terra, 1)]
		[InlineData(Race.HadschHallas, PlanetType.Desert, 2)]
		[InlineData(Race.HadschHallas, PlanetType.Ice, 2)]
		[InlineData(Race.HadschHallas, PlanetType.Swamp, 3)]
		[InlineData(Race.HadschHallas, PlanetType.Titanium, 3)]
		// Volcanic home: the Geodens
		[InlineData(Race.Geodens, PlanetType.Desert, 1)]
		[InlineData(Race.Geodens, PlanetType.Oxide, 1)]
		[InlineData(Race.Geodens, PlanetType.Swamp, 2)]
		[InlineData(Race.Geodens, PlanetType.Terra, 2)]
		[InlineData(Race.Geodens, PlanetType.Titanium, 3)]
		[InlineData(Race.Geodens, PlanetType.Ice, 3)]
		// Desert home: the Xenos
		[InlineData(Race.Xenos, PlanetType.Swamp, 1)]
		[InlineData(Race.Xenos, PlanetType.Volcanic, 1)]
		[InlineData(Race.Xenos, PlanetType.Titanium, 2)]
		[InlineData(Race.Xenos, PlanetType.Oxide, 2)]
		[InlineData(Race.Xenos, PlanetType.Ice, 3)]
		[InlineData(Race.Xenos, PlanetType.Terra, 3)]
		// Swamp home: the Taklons
		[InlineData(Race.Taklons, PlanetType.Titanium, 1)]
		[InlineData(Race.Taklons, PlanetType.Desert, 1)]
		[InlineData(Race.Taklons, PlanetType.Ice, 2)]
		[InlineData(Race.Taklons, PlanetType.Volcanic, 2)]
		[InlineData(Race.Taklons, PlanetType.Terra, 3)]
		[InlineData(Race.Taklons, PlanetType.Oxide, 3)]
		// Titanium home: the Firaks
		[InlineData(Race.Firaks, PlanetType.Ice, 1)]
		[InlineData(Race.Firaks, PlanetType.Swamp, 1)]
		[InlineData(Race.Firaks, PlanetType.Terra, 2)]
		[InlineData(Race.Firaks, PlanetType.Desert, 2)]
		[InlineData(Race.Firaks, PlanetType.Oxide, 3)]
		[InlineData(Race.Firaks, PlanetType.Volcanic, 3)]
		// Ice home: the Itars
		[InlineData(Race.Itars, PlanetType.Terra, 1)]
		[InlineData(Race.Itars, PlanetType.Titanium, 1)]
		[InlineData(Race.Itars, PlanetType.Oxide, 2)]
		[InlineData(Race.Itars, PlanetType.Swamp, 2)]
		[InlineData(Race.Itars, PlanetType.Volcanic, 3)]
		[InlineData(Race.Itars, PlanetType.Desert, 3)]
		public void EachPlanetTypeNeedsTheStepsOfItsDistanceOnTheWheel(Race race, PlanetType target, int steps)
		{
			// RB p.12: 1, 2 or 3 steps by the planet type; RB p.22: 3 ore per step at level 0. A mine of the race on a free
			// planet next to a free planet of the target type puts the target in range 1
			var g = Start(race, Opponent(race));
			var (targetHex, neighbour) = FreePlanetNextToFreePlanet(g, target);
			g.PlaceBuilding(race, neighbour, BuildingType.Mine);
			var before = g.Player(race).State.Resources;

			g.Play(race, new ColonizePlanetAction { TargetHexId = targetHex });

			g.Expect($"{race} ore spent for {target} ({targetHex})", steps * 3 + 1, before.Ores - g.Player(race).State.Resources.Ores);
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
			return Start(Race.Terrans, Race.Taklons);
		}

		/// <summary>The race first, with 15 ore, 15 credits and no Q.I.C., so only ore can pay for terraforming.</summary>
		private static RuleGame Start(Race race, Race opponent)
		{
			return RuleGame.Start(race, opponent)
				.SkipSetupWithDefaults()
				.Edit(race, state =>
				{
					state.Resources.Ores = 15;
					state.Resources.Credits = 15;
					state.Resources.Qic = 0;
				});
		}

		/// <summary>An opponent of another colour than the race (RB p.2: the two factions of a colour share one faction board).</summary>
		private static Race Opponent(Race race)
		{
			return FactionBoards.HomePlanet(race) == PlanetType.Swamp ? Race.Terrans : Race.Taklons;
		}

		/// <summary>
		/// A planet of the type with no structure, and a coloured planet touching it with no structure, where the test's own
		/// mine goes.
		/// </summary>
		private static (string Target, string Neighbour) FreePlanetNextToFreePlanet(RuleGame g, PlanetType type)
		{
			bool IsFreeColoured(Hex hex) =>
				hex.Buildings.Count == 0 && hex.PlanetType is { } t && t != PlanetType.Gaia && t != PlanetType.Transdim && t != PlanetType.LostPlanet;
			var pairs = BoardShape.TouchingHexes(g.Game.BoardState.Map)
				.SelectMany(p => new[] { (p.A, p.B), (p.B, p.A) })
				.Where(p => p.Item1.PlanetType == type && IsFreeColoured(p.Item1) && IsFreeColoured(p.Item2))
				.OrderBy(p => p.Item1.Id, StringComparer.Ordinal)
				.ThenBy(p => p.Item2.Id, StringComparer.Ordinal);
			var (target, neighbour) = pairs.First();
			return (target.Id, neighbour.Id);
		}

		/// <summary>The Terrans research terraforming from level 0 to the level, one step a turn (RuleSteps.ResearchTo).</summary>
		private static RuleGame ResearchTerraformingTo(int level)
		{
			return ResearchTo(Start(), Race.Terrans, ResearchTrackType.Terraformation, 0, level);
		}
	}
}
