using System.Collections.Generic;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Decisions;
using GaiaProject.Engine.Model.Players;
using Rules.Test.Scenario;
using static Rules.Test.Scenario.RuleSteps;
using Xunit;

namespace Rules.Test.Power
{
	/// <summary>
	/// Passive action, charge power (RB p.17). Mostly a 2-player game, the Hadsch Hallas first and the Terrans second, with
	/// their starting mines on 1-18 and 4-4 and on 1-7 and 3-16; 4-4 and 3-16 are 2 spaces apart. The Hadsch Hallas build or
	/// upgrade near a Terrans structure; the Terrans hold 6 tokens in area I, so a charge of n moves n tokens to area II.
	/// </summary>
	public class ChargePowerTests
	{
		[Fact]
		[Trait("Rule", "POWER-08")]
		public void UpgradingAStructureGivesAnOfferToAPlayerWithAStructureWithinTwoSpaces()
		{
			// RB p.17: when a player upgrades a structure, the others with a structure within 2 spaces may charge power
			var g = Start(BuildingType.TradingStation);

			UpgradeNearTerrans(g);

			g.Expect("Terrans decision", PendingDecisionType.ChargePower, g.Player(Race.Terrans).Actions.PendingDecision?.Type);
			g.Expect("active player", Race.Terrans, g.ActiveRace);
		}

		[Fact]
		[Trait("Rule", "POWER-08")]
		public void BuildingAMineGivesAnOfferToAPlayerWithAStructureWithinTwoSpaces()
		{
			// RB p.17: building a mine gives offers too. The Hadsch Hallas build on the Titanium planet 4-0, next to 4-4 and
			// 2 spaces from 3-16
			var g = Start(BuildingType.TradingStation);

			g.Play(Race.HadschHallas, new ColonizePlanetAction { TargetHexId = "4-0" });

			g.Expect("Terrans decision", PendingDecisionType.ChargePower, g.Player(Race.Terrans).Actions.PendingDecision?.Type);
		}

		[Fact]
		[Trait("Rule", "POWER-08")]
		public void AStructureThreeSpacesAwayGetsNoOffer()
		{
			// RB p.17: only structures within 2 spaces count. The Terrans' trading station on 1-7 is 3 spaces from 1-18
			var g = Start(BuildingType.Mine)
				.PlaceBuilding(Race.Terrans, "1-7", BuildingType.TradingStation);
			var power = g.Player(Race.Terrans).State.Resources.Power.Clone();

			g.Play(Race.HadschHallas, new UpgradeExistingStructureAction { TargetHexId = "1-18", TargetBuildingType = BuildingType.TradingStation });

			g.Expect("Terrans decision", null, g.Player(Race.Terrans).Actions.PendingDecision?.Type);
			g.Expect("Terrans tokens in area II", power.Bowl2, g.Player(Race.Terrans).State.Resources.Power.Bowl2);
			g.Expect("active player", Race.HadschHallas, g.ActiveRace);
		}

		[Fact]
		[Trait("Rule", "POWER-09")]
		public void TheOfferIsTheHighestPowerValueNearbyNotTheSum()
		{
			// RB p.17: with several structures nearby only the one of highest power value counts; RB p.14: trading station 2,
			// mine 1. Trading stations on 3-16 and 4-12 and a mine on 4-11, all within 2 spaces of 4-4: 2 power for 1 VP
			var g = Start(BuildingType.TradingStation)
				.PlaceBuilding(Race.Terrans, "4-12", BuildingType.TradingStation)
				.PlaceBuilding(Race.Terrans, "4-11", BuildingType.Mine);

			var (charged, vp) = AcceptOffer(g);

			g.Expect("power charged", 2, charged);
			g.Expect("VP spent", 1, vp);
		}

		[Theory]
		[Trait("Rule", "POWER-10")]
		[InlineData(BuildingType.Mine, 1)]
		[InlineData(BuildingType.TradingStation, 2)]
		[InlineData(BuildingType.ResearchLab, 2)]
		[InlineData(BuildingType.PlanetaryInstitute, 3)]
		[InlineData(BuildingType.AcademyLeft, 3)]
		[InlineData(BuildingType.AcademyRight, 3)]
		public void TheOfferEqualsThePowerValueOfTheNearbyStructure(BuildingType structure, int powerValue)
		{
			// RB p.14: mine 1, trading station and research lab 2, planetary institute and academy 3; RB p.17: the offer is
			// that value
			var g = Start(structure);

			var (charged, _) = AcceptOffer(g);

			g.Expect("power charged", powerValue, charged);
		}

