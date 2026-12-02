using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Board;
using GaiaProject.Engine.Model.Players;
using Rules.Test.Scenario;
using Xunit;
using static Rules.Test.Federations.FederationSteps;
using static Rules.Test.Races.RaceSteps;
using static Rules.Test.Scenario.RuleSteps;

namespace Rules.Test.Races
{
	/// <summary>
	/// The Lantids (RB p.20; FAQ "If an effect allows players to gain points for colonizing Gaia planets"). Their faction
	/// board, as printed: 4 ore, 13 credits, 3 knowledge and 1 Q.I.C., 4 power tokens in area I and none in area II, no
	/// research level. A 2-player game on the 2-player
	/// introductory map, the Lantids first: their starting mines stand on the Terra planets 1-7 and 3-16, the Geodens' on 1-17
	/// and 5outlined-16. The Desert planet 3-18 touches 3-16; the Gaia planet 3-6 is 2 spaces from 3-16.
	/// </summary>
	public class LantidsTests
	{
		[Fact]
		[Trait("Rule", "RACE-LANTIDS-01")]
		public void TheLantidsStartWithTheirFactionBoardsResources()
		{
			// RB p.6: ore, knowledge and credits on the printed starting spaces of the resource track (4, 3 and 13 on the
			// Lantids' board), the Q.I.C. below the name (1), the power tokens printed in each area (4 in area I, 0 in area II);
			// the board shows no research level
			var g = ChosenFirst(Race.Lantids);

			ExpectResources(g, Race.Lantids, ore: 4, credits: 13, knowledge: 3, qic: 1);
			ExpectStartingPower(g, Race.Lantids, 4, 0, 0);
			ExpectResearchLevels(g, Race.Lantids, null);
		}

		[Fact]
		[Trait("Rule", "RACE-LANTIDS-02")]
		public void TheLantidsHomePlanetTypeIsTerra()
		{
			// RB p.20: the Lantids' planet type is Terra; RB p.19: starting mines go on planets of the home type
			ExpectHomePlanet(Race.Lantids, Race.Taklons, "1-7", "1-6");
		}

		[Fact]
		[Trait("Rule", "RACE-LANTIDS-03")]
		public void TheLantidsBuildAMineOnAPlanetAnOpponentHasColonized()
		{
			// RB p.20: with the mine action the Lantids may build on a planet an opponent colonized, next to the opponent's
			// structure. The Geodens' mine stands on 3-18, next to the Lantids' 3-16
			var g = Start().PlaceBuilding(Race.Geodens, "3-18", BuildingType.Mine);

			g.Play(Race.Lantids, new ColonizePlanetAction { TargetHexId = "3-18" });

			var buildings = g.Hex("3-18").Buildings;
			g.Expect("structures on 3-18", 2, buildings.Count);
			g.Expect("Lantids structure on 3-18", BuildingType.Mine, buildings.Single(b => b.RaceId == Race.Lantids).Type);
			g.Expect("Geodens structure on 3-18", BuildingType.Mine, buildings.Single(b => b.RaceId == Race.Geodens).Type);
		}

		[Fact]
		[Trait("Rule", "RACE-LANTIDS-03")]
		public void TheLantidsBuildAMineOnAGaiaPlanetAnOpponentHasColonized()
		{
			// RB p.20: the Lantids may build on a planet an opponent colonized, a Gaia planet included. The Geodens' mine stands
			// on the gaiaformed Transdim planet 3-0 (arranged); the Lantids have the Q.I.C. for any range
			var g = Start()
				.EditGame(game => game.BoardState.Map.Hexes.Single(h => h.Id == "3-0").WasGaiaformed = true)
				.PlaceBuilding(Race.Geodens, "3-0", BuildingType.Mine)
				.Edit(Race.Lantids, state => state.Resources.Qic = 6);

			g.Play(Race.Lantids, new ColonizePlanetAction { TargetHexId = "3-0" });

			var buildings = g.Hex("3-0").Buildings;
			g.Expect("structures on 3-0", 2, buildings.Count);
			g.Expect("Lantids structure on 3-0", BuildingType.Mine, buildings.Single(b => b.RaceId == Race.Lantids).Type);
		}

