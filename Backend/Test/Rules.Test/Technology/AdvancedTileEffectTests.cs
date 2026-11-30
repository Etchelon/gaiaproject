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
	/// What the advanced tech tiles do (RB p.2, p.24). The game of TechSteps. A tile with an immediate effect is taken by play
	/// (TechSteps.ReadyForAdvancedTile, which gives the Terrans one federation token); the others are given by the shortcut.
	/// The Terrans' starting mines stand on the Terra planets 1-7 (sector 1) and 3-16 (sector 3). Other planets: Terra 4-15
	/// (sector 4) next to the Swamp planet 4-12; Ice 3-12 and Oxide 4-4; Gaia 3-6 and 7outlined-4. Round 1's scoring tile pays
	/// for terraforming steps only (RB p.24).
	/// </summary>
	public class AdvancedTileEffectTests
	{
		[Fact]
		[Trait("Rule", "TILE-ADV-10")]
		public void PassingGivesThreeVpPerFederationToken()
		{
			// RB p.2, p.24: when passing, 3 VP per federation token owned. Two tokens: 6. The Terrans' booster gives no VP for passing (RB p.23)
			var g = TechSteps.GiveAdvancedTile(TechSteps.Start()
				.Edit(Race.Terrans, state =>
				{
					state.FederationTokens.Add(FederationToken.FromBonus(FederationTokenType.Credits));
					state.FederationTokens.Add(new FederationToken { Type = FederationTokenType.Ores, UsedForTechOrAdvancedTile = true });
				}), Race.Terrans, AdvancedTechnologyTileType.Pass3PointsPerFederation);
			var points = g.Player(Race.Terrans).State.Points;

			g.Play(Race.Terrans, Pass(FreeBooster(g)));

			g.Expect("Terrans VP gained by passing", 6, g.Player(Race.Terrans).State.Points - points);
		}

		[Fact]
		[Trait("Rule", "TILE-ADV-11")]
		public void TwoVpForEachResearchStep()
		{
			// RB p.2, p.24: 2 VP each time the player advances in an area
			var g = TechSteps.GiveAdvancedTile(TechSteps.Start(), Race.Terrans, AdvancedTechnologyTileType.Passive2PointsPerResearchStep)
				.Edit(Race.Terrans, state => state.Resources.Knowledge = 4);
			var points = g.Player(Race.Terrans).State.Points;

			g.Play(Race.Terrans, new ResearchTechnologyAction { TrackId = ResearchTrackType.Science });

			g.Expect("Terrans VP gained", 2, g.Player(Race.Terrans).State.Points - points);
		}

		[Fact]
		[Trait("Rule", "TILE-ADV-12")]
		public void TheSpecialActionGivesOneQicAndFiveCreditsOncePerRound()
		{
			// RB p.2, p.24: special action, 1 Q.I.C. and 5 credits; RB p.16: once per round. After the Taklons pass the Terrans cannot use it again
			var g = TechSteps.GiveAdvancedTile(TechSteps.Start(), Race.Terrans, AdvancedTechnologyTileType.ActionGain1Qic5Credits)
				.Edit(Race.Terrans, state =>
				{
					state.Resources.Ores = 5;
					state.Resources.Credits = 5;
					state.Resources.Knowledge = 5;
				});
			var before = g.Player(Race.Terrans).State.Resources.Clone();

			g.Play(Race.Terrans, Use(AdvancedTechnologyTileType.ActionGain1Qic5Credits));
			var after = g.Player(Race.Terrans).State.Resources;
			g.Expect("Terrans Q.I.C. gained", 1, after.Qic - before.Qic);
			g.Expect("Terrans credits gained", 5, after.Credits - before.Credits);
			g.Play(Race.Terrans, new PassTurnAction());
			g.Play(Race.Taklons, Pass(FreeBooster(g)));

			g.Refuses(Race.Terrans, Use(AdvancedTechnologyTileType.ActionGain1Qic5Credits), "already used");
		}

		[Fact]
		[Trait("Rule", "TILE-ADV-13")]
		public void TwoVpPerMineAtOnce()
		{
			// RB p.2: 2 VP per mine on the board. The two starting mines and one on 4-15: 6
			var g = TechSteps.ReadyForAdvancedTile(TechSteps.Start()
				.PlaceBuilding(Race.Terrans, "4-15", BuildingType.Mine), Race.Terrans, AdvancedTechnologyTileType.Immediate2PointsPerMine);
			var before = g.Player(Race.Terrans).State.Clone();

			g.Play(Race.Terrans, TechSteps.Advanced(AdvancedTechnologyTileType.Immediate2PointsPerMine));

			g.Expect("Terrans VP gained", 6, g.Player(Race.Terrans).State.Points - before.Points);
		}

		[Fact]
		[Trait("Rule", "TILE-ADV-13")]
		public void TheLostPlanetCountsAsAMineForTwoVpPerMine()
		{
			// RB p.22: the Lost Planet counts as a planet with a mine. The Terrans research Navigation to level 5 and place it on
			// 3-17, end the turn (the Taklons have passed), then take the tile: the two starting mines and the Lost Planet, 6 VP
			var g = TechSteps.Start();
			Research.ResearchSteps.StepTo(g, ResearchTrackType.Navigation, 5);
			g.Play(Race.Terrans, new PlaceLostPlanetAction { HexId = "3-17" });
			g.Play(Race.Terrans, new PassTurnAction());
			TechSteps.ReadyForAdvancedTile(g, Race.Terrans, AdvancedTechnologyTileType.Immediate2PointsPerMine);
			var before = g.Player(Race.Terrans).State.Points;

			g.Play(Race.Terrans, TechSteps.Advanced(AdvancedTechnologyTileType.Immediate2PointsPerMine));

			g.Expect("Terrans VP gained", 6, g.Player(Race.Terrans).State.Points - before);
		}

		[Fact]
		[Trait("Rule", "TILE-ADV-14")]
		public void PassingGivesThreeVpPerResearchLab()
		{
			// RB p.2: when passing, 3 VP per research lab. Research labs on 1-7 and 3-16: 6. The Terrans' booster gives no VP for passing (RB p.23)
			var g = TechSteps.GiveAdvancedTile(TechSteps.Start()
				.PlaceBuilding(Race.Terrans, "1-7", BuildingType.ResearchLab)
				.PlaceBuilding(Race.Terrans, "3-16", BuildingType.ResearchLab), Race.Terrans, AdvancedTechnologyTileType.Pass3PointsPerResearchLab);
			var points = g.Player(Race.Terrans).State.Points;

			g.Play(Race.Terrans, Pass(FreeBooster(g)));

			g.Expect("Terrans VP gained by passing", 6, g.Player(Race.Terrans).State.Points - points);
		}

		[Fact]
		[Trait("Rule", "TILE-ADV-15")]
		public void OneOrePerColonizedSectorAtOnce()
		{
			// RB p.2, p.24: 1 ore per sector with a planet colonized. Sectors 1, 3 and 4 (a mine on 4-15): 3
			var g = TechSteps.ReadyForAdvancedTile(TechSteps.Start()
				.PlaceBuilding(Race.Terrans, "4-15", BuildingType.Mine), Race.Terrans, AdvancedTechnologyTileType.Immediate1OrePerSector);
			var before = g.Player(Race.Terrans).State.Clone();

			g.Play(Race.Terrans, TechSteps.Advanced(AdvancedTechnologyTileType.Immediate1OrePerSector));

			g.Expect("Terrans ore gained", 3, g.Player(Race.Terrans).State.Resources.Ores - before.Resources.Ores);
		}

		[Fact]
		[Trait("Rule", "TILE-ADV-16")]
		public void PassingGivesOneVpPerPlanetType()
		{
			// RB p.2, p.24: when passing, 1 VP per planet type colonized. Terra, Ice (3-12) and Oxide (4-4): 3. The Terrans' booster gives no VP for passing (RB p.23)
			var g = TechSteps.GiveAdvancedTile(TechSteps.Start()
				.PlaceBuilding(Race.Terrans, "3-12", BuildingType.Mine)
				.PlaceBuilding(Race.Terrans, "4-4", BuildingType.Mine), Race.Terrans, AdvancedTechnologyTileType.Pass1PointsPerPlanetType);
			var points = g.Player(Race.Terrans).State.Points;

			g.Play(Race.Terrans, Pass(FreeBooster(g)));

			g.Expect("Terrans VP gained by passing", 3, g.Player(Race.Terrans).State.Points - points);
		}

		[Fact]
		[Trait("Rule", "TILE-ADV-17")]
		public void TwoVpPerGaiaPlanetAtOnce()
		{
			// RB p.2, p.24: 2 VP per Gaia planet colonized. Mines on 3-6 and 7outlined-4: 4
			var g = TechSteps.ReadyForAdvancedTile(TechSteps.Start()
				.PlaceBuilding(Race.Terrans, "3-6", BuildingType.Mine)
				.PlaceBuilding(Race.Terrans, "7outlined-4", BuildingType.Mine), Race.Terrans, AdvancedTechnologyTileType.Immediate2PointsPerGaiaPlanet);
			var before = g.Player(Race.Terrans).State.Clone();

			g.Play(Race.Terrans, TechSteps.Advanced(AdvancedTechnologyTileType.Immediate2PointsPerGaiaPlanet));

			g.Expect("Terrans VP gained", 4, g.Player(Race.Terrans).State.Points - before.Points);
		}

		[Fact]
		[Trait("Rule", "TILE-ADV-18")]
		public void FourVpPerTradingStationAtOnce()
		{
			// RB p.2: 4 VP per trading station. Trading stations on 1-7 and 3-16: 8
			var g = TechSteps.ReadyForAdvancedTile(TechSteps.Start()
				.PlaceBuilding(Race.Terrans, "1-7", BuildingType.TradingStation)
				.PlaceBuilding(Race.Terrans, "3-16", BuildingType.TradingStation), Race.Terrans, AdvancedTechnologyTileType.Immediate4PointsPerTradingStation);
			var before = g.Player(Race.Terrans).State.Clone();

			g.Play(Race.Terrans, TechSteps.Advanced(AdvancedTechnologyTileType.Immediate4PointsPerTradingStation));

			g.Expect("Terrans VP gained", 8, g.Player(Race.Terrans).State.Points - before.Points);
		}

		[Fact]
		[Trait("Rule", "TILE-ADV-19")]
		public void TwoVpPerColonizedSectorAtOnce()
		{
			// RB p.2, p.24: 2 VP per sector with a planet colonized. Sectors 1, 3 and 4 (a mine on 4-15): 6
			var g = TechSteps.ReadyForAdvancedTile(TechSteps.Start()
				.PlaceBuilding(Race.Terrans, "4-15", BuildingType.Mine), Race.Terrans, AdvancedTechnologyTileType.Immediate2PointsPerSector);
			var before = g.Player(Race.Terrans).State.Clone();

			g.Play(Race.Terrans, TechSteps.Advanced(AdvancedTechnologyTileType.Immediate2PointsPerSector));

			g.Expect("Terrans VP gained", 6, g.Player(Race.Terrans).State.Points - before.Points);
		}

		[Fact]
		[Trait("Rule", "TILE-ADV-20")]
		public void TheSpecialActionGivesThreeOreOncePerRound()
		{
			// RB p.2: special action, 3 ore; RB p.16: once per round. After the Taklons pass the Terrans cannot use it again
			var g = TechSteps.GiveAdvancedTile(TechSteps.Start(), Race.Terrans, AdvancedTechnologyTileType.ActionGain3Ores)
				.Edit(Race.Terrans, state =>
				{
					state.Resources.Ores = 5;
					state.Resources.Credits = 5;
					state.Resources.Knowledge = 5;
				});
			var before = g.Player(Race.Terrans).State.Resources.Clone();

			g.Play(Race.Terrans, Use(AdvancedTechnologyTileType.ActionGain3Ores));
			var after = g.Player(Race.Terrans).State.Resources;
			g.Expect("Terrans ore gained", 3, after.Ores - before.Ores);
			g.Play(Race.Terrans, new PassTurnAction());
			g.Play(Race.Taklons, Pass(FreeBooster(g)));

			g.Refuses(Race.Terrans, Use(AdvancedTechnologyTileType.ActionGain3Ores), "already used");
		}

		[Fact]
		[Trait("Rule", "TILE-ADV-21")]
		public void FiveVpPerFederationTokenAtOnce()
		{
			// RB p.2, p.24: 5 VP per federation token owned. The token flipped for the tile and a second one: 10
			var g = TechSteps.ReadyForAdvancedTile(TechSteps.Start()
				.Edit(Race.Terrans, state => state.FederationTokens.Add(FederationToken.FromBonus(FederationTokenType.Ores))), Race.Terrans, AdvancedTechnologyTileType.Immediate5PointsPerFederation);
			var before = g.Player(Race.Terrans).State.Clone();

			g.Play(Race.Terrans, TechSteps.Advanced(AdvancedTechnologyTileType.Immediate5PointsPerFederation));

			g.Expect("Terrans VP gained", 10, g.Player(Race.Terrans).State.Points - before.Points);
		}

		[Fact]
		[Trait("Rule", "TILE-ADV-22")]
		public void TheSpecialActionGivesThreeKnowledgeOncePerRound()
		{
			// RB p.2: special action, 3 knowledge; RB p.16: once per round. After the Taklons pass the Terrans cannot use it again
			var g = TechSteps.GiveAdvancedTile(TechSteps.Start(), Race.Terrans, AdvancedTechnologyTileType.ActionGain3Knowledge)
				.Edit(Race.Terrans, state =>
				{
					state.Resources.Ores = 5;
					state.Resources.Credits = 5;
					state.Resources.Knowledge = 5;
				});
			var before = g.Player(Race.Terrans).State.Resources.Clone();

			g.Play(Race.Terrans, Use(AdvancedTechnologyTileType.ActionGain3Knowledge));
			var after = g.Player(Race.Terrans).State.Resources;
			g.Expect("Terrans knowledge gained", 3, after.Knowledge - before.Knowledge);
			g.Play(Race.Terrans, new PassTurnAction());
			g.Play(Race.Taklons, Pass(FreeBooster(g)));

			g.Refuses(Race.Terrans, Use(AdvancedTechnologyTileType.ActionGain3Knowledge), "already used");
		}

		[Fact]
		[Trait("Rule", "TILE-ADV-23")]
		public void ThreeVpForEachMineBuilt()
		{
			// RB p.2: 3 VP each time a mine is built. A mine on the Terra planet 4-15 needs no terraforming
			var g = TechSteps.GiveAdvancedTile(TechSteps.Start(), Race.Terrans, AdvancedTechnologyTileType.Passive3PointsPerMine)
				.PlaceBuilding(Race.Terrans, "4-12", BuildingType.Mine);
			var points = g.Player(Race.Terrans).State.Points;

			g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = "4-15" });

			g.Expect("Terrans VP gained", 3, g.Player(Race.Terrans).State.Points - points);
		}

		[Fact]
		[Trait("Rule", "TILE-ADV-24")]
		public void ThreeVpForEachTradingStationBuilt()
		{
			// RB p.2: 3 VP each time a trading station is built. The Terrans upgrade their mine on 3-16
			var g = TechSteps.GiveAdvancedTile(TechSteps.Start(), Race.Terrans, AdvancedTechnologyTileType.Passive3PointsPerTradingStation)
				.Edit(Race.Terrans, state =>
				{
					state.Resources.Ores = 10;
					state.Resources.Credits = 20;
				});
			var points = g.Player(Race.Terrans).State.Points;

			g.Play(Race.Terrans, UpgradeTo("3-16", BuildingType.TradingStation));

			g.Expect("Terrans VP gained", 3, g.Player(Race.Terrans).State.Points - points);
		}

		private static UseTechnologyTileAction Use(AdvancedTechnologyTileType tile) => new() { TileId = (int)tile, Advanced = true };
	}
}
