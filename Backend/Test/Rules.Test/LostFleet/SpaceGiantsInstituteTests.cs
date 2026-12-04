using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Decisions;
using GaiaProject.Engine.Model.Players;
using Rules.Test.Scenario;
using Rules.Test.Technology;
using Xunit;
using static Rules.Test.Scenario.RuleSteps;

namespace Rules.Test.LostFleet
{
	/// <summary>
	/// The Space Giants' planetary institute. LF p.13, "Appendix I: New Factions": "Planetary Institute: Immediately take 1
	/// Tech tile of your choice. The same rules apply as for the action "Upgrade Existing Structures". You may only perform
	/// this ability once." RB p.13: a tech tile taken after an upgrade is a standard tile, with one step in its area, or an
	/// advanced tile when its three conditions hold. LF art Races/Boards_original/SpaceGiants.webp: the institute's box shows
	/// 6 power, 1 power token and a tech tile.
	///
	/// The games: Boards.LostFleet(2) in round 1, the faction first with its starting structure, the Terrans second on 1-7
	/// and 3-16. The faction's starting mine becomes a trading station by a shortcut; the institute (6 credits and 4 ore,
	/// RB p.11, given) is played.
	/// </summary>
	public class SpaceGiantsInstituteTests
	{
		/// <summary>The advanced tile of these tests; TechSteps.PutOnBoard sets it above an area.</summary>
		private const AdvancedTechnologyTileType AnAdvancedTile = AdvancedTechnologyTileType.ActionGain1Qic5Credits;

