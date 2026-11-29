using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Players;
using Rules.Test.Scenario;
using Xunit;

namespace Rules.Test.Power
{
	/// <summary>
	/// The power cycle (RB p.9-10). A 2-player game, the Terrans first, the Geodens second. Power is charged by a research
	/// step from level 2 to level 3, which charges 3 power (RB p.15, FAQ errata to page 15); Artificial Intelligence is
	/// used, whose level 3 gives Q.I.C. only (RB p.22). Areas are written I/II/III.
	/// </summary>
	public class PowerCycleTests
	{
		[Fact]
		[Trait("Rule", "POWER-01")]
		public void ChargingMovesTokensFromAreaIToAreaIIWhileAreaIHasAny()
		{
			// RB p.9: each power charged moves a token from area I to II when area I has one. 4/0/0 charged 3: 1/3/0
			var g = ChargeThree(4, 0, 0);

			ExpectPower(g, 1, 3, 0);
		}

		[Fact]
		[Trait("Rule", "POWER-02")]
		public void ChargingMovesTokensFromAreaIIToAreaIIIOnceAreaIIsEmpty()
		{
			// RB p.9: with area I empty a power charged moves a token from II to III. 1/2/0 charged 3: the first power moves
			// the token of area I (0/3/0), the next two move tokens from II to III (0/1/2)
			var g = ChargeThree(1, 2, 0);

			ExpectPower(g, 0, 1, 2);
		}

		[Fact]
		[Trait("Rule", "POWER-03")]
		public void ChargeBeyondWhatAreasIAndIIHoldIsLost()
		{
			// RB p.9: with areas I and II empty, power cannot be charged. 0/1/0 charged 3: one token to III, the rest lost
			var g = ChargeThree(0, 1, 0);

			ExpectPower(g, 0, 0, 1);
		}

		[Fact]
		[Trait("Rule", "POWER-04")]
		public void OnlyTokensInAreaIIICanBeSpentAndSpendingMovesThemToAreaI()
		{
			// RB p.9: only tokens in area III are spent, and they move to area I; RB p.23: the power action for 7 credits costs
			// 4 power. With 3 tokens in III and a single one in II (too few to burn, RB p.16) it is refused; with 4 in III they
			// all move to I
			var g = Start(0, 1, 3);
			g.Refuses(Race.Terrans, new PowerAction { ActionId = PowerActionType.Gain7Credits });
			g.Edit(Race.Terrans, state => SetPower(state, 0, 1, 4));

			g.Play(Race.Terrans, new PowerAction { ActionId = PowerActionType.Gain7Credits });

			ExpectPower(g, 4, 1, 0);
		}

		[Fact]
		[Trait("Rule", "POWER-05")]
		public void NewPowerTokensGoToAreaI()
		{
			// RB p.9: gained power tokens go to area I; RB p.23: the power action for 2 tokens costs 3 power. 0/0/3: the 3
			// tokens spent move to I and the 2 new ones join them (5/0/0)
			var g = Start(0, 0, 3);

			g.Play(Race.Terrans, new PowerAction { ActionId = PowerActionType.Gain2PowerTokens });

			ExpectPower(g, 5, 0, 0);
		}

		[Fact]
		[Trait("Rule", "POWER-06")]
		public void DiscardedPowerCanComeFromAreaIIIButNeverFromTheGaiaArea()
		{
			// RB p.9: power is discarded from any areas except the Gaia area; RB p.14: each satellite discards one power. The
			// Terrans form a federation of a planetary institute (3), two trading stations (2 each) and one satellite (RB p.14)
			// with tokens only in area III and in the Gaia area
			var g = WithFederationStructures();
			g.Edit(Race.Terrans, state => SetPower(state, 0, 0, 2, gaiaArea: 3));

			g.Play(Race.Terrans, Federation());

			ExpectPower(g, 0, 0, 1);
			g.Expect("Terrans tokens in the Gaia area", 3, g.Player(Race.Terrans).State.Resources.Power.GaiaArea);
		}

