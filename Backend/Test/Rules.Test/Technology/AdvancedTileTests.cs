using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Players;
using Rules.Test.Scenario;
using static Rules.Test.Scenario.RuleSteps;
using Xunit;

namespace Rules.Test.Technology
{
	/// <summary>
	/// Gaining an advanced tech tile (RB p.13, p.24). The game of TechSteps; the board's advanced tiles above the areas, left to
	/// right (Boards): 1 Q.I.C. and 5 credits action, 3 ore action, 3 knowledge action, 2 VP per mine, 4 VP per trading station,
	/// 5 VP per federation token.
	/// </summary>
	public class AdvancedTileTests
	{
		private const AdvancedTechnologyTileType AboveTerraforming = AdvancedTechnologyTileType.ActionGain1Qic5Credits;

		[Fact]
		[Trait("Rule", "TILE-ADV-01")]
		public void AnAdvancedTileCanBeTakenInsteadOfAStandardOne()
		{
			// RB p.13: instead of a standard tile, an advanced one; no standard tile is gained
			var g = TechSteps.ReadyForAdvancedTile(TechSteps.Start(), Race.Terrans, AboveTerraforming);

			g.Play(Race.Terrans, TechSteps.Advanced(AboveTerraforming));

			var state = g.Player(Race.Terrans).State;
			g.Expect("Terrans advanced tiles", AboveTerraforming.ToString(), string.Join(",", state.AdvancedTechnologyTiles.Select(t => t.Id)));
			g.Expect("Terrans standard tiles", TechSteps.Covered.ToString(), string.Join(",", state.StandardTechnologyTiles.Select(t => t.Id)));
		}

		[Fact]
		[Trait("Rule", "TILE-ADV-02")]
		public void AnAdvancedTileIsRefusedBelowLevelFourOfItsArea()
		{
			// RB p.13: the player's token must stand at level 4 or 5 of the tile's area. The Terrans stand at level 3 of
			// Terraforming and meet the other two conditions
			var g = TechSteps.ReadyForAdvancedTile(TechSteps.Start(), Race.Terrans, AboveTerraforming, level: 3);

			g.Refuses(Race.Terrans, TechSteps.Advanced(AboveTerraforming), "level");
		}

		[Fact]
		[Trait("Rule", "TILE-ADV-02")]
		public void AnAdvancedTileCanBeTakenAtLevelFiveOfItsArea()
		{
			// RB p.13: level 4 or 5; here 5
			var g = TechSteps.ReadyForAdvancedTile(TechSteps.Start(), Race.Terrans, AboveTerraforming, level: 5);

			g.Play(Race.Terrans, TechSteps.Advanced(AboveTerraforming));

			g.Expect("Terrans advanced tiles", 1, g.Player(Race.Terrans).State.AdvancedTechnologyTiles.Count);
		}

		[Fact]
		[Trait("Rule", "TILE-ADV-03")]
		public void AnAdvancedTileFlipsAFederationTokenToItsGraySide()
		{
			// RB p.13: the federation token green side up is flipped to its gray side
			var g = TechSteps.ReadyForAdvancedTile(TechSteps.Start(), Race.Terrans, AboveTerraforming);

			g.Play(Race.Terrans, TechSteps.Advanced(AboveTerraforming));

			g.Expect("Terrans token gray side up", true, g.Player(Race.Terrans).State.FederationTokens.Single().UsedForTechOrAdvancedTile);
		}

		[Fact]
		[Trait("Rule", "TILE-ADV-03")]
		public void AnAdvancedTileIsRefusedWithNoFederationTokenGreenSideUp()
		{
			// RB p.13: a federation token green side up is needed. The Terrans' only token is gray side up already
			var g = TechSteps.ReadyForAdvancedTile(TechSteps.Start(), Race.Terrans, AboveTerraforming)
				.Edit(Race.Terrans, state => state.FederationTokens.Single().UsedForTechOrAdvancedTile = true);

			g.Refuses(Race.Terrans, TechSteps.Advanced(AboveTerraforming), "no matching element");
		}

		[Fact]
		[Trait("Rule", "TILE-ADV-04")]
		public void AnAdvancedTileCoversAnUncoveredStandardTile()
		{
			// RB p.13: the advanced tile goes on one of the player's uncovered standard tiles
			var g = TechSteps.ReadyForAdvancedTile(TechSteps.Start(), Race.Terrans, AboveTerraforming);

			g.Play(Race.Terrans, TechSteps.Advanced(AboveTerraforming));

			var state = g.Player(Race.Terrans).State;
			g.Expect("standard tile covered", true, state.StandardTechnologyTiles.Single(t => t.Id == TechSteps.Covered).CoveredByAdvancedTile);
			g.Expect("advanced tile's covered tile", TechSteps.Covered, state.AdvancedTechnologyTiles.Single().CoveredTile);
		}

