using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Actions;
using Rules.Test.Scenario;
using static Rules.Test.Scenario.RuleSteps;
using Xunit;

namespace Rules.Test.Construction
{
	/// <summary>
	/// Upgrade existing structures: costs, paths and supply (RB p.13). A 2-player game on the 2-player introductory map: the
	/// Terrans' starting mines stand on 1-7 and 3-16, the Taklons' on 1-6 and 2-11. The Taklons' 1-6 is 2 spaces from 1-7;
	/// no Taklons structure is within 2 spaces of 3-16. The Terrans have resources for any upgrade.
	/// </summary>
	public class UpgradeTests
	{
		[Fact]
		[Trait("Rule", "ACT-UPGRADE-01")]
		public void MineToTradingStationCostsSixCreditsAndTwoOre()
		{
			// RB p.13: 6 credits and 2 ore with no opponent's structure within 2 spaces of the mine
			var g = Start();

			var spent = Upgrade(g, "3-16", BuildingType.TradingStation);

			g.Expect("Terrans credits spent", 6, spent.Credits);
			g.Expect("Terrans ore spent", 2, spent.Ores);
		}

		[Fact]
		[Trait("Rule", "ACT-UPGRADE-02")]
		public void MineToTradingStationNearAnOpponentCostsThreeCreditsAndTwoOre()
		{
			// RB p.13: 3 credits and 2 ore when an opponent's structure is within 2 spaces: the Taklons' mine on 1-6
			var g = Start();

			var spent = Upgrade(g, "1-7", BuildingType.TradingStation);

			g.Expect("Terrans credits spent", 3, spent.Credits);
			g.Expect("Terrans ore spent", 2, spent.Ores);
		}

		[Fact]
		[Trait("Rule", "ACT-UPGRADE-03")]
		public void OwnStructuresNearbyDoNotLowerTheTradingStationCost()
		{
			// RB p.13: only an opponent's structure lowers the cost. A Terrans mine on 3-18 stands next to 3-16
			var g = Start().PlaceBuilding(Race.Terrans, "3-18", BuildingType.Mine);

			var spent = Upgrade(g, "3-16", BuildingType.TradingStation);

			g.Expect("Terrans credits spent", 6, spent.Credits);
			g.Expect("Terrans ore spent", 2, spent.Ores);
		}

		[Fact]
		[Trait("Rule", "ACT-UPGRADE-04")]
		public void TradingStationToPlanetaryInstituteCostsSixCreditsAndFourOre()
		{
			// RB p.13
			var g = Start().PlaceBuilding(Race.Terrans, "3-16", BuildingType.TradingStation);

			var spent = Upgrade(g, "3-16", BuildingType.PlanetaryInstitute);

			g.Expect("Terrans credits spent", 6, spent.Credits);
			g.Expect("Terrans ore spent", 4, spent.Ores);
		}

		[Fact]
		[Trait("Rule", "ACT-UPGRADE-05")]
		public void TradingStationToResearchLabCostsFiveCreditsAndThreeOre()
		{
			// RB p.13
			var g = Start().PlaceBuilding(Race.Terrans, "3-16", BuildingType.TradingStation);

			var spent = Upgrade(g, "3-16", BuildingType.ResearchLab);

			g.Expect("Terrans credits spent", 5, spent.Credits);
			g.Expect("Terrans ore spent", 3, spent.Ores);
		}

		[Fact]
		[Trait("Rule", "ACT-UPGRADE-06")]
		public void ResearchLabToAcademyCostsSixCreditsAndSixOre()
		{
			// RB p.13
			var g = Start().PlaceBuilding(Race.Terrans, "3-16", BuildingType.ResearchLab);

			var spent = Upgrade(g, "3-16", BuildingType.AcademyLeft);

			g.Expect("Terrans credits spent", 6, spent.Credits);
			g.Expect("Terrans ore spent", 6, spent.Ores);
		}

		[Fact]
		[Trait("Rule", "ACT-UPGRADE-07")]
		public void AMineCannotSkipTheTradingStation()
		{
			// RB p.13: one upgrade moves a structure up one step; a research lab is two steps above a mine
			var g = Start();

			g.Refuses(Race.Terrans, UpgradeTo("3-16", BuildingType.ResearchLab), "cannot be upgraded");
		}

