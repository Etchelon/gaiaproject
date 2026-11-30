using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Players;
using GaiaProject.Engine.Model.Decisions;
using Rules.Test.Scenario;
using static Rules.Test.Scenario.RuleSteps;
using Xunit;

namespace Rules.Test.Technology
{
	/// <summary>Gaining a standard tech tile (RB p.13). The game of TechSteps; a tile is paid by the Q.I.C. action of 4 Q.I.C. (RB p.23).</summary>
	public class StandardTileTests
	{
		[Fact]
		[Trait("Rule", "TILE-STD-01")]
		public void AnyStandardTileCanBeTakenButOneAlreadyOwned()
		{
			// RB p.13: any standard tile but one the player owns. The Terrans own the 4 credits tile: refused; the tile below
			// Navigation is theirs
			var g = WithTileAction(TechSteps.Start().GiveTechnologyTile(Race.Terrans, (int)StandardTechnologyTileType.Income4Coins, advanced: false));
			g.Refuses(Race.Terrans, TechSteps.Standard(StandardTechnologyTileType.Income4Coins), "already have");

			g.Play(Race.Terrans, TechSteps.Standard(StandardTechnologyTileType.Immediate1Ore1Qic));

			g.Expect("Terrans owns the Navigation tile", true, g.Player(Race.Terrans).State.StandardTechnologyTiles.Any(t => t.Id == StandardTechnologyTileType.Immediate1Ore1Qic));
		}

		[Fact]
		[Trait("Rule", "TILE-STD-02")]
		public void AStandardTileOwnedUnderAnAdvancedTileCannotBeTakenAgain()
		{
			// RB p.13: no faction owns two of the same tile, even with one covered. The Terrans' 4 power action tile lies under
			// an advanced tile
			var g = WithTileAction(TechSteps.GiveAdvancedTile(TechSteps.Start(), Race.Terrans, AdvancedTechnologyTileType.ActionGain3Ores, StandardTechnologyTileType.ActionGain4Power));

			g.Refuses(Race.Terrans, TechSteps.Standard(StandardTechnologyTileType.ActionGain4Power), "already have");
		}

		[Fact]
		[Trait("Rule", "TILE-STD-03")]
		public void ATileBelowAnAreaAdvancesInThatAreaOnly()
		{
			// RB p.13: a tile below an area gives a level in that area and no choice
			var g = WithTileAction(TechSteps.Start());
			var before = Levels(g);

			g.Play(Race.Terrans, TechSteps.Standard(StandardTechnologyTileType.Immediate1Ore1Qic));

			foreach (var (track, level) in before)
			{
				g.Expect($"Terrans level in {track}", level + (track == ResearchTrackType.Navigation ? 1 : 0), ResearchLevel(g, Race.Terrans, track));
			}
			g.Expect("Terrans decision after the tile", PendingDecisionType.PerformConversionOrPassTurn, g.Player(Race.Terrans).Actions.PendingDecision?.Type);
		}

		[Fact]
		[Trait("Rule", "TILE-STD-04")]
		public void ATileBelowAnAreaThePlayerCannotAdvanceInComesWithoutAStep()
		{
			// RB p.13: no step when the player cannot advance there. The Terrans stand at level 4 of Navigation with no federation
			// token to flip for level 5 (RB p.15)
			var g = WithTileAction(TechSteps.Start().Edit(Race.Terrans, state => state.ResearchAdvancements.Single(a => a.Track == ResearchTrackType.Navigation).Steps = 4));

			g.Play(Race.Terrans, TechSteps.Standard(StandardTechnologyTileType.Immediate1Ore1Qic));

			g.Expect("Terrans owns the Navigation tile", true, g.Player(Race.Terrans).State.StandardTechnologyTiles.Any(t => t.Id == StandardTechnologyTileType.Immediate1Ore1Qic));
			g.Expect("Terrans level in Navigation", 4, ResearchLevel(g, Race.Terrans, ResearchTrackType.Navigation));
		}