		[Fact]
		[Trait("Rule", "TILE-ADV-04")]
		public void AnAdvancedTileIsRefusedWithNoStandardTileToCover()
		{
			// RB p.13: an uncovered standard tile is needed. The Terrans own none
			var g = TechSteps.ReadyForAdvancedTile(TechSteps.Start(), Race.Terrans, AboveTerraforming)
				.Edit(Race.Terrans, state => state.StandardTechnologyTiles.Clear());

			g.Refuses(Race.Terrans, TechSteps.Advanced(AboveTerraforming), "do not have tile");
		}

		[Fact]
		[Trait("Rule", "TILE-ADV-05")]
		public void ACoveredSpecialActionTileCannotBeUsed()
		{
			// RB p.13: a covered standard tile has no effect. The Terrans' 4 power action tile lies under an advanced tile
			var g = TechSteps.GiveAdvancedTile(TechSteps.Start(), Race.Terrans, AdvancedTechnologyTileType.ActionGain3Ores, StandardTechnologyTileType.ActionGain4Power);

			g.Refuses(Race.Terrans, new UseTechnologyTileAction { TileId = (int)StandardTechnologyTileType.ActionGain4Power }, "covered");
		}

		[Fact]
		[Trait("Rule", "TILE-ADV-05")]
		public void ACoveredGaiaPlanetTileGivesNoVp()
		{
			// RB p.13: a covered standard tile has no effect. The Terrans' tile of 3 VP per Gaia planet mine (RB p.24) lies under
			// an advanced tile of the 3 ore action; their mine on the Gaia planet 3-6 (1 Q.I.C., and 1 for range, RB p.11) earns
			// nothing from it, and round 1's scoring tile pays for terraforming only (RB p.24). The same mine with another
			// standard tile under the advanced tile earns the same
			foreach (var covered in new[] { StandardTechnologyTileType.Passive3PointsPerGaiaPlanet, TechSteps.Covered })
			{
				var g = TechSteps.GiveAdvancedTile(TechSteps.Start(), Race.Terrans, AdvancedTechnologyTileType.ActionGain3Ores, covered)
					.Edit(Race.Terrans, state => state.Resources.Qic = 2);
				var points = g.Player(Race.Terrans).State.Points;

				g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = "3-6" });

