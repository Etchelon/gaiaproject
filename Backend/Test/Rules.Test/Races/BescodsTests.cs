using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Players;
using Rules.Test.Scenario;
using Xunit;
using static Rules.Test.Federations.FederationSteps;
using static Rules.Test.Races.RaceSteps;
using static Rules.Test.Scenario.RuleSteps;

namespace Rules.Test.Races
{
	/// <summary>
	/// The Bescods (RB p.6, p.21). Their faction board, as printed: 4 ore, 15 credits, 1 knowledge and 1 Q.I.C., 2 power tokens
	/// in area I and 4 in area II, no research level; the academies stand above the trading stations and the planetary
	/// institute above the research labs, the trading stations uncover 1 knowledge each and the research labs 3, 4 and 5
	/// credits. 2-player games on the 2-player introductory map: the Bescods' starting mines stand on the Titanium planets 2-0
	/// and 3-10, the Geodens' on 1-17 and 5outlined-16.
	/// </summary>
	public class BescodsTests
	{
		[Fact]
		[Trait("Rule", "RACE-BESCODS-01")]
		public void TheBescodsStartWithTheirFactionBoardsResources()
		{
			// RB p.6: ore, knowledge and credits on the printed starting spaces of the resource track (4, 1 and 15 on the
			// Bescods' board), the Q.I.C. below the name (1), the power tokens printed in each area (2 in area I, 4 in area II);
			// the board shows no research level
			var g = ChosenFirst(Race.Bescods);

			ExpectResources(g, Race.Bescods, ore: 4, credits: 15, knowledge: 1, qic: 1);
			ExpectStartingPower(g, Race.Bescods, 2, 4, 0);
			ExpectResearchLevels(g, Race.Bescods, null);
		}

		[Fact]
		[Trait("Rule", "RACE-BESCODS-02")]
		public void TheBescodsHomePlanetTypeIsTitanium()
		{
			// RB p.21: the Bescods' planet type is Titanium; RB p.19: starting mines go on planets of the home type. 2-0 is
			// Titanium, 2-1 Volcanic
			ExpectHomePlanet(Race.Bescods, Race.Geodens, "2-0", "2-1");
		}

		[Fact]
		[Trait("Rule", "RACE-BESCODS-03")]
		public void TheBescodsTradingStationUncoversKnowledgeNotCredits()
		{
			// RB p.21: the incomes of trading stations and research labs are swapped on the Bescods' board: the first trading
			// station uncovers 1 knowledge (RB p.10), where other boards print 3 credits. Round 2's income with a trading
			// station on 3-10, less the same income with the mine there
			var with = Start().PlaceBuilding(Race.Bescods, "3-10", BuildingType.TradingStation);

			var income = IncomeOfNextRound(with, Race.Bescods, RoundBoosterType.TerraformActionGainCredits)
				.Minus(IncomeOfNextRound(Start(), Race.Bescods, RoundBoosterType.TerraformActionGainCredits));

			with.Expect("Bescods knowledge income of the trading station", 1, income.Knowledge);
			with.Expect("Bescods credit income of the trading station", 0, income.Credits);
		}

		[Fact]
		[Trait("Rule", "RACE-BESCODS-03")]
		public void TheBescodsResearchLabUncoversCreditsNotKnowledge()
		{
			// RB p.21: the first research lab on the Bescods' board uncovers 3 credits (RB p.10), where other boards print 1
			// knowledge. Round 2's income with a research lab on 3-10, less the same income with the mine there
			var with = Start().PlaceBuilding(Race.Bescods, "3-10", BuildingType.ResearchLab);

			var income = IncomeOfNextRound(with, Race.Bescods, RoundBoosterType.TerraformActionGainCredits)
				.Minus(IncomeOfNextRound(Start(), Race.Bescods, RoundBoosterType.TerraformActionGainCredits));

			with.Expect("Bescods credit income of the research lab", 3, income.Credits);
			with.Expect("Bescods knowledge income of the research lab", 0, income.Knowledge);
		}