		[Fact]
		[Trait("Rule", "ACT-UPGRADE-08")]
		public void AMineBecomesOnlyATradingStationAndATradingStationOnlyAnInstituteOrALab()
		{
			// RB p.13: the four upgrades are mine to trading station, trading station to planetary institute or research lab,
			// research lab to academy
			var g = Start().PlaceBuilding(Race.Terrans, "1-7", BuildingType.TradingStation);

			g.Refuses(Race.Terrans, UpgradeTo("3-16", BuildingType.PlanetaryInstitute), "cannot be upgraded");
			g.Refuses(Race.Terrans, UpgradeTo("1-7", BuildingType.AcademyLeft), "cannot be upgraded");
			g.Refuses(Race.Terrans, UpgradeTo("1-7", BuildingType.AcademyRight), "cannot be upgraded");
		}

		[Fact]
		[Trait("Rule", "ACT-UPGRADE-09")]
		public void AnAcademyComesOnlyFromAResearchLab()
		{
			// RB p.13: research lab to academy is the only upgrade that makes an academy. A mine (3-16), a trading station
			// (1-7) and a planetary institute (4-15) cannot become one
			var g = Start()
				.PlaceBuilding(Race.Terrans, "1-7", BuildingType.TradingStation)
				.PlaceBuilding(Race.Terrans, "4-15", BuildingType.PlanetaryInstitute);

			foreach (var hexId in new[] { "3-16", "1-7", "4-15" })
			{
				g.Refuses(Race.Terrans, UpgradeTo(hexId, BuildingType.AcademyLeft), "cannot be upgraded");
				g.Refuses(Race.Terrans, UpgradeTo(hexId, BuildingType.AcademyRight), "cannot be upgraded");
			}
		}

		[Fact]
		[Trait("Rule", "ACT-UPGRADE-10")]
		public void APlayerBuildsAFourthTradingStationButNotAFifth()
		{
			// RB p.3, p.6: 4 trading stations. With 3 on the board, 3-16 becomes the fourth; after the Taklons pass, 1-7
			// cannot become a fifth
			var g = Start()
				.PlaceBuilding(Race.Terrans, "4-12", BuildingType.TradingStation)
				.PlaceBuilding(Race.Terrans, "4-0", BuildingType.TradingStation)
				.PlaceBuilding(Race.Terrans, "4-4", BuildingType.TradingStation);

			g.Play(Race.Terrans, UpgradeTo("3-16", BuildingType.TradingStation));
			g.Play(Race.Terrans, new PassTurnAction());
			g.Play(Race.Taklons, Pass(FreeBooster(g)));

			g.Refuses(Race.Terrans, UpgradeTo("1-7", BuildingType.TradingStation), "spare");
		}

		[Fact]
		[Trait("Rule", "ACT-UPGRADE-10")]
		public void AFourthResearchLabIsRefused()
		{
			// RB p.3, p.6: 3 research labs
			var g = Start()
				.PlaceBuilding(Race.Terrans, "4-12", BuildingType.ResearchLab)
				.PlaceBuilding(Race.Terrans, "4-0", BuildingType.ResearchLab)
				.PlaceBuilding(Race.Terrans, "4-4", BuildingType.ResearchLab)
				.PlaceBuilding(Race.Terrans, "3-16", BuildingType.TradingStation);

			g.Refuses(Race.Terrans, UpgradeTo("3-16", BuildingType.ResearchLab), "spare");
		}

		[Fact]
		[Trait("Rule", "ACT-UPGRADE-10")]
		public void ASecondPlanetaryInstituteIsRefused()
		{
			// RB p.3, p.6: 1 planetary institute
			var g = Start()
				.PlaceBuilding(Race.Terrans, "4-12", BuildingType.PlanetaryInstitute)
				.PlaceBuilding(Race.Terrans, "3-16", BuildingType.TradingStation);

			g.Refuses(Race.Terrans, UpgradeTo("3-16", BuildingType.PlanetaryInstitute), "spare");
		}