		[Fact]
		[Trait("Rule", "LF-FACTION-19")]
		public void TheInstituteTakesATileAtOnce()
		{
			// LF p.13: the tile comes at once, as part of the upgrade. RB p.13: the standard tile below Economy gives a step there
			var g = Start(Race.SpaceGiants);
			g.Expect("Space Giants level in Economy before the tile", 0, ResearchLevel(g, Race.SpaceGiants, ResearchTrackType.Economy));

			BuildTheInstitute(g, Race.SpaceGiants, "I4-0");
			g.Expect("Space Giants decision after the institute", PendingDecisionType.ChooseTechnologyTile, g.Player(Race.SpaceGiants).Actions.PendingDecision?.Type);

			var tile = ChooseTileBelow(g, Race.SpaceGiants, ResearchTrackType.Economy);

			var state = g.Player(Race.SpaceGiants).State;
			g.Expect($"Space Giants own {tile}", true, state.StandardTechnologyTiles.Any(t => t.Id == tile));
			g.Expect("Space Giants level in Economy after the tile", 1, ResearchLevel(g, Race.SpaceGiants, ResearchTrackType.Economy));
			g.Expect("Space Giants decision after the tile", PendingDecisionType.PerformConversionOrPassTurn, g.Player(Race.SpaceGiants).Actions.PendingDecision?.Type);
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-19")]
		public void AnAdvancedTileByTheSameRules()
		{
			// LF p.13: "the same rules apply as for the action 'Upgrade Existing Structures'". RB p.13: an advanced tile in place
			// of a standard one, with level 4 in its area, a federation token green side up and a standard tile to cover. The
			// three conditions are shortcuts
			var g = Start(Race.SpaceGiants);
			var area = TechSteps.PutOnBoard(g, AnAdvancedTile);
			g.GiveTechnologyTile(Race.SpaceGiants, (int)TechSteps.Covered, advanced: false)
				.Edit(Race.SpaceGiants, state =>
				{
					state.ResearchAdvancements.Single(a => a.Track == area).Steps = 4;
					state.FederationTokens.Add(FederationToken.FromBonus(FederationTokenType.Credits));
				});

			BuildTheInstitute(g, Race.SpaceGiants, "I4-0");
			g.Play(Race.SpaceGiants, TechSteps.Advanced(AnAdvancedTile));

			var state = g.Player(Race.SpaceGiants).State;
			g.Expect("Space Giants advanced tiles", AnAdvancedTile.ToString(), string.Join(",", state.AdvancedTechnologyTiles.Select(t => t.Id)));
			g.Expect($"Space Giants' {TechSteps.Covered} covered", true, state.StandardTechnologyTiles.Single(t => t.Id == TechSteps.Covered).CoveredByAdvancedTile);
		}

		[Theory]
		[Trait("Rule", "LF-FACTION-19")]
		[InlineData(Race.Darkanians, "I2-0")]
		[InlineData(Race.Terrans, "1-7")]
		public void NoOtherInstituteTakesATile(Race race, string startingMine)
		{
			// LF p.13: the tile is the Space Giants' ability. Another new faction's institute, or a base faction's (RB p.13: only a
			// research lab or an academy takes a tile), leaves the usual end of the turn
			var other = race == Race.Terrans ? Race.Xenos : Race.Terrans;
			var g = RuleGame.StartLostFleet(race, other).SkipSetupWithDefaults();

			BuildTheInstitute(g, race, startingMine);

			g.Expect($"{race} decision after the institute", PendingDecisionType.PerformConversionOrPassTurn, g.Player(race).Actions.PendingDecision?.Type);
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-19")]
		public void TheInstituteCannotEndTheTurnBeforeItsTile()
		{
			// LF p.13, RB p.13: the tile is part of the upgrade, so the upgrade cannot end the turn before it is chosen
			var g = Start(Race.SpaceGiants);
			ReadyForTheInstitute(g, Race.SpaceGiants, "I4-0");

			var upgrade = UpgradeTo("I4-0", BuildingType.PlanetaryInstitute);
			upgrade.AndPass = true;
			var refusal = g.Refuses(Race.SpaceGiants, upgrade, "technology tile");

			g.Expect("refused without an exception", true, refusal.Clean);
		}

		[Fact]
		[Trait("Rule", "LF-FACTION-19")]
		public void ARollbackReplaysTheInstituteAndItsTile()
		{
			// A rollback replays the stored moves from the game's start without validation, and nothing Edit arranged is in
			// that start: the Space Giants pay with what they start with, 15 credits and 6 ore (LF art
			// Races/Boards_original/SpaceGiants.webp). Their starting mine on I4-0 becomes a trading station (2 ore and at most 6
			// credits), then their institute (4 ore, 6 credits; RB p.11), after the Terrans pass
			var g = Start(Race.SpaceGiants);
			g.Play(Race.SpaceGiants, UpgradeTo("I4-0", BuildingType.TradingStation));
			AcceptThePowerOffers(g);
			g.Play(Race.SpaceGiants, new PassTurnAction());
			g.Play(Race.Terrans, Pass(FreeBooster(g)));
			g.Play(Race.SpaceGiants, UpgradeTo("I4-0", BuildingType.PlanetaryInstitute));
			AcceptThePowerOffers(g);
			var tile = ChooseTileBelow(g, Race.SpaceGiants, ResearchTrackType.Economy);
			var choice = g.Game.Actions.Last().Id;
			g.Play(Race.SpaceGiants, new PassTurnAction());

			var rolledBack = g.GameAtAction(choice);
			var giants = rolledBack.Players.Single(p => p.RaceId == Race.SpaceGiants);
			var hex = rolledBack.BoardState.Map.Hexes.Single(h => h.Id == "I4-0");
			g.Expect("the structure on I4-0", $"{BuildingType.PlanetaryInstitute} of {giants.Id}",
				string.Join(", ", hex.Buildings.Select(b => $"{b.Type} of {b.PlayerId}")));
			g.Expect($"Space Giants own {tile}", true, giants.State.StandardTechnologyTiles.Any(t => t.Id == tile));
			g.Expect("Space Giants level in Economy", 1, giants.State.ResearchAdvancements.Single(a => a.Track == ResearchTrackType.Economy).Steps);
		}

		private static RuleGame Start(Race race)
		{
			return RuleGame.StartLostFleet(race, Race.Terrans).SkipSetupWithDefaults();
		}

		/// <summary>The faction's starting mine on hexId becomes a trading station, and it is given the institute's 6 credits and 4 ore (RB p.11). Shortcuts.</summary>
		private static void ReadyForTheInstitute(RuleGame g, Race race, string hexId)
		{
			g.PlaceBuilding(race, hexId, BuildingType.TradingStation)
				.Edit(race, state =>
				{
					state.Resources.Credits += 6;
					state.Resources.Ores += 4;
				});
		}

		/// <summary>The faction upgrades the trading station on hexId to its planetary institute; the other player's power offers are accepted.</summary>
		private static void BuildTheInstitute(RuleGame g, Race race, string hexId)
		{
			ReadyForTheInstitute(g, race, hexId);
			g.Play(race, UpgradeTo(hexId, BuildingType.PlanetaryInstitute));
			AcceptThePowerOffers(g);
		}

		private static void AcceptThePowerOffers(RuleGame g)
		{
			while (g.Game.ActivePlayer?.Actions.PendingDecision is ChargePowerDecision)
			{
				g.Play(g.ActiveRace, new ChargePowerAction { Accepted = true });
			}
		}
	}
}