		[Fact]
		[Trait("Rule", "RACE-BESCODS-03")]
		public void TheBescodsPlanetaryInstituteIsUpgradedFromAResearchLab()
		{
			// RB p.21: the planetary institute and the academies swap places on the Bescods' board; RB p.13: the connections
			// of the faction board show which structure upgrades to which, so the Bescods' institute is joined to the research
			// labs and their academies to the trading stations (the other factions: trading station to planetary institute,
			// research lab to academy). A trading station on 3-10 does not become the institute; a research lab on 2-0 does
			var g = Start()
				.PlaceBuilding(Race.Bescods, "3-10", BuildingType.TradingStation)
				.PlaceBuilding(Race.Bescods, "2-0", BuildingType.ResearchLab)
				.Edit(Race.Bescods, Plenty);

			g.Refuses(Race.Bescods, UpgradeTo("3-10", BuildingType.PlanetaryInstitute), "can not upgrade");
			g.Refuses(Race.Bescods, UpgradeTo("2-0", BuildingType.AcademyLeft), "can not upgrade");
			g.Play(Race.Bescods, UpgradeTo("2-0", BuildingType.PlanetaryInstitute));

			g.Expect("structure on 2-0", BuildingType.PlanetaryInstitute, g.Hex("2-0").Buildings.Single().Type);
		}

		[Fact]
		[Trait("Rule", "RACE-BESCODS-03")]
		[Trait("Rule", "RACE-BESCODS-04")]
		public void TheBescodsUpgradeATradingStationToAnAcademyAndTakeATechTile()
		{
			// RB p.21: on the Bescods' board the academies are joined to the trading stations, and upgrading to an academy still
			// gives a tech tile (RB p.13). The trading station on 3-10 becomes an academy; the Bescods take the tile below
			// Economy
			var g = Start()
				.PlaceBuilding(Race.Bescods, "3-10", BuildingType.TradingStation)
				.Edit(Race.Bescods, Plenty);

			g.Play(Race.Bescods, UpgradeTo("3-10", BuildingType.AcademyLeft));
			var tile = ChooseTileBelow(g, Race.Bescods, ResearchTrackType.Economy);

			g.Expect("structure on 3-10", BuildingType.AcademyLeft, g.Hex("3-10").Buildings.Single().Type);
			g.Expect("Bescods tile", true, g.Player(Race.Bescods).State.StandardTechnologyTiles.Any(t => t.Id == tile));
		}

		[Fact]
		[Trait("Rule", "RACE-BESCODS-04")]
		public void TheBescodsResearchLabStillGivesATechTile()
		{
			// RB p.21: upgrading to a research lab gives the Bescods a tech tile, as it does every faction (RB p.13)
			var g = Start()
				.PlaceBuilding(Race.Bescods, "3-10", BuildingType.TradingStation)
				.Edit(Race.Bescods, Plenty);

			g.Play(Race.Bescods, UpgradeTo("3-10", BuildingType.ResearchLab));
			var tile = ChooseTileBelow(g, Race.Bescods, ResearchTrackType.Economy);

			g.Expect("Bescods tile", true, g.Player(Race.Bescods).State.StandardTechnologyTiles.Any(t => t.Id == tile));
		}

		[Fact]
		[Trait("Rule", "RACE-BESCODS-05")]
		public void OncePerRoundTheBescodsAdvanceTheirLowestTokenForFree()
		{
			// RB p.21: once per round, as an action, the Bescods advance their lowest-level research token one level without
			// paying knowledge. Terraforming at 0 is the lowest, every other area at 1. A second use in round 1 is refused
			// (with the message of the Ambas' swap, LATER.md); round 2, with every area tied at 1, allows it again
			var g = Start().Edit(Race.Bescods, state => Levels(state, 1, (ResearchTrackType.Terraformation, 0)));
			var knowledge = g.Player(Race.Bescods).State.Resources.Knowledge;

			g.Play(Race.Bescods, new BescodsResearchProgressAction());
			g.Play(Race.Bescods, new ResearchTechnologyAction { TrackId = ResearchTrackType.Terraformation });

			g.Expect("Bescods level in Terraformation", 1, ResearchLevel(g, Race.Bescods, ResearchTrackType.Terraformation));
			g.Expect("Bescods knowledge", knowledge, g.Player(Race.Bescods).State.Resources.Knowledge);
			EndTurn(g, Race.Bescods);
			g.Refuses(Race.Bescods, new BescodsResearchProgressAction(), "already performed the swap");

			g.Play(Race.Bescods, Pass(FreeBooster(g)));
			g.SkipToRound(2);
			PassUntilTurnOf(g, Race.Bescods);
			g.Play(Race.Bescods, new BescodsResearchProgressAction());
			g.Play(Race.Bescods, new ResearchTechnologyAction { TrackId = ResearchTrackType.Terraformation });

			g.Expect("Bescods level in Terraformation in round 2", 2, ResearchLevel(g, Race.Bescods, ResearchTrackType.Terraformation));
		}

