using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Decisions;
using Rules.Test.Scenario;
using Xunit;
using static Rules.Test.Races.RaceSteps;
using static Rules.Test.Scenario.RuleSteps;
using static Rules.Test.Scoring.ScoringSteps;
using static Rules.Test.Technology.TechSteps;

namespace Rules.Test.Races
{
	/// <summary>
	/// The Firaks (RB p.6, p.21). Their faction board, as the redrawn Races/Boards_rework/Firaks.webp printed it (removed
	/// for BGA's picture of the printed board, Frontend/Web/static/assets/Resources/Races/Boards_original/Firaks.webp; git
	/// history keeps it): 3 ore, 15 credits, 2 knowledge and 1 Q.I.C., 2 power tokens in area I and 4 in area II, no
	/// research level.
	/// 2-player games on the 2-player introductory map: the Firaks' starting mines stand on the Titanium planets 2-0 and
	/// 3-10, the Geodens' on 1-17 and 5outlined-16; the Firaks' planetary institute goes on 2-0, the research lab they
	/// downgrade on 3-10.
	/// </summary>
	public class FiraksTests
	{
		[Fact]
		[Trait("Rule", "RACE-FIRAKS-01")]
		public void TheFiraksStartWithTheirFactionBoardsResources()
		{
			// RB p.6: ore, knowledge and credits on the printed starting spaces of the resource track (3, 2 and 15 on the
			// Firaks' board), the Q.I.C. below the name (1), the power tokens printed in each area (2 in area I, 4 in area II);
			// the board shows no research level
			var g = ChosenFirst(Race.Firaks);

			ExpectResources(g, Race.Firaks, ore: 3, credits: 15, knowledge: 2, qic: 1);
			ExpectStartingPower(g, Race.Firaks, 2, 4, 0);
			ExpectResearchLevels(g, Race.Firaks);
		}

		[Fact]
		[Trait("Rule", "RACE-FIRAKS-02")]
		public void TheFiraksHomePlanetTypeIsTitanium()
		{
			// RB p.21: the Firaks' planet type is Titanium; RB p.19: starting mines go on planets of the home type. 2-0 is
			// Titanium, 2-1 Volcanic
			ExpectHomePlanet(Race.Firaks, Race.Geodens, "2-0", "2-1");
		}

		[Fact]
		[Trait("Rule", "RACE-FIRAKS-03")]
		public void WithThePlanetaryInstituteTheFiraksDowngradeAResearchLabAndAdvanceInAnAreaOfTheirChoice()
		{
			// RB p.21: with their planetary institute, as an action, the Firaks turn a research lab back into a trading station
			// and advance one level in a research area of their choice, without paying knowledge; RB p.16: a special action is
			// taken once per round. The research lab on 3-10 becomes a trading station and the Firaks advance in Economy; a
			// second downgrade, of the research lab on 3-12, waits for the next round
			var g = WithResearchLab()
				.PlaceBuilding(Race.Firaks, "2-0", BuildingType.PlanetaryInstitute)
				.PlaceBuilding(Race.Firaks, "3-12", BuildingType.ResearchLab);
			var knowledge = g.Player(Race.Firaks).State.Resources.Knowledge;

			Downgrade(g, ResearchTrackType.Economy);

			g.Expect("structure on 3-10", BuildingType.TradingStation, g.Hex("3-10").Buildings.Single().Type);
			g.Expect("Firaks level in Economy", 1, ResearchLevel(g, Race.Firaks, ResearchTrackType.Economy));
			g.Expect("Firaks knowledge", knowledge, g.Player(Race.Firaks).State.Resources.Knowledge);
			EndTurn(g, Race.Firaks);
			g.Refuses(Race.Firaks, new FiraksDowngradeResearchLabAction { HexId = "3-12" }, "already performed a downgrade");
		}

		[Fact]
		[Trait("Rule", "RACE-FIRAKS-03")]
		public void WithoutThePlanetaryInstituteTheFiraksCannotDowngrade()
		{
			// RB p.21: the downgrade is the planetary institute's action. The engine refuses it with the message of a second
			// downgrade in the round (LATER.md)
			var g = WithResearchLab();

			g.Refuses(Race.Firaks, new FiraksDowngradeResearchLabAction { HexId = "3-10" }, "already performed a downgrade");
		}

		[Fact]
		[Trait("Rule", "RACE-FIRAKS-04")]
		public void TheDowngradesAdvanceFollowsTheNormalResearchRules()
		{
			// RB p.21, p.15 and the FAQ errata to page 15: advancing from level 2 to level 3 of a research area charges 3 power,
			// however the advance comes. The Firaks are at level 2 of Economy, with 3 tokens in area I and none elsewhere
			var g = WithResearchLab()
				.PlaceBuilding(Race.Firaks, "2-0", BuildingType.PlanetaryInstitute)
				.Edit(Race.Firaks, state =>
				{
					state.ResearchAdvancements.Single(a => a.Track == ResearchTrackType.Economy).Steps = 2;
					SetPower(state, 3, 0, 0);
				});

			Downgrade(g, ResearchTrackType.Economy);

			g.Expect("Firaks level in Economy", 3, ResearchLevel(g, Race.Firaks, ResearchTrackType.Economy));
			ExpectPower(g, Race.Firaks, 0, 3, 0);
		}