		[Fact]
		[Trait("Rule", "ACT-MINE-21")]
		public void TheLantidsCannotBuildUnderAnOpponentsGaiaformer()
		{
			// RB p.11: only the faction owning the Gaiaformer on a Gaia planet can build a mine there; RB p.20: the Lantids share
			// planets an opponent has colonized, and a Gaiaformer colonizes nothing. The Geodens' Gaiaformer stands on the
			// gaiaformed Transdim planet 3-0 (arranged); the Lantids have the Q.I.C. for any range
			var g = Start()
				.EditGame(game =>
				{
					var geodens = game.Players.Single(p => p.RaceId == Race.Geodens);
					var hex = game.BoardState.Map.Hexes.Single(h => h.Id == "3-0");
					hex.WasGaiaformed = true;
					hex.Buildings.Add(Building.Factory.Create(BuildingType.Gaiaformer, geodens, "3-0", PlanetType.Transdim));
				})
				.Edit(Race.Lantids, state => state.Resources.Qic = 6);

			g.Refuses(Race.Lantids, new ColonizePlanetAction { TargetHexId = "3-0" }, "owned by another player");
		}

		[Fact]
		[Trait("Rule", "RACE-LANTIDS-03")]
		public void TheLantidsBuildAMineOnTheLostPlanetOfAnOpponent()
		{
			// RB p.20: the Lost Planet included. The Taklons play first, reach level 5 of Navigation (RB p.22) and place the Lost
			// Planet on the empty space 1-4, next to their 1-6 and to the Lantids' 1-7; the Lantids then build a mine there
			var g = RuleGame.Start(Race.Taklons, Race.Lantids).SkipSetupWithDefaults()
				.Edit(Race.Taklons, state =>
				{
					state.ResearchAdvancements.Single(a => a.Track == ResearchTrackType.Navigation).Steps = 4;
					state.FederationTokens.Add(FederationToken.FromBonus(FederationTokenType.Credits));
					state.Resources.Knowledge = 4;
				});
			g.Play(Race.Taklons, new ResearchTechnologyAction { TrackId = ResearchTrackType.Navigation });
			g.Play(Race.Taklons, new PlaceLostPlanetAction { HexId = "1-4" });
			g.Play(Race.Taklons, new PassTurnAction());

			g.Play(Race.Lantids, new ColonizePlanetAction { TargetHexId = "1-4" });

			var lantids = g.Hex("1-4").Buildings.SingleOrDefault(b => b.RaceId == Race.Lantids);
			g.Expect("Lantids structure on 1-4", BuildingType.Mine, lantids?.Type);
		}

		[Fact]
		[Trait("Rule", "RACE-LANTIDS-04")]
		public void AMineOnAnOpponentsPlanetMustBeInRange()
		{
			// RB p.11, p.20: the planet must still be within range. The Geodens' starting mine on 1-17 is 2 spaces from the
			// Lantids' 1-7; at level 0 of Navigation and with no Q.I.C. the Lantids' range is 1
			var g = Start().Edit(Race.Lantids, state => state.Resources.Qic = 0);

			g.Refuses(Race.Lantids, new ColonizePlanetAction { TargetHexId = "1-17" }, "out of range");
		}

		[Fact]
		[Trait("Rule", "RACE-LANTIDS-05")]
		public void AMineOnAnOpponentsPlanetCostsOneOreAndTwoCreditsWithNoTerraforming()
		{
			// RB p.20: no terraforming is paid, only the mine's cost, 1 ore and 2 credits (RB p.11). Desert is not the Lantids'
			// home type
			var g = Start().PlaceBuilding(Race.Geodens, "3-18", BuildingType.Mine);
			var before = g.Player(Race.Lantids).State.Resources;

			g.Play(Race.Lantids, new ColonizePlanetAction { TargetHexId = "3-18" });

			var after = g.Player(Race.Lantids).State.Resources;
			g.Expect("Lantids ore spent", 1, before.Ores - after.Ores);
			g.Expect("Lantids credits spent", 2, before.Credits - after.Credits);
			g.Expect("Lantids Q.I.C. spent", 0, before.Qic - after.Qic);
		}

		[Fact]
		[Trait("Rule", "RACE-LANTIDS-06")]
		public void AMineOnAnOpponentsPlanetCountsAsAMineAndOffersPower()
		{
			// RB p.20: it counts as a normal mine: it leaves the faction board, and the players with a structure within 2 spaces
			// may charge as much power as that structure's power value (RB p.17). The Geodens' trading station on 3-12 (power
			// value 2, RB p.14) is 2 spaces from 3-18; their 2 tokens in area I charge the 2 power
			var g = Start()
				.PlaceBuilding(Race.Geodens, "3-18", BuildingType.Mine)
				.PlaceBuilding(Race.Geodens, "3-12", BuildingType.TradingStation)
				.Edit(Race.Geodens, state => SetPower(state, 2, 0, 0));
			var mines = g.Player(Race.Lantids).State.Buildings.Mines;

			g.Play(Race.Lantids, new ColonizePlanetAction { TargetHexId = "3-18" });

			g.Expect("Lantids mines off the faction board", mines + 1, g.Player(Race.Lantids).State.Buildings.Mines);
			g.Expect("Geodens decision after the mine", PendingDecisionType.ChargePower, g.Player(Race.Geodens).Actions.PendingDecision?.Type);
			g.Play(Race.Geodens, new ChargePowerAction { Accepted = true });
			ExpectPower(g, Race.Geodens, 0, 2, 0);
		}