		[Theory]
		[Trait("Rule", "POWER-11")]
		[InlineData(BuildingType.Mine, false, 1, 0)]
		[InlineData(BuildingType.TradingStation, false, 2, 1)]
		[InlineData(BuildingType.PlanetaryInstitute, false, 3, 2)]
		[InlineData(BuildingType.PlanetaryInstitute, true, 4, 3)]
		public void AcceptingCostsOneVictoryPointLessThanThePowerCharged(BuildingType structure, bool bigBuildingsWorthFour, int power, int vpCost)
		{
			// RB p.17: 1/2/3/4 power cost 0/1/2/3 VP; RB p.24: with the tech tile the planetary institute's power value is 4
			var g = bigBuildingsWorthFour
				? Start(structure, StandardTechnologyTileType.PassiveBigBuildingsWorth4Power)
				: Start(structure);

			var (charged, vp) = AcceptOffer(g);

			g.Expect("power charged", power, charged);
			g.Expect("VP spent", vpCost, vp);
		}

		[Fact]
		[Trait("Rule", "POWER-12")]
		public void DecliningAnOfferCostsNothing()
		{
			// RB p.17: a player may spend no VP and charge no power
			var g = Start(BuildingType.TradingStation);
			UpgradeNearTerrans(g);
			var before = g.Player(Race.Terrans).State;

			g.Play(Race.Terrans, new ChargePowerAction { Accepted = false });

			var after = g.Player(Race.Terrans).State;
			g.Expect("Terrans VP", before.Points, after.Points);
			g.Expect("Terrans tokens in area I", before.Resources.Power.Bowl1, after.Resources.Power.Bowl1);
			g.Expect("Terrans tokens in area II", before.Resources.Power.Bowl2, after.Resources.Power.Bowl2);
		}

		[Fact]
		[Trait("Rule", "POWER-12")]
		public void TheItarsMayDeclineAnOfferOfOnePower()
		{
			// RB p.17: any offer may be declined, 1 power too. The Itars' mine on 3-16, 2 spaces from the Hadsch Hallas' upgrade
			// of 4-4, is offered 1 power; the Itars decline and their power stays as it was
			var g = RuleGame.Start(Race.HadschHallas, Race.Itars).SkipSetupWithDefaults()
				.PlaceBuilding(Race.Itars, "3-16", BuildingType.Mine)
				.Edit(Race.Itars, state => SetPower(state, 6, 0, 0))
				.Edit(Race.HadschHallas, EnoughToUpgrade);
			UpgradeNearTerrans(g);
			g.Expect("Itars decision", PendingDecisionType.ChargePower, g.Player(Race.Itars).Actions.PendingDecision?.Type);

			g.Play(Race.Itars, new ChargePowerAction { Accepted = false });

			ExpectPower(g, Race.Itars, 6, 0, 0);
		}

		[Fact]
		[Trait("Rule", "POWER-13")]
		public void AnAcceptedOfferIsChargedInFull()
		{
			// RB p.17: a player charges all of the power or none of it, never less for fewer VP. The planetary institute offers
			// 3: accepting charges 3 for 2 VP
			var g = Start(BuildingType.PlanetaryInstitute);

			var (charged, vp) = AcceptOffer(g);

			g.Expect("power charged", 3, charged);
			g.Expect("VP spent", 2, vp);
		}