		[Fact]
		[Trait("Rule", "RACE-FIRAKS-05")]
		public void TheDowngradeCountsAsAnUpgradeToATradingStation()
		{
			// RB p.21: the downgrade counts as an Upgrade to a Trading Station. RB p.24: the round scoring tile of 3 VP per
			// trading station and the advanced tile of 3 VP per trading station both score it (6 VP); RB p.17: an opponent with
			// a structure within 2 spaces is offered power, as much as the power value of that structure: the Geodens' trading
			// station on 3-12, next to 3-10, brings an offer of 2. The Firaks advance in Economy, which scores nothing
			var g = WithResearchLab()
				.PlaceBuilding(Race.Firaks, "2-0", BuildingType.PlanetaryInstitute)
				.PlaceBuilding(Race.Geodens, "3-12", BuildingType.TradingStation)
				.Edit(Race.Geodens, state => SetPower(state, 4, 0, 0));
			WithRoundTile(g, RoundScoringTileType.PointsPerTradingStation3);
			GiveAdvancedTile(g, Race.Firaks, AdvancedTechnologyTileType.Passive3PointsPerTradingStation);
			var points = g.Player(Race.Firaks).State.Points;

			g.Play(Race.Firaks, new FiraksDowngradeResearchLabAction { HexId = "3-10" });

			var offer = g.Player(Race.Geodens).Actions.PendingDecision as ChargePowerDecision;
			g.Expect("Geodens offer after the downgrade", 2, offer?.Amount);
			g.Play(Race.Geodens, new ChargePowerAction { Accepted = false });
			g.Play(Race.Firaks, new ResearchTechnologyAction { TrackId = ResearchTrackType.Economy });
			g.Expect("Firaks VP for the downgrade", 6, g.Player(Race.Firaks).State.Points - points);
		}

		[Fact]
		[Trait("Rule", "RACE-FIRAKS-06")]
		public void TheTradingStationIsUpgradedBackToAResearchLabWithANewTechTile()
		{
			// RB p.21: the trading station can later be upgraded back to a research lab by the normal rules, with a new tech
			// tile; RB p.13: the upgrade costs 5 credits and 3 ore and gives a tech tile. The Firaks downgrade 3-10 taking the
			// tile below Economy earlier, and upgrade it in their next turn taking the tile below Science
			var g = WithResearchLab()
				.PlaceBuilding(Race.Firaks, "2-0", BuildingType.PlanetaryInstitute)
				.Edit(Race.Firaks, state =>
				{
					state.Resources.Credits = 10;
					state.Resources.Ores = 5;
				});
			Downgrade(g, ResearchTrackType.Economy);
			EndTurn(g, Race.Firaks);
			var before = g.Player(Race.Firaks).State.Resources.Clone();

			g.Play(Race.Firaks, UpgradeTo("3-10", BuildingType.ResearchLab));
			var tile = ChooseTileBelow(g, Race.Firaks, ResearchTrackType.Science);

			var after = g.Player(Race.Firaks).State;
			g.Expect("structure on 3-10", BuildingType.ResearchLab, g.Hex("3-10").Buildings.Single().Type);
			g.Expect("Firaks credits spent", 5, before.Credits - after.Resources.Credits);
			g.Expect("Firaks ore spent", 3, before.Ores - after.Resources.Ores);
			g.Expect("Firaks new tile", true, after.StandardTechnologyTiles.Any(t => t.Id == tile));
		}

		[Fact]
		[Trait("Rule", "RACE-FIRAKS-03")]
		public void TheDowngradeNeedsOneOfTheFiraksResearchLabs()
		{
			// RB p.21: the Firaks downgrade one of their research labs. Their trading station on 3-12 and the Geodens' research
			// lab on 1-17 are refused
			var g = WithResearchLab()
				.PlaceBuilding(Race.Firaks, "2-0", BuildingType.PlanetaryInstitute)
				.PlaceBuilding(Race.Firaks, "3-12", BuildingType.TradingStation)
				.PlaceBuilding(Race.Geodens, "1-17", BuildingType.ResearchLab);

			g.Refuses(Race.Firaks, new FiraksDowngradeResearchLabAction { HexId = "3-12" }, "should contain a research lab");
			g.Refuses(Race.Firaks, new FiraksDowngradeResearchLabAction { HexId = "1-17" }, "should contain a research lab");
		}

		/// <summary>The Firaks, first, with a research lab on 3-10.</summary>
		private static RuleGame WithResearchLab()
		{
			return RuleGame.Start(Race.Firaks, Race.Geodens).SkipSetupWithDefaults()
				.PlaceBuilding(Race.Firaks, "3-10", BuildingType.ResearchLab);
		}

		/// <summary>The Firaks downgrade the research lab on 3-10 and advance in the area.</summary>
		private static void Downgrade(RuleGame g, ResearchTrackType track)
		{
			g.Play(Race.Firaks, new FiraksDowngradeResearchLabAction { HexId = "3-10" });
			g.Play(Race.Firaks, new ResearchTechnologyAction { TrackId = track });
		}
	}
}
