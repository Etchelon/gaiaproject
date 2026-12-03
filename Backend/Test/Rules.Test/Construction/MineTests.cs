using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Actions;
using Rules.Test.Scenario;
using static Rules.Test.Scenario.RuleSteps;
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

		[Fact]
		[Trait("Rule", "ACT-MINE-04")]
		public void MineIsRefusedWithNoMineLeftOnTheFactionBoard()
		{
			// RB p.11: building a mine needs a mine left on the faction board; RB p.3: a player has 8. The Terrans have their
			// 2 starting mines and 6 more on the board, one of them on 4-12 next to the Terra planet 4-15
			var g = WithMinesOn("4-12", "2-0", "2-1", "2-7", "4-0", "4-4");

			g.Refuses(Race.Terrans, new ColonizePlanetAction { TargetHexId = "4-15" }, "no mines left");
		}

		[Fact]
		[Trait("Rule", "ACT-MINE-05")]
		public void APlayerBuildsAnEighthMineButNotANinth()
		{
			// RB p.3: 8 mines per player. With 7 on the board (2 starting mines, 5 more) the eighth goes on 4-15; after the
			// Taklons pass, a ninth on the Desert planet 3-18, next to 3-16, is refused although the Terrans can pay it
			var g = WithMinesOn("4-12", "2-1", "2-7", "4-0", "4-4");

			g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = "4-15" });
			g.Play(Race.Terrans, new PassTurnAction());
			g.Play(Race.Taklons, Pass(FreeBooster(g)));

			g.Expect("Terrans mines on the board", 8, g.Player(Race.Terrans).State.Buildings.Mines);
			g.Refuses(Race.Terrans, new ColonizePlanetAction { TargetHexId = "3-18" }, "no mines left");
		}

		[Fact]
		[Trait("Rule", "ACT-MINE-06")]
		public void TheMineBuiltLeavesTheFactionBoard()
		{
			// RB p.11: the mine built is taken from the faction board, the leftmost one left. The board's mine row holds one
			// mine fewer: the Terrans' 3 deployed mines (2 starting mines and 4-12) become 4
			var g = RuleGame.Start(Race.Terrans, Race.Taklons)
				.SkipSetupWithDefaults()
				.PlaceBuilding(Race.Terrans, "4-12", BuildingType.Mine);
			var before = g.Player(Race.Terrans).State.Buildings.Mines;

			g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = "4-15" });

			g.Expect("Terrans mines taken from the faction board", 1, g.Player(Race.Terrans).State.Buildings.Mines - before);
		}

		[Fact]
		[Trait("Rule", "ACT-MINE-07")]
		public void MineIsRefusedOnAPlanetWithAStructure()
		{
			// RB p.11: a mine goes only on an empty planet. The Taklons' Swamp planet 1-6 is 2 spaces from the Terrans' 1-7,
			// in range with 1 Q.I.C.; the Terrans' own 3-16 holds their mine. Resources are plenty for either
			var g = RuleGame.Start(Race.Terrans, Race.Taklons)
				.SkipSetupWithDefaults()
				.Edit(Race.Terrans, state =>
				{
					state.Resources.Ores = 15;
					state.Resources.Credits = 15;
					state.Resources.Qic = 2;
				});

			g.Refuses(Race.Terrans, new ColonizePlanetAction { TargetHexId = "1-6" }, "another player");
			g.Refuses(Race.Terrans, new ColonizePlanetAction { TargetHexId = "3-16" }, "already colonized");
		}

		[Fact]
		[Trait("Rule", "ACT-MINE-07")]
		public void MineIsRefusedOnAnEmptySpace()
		{
			// RB p.11: a mine goes on a planet. The empty space 3-14 touches the Terrans' 3-16, so it is in range 1
			var g = RuleGame.Start(Race.Terrans, Race.Taklons)
				.SkipSetupWithDefaults();
			g.Expect("planet on 3-14", (PlanetType?)null, g.Hex("3-14").PlanetType);

			var refusal = g.Refuses(Race.Terrans, new ColonizePlanetAction { TargetHexId = "3-14" }, "no planet");

			g.Expect("refused without an exception", true, refusal.Clean);
		}

		[Fact]
		[Trait("Rule", "ACT-MINE-08")]
		public void MineIsRefusedOnATransdimPlanet()
		{
			// RB p.11: no mine on a Transdim planet. 1-10 is next to the Terrans' 1-7
			var g = RuleGame.Start(Race.Terrans, Race.Taklons)
				.SkipSetupWithDefaults()
				.Edit(Race.Terrans, state =>
				{
					state.Resources.Ores = 15;
					state.Resources.Credits = 15;
					state.Resources.Qic = 2;
				});

			// The engine refuses it with a KeyNotFoundException (Transdim has no terraforming cost), listed in LATER.md
			var refusal = g.Refuses(Race.Terrans, new ColonizePlanetAction { TargetHexId = "1-10" });

			g.Expect("exception refusing the mine", typeof(KeyNotFoundException), refusal.ExceptionType);
		}

		[Fact]
		[Trait("Rule", "ACT-MINE-19")]
		public void MineThePlayerCannotPayInFullIsRefused()
		{
			// RB p.11: the action is paid in full at once or not taken. The Desert planet 3-18, next to 3-16, needs 3 steps for
			// the Terrans (RB p.12) at 3 ore each (level 0, RB p.22) and the mine's 1 ore and 2 credits: 10 ore. 9 ore are
			// refused; so are 10 ore with 1 credit
			var g = RuleGame.Start(Race.Terrans, Race.Taklons)
				.SkipSetupWithDefaults()
				.Edit(Race.Terrans, state =>
				{
					state.Resources.Ores = 9;
					state.Resources.Credits = 15;
				});
			g.Refuses(Race.Terrans, new ColonizePlanetAction { TargetHexId = "3-18" }, "ores");

			g.Edit(Race.Terrans, state =>
			{
				state.Resources.Ores = 10;
				state.Resources.Credits = 1;
			});

			g.Refuses(Race.Terrans, new ColonizePlanetAction { TargetHexId = "3-18" }, "credits");
		}

		/// <summary>Terrans and Taklons in round 1, the Terrans with mines on these hexes too and resources for any mine.</summary>
		private static RuleGame WithMinesOn(params string[] hexIds)
		{
			var g = RuleGame.Start(Race.Terrans, Race.Taklons).SkipSetupWithDefaults();
			foreach (var hexId in hexIds)
			{
				g.PlaceBuilding(Race.Terrans, hexId, BuildingType.Mine);
			}
			return g.Edit(Race.Terrans, state =>
			{
				state.Resources.Ores = 20;
				state.Resources.Credits = 20;
			});
		}
	}
}
