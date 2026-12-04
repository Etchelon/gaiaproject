using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Players;
using Rules.Test.Research;
using Rules.Test.Scenario;
using static Rules.Test.Scenario.RuleSteps;
using Xunit;

namespace Rules.Test.Turns
{
	/// <summary>
	/// Ending the turn together with the action (RB p.10, p.16, p.17): a turn is one action and the free actions are optional,
	/// so a player may end it right after a mine, an upgrade or the Lost Planet. Mostly a 2-player game, the Hadsch Hallas
	/// first and the Terrans second, their starting mines on 1-18 and 4-4 and on 1-7 and 3-16. 4-4 and the Titanium planet
	/// 4-0 are 2 spaces from 3-16; 1-18 is 3 spaces from 1-7 and 4 from 3-16; the Volcanic planet 1-17, next to 1-18, is
	/// 2 spaces from 1-7.
	/// </summary>
	public class EndTurnWithTheActionTests
	{
		[Fact]
		[Trait("Rule", "TURN-15")]
		public void AMineCanEndTheTurnAndTheNextPlayerPlaysAtOnce()
		{
			// RB p.10, p.16: the turn is the action, free actions after it are optional. The Hadsch Hallas' mine on 1-17 gives
			// the Terrans' mine on 1-7 an offer of 1 power, which costs nothing (RB p.17), and no one else a choice to make: the
			// Terrans' turn follows at once
			var g = Start(BuildingType.Mine);

			g.Play(Race.HadschHallas, new ColonizePlanetAction { TargetHexId = "1-17", AndPass = true });

			ExpectTurnOf(g, Race.Terrans, ended: Race.HadschHallas);
		}

		[Fact]
		[Trait("Rule", "TURN-15")]
		public void AnUpgradeCanEndTheTurnAndTheNextPlayerPlaysAtOnce()
		{
			// RB p.10, p.16: as for a mine. The upgrade of 1-18 to a trading station has no Terrans structure within 2 spaces
			var g = Start(BuildingType.Mine);

			g.Play(Race.HadschHallas, new UpgradeExistingStructureAction { TargetHexId = "1-18", TargetBuildingType = BuildingType.TradingStation, AndPass = true });

			ExpectTurnOf(g, Race.Terrans, ended: Race.HadschHallas);
		}

		[Fact]
		[Trait("Rule", "TURN-15")]
		public void PlacingTheLostPlanetCanEndTheTurn()
		{
			// RB p.10, p.22: placing the Lost Planet is part of the research action's turn, which can end with it. The Terrans
			// and Taklons game of ResearchSteps: the Taklons have passed while the Terrans researched, so the Terrans, alone in
			// the round, start a new turn: no decision about free actions or ending the turn is left
			var g = ResearchSteps.Start();
			ResearchSteps.StepTo(g, ResearchTrackType.Navigation, 5);

			g.Play(Race.Terrans, new PlaceLostPlanetAction { HexId = "3-17", AndPass = true });

			ExpectTurnOf(g, Race.Terrans, ended: null);
		}

		[Fact]
		[Trait("Rule", "TURN-16")]
		public void AfterAMineThatEndsTheTurnTheNextTurnStartsOnceTheOffersAreAnswered()
		{
			// RB p.17: the neighbours decide on their offers right after the action. The Hadsch Hallas' mine on 4-0 offers 2 power
			// to the Terrans' trading station on 3-16; once the Terrans decline, it is their turn
			var g = Start(BuildingType.TradingStation);

			g.Play(Race.HadschHallas, new ColonizePlanetAction { TargetHexId = "4-0", AndPass = true });
			g.Expect("Terrans decision", PendingDecisionType.ChargePower, g.Player(Race.Terrans).Actions.PendingDecision?.Type);
			g.Play(Race.Terrans, new ChargePowerAction { Accepted = false });

			ExpectTurnOf(g, Race.Terrans, ended: Race.HadschHallas);
		}

		[Fact]
		[Trait("Rule", "TURN-16")]
		public void AfterAnUpgradeThatEndsTheTurnTheNextTurnStartsOnceTheOffersAreAnswered()
		{
			// RB p.17: as for a mine. The upgrade of 4-4 offers 2 power to the trading station on 3-16
			var g = Start(BuildingType.TradingStation);

			g.Play(Race.HadschHallas, new UpgradeExistingStructureAction { TargetHexId = "4-4", TargetBuildingType = BuildingType.TradingStation, AndPass = true });
			g.Play(Race.Terrans, new ChargePowerAction { Accepted = false });

			ExpectTurnOf(g, Race.Terrans, ended: Race.HadschHallas);
		}

		[Fact]
		[Trait("Rule", "TURN-16")]
		public void AfterTheLostPlanetEndsTheTurnTheNextTurnStartsOnceTheOffersAreAnswered()
		{
			// RB p.17, p.22: the Lost Planet on 1-4 is a mine for the offers; the Taklons' trading station on 1-6, next to it, is
			// offered 2 power. They have passed but still decide (RB p.17); then the Terrans, alone in the round, start a new turn
			var g = ResearchSteps.Start().PlaceBuilding(Race.Taklons, "1-6", BuildingType.TradingStation);
			ResearchSteps.StepTo(g, ResearchTrackType.Navigation, 5);

			g.Play(Race.Terrans, new PlaceLostPlanetAction { HexId = "1-4", AndPass = true });
			g.Play(Race.Taklons, new ChargePowerAction { Accepted = false });

			ExpectTurnOf(g, Race.Terrans, ended: null);
		}

		[Fact]
		[Trait("Rule", "TURN-17")]
		public void AnUpgradeToAResearchLabCannotEndTheTurnBeforeItsTechTile()
		{
			// RB p.13: upgrading to a research lab gains a tech tile at once, as part of the action. The Hadsch Hallas' trading
			// station on 4-4 cannot become a research lab that ends the turn with no tile taken. The engine refuses it cleanly
			var g = Start(BuildingType.Mine).PlaceBuilding(Race.HadschHallas, "4-4", BuildingType.TradingStation);

			var refusal = g.Refuses(Race.HadschHallas, new UpgradeExistingStructureAction { TargetHexId = "4-4", TargetBuildingType = BuildingType.ResearchLab, AndPass = true }, "technology tile");
			g.Expect("refused without an exception", true, refusal.Clean);
		}

		/// <summary>Round 1 with a Terrans structure of the type on 3-16 and the Hadsch Hallas able to pay any mine or upgrade.</summary>
		private static RuleGame Start(BuildingType terransStructure)
		{
			return RuleGame.Start(Race.HadschHallas, Race.Terrans).SkipSetupWithDefaults()
				.PlaceBuilding(Race.Terrans, "3-16", terransStructure)
				.Edit(Race.HadschHallas, EnoughToBuild);
		}

		private static void EnoughToBuild(PlayerState state)
		{
			state.Resources.Credits = 20;
			state.Resources.Ores = 15;
		}

		/// <summary>The race plays a new turn: it is active with no decision left, and the player who ended the turn has none either.</summary>
		private static void ExpectTurnOf(RuleGame g, Race race, Race? ended)
		{
			g.Expect("active player", race, g.ActiveRace);
			g.Expect($"{race} decision", null, g.Player(race).Actions.PendingDecision?.Type);
			if (ended.HasValue)
			{
				g.Expect($"{ended} decision", null, g.Player(ended.Value).Actions.PendingDecision?.Type);
			}
		}
	}
}
