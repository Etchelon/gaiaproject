using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Players;
using Rules.Test.Scenario;
using static Rules.Test.Scenario.RuleSteps;
using Xunit;

namespace Rules.Test.Technology
{
	/// <summary>
	/// Special actions (RB p.16). The game of TechSteps; the special action used is the one of the standard tile that charges 4
	/// power (RB p.2), unless said otherwise.
	/// </summary>
	public class SpecialActionTests
	{
		[Fact]
		[Trait("Rule", "ACT-SPECIAL-01")]
		public void ASpecialActionCostsNothing()
		{
			// RB p.16: a special action has no cost: only the power it charges changes
			var g = WithPowerTile();
			var before = g.Player(Race.Terrans).State.Clone();

			g.Play(Race.Terrans, UsePowerTile);

			var after = g.Player(Race.Terrans).State;
			g.Expect("Terrans ore", before.Resources.Ores, after.Resources.Ores);
			g.Expect("Terrans credits", before.Resources.Credits, after.Resources.Credits);
			g.Expect("Terrans knowledge", before.Resources.Knowledge, after.Resources.Knowledge);
			g.Expect("Terrans Q.I.C.", before.Resources.Qic, after.Resources.Qic);
			g.Expect("Terrans VP", before.Points, after.Points);
			ExpectPower(g, Race.Terrans, 0, 4, 4);
		}

		[Fact]
		[Trait("Rule", "ACT-SPECIAL-01")]
		public void OnlyTheOwnerOfTheTileCanTakeItsSpecialAction()
		{
			// RB p.16: only the owner of the component. The Terrans pass; the Taklons, without the tile, are refused its action
			var g = WithPowerTile();
			g.Play(Race.Terrans, Pass(FreeBooster(g)));

			g.Refuses(Race.Taklons, UsePowerTile, "already used");
		}

		[Fact]
		[Trait("Rule", "ACT-SPECIAL-02")]
		public void ASpecialActionIsUsedOncePerRound()
		{
			// RB p.16: once per round. Used in round 1, refused later in round 1, used again in round 2
			var g = WithPowerTile();
			g.Play(Race.Terrans, UsePowerTile);
			g.Play(Race.Terrans, new PassTurnAction());
			g.Play(Race.Taklons, Pass(FreeBooster(g)));
			g.Refuses(Race.Terrans, UsePowerTile, "already used");
			g.Play(Race.Terrans, Pass(FreeBooster(g)));
			PassUntilTurnOf(g.SkipToRound(2), Race.Terrans);
			g.Edit(Race.Terrans, state => SetPower(state, 2, 4, 2));

			g.Play(Race.Terrans, UsePowerTile);

			ExpectPower(g, Race.Terrans, 0, 4, 4);
		}

		[Fact]
		[Trait("Rule", "ACT-SPECIAL-03")]
		[Trait("Status", "KnownBug")]
		public void ASpecialActionCannotBeCombinedWithAPowerAction()
		{
			// RB p.16: a special action is not combined with another special, power or Q.I.C. action. After it the Terrans
			// cannot take the power action of 2 ore, though they could pay it
			var g = WithPowerTile();
			g.Play(Race.Terrans, UsePowerTile);

			g.Refuses(Race.Terrans, new PowerAction { ActionId = PowerActionType.Gain2Ores }, "turn");
		}

		[Fact]
		[Trait("Rule", "ACT-SPECIAL-04")]
		[Trait("Status", "KnownBug")]
		public void ASpecialActionIsTheTurnsAction()
		{
			// RB p.10, p.16: a turn is one action, a special action being one. After a mine on the Terra planet 4-15 the Terrans
			// cannot take their special action in the same turn
			var g = WithPowerTile()
				.PlaceBuilding(Race.Terrans, "4-12", BuildingType.Mine)
				.Edit(Race.Terrans, state =>
				{
					state.Resources.Ores = 10;
					state.Resources.Credits = 10;
				});
			g.Play(Race.Terrans, new ColonizePlanetAction { TargetHexId = "4-15" });

			g.Refuses(Race.Terrans, UsePowerTile, "turn");
		}

		[Fact]
		[Trait("Rule", "ACT-SPECIAL-05")]
		public void TheAcademySpecialActionNeedsTheAcademy()
		{
			// RB p.13, p.16: the Q.I.C. academy's special action comes with the academy. Refused before; the Terrans upgrade
			// their research lab on 3-16 to it, take the 4 credits tile and step in Science (RB p.13), end the turn, the Taklons
			// pass, and the action gives 1 Q.I.C.
			var g = TechSteps.Start()
				.PlaceBuilding(Race.Terrans, "3-16", BuildingType.ResearchLab)
				.Edit(Race.Terrans, state =>
				{
					state.Resources.Ores = 15;
					state.Resources.Credits = 30;
				});
			g.Refuses(Race.Terrans, new UseRightAcademyAction(), "academy");
			g.Play(Race.Terrans, UpgradeTo("3-16", BuildingType.AcademyRight));
			g.Play(Race.Terrans, TechSteps.Standard(StandardTechnologyTileType.Income4Coins));
			g.Play(Race.Terrans, new ResearchTechnologyAction { TrackId = ResearchTrackType.Science });
			g.Play(Race.Terrans, new PassTurnAction());
			g.Play(Race.Taklons, Pass(FreeBooster(g)));
			var qic = g.Player(Race.Terrans).State.Resources.Qic;

			g.Play(Race.Terrans, new UseRightAcademyAction());

			g.Expect("Terrans Q.I.C. gained", 1, g.Player(Race.Terrans).State.Resources.Qic - qic);
		}

		[Fact]
		[Trait("Rule", "ACT-SPECIAL-01")]
		public void AnotherFactionsBoardActionIsRefused()
		{
			// RB p.16, p.21: an action of a faction board belongs to that faction. The Terrans cannot take the Bescods' advance of
			// their lowest research token
			var g = TechSteps.Start();

			g.Refuses(Race.Terrans, new BescodsResearchProgressAction(), "reserved");
		}

		private static UseTechnologyTileAction UsePowerTile => new() { TileId = (int)StandardTechnologyTileType.ActionGain4Power };

		/// <summary>The Terrans own the 4 power action tile, given by the shortcut, with power in areas 2/4/2.</summary>
		private static RuleGame WithPowerTile()
		{
			return TechSteps.Start()
				.GiveTechnologyTile(Race.Terrans, (int)StandardTechnologyTileType.ActionGain4Power, advanced: false)
				.Edit(Race.Terrans, state => SetPower(state, 2, 4, 2));
		}
	}
}