				g.Expect($"Terrans VP gained with {covered} covered", 0, g.Player(Race.Terrans).State.Points - points);
			}
		}

		[Fact]
		[Trait("Rule", "TILE-ADV-05")]
		public void ACoveredIncomeTileGivesNoIncome()
		{
			// RB p.13: a covered standard tile has no effect. The Terrans' 4 credits income tile lies under an advanced tile of
			// the 3 ore action: the next round's income is the same as without it
			var g = TechSteps.GiveAdvancedTile(TechSteps.Start(), Race.Terrans, AdvancedTechnologyTileType.ActionGain3Ores, StandardTechnologyTileType.Income4Coins);
			var control = TechSteps.GiveAdvancedTile(TechSteps.Start(), Race.Terrans, AdvancedTechnologyTileType.ActionGain3Ores, TechSteps.Covered);

			var with = IncomeOfNextRound(g, Race.Terrans, RoundBoosterType.TerraformActionGainCredits);
			var without = IncomeOfNextRound(control, Race.Terrans, RoundBoosterType.TerraformActionGainCredits);

			g.Expect("income the covered tile adds", new IncomeGained(0, 0, 0, 0, 0), with.Minus(without));
		}

		[Theory]
		[Trait("Rule", "TILE-ADV-05")]
		[InlineData(StandardTechnologyTileType.Income4Coins, 0, 4, 0, 0)]
		[InlineData(StandardTechnologyTileType.Income1Knowledge1Coin, 0, 1, 1, 0)]
		[InlineData(StandardTechnologyTileType.Income1Ore1Power, 1, 0, 0, 1)]
		public void AnIncomeTileCoveredInPlayGivesNoMoreIncome(StandardTechnologyTileType incomeTile, int ore, int credits, int knowledge, int power)
		{
			// RB p.13: a covered standard tile has no effect. The Terrans own an income tile (RB p.24: 4 credits; 1 knowledge and
			// 1 credit; 1 ore and 1 power) and take the advanced tile above Terraforming, covering it; in the other game they cover
			// the 7 VP tile instead. Both step in Science (RB p.13). The other game's income is higher by the tile's income
			var covering = CoverInPlay(incomeTile, incomeTile);
			var keeping = CoverInPlay(incomeTile, TechSteps.Covered);

			var covered = IncomeOfNextRound(covering, Race.Terrans, RoundBoosterType.TerraformActionGainCredits);
			var kept = IncomeOfNextRound(keeping, Race.Terrans, RoundBoosterType.TerraformActionGainCredits);

			covering.Expect("income the covered tile no longer gives", new IncomeGained(ore, credits, knowledge, 0, power), kept.Minus(covered));
		}

		[Fact]
		[Trait("Rule", "TILE-ADV-25")]
		public void AnAcademyBuiltAfterTheFourPowerTileIsCoveredIsWorthThree()
		{
			// RB p.24: with an advanced tile on the 4-power tile the institute and the academies are worth 3 again; RB p.14: an
			// academy is worth 3. The Terrans' 4-power tile lies under the 3 ore advanced tile; they upgrade their research lab on
			// 3-16 to an academy, worth 3
			var g = TechSteps.GiveAdvancedTile(TechSteps.Start(), Race.Terrans, AdvancedTechnologyTileType.ActionGain3Ores, StandardTechnologyTileType.PassiveBigBuildingsWorth4Power)
				.PlaceBuilding(Race.Terrans, "3-16", BuildingType.ResearchLab)
				.Edit(Race.Terrans, state =>
				{
					state.Resources.Ores = 15;
					state.Resources.Credits = 15;
				});

			g.Play(Race.Terrans, UpgradeTo("3-16", BuildingType.AcademyLeft));

			g.Expect("power value of the academy on 3-16", 3, g.Hex("3-16").Buildings.Single().PowerValue);
		}

		[Fact]
		[Trait("Rule", "TILE-ADV-06")]
		public void AnAdvancedTileCannotCoverAnotherAdvancedTile()
		{
			// RB p.13: a standard tile holds one advanced tile and an advanced tile is never replaced. The Terrans' 4 power action
			// tile lies under the 3 ore advanced tile; they meet the conditions of the one above Terraforming but cannot put it
			// on that standard tile
			var g = TechSteps.GiveAdvancedTile(TechSteps.Start(), Race.Terrans, AdvancedTechnologyTileType.ActionGain3Ores, StandardTechnologyTileType.ActionGain4Power);
			TechSteps.ReadyForAdvancedTile(g, Race.Terrans, AboveTerraforming);

			g.Refuses(Race.Terrans, TechSteps.Advanced(AboveTerraforming, StandardTechnologyTileType.ActionGain4Power), "already covered");
		}

		[Fact]
		[Trait("Rule", "TILE-ADV-07")]
		public void AnAdvancedTileAdvancesInAnAreaOfThePlayersChoice()
		{
			// RB p.13: taking an advanced tile, the player may advance in any area. The Terrans choose Science, for no knowledge
			var g = TechSteps.ReadyForAdvancedTile(TechSteps.Start(), Race.Terrans, AboveTerraforming);
			g.Play(Race.Terrans, TechSteps.Advanced(AboveTerraforming));
			var knowledge = g.Player(Race.Terrans).State.Resources.Knowledge;

			g.Play(Race.Terrans, new ResearchTechnologyAction { TrackId = ResearchTrackType.Science });

			g.Expect("Terrans level in Science", 1, ResearchLevel(g, Race.Terrans, ResearchTrackType.Science));
			g.Expect("Terrans knowledge spent", 0, knowledge - g.Player(Race.Terrans).State.Resources.Knowledge);
		}

		[Fact]
		[Trait("Rule", "TILE-ADV-08")]
		public void AnAdvancedTileTakenIsNotRefilled()
		{
			// RB p.13: advanced tiles are not refilled. The Terrans take the one above Terraforming in round 1; in round 2 the
			// Taklons, meeting its conditions, are refused it
			var g = TechSteps.ReadyForAdvancedTile(TechSteps.Start(), Race.Terrans, AboveTerraforming);
			g.Play(Race.Terrans, TechSteps.Advanced(AboveTerraforming));
			g.Play(Race.Terrans, new ResearchTechnologyAction { TrackId = ResearchTrackType.Science });
			g.Play(Race.Terrans, new PassTurnAction());
			PassUntilTurnOf(g.SkipToRound(2), Race.Taklons);
			TechSteps.ReadyForAdvancedTile(g, Race.Taklons, AboveTerraforming);

			g.Refuses(Race.Taklons, TechSteps.Advanced(AboveTerraforming), "not available");
		}

		[Fact]
		[Trait("Rule", "TILE-ADV-09")]
		public void CoveringTheBigBuildingsTileBringsTheirPowerValueBackToThree()
		{
			// RB p.24: covering the tile that makes the planetary institute and the academies worth 4 brings them back to 3. The
			// Terrans take that tile with the Q.I.C. action (RB p.23), then cover it with the advanced tile their research lab
			// on 1-7 gives (RB p.13). The federation of the planetary institute on 3-16, a trading station on 3-18 and a mine on
			// 3-12 with a satellite on 3-14 is worth 3 + 2 + 1 = 6 again: refused (RB p.14)
			var g = WithBigBuildingsTile();

			CoverTheBigBuildingsTile(g);

			g.Refuses(Race.Terrans, TechSteps.BigBuildingsFederation(), "enough power");
		}

		[Fact]
		[Trait("Rule", "TILE-ADV-09")]
		public void CoveringTheBigBuildingsTileLeavesFederationsAlreadyFormed()
		{
			// RB p.24: covering the tile does not affect federations already formed. The federation of 7 above, formed while the
			// planetary institute was worth 4, stays the Terrans' with its token after the tile is covered
			var g = WithBigBuildingsTile();
			g.Play(Race.Terrans, TechSteps.BigBuildingsFederation());
			g.Play(Race.Terrans, new PassTurnAction());

			CoverTheBigBuildingsTile(g);

			var state = g.Player(Race.Terrans).State;
			g.Expect("Terrans federation", "3-12,3-14,3-16,3-18", string.Join(",", state.Federations.Single().HexIds.OrderBy(h => h)));
			g.Expect("Terrans federation tokens", 1, state.FederationTokens.Count);
		}

		/// <summary>
		/// The Terrans' planetary institute on 3-16, trading stations on 3-18 and 1-7, mine on 3-12, and level 4 of Terraforming.
		/// They take the big buildings tile with the Q.I.C. action, step in Science and end their turn; the Taklons pass.
		/// </summary>
		/// <summary>
		/// The Terrans, owning the income tile, take the advanced tile above Terraforming by the Q.I.C. action, covering the tile
		/// given, step in Science and end their turn.
		/// </summary>
		private static RuleGame CoverInPlay(StandardTechnologyTileType incomeTile, StandardTechnologyTileType covered)
		{
			var g = TechSteps.Start().GiveTechnologyTile(Race.Terrans, (int)incomeTile, advanced: false);
			TechSteps.ReadyForAdvancedTile(g, Race.Terrans, AboveTerraforming);
			g.Play(Race.Terrans, TechSteps.Advanced(AboveTerraforming, covered));
			g.Play(Race.Terrans, new ResearchTechnologyAction { TrackId = ResearchTrackType.Science });
			g.Play(Race.Terrans, new PassTurnAction());
			return g;
		}

		private static RuleGame WithBigBuildingsTile()
		{
			var g = TechSteps.Start()
				.PlaceBuilding(Race.Terrans, "3-16", BuildingType.PlanetaryInstitute)
				.PlaceBuilding(Race.Terrans, "3-18", BuildingType.TradingStation)
				.PlaceBuilding(Race.Terrans, "3-12", BuildingType.Mine)
				.PlaceBuilding(Race.Terrans, "1-7", BuildingType.TradingStation)
				.Edit(Race.Terrans, state =>
				{
					state.ResearchAdvancements.Single(a => a.Track == ResearchTrackType.Terraformation).Steps = 4;
					state.Resources.Qic = 4;
					state.Resources.Ores = 15;
					state.Resources.Credits = 30;
				});
			g.Play(Race.Terrans, new QicAction { ActionId = QicActionType.GainTechnologyTile });
			g.Play(Race.Terrans, TechSteps.Standard(StandardTechnologyTileType.PassiveBigBuildingsWorth4Power));
			g.Play(Race.Terrans, new ResearchTechnologyAction { TrackId = ResearchTrackType.Science });
			g.Play(Race.Terrans, new PassTurnAction());
			g.Play(Race.Taklons, Pass(FreeBooster(g)));
			return g;
		}

		/// <summary>
		/// The Terrans upgrade 1-7 to a research lab and take the advanced tile above Terraforming over the big buildings tile,
		/// flipping a federation token (given when they have none green), step in Science and end their turn.
		/// </summary>
		private static void CoverTheBigBuildingsTile(RuleGame g)
		{
			if (g.Player(Race.Terrans).State.FederationTokens.All(t => t.UsedForTechOrAdvancedTile))
			{
				g.Edit(Race.Terrans, state => state.FederationTokens.Add(FederationToken.FromBonus(FederationTokenType.Ores)));
			}
			g.Play(Race.Terrans, UpgradeTo("1-7", BuildingType.ResearchLab));
			g.Play(Race.Terrans, TechSteps.Advanced(AboveTerraforming, StandardTechnologyTileType.PassiveBigBuildingsWorth4Power));
			g.Play(Race.Terrans, new ResearchTechnologyAction { TrackId = ResearchTrackType.Science });
			g.Play(Race.Terrans, new PassTurnAction());
		}
	}
}
