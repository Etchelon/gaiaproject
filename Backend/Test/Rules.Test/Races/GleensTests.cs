using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Actions;
using Rules.Test.Scenario;
using Xunit;
using static Rules.Test.Federations.FederationSteps;
using static Rules.Test.Races.RaceSteps;
using static Rules.Test.Scenario.RuleSteps;

namespace Rules.Test.Races
{
	/// <summary>
	/// The Gleens (RB p.6, p.20). Their faction board, as printed: 4 ore, 15 credits and 3 knowledge, no Q.I.C., 2 power
	/// tokens in area I and 4 in area II, level 1 of Navigation; their planetary institute costs 6 credits and 4 ore. The
	/// Gleens' federation token and its rewards are the Federation chapter's test (FederationTokenTests). 2-player games on the
	/// 2-player introductory map, the Gleens first: their starting mines stand on the Desert planets 1-8 and 2-10, the
	/// Terrans' on 1-7 and 3-16, the Taklons' on 1-6 and 2-11. The Gaia planet 3-6 is 2 spaces from 2-10.
	/// </summary>
	public class GleensTests
	{
		[Fact]
		[Trait("Rule", "RACE-GLEENS-01")]
		public void TheGleensStartWithTheirFactionBoardsResources()
		{
			// RB p.6: ore, knowledge and credits on the printed starting spaces of the resource track (4, 3 and 15 on the Gleens'
			// board), no Q.I.C. below the name, the power tokens printed in each area (2 in area I, 4 in area II), and level 1 of
			// the research area the board shows, Navigation, with its one-time bonus of 1 Q.I.C. (RB p.22), which the Gleens
			// gain as 1 ore (RB p.20): 5 ore and no Q.I.C.
			var g = ChosenFirst(Race.Gleens);

			ExpectResources(g, Race.Gleens, ore: 5, credits: 15, knowledge: 3, qic: 0);
			ExpectStartingPower(g, Race.Gleens, 2, 4, 0);
			ExpectResearchLevels(g, Race.Gleens, ResearchTrackType.Navigation);
		}

		[Fact]
		[Trait("Rule", "RACE-GLEENS-02")]
		public void TheGleensHomePlanetTypeIsDesert()
		{
			// RB p.20: the Gleens' planet type is Desert; RB p.19: starting mines go on planets of the home type. 1-8 is Desert,
			// 1-6 Swamp
			ExpectHomePlanet(Race.Gleens, Race.Taklons, "1-8", "1-6");
		}

		[Fact]
		[Trait("Rule", "RACE-GLEENS-03")]
		public void TheGleensGainOreInsteadOfQic()
		{
			// RB p.20: whenever the Gleens would gain Q.I.C., they gain that much ore. Level 1 of Artificial Intelligence gives
			// 1 Q.I.C. (RB p.22)
			var g = Start().Edit(Race.Gleens, state => state.Resources.Knowledge = 4);
			var before = g.Player(Race.Gleens).State.Resources.Clone();

			g.Play(Race.Gleens, new ResearchTechnologyAction { TrackId = ResearchTrackType.ArtificialIntelligence });

			var after = g.Player(Race.Gleens).State.Resources;
			g.Expect("Gleens Q.I.C. gained", 0, after.Qic - before.Qic);
			g.Expect("Gleens ore gained", 1, after.Ores - before.Ores);
		}

		[Fact]
		[Trait("Rule", "RACE-GLEENS-04")]
		public void WithTheQicAcademyTheGleensGainQicNormally()
		{
			// RB p.20: once the Gleens have the academy with the Q.I.C. action (RB p.13), they gain Q.I.C. as everyone does.
			// Their academy stands on 2-10; level 1 of Artificial Intelligence gives 1 Q.I.C. (RB p.22)
			var g = Start()
				.PlaceBuilding(Race.Gleens, "2-10", BuildingType.AcademyRight)
				.Edit(Race.Gleens, state => state.Resources.Knowledge = 4);
			var before = g.Player(Race.Gleens).State.Resources.Clone();

			g.Play(Race.Gleens, new ResearchTechnologyAction { TrackId = ResearchTrackType.ArtificialIntelligence });

			var after = g.Player(Race.Gleens).State.Resources;
			g.Expect("Gleens Q.I.C. gained", 1, after.Qic - before.Qic);
			g.Expect("Gleens ore gained", 0, after.Ores - before.Ores);
		}

		[Fact]
		[Trait("Rule", "RACE-GLEENS-05")]
		[Trait("Rule", "RACE-GLEENS-06")]
		public void AGleensMineOnAGaiaPlanetCostsOneMoreOreAndGivesTwoVictoryPoints()
		{
			// RB p.20: a Gaia planet costs the Gleens 1 ore instead of 1 Q.I.C. (RB p.11), and each mine they build on one gives
			// them 2 VP. With the mine's 1 ore and 2 credits: 2 ore, 2 credits, no Q.I.C. The Gleens research Navigation to
			// level 2 (range 2, RB p.22) to reach 3-6; round 1's scoring tile scores trading stations
			var g = Start()
				.EditGame(game => game.BoardState.ScoringBoard.ScoringTiles.Single(t => t.RoundNumber == 1).Id = RoundScoringTileType.PointsPerTradingStation3);
			ResearchTo(g, Race.Gleens, ResearchTrackType.Navigation, 1, 2);
			var before = g.Player(Race.Gleens).State.Clone();

			g.Play(Race.Gleens, new ColonizePlanetAction { TargetHexId = "3-6" });

			var after = g.Player(Race.Gleens).State;
			g.Expect("structure on 3-6", BuildingType.Mine, g.Hex("3-6").Buildings.Single().Type);
			g.Expect("Gleens ore spent", 2, before.Resources.Ores - after.Resources.Ores);
			g.Expect("Gleens credits spent", 2, before.Resources.Credits - after.Resources.Credits);
			g.Expect("Gleens Q.I.C. spent", 0, before.Resources.Qic - after.Resources.Qic);
			g.Expect("Gleens VP for the mine", 2, after.Points - before.Points);
		}