		[Fact]
		[Trait("Rule", "POWER-14")]
		public void WhenThePowerCycleHoldsLessThePlayerChargesWhatFitsAndPaysForThat()
		{
			// RB p.17: when the cycle cannot take the whole charge, the player charges what fits and pays the VP for that.
			// Areas 1/0/7 take 2 power (RB p.9): the planetary institute's 3 becomes 2 for 1 VP, leaving 0/0/8
			var g = Start(BuildingType.PlanetaryInstitute)
				.Edit(Race.Terrans, state => SetPower(state, 1, 0, 7));
			var vp = g.Player(Race.Terrans).State.Points;

			UpgradeNearTerrans(g);
			g.Play(Race.Terrans, new ChargePowerAction { Accepted = true });

			var terrans = g.Player(Race.Terrans).State;
			g.Expect("VP spent", 1, vp - terrans.Points);
			g.Expect("Terrans tokens in area I", 0, terrans.Resources.Power.Bowl1);
			g.Expect("Terrans tokens in area II", 0, terrans.Resources.Power.Bowl2);
			g.Expect("Terrans tokens in area III", 8, terrans.Resources.Power.Bowl3);
		}

		[Fact]
		[Trait("Rule", "POWER-14")]
		public void APlayerWhoseCycleTakesNoPowerGetsNoOffer()
		{
			// RB p.17: the player charges only what the cycle can take; with every token in area III it takes nothing (RB p.9),
			// so the upgrade near the Terrans' trading station on 3-16 leaves them nothing to decide and the Hadsch Hallas play on
			var g = Start(BuildingType.TradingStation).Edit(Race.Terrans, state => SetPower(state, 0, 0, 6));
			var vp = g.Player(Race.Terrans).State.Points;

			UpgradeNearTerrans(g);

			g.Expect("Terrans decision", null, g.Player(Race.Terrans).Actions.PendingDecision?.Type);
			g.Expect("active player", Race.HadschHallas, g.ActiveRace);
			g.Expect("Terrans VP", vp, g.Player(Race.Terrans).State.Points);
			ExpectPower(g, Race.Terrans, 0, 0, 6);
		}

		[Fact]
		[Trait("Rule", "POWER-15")]
		public void WithNoVictoryPointsAMineNearbyStillChargesItsFreePower()
		{
			// RB p.17: 1 power costs 0 VP, so a player with no VP left charges it. The Terrans' mine on 3-16, 2 spaces from the
			// Hadsch Hallas' upgrade, offers 1 power
			var g = Start(BuildingType.Mine).Edit(Race.Terrans, state => state.Points = 0);

			var (charged, vpSpent) = AcceptOffer(g);

			g.Expect("power charged", 1, charged);
			g.Expect("VP spent", 0, vpSpent);
		}

		[Fact]
		[Trait("Rule", "POWER-15")]
		[Trait("Status", "KnownBug")]
		public void WithNoVictoryPointsTheFreePowerOfALargerOfferIsStillCharged()
		{
			// RB p.17: a player without the VP for the whole offer spends what they have and charges accordingly: with 0 VP, the
			// trading station's offer of 2 still charges the 1 power that costs nothing
			var g = Start(BuildingType.TradingStation).Edit(Race.Terrans, state => state.Points = 0);

			var (charged, vpSpent) = AcceptOffer(g);

			g.Expect("power charged", 1, charged);
			g.Expect("VP spent", 0, vpSpent);
		}

		[Fact]
		[Trait("Rule", "POWER-15")]
		[Trait("Status", "KnownBug")]
		public void WithTooFewVictoryPointsThePlayerChargesWhatTheirPointsPayFor()
		{
			// RB p.17: a player without the VP for the whole offer spends what they have and charges accordingly; the Ivits'
			// example spends their only VP to charge 2 of 3. The Terrans with 1 VP and a planetary institute nearby
			var g = Start(BuildingType.PlanetaryInstitute)
				.Edit(Race.Terrans, state => state.Points = 1);

			UpgradeNearTerrans(g);
			g.Play(Race.Terrans, new ChargePowerAction { Accepted = true });

			var terrans = g.Player(Race.Terrans).State;
			g.Expect("Terrans VP", 0, terrans.Points);
			g.Expect("Terrans tokens in area II", 2, terrans.Resources.Power.Bowl2);
		}

