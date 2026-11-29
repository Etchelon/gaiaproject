using System.Collections.Generic;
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
	/// The Taklons and their brainstone (RB p.6, p.20; FAQ "Taklons planetary institute"). Their faction board, as printed: 4
	/// ore, 15 credits, 3 knowledge and 1 Q.I.C., 2 power tokens and the brainstone in area I, 4 tokens in area II, no research
	/// level. 2-player games on the 2-player introductory map: the Taklons' starting mines stand on the Swamp planets 1-6 and
	/// 2-11, the Geodens' on 1-17 and 5outlined-16, the Terrans' on 1-7 and 3-16.
	/// </summary>
	public class TaklonsTests
	{
		[Fact]
		[Trait("Rule", "RACE-TAKLONS-01")]
		public void TheTaklonsStartWithTheirFactionBoardsResources()
		{
			// RB p.6: ore, knowledge and credits on the printed starting spaces of the resource track (4, 3 and 15 on the
			// Taklons' board), the Q.I.C. below the name (1), the power tokens printed in each area (2 in area I, 4 in area II);
			// RB p.6 shows the Taklons at level 0 of every research area
			var g = ChosenFirst(Race.Taklons);

			ExpectResources(g, Race.Taklons, ore: 4, credits: 15, knowledge: 3, qic: 1);
			ExpectStartingPower(g, Race.Taklons, 2, 4, 0);
			ExpectResearchLevels(g, Race.Taklons, null);
		}

		[Fact]
		[Trait("Rule", "RACE-TAKLONS-02")]
		public void TheTaklonsHomePlanetTypeIsSwamp()
		{
			// RB p.20: the Taklons' planet type is Swamp; RB p.19: starting mines go on planets of the home type. 1-6 is Swamp,
			// 1-7 Terra
			ExpectHomePlanet(Race.Taklons, Race.Terrans, "1-6", "1-7");
		}

		[Fact]
		[Trait("Rule", "RACE-TAKLONS-03")]
		public void TheTaklonsStartWithTheBrainstoneInAreaI()
		{
			// RB p.6: the Taklons place the brainstone in area I of their power cycle
			var g = ChosenFirst(Race.Taklons);

			g.Expect("Taklons brainstone", PowerPools.BrainstoneLocation.Bowl1, g.Player(Race.Taklons).State.Resources.Power.Brainstone);
		}

		[Fact]
		[Trait("Rule", "RACE-TAKLONS-04")]
		public void TheBrainstoneAloneBuildsASatellite()
		{
			// RB p.20: the brainstone counts as one power token for building satellites; RB p.14: each satellite discards one
			// power token. The Taklons' planetary institute on 3-16 (3) and trading stations on 3-18 and 3-12 (2 + 2) need one
			// satellite, on 3-14; the brainstone is their only token
			var g = RuleGame.Start(Race.Taklons, Race.Geodens).SkipSetupWithDefaults()
				.PlaceBuilding(Race.Taklons, "3-16", BuildingType.PlanetaryInstitute)
				.PlaceBuilding(Race.Taklons, "3-18", BuildingType.TradingStation)
				.PlaceBuilding(Race.Taklons, "3-12", BuildingType.TradingStation)
				.Edit(Race.Taklons, state =>
				{
					SetPower(state, 0, 0, 0);
					state.Resources.Power.Brainstone = PowerPools.BrainstoneLocation.Bowl1;
				});

			g.Play(Race.Taklons, Form(new[] { "3-16", "3-18", "3-12" }, new[] { "3-14" }));

			var state = g.Player(Race.Taklons).State;
			g.Expect("Taklons federation", "3-12,3-14,3-16,3-18", Members(state.Federations.Single()));
			g.Expect("Taklons brainstone", PowerPools.BrainstoneLocation.Removed, state.Resources.Power.Brainstone);
		}

		[Fact]
		[Trait("Rule", "RACE-TAKLONS-04")]
		public void TheBrainstoneCountsAsOneTokenOfAGaiaProject()
		{
			// RB p.20: the brainstone counts as one power token when starting a Gaia project; RB p.12 and the FAQ errata to page
			// 12: at level 1 of the Gaia Project area a project moves 6 power tokens to the Gaia area. 5 tokens and the
			// brainstone make 6. The Taklons are given level 1 with its Gaiaformer and a mine on 1-17, next to the Transdim
			// planet 3-0
			var g = RuleGame.Start(Race.Taklons, Race.Terrans).SkipSetupWithDefaults()
				.PlaceBuilding(Race.Taklons, "1-17", BuildingType.Mine)
				.Edit(Race.Taklons, state =>
				{
					state.ResearchAdvancements.Single(a => a.Track == ResearchTrackType.Gaiaformation).Steps = 1;
					state.Gaiaformers[0].Unlocked = true;
					state.Gaiaformers[0].Available = true;
					SetPower(state, 5, 0, 0);
					state.Resources.Power.Brainstone = PowerPools.BrainstoneLocation.Bowl1;
				});

			g.Play(Race.Taklons, new StartGaiaProjectAction { HexId = "3-0" });

			var power = g.Player(Race.Taklons).State.Resources.Power;
			g.Expect("Taklons tokens in the Gaia area", 5, power.GaiaArea);
			g.Expect("Taklons brainstone", PowerPools.BrainstoneLocation.GaiaArea, power.Brainstone);
			g.Expect("Taklons tokens in area I", 0, power.Bowl1);
		}

		[Fact]
		[Trait("Rule", "RACE-TAKLONS-05")]
		public void TheBrainstoneSpentFromAreaIIIIsWorthThreePower()
		{
			// RB p.20: spending the brainstone from area III counts as spending 3 power; RB p.16: 3 power buy 1 ore. The
			// brainstone is the Taklons' only token in area III; spent, it goes to area I (RB p.9)
			var g = RuleGame.Start(Race.Taklons, Race.Geodens).SkipSetupWithDefaults()
				.Edit(Race.Taklons, state =>
				{
					SetPower(state, 0, 0, 0);
					state.Resources.Power.Brainstone = PowerPools.BrainstoneLocation.Bowl3;
				});
			var ore = g.Player(Race.Taklons).State.Resources.Ores;

			g.Play(Race.Taklons, new ConversionsAction { Conversions = new List<Conversion> { Conversion.PowerToOre } });

			var state = g.Player(Race.Taklons).State;
			g.Expect("Taklons ore gained", 1, state.Resources.Ores - ore);
			g.Expect("Taklons brainstone", PowerPools.BrainstoneLocation.Bowl1, state.Resources.Power.Brainstone);
		}

		[Theory]
		[Trait("Rule", "RACE-TAKLONS-06")]
		[InlineData(false, 0, 1, 1)]
		[InlineData(true, 1, 0, 1)]
		public void WithThePlanetaryInstituteAnAcceptedOfferAlsoGivesAPowerToken(bool chargeFirst, int bowl1, int bowl2, int bowl3)
		{
			// RB p.20: with their planetary institute the Taklons gain a power token with each power they charge from an offer,
			// before or after charging as they choose; RB p.9: a gained token goes to area I. The Geodens' mine on 2-1 is 2
			// spaces from the Taklons' trading station on 2-11: an offer of 2 power (RB p.17). With 1 token in area II and the
			// brainstone in area III: the token first, then 2 power, ends 0/1/1; 1 power (all that can be charged), then the
			// token, ends 1/0/1
			var g = WithAnOfferOfTwoPower();

			g.Play(Race.Taklons, new TaklonsLeechAction { Accepted = true, ChargeFirstThenToken = chargeFirst });

			ExpectPower(g, Race.Taklons, bowl1, bowl2, bowl3);
		}

		[Fact]
		[Trait("Rule", "RACE-TAKLONS-07")]
		public void WithThePlanetaryInstituteADeclinedOfferGivesNoPowerToken()
		{
			// FAQ "Taklons planetary institute": the token comes only with power charged from the offer
			var g = WithAnOfferOfTwoPower();

			g.Play(Race.Taklons, new TaklonsLeechAction { Accepted = false });

			ExpectPower(g, Race.Taklons, 0, 1, 0);
		}

		/// <summary>
		/// The Geodens, first, build a mine on their home type's planet 2-1 from their mine on the Titanium planet 2-0, next to
		/// it; the Taklons, with their planetary institute on 1-6 (4 spaces from 2-1) and a trading station on 2-11, are offered
		/// 2 power, with 1 token in area II and the brainstone in area III.
		/// </summary>
		private static RuleGame WithAnOfferOfTwoPower()
		{
			var g = RuleGame.Start(Race.Geodens, Race.Taklons).SkipSetupWithDefaults()
				.PlaceBuilding(Race.Geodens, "2-0", BuildingType.Mine)
				.PlaceBuilding(Race.Taklons, "1-6", BuildingType.PlanetaryInstitute)
				.PlaceBuilding(Race.Taklons, "2-11", BuildingType.TradingStation)
				.Edit(Race.Taklons, state =>
				{
					SetPower(state, 0, 1, 0);
					state.Resources.Power.Brainstone = PowerPools.BrainstoneLocation.Bowl3;
				});
			g.Play(Race.Geodens, new ColonizePlanetAction { TargetHexId = "2-1" });
			g.Expect("Taklons decision after the mine", PendingDecisionType.TaklonsLeech, g.Player(Race.Taklons).Actions.PendingDecision?.Type);
			return g;
		}
	}
}