		[Fact]
		[Trait("Rule", "RACE-LANTIDS-06")]
		public void AMineOnAnOpponentsPlanetUncoversItsIncome()
		{
			// RB p.20: it counts as a normal mine for income; RB p.10: a mine taken off the faction board uncovers the ore printed
			// under it. With a third mine on the Terra planet 4-15 (the third space of the Lantids' mine row prints no ore), the
			// mine on 3-18 is the fourth, whose space prints 1 ore
			var with = Start()
				.PlaceBuilding(Race.Lantids, "4-15", BuildingType.Mine)
				.PlaceBuilding(Race.Geodens, "3-18", BuildingType.Mine);
			with.Play(Race.Lantids, new ColonizePlanetAction { TargetHexId = "3-18" });
			with.Play(Race.Lantids, new PassTurnAction());
			var without = Start()
				.PlaceBuilding(Race.Lantids, "4-15", BuildingType.Mine)
				.PlaceBuilding(Race.Geodens, "3-18", BuildingType.Mine);
			without.Play(Race.Lantids, new PassTurnAction());

			var income = IncomeOfNextRound(with, Race.Lantids, RoundBoosterType.TerraformActionGainCredits)
				.Minus(IncomeOfNextRound(without, Race.Lantids, RoundBoosterType.TerraformActionGainCredits));

			with.Expect("Lantids ore income of the mine on 3-18", 1, income.Ore);
		}

		[Fact]
		[Trait("Rule", "RACE-LANTIDS-06")]
		public void AMineOnAnOpponentsPlanetCountsInAFederation()
		{
			// RB p.20: it counts as a normal mine for federations: power value 1 (RB p.14). The Lantids' planetary institute on
			// 3-16 (3), their mine on the Geodens' 3-18 (1) and an academy on 3-12 (3), joined by a satellite on 3-14, which
			// touches all three: 7
			var g = Start()
				.PlaceBuilding(Race.Geodens, "3-18", BuildingType.Mine)
				.PlaceBuilding(Race.Lantids, "3-16", BuildingType.PlanetaryInstitute)
				.PlaceBuilding(Race.Lantids, "3-12", BuildingType.AcademyLeft);
			g.Play(Race.Lantids, new ColonizePlanetAction { TargetHexId = "3-18" });
			g.Play(Race.Lantids, new PassTurnAction());
			PassUntilTurnOf(g, Race.Lantids);

			g.Play(Race.Lantids, Form(new[] { "3-16", "3-18", "3-12" }, new[] { "3-14" }));

			var federation = g.Player(Race.Lantids).State.Federations.Single();
			g.Expect("Lantids federation", "3-12,3-14,3-16,3-18", Members(federation));
			g.Expect("Lantids federation power value", 7, federation.TotalPowerValue);
		}

		[Fact]
		[Trait("Rule", "RACE-LANTIDS-07")]
		public void AMineOnAnOpponentsPlanetCannotBeUpgraded()
		{
			// RB p.20: this mine cannot be upgraded. The Lantids can pay a trading station
			var g = Start().PlaceBuilding(Race.Geodens, "3-18", BuildingType.Mine);
			g.Play(Race.Lantids, new ColonizePlanetAction { TargetHexId = "3-18" });
			g.Play(Race.Lantids, new PassTurnAction());
			PassUntilTurnOf(g, Race.Lantids);
			g.Edit(Race.Lantids, state =>
			{
				state.Resources.Ores = 15;
				state.Resources.Credits = 30;
			});

			g.Refuses(Race.Lantids, UpgradeTo("3-18", BuildingType.TradingStation), "cannot upgrade a parasite");
		}