		[Fact]
		[Trait("Rule", "ACT-UPGRADE-10")]
		public void EachAcademyIsBuiltOnce()
		{
			// RB p.3, p.6, p.13: 2 academies, one of each kind. With the knowledge academy on the board only the Q.I.C. one is
			// left; with both on the board, none
			var g = Start()
				.PlaceBuilding(Race.Terrans, "4-12", BuildingType.AcademyLeft)
				.PlaceBuilding(Race.Terrans, "3-16", BuildingType.ResearchLab)
				.PlaceBuilding(Race.Terrans, "1-7", BuildingType.ResearchLab);
			g.Refuses(Race.Terrans, UpgradeTo("3-16", BuildingType.AcademyLeft), "spare");

			g.Play(Race.Terrans, UpgradeTo("3-16", BuildingType.AcademyRight));
			ChooseTileBelow(g, Race.Terrans, ResearchTrackType.Terraformation);
			g.Play(Race.Terrans, new PassTurnAction());
			g.Play(Race.Taklons, Pass(FreeBooster(g)));

			g.Refuses(Race.Terrans, UpgradeTo("1-7", BuildingType.AcademyLeft), "spare");
			g.Refuses(Race.Terrans, UpgradeTo("1-7", BuildingType.AcademyRight), "spare");
		}

		[Fact]
		[Trait("Rule", "ACT-UPGRADE-11")]
		public void TheNewStructureLeavesItsRowOfTheFactionBoard()
		{
			// RB p.13: the new structure is taken from its row of the faction board, the leftmost first. The Terrans had no
			// trading station on the board, now one stands on 3-16
			var g = Start();

			g.Play(Race.Terrans, UpgradeTo("3-16", BuildingType.TradingStation));

			g.Expect("Terrans trading stations taken from the faction board", 1, g.Player(Race.Terrans).State.Buildings.TradingStations);
			g.Expect("structure on 3-16", BuildingType.TradingStation, g.Hex("3-16").Buildings.Single().Type);
		}

		[Fact]
		[Trait("Rule", "ACT-UPGRADE-12")]
		public void TheReplacedMineReturnsToTheFactionBoardAndCanBeBuiltAgain()
		{
			// RB p.13: the replaced structure goes back to its row of the faction board. The Terrans have all 8 mines on the
			// board (RB p.3); once 3-16 becomes a trading station, a mine can be built again: on the Terra planet 4-15, next
			// to their mine on 4-12
			var g = Start();
			foreach (var hexId in new[] { "4-12", "2-0", "2-1", "2-7", "4-0", "4-4" })
			{
				g.PlaceBuilding(Race.Terrans, hexId, BuildingType.Mine);
			}

			g.Play(Race.Terrans, UpgradeTo("3-16", BuildingType.TradingStation));
			g.Play(Race.Terrans, new PassTurnAction());
			g.Play(Race.Taklons, Pass(FreeBooster(g)));

			g.Expect("Terrans mines on the board after the upgrade", 7, g.Player(Race.Terrans).State.Buildings.Mines);
			g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = "4-15" });
			g.Expect("structure on 4-15", BuildingType.Mine, g.Hex("4-15").Buildings.Single().Type);
		}

		[Fact]
		[Trait("Rule", "ACT-UPGRADE-01")]
		public void AnUpgradeThePlayerCannotPayIsRefused()
		{
			// RB p.13: the upgrade's credits and ore are spent; with 5 of the 6 credits a trading station on 3-16 is refused
			var g = Start().Edit(Race.Terrans, state => state.Resources.Credits = 5);

			g.Refuses(Race.Terrans, UpgradeTo("3-16", BuildingType.TradingStation), "credits");
		}

		[Fact]
		[Trait("Rule", "ACT-UPGRADE-19")]
		public void OnlyAStructureOfThePlayerCanBeUpgraded()
		{
			// RB p.13: an upgrade replaces one of the player's structures. The empty Desert planet 3-18 and the Taklons' mine on
			// 1-6 hold none of the Terrans'
			var g = Start();

			g.Refuses(Race.Terrans, UpgradeTo("3-18", BuildingType.TradingStation), "do not have any building");
			g.Refuses(Race.Terrans, UpgradeTo("1-6", BuildingType.TradingStation), "do not have any building");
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

		private static (int Credits, int Ores) Upgrade(RuleGame g, string hexId, BuildingType type)
		{
			var before = g.Player(Race.Terrans).State.Resources;
			g.Play(Race.Terrans, UpgradeTo(hexId, type));
			var after = g.Player(Race.Terrans).State.Resources;
			return (before.Credits - after.Credits, before.Ores - after.Ores);
		}
	}
}