		[Fact]
		[Trait("Rule", "TILE-STD-05")]
		public void ATileOfTheLowerRowAdvancesInAnAreaOfThePlayersChoice()
		{
			// RB p.13: a lower-row tile gives a level in any area. The Terrans take the 4 credits tile and choose Science, for no
			// knowledge
			var g = WithTileAction(TechSteps.Start());
			g.Play(Race.Terrans, TechSteps.Standard(StandardTechnologyTileType.Income4Coins));
			var knowledge = g.Player(Race.Terrans).State.Resources.Knowledge;

			g.Play(Race.Terrans, new ResearchTechnologyAction { TrackId = ResearchTrackType.Science });

			g.Expect("Terrans level in Science", 1, ResearchLevel(g, Race.Terrans, ResearchTrackType.Science));
			g.Expect("Terrans knowledge spent", 0, knowledge - g.Player(Race.Terrans).State.Resources.Knowledge);
		}

		[Fact]
		[Trait("Rule", "TILE-STD-15")]
		public void ThePlayerMayTakeTheLevelFiveStepOfATileFlippingAFederationToken()
		{
			// RB p.13: with a tech tile the player may advance in the area above it; RB p.15: level 5 also needs a federation
			// token flipped to its gray side. At level 4 of Terraforming with a green token, the Terrans take the tile below
			// Terraforming and accept the step: level 5, the token gray side up
			var g = WithTileAction(AtTerraformingFourWithAGreenToken());
			g.Play(Race.Terrans, TechSteps.Standard(StandardTechnologyTileType.ActionGain4Power));
			g.Expect("Terrans decision", PendingDecisionType.AcceptOrDeclineLastStep, g.Player(Race.Terrans).Actions.PendingDecision?.Type);

			g.Play(Race.Terrans, new AcceptOrDeclineLastStepAction { Accepted = true, Track = ResearchTrackType.Terraformation });

			g.Expect("Terrans level in Terraforming", 5, ResearchLevel(g, Race.Terrans, ResearchTrackType.Terraformation));
			g.Expect("Terrans token gray side up", true, g.Player(Race.Terrans).State.FederationTokens.Single(t => t.Type == FederationTokenType.Credits).UsedForTechOrAdvancedTile);
		}

		[Fact]
		[Trait("Rule", "TILE-STD-15")]
		public void ThePlayerMayDeclineTheStepOfATileAndKeepTheFederationTokenGreen()
		{
			// RB p.13: the step is optional. Declining it, the Terrans keep the tile, stay at level 4 and keep their token green
			var g = WithTileAction(AtTerraformingFourWithAGreenToken());
			g.Play(Race.Terrans, TechSteps.Standard(StandardTechnologyTileType.ActionGain4Power));

			g.Play(Race.Terrans, new AcceptOrDeclineLastStepAction { Accepted = false, Track = ResearchTrackType.Terraformation });

			var state = g.Player(Race.Terrans).State;
			g.Expect("Terrans owns the Terraforming tile", true, state.StandardTechnologyTiles.Any(t => t.Id == StandardTechnologyTileType.ActionGain4Power));
			g.Expect("Terrans level in Terraforming", 4, ResearchLevel(g, Race.Terrans, ResearchTrackType.Terraformation));
			g.Expect("Terrans token gray side up", false, state.FederationTokens.Single().UsedForTechOrAdvancedTile);
		}

		/// <summary>The Terrans at level 4 of Terraforming with a federation token green side up. Shortcuts.</summary>
		private static RuleGame AtTerraformingFourWithAGreenToken()
		{
			return TechSteps.Start().Edit(Race.Terrans, state =>
			{
				state.ResearchAdvancements.Single(a => a.Track == ResearchTrackType.Terraformation).Steps = 4;
				state.FederationTokens.Add(FederationToken.FromBonus(FederationTokenType.Credits));
			});
		}

		/// <summary>The Terrans play the Q.I.C. action for a tech tile, with 4 Q.I.C. given.</summary>
		private static RuleGame WithTileAction(RuleGame g)
		{
			g.Edit(Race.Terrans, state => state.Resources.Qic = 4);
			g.Play(Race.Terrans, new QicAction { ActionId = QicActionType.GainTechnologyTile });
			return g;
		}

		private static (ResearchTrackType Track, int Level)[] Levels(RuleGame g)
		{
			return g.Player(Race.Terrans).State.ResearchAdvancements.Select(a => (a.Track, a.Steps)).ToArray();
		}
	}
}