		[Fact]
		[Trait("Rule", "POWER-16")]
		public void OffersAreAnsweredInTurnOrderFromThePlayerAfterTheBuilder()
		{
			// RB p.17: in turn order from the player who built, the others decide. 3 players: the Terrans, the Hadsch Hallas,
			// the Geodens. The Hadsch Hallas upgrade their mine on 1-18; the Geodens' trading station on 1-17 and the Terrans'
			// on 2-7 are within 2 spaces: the Geodens answer first, then the Terrans
			var g = RuleGame.Start(Race.Terrans, Race.HadschHallas, Race.Geodens).SkipSetupWithDefaults()
				.Edit(Race.Terrans, state => state.Resources.Knowledge = 4)
				.Edit(Race.HadschHallas, EnoughToUpgrade)
				.PlaceBuilding(Race.Geodens, "1-17", BuildingType.TradingStation)
				.PlaceBuilding(Race.Terrans, "2-7", BuildingType.TradingStation);
			g.Play(Race.Terrans, new ResearchTechnologyAction { TrackId = ResearchTrackType.ArtificialIntelligence });
			g.Play(Race.Terrans, new PassTurnAction());

			g.Play(Race.HadschHallas, new UpgradeExistingStructureAction { TargetHexId = "1-18", TargetBuildingType = BuildingType.TradingStation });

			g.Expect("first to answer", Race.Geodens, g.ActiveRace);
			g.RefusesOutOfTurn(Race.Terrans, new ChargePowerAction { Accepted = false });
			g.Play(Race.Geodens, new ChargePowerAction { Accepted = false });
			g.Expect("second to answer", Race.Terrans, g.ActiveRace);
			g.Play(Race.Terrans, new ChargePowerAction { Accepted = false });
			g.Expect("active after the offers", Race.HadschHallas, g.ActiveRace);
		}

		[Fact]
		[Trait("Rule", "POWER-17")]
		public void APlayerWhoPassedStillGetsAndAcceptsOffers()
		{
			// RB p.17: an opponent who has passed can still charge power; a trading station offers 2 for 1 VP
			var g = Start(BuildingType.TradingStation)
				.Edit(Race.HadschHallas, state => state.Resources.Knowledge = 4);
			g.Play(Race.HadschHallas, new ResearchTechnologyAction { TrackId = ResearchTrackType.ArtificialIntelligence });
			g.Play(Race.HadschHallas, new PassTurnAction());
			g.Play(Race.Terrans, new PassAction { SelectedRoundBooster = RoundBoosterType.GainCreditsGainQic });
			var before = g.Player(Race.Terrans).State;

			UpgradeNearTerrans(g);
			g.Play(Race.Terrans, new ChargePowerAction { Accepted = true });

			var after = g.Player(Race.Terrans).State;
			g.Expect("power charged", 2, after.Resources.Power.Bowl2 - before.Resources.Power.Bowl2);
			g.Expect("VP spent", 1, before.Points - after.Points);
		}

		[Fact]
		[Trait("Rule", "POWER-18")]
		public void PowerChargedOutsideAnOfferCostsNoVictoryPoints()
		{
			// RB p.17: VP are spent only for power charged through an offer; RB p.15: a research step from level 2 to 3
			// charges 3 power. Round 1's scoring tile scores terraforming (Boards), not research
			var g = RuleGame.Start(Race.Terrans, Race.HadschHallas).SkipSetupWithDefaults()
				.Edit(Race.Terrans, state =>
				{
					SetPower(state, 6, 0, 0);
					state.Resources.Knowledge = 4;
					state.ResearchAdvancements.Find(a => a.Track == ResearchTrackType.ArtificialIntelligence)!.Steps = 2;
				});
			var vp = g.Player(Race.Terrans).State.Points;

			g.Play(Race.Terrans, new ResearchTechnologyAction { TrackId = ResearchTrackType.ArtificialIntelligence });

			g.Expect("power charged", 3, g.Player(Race.Terrans).State.Resources.Power.Bowl2);
			g.Expect("Terrans VP", vp, g.Player(Race.Terrans).State.Points);
		}

		[Fact]
		[Trait("Rule", "POWER-19")]
		public void StartingAGaiaProjectGivesNoOffer()
		{
			// RB p.17: starting a Gaia project gives no offer. The Terrans start one on the Transdim planet 1-10, 2 spaces from
			// a Hadsch Hallas trading station on 1-17
			var g = RuleGame.Start(Race.Terrans, Race.HadschHallas).SkipSetupWithDefaults()
				.PlaceBuilding(Race.HadschHallas, "1-17", BuildingType.TradingStation);
			var power = g.Player(Race.HadschHallas).State.Resources.Power.Clone();

			g.Play(Race.Terrans, new StartGaiaProjectAction { HexId = "1-10" });

			ExpectNoOffer(g, power);
		}