		[Fact]
		[Trait("Rule", "RACE-LANTIDS-08")]
		public void AMineOnAnOpponentsPlanetAddsNoPlanetType()
		{
			// RB p.20: it does not count for effects about the planet types colonized. The tech tile below Artificial
			// Intelligence gives 1 knowledge per planet type colonized (RB p.24): the Lantids have Terra planets and their mine
			// on the Geodens' Desert planet 3-18, so 1 knowledge. They take it by upgrading their trading station on 1-7 to a
			// research lab (RB p.13), which costs no knowledge
			var g = Start()
				.PlaceBuilding(Race.Geodens, "3-18", BuildingType.Mine)
				.PlaceBuilding(Race.Lantids, "1-7", BuildingType.TradingStation)
				.Edit(Race.Lantids, state =>
				{
					state.Resources.Ores = 15;
					state.Resources.Credits = 30;
				});
			g.Play(Race.Lantids, new ColonizePlanetAction { TargetHexId = "3-18" });
			g.Play(Race.Lantids, new PassTurnAction());
			PassUntilTurnOf(g, Race.Lantids);
			g.Play(Race.Lantids, UpgradeTo("1-7", BuildingType.ResearchLab));
			var before = g.Player(Race.Lantids).State.Resources.Knowledge;

			ChooseTileBelow(g, Race.Lantids, ResearchTrackType.ArtificialIntelligence);

			g.Expect("Lantids knowledge from the tile", 1, g.Player(Race.Lantids).State.Resources.Knowledge - before);
		}

		[Fact]
		[Trait("Rule", "RACE-LANTIDS-09")]
		public void AMineOnAnOpponentsGaiaPlanetScoresNothingForGaiaPlanets()
		{
			// RB p.20, FAQ "If an effect allows players to gain points for colonizing Gaia planets": it does not count for effects
			// about Gaia planets. Round 1's scoring tile gives 3 VP for a mine on a Gaia planet (RB p.24); the Geodens' mine stands on the Gaia planet 3-6, 2 spaces from
			// 3-16, in range with the Lantids' Q.I.C.
			var g = Start()
				.EditGame(game => game.BoardState.ScoringBoard.ScoringTiles.Single(t => t.RoundNumber == 1).Id = RoundScoringTileType.PointsPerGaiaPlanet3)
				.PlaceBuilding(Race.Geodens, "3-6", BuildingType.Mine)
				.Edit(Race.Lantids, state => state.Resources.Qic = 1);
			var vp = g.Player(Race.Lantids).State.Points;

			g.Play(Race.Lantids, new ColonizePlanetAction { TargetHexId = "3-6" });

			g.Expect("Lantids VP for the mine", 0, g.Player(Race.Lantids).State.Points - vp);
		}

		[Fact]
		[Trait("Rule", "RACE-LANTIDS-10")]
		public void WithThePlanetaryInstituteAMineOnAnOpponentsPlanetGivesTwoKnowledge()
		{
			// RB p.20: with their planetary institute, each mine the Lantids build on an opponent's planet gives 2 knowledge
			var g = Start()
				.PlaceBuilding(Race.Lantids, "1-7", BuildingType.PlanetaryInstitute)
				.PlaceBuilding(Race.Geodens, "3-18", BuildingType.Mine);
			var before = g.Player(Race.Lantids).State.Resources.Knowledge;

			g.Play(Race.Lantids, new ColonizePlanetAction { TargetHexId = "3-18" });

			g.Expect("Lantids knowledge gained", 2, g.Player(Race.Lantids).State.Resources.Knowledge - before);
		}

		[Fact]
		[Trait("Rule", "RACE-LANTIDS-06")]
		[Trait("Rule", "TILE-STD-13")]
		public void TheFourPowerTileOfTheLantidsLeavesTheOpponentsInstituteOnASharedPlanetAtThree()
		{
			// RB p.24: the tile raises the power value of the owner's planetary institute and academies to 4; RB p.20: a Lantids
			// mine shares the planet with the opponent's structure. The Lantids, with a mine on the Geodens' institute planet 1-17
			// (arranged), take the tile by the Q.I.C. action (RB p.23): the Geodens' institute stays at 3
			var g = Start()
				.PlaceBuilding(Race.Geodens, "1-17", BuildingType.PlanetaryInstitute)
				.EditGame(game =>
				{
					var lantids = game.Players.Single(p => p.RaceId == Race.Lantids);
					game.BoardState.Map.Hexes.Single(h => h.Id == "1-17").Buildings.Add(Building.Factory.Create(BuildingType.Mine, lantids, "1-17", PlanetType.Volcanic));
					lantids.State.Buildings.Mines += 1;
					lantids.State.Resources.Qic = 4;
				});
			g.Play(Race.Lantids, new QicAction { ActionId = QicActionType.GainTechnologyTile });

			g.Play(Race.Lantids, new ChooseTechnologyTileAction { TileId = (int)StandardTechnologyTileType.PassiveBigBuildingsWorth4Power });

			var institute = g.Hex("1-17").Buildings.Single(b => b.PlayerId == g.Player(Race.Geodens).Id);
			g.Expect("power value of the Geodens' institute on 1-17", 3, institute.PowerValue);
		}

		private static RuleGame Start() => RuleGame.Start(Race.Lantids, Race.Geodens).SkipSetupWithDefaults();
	}
}
