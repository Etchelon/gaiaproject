using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Decisions;
using Rules.Test.Scenario;
using static Rules.Test.Scenario.RuleSteps;
using Xunit;

namespace Rules.Test.Construction
{
	/// <summary>
	/// What an upgrade gives (RB p.13, p.17). A 2-player game on the 2-player introductory map: the Terrans' starting mines
	/// stand on 1-7 and 3-16, the Taklons' on 1-6 and 2-11. The tech tile taken is the standard tile below terraforming.
	/// </summary>
	public class UpgradeRewardTests
	{
		[Fact]
		[Trait("Rule", "ACT-UPGRADE-13")]
		public void UpgradingToAResearchLabGivesATechTileAtOnce()
		{
			// RB p.13: a research lab gives one tech tile immediately, before the turn ends
			var g = Start().PlaceBuilding(Race.Terrans, "3-16", BuildingType.TradingStation);

			g.Play(Race.Terrans, UpgradeTo("3-16", BuildingType.ResearchLab));
			var tile = ChooseTileBelow(g, Race.Terrans, ResearchTrackType.Terraformation);

			g.Expect("Terrans tech tiles", tile.ToString(), TileList(g));
		}

		[Fact]
		[Trait("Rule", "ACT-UPGRADE-14")]
		public void UpgradingToAnAcademyGivesATechTileAtOnce()
		{
			// RB p.13: an academy gives one tech tile immediately
			var g = Start().PlaceBuilding(Race.Terrans, "3-16", BuildingType.ResearchLab);

			g.Play(Race.Terrans, UpgradeTo("3-16", BuildingType.AcademyLeft));
			var tile = ChooseTileBelow(g, Race.Terrans, ResearchTrackType.Terraformation);

			g.Expect("Terrans tech tiles", tile.ToString(), TileList(g));
		}

		[Theory]
		[Trait("Rule", "ACT-UPGRADE-15")]
		[InlineData(BuildingType.AcademyLeft, BuildingType.AcademyRight)]
		[InlineData(BuildingType.AcademyRight, BuildingType.AcademyLeft)]
		public void ThePlayerChoosesWhichAcademyToBuild(BuildingType chosen, BuildingType other)
		{
			// RB p.13: upgrading to an academy, the player decides which of the two to take; the other stays on the board
			var g = Start().PlaceBuilding(Race.Terrans, "3-16", BuildingType.ResearchLab);

			g.Play(Race.Terrans, UpgradeTo("3-16", chosen));

			var buildings = g.Player(Race.Terrans).State.Buildings;
			g.Expect("structure on 3-16", chosen, g.Hex("3-16").Buildings.Single().Type);
			g.Expect($"{other} built", false, other == BuildingType.AcademyLeft ? buildings.AcademyLeft : buildings.AcademyRight);
		}

		[Fact]
		[Trait("Rule", "ACT-UPGRADE-16")]
		public void TheQicAcademyGivesOneQicOncePerRound()
		{
			// RB p.13, p.16: the Q.I.C. academy's special action gains 1 Q.I.C., once per round. After using it the Terrans
			// end their turn; the Taklons pass, and the Terrans cannot use it again this round
			var g = Start().PlaceBuilding(Race.Terrans, "3-16", BuildingType.AcademyRight);
			var qic = g.Player(Race.Terrans).State.Resources.Qic;

			g.Play(Race.Terrans, new UseRightAcademyAction());
			g.Expect("Terrans Q.I.C. gained", 1, g.Player(Race.Terrans).State.Resources.Qic - qic);
			g.Play(Race.Terrans, new PassTurnAction());
			g.Play(Race.Taklons, Pass(FreeBooster(g)));

			g.Refuses(Race.Terrans, new UseRightAcademyAction(), "already used");
		}

		[Fact]
		[Trait("Rule", "ACT-UPGRADE-17")]
		public void ThePlanetaryInstituteUnlocksTheFactionAction()
		{
			// RB p.13, p.20: the planetary institute unlocks the faction's ability or action. The Ambas' is an action that swaps
			// the institute with one of their mines: refused before the upgrade, played after it. The Ambas upgrade their
			// trading station on 2-11, end the turn, the Terrans pass, and the Ambas swap with their mine on 1-6
			var g = RuleGame.Start(Race.Ambas, Race.Terrans)
				.SkipSetupWithDefaults()
				.PlaceBuilding(Race.Ambas, "2-11", BuildingType.TradingStation)
				.Edit(Race.Ambas, state =>
				{
					state.Resources.Ores = 10;
					state.Resources.Credits = 20;
				});
			g.Refuses(Race.Ambas, new AmbasSwapPlanetaryInstituteAndMineAction { HexId = "1-6" });

			g.Play(Race.Ambas, UpgradeTo("2-11", BuildingType.PlanetaryInstitute));
			g.Play(Race.Ambas, new PassTurnAction());
			g.Play(Race.Terrans, Pass(FreeBooster(g)));
			g.Play(Race.Ambas, new AmbasSwapPlanetaryInstituteAndMineAction { HexId = "1-6" });

			g.Expect("structure on 1-6", BuildingType.PlanetaryInstitute, g.Hex("1-6").Buildings.Single().Type);
			g.Expect("structure on 2-11", BuildingType.Mine, g.Hex("2-11").Buildings.Single().Type);
		}

		[Fact]
		[Trait("Rule", "ACT-UPGRADE-18")]
		public void AnUpgradeOffersPowerToNeighbours()
		{
			// RB p.17: each upgrade lets the other players with a structure within 2 spaces charge power, as much as the power
			// value of their structure there. The Taklons' trading station on 1-6 (power value 2, RB p.14) is 2 spaces from
			// 1-7, which the Terrans upgrade
			var g = Start().PlaceBuilding(Race.Taklons, "1-6", BuildingType.TradingStation);

			g.Play(Race.Terrans, UpgradeTo("1-7", BuildingType.TradingStation));

			var decision = g.Player(Race.Taklons).Actions.PendingDecision as ChargePowerDecision;
			g.Expect("Taklons offered power", true, decision != null);
			g.Expect("Taklons power offered", 2, decision!.Amount);
		}

		private static RuleGame Start()
		{
			return RuleGame.Start(Race.Terrans, Race.Taklons)
				.SkipSetupWithDefaults()
				.Edit(Race.Terrans, state =>
				{
					state.Resources.Ores = 15;
					state.Resources.Credits = 30;
				});
		}

		private static string TileList(RuleGame g)
		{
			return string.Join(",", g.Player(Race.Terrans).State.StandardTechnologyTiles.Select(t => t.Id));
		}
	}
}