		[Fact]
		[Trait("Rule", "RACE-BESCODS-05")]
		[Trait("Status", "KnownBug")]
		public void TheBescodsFreeAdvanceIsOnlyForTheirLowestToken()
		{
			// RB p.21: the free advance is of the lowest-level token. Terraforming at 0 is the lowest; Economy, at 1, is not
			var g = Start().Edit(Race.Bescods, state => Levels(state, 1, (ResearchTrackType.Terraformation, 0)));
			g.Play(Race.Bescods, new BescodsResearchProgressAction());

			g.Refuses(Race.Bescods, new ResearchTechnologyAction { TrackId = ResearchTrackType.Economy }, "lowest");
		}

		[Theory]
		[Trait("Rule", "RACE-BESCODS-06")]
		[InlineData(ResearchTrackType.Terraformation)]
		[InlineData(ResearchTrackType.Navigation)]
		public void TiedLowestTokensLetTheBescodsChoose(ResearchTrackType chosen)
		{
			// RB p.21: when several tokens tie for the lowest level, the Bescods choose which advances. Terraforming and
			// Navigation tie at 0, every other area is at 1
			var g = Start().Edit(Race.Bescods, state =>
				Levels(state, 1, (ResearchTrackType.Terraformation, 0), (ResearchTrackType.Navigation, 0)));

			g.Play(Race.Bescods, new BescodsResearchProgressAction());
			g.Play(Race.Bescods, new ResearchTechnologyAction { TrackId = chosen });

			g.Expect($"Bescods level in {chosen}", 1, ResearchLevel(g, Race.Bescods, chosen));
		}

		[Fact]
		[Trait("Rule", "RACE-BESCODS-07")]
		public void TheBescodsFreeAdvanceToLevelFiveNeedsAFederationToken()
		{
			// RB p.21, p.15: advancing to level 5 this way still needs a federation token, green side up, which is flipped.
			// Terraforming at 4 is the Bescods' lowest, every other area at 5: refused with no token, taken with one
			var g = Start().Edit(Race.Bescods, state => Levels(state, 5, (ResearchTrackType.Terraformation, 4)));
			g.Play(Race.Bescods, new BescodsResearchProgressAction());
			var levelFive = new ResearchTechnologyAction { TrackId = ResearchTrackType.Terraformation };

			g.Refuses(Race.Bescods, levelFive, "no federation tokens");
			g.Edit(Race.Bescods, state => state.FederationTokens.Add(FederationToken.FromBonus(FederationTokenType.Credits)));
			g.Play(Race.Bescods, levelFive);

			g.Expect("Bescods level in Terraformation", 5, ResearchLevel(g, Race.Bescods, ResearchTrackType.Terraformation));
			g.Expect("Bescods federation token flipped", true,
				g.Player(Race.Bescods).State.FederationTokens.Single(t => t.Type == FederationTokenType.Credits).UsedForTechOrAdvancedTile);
		}

		[Fact]
		[Trait("Rule", "RACE-BESCODS-07")]
		public void TheBescodsFreeAdvanceCannotTakeATakenLevelFive()
		{
			// RB p.21, p.15: only one player reaches level 5 of each area. The Geodens are at level 5 of Terraforming; the
			// Bescods, at 4 there and 5 everywhere else, have a federation token but cannot advance
			var g = Start()
				.Edit(Race.Bescods, state =>
				{
					Levels(state, 5, (ResearchTrackType.Terraformation, 4));
					state.FederationTokens.Add(FederationToken.FromBonus(FederationTokenType.Credits));
				})
				.Edit(Race.Geodens, state => state.ResearchAdvancements.Single(a => a.Track == ResearchTrackType.Terraformation).Steps = 5);
			g.Play(Race.Bescods, new BescodsResearchProgressAction());

			g.Refuses(Race.Bescods, new ResearchTechnologyAction { TrackId = ResearchTrackType.Terraformation }, "already taken");
		}

