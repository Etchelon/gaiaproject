using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Players;
using GaiaProject.Engine.Model.Board;
using GaiaProject.Engine.Model.Decisions;
using Rules.Test.Scenario;
using static Rules.Test.Scenario.RuleSteps;
using Xunit;

namespace Rules.Test.Research
{
	/// <summary>
	/// The Lost Planet of Navigation level 5 (RB p.22). The game of ResearchSteps. Empty spaces: 3-17 at 2 from the Terrans'
	/// planet 3-16, 1-4 next to both the Terrans' 1-7 and the Taklons' 1-6, 4-13 at 5 from the Terrans' planets.
	/// </summary>
	public class LostPlanetTests
	{
		[Fact]
		[Trait("Rule", "RESEARCH-11")]
		public void LevelFivePlacesTheLostPlanetAtOnceOnAnEmptySpace()
		{
			// RB p.22: reaching level 5 the player places the Lost Planet at once, on an empty space
			var g = AtNavigationFive(ResearchSteps.Start());

			g.Expect("Terrans decision after the step", PendingDecisionType.PlaceLostPlanet, g.Player(Race.Terrans).Actions.PendingDecision?.Type);
			g.Play(Race.Terrans, new PlaceLostPlanetAction { HexId = "3-17" });

			g.Expect("structure on 3-17", BuildingType.LostPlanet, g.Hex("3-17").Buildings.Single().Type);
		}

		[Fact]
		[Trait("Rule", "RESEARCH-11")]
		public void TheLostPlanetCannotGoOnAPlanet()
		{
			// RB p.22: only a space with no planet. The Desert planet 3-18 is next to 3-16
			var g = AtNavigationFive(ResearchSteps.Start());

			g.Refuses(Race.Terrans, new PlaceLostPlanetAction { HexId = "3-18" }, "not a space hex");
		}

		[Fact]
		[Trait("Rule", "RESEARCH-11")]
		[Trait("Status", "KnownBug")]
		public void TheLostPlanetCannotGoOnASatellite()
		{
			// RB p.22: only a space with no satellite. A Taklons satellite stands on 3-17
			var g = AtNavigationFive(ResearchSteps.Start()).EditGame(game =>
			{
				var taklons = game.Players.Single(p => p.RaceId == Race.Taklons);
				game.BoardState.Map.Hexes.Single(h => h.Id == "3-17").Buildings.Add(Building.Factory.Create(BuildingType.Satellite, taklons, "3-17", null));
			});

			g.Refuses(Race.Terrans, new PlaceLostPlanetAction { HexId = "3-17" }, "satellite");
		}

		[Fact]
		[Trait("Rule", "RESEARCH-11")]
		public void TheLostPlanetCannotGoOnASpaceStation()
		{
			// RB p.22: only a space with no space station. The Terrans play against the Ivits, whose space station stands on 3-17,
			// 2 spaces from 3-16 (arranged)
			var g = RuleGame.Start(Race.Terrans, Race.Ivits).SkipSetupWithDefaults().EditGame(game =>
			{
				var ivits = game.Players.Single(p => p.RaceId == Race.Ivits);
				game.BoardState.Map.Hexes.Single(h => h.Id == "3-17").Buildings.Add(Building.Factory.Create(BuildingType.IvitsSpaceStation, ivits, "3-17", null));
			});
			AtNavigationFive(g);

			g.Refuses(Race.Terrans, new PlaceLostPlanetAction { HexId = "3-17" }, "space station");
		}

		[Fact]
		[Trait("Rule", "RESEARCH-12")]
		public void TheLostPlanetGoesWithinRangeLikeAMine()
		{
			// RB p.22: the space must be in range as for a mine; RB p.11: range 4 at level 5, each Q.I.C. adds 2. 4-13, at 5, is
			// refused without Q.I.C. and placed for 1
			var g = AtNavigationFive(ResearchSteps.Start()).Edit(Race.Terrans, state => state.Resources.Qic = 0);
			g.Refuses(Race.Terrans, new PlaceLostPlanetAction { HexId = "4-13" }, "out of range");

			g.Edit(Race.Terrans, state => state.Resources.Qic = 1);
			g.Play(Race.Terrans, new PlaceLostPlanetAction { HexId = "4-13" });

			g.Expect("structure on 4-13", BuildingType.LostPlanet, g.Hex("4-13").Buildings.Single().Type);
			g.Expect("Terrans Q.I.C. left", 0, g.Player(Race.Terrans).State.Resources.Qic);
		}

