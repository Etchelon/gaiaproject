using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Actions;
using Rules.Test.Scenario;
using Xunit;

namespace Rules.Test.Construction
{
	/// <summary>
	/// Build a Mine (RB p.11-12). Hex ids are of the 2-player introductory map, where the Terrans' default mines stand on
	/// 1-7 and 3-16.
	/// </summary>
	public class MineTests
	{
		[Fact]
		[Trait("Rule", "ACT-MINE-01")]
		public void MineOnHomePlanetCostsOneOreAndTwoCredits()
		{
			// RB p.11: a mine costs 2 credits and 1 ore; a planet of the home type needs no terraforming
			var g = RuleGame.Start(Race.Terrans, Race.Taklons)
				.SkipSetupWithDefaults()
				// A Terrans mine next to the Terra planet 4-15, so that it is in range 1
				.PlaceBuilding(Race.Terrans, "4-12", BuildingType.Mine);
			var before = g.Player(Race.Terrans).State.Resources;

			g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = "4-15" });

			var after = g.Player(Race.Terrans).State.Resources;
			g.Expect("Terrans ore spent", 1, before.Ores - after.Ores);
			g.Expect("Terrans credits spent", 2, before.Credits - after.Credits);
			g.Expect("Terrans Q.I.C. spent", 0, before.Qic - after.Qic);
			g.Expect("structure on 4-15", BuildingType.Mine, g.Hex("4-15").Buildings.Single().Type);
		}

		[Fact]
		[Trait("Rule", "ACT-MINE-02")]
		public void TerransPayThreeOrePerStepForTheTwoStepsToAVolcanicPlanet()
		{
			// RB p.12: the Terrans need 2 terraforming steps for an orange (volcanic) planet, and at level 0 of
			// terraforming each step costs 3 ore; RB p.11: the mine itself costs 1 ore and 2 credits. 2 x 3 + 1 = 7 ore
			var g = RuleGame.Start(Race.Terrans, Race.Taklons)
				.SkipSetupWithDefaults()
				// A Terrans mine next to the volcanic planet 1-17, so that it is in range 1
				.PlaceBuilding(Race.Terrans, "1-18", BuildingType.Mine)
				.Edit(Race.Terrans, state => state.Resources.Ores = 10);
			var before = g.Player(Race.Terrans).State.Resources;

			g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = "1-17" });

			var after = g.Player(Race.Terrans).State.Resources;
			g.Expect("Terrans ore spent", 7, before.Ores - after.Ores);
			g.Expect("Terrans credits spent", 2, before.Credits - after.Credits);
			g.Expect("structure on 1-17", BuildingType.Mine, g.Hex("1-17").Buildings.Single().Type);
		}

		[Fact]
		[Trait("Rule", "ACT-MINE-03")]
		public void PlanetBeyondNavigationRangeIsRefused()
		{
			// RB p.11: at level 0 of navigation the basic range is 1, and only a Q.I.C. spent adds range. The Terra planet
			// 4-15 is 3 spaces from the Terrans' nearest planet, 3-16
			var g = RuleGame.Start(Race.Terrans, Race.Taklons)
				.SkipSetupWithDefaults()
				.Edit(Race.Terrans, state => state.Resources.Qic = 0);

			g.Refuses(Race.Terrans, new ColonizePlanetAction { TargetHexId = "4-15" }, "range");
		}
	}
}