		[Fact]
		[Trait("Rule", "RACE-BESCODS-08")]
		public void WithThePlanetaryInstituteTheBescodsStructuresOnTitaniumGainOnePowerValue()
		{
			// RB p.21: with their planetary institute the Bescods' structures on Titanium planets are worth one more in power
			// value (RB p.14). The research lab on the Titanium planet 3-10 becomes the institute (3 + 1); with mines on 3-12
			// (Ice) and 3-18 (Desert), joined by a satellite on 3-14, the federation is worth 6: refused. With a trading station
			// on 3-12 it is worth 7: formed
			var g = Start()
				.PlaceBuilding(Race.Bescods, "3-10", BuildingType.ResearchLab)
				.Edit(Race.Bescods, Plenty);
			g.Play(Race.Bescods, UpgradeTo("3-10", BuildingType.PlanetaryInstitute));
			EndTurn(g, Race.Bescods);
			g.PlaceBuilding(Race.Bescods, "3-12", BuildingType.Mine)
				.PlaceBuilding(Race.Bescods, "3-18", BuildingType.Mine);

			g.Refuses(Race.Bescods, TitaniumFederation(), "enough power");
			g.PlaceBuilding(Race.Bescods, "3-12", BuildingType.TradingStation);
			g.Play(Race.Bescods, TitaniumFederation());

			g.Expect("Bescods federation power value", 7, g.Player(Race.Bescods).State.Federations.Single().TotalPowerValue);
		}

		[Fact]
		[Trait("Rule", "RACE-BESCODS-08")]
		public void TheBescodsTitaniumBonusAddsToOtherIncreases()
		{
			// RB p.21: the one more adds to any other increase of power value. With the standard tile that makes big buildings
			// worth 4 (RB p.24), the institute on Titanium 3-10 is worth 5; with mines on 3-12 and 3-18 and a satellite on
			// 3-14, the federation is worth 7
			var g = Start()
				.PlaceBuilding(Race.Bescods, "3-10", BuildingType.ResearchLab)
				.GiveTechnologyTile(Race.Bescods, (int)StandardTechnologyTileType.PassiveBigBuildingsWorth4Power, false)
				.Edit(Race.Bescods, Plenty);
			g.Play(Race.Bescods, UpgradeTo("3-10", BuildingType.PlanetaryInstitute));
			EndTurn(g, Race.Bescods);
			g.PlaceBuilding(Race.Bescods, "3-12", BuildingType.Mine)
				.PlaceBuilding(Race.Bescods, "3-18", BuildingType.Mine);

			g.Play(Race.Bescods, TitaniumFederation());

			g.Expect("Bescods federation power value", 7, g.Player(Race.Bescods).State.Federations.Single().TotalPowerValue);
		}

		[Fact]
		[Trait("Rule", "RACE-BESCODS-08")]
		public void WithThePlanetaryInstituteATitaniumStructureBuiltLaterIsWorthOneMore()
		{
			// RB p.21: with the planetary institute, the structures on Titanium planets are worth one more in power value (RB
			// p.14). After the institute on 3-10, the Bescods upgrade their mine on the Titanium planet 2-0 to a trading station:
			// it is worth 2 + 1
			var g = Start()
				.PlaceBuilding(Race.Bescods, "3-10", BuildingType.ResearchLab)
				.Edit(Race.Bescods, Plenty);
			g.Play(Race.Bescods, UpgradeTo("3-10", BuildingType.PlanetaryInstitute));
			EndTurn(g, Race.Bescods);

			g.Play(Race.Bescods, UpgradeTo("2-0", BuildingType.TradingStation));

			var station = g.Hex("2-0").Buildings.Single();
			g.Expect("structure on 2-0", BuildingType.TradingStation, station.Type);
			g.Expect("power value of the trading station on 2-0", 3, station.PowerValue);
		}

		private static RuleGame Start() => RuleGame.Start(Race.Bescods, Race.Geodens).SkipSetupWithDefaults();

		/// <summary>Enough credits and ore for any upgrade. A shortcut: no rule runs.</summary>
		private static void Plenty(PlayerState state)
		{
			state.Resources.Credits = 20;
			state.Resources.Ores = 15;
		}

		/// <summary>Every research area at one level, the areas listed at theirs. A shortcut: no rule runs.</summary>
		private static void Levels(PlayerState state, int level, params (ResearchTrackType Track, int Level)[] except)
		{
			foreach (var advancement in state.ResearchAdvancements)
			{
				var listed = except.Where(e => e.Track == advancement.Track).ToList();
				advancement.Steps = listed.Count == 1 ? listed[0].Level : level;
			}
		}

		/// <summary>3-10, 3-12 and 3-18 joined by a satellite on 3-14 (3-14 touches 3-12 and 3-18, 3-10 touches 3-12).</summary>
		private static FormFederationAction TitaniumFederation() => Form(new[] { "3-10", "3-12", "3-18" }, new[] { "3-14" });
	}
}