		[Fact]
		[Trait("Rule", "POWER-06")]
		public void ASatelliteCannotBeBuiltWithTokensOnlyInTheGaiaArea()
		{
			// RB p.9: the Gaia area is never discarded from, so with tokens there only the satellite cannot be paid
			var g = WithFederationStructures();
			g.Edit(Race.Terrans, state => SetPower(state, 0, 0, 0, gaiaArea: 3));

			g.Refuses(Race.Terrans, Federation());
		}

		[Fact]
		[Trait("Rule", "POWER-07")]
		public void TokensInTheGaiaAreaCanBeNeitherChargedNorSpent()
		{
			// RB p.9-10: tokens in the Gaia area stay out of the cycle until the Gaia phase. With every token there, a charge
			// of 3 moves nothing and the power action for 7 credits (4 power, RB p.23) cannot be paid
			var g = Start(0, 0, 0, gaiaArea: 6)
				.Edit(Race.Terrans, state =>
				{
					state.Resources.Knowledge = 4;
					state.ResearchAdvancements.Single(a => a.Track == ResearchTrackType.ArtificialIntelligence).Steps = 2;
				});
			g.Refuses(Race.Terrans, new PowerAction { ActionId = PowerActionType.Gain7Credits });

			g.Play(Race.Terrans, new ResearchTechnologyAction { TrackId = ResearchTrackType.ArtificialIntelligence });

			ExpectPower(g, 0, 0, 0);
			g.Expect("Terrans tokens in the Gaia area", 6, g.Player(Race.Terrans).State.Resources.Power.GaiaArea);
		}

		private static RuleGame Start(int bowl1, int bowl2, int bowl3, int gaiaArea = 0)
		{
			return RuleGame.Start(Race.Terrans, Race.Geodens).SkipSetupWithDefaults()
				.Edit(Race.Terrans, state => SetPower(state, bowl1, bowl2, bowl3, gaiaArea));
		}

		/// <summary>The Terrans research Artificial Intelligence from level 2 to level 3, charging 3 power.</summary>
		private static RuleGame ChargeThree(int bowl1, int bowl2, int bowl3)
		{
			var g = Start(bowl1, bowl2, bowl3)
				.Edit(Race.Terrans, state =>
				{
					state.Resources.Knowledge = 4;
					state.ResearchAdvancements.Single(a => a.Track == ResearchTrackType.ArtificialIntelligence).Steps = 2;
				});
			g.Play(Race.Terrans, new ResearchTechnologyAction { TrackId = ResearchTrackType.ArtificialIntelligence });
			return g;
		}

		/// <summary>
		/// A planetary institute on 3-16 next to a trading station on 3-18, and a trading station on 3-12 one empty space
		/// (3-14) away from 3-16: 7 power value with one satellite.
		/// </summary>
		private static RuleGame WithFederationStructures()
		{
			return RuleGame.Start(Race.Terrans, Race.Geodens).SkipSetupWithDefaults()
				.PlaceBuilding(Race.Terrans, "3-16", BuildingType.PlanetaryInstitute)
				.PlaceBuilding(Race.Terrans, "3-18", BuildingType.TradingStation)
				.PlaceBuilding(Race.Terrans, "3-12", BuildingType.TradingStation);
		}

		private static FormFederationAction Federation() => new()
		{
			SelectedBuildings = new List<string> { "3-16", "3-18", "3-12" },
			SelectedSatellites = new List<string> { "3-14" },
			SelectedFederationToken = FederationTokenType.Credits,
		};

		private static void SetPower(PlayerState state, int bowl1, int bowl2, int bowl3, int gaiaArea = 0)
		{
			state.Resources.Power.Bowl1 = bowl1;
			state.Resources.Power.Bowl2 = bowl2;
			state.Resources.Power.Bowl3 = bowl3;
			state.Resources.Power.GaiaArea = gaiaArea;
		}

		private static void ExpectPower(RuleGame g, int bowl1, int bowl2, int bowl3)
		{
			var power = g.Player(Race.Terrans).State.Resources.Power;
			g.Expect("Terrans tokens in area I", bowl1, power.Bowl1);
			g.Expect("Terrans tokens in area II", bowl2, power.Bowl2);
			g.Expect("Terrans tokens in area III", bowl3, power.Bowl3);
		}
	}
}