		[Fact]
		[Trait("Rule", "RACE-GLEENS-08")]
		public void GainingTheGleensTokenCountsAsFormingAFederation()
		{
			// RB p.20: gaining the Gleens' federation token on upgrading to the planetary institute counts as forming a
			// federation. Round 1's scoring tile gives 5 VP for each federation formed (RB p.24)
			var g = Start()
				.EditGame(game => game.BoardState.ScoringBoard.ScoringTiles.Single(t => t.RoundNumber == 1).Id = RoundScoringTileType.PointsPerFederation5)
				.PlaceBuilding(Race.Gleens, "1-8", BuildingType.TradingStation)
				.Edit(Race.Gleens, state =>
				{
					state.Resources.Ores = 10;
					state.Resources.Credits = 10;
				});
			var vp = g.Player(Race.Gleens).State.Points;

			g.Play(Race.Gleens, UpgradeTo("1-8", BuildingType.PlanetaryInstitute));

			g.Expect("Gleens VP for the upgrade", 5, g.Player(Race.Gleens).State.Points - vp);
		}

		[Fact]
		[Trait("Rule", "RACE-GLEENS-09")]
		public void TheGleensPlanetaryInstituteCanJoinAFederation()
		{
			// RB p.20: the Gleens' planetary institute can still be part of a federation on the board. The Gleens upgrade their
			// trading station on 3-16 to the institute (3, RB p.14), gaining their token, then federate it with their trading
			// stations on 3-18 and 3-12 (2 + 2) and a satellite on 3-14
			var g = RuleGame.Start(Race.Gleens, Race.Taklons).SkipSetupWithDefaults()
				.PlaceBuilding(Race.Gleens, "3-16", BuildingType.TradingStation)
				.PlaceBuilding(Race.Gleens, "3-18", BuildingType.TradingStation)
				.PlaceBuilding(Race.Gleens, "3-12", BuildingType.TradingStation)
				.Edit(Race.Gleens, state =>
				{
					state.Resources.Ores = 10;
					state.Resources.Credits = 10;
				});
			g.Play(Race.Gleens, UpgradeTo("3-16", BuildingType.PlanetaryInstitute));
			g.Play(Race.Gleens, new PassTurnAction());
			PassUntilTurnOf(g, Race.Gleens);

			g.Play(Race.Gleens, Form(new[] { "3-16", "3-18", "3-12" }, new[] { "3-14" }));

			g.Expect("Gleens federation", "3-12,3-14,3-16,3-18", Members(g.Player(Race.Gleens).State.Federations.Single()));
		}

		[Fact]
		[Trait("Rule", "RACE-GLEENS-04")]
		public void WithTheQicAcademyFourPowerBuyAQic()
		{
			// RB p.20: once the Gleens have the Q.I.C. academy they gain Q.I.C. normally; RB p.16: 4 power buy 1 Q.I.C. The
			// academy on 2-10, 4 tokens in area III
			var g = Start().PlaceBuilding(Race.Gleens, "2-10", BuildingType.AcademyRight).Edit(Race.Gleens, state => SetPower(state, 0, 0, 4));
			var qic = g.Player(Race.Gleens).State.Resources.Qic;

			g.Play(Race.Gleens, new ConversionsAction { Conversions = new() { Conversion.PowerToQic } });

			g.Expect("Gleens Q.I.C. gained", 1, g.Player(Race.Gleens).State.Resources.Qic - qic);
		}

		[Fact]
		[Trait("Rule", "RACE-GLEENS-10")]
		[Trait("Status", "KnownBug")]
		public void TheGleensExchangeFourPowerForOreInsteadOfQic()
		{
			// RB p.16: 4 power buy 1 Q.I.C. (the Gleens' board prints the exchange too); RB p.20: the Gleens gain that much ore
			// instead, until their Q.I.C. academy. With 4 tokens in area III they take the exchange and gain 1 ore
			var g = Start().Edit(Race.Gleens, state => SetPower(state, 0, 0, 4));
			var before = g.Player(Race.Gleens).State.Resources.Clone();

			g.Play(Race.Gleens, new ConversionsAction { Conversions = new() { Conversion.PowerToQic } });

			var after = g.Player(Race.Gleens).State.Resources;
			g.Expect("Gleens ore gained", 1, after.Ores - before.Ores);
			g.Expect("Gleens Q.I.C. gained", 0, after.Qic - before.Qic);
			g.Expect("Gleens tokens in area III", 0, after.Power.Bowl3);
		}

		private static RuleGame Start() => RuleGame.Start(Race.Gleens, Race.Terrans).SkipSetupWithDefaults();
	}
}