		[Fact]
		[Trait("Rule", "POWER-19")]
		public void FormingAFederationWithASatelliteGivesNoOffer()
		{
			// RB p.17: forming a federation and building satellites give no offer. The Terrans federate a planetary institute
			// on 3-16, trading stations on 3-18 and 3-12 and a satellite on 3-14 (RB p.14: 3 + 2 + 2); the Hadsch Hallas'
			// trading station on 4-4 is 2 spaces from 3-16
			var g = RuleGame.Start(Race.Terrans, Race.HadschHallas).SkipSetupWithDefaults()
				.PlaceBuilding(Race.HadschHallas, "4-4", BuildingType.TradingStation)
				.PlaceBuilding(Race.Terrans, "3-16", BuildingType.PlanetaryInstitute)
				.PlaceBuilding(Race.Terrans, "3-18", BuildingType.TradingStation)
				.PlaceBuilding(Race.Terrans, "3-12", BuildingType.TradingStation);
			var power = g.Player(Race.HadschHallas).State.Resources.Power.Clone();

			g.Play(Race.Terrans, new FormFederationAction
			{
				SelectedBuildings = new List<string> { "3-16", "3-18", "3-12" },
				SelectedSatellites = new List<string> { "3-14" },
				SelectedFederationToken = FederationTokenType.Credits,
			});

			ExpectNoOffer(g, power);
		}

		/// <summary>
		/// Round 1 with a Terrans structure of the given type on 3-16, 6 Terrans tokens in area I and the Hadsch Hallas able
		/// to pay for upgrades and mines.
		/// </summary>
		private static RuleGame Start(BuildingType terransStructure, StandardTechnologyTileType? terransTile = null)
		{
			var g = RuleGame.Start(Race.HadschHallas, Race.Terrans).SkipSetupWithDefaults();
			if (terransTile.HasValue)
			{
				g.GiveTechnologyTile(Race.Terrans, (int)terransTile.Value, advanced: false);
			}
			return g.PlaceBuilding(Race.Terrans, "3-16", terransStructure)
				.Edit(Race.Terrans, state => SetPower(state, 6, 0, 0))
				.Edit(Race.HadschHallas, EnoughToUpgrade);
		}

		private static void EnoughToUpgrade(PlayerState state)
		{
			state.Resources.Credits = 20;
			state.Resources.Ores = 15;
		}

		private static void UpgradeNearTerrans(RuleGame g)
		{
			g.Play(Race.HadschHallas, new UpgradeExistingStructureAction { TargetHexId = "4-4", TargetBuildingType = BuildingType.TradingStation });
		}

		/// <summary>The Hadsch Hallas upgrade 4-4 and the Terrans accept the offer, if one is asked of them.</summary>
		private static (int Charged, int VpSpent) AcceptOffer(RuleGame g)
		{
			var before = g.Player(Race.Terrans).State;
			UpgradeNearTerrans(g);
			if (g.Player(Race.Terrans).Actions.PendingDecision is ChargePowerDecision)
			{
				g.Play(Race.Terrans, new ChargePowerAction { Accepted = true });
			}
			var after = g.Player(Race.Terrans).State;
			return (after.Resources.Power.Bowl2 - before.Resources.Power.Bowl2, before.Points - after.Points);
		}

		private static void ExpectNoOffer(RuleGame g, PowerPools hadschHallasPower)
		{
			var hadschHallas = g.Player(Race.HadschHallas);
			g.Expect("Hadsch Hallas decision", null, hadschHallas.Actions.PendingDecision?.Type);
			g.Expect("Hadsch Hallas tokens in area I", hadschHallasPower.Bowl1, hadschHallas.State.Resources.Power.Bowl1);
			g.Expect("Hadsch Hallas tokens in area II", hadschHallasPower.Bowl2, hadschHallas.State.Resources.Power.Bowl2);
			g.Expect("Hadsch Hallas tokens in area III", hadschHallasPower.Bowl3, hadschHallas.State.Resources.Power.Bowl3);
			g.Expect("active player", Race.Terrans, g.ActiveRace);
		}
	}
}