		[Fact]
		[Trait("Rule", "RESEARCH-13")]
		public void PlacingTheLostPlanetScoresLikeAMine()
		{
			// RB p.22: placing it counts as building a mine, so round 3's scoring tile of 2 VP per mine (RB p.24) pays
			var g = AtNavigationFive(ResearchSteps.Start().SkipToRound(3));
			var points = g.Player(Race.Terrans).State.Points;

			g.Play(Race.Terrans, new PlaceLostPlanetAction { HexId = "3-17" });

			g.Expect("round scoring tile", RoundScoringTileType.PointsPerMine2, g.Game.BoardState.ScoringBoard.ScoringTiles.Single(t => t.RoundNumber == 3).Id);
			g.Expect("Terrans VP gained", 2, g.Player(Race.Terrans).State.Points - points);
		}

		[Fact]
		[Trait("Rule", "RESEARCH-13")]
		public void PlacingTheLostPlanetOffersPowerToNeighbours()
		{
			// RB p.22: placing it counts as building a mine, so the neighbours may charge power (RB p.17) by the power value of
			// their structures within 2 spaces: the Taklons' trading station on 1-6, next to 1-4, is worth 2 (RB p.14)
			var g = AtNavigationFive(ResearchSteps.Start().PlaceBuilding(Race.Taklons, "1-6", BuildingType.TradingStation));

			g.Play(Race.Terrans, new PlaceLostPlanetAction { HexId = "1-4" });

			var offer = g.Player(Race.Taklons).Actions.PendingDecision as ChargePowerDecision;
			g.Expect("Taklons offered power", true, offer != null);
			g.Expect("Taklons power offered", 2, offer!.Amount);
		}

		[Fact]
		[Trait("Rule", "RESEARCH-14")]
		[Trait("Rule", "ACT-POWERQIC-20")]
		public void TheLostPlanetIsTheirsAndCountsAsAPlanetTypeOfItsOwn()
		{
			// RB p.22: the Lost Planet is colonized by the player who placed it and is a planet type of its own; RB p.23: the
			// Q.I.C. action of 2 Q.I.C. gives 3 VP and 1 per planet type, the Lost Planet included. Terra and the Lost Planet:
			// 3 + 2
			var g = AtNavigationFive(ResearchSteps.Start());
			g.Play(Race.Terrans, new PlaceLostPlanetAction { HexId = "3-17" });
			g.Play(Race.Terrans, new PassTurnAction());
			g.Edit(Race.Terrans, state => state.Resources.Qic = 2);
			var points = g.Player(Race.Terrans).State.Points;

			g.Play(Race.Terrans, new QicAction { ActionId = QicActionType.GainPointsPerPlanetTypes });

			g.Expect("owner of the structure on 3-17", g.Player(Race.Terrans).Id, g.Hex("3-17").Buildings.Single().PlayerId);
			g.Expect("Terrans VP gained", 5, g.Player(Race.Terrans).State.Points - points);
		}

		[Fact]
		[Trait("Rule", "RESEARCH-15")]
		public void TheMineOnTheLostPlanetCannotBeUpgraded()
		{
			// RB p.22: the mine on the Lost Planet stays a mine. The Terrans have plenty for a trading station
			var g = AtNavigationFive(ResearchSteps.Start());
			g.Play(Race.Terrans, new PlaceLostPlanetAction { HexId = "3-17" });
			g.Play(Race.Terrans, new PassTurnAction());
			g.Edit(Race.Terrans, state =>
			{
				state.Resources.Ores = 15;
				state.Resources.Credits = 30;
			});

			g.Refuses(Race.Terrans, UpgradeTo("3-17", BuildingType.TradingStation), "cannot be upgraded");
		}

		/// <summary>The Terrans research Navigation to level 5 and are asked where to place the Lost Planet.</summary>
		private static RuleGame AtNavigationFive(RuleGame g)
		{
			ResearchSteps.StepTo(g, ResearchTrackType.Navigation, 5);
			return g;
		}
	}
}
